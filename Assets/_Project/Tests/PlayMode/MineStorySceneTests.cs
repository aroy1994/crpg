using System.Collections;
using System.Linq;
using Crpg.Game.Party;
using Crpg.Rules.Dice;
using Crpg.Unity.Combat;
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
    /// T-5: the main quest in the mine. M3 (Upper Workings): the trapped miners (all, two, or left), Tobs (freed or
    /// left), the saboteurs (fled or fought), the clues and the cracked shaft. M5 (Deep Works): Vettel (talked down,
    /// bribed, or fought and then bound or let go), the evidence room, and Tobs's secret.
    /// </summary>
    public class MineStorySceneTests
    {
        private const string Quest = "quest.unwritten-door";
        private const string Tobs = "companion.tobias-underhill";

        private sealed class FixedDice : IDiceRoller
        {
            private readonly int _face;

            public FixedDice(int face) => _face = face;

            public int Roll(int sides) => System.Math.Min(_face, sides);
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            GameSession.Clear();
            yield return null;
        }

        /// <summary>M2 done: the party is going into the mine.</summary>
        private static PartyState IntoTheMine()
        {
            var party = AfterTheOpening();
            foreach (var flag in new[] { "flag.m2-thorne-met", "flag.m2-leads-done", "flag.m2-entered-mine", "flag.rook-arrived" })
            {
                party.Flags.Set(flag, true);
            }

            party.Quests.SetStage(Quest, "upper-workings");
            return party;
        }

        /// <summary>M4 done: back into the mine for the Deep Works.</summary>
        private static void AfterM4(PartyState party)
        {
            foreach (var flag in new[] { "flag.m3-done", "flag.m4-started", "flag.m4-vance-met", "flag.m4-vane-visited", "flag.m4-dreamt", "flag.m4-done" })
            {
                party.Flags.Set(flag, true);
            }

            party.Quests.SetStage(Quest, "deep-works");
        }

        private static void Dice(int face)
        {
            Object.FindAnyObjectByType<DialogueController>().Api.Dice = new FixedDice(face);
        }

        /// <summary>Walks the party into a story trigger's box (warping, as the route tests do).</summary>
        private static IEnumerator StepInto(Vector3 at)
        {
            Assert.IsTrue(NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas), "walkable near " + at);
            foreach (var member in Object.FindAnyObjectByType<PartyController>().Members)
            {
                member.Agent.Warp(hit.position + new Vector3(0.6f * member.Slot, 0f, 0f));
            }

            yield return null;
        }

        private static IEnumerator Play(string node, params string[] preferred)
        {
            StoryDirector.Instance.Queue(node);
            yield return Talk(node, preferred);
        }

        private static bool Has(PartyState party, string itemId) => party.Members.Any(m => m.Inventory.AllItems.Any(i => i.Item.Id == itemId));

        private static bool InParty(PartyState party, string companion) => party.Members.Any(m => m.Build.CompanionId == companion);

        private static bool Showing(string flagId, bool showWhen) =>
            Object.FindObjectsByType<FlagGate>(FindObjectsInactive.Include).Where(g => g.FlagId == flagId && g.ShowWhen == showWhen).All(g => g.Showing);

        [UnityTest]
        public IEnumerator AllMinersOut_TobsFreed_TheSaboteursFlee_ThenVettelTalkedDown_AndTobsForgiven()
        {
            var party = IntoTheMine();
            yield return Go(SceneNames.MineUpperWorkings, "upper.from-town");
            var clock = party.Clock.Minutes;
            Dice(20);

            // The miners: dig them all out (Athletics passes: an hour). The saboteurs use the time to get away.
            yield return StepInto(new Vector3(44f, 0f, 27f));
            yield return Talk("the trapped miners", Prefer("Dig them all out"));
            Assert.AreEqual(4, party.Flags.GetInt("flag.m3-miners-saved"));
            Assert.IsTrue(party.Flags.GetBool("flag.m3-gil-saved"));
            Assert.IsTrue(party.Flags.GetBool("flag.m3-saboteurs-fled"));
            Assert.GreaterOrEqual(party.Clock.Minutes - clock, 60, "digging takes an hour");
            Assert.IsFalse(Showing("flag.m3-saboteurs-fled", false), "the saboteurs are gone");

            // Tobs, pinned: freed, he joins.
            yield return StepInto(new Vector3(42f, 0f, -29f));
            yield return Talk("Tobs", Prefer("Hold still", "Lift the prop"));
            Assert.IsTrue(InParty(party, Tobs));
            Assert.IsTrue(party.Flags.GetBool("flag.m3-tobs-joined"));

            // Coombs's log and the cold camp's clues; then the cracked shaft ends M3.
            yield return Play("M3_CoombsSatchel");
            Assert.IsTrue(Has(party, "item.coombs-log"));
            yield return Play("M3_SearchCamp");
            Assert.IsTrue(party.Flags.GetBool("flag.m3-clues-found"));
            Assert.IsTrue(Has(party, "item.vettel-note"));
            Assert.IsFalse(Showing("flag.m4-done", true), "the shaft needs shoring until M4 is over");
            yield return StepInto(new Vector3(74f, 0f, 3f));
            yield return Talk("the cracked shaft", Prefer());
            Assert.IsTrue(party.Flags.GetBool("flag.m3-done"));

            // M5: Vettel's crew waits to talk, and doesn't attack on sight.
            AfterM4(party);
            yield return Go(SceneNames.MineDeepWorks, "deep.from-upper");
            Dice(20);
            var combat = Object.FindAnyObjectByType<CombatController>();
            yield return StepInto(new Vector3(68f, 0f, 0f));
            yield return Talk("Vettel", Prefer("How long", "Surrender to Lady Thorne"));
            Assert.IsFalse(combat.InCombat);
            Assert.IsTrue(party.Flags.GetBool("flag.m5-vettel-custody"), "a witness for M7");
            Assert.IsTrue(party.Flags.GetBool("flag.m5-vettel-peaceful"));
            yield return null;
            Assert.IsFalse(Showing("flag.m5-vettel-peaceful", false), "her crew stands down");

            // The evidence room, then Tobs's secret: forgiven.
            var approval = party.Standing.Get(Tobs);
            yield return Play("M5_Evidence", "You didn't know");
            foreach (var item in new[] { "item.blackwood-orders", "item.vane-letter", "item.banner-ledger", "item.raven-silver" })
            {
                Assert.IsTrue(Has(party, item), item);
            }

            Assert.IsTrue(party.Flags.GetBool("flag.m5-tobs-forgiven"));
            Assert.AreEqual(approval + 10, party.Standing.Get(Tobs));
            Assert.IsTrue(party.Flags.GetBool("flag.m5-done"));
            Assert.AreEqual("breach", party.Quests.StageOf(Quest));
            Assert.IsTrue(Showing("flag.m5-done", true), "the crack to the Breach opens");
        }

        [UnityTest]
        public IEnumerator MinersAndTobsLeft_SaboteursFought_ThenVettelFought_LetGo_AndTobsHeldAsLeverage()
        {
            var party = IntoTheMine();
            yield return Go(SceneNames.MineUpperWorkings, "upper.from-town");
            var compact = party.Standing.Get("faction.deepdelve-compact");

            yield return StepInto(new Vector3(44f, 0f, 27f));
            yield return Talk("the trapped miners", Prefer("Leave them"));
            Assert.IsTrue(party.Flags.GetBool("flag.m3-miners-left"));
            Assert.AreEqual(0, party.Flags.GetInt("flag.m3-miners-saved"));
            Assert.AreEqual(compact - 10, party.Standing.Get("faction.deepdelve-compact"));

            yield return StepInto(new Vector3(42f, 0f, -29f));
            yield return Talk("Tobs", Prefer("I don't trust you"));
            Assert.IsTrue(party.Flags.GetBool("flag.m3-tobs-left"));
            Assert.IsFalse(InParty(party, Tobs));

            // The saboteurs are still at their working: a fight, then the clues on them.
            yield return Play("M3_SearchCamp");
            Assert.IsFalse(party.Flags.GetBool("flag.m3-clues-found"), "not while they're standing");
            yield return Fight("encounter.mine-saboteurs", true);
            Assert.IsTrue(party.Flags.GetBool("flag.m3-saboteurs-beaten"), "the encounter's victory flag");
            yield return Play("M3_SearchCamp");
            Assert.IsTrue(party.Flags.GetBool("flag.m3-clues-found"));

            // Left in M3, Tobs waits at the Grey Company camp.
            party.Flags.Set("flag.m3-done", true);
            AfterM4(party);
            yield return Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            Assert.IsTrue(Showing("flag.m3-tobs-left", true) && Showing("flag.m3-tobs-joined", false), "Tobs by the camp fire");

            // M5: Vettel refuses (a failed Diplomacy check) and it comes to a fight; beaten, she's let go.
            yield return Go(SceneNames.MineDeepWorks, "deep.from-upper");
            Dice(1);
            yield return StepInto(new Vector3(68f, 0f, 0f));
            yield return Talk("Vettel", Prefer("You blew up", "Surrender to Lady Thorne", "Fight."));
            yield return Fight("encounter.mine-banner-hideout", false);
            Assert.IsTrue(party.Flags.GetBool("flag.m5-vettel-beaten"));
            yield return StepInto(new Vector3(70f, 0f, 2f));
            yield return Talk("Vettel, beaten", Prefer("Go. Crawl out"));
            Assert.IsTrue(party.Flags.GetBool("flag.m5-vettel-fled"));
            Assert.IsFalse(party.Flags.GetBool("flag.m5-vettel-custody"));

            // The evidence names "the halfling"; Tobs isn't here, so that waits for the camp.
            yield return Play("M5_Evidence");
            Assert.IsTrue(party.Flags.GetBool("flag.m5-tobs-named"));
            Assert.IsFalse(party.Flags.GetBool("flag.m5-tobs-resolved"));
            Assert.IsTrue(party.Flags.GetBool("flag.m5-done"));

            // At the camp: Tobs joins, the secret comes out, and the player keeps it over him.
            yield return Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return Play("Silverdell_TobsAtCamp", "This stays between us");
            Assert.IsTrue(InParty(party, Tobs));
            Assert.IsTrue(party.Flags.GetBool("flag.m5-tobs-leverage"));
            Assert.IsTrue(party.Flags.GetBool("flag.m5-tobs-resolved"));
        }

        [UnityTest]
        public IEnumerator TwoMinersOut_TobsFreed_ThenVettelBribed_AndTobsTurnedIn_OrMadeToTestify()
        {
            var party = IntoTheMine();
            yield return Go(SceneNames.MineUpperWorkings, "upper.from-town");
            yield return StepInto(new Vector3(44f, 0f, 27f));
            yield return Talk("the trapped miners", Prefer("Get the two by the gap out"));
            Assert.AreEqual(2, party.Flags.GetInt("flag.m3-miners-saved"));
            Assert.IsTrue(party.Flags.GetBool("flag.m3-gil-saved"), "Gil can testify");
            Assert.IsFalse(party.Flags.GetBool("flag.m3-saboteurs-fled"));
            yield return StepInto(new Vector3(42f, 0f, -29f));
            yield return Talk("Tobs", Prefer("What's a mucker", "Lift the prop"));
            Assert.IsTrue(InParty(party, Tobs));

            // M5: thirty crowns buys the hideout; she walks, and isn't a witness.
            party.Flags.Set("flag.m3-done", true);
            AfterM4(party);

            // Gil Haddow, saved, is back in town by the Compact hall.
            yield return Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            Assert.IsTrue(Showing("flag.m3-gil-saved", true), "Gil in town");
            yield return Play("Silverdell_GilHaddow");

            party.Purse.Add(4000);
            var copper = party.Purse.Copper;
            yield return Go(SceneNames.MineDeepWorks, "deep.from-upper");
            yield return StepInto(new Vector3(68f, 0f, 0f));
            yield return Talk("Vettel", Prefer("How long", "Thirty crowns"));
            Assert.AreEqual(copper - 3000, party.Purse.Copper);
            Assert.IsTrue(party.Flags.GetBool("flag.m5-vettel-bribed"));
            Assert.IsFalse(party.Flags.GetBool("flag.m5-vettel-custody"));

            // Tobs is made to testify.
            var approval = party.Standing.Get(Tobs);
            yield return Play("M5_Evidence", "You'll testify against Blackwood");
            Assert.IsTrue(party.Flags.GetBool("flag.m5-tobs-witness"));
            Assert.IsTrue(party.Flags.GetBool("flag.m5-tobs-witness-forced"));
            Assert.AreEqual(approval - 10, party.Standing.Get(Tobs));

            // The other way: he's turned in, and leaves the party.
            party.Flags.Set("flag.m5-tobs-resolved", false);
            yield return Play("M5_TobsSecret", "You'll answer to Lady Thorne");
            Assert.IsTrue(party.Flags.GetBool("flag.m5-tobs-turned-in"));
            Assert.IsFalse(InParty(party, Tobs));
        }
    }
}
