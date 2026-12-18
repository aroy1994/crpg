#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Movement;
using Crpg.Game.World;
using Crpg.Unity.Combat;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    public partial class MilestoneScreenshots
    {
        /// <summary>
        /// FF-16: a fight in the valley (fog, a hanging lamp cut down), at the Burnt Mill (rain puts out torches, a barrel
        /// rolled), in the upper mine (a brazier kicked over) and in the flooded gallery (the sluice opened): each effect
        /// is checked in the scene and photographed.
        /// </summary>
        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator FF16_CombatWorld()
        {
            var fights = new[]
            {
                (scene: SceneNames.Silverdell, spawn: SceneNames.SilverdellRoadSpawn, encounter: "encounter.c1-harrow", flag: "flag.c1-duel-called", weather: WeatherKind.Fog, prop: "lamp", hour: 19, shot: "FF-16-1"),
                (scene: SceneNames.BurntMill, spawn: "burntmill.road", encounter: "encounter.s4-burnt-mill", flag: "flag.s4-fight", weather: WeatherKind.Rain, prop: "barrel", hour: 17, shot: "FF-16-2"),
                (scene: SceneNames.MineUpperWorkings, spawn: "upper.from-town", encounter: "encounter.mine-saboteurs", flag: (string)null, weather: WeatherKind.Rain, prop: "brazier", hour: 12, shot: "FF-16-3"),
                (scene: SceneNames.MineDeepWorks, spawn: "deep.from-upper", encounter: "encounter.mine-flooded-gallery", flag: (string)null, weather: WeatherKind.Clear, prop: "sluice", hour: 12, shot: "FF-16-4"),
            };
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            StoryDirector.BanterOn = false;
            Crpg.Unity.Settings.OptionsService.Current.Gameplay.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Hints = false;
            DeveloperMode.Override = false;
            try
            {
                foreach (var f in fights)
                {
                    GameSession.Clear();
                    MainQuestTownSceneTests.AfterTheOpening();
                    var party = GameSession.Party;
                    if (f.flag != null)
                    {
                        party.Flags.Set(f.flag, true);
                    }

                    party.WeatherOverride = f.weather;
                    party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, f.hour));
                    yield return MapSceneTests.Arrive(f.scene, f.spawn);
                    yield return new WaitForSeconds(1.5f);

                    var marker = Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(m => m.EncounterId == f.encounter);
                    marker.transform.SetParent(null, true);
                    marker.gameObject.SetActive(true);
                    var propView = Object.FindObjectsByType<CombatPropView>(FindObjectsSortMode.None).First(v => v.KindId == f.prop);
                    var propAt = propView.transform.position;
                    OpeningSceneTests.Warp(propAt + (Vector3.right * 1.2f));
                    yield return null;

                    if (f.shot == "FF-16-1")
                    {
                        // The first picture of a run can come out blank: a warm-up, thrown away.
                        yield return ShadersReady();
                        yield return CaptureJpg("FF-16-0");
                        Debug.Log("FF-16 warm-up saved: " + System.IO.File.Exists(System.IO.Path.Combine(Folder, "FF-16-0.jpg")) + " frame " + Time.frameCount);
                        System.IO.File.Delete(System.IO.Path.Combine(Folder, "FF-16-0.jpg"));
                    }

                    var combat = Object.FindAnyObjectByType<CombatController>();
                    combat.StartCombat("FF-16: a test fight.", marker);
                    yield return OpeningSceneTests.WaitFor(() => combat.InCombat, "the fight in " + f.scene);
                    yield return OpeningSceneTests.WaitFor(() => combat.IsPlayerTurn, "a party turn in " + f.scene, 60f);
                    var encounter = combat.Encounter;
                    var prop = encounter.Props.First(p => p.Data.Kind == f.prop);
                    var actor = encounter.Active;
                    var feet = combat.Feet;
                    // Within reach, out of its own burst (the lamp's 10 ft reach; the brazier spills away from the kicker).
                    Place(combat, actor, propAt + (Vector3.right * (prop.Kind.ReachFeet >= 10f ? 1.8f : 1.0f)));

                    // The foes stand where the thing will catch them (the lamp's and brazier's burst, the barrel's path).
                    var foes = encounter.Combatants.Where(c => !c.IsRemoved && actor.IsFoeOf(c)).ToList();
                    for (var i = 0; i < foes.Count; i++)
                    {
                        var offset = f.prop == "barrel" ? new Vector3(-1.6f - (i * 1.3f), 0f, 0.4f * i) : new Vector3((f.prop == "brazier" ? -1.2f : -0.3f) - (i * 0.45f), 0f, (i % 2) * 0.4f);
                        Place(combat, foes[i], propAt + offset);
                    }

                    yield return new WaitForSeconds(0.3f);
                    Debug.Log($"FF-16 {f.scene} weather: {encounter.Weather.Kind}, sheltered {encounter.Weather.Sheltered}, wind {encounter.Weather.StrongWind}; {encounter.Weather.Describe()}");
                    if (f.weather != WeatherKind.Clear && f.scene == SceneNames.Silverdell)
                    {
                        Assert.AreEqual(WeatherKind.Fog, encounter.Weather.Kind, "the fight has the valley's fog");
                        Assert.IsFalse(encounter.Weather.Sheltered);
                        var farFoe = foes[0];
                        var near = farFoe.Position;
                        farFoe.Position = new GroundPoint(actor.Position.X + 45f, actor.Position.Z);
                        Assert.AreEqual(5, encounter.Weather.TargetingDc(actor, farFoe), "fog hides a foe 45 ft off");
                        farFoe.Position = near;
                    }

                    if (f.scene == SceneNames.BurntMill)
                    {
                        Assert.IsTrue(encounter.Weather.DousesHandheldFlames, "rain on the mill yard");
                    }

                    if (f.scene == SceneNames.MineUpperWorkings)
                    {
                        Assert.IsTrue(encounter.Weather.Sheltered, "no rain in the mine");
                    }

                    var target = prop.Action.TargetKind == ActionTargetKind.Enemy ? ActionTarget.For(foes[0]) : ActionTarget.None;
                    Assert.IsNotEmpty(prop.Action.Preview(encounter, actor, foes[0]), "the preview says what it will do");
                    var hp = foes.Sum(c => c.Creature.HitPoints);
                    var did = combat.TryPerform(prop.Action, target, out var whyNot);
                    Assert.IsTrue(did, f.prop + ": " + whyNot);
                    yield return OpeningSceneTests.WaitFor(() => prop.Used, f.prop + " used");
                    yield return new WaitForSeconds(1.2f);
                    switch (f.prop)
                    {
                        case "lamp":
                        case "brazier":
                            Assert.IsTrue(encounter.Zones.Any(z => !z.IsOver && z.Data.TerrainTags.Contains("fire")), "burning ground");
                            Assert.IsNotNull(GameObject.Find("Burning Oil (FF-16)"), "the fire shows");
                            break;
                        case "sluice":
                            Assert.IsTrue(encounter.Zones.Any(z => !z.IsOver && z.Data.TerrainTags.Contains("water")), "flood water");
                            break;
                    }

                    Debug.Log($"FF-16 {f.scene}: {f.prop} used, foes' HP {hp} -> {foes.Sum(c => c.Creature.HitPoints)}; log: {string.Join(" / ", encounter.Log.Entries.Skip(System.Math.Max(0, encounter.Log.Entries.Count - 4)))}");
                    var rig = Object.FindAnyObjectByType<Crpg.Unity.Movement.IsometricCameraRig>();
                    rig.SetFollowTarget(null);
                    rig.LookAt(propAt);
                    yield return new WaitForSeconds(0.6f);
                    yield return ShadersReady();
                    var frame = Time.frameCount;
                    yield return CaptureJpg(f.shot);
                    Debug.Log($"FF-16 capture {f.shot}: frames {frame} -> {Time.frameCount}, timeScale {Time.timeScale}");
                    Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(Folder, f.shot + ".jpg")), f.shot + " saved");
                }
            }
            finally
            {
                DeveloperMode.Override = null;
                StoryDirector.BanterOn = true;
                GameSession.Clear();
            }
        }

        private static void Place(CombatController combat, Combatant who, Vector3 at)
        {
            if (!NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas))
            {
                return;
            }

            var view = Object.FindObjectsByType<CombatantView>(FindObjectsSortMode.None).FirstOrDefault(v => v.Combatant == who);
            if (view != null && view.Agent.isOnNavMesh)
            {
                view.Agent.Warp(hit.position);
            }

            who.Position = new GroundPoint(combat.Feet.ToFeet(hit.position.x), combat.Feet.ToFeet(hit.position.z));
        }
    }
}
#endif
