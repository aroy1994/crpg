#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Crpg.Game.Sneaking;
using Crpg.Game.World;
using Crpg.UI.Story;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    public partial class MilestoneScreenshots
    {
        /// <summary>
        /// Batch 14: the lychgate with its tree moved (GG-8), the smith's shop with stock, story prices and haggling
        /// (GG-5, GG-6), sneaking in town at night (GG-0, GG-4), and the Encyclopedia: a page, a hover definition, and
        /// a world page grown by the story (GG-E).
        /// </summary>
        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator GG_Batch14()
        {
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            StoryDirector.BanterOn = false;
            Crpg.Unity.Settings.OptionsService.Current.Gameplay.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Hints = false;
            DeveloperMode.Override = false;
            try
            {
                // GG-9-1: the lychgate from the chapel side at 11:00 (the FF-18-1 view), its roof clear of the tree.
                GameSession.Clear();
                MainQuestTownSceneTests.AfterTheOpening();
                var party = GameSession.Party;
                party.WeatherOverride = WeatherKind.Clear;
                party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, 11));
                yield return MapSceneTests.Arrive(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
                yield return new WaitForSeconds(1f);
                OpeningSceneTests.Warp(new Vector3(-10.5f, 0f, 35.5f));
                yield return new WaitForSeconds(3f);
                yield return ShadersReady();
                yield return CaptureJpg("GG-9-0");
                System.IO.File.Delete(System.IO.Path.Combine(Folder, "GG-9-0.jpg"));
                yield return CaptureJpg("GG-9-1");

                // GG-9-2: the smith after the blast, stock counted, haggle buttons on each row.
                GameSession.Clear();
                party = BreachStorySceneTests.IntoTheBreach();
                party.WeatherOverride = WeatherKind.Clear;
                party.Flags.Set("flag.m4-vane-visited", true);
                party.Flags.Set("flag.m4-vane-refused", true);
                party.Purse.Add(5000);
                yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, "silverdell.chapel");
                OpeningSceneTests.Warp(new Vector3(36f, 0f, -1f));
                var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
                var forge = Object.FindObjectsByType<Crpg.Unity.World.Interactable>(FindObjectsSortMode.None).First(i => i.MerchantId == "merchant.silverdell-smith");
                screens.Select(0);
                screens.OpenInventory();
                screens.OpenMerchant(forge.DisplayName, forge.StockItemIds, forge.MerchantId);
                yield return new WaitForSeconds(0.8f);
                yield return ShadersReady();
                yield return CaptureJpg("GG-9-2");
                screens.CloseAll();

                // GG-9-3: sneaking down the main street at night.
                party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, 22));
                SneakMode.On = true;
                OpeningSceneTests.Warp(new Vector3(-2f, 0f, 2f));
                yield return new WaitForSeconds(3f);
                yield return CaptureJpg("GG-9-3");
                SneakMode.On = false;

                // gg-e-1: the Encyclopedia on "frightened"; gg-e-2: hovering its link to the Will save.
                screens.OpenEncyclopedia("ency.condition.frightened");
                yield return new WaitForSeconds(0.5f);
                yield return CaptureJpg("gg-e-1");
                var will = EncyclopediaLinks.Terms(screens.Journal.Body).FirstOrDefault(t => (string)t.userData == "ency.will-save");
                Assert.IsNotNull(will, "the frightened page links to the Will save");
                EncyclopediaLinks.ShowTipFor(will);
                yield return new WaitForSeconds(0.3f);
                yield return CaptureJpg("gg-e-2");
                EncyclopediaLinks.HideTip();

                // gg-e-3: the ring-people page, grown after the Breach.
                party.Flags.Set("flag.m6-vigil-met", true);
                screens.OpenEncyclopedia("ency.ring-people");
                yield return new WaitForSeconds(0.5f);
                yield return CaptureJpg("gg-e-3");
                screens.OpenJournal(false);
            }
            finally
            {
                SneakMode.On = false;
                DeveloperMode.Override = null;
                StoryDirector.BanterOn = true;
            }
        }
    }
}
#endif
