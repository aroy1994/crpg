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
    /// <summary>T-2: the Blender prop kit in the four story scenes, from the game camera.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator T2_PropKitAndWorldDressing()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            Crpg.Unity.Session.GameSession.Clear();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            // Old Dell: the manor, the chapel and the green at dusk.
            yield return Frame("Silverdell", new Vector3(-33f, 0f, -1f), new Vector3(-34f, 0f, 9f), 34f, torches: false);
            yield return CaptureWithUi("T-2-1");

            // The Diggings: the Lucky Strike and the market.
            yield return Frame("Silverdell", new Vector3(12f, 0f, 1f), new Vector3(12f, 0f, 2f), 28f, torches: false);
            yield return CaptureWithUi("T-2-2");

            // The mine gate under its headframe.
            yield return Frame("Silverdell", new Vector3(44f, 0f, 16f), new Vector3(46f, 0f, 17f), 24f, torches: false);
            yield return CaptureWithUi("T-2-3");

            // The Upper Workings: the entrance gallery by torchlight (the mine is dark by design: B-1 dims the ambient).
            yield return Frame("Mine_UpperWorkings", new Vector3(11f, 0f, -1.5f), new Vector3(12f, 0f, 0f), 12f, torches: true);
            yield return CaptureWithUi("T-2-4");

            // The Breach: shattered ward stones between the Elder arches.
            yield return Frame("Mine_Breach", new Vector3(50f, 0f, -1f), new Vector3(48f, 0f, 0f), 20f, torches: true);
            yield return CaptureWithUi("T-2-5");
        }

        private static IEnumerator Frame(string scene, Vector3 party, Vector3 look, float distance, bool torches)
        {
            yield return WallFadingTests.Open(scene);
            var exploration = Object.FindAnyObjectByType<ExplorationController>();
            var views = exploration.PartyViews.ToArray();
            for (var i = 0; i < views.Length; i++)
            {
                views[i].Agent.Warp(party + new Vector3((i % 2) * 1.2f, 0f, (i / 2) * -1.2f));
            }

            if (torches)
            {
                GiveTorch(exploration, views[0]);
                GiveTorch(exploration, views[views.Length - 1]);
            }

            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            rig.LookAt(look);
            rig.Distance = distance;
            exploration.Tick();
            yield return new WaitForSeconds(3f);
        }
    }
}

#endif
