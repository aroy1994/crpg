using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Unity.Combat;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.DialogueDriver;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// M8a: the Silverdell and mine greybox. The route from town to the Breach's final chamber is walkable and the
    /// exits travel with the party, every key person can be talked to, every encounter can start, resting follows
    /// the area rules, and saves work across scenes.
    /// </summary>
    public class GreyboxSceneTests
    {
        private static string PathOf(string scene) => $"Assets/_Project/Scenes/{scene}.unity";

        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            // EE-3: these check the scene as built: everyone at their post.
            Crpg.Unity.World.NamedLife.Off = true;

            // U-1: banter (the test companions are Tobs and Vance) would hold a conversation open over a quicksave.
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            foreach (var slot in SaveService.Instance.Slots.List())
            {
                SaveService.Instance.Slots.Delete(slot);
            }

            SaveService.Instance.Slots.ResetAutosaveGap();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            Crpg.Unity.World.NamedLife.Off = false;
            Crpg.Unity.Exploration.WatchDirector.GaitOverride = null;
            GameSession.Clear();
            yield return null;
        }

        private static IEnumerator Open(string scene)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PathOf(scene), new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            HeroPointQuiet.ForSceneParty();
            yield return null;
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
        }

        private static Interactable ExitTo(string scene) =>
            Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).Single(i => i.Kind == InteractableKind.Exit && i.TargetScene == scene);

        private static PartyMember Leader => Object.FindAnyObjectByType<PartyController>().Members.First(m => m.Slot == 0);

        /// <summary>The leader can walk there: a complete NavMesh path from where they stand.</summary>
        private static void AssertWalkable(Vector3 to, string what, Vector3? from = null)
        {
            Assert.IsTrue(NavMesh.SamplePosition(to, out var target, 3f, NavMesh.AllAreas), $"{what} is off the NavMesh");
            var start = Leader.transform.position;
            if (from.HasValue)
            {
                Assert.IsTrue(NavMesh.SamplePosition(from.Value, out var near, 3f, NavMesh.AllAreas), $"the way in to {what} is off the NavMesh");
                start = near.position;
            }

            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(start, target.position, NavMesh.AllAreas, path), $"no path to {what}");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"the path to {what} is cut off");
        }

        private static IEnumerator TravelThrough(Interactable exit)
        {
            var target = exit.TargetScene;
            var oldController = Object.FindAnyObjectByType<PartyController>();
            GameSession.Travel(exit.TargetScene, exit.TargetSpawn);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == target && Object.FindAnyObjectByType<PartyController>() != null
                && Object.FindAnyObjectByType<PartyController>() != oldController, $"arriving in {target}");
            yield return null;
            yield return null;
            var spawn = Object.FindObjectsByType<SpawnPoint>(FindObjectsInactive.Exclude).Single(s => s.Id == exit.TargetSpawn);
            Assert.Less(Vector3.Distance(Leader.transform.position, spawn.transform.position), 2.5f, $"the party arrives at {spawn.Id}");
        }

        [UnityTest]
        public IEnumerator TheRoute_FromSilverdell_DownToTheFinalChamber_AndBack()
        {
            // A real game (the stand-in test party never autosaves).
            GameSession.NewGame(Crpg.Unity.Content.ContentSource.Registry.Get<Crpg.Data.BuildData>("build.hero").Clone(), withTestCompanions: true);
            yield return Open(SceneNames.Silverdell);
            yield return OpenTheMineGate();
            var party = GameSession.PartyForScene();

            var hops = new[] { SceneNames.MineUpperWorkings, SceneNames.MineDeepWorks, SceneNames.MineBreach };
            foreach (var next in hops)
            {
                var exit = ExitTo(next);
                AssertWalkable(exit.transform.position, $"the exit to {next} in {SceneManager.GetActiveScene().name}");
                yield return TravelThrough(exit);
                Assert.AreSame(party, GameSession.PartyForScene(), "the same party travels on");
                Assert.AreEqual(4, Object.FindAnyObjectByType<PartyController>().Members.Count(m => m.gameObject.activeSelf));
            }

            var final = Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).Single(m => m.EncounterId == "encounter.breach-vigil-final");
            AssertWalkable(final.transform.position + new Vector3(-6f, 0f, 0f), "the final chamber");

            // Arriving autosaves.
            yield return WaitFor(() => SaveService.Instance.Slots.List().Any(s => s.Kind == Crpg.Game.Saves.SaveKind.Auto), "an arrival autosave");

            // And the way back up works.
            yield return TravelThrough(ExitTo(SceneNames.MineDeepWorks));
            yield return TravelThrough(ExitTo(SceneNames.MineUpperWorkings));
            yield return TravelThrough(ExitTo(SceneNames.Silverdell));
            Assert.AreSame(party, GameSession.PartyForScene());
        }

        /// <summary>T-4: the mine gate opens once two M2 leads are done; route tests skip ahead.</summary>
        private static IEnumerator OpenTheMineGate()
        {
            GameSession.PartyForScene().Flags.Set("flag.m2-leads-done", true);
            GameSession.PartyForScene().Flags.Set("flag.m2-entered-mine", true);

            // T-5: the shaft down is shored after M4 and the crack opens after M5; the story beats on the way are done.
            foreach (var flag in new[] { "flag.m4-done", "flag.m5-done", "flag.m3-miners-found", "flag.m3-tobs-found", "flag.m5-vettel-met",
                "flag.m6-entered", "flag.m6-fragment-offered", "flag.m6-vigil-met", "flag.m6-horror-seen" })
            {
                GameSession.PartyForScene().Flags.Set(flag, true);
            }

            yield return null;
        }

        private static readonly string[] ScenesWithBooks =
        {
            SceneNames.Silverdell, SceneNames.Chapel, SceneNames.MineUpperWorkings, SceneNames.MineDeepWorks, SceneNames.MineBreach,
        };

        /// <summary>Z-5: every lore text placed in a scene stands where the party can walk up to it.</summary>
        [UnityTest]
        public IEnumerator EveryLoreText_CanBeWalkedTo([ValueSource(nameof(ScenesWithBooks))] string scene)
        {
            yield return Open(scene);
            var party = GameSession.PartyForScene();
            party.Flags.Set("flag.rook-arrived", true);
            party.Flags.Set("flag.vance-arrived", true);
            yield return null;
            var texts = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude)
                .Where(i => i.Kind == InteractableKind.Talk && i.YarnNode != null && i.YarnNode.StartsWith("Book_")).ToList();
            Assert.IsNotEmpty(texts, $"{scene} has lore texts");
            foreach (var text in texts)
            {
                // FF-6: a book on a home's shelf is reached through the home's door (a step through, not a walk).
                var home = Crpg.Unity.World.HomeInterior.At(text.transform.position);
                var door = home == null ? null : Object.FindObjectsByType<Crpg.Unity.World.HomeDoor>(FindObjectsInactive.Exclude).FirstOrDefault(d => d.LeadsOut && d.HomeId == home.HomeId);
                if (home != null)
                {
                    Assert.IsNotNull(door, $"{text.DisplayName} is in a home with a way out");
                    AssertWalkable(text.transform.position, $"{text.DisplayName} ({text.YarnNode}) in {scene}", door.transform.position);
                    continue;
                }

                AssertWalkable(text.transform.position, $"{text.DisplayName} ({text.YarnNode}) in {scene}");
            }
        }

        [UnityTest]
        public IEnumerator EveryKeyPerson_CanBeTalkedTo_AndLateArrivalsWaitForTheirFlag()
        {
            yield return Open(SceneNames.Silverdell);
            yield return OpenTheMineGate();
            var party = GameSession.PartyForScene();
            var gates = Object.FindObjectsByType<FlagGate>(FindObjectsInactive.Exclude).Where(g => g.FlagId == "flag.rook-arrived" || g.FlagId == "flag.vance-arrived").ToArray();
            // Z-5: the Collegium's notice goes up with Vance, so three things wait: Rook, Vance and the notice.
            Assert.AreEqual(3, gates.Length);
            Assert.IsTrue(gates.All(g => !g.Showing), "Rook and Vance haven't arrived yet");

            party.Flags.Set("flag.rook-arrived", true);
            party.Flags.Set("flag.vance-arrived", true);

            // T-4: keep the story triggers (Rook stopping the player) out of this walk round the people.
            party.Flags.Set("flag.m2-rook-questioned", true);
            yield return null;
            Assert.IsTrue(gates.All(g => g.Showing));

            var people = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).Where(i => i.Kind == InteractableKind.Talk && i.DisplayName != "Townsperson" && i.DisplayName != "Compact Digger" && i.YarnNode != "Silverdell_Townsfolk" && !i.YarnNode.StartsWith("Read_") && !i.YarnNode.StartsWith("Book_") && !i.YarnNode.StartsWith("Found_") && i.GetComponent<Crpg.Unity.World.ActivitySpot>() == null).ToList();
            var expected = new[]
            {
                "Lady Elinor Thorne", "Brunna Ironvein", "Master Osric Penn", "Sir Garrick Vane", "Father Tobin", "Captain Hale",
                "Inquisitor Rook", "Magister Aurelian Vance", "Master Ludo Brack", "Hettie Larch",
                "Hester Coombs", "Gerta Stone", "Old Hamm",
                "Brother Kell", "Pratt", "Jem Tarrow", "Penn's Back Room", "Brother Osgood", "Will Thatcher", "Tithe Claim",
                // 4c fix 5: S3's last resort.
                "Goodwife Agna Pike",
            };
            CollectionAssert.AreEquivalent(expected, people.Select(p => p.DisplayName));

            var panel = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>().Dialogue;
            var dialogue = Object.FindAnyObjectByType<DialogueController>();
            foreach (var person in people)
            {
                AssertWalkable(person.transform.position + (person.transform.forward * -1.5f), person.DisplayName);
                Reset(panel);
                dialogue.StartConversation(person.YarnNode, person.DisplayName);
                yield return WaitFor(() => panel.IsWaitingOnLine && panel.LineCount > 0, $"{person.DisplayName}'s line");
                StringAssert.DoesNotContain("Placeholder", panel.Text, $"T-4: {person.DisplayName} has a real conversation");
                yield return OpeningSceneTests.Talk(person.DisplayName, new string[0]);
            }

            Assert.IsNotNull(Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).SingleOrDefault(i => i.Kind == InteractableKind.Camp), "the Grey Company campfire");
        }

        private static IEnumerable<object[]> Encounters()
        {
            yield return new object[] { SceneNames.MineUpperWorkings, "encounter.mine-vermin-nest" };
            yield return new object[] { SceneNames.MineUpperWorkings, "encounter.mine-saboteurs" };
            yield return new object[] { SceneNames.MineDeepWorks, "encounter.mine-flooded-gallery" };
            yield return new object[] { SceneNames.MineDeepWorks, "encounter.mine-banner-hideout" };
            yield return new object[] { SceneNames.MineBreach, "encounter.breach-touched" };
            yield return new object[] { SceneNames.MineBreach, "encounter.breach-vigil-final" };
            yield return new object[] { SceneNames.MineBreach, "encounter.breach-touched-horror" };
        }

        [UnityTest]
        public IEnumerator EveryEncounter_CanStart([ValueSource(nameof(Encounters))] object[] encounter)
        {
            var scene = (string)encounter[0];
            var encounterId = (string)encounter[1];
            yield return Open(scene);
            var combat = Object.FindAnyObjectByType<CombatController>();
            var marker = Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).Single(m => m.EncounterId == encounterId);
            Assert.IsFalse(marker.Dormant);
            var parley = marker.Parley;
            if (parley)
            {
                // T-5/T-6: the story beat that opens the talk is the M5 and M6 tests' job.
                GameSession.PartyForScene().Flags.Set("flag.m5-vettel-met", true);
                GameSession.PartyForScene().Flags.Set("flag.m6-vigil-met", true);
                GameSession.PartyForScene().Flags.Set("flag.m6-horror-seen", true);
            }

            // Other encounters nearby (the Breach is compact) would spot the party first; this test is about one encounter.
            foreach (var other in Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).Where(m => m != marker))
            {
                other.gameObject.SetActive(false);
            }

            // Walk in until they see the party. GG-0: the watchers hear the party walking about, come to look and pin it down.
            Crpg.Unity.Exploration.WatchDirector.GaitOverride = Crpg.Game.Sneaking.Gait.Walk;
            var approach = marker.transform.position + new Vector3(-4f, 0f, 0f);
            AssertWalkable(approach, encounterId);
            NavMesh.SamplePosition(approach, out var hit, 3f, NavMesh.AllAreas);
            foreach (var member in Object.FindAnyObjectByType<PartyController>().Members)
            {
                member.Agent.Warp(hit.position + new Vector3(-0.8f * member.Slot, 0f, 0f));
            }

            if (parley)
            {
                // T-5: a crew waiting to talk doesn't attack on sight; attacking them (a click) starts the fight.
                yield return new WaitForSeconds(1.5f);
                Assert.IsFalse(combat.InCombat, encounterId + " waits to talk");
                combat.StartCombat("The party attacks.", marker);
            }

            yield return WaitFor(() => combat.InCombat, $"{encounterId} to start", 15f);
            Crpg.Unity.Exploration.WatchDirector.GaitOverride = null;
            var figures = marker.GetComponentsInChildren<CombatantView>().Where(v => v.gameObject.activeInHierarchy).ToList();
            Assert.IsNotEmpty(figures);
            Assert.IsTrue(figures.All(f => combat.Encounter.Combatants.Contains(f.Combatant)), "the encounter's creatures are in the fight");
            var others = combat.Views.Where(v => v.Side == Crpg.Game.Combat.CombatSide.Enemies && v.GetComponentInParent<EncounterMarker>() != marker).ToList();
            Assert.IsTrue(others.All(v => !combat.Encounter.Combatants.Contains(v.Combatant)), "other encounters in the scene wait their turn");
        }

        [UnityTest]
        public IEnumerator Resting_InTownOnlyAtTheLuckyStrike_AndInTheMine()
        {
            yield return Open(SceneNames.Silverdell);
            yield return OpenTheMineGate();
            Assert.IsEmpty(Object.FindAnyObjectByType<Crpg.UI.Combat.CombatHud>().SceneHint, "B-1: no test-scene hint line in Silverdell");
            var exploration = Object.FindAnyObjectByType<ExplorationController>();
            var views = exploration.PartyViews.ToArray();
            void PutAt(Vector3 at)
            {
                for (var i = 0; i < views.Length; i++)
                {
                    NavMesh.SamplePosition(at + new Vector3(i * 0.8f, 0f, 0f), out var hit, 3f, NavMesh.AllAreas);
                    views[i].Agent.Warp(hit.position);
                }

                exploration.Tick();
            }

            PutAt(new Vector3(-32f, 0f, -6f));
            Assert.AreEqual("area.silverdell-old-dell", exploration.CurrentArea.Id);
            Assert.IsNotNull(exploration.WhyCantRest, "no resting on the village green");
            PutAt(new Vector3(15.5f, 0f, 9.5f));
            Assert.AreEqual("area.lucky-strike", exploration.CurrentArea.Id);
            Assert.IsNull(exploration.WhyCantRest);
            PutAt(new Vector3(0f, 0f, -30f));
            Assert.AreEqual("area.silverdell-outskirts", exploration.CurrentArea.Id);
            Assert.IsNotNull(exploration.WhyCantRest, "no resting on the open road");
            PutAt(new Vector3(26f, 0f, -27f));
            Assert.AreEqual("area.grey-company-camp", exploration.CurrentArea.Id);
            Assert.IsNull(exploration.WhyCantRest, "B-1: the Grey Company camp is a rest spot");

            yield return Open(SceneNames.MineUpperWorkings);
            exploration = Object.FindAnyObjectByType<ExplorationController>();
            exploration.Tick();
            Assert.AreEqual("area.mine-upper-workings", exploration.CurrentArea.Id);
            Assert.AreEqual(Crpg.Game.Exploration.LightLevel.Darkness, exploration.LightAt(new Vector3(26f, 0f, 0f), false), "the mine is dark away from its lamps");
            Assert.IsNull(exploration.WhyCantRest);
        }

        [UnityTest]
        public IEnumerator Saves_WorkAcrossScenes()
        {
            GameSession.NewGame(Crpg.Unity.Content.ContentSource.Registry.Get<Crpg.Data.BuildData>("build.hero").Clone(), withTestCompanions: true);
            yield return Open(SceneNames.Silverdell);
            yield return OpenTheMineGate();
            var service = SaveService.Instance;
            yield return TravelThrough(ExitTo(SceneNames.MineUpperWorkings));
            var party = GameSession.PartyForScene();
            party.Flags.Set("flag.test-gate-opened", true);
            var spot = Leader.transform.position + new Vector3(3f, 0f, 1f);
            Leader.Agent.Warp(spot);
            yield return null;

            service.QuickSave();
            yield return WaitFor(() => service.Slots.Quicksave() != null, "the quicksave");
            yield return TravelThrough(ExitTo(SceneNames.Silverdell));
            party.Flags.Set("flag.test-gate-opened", false);

            var oldController = Object.FindAnyObjectByType<PartyController>();
            Assert.IsNull(service.Load(service.Slots.Quicksave()));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.MineUpperWorkings && Object.FindAnyObjectByType<PartyController>() != null
                && Object.FindAnyObjectByType<PartyController>() != oldController, "loading back into the Upper Workings");
            yield return null;
            yield return null;

            Assert.IsTrue(GameSession.PartyForScene().Flags.GetBool("flag.test-gate-opened"));
            Assert.Less(Vector3.Distance(spot, Leader.transform.position), 0.6f, "the leader is back where they stood");
        }
    }
}
