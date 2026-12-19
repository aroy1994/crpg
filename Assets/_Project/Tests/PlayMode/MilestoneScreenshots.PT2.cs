#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// PT-2 (owner playtest 0.1.10-s4, items 7 to 9): Coombs at the mine mouth by the fire, the adit with Coombs at the
    /// face, and waking in the deep gallery with the way back sealed.
    /// </summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator PT2_TheOpeningGoesInBeforeTheBlast()
        {
            GameSession.Clear();
            GameSession.NewGame(ContentSource.Registry.Get<Crpg.Data.BuildData>("build.quickstart-fighter").Clone());
            GameSession.BeginNewGame();
            yield return OpeningSceneTests.WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Opening && Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>() != null, "the opening");
            HeroPointQuiet.ForSceneParty();
            yield return OpeningSceneTests.Talk("the opening's first lines", OpeningSceneTests.Prefer());

            // PT-2-1: Coombs waiting at the mine mouth, the camp fire behind (the runner walking up).
            OpeningSceneTests.Warp(new Vector3(-19.8f, 0f, -0.5f));
            Look(new Vector3(-15f, 0.8f, 1f), 11f);
            yield return new WaitForSeconds(2f);
            yield return ShadersReady();
            yield return CaptureJpg("PT-2-1");

            // PT-2-2 and PT-2-3: down the adit to Coombs at the face, then waking in the deep gallery, the way back sealed.
            yield return OpeningSceneTests.ThroughTheBlast(PT2Shot, checks: true, inAdit: PT2InTheAdit);
        }

        private static IEnumerator PT2InTheAdit()
        {
            OpeningSceneTests.Warp(new Vector3(47f, 0f, 38f));
            Look(new Vector3(53f, 0.8f, 38f), 12f);
            yield return new WaitForSeconds(1.5f);
            yield return CaptureJpg("PT-2-2");
        }

        private static IEnumerator PT2Shot(string name)
        {
            Assert.AreEqual("gallery", name);
            yield return CaptureJpg("PT-2-3");
        }
    }
}

#endif
