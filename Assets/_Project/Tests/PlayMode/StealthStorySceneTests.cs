using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Sneaking;
using Crpg.Unity.Content;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.MainQuestTownSceneTests;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// GG-4: each stealth route through the story plays to its end, and the journal shows it as the alternative:
    /// Penn's ledger after hours, listening under Vane's window, Fletch's tent and tally, creeping into Vettel's
    /// hideout unseen, and the Ashen inquisitor catching the Mark at night.
    /// </summary>
    public class StealthStorySceneTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            StoryDirector.BanterOn = true;
            SneakMode.On = false;
            WatchDirector.GaitOverride = null;
            GameSession.Clear();
            yield return null;
        }

        private static PartyState InTown(int hour)
        {
            var party = BreachStorySceneTests.IntoTheBreach();
            foreach (var flag in new[] { "flag.m4-vane-visited", "flag.m4-vane-refused", "flag.m4-rook-noticed", "flag.m2-rook-questioned", "flag.m6-corvin-rite", "flag.m2-lead-brunna", "flag.m2-lead-penn", "flag.m2-paid-company" })
            {
                party.Flags.Set(flag, true);
            }

            party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, hour));
            return party;
        }

        private static void Dice(int face) => Object.FindAnyObjectByType<DialogueController>().Api.Dice = new ExplorationSceneTests.FixedDice(face);

        private static IEnumerator Play(string node, params string[] preferred)
        {
            StoryDirector.Instance.Queue(node);
            yield return Talk(node, Prefer(preferred));
        }

        private static bool ObjectiveDone(PartyState party, string quest, string objective) =>
            party.Quests.Objectives(quest).Any(o => o.objective.Id == objective && o.done);

        [UnityTest]
        public IEnumerator PennsLedger_AfterHours_WhileSneaking_AndPennBlamesHisClerk()
        {
            var party = InTown(10);
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            Dice(20);
            yield return Play("Silverdell_LudoBrack", "get proof");
            Assert.AreEqual("active", party.Quests.StateOf("quest.s2-paper-debts"));
            Assert.IsTrue(party.Quests.Objectives("quest.s2-paper-debts").Any(o => o.objective.Id == "night"), "the journal shows the night route");
            party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, 22));
            SneakMode.On = true;
            yield return Play("S2_Desk", "Work the drawer open in the dark");
            Assert.IsTrue(party.Flags.GetBool("flag.gg4-ledger-night"));
            Assert.IsTrue(party.Flags.GetBool("flag.s2-ledger-taken"));
            Assert.IsTrue(ObjectiveDone(party, "quest.s2-paper-debts", "night") || party.Quests.StageOf("quest.s2-paper-debts") == "penn");
            yield return Play("S2_Penn", "Lady Thorne");
            Assert.IsTrue(party.Flags.GetBool("flag.s2-penn-exposed"), "the route plays on to its end");
        }

        [UnityTest]
        public IEnumerator ListeningUnderVanesWindow_AfterDark_TeachesWhatTheMarkWould()
        {
            var party = InTown(21);
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            StealthStoryDirector.Instance.CheckNow();
            var spot = StealthStoryDirector.Instance.SpotOf("listen-vane");
            Assert.IsNotNull(spot, "the window is there to listen at after nine");
            Assert.IsTrue(party.Quests.Progress("quest.unwritten-door").Entries.Any(e => e.Text.Contains("under the window")), "the journal shows the route");
            yield return Play("GG4_ListenVane");
            Assert.IsFalse(party.Flags.GetBool("flag.gg4-heard-vane"), "not sneaking: no listening");
            SneakMode.On = true;
            yield return Play("GG4_ListenVane");
            Assert.IsTrue(party.Flags.GetBool("flag.gg4-heard-vane"));
            Assert.IsTrue(party.Flags.GetBool("flag.m4-harrow-whispered"), "Harrow and the powder, learned without the Mark");
        }

        [UnityTest]
        public IEnumerator FletchsTent_GivesUpTheTally_AndFletchGoesQuietly()
        {
            var party = InTown(23);
            party.Add(ContentSource.Registry.Get<BuildData>("build.tobs").Clone());
            party.Flags.Set("flag.c2-started", true);
            party.Flags.Set("flag.c2-doors-done", true);
            party.Quests.BanterSeen.Add("banter.c2-start");
            if (party.Quests.StatusOf("quest.c2-what-we-buried") == Crpg.Game.Story.QuestStatus.NotStarted)
            {
                party.Quests.Start("quest.c2-what-we-buried");
            }

            // Following him home is the director's (kept near, sneaking, unnoticed, while he walks); here he's been followed.
            party.Flags.Set("flag.gg4-fletch-followed", true);
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            StealthStoryDirector.Instance.CheckNow();
            Assert.IsNotNull(StealthStoryDirector.Instance.SpotOf("fletch-tent"), "his tent, once followed there");
            Dice(20);
            SneakMode.On = true;
            yield return Play("GG4_FletchTent", "Feel under the blanket");
            Assert.IsTrue(party.Flags.GetBool("flag.gg4-fletch-tally-taken"));
            Assert.IsTrue(ObjectiveDone(party, "quest.c2-what-we-buried", "follow-fletch"));
            yield return Play("C2_Fletch", "under your blanket");
            Assert.IsTrue(party.Flags.GetBool("flag.c2-fletch-tally-shown"));
            Assert.IsTrue(party.Flags.GetBool("flag.m5-tobs-witness"), "a witness for M7, as with testifying");
            Assert.IsTrue(party.Flags.GetBool("flag.c2-done"));
        }

        [UnityTest]
        public IEnumerator TheHideout_CreptIntoUnseen_GivesVettelNoChoice()
        {
            var party = MineAtDeepWorks();
            yield return Go(SceneNames.MineDeepWorks, "deep.from-upper");
            Dice(20);
            ExplorationController.Instance.Roller = new ExplorationSceneTests.FixedDice(20);
            SneakMode.On = true;
            WatchDirector.GaitOverride = Gait.Sneak;
            // Close to the crew, short of the talk's trigger.
            Warp(Walkable(new Vector3(62.5f, 0f, 2f)));
            yield return new WaitForSeconds(1.5f);
            StealthStoryDirector.Instance.CheckNow();
            var marker = Object.FindObjectsByType<Crpg.Unity.Combat.EncounterMarker>(FindObjectsSortMode.None).FirstOrDefault(m => m.EncounterId == "encounter.mine-banner-hideout");
            var leaderAt = Object.FindAnyObjectByType<PartyController>().Members[0].transform.position;
            var seen = marker == null ? "no marker" : string.Join("; ", marker.GetComponentsInChildren<Crpg.Unity.Combat.CombatantView>().Select(v => v.name + " " + v.gameObject.activeInHierarchy + " " + v.transform.position + " " + WatchDirector.Instance.StateOf(v)));
            Assert.IsTrue(party.Flags.GetBool("flag.gg4-hideout-unseen"), "crept up unseen: leader " + leaderAt + " / " + seen);
            Warp(Walkable(new Vector3(68f, 0f, 0f)));
            yield return Talk("Vettel", Prefer("Think what else you'd miss"));
            Assert.IsTrue(party.Flags.GetBool("flag.m5-vettel-peaceful") || party.Flags.GetBool("flag.m5-vettel-custody"), "she gives up");
            Assert.IsTrue(ObjectiveDone(party, "quest.unwritten-door", "slip-in"));
        }

        [UnityTest]
        public IEnumerator TheAshen_AtNight_CatchTheMark_UnlessItsHidden()
        {
            var party = InTown(21);
            party.Standing.Set(Crpg.Game.Story.StandingIds.Mark, party.Standing.Settings.MarkStages[1].Min, "test");
            Assert.IsTrue(party.MarkVisible, "the Mark shows");
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            Dice(1);
            var rook = NamedLife.Everyone.FirstOrDefault(l => l != null && l.Person != null && l.Person.Id == "person.matthias-rook");
            Assert.IsNotNull(rook, "Rook walks the streets after dark");
            WatchDirector.Instance.WatcherOf(rook).Force(AlertState.Alert, Time.time);
            StealthStoryDirector.Instance.CheckNow();
            yield return Talk("the Ashen", Prefer("Walk away"));
            Assert.IsTrue(party.Flags.GetBool("flag.gg4-ashen-saw-mark"));
        }

        private static PartyState MineAtDeepWorks()
        {
            var party = AfterTheOpening();
            foreach (var flag in new[] { "flag.m2-thorne-met", "flag.m2-leads-done", "flag.m2-entered-mine", "flag.rook-arrived", "flag.m3-done", "flag.m4-started", "flag.m4-vance-met", "flag.m4-vane-visited", "flag.m4-dreamt", "flag.m4-done" })
            {
                party.Flags.Set(flag, true);
            }

            party.Quests.SetStage("quest.unwritten-door", "deep-works");
            return party;
        }

        private static Vector3 Walkable(Vector3 at)
        {
            Assert.IsTrue(NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas), "walkable near " + at);
            return hit.position;
        }
    }
}
