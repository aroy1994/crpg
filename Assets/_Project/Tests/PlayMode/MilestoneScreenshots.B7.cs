#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>Batch 7 screenshots (JPG, see docs/storage.md), taken as a release build shows the game.</summary>
    public partial class MilestoneScreenshots
    {
        /// <summary>X-1: the main menu with the real title, and a town view with no build labels.</summary>
        [UnityTest]
        public IEnumerator X1_TitleAndTown()
        {
            UseFixedGameViewSize(1920, 1080);
            DeveloperMode.Override = false;
            try
            {
                yield return LoadMenu();
                yield return CaptureJpg("X-1-1");

                yield return Frame("Silverdell", new Vector3(12f, 0f, 1f), new Vector3(12f, 0f, 2f), 26f, torches: false);
                yield return CaptureJpg("X-1-2");
            }
            finally
            {
                DeveloperMode.Override = null;
            }
        }

        /// <summary>X-3: the new stalls, Old Dell's cobbles, the road to the Burnt Mill and a mine level, at midday.</summary>
        [UnityTest]
        public IEnumerator X3_ALessBareWorld()
        {
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            DeveloperMode.Override = false;
            StoryDirector.BanterOn = false;
            try
            {
                GameSession.Clear();
                TownLifeSceneTests.TownAt(12);
                yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
                yield return Shot(new Vector3(1f, 0f, -5.5f), new Vector3(2f, 0f, -9f), 15f, "X-3-1");
                yield return Shot(new Vector3(-30f, 0f, -1f), new Vector3(-31f, 0f, -5f), 20f, "X-3-2");

                yield return MainQuestTownSceneTests.Go(SceneNames.BurntMill, "burntmill.road");
                yield return Shot(new Vector3(0f, 0f, -6f), new Vector3(2f, 0f, 0f), 22f, "X-3-3");

                yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");
                yield return Shot(new Vector3(5f, 0f, 0f), new Vector3(6f, 0f, 0f), 16f, "X-3-4");
            }
            finally
            {
                DeveloperMode.Override = null;
                StoryDirector.BanterOn = true;
            }
        }

        /// <summary>X-5: the exploration HUD in the painted skin, at 100% and at 130% UI scale.</summary>
        [UnityTest]
        public IEnumerator X5_ExplorationHudAndUiScale()
        {
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            DeveloperMode.Override = false;
            StoryDirector.BanterOn = false;
            try
            {
                GameSession.Clear();
                TownLifeSceneTests.TownAt(12);
                yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
                yield return Shot(new Vector3(-12f, 0f, 0f), new Vector3(-12f, 0f, -2f), 18f, "X-5-1");
                Crpg.Unity.Settings.UiScaling.Apply(1.3f);
                yield return new WaitForSeconds(0.5f);
                yield return CaptureJpg("X-5-2");
            }
            finally
            {
                Crpg.Unity.Settings.UiScaling.Apply(1f);
                DeveloperMode.Override = null;
                StoryDirector.BanterOn = true;
            }
        }

        /// <summary>X-6: the playtest fixes in pictures: P-2 the spell list in combat, P-3 the cleric's Class step, P-4 item captions.</summary>
        [UnityTest]
        public IEnumerator X6_PlaytestFixes()
        {
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            DeveloperMode.Override = false;
            try
            {
                // P-2 (fix 10): one row per spell with "xN" for copies, in the painted combat HUD.
                var combat = (Crpg.Unity.Combat.CombatController)null;
                yield return VanceTurnNearEnemies(c => combat = c);
                Object.FindAnyObjectByType<Crpg.UI.Combat.CombatHud>().SpellListOpen = true;
                yield return new WaitForSeconds(0.8f);
                yield return CaptureJpg("X-6-1");

                // P-3 (fix 17): the cleric's doctrine and saint as named sections, a saint chosen.
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(CreationScenePath, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
                yield return new WaitForSeconds(0.3f);
                var screen = Object.FindAnyObjectByType<Crpg.UI.Creation.CharacterCreationScreen>();
                var draft = screen.View.Draft;
                draft.SetAncestry("ancestry.human");
                draft.SetBackground("background.guard");
                draft.SetClass("class.cleric");
                draft.SaintId = "saint.aldric";
                screen.View.Go(Crpg.Game.Characters.CreationStep.Class);
                yield return new WaitForSeconds(1.2f);
                yield return CaptureJpg("X-6-2");

                // P-4 (fix 26): item captions break between words in the inventory beside a merchant.
                yield return LoadPlaySceneWith("build.quickstart-fighter");
                var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
                var merchant = Object.FindObjectsByType<Crpg.Unity.World.Interactable>(FindObjectsSortMode.None).First(i => i.Kind == Crpg.Unity.World.InteractableKind.Merchant);
                screens.Select(0);
                screens.OpenMerchant(merchant.DisplayName, merchant.StockItemIds);
                yield return new WaitForSeconds(0.8f);
                yield return CaptureJpg("X-6-3");
            }
            finally
            {
                DeveloperMode.Override = null;
            }
        }

        private static IEnumerator Shot(Vector3 party, Vector3 look, float distance, string name)
        {
            OpeningSceneTests.Warp(party);
            yield return new WaitForSeconds(3f);
            StopTalk();
            Look(look, distance);
            yield return new WaitForSeconds(0.6f);
            yield return CaptureJpg(name);
        }
    }
}

#endif
