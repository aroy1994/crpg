#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>T-9: Dunstan's Forge, one of the new shops (stock for levels 1-3), and Brother Kell's choice.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator T9_ShopsAndKell()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            GameSession.Clear();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            var party = BreachStorySceneTests.IntoTheBreach();
            party.Flags.Set("flag.m4-vane-visited", true);
            party.Flags.Set("flag.m4-vane-refused", true);
            party.Purse.Add(8000);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, "silverdell.chapel");

            Warp(new Vector3(36f, 0f, -1f));
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            var forge = Object.FindObjectsByType<Crpg.Unity.World.Interactable>(FindObjectsSortMode.None).First(i => i.MerchantId == "merchant.silverdell-smith");
            screens.Select(0);
            screens.OpenInventory();
            screens.OpenMerchant(forge.DisplayName, forge.StockItemIds, forge.MerchantId);
            yield return new WaitForSeconds(0.8f);
            yield return CaptureWithUi("T-9-1");
            screens.CloseAll();
            yield return null;

            Warp(new Vector3(-20f, 0f, 13f));
            StoryDirector.Instance.Queue("Silverdell_Kell");
            yield return Talk("Kell", Prefer("It's your choice"), Shot9, "T-9-2", "The Inquisitor says the Ashen");

            // The end screen, for a story that gave the proof to Lady Thorne and mended the ward.
            foreach (var flag in new[] { "flag.m6-ward-mended", "flag.m7-proof-thorne", "flag.m7-vane-arrested", "flag.m7-rook-cleared", "flag.s1-tarrow-court", "flag.s5-elsa-hidden", "flag.m7-done" })
            {
                party.Flags.Set(flag, true);
            }

            party.Flags.Set("flag.m7-proof-strength", 3);
            Crpg.Game.Story.StoryEnding.Show(party);
            yield return new WaitForSeconds(1f);
            yield return CaptureWithUi("T-9-3");
            Crpg.Game.Story.StoryEnding.Close();
        }

        private static IEnumerator Shot9(string name) => CaptureWithUi(name);
    }
}

#endif
