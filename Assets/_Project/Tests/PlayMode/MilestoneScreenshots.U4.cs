#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Unity.Combat;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>U-4: the figures that replaced the capsules: the town, a mine fight, the Vigil and the final fight.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator U4_FiguresForThePlaceholders()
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
            foreach (var flag in new[] { "flag.m4-vane-visited", "flag.m4-vane-refused", "flag.m5-done", "flag.m6-entered", "flag.m6-horror-seen" })
            {
                party.Flags.Set(flag, true);
            }

            // The town: named people in their colors (Rook, Tobin, Kell at the chapel).
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, "silverdell.chapel");
            yield return new WaitForSeconds(1.5f);
            StopTalk();
            var leader = Object.FindAnyObjectByType<PartyController>().Members.First().transform.position;
            Look(leader + new Vector3(1f, 0f, 2.5f), 14f);
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("U-4-1");
            foreach (var name in new[] { "Brother Kell", "Father Tobin", "Inquisitor Rook", "Captain Hale" })
            {
                var person = Object.FindObjectsByType<Crpg.Unity.World.Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(i => i.DisplayName == name);
                Assert.IsNotNull(person, name);
                Assert.IsNotNull(person.transform.Find("Figure"), name + " has a figure, not a capsule");
            }


            // A mine fight: the sump slime and the centipedes in the flooded gallery.
            yield return MainQuestTownSceneTests.Go(SceneNames.MineDeepWorks, "deep.from-upper");
            yield return FightAt("encounter.mine-flooded-gallery", new Vector3(-3f, 0f, 2f));
            Assert.IsTrue(Dressed("creature.sump-ooze"), "the sump slime has its body");
            yield return CaptureWithUi("U-4-2");

            // The Vigil: the wardens and the ward-frames in the ward passage.
            yield return MainQuestTownSceneTests.Go(SceneNames.MineBreach, "breach.from-deep");
            yield return FightAt("encounter.breach-vigil-final", new Vector3(-5f, 0f, 2f));
            Assert.IsTrue(Dressed("creature.vigil-warden") && Dressed("creature.vigil-armor"));
            yield return CaptureWithUi("U-4-3");

            // The final fight: the Touched horror and its ward-wraiths at the broken stone.
            yield return MainQuestTownSceneTests.Go(SceneNames.MineBreach, "breach.from-deep");
            yield return FightAt("encounter.breach-touched-horror", new Vector3(-6f, 0f, 3f));
            Assert.IsTrue(Dressed("creature.touched-horror") && Dressed("creature.ward-wraith"));
            yield return CaptureWithUi("U-4-4");
            StoryDirector.BanterOn = true;
        }

        private static bool Dressed(string creatureId) =>
            Object.FindObjectsByType<CombatantView>(FindObjectsSortMode.None).Where(v => v.ContentId == creatureId).All(v => v.Dressed);

        private static void Look(Vector3 at, float distance)
        {
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            rig.Distance = distance;
            rig.LookAt(at);
        }

        /// <summary>Puts the party beside an encounter, starts the fight and frames it.</summary>
        private static IEnumerator FightAt(string encounterId, Vector3 offset)
        {
            yield return new WaitForSeconds(1f);
            StopTalk();
            var marker = Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).Single(m => m.EncounterId == encounterId);
            Warp(marker.transform.position + offset);
            yield return new WaitForSeconds(0.5f);
            StopTalk();
            var combat = Object.FindAnyObjectByType<CombatController>();
            if (!combat.InCombat)
            {
                combat.StartCombat("The party attacks.", marker);
            }

            yield return new WaitForSeconds(1.5f);
            StopTalk();
            Look(marker.transform.position + (offset * 0.4f), 15f);
            yield return new WaitForSeconds(1f);
        }
    }
}

#endif
