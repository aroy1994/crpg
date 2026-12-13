#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using Crpg.Game.Exploration;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>V-1: Silverdell's life: the market at midday, the Diggings at dusk, the town at night.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator V1_LifeInSilverdell()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            GameSession.Clear();
#else
            NUnit.Framework.Assert.Ignore("Editor only.");
            yield break;
#endif
            StoryDirector.BanterOn = false;
            var party = TownLifeSceneTests.TownAt(12);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);

            // The market at midday: stallholders at work, shoppers between the stalls.
            Warp(new Vector3(-2f, 0f, -3f));
            yield return new WaitForSeconds(3f);
            StopTalk();
            Look(new Vector3(2f, 0f, -8f), 16f);
            Object.FindAnyObjectByType<AmbientBarks>().SayNow();
            yield return new WaitForSeconds(0.6f);
            yield return CaptureWithUi("V-1-1");

            // The Diggings at dusk: miners coming off shift, lamps and windows lit, smoke from the shacks.
            party.Clock.Advance(TimeOfDay.MinutesUntilHour(party.Clock.Minutes, 19));
            Warp(new Vector3(22f, 0f, 1f));
            yield return new WaitForSeconds(4f);
            StopTalk();
            Look(new Vector3(30f, 0f, -6f), 21f);
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("V-1-2");

            // The town at night: the watch with lanterns, the tavern still lit.
            party.Clock.Advance(TimeOfDay.MinutesUntilHour(party.Clock.Minutes, 23));
            Warp(new Vector3(12f, 0f, 0f));
            yield return new WaitForSeconds(4f);
            StopTalk();
            Look(new Vector3(12f, 0f, 4f), 22f);
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("V-1-3");
            StoryDirector.BanterOn = true;
        }
    }
}

#endif
