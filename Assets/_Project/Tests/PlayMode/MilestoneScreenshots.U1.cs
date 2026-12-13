#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>U-1: St. Wendel's Stores with scrolls, priced in crowns; Talk on Wren opening her quest; the HUD at 1280x720.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator U1_CoinsTalkAndHud()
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
            var party = BreachStorySceneTests.IntoTheBreach();
            party.Flags.Set("flag.m4-vane-visited", true);
            party.Flags.Set("flag.m4-vane-refused", true);
            party.Add(ContentSource.Registry.Get<BuildData>("build.wren-ashby").Clone());
            party.Standing.Set("companion.wren-ashby", 65, "screenshot: Devoted");
            party.Purse.Add(4567);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, "silverdell.chapel");

            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            var stores = Object.FindObjectsByType<Crpg.Unity.World.Interactable>(FindObjectsSortMode.None).First(i => i.MerchantId == "merchant.chapel-stores");
            Warp(stores.transform.position + new Vector3(0f, 0f, -2f));
            screens.Select(0);
            screens.OpenInventory();
            screens.OpenMerchant(stores.DisplayName, stores.StockItemIds, stores.MerchantId);
            yield return new WaitForSeconds(0.8f);
            yield return CaptureWithUi("U-1-1");
            screens.CloseAll();
            yield return null;

            var wren = party.Members.First(m => m.Build.CompanionId == "companion.wren-ashby");
            Assert.IsTrue(screens.TalkTo(wren));
            yield return Talk("Talk_Wren", Prefer("Then we'll find him together"), ShotU1, "U-1-2", "I was eleven");

            UseFixedGameViewSize(1280, 720);
            yield return new WaitForSeconds(0.8f);
            yield return CaptureWithUi("U-1-3");
            UseFixedGameViewSize(1920, 1080);
            StoryDirector.BanterOn = true;
        }

        private static IEnumerator ShotU1(string name) => CaptureWithUi(name);
    }
}

#endif
