#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>T-1: a building fading in front of the party in Silverdell, and difficult terrain in the mine.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator T1_FadingWallsAndMineTerrain()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            Crpg.Unity.Session.GameSession.Clear();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return WallFadingTests.Open("Silverdell");
            var chapel = WallFadingTests.HidePartyBehind("Chapel of St. Wendel", 6f);
            Object.FindAnyObjectByType<IsometricCameraRig>().Distance = 28f;
            yield return new WaitForSeconds(2f);
            Assert.Greater(chapel.Fade, 0.5f);
            yield return CaptureWithUi("T-1-1");

            // The tunnel east of the entrance: the fallen-rock scree, lit by two torches, well away from the vermin.
            yield return WallFadingTests.Open("Mine_UpperWorkings");
            var exploration = Object.FindAnyObjectByType<ExplorationController>();
            var views = exploration.PartyViews.ToArray();
            for (var i = 0; i < views.Length; i++)
            {
                views[i].Agent.Warp(new Vector3(18f + (i * 1.3f), 0f, (i % 2) - 0.5f));
            }

            GiveTorch(exploration, views[0]);
            GiveTorch(exploration, views[3]);
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            rig.LookAt(new Vector3(22f, 0f, 0f));
            rig.Distance = 16f;
            exploration.Tick();
            yield return new WaitForSeconds(2f);
            yield return CaptureWithUi("T-1-2");

            yield return WallFadingTests.Open("Mine_DeepWorks");
            exploration = Object.FindAnyObjectByType<ExplorationController>();
            views = exploration.PartyViews.ToArray();
            for (var i = 0; i < views.Length; i++)
            {
                views[i].Agent.Warp(new Vector3(14f + (i * 1.2f), 0f, (i % 2) - 0.5f));
            }

            GiveTorch(exploration, views[0]);
            GiveTorch(exploration, views[2]);
            rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            rig.LookAt(new Vector3(18f, 0f, 0f));
            rig.Distance = 16f;
            exploration.Tick();
            yield return new WaitForSeconds(2f);
            yield return CaptureWithUi("T-1-3");
        }

        private static void GiveTorch(ExplorationController exploration, Crpg.Unity.Combat.CombatantView view)
        {
            var torch = new Crpg.Game.Inventory.InventoryItem(Crpg.Unity.Content.ContentSource.Registry.Get<Crpg.Data.ItemData>("item.torch"));
            var member = exploration.MemberOf(view);
            member.Inventory.Grid.TryAdd(torch);
            member.Inventory.TryEquip(torch, Crpg.Game.Inventory.EquipSlot.OffHand);
        }
    }
}

#endif
