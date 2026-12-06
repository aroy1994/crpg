using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Dialogue;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Game.Story;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>4-5: the dialogue commands and functions against the standing and flag services, and dialogue checks.</summary>
    public class DialogueApiTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static (PartyState party, DialogueApi api, ScriptedDiceRoller dice) NewDialogue()
        {
            var party = new PartyState(Registry);
            foreach (var id in new[] { "build.hero", "build.wren-ashby", "build.tobs" })
            {
                party.Add(Registry.Get<BuildData>(id).Clone());
            }

            var dice = new ScriptedDiceRoller();
            return (party, new DialogueApi(party, dice), dice);
        }

        private static DialogueCheck Check(string tags, string line = "line:test_check") =>
            DialogueCheck.FromTags(tags.Split(' '), line);

        [Test]
        public void StandingCommandsAndFunctions_GoThroughPlayerStanding()
        {
            var (party, api, _) = NewDialogue();
            var changes = new List<StandingChange>();
            party.Standing.Changed += changes.Add;

            api.ChangeStanding("faction.grey-company", 12);
            api.Meet("individual.elinor-thorne");
            api.Mark("gift");

            Assert.AreEqual(12, api.Standing("faction.grey-company"));
            Assert.AreEqual("Friendly", api.StandingWord("faction.grey-company"));
            Assert.IsTrue(party.Standing.HasMet("individual.elinor-thorne"));
            Assert.AreEqual(10, party.Standing.Get(StandingIds.Mark));
            Assert.AreEqual(0, api.MarkStage());
            Assert.AreEqual("True Neutral", api.MoralityLabel());
            Assert.IsTrue(changes[0].Visible, "a visible change: the note shows");
            Assert.IsFalse(changes.Last().Visible, "the Mark never shows");
            Assert.Throws<ArgumentException>(() => api.ChangeStanding("faction.grey-compnay", 1));
        }

        [Test]
        public void FlagCommandsAndFunctions_GoThroughStoryFlags()
        {
            var (party, api, _) = NewDialogue();
            api.SetFlag("flag.test-gate-opened", "true");
            api.SetFlag("flag.test-gate-visits", "2");
            api.IncrementFlag("flag.test-gate-visits");
            api.SetFlag("flag.proof-given-to", "3.0");

            Assert.IsTrue(api.Flag("flag.test-gate-opened"));
            Assert.AreEqual(3, api.FlagInt("flag.test-gate-visits"));
            Assert.AreEqual(3, party.Flags.GetInt("flag.proof-given-to"));
            Assert.Throws<InvalidOperationException>(() => api.SetFlag("flag.test-gate-opened", "4"));
            Assert.Throws<ArgumentException>(() => api.SetFlag("flag.nope", "true"));
            Assert.Throws<ArgumentException>(() => api.SetFlag("flag.test-gate-visits", "lots"));
        }

        [Test]
        public void PartyFunctions_KnowWhoIsHereAndHowTheyFeel()
        {
            var (party, api, _) = NewDialogue();
            party.Standing.Set("companion.wren-ashby", 35, "test");

            Assert.IsTrue(api.InParty("companion.wren-ashby"));
            Assert.IsTrue(api.InParty("companion.tobias-underhill"));
            Assert.IsFalse(api.InParty("companion.aurelian-vance"));
            Assert.Throws<ArgumentException>(() => api.InParty("companion.nobody"));
            Assert.AreEqual("Loyal", api.ApprovalWord("companion.wren-ashby"));
            Assert.IsTrue(api.ApprovalAtLeast("companion.wren-ashby", "Friendly"));
            Assert.IsTrue(api.ApprovalAtLeast("companion.wren-ashby", "Loyal"));
            Assert.IsFalse(api.ApprovalAtLeast("companion.wren-ashby", "Devoted"));
            Assert.IsTrue(api.ApprovalAtLeast("companion.tobias-underhill", "Neutral"));
            Assert.Throws<ArgumentException>(() => api.ApprovalAtLeast("companion.wren-ashby", "Smitten"));
        }

        [Test]
        public void CheckTags_ReadSkillDcRetryAndRoller()
        {
            var check = Check("check:diplomacy:15 retry_on_improve check_by:choose", "gate_talk");
            Assert.AreEqual("skill.diplomacy", check.Skill);
            Assert.AreEqual(15, check.Dc);
            Assert.IsTrue(check.RetryOnImprove);
            Assert.AreEqual(CheckRoller.Choose, check.Roller);
            Assert.AreEqual("[Diplomacy DC 15]", check.Label);
            Assert.AreEqual("[Lore Silverdell DC 12]", Check("check:lore.silverdell:12").Label);

            var tobs = Check("#check:deception:18 #check_by:companion.tobias-underhill");
            Assert.AreEqual(CheckRoller.Companion, tobs.Roller);
            Assert.AreEqual("companion.tobias-underhill", tobs.CompanionId);

            Assert.IsNull(DialogueCheck.FromTags(new[] { "line:plain" }, "plain"));
            Assert.Throws<FormatException>(() => Check("check:diplomacy"));
            Assert.Throws<FormatException>(() => Check("check:charm:15"));
            Assert.Throws<FormatException>(() => DialogueCheck.FromTags(new[] { "check:diplomacy:15" }, null), "needs a line ID");
        }

        [TestCase(20, DegreeOfSuccess.CriticalSuccess, "crit_success")]
        [TestCase(15, DegreeOfSuccess.Success, "success")]
        [TestCase(7, DegreeOfSuccess.Failure, "failure")]
        [TestCase(1, DegreeOfSuccess.CriticalFailure, "crit_failure")]
        public void Checks_RollWithTheRealModifier_AndGiveTheDegree(int die, DegreeOfSuccess expected, string word)
        {
            var (party, api, dice) = NewDialogue();
            var check = Check("check:diplomacy:15");
            var hero = party.MainCharacter;
            var modifier = hero.Character.GetStatistic("skill.diplomacy").Modifier;
            dice.Enqueue(die);

            var attempt = api.Roll(check);

            Assert.AreEqual(hero.Build.Id, attempt.RolledBy, "the main character rolls by default");
            Assert.AreEqual(modifier, attempt.Modifier);
            Assert.AreEqual(die + modifier, attempt.Total);
            Assert.That(modifier, Is.InRange(0, 7), "these cases assume a low level 1 modifier");
            Assert.AreEqual(expected, attempt.Degree);
            Assert.AreEqual(word, api.CheckResult());
            StringAssert.StartsWith($"Diplomacy {die} ", DialogueApi.Describe(check, attempt));
        }

        [Test]
        public void CheckResult_MatchesTheEnginesDegree()
        {
            var (_, api, dice) = NewDialogue();
            dice.Enqueue(10);
            var attempt = api.Roll(Check("check:diplomacy:15"));
            var expected = new Dictionary<DegreeOfSuccess, string>
            {
                [DegreeOfSuccess.CriticalSuccess] = "crit_success",
                [DegreeOfSuccess.Success] = "success",
                [DegreeOfSuccess.Failure] = "failure",
                [DegreeOfSuccess.CriticalFailure] = "crit_failure",
            };
            Assert.AreEqual(expected[attempt.Degree], api.CheckResult());
            Assert.AreEqual(attempt.Succeeded, api.CheckPassed());
        }

        [Test]
        public void FailedCheck_IsFinal()
        {
            var (_, api, dice) = NewDialogue();
            var check = Check("check:diplomacy:30");
            Assert.AreEqual(CheckStatus.Open, api.StatusOf(check));
            dice.Enqueue(2);
            api.Roll(check);

            Assert.AreEqual(CheckStatus.Used, api.StatusOf(check));
            Assert.Throws<InvalidOperationException>(() => api.Roll(check));
        }

        [Test]
        public void SucceededCheck_IsAlsoUsedUp()
        {
            var (_, api, dice) = NewDialogue();
            var check = Check("check:diplomacy:5 retry_on_improve");
            dice.Enqueue(18);
            api.Roll(check);
            Assert.AreEqual(CheckStatus.Used, api.StatusOf(check));
        }

        [Test]
        public void RetryOnImprove_ReopensOnlyOnceTheModifierIsHigher()
        {
            var (party, api, dice) = NewDialogue();
            var check = Check("check:diplomacy:30 retry_on_improve");
            dice.Enqueue(2);
            api.Roll(check);
            Assert.AreEqual(CheckStatus.Used, api.StatusOf(check), "same modifier: still closed");

            party.MainCharacter.Character.ConstantModifiers.Add(new Modifier("test training", 1, ModifierType.Status, new[] { StatTags.Skill }));
            Assert.AreEqual(CheckStatus.Reopened, api.StatusOf(check));
            dice.Enqueue(2);
            api.Roll(check);
            Assert.AreEqual(CheckStatus.Used, api.StatusOf(check), "the new attempt sets a new bar");
        }

        [Test]
        public void ChosenRoller_AndNamedCompanion_RollTheirOwnSkill()
        {
            var (party, api, dice) = NewDialogue();
            var tobs = party.Members.First(m => m.Build.CompanionId == "companion.tobias-underhill");
            var choose = Check("check:deception:15 check_by:choose", "choose");
            Assert.AreEqual(3, api.Rollers(choose).Count);
            dice.Enqueue(10);
            Assert.AreEqual(tobs.Build.Id, api.Roll(choose, tobs).RolledBy);

            var named = Check("check:deception:15 check_by:companion.tobias-underhill", "named");
            dice.Enqueue(10);
            Assert.AreEqual(tobs.Build.Id, api.Roll(named).RolledBy);
            Assert.Throws<ArgumentException>(() => api.Roll(Check("check:deception:15", "main"), tobs), "only the main character rolls this one");

            var absent = Check("check:arcana:15 check_by:companion.aurelian-vance", "absent");
            Assert.AreEqual(CheckStatus.Used, api.StatusOf(absent), "Vance isn't here to roll it");
        }

        [Test]
        public void Autosave_CallsTheHook()
        {
            var (_, api, _) = NewDialogue();
            var reasons = new List<string>();
            api.Autosave = reasons.Add;
            api.RequestAutosave();
            Assert.AreEqual(1, reasons.Count);
        }

        [Test]
        public void DialogueState_RoundTripsThroughASave()
        {
            var (party, api, dice) = NewDialogue();
            party.Dialogue.Variables["$sergeant_mood"] = 2.0;
            party.Dialogue.Variables["$asked_about_toll"] = true;
            party.Dialogue.Variables["$player_title"] = "traveller";
            party.Dialogue.Variables["$Yarn.Internal.Visiting.GateSergeant"] = 1.0;
            dice.Enqueue(2);
            api.Roll(Check("check:diplomacy:30 retry_on_improve", "gate_talk"));

            var save = SaveWriter.Write(party, null, new SaveHeader(), new SceneState(), "test");
            var loaded = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(save)), Registry).Party;

            Assert.AreEqual(2.0, Convert.ToDouble(loaded.Dialogue.Variables["$sergeant_mood"]));
            Assert.AreEqual(true, loaded.Dialogue.Variables["$asked_about_toll"]);
            Assert.AreEqual("traveller", loaded.Dialogue.Variables["$player_title"]);
            Assert.AreEqual(1.0, Convert.ToDouble(loaded.Dialogue.Variables["$Yarn.Internal.Visiting.GateSergeant"]));
            var attempt = loaded.Dialogue.Checks["gate_talk"];
            Assert.AreEqual(DegreeOfSuccess.CriticalFailure, attempt.Degree);
            Assert.AreEqual(CheckStatus.Used, new DialogueApi(loaded).StatusOf(Check("check:diplomacy:30 retry_on_improve", "gate_talk")), "still final after loading");
        }
    }
}
