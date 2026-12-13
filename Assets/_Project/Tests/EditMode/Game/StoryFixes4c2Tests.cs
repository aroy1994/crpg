using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Dialogue;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// Batch 4c-2: the Mark adds up. Always accepting on the main quest alone ends Marked (about 50–54); never accepting
    /// stays Faint; accepting everything in the release, side quests and in-the-moment offers included, stays short of
    /// Claimed (70).
    /// </summary>
    public class StoryFixes4c2Tests
    {
        private const string Folder = "Assets/_Project/Dialogue";

        /// <summary>The main path's favor offers (one accepted choice each), by node.</summary>
        private static readonly string[] MainPathFavors =
        {
            "Silverdell_OsricPenn", "Silverdell_Rook", "M3_MarkWhisper", "M4_VaneMark", "M5_VettelMarkAgain", "M6_Fragment", "M7_CouncilMark",
        };

        private static readonly string[] MainPathGifts = { "M4_DreamAccept", "M6_Break" };

        /// <summary>Favors off the main path: S1, Vance's C3 and his confrontation.</summary>
        private static readonly string[] SideFavors = { "S1_Tarrow", "C3_Margin", "Vance_Confrontation" };

        private static string NodeBody(string title)
        {
            foreach (var file in Directory.GetFiles(Folder, "*.yarn", SearchOption.AllDirectories))
            {
                var match = Regex.Match(File.ReadAllText(file), @"title:\s*" + Regex.Escape(title) + @"\s*\r?\n(.*?)\r?\n===", RegexOptions.Singleline);
                if (match.Success)
                {
                    return match.Groups[1].Value;
                }
            }

            return null;
        }

        private static int MarkOf(PartyState party) => party.Standing.Get(StandingIds.Mark);

        [Test]
        public void Fix11_MainPathSum_AlwaysAccepting_IsMarked_NeverIsFaint_EverythingIsNotClaimed()
        {
            foreach (var node in MainPathFavors.Concat(SideFavors))
            {
                StringAssert.Contains("<<mark favor>>", NodeBody(node) ?? string.Empty, node);
            }

            foreach (var node in MainPathGifts)
            {
                StringAssert.Contains("<<mark gift>>", NodeBody(node) ?? string.Empty, node);
            }

            var party = YarnRun.NewParty();
            party.Standing.ChangeMark("marking", "M1");
            Assert.AreEqual(0, party.Standing.GetMarkStage(), "never accepting stays Faint");

            foreach (var _ in MainPathFavors)
            {
                party.Standing.ChangeMark("favor", "test");
            }

            foreach (var _ in MainPathGifts)
            {
                party.Standing.ChangeMark("gift", "test");
            }

            Assert.That(MarkOf(party), Is.InRange(50, 54), "always accepting on the main quest alone");
            Assert.AreEqual(2, party.Standing.GetMarkStage(), "Marked");

            foreach (var _ in SideFavors.Concat(Enumerable.Repeat("boon", DialogueApi.MarkBoonLimit)))
            {
                party.Standing.ChangeMark("favor", "test");
            }

            Assert.That(MarkOf(party), Is.LessThan(70), "accepting everything still isn't Claimed");
            Assert.AreEqual(2, party.Standing.GetMarkStage());
        }

        // ---- Whispered Secrets ----

        [Test]
        public void Fix12_PennsSecret_NeedsNoHollowStrength_AndNamesTheBuyer()
        {
            var party = YarnRun.NewParty();
            party.Standing.ChangeMark("marking", "M1");
            var before = MarkOf(party);
            var run = new YarnRun(party, "Let the cold do the asking").Play("Silverdell_OsricPenn");
            Assert.IsTrue(party.Flags.GetBool("flag.m2-penn-whispered"), run.Transcript);
            Assert.IsTrue(run.Said("Blackwood"), run.Transcript);
            Assert.AreEqual(before + 3, MarkOf(party));
        }

        [Test]
        public void Fix12_VanesSecret_NamesHarrowAndThePowder()
        {
            var party = YarnRun.NewParty();
            var run = new YarnRun(party).Play("M4_VaneMark");
            Assert.IsTrue(run.Said("Harrow"), run.Transcript);
            Assert.IsTrue(run.Said("powder"), run.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.m4-harrow-whispered"));
        }

        [Test]
        public void Fix12_TheCouncil_TheMarkSaysWhoIsBluffing()
        {
            var party = YarnRun.NewParty();
            var run = new YarnRun(party, "Let the cold listen", "Give it to Lady Thorne").Play("M7_Council");
            Assert.IsTrue(party.Flags.GetBool("flag.m7-mark-listened"), run.Transcript);
            Assert.IsTrue(run.Said("He's afraid"), run.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.m7-proof-thorne"), "the scene carries on to the choice");
        }

        // ---- Second Chance ----

        private static DialogueCheck Check(string lineId) => new DialogueCheck { LineId = lineId, Skill = "skill.diplomacy", Dc = 40 };

        [Test]
        public void Fix12_SecondChance_OnlyAfterAFailedMainQuestCheck_ThreeOffersInTheRelease()
        {
            var party = YarnRun.NewParty();
            party.Standing.ChangeMark("marking", "M1");
            var api = new DialogueApi(party, new YarnRun.FixedDice { Value = 1 });

            var side = Check("line:s1_side_check");
            Assert.IsNull(api.SecondChanceFor(side, api.Roll(side)), "side quests don't get it");

            for (var i = 0; i < DialogueApi.MarkBoonLimit; i++)
            {
                var main = Check($"line:m2_main_{i}");
                var failed = api.Roll(main);
                Assert.IsNotNull(api.SecondChanceFor(main, failed), $"offer {i + 1}");
                api.MarkBoonOffered();
            }

            var fourth = Check("line:m2_main_last");
            Assert.IsNull(api.SecondChanceFor(fourth, api.Roll(fourth)), "three offers at most");
        }

        [Test]
        public void Fix12_SecondChance_RaisesTheMark_AndTheRerollStands()
        {
            var party = YarnRun.NewParty();
            party.Standing.ChangeMark("marking", "M1");
            var dice = new YarnRun.FixedDice { Value = 1 };
            var api = new DialogueApi(party, dice);
            var check = Check("line:m4_test");
            var failed = api.Roll(check);
            Assert.IsFalse(failed.Succeeded);
            var before = MarkOf(party);

            dice.Value = 20;
            var again = api.RerollWithSecondChance(check);
            Assert.IsTrue(again.SecondChance);
            Assert.AreEqual(before + 3, MarkOf(party));
            Assert.IsNull(api.SecondChanceFor(check, again), "one fortune effect per check");
            Assert.IsNull(api.HeroPointRerollFor(new CheckAttempt { RolledBy = again.RolledBy, Degree = Crpg.Rules.Checks.DegreeOfSuccess.Failure, HeroPointReroll = true }));
        }

        // ---- Cold Surge ----

        [Test]
        public void Fix12_ColdSurge_OfferedOncePerFight_AddsVoid_AndRaisesTheMark()
        {
            var party = new PartyState(TestContent.Loaded.Registry);
            party.Add(TestContent.Loaded.Registry.Get<BuildData>("build.quickstart-fighter").Clone());
            party.Standing.ChangeMark("marking", "M1");
            party.Flags.Set(MarkInCombat.BreachOpenFlag, true);
            var dice = new ScriptedDiceRoller();
            var hero = Party("build.quickstart-fighter", 0, 0);
            hero.HeroPoints = party.MainCharacter.HeroPoints;
            var foe = Enemy(0, 5, 1);
            var encounter = StartWithFirstActing(dice, null, hero, foe);
            var asked = 0;
            var surge = MarkInCombat.Attach(encounter, party, "encounter.breach-touched", (_, __) => ++asked > 0, null);
            Assert.IsNotNull(surge);
            var before = MarkOf(party);

            dice.Enqueue(19);
            dice.Enqueue(Enumerable.Repeat(1, 12).ToArray());
            encounter.Perform(new StrikeAction(hero.Weapons.First()), ActionTarget.For(foe), out var why);
            Assert.IsNull(why, why);
            Assert.AreEqual(1, asked);
            Assert.IsTrue(surge.Used);
            Assert.AreEqual(before + 3, MarkOf(party));
            Assert.AreEqual(1, party.Flags.GetInt(DialogueApi.MarkBoonOffersFlag));
            Assert.IsNull(surge.Offer(hero, foe), "once a fight");
        }

        [Test]
        public void Fix12_ColdSurge_NotOfferedBeforeTheBreach_ExceptTheHideout()
        {
            var party = YarnRun.NewParty();
            party.Standing.ChangeMark("marking", "M1");
            Assert.IsFalse(MarkInCombat.ColdSurgeOffered(party, "encounter.mine-banner-patrol"));
            Assert.IsTrue(MarkInCombat.ColdSurgeOffered(party, MarkInCombat.HideoutEncounter));
            party.Flags.Set(MarkInCombat.BreachOpenFlag, true);
            Assert.IsTrue(MarkInCombat.ColdSurgeOffered(party, "encounter.breach-vigil-final"));
        }

        [Test]
        public void Fix12_VoidDoesNothingToTheUndead_AndTheMarkSaysSo()
        {
            var warden = TestContent.Loaded.Registry.Get<CreatureData>("creature.vigil-warden");
            var foe = CombatantFactory.FromCreature(warden, "warden#0", 0);
            Assert.IsTrue(ColdSurge.IsHarmless(foe), "the Vigil's wardens are undead");
            var hp = foe.Creature.HitPoints;
            var taken = foe.Creature.TakeDamage(new DamageRoll(new DiceExpression(1, 6), DamageTypes.Void).Roll(new YarnRun.FixedDice { Value = 6 }));
            Assert.AreEqual(0, taken.Amount, "void damage harms only the living (Remaster)");
            Assert.AreEqual(hp, foe.Creature.HitPoints);
            StringAssert.StartsWith("The Mark:", MarkInCombat.HarmlessLine);
        }

        // ---- The fragment ----

        [Test]
        public void Fix13_FragmentTakenWithTheMark_DoesntCountAgainstReasoning()
        {
            var body = NodeBody("M6_Fragment");
            Assert.AreEqual(2, Regex.Matches(body, "set_flag flag.m6-fragment-hidden true").Count, "both [The Mark] options hide it");
            StringAssert.Contains("flag(\"flag.ward-fragment-taken\") and not flag(\"flag.m6-fragment-hidden\")", NodeBody("M6_Vigil"));

            foreach (var hidden in new[] { true, false })
            {
                var party = YarnRun.NewParty();
                party.Flags.Set("flag.ward-fragment-taken", true);
                party.Flags.Set("flag.m6-fragment-hidden", hidden);
                party.Flags.Set("flag.closed-ring-sign", true);
                var run = new YarnRun(party, "Draw steel").Play("M6_Vigil");
                Assert.AreEqual(!hidden, run.Said("points, unmistakably"), run.Transcript);
                // The closed ring at its easiest DC means nothing counted against reasoning with them.
                Assert.AreEqual(hidden, run.OfferedLineIds.Contains("line:m6_vigil_sign_easy"), run.Transcript);
            }
        }
    }
}
