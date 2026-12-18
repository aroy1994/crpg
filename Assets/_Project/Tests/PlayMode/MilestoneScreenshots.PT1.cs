#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>PT-1 (owner playtest of 0.1.9): the opening's camp fire, and the Mark's frost effect in a dream.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator PT1_CampFireAndMarkFrost()
        {
            // PT-1-1: the camp fire by the tracks at dusk.
            GameSession.Clear();
            yield return MainQuestTownSceneTests.Go(SceneNames.Opening, SceneNames.NewGameSpawn);
            OpeningSceneTests.Warp(new Vector3(-26f, 0f, -1f));
            Look(new Vector3(-22f, 0.6f, 2f), 9f);
            // Long enough for the flames, sparks and smoke to fill out.
            yield return new WaitForSeconds(3f);
            Assert.IsNotNull(GameObject.Find("Camp Fire"), "the opening's camp fire");
            yield return ShadersReady();
            yield return CaptureJpg("PT-1-1");

            // PT-1-2: the Mark's frost and greying, held as in a dream.
            Crpg.Unity.Story.MarkChill.Hold(true);
            yield return new WaitForSeconds(2.6f);
            Assert.Greater(Crpg.Unity.Story.MarkChill.Amount, 0.9f, "the frost has fully crept in");
            yield return CaptureJpg("PT-1-2");
            Crpg.Unity.Story.MarkChill.Hold(false);
        }
    }
}

#endif
