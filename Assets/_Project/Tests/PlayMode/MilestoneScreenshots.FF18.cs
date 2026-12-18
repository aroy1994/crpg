#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Crpg.Game.World;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    public partial class MilestoneScreenshots
    {
        /// <summary>
        /// FF-18: the r3 pieces from the game camera under the scene's light: the lychgate and St. Corvin's shrine, the
        /// Larch children's toys, a street lamp lit at night (its panes glow, by day dark) and the new ground cover in
        /// Old Dell's fields, and the hinged field gate. Also checks the swaps: the lychgate stands, the open shutters show when it isn't raining.
        /// </summary>
        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator FF18_R3Pieces()
        {
            var shots = new[]
            {
                (at: new Vector3(-12.7f, 0f, 34f), hour: 11, shot: "FF-18-1"),
                (at: new Vector3(-16.5f, 0f, 2.6f), hour: 10, shot: "FF-18-2"),
                (at: new Vector3(-24.5f, 0f, 1.8f), hour: 21, shot: "FF-18-3"),
                (at: new Vector3(-30f, 0f, 52f), hour: 15, shot: "FF-18-4"),
                (at: new Vector3(-35.5f, 0f, 10.5f), hour: 9, shot: "FF-18-5"),
            };
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            StoryDirector.BanterOn = false;
            Crpg.Unity.Settings.OptionsService.Current.Gameplay.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Hints = false;
            DeveloperMode.Override = false;
            try
            {
                var first = true;
                foreach (var s in shots)
                {
                    GameSession.Clear();
                    MainQuestTownSceneTests.AfterTheOpening();
                    var party = GameSession.Party;
                    party.WeatherOverride = WeatherKind.Clear;
                    party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, s.hour));
                    yield return MapSceneTests.Arrive(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
                    yield return new WaitForSeconds(1f);
                    OpeningSceneTests.Warp(s.at);
                    yield return new WaitForSeconds(3f);
                    if (first)
                    {
                        Assert.IsNotNull(GameObject.Find("lychgate"), "the r3 lychgate stands in the graveyard wall");
                        Assert.IsNull(GameObject.Find("Lychgate Roof"), "the stand-in roof is gone");
                        var touch = TouchDirector.Instance;
                        Assert.IsNotNull(touch);
                        touch.Refresh();
                        var open = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.name.StartsWith("house_shutters_open") || (r.transform.parent != null && r.transform.parent.name.StartsWith("house_shutters_open"))).ToList();
                        Assert.IsNotEmpty(open, "open shutters beside the closed pairs");
                        Assert.IsTrue(open.All(r => r.enabled), "with no rain the open pair shows");
                        Assert.IsFalse(touch.ShuttersClosed);

                        // The first picture of a run can come out blank: a warm-up, thrown away.
                        yield return ShadersReady();
                        yield return CaptureJpg("FF-18-0");
                        System.IO.File.Delete(System.IO.Path.Combine(Folder, "FF-18-0.jpg"));
                        first = false;
                    }

                    var glass = Object.FindObjectsByType<LampGlass>(FindObjectsSortMode.None).ToList();
                    Assert.IsNotEmpty(glass, "lamps with panes");
                    if (s.hour == 21)
                    {
                        Assert.IsTrue(glass.Any(g => g.Lit), "a street lamp's panes glow at night");
                    }
                    else if (s.hour == 11)
                    {
                        Assert.IsTrue(glass.Where(g => g.name.StartsWith("lantern_post")).All(g => !g.Lit), "the street lamps are dark by day");
                    }

                    yield return ShadersReady();
                    yield return CaptureJpg(s.shot);
                    Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(Folder, s.shot + ".jpg")), s.shot);
                }
            }
            finally
            {
                DeveloperMode.Override = null;
                StoryDirector.BanterOn = true;
            }
        }
    }
}
#endif
