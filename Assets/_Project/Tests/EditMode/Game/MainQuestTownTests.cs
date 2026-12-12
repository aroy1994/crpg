using System;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Dialogue;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Game.Story;
using Crpg.Rules.Dice;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>T-4: story feats (the Mark's gifts), coin from dialogue, the main quest's town stages and the first dream.</summary>
    public class MainQuestTownTests
    {
        private const string HollowStrength = "feat.hollow-strength";
        private const string Quest = "quest.unwritten-door";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static PartyState Hero(string buildId = "build.hero")
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>(buildId).Clone());
            return party;
        }

        private static DialogueApi Api(PartyState party) => new DialogueApi(party, new ScriptedDiceRoller());

        private static int Intimidation(PartyState party) => party.MainCharacter.Character.GetStatistic("skill.intimidation").Modifier;

        private static PartyState RoundTrip(PartyState party)
        {
            var header = new SaveHeader { Name = "T-4", Kind = SaveKind.Manual, SavedAtUtc = new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Utc) };
            var scene = new SceneState { Scene = "Silverdell", Location = "Silverdell", Camera = new CameraState() };
            var save = SaveWriter.Write(party, new Crpg.Game.Inventory.LootPile(), header, scene, "0.1.0-test");
            return SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(save)), Registry).Party;
        }

        [Test]
        public void HollowStrength_IsAStoryFeat_WithAStatusBonusToIntimidation()
        {
            var feat = Registry.Get<FeatData>(HollowStrength);
            Assert.AreEqual(FeatType.Story, feat.FeatType);
            Assert.AreEqual("status", feat.Effects.Single().BonusType.ToString().ToLowerInvariant());
            CollectionAssert.AreEqual(new[] { "skill.intimidation" }, feat.Effects.Single().Targets);
        }

        [TestCase("build.hero")]
        [TestCase("build.quickstart-rogue")]
        public void GrantingAStoryFeat_AppliesNow_SurvivesARebuildAndASave_AndOnlyOnce(string buildId)
        {
            var party = Hero(buildId);
            var api = Api(party);
            var before = Intimidation(party);
            Assert.IsFalse(api.HasStoryFeat(HollowStrength));

            api.GrantStoryFeat(HollowStrength);
            api.GrantStoryFeat(HollowStrength);
            Assert.AreEqual(before + 1, Intimidation(party), "+1 status, once");
            Assert.IsTrue(api.HasStoryFeat(HollowStrength));

            var rebuilt = CharacterFactory.Create(party.MainCharacter.Build.Clone(), Registry).Character;
            Assert.AreEqual(before + 1, rebuilt.GetStatistic("skill.intimidation").Modifier, "the build keeps it");

            var loaded = RoundTrip(party);
            Assert.AreEqual(before + 1, Intimidation(loaded), "saved with the build");
        }

        [Test]
        public void ABuildWithoutStoryFeats_StillLoads_WithNone()
        {
            var json = Registry.Get<BuildData>("build.hero").ToJson().Replace("\"storyFeats\": [],", string.Empty);
            StringAssert.DoesNotContain("storyFeats", json);
            var build = Newtonsoft.Json.JsonConvert.DeserializeObject<BuildData>(json, ContentLoader.Settings);
            Assert.IsNotNull(build.StoryFeats);
            Assert.IsEmpty(build.StoryFeats);
        }

        [Test]
        public void Coin_IsPaidOnlyWhenThereIsEnough()
        {
            var party = Hero();
            var api = Api(party);
            api.GiveCopper(1500);
            Assert.AreEqual(1500, api.Copper);
            Assert.IsFalse(api.PayCopper(2000));
            Assert.AreEqual(1500, api.Copper, "nothing paid");
            Assert.IsTrue(api.PayCopper(1500));
            Assert.AreEqual(0, api.Copper);
        }

        [Test]
        public void TheMainQuest_HasEveryTownStage_InOrder_WithJournalText()
        {
            var quest = Registry.Get<QuestData>(Quest);
            CollectionAssert.AreEqual(
                new[] { "sealed-order", "escape", "summoned", "leads", "enter-mine", "upper-workings", "magister", "deep-works" },
                quest.Stages.Take(8).Select(s => s.Id));
            Assert.IsTrue(quest.Stages.All(s => !string.IsNullOrWhiteSpace(s.Journal)), "every stage has a journal entry");
            var leads = quest.Stage("leads");
            Assert.AreEqual(3, leads.Objectives.Count(o => o.Optional && o.Id.StartsWith("ask-")), "three optional leads");
            Assert.IsTrue(leads.Objectives.Any(o => o.Id == "rook-hearing" && o.Optional), "Rook's hearing is optional");
            Assert.AreEqual("flag.m2-leads-done", leads.Objectives.Single(o => !o.Optional).CompleteOnFlag, "any two finish the stage");
        }

        [Test]
        public void TheFirstDream_ComesOnlyInM4_AndTheTestDreamNeverInARealGame()
        {
            var party = Hero();
            Assert.IsNull(Dreams.Pick(party), "no dream before M4");
            party.Flags.Set("flag.m4-started", true);
            Assert.AreEqual("dream.first-bargain", Dreams.Pick(party).Id);
            Assert.AreEqual("Dream_FirstBargain", Dreams.Pick(party).YarnNode);
            Dreams.Dreamt(Dreams.Pick(party), party);
            Assert.IsNull(Dreams.Pick(party), "once only");
        }

        [Test]
        public void TheSealedOrder_ReadsAsLadyThornesOrder_UnderGreenWax()
        {
            var item = Registry.Get<ItemData>("item.sealed-order");
            StringAssert.Contains("green wax", item.Description);
            var order = Registry.Get<ReadableData>(item.Readable);
            StringAssert.StartsWith("To Jory Coombs", order.Text);
            StringAssert.Contains("2 Leaffall, 812", order.Text);
        }

        [Test]
        public void ReadingFromDialogue_OpensTheReadable()
        {
            ReadableData shown = null;
            void Listen(ReadableData r) => shown = r;
            Readables.Opened += Listen;
            try
            {
                Api(Hero()).Read("readable.notice-board");
                Assert.AreEqual("readable.notice-board", shown?.Id);
                Assert.AreSame(shown, Readables.Showing);
            }
            finally
            {
                Readables.Opened -= Listen;
                Readables.Close();
            }

            Assert.IsNull(Readables.Showing);
        }

        [Test]
        public void TheMarking_StartsTheMarkAt10_StillFaint()
        {
            var party = Hero();
            party.Standing.ChangeMark("marking", "test");
            Assert.AreEqual(10, party.Standing.Get(StandingIds.Mark));
            Assert.AreEqual(0, party.Standing.GetMarkStage(), "Faint: only a close look finds it");
            Assert.IsFalse(party.MarkVisible);
            Assert.AreEqual(1, party.Standing.MarkAmount("question"));
        }

        [TestCase("saint.hilde", true)]
        [TestCase("saint.corvin", true)]
        [TestCase("saint.aldric", false)]
        public void AClericWhoseSaintForbidsBargains_IsWarned_AndAcceptingBreaksAnathema(string saint, bool forbidden)
        {
            var build = Registry.Get<BuildData>("build.quickstart-cleric").Clone();
            build.SaintId = saint;
            var party = new PartyState(Registry);
            party.Add(build);
            var api = Api(party);
            Assert.AreEqual(forbidden, api.MarkForbidden());
            Assert.AreEqual("divine", api.PlayerTradition);
            api.AnathemaStrike(3);
            Assert.AreEqual(forbidden, party.Flags.GetBool("flag.anathema-broken"), "a gift is three strikes");
        }

        [Test]
        public void AnathemaStrikes_WarnTwice_ThenCutTheClericOff_UntilTobinsAtonement()
        {
            var build = Registry.Get<BuildData>("build.quickstart-cleric").Clone();
            build.SaintId = "saint.hilde";
            var party = new PartyState(Registry, 10000);
            var cleric = party.Add(build);
            var api = Api(party);
            var reports = new System.Collections.Generic.List<string>();
            api.Report = reports.Add;
            Assert.IsNotEmpty(cleric.Spells.CastOptions().Where(o => o.Kind == Crpg.Game.Spells.SpellSourceKind.Cantrip || o.Kind == Crpg.Game.Spells.SpellSourceKind.PreparedSlot));

            // Two accepted favors: two warnings, still a cleric.
            Assert.AreEqual(1, api.AnathemaStrike());
            Assert.AreEqual(2, api.AnathemaStrike());
            Assert.AreEqual(2, reports.Count);
            Assert.IsFalse(party.Flags.GetBool("flag.anathema-broken"));
            Assert.IsNotEmpty(cleric.Spells.CastOptions().Where(o => o.Kind == Crpg.Game.Spells.SpellSourceKind.Cantrip || o.Kind == Crpg.Game.Spells.SpellSourceKind.PreparedSlot));

            // The third: divine font and cleric spellcasting are gone.
            Assert.AreEqual(3, api.AnathemaStrike());
            Assert.IsTrue(party.Flags.GetBool("flag.anathema-broken"));
            Assert.IsEmpty(cleric.Spells.CastOptions().Where(o => o.Kind == Crpg.Game.Spells.SpellSourceKind.Cantrip || o.Kind == Crpg.Game.Spells.SpellSourceKind.PreparedSlot), "no font, no cleric spells");

            // Atone (AoN Remaster Atone: 20 gp x level; a day): restored, strikes cleared.
            var minutes = party.Clock.Minutes;
            Assert.AreEqual(2000 * cleric.Level, api.AtonementCost());
            Assert.IsTrue(api.Atone());
            Assert.AreEqual(10000 - (2000 * cleric.Level), party.Purse.Copper);
            Assert.AreEqual(24 * 60, party.Clock.Minutes - minutes);
            Assert.IsFalse(party.Flags.GetBool("flag.anathema-broken"));
            Assert.AreEqual(0, party.Flags.GetInt("flag.anathema-strikes"));
            Assert.IsNotEmpty(cleric.Spells.CastOptions().Where(o => o.Kind == Crpg.Game.Spells.SpellSourceKind.Cantrip || o.Kind == Crpg.Game.Spells.SpellSourceKind.PreparedSlot));
        }

        [Test]
        public void ANonCleric_IsNeverWarned()
        {
            var api = Api(Hero("build.quickstart-fighter"));
            Assert.IsFalse(api.MarkForbidden());
            Assert.AreEqual(string.Empty, api.PlayerTradition);
            Assert.AreEqual("class.fighter", api.PlayerClass);
        }
    }
}
