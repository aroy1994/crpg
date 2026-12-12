using System.Collections;
using System.Linq;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Rules.Dice;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Dialogue;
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
    /// T-6: M6, the Breach. Reasoning with the Vigil (St. Corvin's rite) or fighting them; Vance's fragment taken or
    /// left; the Touched horror; mending or breaking the ward.
    /// </summary>
    public class BreachStorySceneTests
    {
        private const string Quest = "quest.unwritten-door";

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

        /// <summary>M5 done: the crack down to the Breach is open.</summary>
        internal static PartyState IntoTheBreach()
        {
            var party = AfterTheOpening();
            foreach (var flag in new[]
                     {
                         "flag.m2-thorne-met", "flag.m2-leads-done", "flag.m2-entered-mine", "flag.rook-arrived", "flag.m3-done", "flag.m4-started",
                         "flag.m4-done", "flag.m5-vettel-met", "flag.m5-evidence-found", "flag.m5-done",
                     })
            {
                party.Flags.Set(flag, true);
            }

            party.Quests.SetStage(Quest, "breach");
            return party;
        }

        private static void Dice(int face) => Object.FindAnyObjectByType<DialogueController>().Api.Dice = new FixedDice(face);

        private static IEnumerator StepInto(Vector3 at)
        {
            Assert.IsTrue(NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas), "walkable near " + at);
            foreach (var member in Object.FindAnyObjectByType<PartyController>().Members)
            {
                member.Agent.Warp(hit.position + new Vector3(0.6f * member.Slot, 0f, 0f));
            }

            yield return null;
        }

        private static bool Showing(string flagId, bool showWhen) =>
            Object.FindObjectsByType<FlagGate>(FindObjectsInactive.Include).Where(g => g.FlagId == flagId && g.ShowWhen == showWhen).All(g => g.Showing);

        private static bool Has(PartyState party, string itemId) => party.Members.Any(m => m.Inventory.AllItems.Any(i => i.Item.Id == itemId));

        [UnityTest]
        public IEnumerator TheVigilReasonedWith_TheFragmentLeft_AndTheWardMended()
        {
            var party = IntoTheBreach();
            party.Flags.Set("flag.m6-corvin-rite", true);
            party.Standing.Set(StandingIds.Mark, 20, "test: marked in M1-M5");
            party.Add(ContentSource.Registry.Get<Crpg.Data.BuildData>("build.vance").Clone());
            yield return Go(SceneNames.MineBreach, "breach.from-deep");
            Dice(20);

            yield return StepInto(new Vector3(8f, 0f, 0f));
            yield return Talk("the breach edge", Prefer());
            yield return Fight("encounter.breach-touched", true);
            Assert.IsTrue(party.Flags.GetBool("flag.m6-entered"));

            // Vance and the fragment: left in the stone.
            var vance = party.Standing.Get("companion.aurelian-vance");
            yield return StepInto(new Vector3(30f, 0f, 8.5f));
            yield return Talk("the fragment", Prefer("Leave it in the stone"));
            Assert.IsFalse(party.Flags.GetBool("flag.ward-fragment-taken"));
            Assert.AreEqual(vance - 5, party.Standing.Get("companion.aurelian-vance"));
            Assert.IsTrue(Has(party, "item.vance-notes"), "R16");

            // An inscription, rendered through Vance.
            StoryDirector.Instance.Queue("M6_Inscription_Door");
            yield return Talk("the door's rings", Prefer());

            // The Vigil: St. Corvin's words, understood.
            yield return StepInto(new Vector3(42f, 0f, 0f));
            yield return Talk("the wardens", Prefer("Read their stance", "Speak St. Corvin's words"));
            Assert.IsTrue(party.Flags.GetBool("flag.m6-vigil-reasoned"));
            Assert.IsTrue(Has(party, "item.warden-ring"), "S3's rite item");
            yield return null;
            Assert.IsFalse(Showing("flag.m6-vigil-reasoned", false), "the wardens fade");

            // The Touched horror, then the ward: mended.
            yield return StepInto(new Vector3(55f, 0f, 0f));
            yield return Talk("the horror", Prefer());
            yield return Fight("encounter.breach-touched-horror", false);
            Assert.IsTrue(party.Flags.GetBool("flag.m6-horror-beaten"));
            var mark = party.Standing.Get(StandingIds.Mark);
            yield return StepInto(new Vector3(64f, 0f, 4f));
            yield return Talk("the ward stone", Prefer("Mend the ward"));
            Assert.IsTrue(party.Flags.GetBool("flag.m6-ward-mended"));
            Assert.AreEqual(mark - 5, party.Standing.Get(StandingIds.Mark), "a rite");
            Assert.IsTrue(party.MainCharacter.Build.StoryFeats.Contains("feat.vigils-blessing"), "Vigil's Blessing");
            Assert.IsTrue(party.Flags.GetBool("flag.m6-done"));
            Assert.AreEqual("proof", party.Quests.StageOf(Quest));
            yield return null;
            Assert.IsTrue(Showing("flag.m6-ward-mended", true), "the ward stone shows mended");
        }

        [UnityTest]
        public IEnumerator VanceAloneGivesTheFragment_TheVigilFought_AndTheWardBroken()
        {
            var party = IntoTheBreach();
            party.Flags.Set("flag.vance-refused", true);
            party.Standing.Set(StandingIds.Mark, 20, "test: marked in M1-M5");
            yield return Go(SceneNames.MineBreach, "breach.from-deep");
            yield return StepInto(new Vector3(8f, 0f, 0f));
            yield return Talk("the breach edge", Prefer());
            yield return Fight("encounter.breach-touched", true);

            // Refused in M4, Vance came down alone: he waits at the cracked ward stone.
            Assert.IsTrue(Showing("flag.vance-refused", true));
            yield return StepInto(new Vector3(30f, 0f, 8.5f));
            yield return Talk("the fragment", Prefer("Take it. Carefully."));
            Assert.IsTrue(party.Flags.GetBool("flag.ward-fragment-taken"));
            Assert.IsTrue(party.Flags.GetBool("flag.c3-started"));

            // No way to be understood: steel.
            yield return StepInto(new Vector3(42f, 0f, 0f));
            yield return Talk("the wardens", Prefer("Draw steel"));
            yield return Fight("encounter.breach-vigil-final", false);
            Assert.IsTrue(party.Flags.GetBool("flag.m6-vigil-fought"));
            yield return StepInto(new Vector3(46f, 0f, 0f));
            yield return Talk("after the wardens", Prefer());
            Assert.IsTrue(party.Flags.GetBool("flag.m6-vigil-passed"));
            Assert.IsFalse(party.Flags.GetBool("flag.m6-vigil-reasoned"));

            yield return StepInto(new Vector3(55f, 0f, 0f));
            yield return Talk("the horror", Prefer());
            yield return Fight("encounter.breach-touched-horror", false);
            var mark = party.Standing.Get(StandingIds.Mark);
            yield return StepInto(new Vector3(64f, 0f, 4f));
            yield return Talk("the ward stone", Prefer("Break it the rest of the way"));
            Assert.IsTrue(party.Flags.GetBool("flag.m6-ward-broken"));
            Assert.AreEqual(mark + 10, party.Standing.Get(StandingIds.Mark), "a gift");
            Assert.IsTrue(party.Flags.GetBool("flag.m6-done"));
        }
    }
}
