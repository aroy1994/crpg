using System;
using System.Collections;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Dev;
using Crpg.Game.Exploration;
using Crpg.Game.Party;
using Crpg.Game.World;
using Crpg.Unity.Art;
using Crpg.Unity.Content;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-0: starting a game and moving through it the way the game itself does (a new game, the party clock, travel
    /// between scenes by spawn point), for the capture runner and the recorded walk.
    /// </summary>
    internal static class QualityBarGame
    {
        /// <summary>The same quick-start hero the perf probe and the playtests use.</summary>
        public const string HeroBuild = "build.quickstart-fighter";

        /// <summary>What a party that has come through the opening carries (as MainQuestTownSceneTests.AfterTheOpening).</summary>
        private static readonly string[] AfterOpeningFlags = { "flag.m1-start", "flag.m1-arrived", "flag.m1-blast", "flag.m1-marked", "flag.m1-escaped", "flag.m1-woke" };

        private const string MainQuest = "quest.unwritten-door";
        private const string MainQuestStage = "summoned";

        /// <summary>The companions who walk with the hero in town (as the perf probe), so the party looks like play.</summary>
        private static readonly string[] Companions = { "companion.wren-ashby", "companion.tobias-underhill", "companion.aurelian-vance" };

        private static bool _asyncShaders;
        private static RenderTexture _target;
        private static Camera _camera;

        public static IsometricCameraRig Rig { get; private set; }

        public static Camera Camera => _camera;

        public static RenderTexture Target => _target;

        /// <summary>Before anything loads: the game's saves and options go to a scratch folder, the developer switch reads as a release build's (no build labels), and the player can't move the view.</summary>
        public static void SetUp(QualityBarJob job, QualityBarLog log)
        {
            Directory.CreateDirectory(QualityBarJob.ScratchFolder);
            SaveService.FolderOverride = Path.Combine(QualityBarJob.ScratchFolder, "saves");
            var options = new Crpg.Game.Settings.PlayerOptions();
            options.Gameplay.Hints = false;
            var optionsPath = Path.Combine(QualityBarJob.ScratchFolder, Crpg.Game.Settings.PlayerOptions.FileName);
            options.Save(optionsPath);
            Crpg.Unity.Settings.OptionsService.PathOverride = optionsPath;
            Crpg.Unity.Settings.OptionsService.Reload();
            Crpg.Game.Settings.GameplayOptions.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Weather = true;

            DeveloperMode.Override = false;
            StoryDirector.BanterOn = false;
            IsometricCameraRig.InputLocked = true;
            Application.runInBackground = true;
            _asyncShaders = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;

            if (!string.IsNullOrEmpty(job.quality))
            {
                var level = Array.FindIndex(QualitySettings.names, n => string.Equals(n, job.quality, StringComparison.OrdinalIgnoreCase));
                if (level >= 0)
                {
                    QualitySettings.SetQualityLevel(level, true);
                }
                else
                {
                    log.Line($"No quality level \"{job.quality}\" (have {string.Join(", ", QualitySettings.names)}); keeping {QualitySettings.names[QualitySettings.GetQualityLevel()]}.");
                }
            }

            log.Line($"Quality level {QualitySettings.names[QualitySettings.GetQualityLevel()]}; saves and options in {QualityBarJob.ScratchFolder}.");
            _target = new RenderTexture(job.width, job.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "QB-0 capture", antiAliasing = 1 };
            _target.Create();
        }

        /// <summary>Puts back everything <see cref="SetUp"/> changed.</summary>
        public static void TearDown()
        {
            if (_camera != null && _camera.targetTexture == _target)
            {
                _camera.targetTexture = null;
                _camera.ResetAspect();
            }

            if (_target != null)
            {
                _target.Release();
                UnityEngine.Object.DestroyImmediate(_target);
                _target = null;
            }

            _camera = null;
            Rig = null;
            AreaLookShots.Release();
            DeveloperMode.Override = null;
            StoryDirector.BanterOn = true;
            IsometricCameraRig.InputLocked = false;
            Time.captureFramerate = 0;
            ShaderUtil.allowAsyncCompilation = _asyncShaders;
            if (GameSession.Party != null)
            {
                GameSession.Party.WeatherOverride = null;
            }

            SaveService.FolderOverride = null;
            Crpg.Unity.Settings.OptionsService.PathOverride = null;
            Crpg.Unity.Settings.OptionsService.Reload();
        }

        /// <summary>A fresh game with the hero alone (as at the start of the opening), its clock at <paramref name="time"/>.</summary>
        public static PartyState NewGameAt(string time)
        {
            GameSession.Clear();
            var party = GameSession.NewGame(ContentSource.Registry.Get<BuildData>(HeroBuild).Clone());
            MoveClockTo(party, time);
            return party;
        }

        /// <summary>Moves the party clock on to the next <paramref name="time"/> (routines and lamps follow the clock).</summary>
        public static void MoveClockTo(PartyState party, string time)
        {
            var wait = QualityBarTimes.MinutesUntil(party.Clock.Minutes, time);
            if (wait > 0)
            {
                party.Clock.Advance((int)wait);
            }
        }

        /// <summary>The state of a game just past the opening: woken in the chapel, summoned, with the companions along.</summary>
        public static void PastTheOpening(PartyState party)
        {
            if (party.Flags.GetBool(AfterOpeningFlags[AfterOpeningFlags.Length - 1]))
            {
                return;
            }

            foreach (var flag in AfterOpeningFlags)
            {
                party.Flags.Set(flag, true);
            }

            if (party.Quests.StatusOf(MainQuest) == Crpg.Game.Story.QuestStatus.NotStarted)
            {
                party.Quests.Start(MainQuest);
                party.Quests.SetStage(MainQuest, MainQuestStage);
            }

            foreach (var companion in Companions)
            {
                party.JoinParty(companion);
            }
        }

        /// <summary>Travels the normal way (loading screen and all) and waits until the scene has its party and camera.</summary>
        public static IEnumerator Travel(string scene, string spawn, QualityBarLog log, Action<bool> done)
        {
            var old = UnityEngine.Object.FindAnyObjectByType<PartyController>();
            var start = Time.realtimeSinceStartup;
            GameSession.Travel(scene, spawn);
            while (Time.realtimeSinceStartup - start < 180f)
            {
                var party = UnityEngine.Object.FindAnyObjectByType<PartyController>();
                if (SceneManager.GetActiveScene().name == scene && party != null && party != old && UnityEngine.Object.FindAnyObjectByType<IsometricCameraRig>() != null)
                {
                    break;
                }

                yield return null;
            }

            if (SceneManager.GetActiveScene().name != scene)
            {
                log.Line($"Couldn't reach {scene} (spawn {spawn}) in 3 minutes.");
                done(false);
                yield break;
            }

            // The loading card fades out over the first frames; wait it out so nothing reads a half-made scene.
            start = Time.realtimeSinceStartup;
            while ((Crpg.Unity.Interface.HudLayout.Loading || Crpg.Unity.Interface.HudLayout.LoadingCardShown) && Time.realtimeSinceStartup - start < 30f)
            {
                yield return null;
            }

            TakeCamera();
            log.Line($"In {scene} at {spawn} after {Time.realtimeSinceStartup - start:0.0} s of loading card.");
            done(true);
        }

        /// <summary>Finds the scene's rig and camera and points the camera at the 1920x1080 target (so every system that asks the camera its size gets the capture's).</summary>
        public static void TakeCamera()
        {
            Rig = UnityEngine.Object.FindAnyObjectByType<IsometricCameraRig>();
            _camera = Rig != null ? Rig.GetComponentInChildren<Camera>() : Camera.main;
            if (_camera != null && _target != null)
            {
                _camera.targetTexture = _target;
            }
        }

        /// <summary>Holds the scene's light at the time of day and sets the weather (clear unless asked).</summary>
        public static void ApplyTimeAndWeather(string time, WeatherKind? weather)
        {
            var party = GameSession.Party;
            if (party != null)
            {
                party.WeatherOverride = weather ?? WeatherKind.Clear;
            }

            WeatherDirector.Instance?.Snap();
            AreaLookShots.Show(LookTimeOf(time));
        }

        public static LookTime LookTimeOf(string time) =>
            time == QualityBarTimes.Dusk ? LookTime.Dusk : time == QualityBarTimes.Night ? LookTime.Night : LookTime.Day;

        /// <summary>Ends any conversation (an arrival scene would otherwise frame the camera on the speaker).</summary>
        public static void StopTalk()
        {
            if (DialogueController.IsAnyOpen)
            {
                DialogueController.Active.Runner.Stop();
            }
        }

        public static bool InCombat()
        {
            var combat = UnityEngine.Object.FindAnyObjectByType<Crpg.Unity.Combat.CombatController>();
            return combat != null && combat.InCombat;
        }

        /// <summary>Stands the party at a walkable point near <paramref name="at"/> (false if there's none within 3 m).</summary>
        public static bool WarpParty(Vector3 at)
        {
            var controller = UnityEngine.Object.FindAnyObjectByType<PartyController>();
            if (controller == null || !NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas))
            {
                return false;
            }

            var members = controller.Members.ToList();
            for (var i = 0; i < members.Count; i++)
            {
                // A loose knot, not a queue: each a little off the point.
                var offset = new Vector3(((i % 2) * 1.1f) - 0.5f, 0f, ((i / 2) * 1.1f) - 0.5f);
                var spot = NavMesh.SamplePosition(hit.position + offset, out var near, 1.5f, NavMesh.AllAreas) ? near.position : hit.position;
                members[i].Agent.Warp(spot);
            }

            return true;
        }

        /// <summary>Waits for the editor to finish compiling shaders (a half-compiled one draws flat cyan).</summary>
        public static IEnumerator ShadersReady()
        {
            var start = Time.realtimeSinceStartup;
            yield return null;
            while (ShaderUtil.anythingCompiling && Time.realtimeSinceStartup - start < 120f)
            {
                yield return null;
            }
        }
    }
}
