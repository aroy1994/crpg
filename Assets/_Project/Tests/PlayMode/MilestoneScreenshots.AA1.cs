#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Party;
using Crpg.Unity.Art;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// AA-1: the Meshy characters in the game. Four milestone pictures (the party in the mine, the market, a line-up
    /// of the cast, a fight), and a developer run that photographs every built character alone into Logs/aa1/.
    /// Both need the models on this computer and the scenes rebuilt after "Build All Characters".
    /// </summary>
    public partial class MilestoneScreenshots
    {
        // The same file MeshyCast reads (this assembly does not reference the editor tools).
        private const string Aa1TablePath = "Assets/_Project/Art/Generated/Characters/meshy-characters.json";

        /// <summary>The clips were measured on a figure this tall; a model's stride is its own height against it (MeshyCast.ClipFigureHeight).</summary>
        private const float Aa1ClipFigureHeight = 1.8f;

        private static readonly string[] Aa1CompanionBuilds = { "build.wren-ashby", "build.tobs", "build.vance" };

        /// <summary>AA-1-3, left to right: the named cast, then the three companions.</summary>
        private static readonly string[] Aa1LineUp =
        {
            "matthias-rook", "elinor-thorne", "captain-hale", "osric-penn", "garrick-vane", "mags-vettel", "father-tobin", "brunna-ironvein", "elsa-reed",
            "wren-ashby", "tobs-underhill", "aurelian-vance",
        };

        [Serializable]
        private sealed class Aa1Character
        {
            public string slug;
            public float height;
            public string folder;
            public string asset;
        }

        [Serializable]
        private sealed class Aa1Table
        {
            public Aa1Character[] characters = new Aa1Character[0];
        }

        private static string Aa1CheckFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "aa1"));

        /// <summary>The table's characters whose prefab and model are both on this computer.</summary>
        private static List<(Aa1Character character, GameObject prefab)> Aa1Built()
        {
            var table = JsonUtility.FromJson<Aa1Table>(File.ReadAllText(Aa1TablePath));
            return table.characters
                .Where(c => File.Exists($"{c.folder}/{c.asset}.fbx"))
                .Select(c => (character: c, prefab: UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{c.folder}/{c.asset}.prefab")))
                .Where(p => p.prefab != null).ToList();
        }

        private static PartyState Aa1PartyWithCompanions(int hour)
        {
            var party = TownLifeSceneTests.TownAt(hour);
            foreach (var build in Aa1CompanionBuilds)
            {
                party.Add(ContentSource.Registry.Get<Crpg.Data.BuildData>(build).Clone());
            }

            return party;
        }

        [UnityTest]
        public IEnumerator AA1_MeshyCharactersInTheGame()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            GameSession.Clear();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            var built = Aa1Built();
            if (built.Count == 0)
            {
                Assert.Ignore("No Meshy character is built on this computer (CRPG > Art > Meshy > Import Built Characters, then Build All Characters).");
            }

            StoryDirector.BanterOn = false;
            Crpg.Unity.Settings.OptionsService.Current.Gameplay.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Hints = false;
            // Pictures as the player sees them: no area names or other developer labels in the world.
            DeveloperMode.Override = false;
            try
            {
                // AA-1-1: the party with all three companions in the Upper Workings, by torchlight.
                Aa1PartyWithCompanions(12);
                yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");
                var exploration = Object.FindAnyObjectByType<ExplorationController>();
                var views = exploration.PartyViews.ToArray();
                for (var i = 0; i < views.Length; i++)
                {
                    views[i].Agent.Warp(new Vector3(18f + (i * 1.3f), 0f, (i % 2) - 0.5f));
                }

                GiveTorch(exploration, views[0]);
                exploration.Tick();
                Look(new Vector3(20f, 0f, 0f), 11f);
                yield return new WaitForSeconds(2f);
                var wearing = views.Count(v => v.GetComponentInChildren<PartyFigure>() != null);
                Debug.Log($"AA1 party: {views.Length} in the party, {wearing} wear a Meshy model ({string.Join(", ", views.Select(v => v.name + (v.Dressed ? " dressed" : " NOT dressed")))})");
                Assert.AreEqual(4, views.Length, "the hero and three companions");
                yield return ShadersReady();
                yield return CaptureJpg("AA-1-1");

                // AA-1-2: the market at midday.
                GameSession.Clear();
                TownLifeSceneTests.TownAt(12);
                yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
                OpeningSceneTests.Warp(new Vector3(0f, 0f, -19.5f));
                yield return VirtualInput.Point(new Vector2(Screen.width * 0.25f, Screen.height * 0.75f));
                Look(new Vector3(0f, 0f, -12f), 24f);
                // Long enough for the stallholders and shoppers to be standing where the routine puts them.
                yield return new WaitForSeconds(3f);
                var extras = Object.FindObjectsByType<Crpg.Unity.World.RoutineWalker>(FindObjectsSortMode.None);
                Debug.Log($"AA1 market: {extras.Length} extras, {extras.Count(e => e.GetComponentInChildren<LODGroup>() != null)} of them Meshy models");
                yield return ShadersReady();
                yield return CaptureJpg("AA-1-2");

                // AA-1-3: the cast in a line on the Ravensmoor road, in the same daylight, facing the camera. The party
                // waits up the road, out of the picture.
                OpeningSceneTests.Warp(new Vector3(0f, 0f, -14f));
                var centre = new Vector3(0f, 0f, -34f);
                Look(centre + new Vector3(0f, 0f, 0.5f), 15f);
                yield return null;
                var cameraAt = Camera.main.transform.position;
                var across = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(cameraAt - centre, Vector3.up).normalized);
                var line = Aa1LineUp.Select(slug => built.FirstOrDefault(b => b.character.slug == slug)).Where(b => b.prefab != null).ToList();
                Debug.Log($"AA1 line-up: {line.Count} of {Aa1LineUp.Length} are built here: {string.Join(", ", line.Select(b => b.character.slug))}");
                var stood = new List<GameObject>();
                for (var i = 0; i < line.Count; i++)
                {
                    var at = Aa1OnGround(centre + (across * ((i - ((line.Count - 1) * 0.5f)) * 1.15f)));
                    var figure = Object.Instantiate(line[i].prefab, at, Quaternion.identity);
                    Face(figure.transform, cameraAt);
                    stood.Add(figure);
                }

                yield return new WaitForSeconds(1.5f);
                yield return ShadersReady();
                yield return CaptureJpg("AA-1-3");
                stood.ForEach(Object.Destroy);

                // AA-1-4: a fight with the Hollow Banner saboteurs in the Upper Workings (two cutthroats by their lantern).
                GameSession.Clear();
                Aa1PartyWithCompanions(12);
                yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");
                var combat = Object.FindAnyObjectByType<CombatController>();
                combat.Brain = new PassiveBrain(); // the picture is posed: nobody acts
                combat.AiStepDelay = 0.05f;
                exploration = Object.FindAnyObjectByType<ExplorationController>();
                GiveTorch(exploration, exploration.PartyViews.First());
                yield return FightAt("encounter.mine-saboteurs", new Vector3(-1.5f, 0f, 0f));
                var foes = combat.Views.Where(v => v.Side == CombatSide.Enemies && v.Combatant != null && !v.Combatant.IsRemoved).ToList();
                var hero = combat.Views.First(v => v.Side == CombatSide.Party && v.Combatant != null);
                Debug.Log($"AA1 fight: {foes.Count} foes, {foes.Count(v => v.GetComponentInChildren<LODGroup>() != null)} of them Meshy models, {foes.Count(v => v.GetComponentInChildren<FigureAnimator>() != null)} animated");
                Assert.IsNotEmpty(foes, "the saboteurs");
                var middle = foes.Aggregate(hero.transform.position, (sum, v) => sum + v.transform.position) / (foes.Count + 1);
                foreach (var foe in foes)
                {
                    Face(foe.transform, hero.transform.position);
                }

                Look(middle, 10f);
                yield return new WaitForSeconds(1.2f);
                yield return ShadersReady();
                yield return CaptureJpg("AA-1-4");
            }
            finally
            {
                DeveloperMode.Override = null;
                StoryDirector.BanterOn = true;
            }
        }

        /// <summary>
        /// The developer check (Logs/aa1/, not committed): every built character alone, in the town's daylight and in the
        /// mine by a torch's light, standing and in mid-walk, from close (camera distance 8) and from far (20).
        /// </summary>
        [UnityTest]
        [Explicit("Developer check: a few hundred pictures into Logs/aa1/. Run it by name.")]
        public IEnumerator AA1_CheckShots_EveryCharacterAlone()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            GameSession.Clear();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            var built = Aa1Built();
            if (built.Count == 0)
            {
                Assert.Ignore("No Meshy character is built on this computer.");
            }

            StoryDirector.BanterOn = false;
            DeveloperMode.Override = false;
            try
            {
                // Town: on the Ravensmoor road south of the market, at midday.
                TownLifeSceneTests.TownAt(12);
                yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
                OpeningSceneTests.Warp(new Vector3(0f, 0f, -14f));
                yield return Aa1ShootEach(built, "town", new Vector3(-2.5f, 0f, -34f), Vector3.right, null);

                // Mine: the tunnel east of the entrance, lit as a held torch lights it. The party waits to the west.
                GameSession.Clear();
                MainQuestTownSceneTests.AfterTheOpening();
                yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");
                var exploration = Object.FindAnyObjectByType<ExplorationController>();
                var views = exploration.PartyViews.ToArray();
                for (var i = 0; i < views.Length; i++)
                {
                    views[i].Agent.Warp(new Vector3(11f + i, 0f, 0f));
                }

                var torch = new GameObject("AA1 torch").AddComponent<Light>();
                torch.type = LightType.Point;
                torch.color = new Color(1f, 0.72f, 0.42f);
                torch.range = 9f;
                torch.intensity = 6f;
                yield return Aa1ShootEach(built, "mine", new Vector3(19f, 0f, 0f), Vector3.right, torch);
                Debug.Log($"AA1 check shots: {built.Count} characters, in {Aa1CheckFolder}");
            }
            finally
            {
                DeveloperMode.Override = null;
                StoryDirector.BanterOn = true;
            }
        }

        /// <summary>One character at a time: built as a town walker is (an agent and the walk driver on a root, the model under it), photographed standing, then walking.</summary>
        private static IEnumerator Aa1ShootEach(List<(Aa1Character character, GameObject prefab)> built, string place, Vector3 start, Vector3 along, Light torch)
        {
            foreach (var (character, prefab) in built)
            {
                var at = Aa1OnGround(start);
                var root = new GameObject("AA1 " + character.slug);
                root.transform.SetPositionAndRotation(at, Quaternion.LookRotation(along));
                var figure = Object.Instantiate(prefab, root.transform, false);
                figure.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var agent = root.AddComponent<NavMeshAgent>();
                agent.radius = 0.3f;
                agent.height = character.height;
                agent.speed = 2.2f;
                agent.angularSpeed = 720f;
                agent.acceleration = 14f;
                root.AddComponent<LookTestWalker>().StrideScale = character.height / Aa1ClipFigureHeight;
                if (torch != null)
                {
                    torch.transform.position = at + new Vector3(1.2f, 1.6f, -1f);
                }

                // Standing: turned to the camera.
                Look(at + (Vector3.up * character.height * 0.5f), 8f);
                yield return null;
                Face(root.transform, Camera.main.transform.position);
                yield return new WaitForSeconds(0.7f);
                yield return ShadersReady();
                yield return Aa1CaptureCheck($"{character.slug}-{place}-idle-08");
                Look(at, 20f);
                yield return null;
                yield return Aa1CaptureCheck($"{character.slug}-{place}-idle-20");

                // Mid-walk: across the picture, caught about a second and a half in.
                if (agent.isOnNavMesh)
                {
                    agent.SetDestination(at + (along * 6f));
                    yield return new WaitForSeconds(1.4f);
                    if (torch != null)
                    {
                        torch.transform.position = root.transform.position + new Vector3(1.2f, 1.6f, -1f);
                    }

                    Look(root.transform.position + (along * 0.6f) + (Vector3.up * character.height * 0.5f), 8f);
                    yield return null;
                    yield return Aa1CaptureCheck($"{character.slug}-{place}-walk-08");
                    Look(root.transform.position + (along * 0.6f), 20f);
                    yield return null;
                    yield return Aa1CaptureCheck($"{character.slug}-{place}-walk-20");
                }
                else
                {
                    Debug.LogWarning($"AA1 check shots: {character.slug} isn't on the NavMesh in the {place}: no walking picture.");
                }

                Object.Destroy(root);
                yield return null;
            }
        }

        /// <summary>The walkable ground under this point (the towns' ground rises and dips), or the point itself.</summary>
        private static Vector3 Aa1OnGround(Vector3 point) =>
            NavMesh.SamplePosition(point, out var hit, 3f, NavMesh.AllAreas) ? hit.position : point;

        /// <summary>As CaptureJpg, into Logs/aa1/ (git-ignored) instead of docs/screenshots.</summary>
        private static IEnumerator Aa1CaptureCheck(string name)
        {
            Directory.CreateDirectory(Aa1CheckFolder);
            var png = Path.Combine(Aa1CheckFolder, name + ".png");
            if (File.Exists(png))
            {
                File.Delete(png);
            }

            ScreenCapture.CaptureScreenshot(png);
            var start = Time.realtimeSinceStartup;
            while (!File.Exists(png) && Time.realtimeSinceStartup - start < 10f)
            {
                yield return null;
            }

            yield return new WaitForSecondsRealtime(0.2f);
            if (!File.Exists(png))
            {
                Debug.LogWarning($"AA1 check shots: {name} wasn't written.");
                yield break;
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            texture.LoadImage(File.ReadAllBytes(png));
            File.WriteAllBytes(Path.Combine(Aa1CheckFolder, name + ".jpg"), texture.EncodeToJPG(85));
            File.Delete(png);
            Object.Destroy(texture);
        }
    }
}

#endif
