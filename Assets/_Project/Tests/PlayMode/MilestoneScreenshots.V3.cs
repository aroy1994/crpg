#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// V-3: the painted skin, before and after: the main menu, the combat HUD, a dialogue and the inventory (1080p),
    /// and the main menu and a dialogue at 1280x720 and 2560x1440.
    /// </summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator V3_Before() => SkinShots("V-3-before", false);

        [UnityTest]
        public IEnumerator V3_After() => SkinShots("V-3", true);

        private IEnumerator SkinShots(string prefix, bool sizes)
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            GameSession.Clear();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            StoryDirector.BanterOn = false;

            // The main menu.
            yield return LoadMenu();
            yield return CaptureWithUi(prefix + "-1");

            // A dialogue: Rook in Silverdell, the companions in the party.
            var party = TownLifeSceneTests.TownAt(11);
            foreach (var companion in new[] { "companion.wren-ashby", "companion.tobias-underhill", "companion.aurelian-vance" })
            {
                party.JoinParty(companion);
            }

            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);
            StopTalk();
            yield return RookSpeaks();
            yield return CaptureWithUi(prefix + "-2");
            StopTalk();

            // The inventory.
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            screens.OpenInventory();
            yield return new WaitForSeconds(0.8f);
            yield return CaptureWithUi(prefix + "-3");
            screens.ToggleInventory();

            // The combat HUD.
            yield return MainQuestTownSceneTests.Go(SceneNames.MineDeepWorks, "deep.from-upper");
            yield return FightAt("encounter.mine-flooded-gallery", new Vector3(-3f, 0f, 2f));
            yield return CaptureWithUi(prefix + "-4");

#if UNITY_EDITOR
            if (sizes)
            {
                // Small and large screens: the menu and a dialogue.
                foreach (var (w, h, n) in new[] { (1280, 720, 5), (2560, 1440, 7) })
                {
                    UseFixedGameViewSize(w, h);
                    GameSession.Clear();
                    yield return LoadMenu();
                    yield return CaptureWithUi($"{prefix}-{n}");
                    TownLifeSceneTests.TownAt(11);
                    yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
                    yield return new WaitForSeconds(1f);
                    StopTalk();
                    yield return RookSpeaks();
                    yield return CaptureWithUi($"{prefix}-{n + 1}");
                    StopTalk();
                }

                UseFixedGameViewSize(1920, 1080);
            }
#endif

            StoryDirector.BanterOn = true;
        }

        private static IEnumerator LoadMenu()
        {
            SceneManager.LoadScene(SceneNames.MainMenu);
            yield return new WaitForSeconds(1.5f);
        }

        private static IEnumerator RookSpeaks()
        {
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            StoryDirector.Instance.Queue("Silverdell_Rook");
            var start = Time.realtimeSinceStartup;
            while (!(screens.Dialogue.IsWaitingOnLine && screens.Dialogue.Speaker == "Inquisitor Rook") && Time.realtimeSinceStartup - start < 10f)
            {
                yield return null;
            }

            yield return new WaitForSeconds(0.5f);
        }
    }
}

#endif
