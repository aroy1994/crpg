using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Exploration;
using Crpg.Game.Movement;
using Crpg.Game.Party;
using Crpg.Game.Spells;
using Crpg.Rules.Afflictions;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// A-4: the level 1–3 feats and level 0–4 items the A-3 engine work made possible: saves that know their effect's
    /// traits (Forlorn, Unwavering Mien, Haughty Obstinacy, Antidote, Antiplague), terrain feats (Feather Step, Rock
    /// Runner), Fast Recovery, and darkvision elixirs.
    /// </summary>
    public class FeatsItemsPass3Tests
    {
        private const string Fighter = "build.quickstart-fighter";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static ConsumableData Item(string id) => (ConsumableData)Registry.Get<ItemData>(id);

        private static void GiveFeatRules(Combatant combatant, string featId) => combatant.SaveRules.AddRange(Registry.Get<FeatData>(featId).SaveRules);

        private static Combatant PartyAtLevel(string buildId, int level, float x, float z)
        {
            var build = Registry.Get<BuildData>(buildId).Clone();
            build.Level = level;
            var combatant = CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, 0);
            combatant.Position = new GroundPoint(x, z);
            return combatant;
        }

        // ---------- Feats and items now built ----------

        [TestCase("feat.forlorn")]
        [TestCase("feat.unwavering-mien")]
        [TestCase("feat.haughty-obstinacy")]
        [TestCase("feat.feather-step")]
        [TestCase("feat.rock-runner")]
        [TestCase("feat.fast-recovery")]
        public void Feats_AreNoLongerFlagged(string id)
        {
            Assert.IsFalse(Registry.Get<FeatData>(id).NeedsEngineSupport);
        }

        [TestCase("item.darkvision-elixir-lesser", 10)]
        [TestCase("item.darkvision-elixir-moderate", 60)]
        [TestCase("item.antidote-lesser", 360)]
        [TestCase("item.antiplague-lesser", 1440)]
        public void Elixirs_AreBuilt_WithTheRemasterDurations(string id, int minutes)
        {
            var item = Item(id);
            Assert.IsFalse(item.NeedsEngineSupport);
            Assert.AreEqual(minutes, item.Elixir.DurationMinutes);
        }

        // ---------- Saves that know their effect's traits ----------

        [Test]
        public void Forlorn_PlusOneAgainstEmotion_AndASuccessBecomesCritical()
        {
            var fighter = Party(Fighter, 0, 0);
            GiveFeatRules(fighter, "feat.forlorn");
            var emotion = new[] { "trait.emotion", "trait.mental" };

            var bonus = SaveTraits.Modifiers(fighter, StandardStatistics.Will, emotion).Single();
            Assert.AreEqual(1, bonus.Value);
            Assert.AreEqual(DegreeOfSuccess.CriticalSuccess, SaveTraits.Adjust(fighter, StandardStatistics.Will, emotion, DegreeOfSuccess.Success));
            Assert.AreEqual(DegreeOfSuccess.Failure, SaveTraits.Adjust(fighter, StandardStatistics.Will, emotion, DegreeOfSuccess.Failure));

            var notEmotion = new[] { "trait.mental" };
            Assert.IsEmpty(SaveTraits.Modifiers(fighter, StandardStatistics.Will, notEmotion));
            Assert.AreEqual(DegreeOfSuccess.Success, SaveTraits.Adjust(fighter, StandardStatistics.Will, notEmotion, DegreeOfSuccess.Success));
        }

        [TestCase(1)]
        [TestCase(20)]
        public void Forlorn_AgainstFear_ASuccessIsACriticalSuccess(int level)
        {
            var dice = new ScriptedDiceRoller();
            var vance = PartyAtLevel("build.vance", level, 0, 0);
            var target = PartyAtLevel(Fighter, level, 0, 20);
            var encounter = StartWithFirstActing(dice, null, vance, target, Enemy(0, 60, 1));
            GiveFeatRules(target, "feat.forlorn");

            // A roll that lands exactly on the DC with the +1 included: a plain success, made critical by the feat.
            var will = target.Creature.GetStatistic(StandardStatistics.Will).Modifier + 1;
            var dc = will + 12;
            dice.Enqueue(12);
            var option = new SpellCastOption(SpellSourceKind.Cantrip, Registry.Get<SpellData>("spell.fear"), 1) { Dc = dc };
            SpellResolver.Affect(encounter, vance, option, new[] { target }, "test");

            Assert.AreEqual(0, target.Creature.Conditions.ValueOf(ConditionCatalog.Frightened), "critical success: no fear at all");
        }

        [Test]
        public void UnwaveringMien_SleepSavesAreADegreeBetter_AndMentalEffectsAreShorter()
        {
            var fighter = Party(Fighter, 0, 0);
            GiveFeatRules(fighter, "feat.unwavering-mien");
            var sleep = new[] { "trait.sleep", "trait.mental" };

            Assert.AreEqual(DegreeOfSuccess.Success, SaveTraits.Adjust(fighter, StandardStatistics.Will, sleep, DegreeOfSuccess.Failure));
            Assert.AreEqual(DegreeOfSuccess.CriticalSuccess, SaveTraits.Adjust(fighter, StandardStatistics.Will, sleep, DegreeOfSuccess.CriticalSuccess));
            Assert.AreEqual(DegreeOfSuccess.Failure, SaveTraits.Adjust(fighter, StandardStatistics.Will, new[] { "trait.mental" }, DegreeOfSuccess.Failure));

            Assert.AreEqual(2, SaveTraits.MentalRounds(fighter, new[] { "trait.mental" }, 3));
            Assert.AreEqual(1, SaveTraits.MentalRounds(fighter, new[] { "trait.mental" }, 1), "under 2 rounds: unchanged");
            Assert.AreEqual(3, SaveTraits.MentalRounds(fighter, new[] { "trait.fire" }, 3), "not mental");
        }

        [Test]
        public void HaughtyObstinacy_OnlyAgainstSpellsThatTakeControl()
        {
            var fighter = Party(Fighter, 0, 0);
            GiveFeatRules(fighter, "feat.haughty-obstinacy");
            var mental = new[] { "trait.mental" };

            Assert.AreEqual(DegreeOfSuccess.CriticalSuccess, SaveTraits.Adjust(fighter, StandardStatistics.Will, mental, DegreeOfSuccess.Success, "spell.command"));
            Assert.AreEqual(DegreeOfSuccess.Success, SaveTraits.Adjust(fighter, StandardStatistics.Will, mental, DegreeOfSuccess.Success, "spell.daze"));
        }

        [TestCase(1)]
        [TestCase(20)]
        public void Antidote_PlusTwoItemToFortitudeAgainstPoison_OnlyWhileItLasts(int level)
        {
            var build = Registry.Get<BuildData>(Fighter).Clone();
            build.Level = level;
            var member = new PartyMember(build, Registry);
            var poison = AfflictionCatalog.Find("affliction.black-adder-venom");
            Assert.IsNull(member.Character.AfflictionSaveModifiers?.Invoke(AfflictionKind.Poison)?.FirstOrDefault());

            member.Buffs.Drink(Item("item.antidote-lesser"), 0);
            var bonus = member.Character.AfflictionSaveModifiers(AfflictionKind.Poison).Single();
            Assert.AreEqual(2, bonus.Value);
            Assert.IsEmpty(member.Character.AfflictionSaveModifiers(AfflictionKind.Disease));

            // The bonus reaches the actual save: a roll 2 under the DC still resists.
            var fortitude = member.Character.GetStatistic(StandardStatistics.Fortitude).Modifier;
            member.Character.Afflictions.Expose(poison, new ScriptedDiceRoller(10), fortitude + 12);
            Assert.IsNull(member.Character.Afflictions.Find(poison.Id));

            member.Buffs.Expire(360 * 60 + 1);
            Assert.IsEmpty(member.Character.AfflictionSaveModifiers(AfflictionKind.Poison));
        }

        [Test]
        public void Antiplague_AgainstDiseasesOnly()
        {
            var member = new PartyMember(Registry.Get<BuildData>(Fighter).Clone(), Registry);
            member.Buffs.Drink(Item("item.antiplague-lesser"), 0);
            Assert.AreEqual(2, member.Character.AfflictionSaveModifiers(AfflictionKind.Disease).Single().Value);
            Assert.IsEmpty(member.Character.AfflictionSaveModifiers(AfflictionKind.Poison));
        }

        [Test]
        public void SaveBonus_SurvivesARebuild()
        {
            var member = new PartyMember(Registry.Get<BuildData>(Fighter).Clone(), Registry);
            member.Buffs.Drink(Item("item.antidote-lesser"), 0);
            member.Replace(member.Build);
            Assert.AreEqual(2, member.Character.AfflictionSaveModifiers(AfflictionKind.Poison).Single().Value);
        }

        // ---------- Fast Recovery ----------

        private static StatBlockCreature ThirdStage(bool fast, ScriptedDiceRoller dice)
        {
            var venom = AfflictionCatalog.Find("affliction.black-adder-venom"); // DC 18
            var victim = new StatBlockCreature("victim", 1, 15, 200).With(StandardStatistics.Fortitude, 0);
            victim.FastAfflictionRecovery = fast;
            dice.Enqueue(5, 4); // critical failure: stage 2
            victim.Afflictions.Expose(venom, dice);
            dice.Enqueue(5, 8); // critical failure: stage 3
            victim.Afflictions.Advance(GameTime.SecondsPerRound, dice);
            Assert.AreEqual(3, victim.Afflictions.Find(venom.Id).Stage);
            return victim;
        }

        private const string Venom = "affliction.black-adder-venom";

        [TestCase(false, 18, 2)]
        [TestCase(true, 18, 1)]
        public void FastRecovery_ASuccessDropsTwoStages(bool fast, int roll, int stageAfter)
        {
            var dice = new ScriptedDiceRoller();
            var victim = ThirdStage(fast, dice);
            dice.Enqueue(roll, 1, 1);
            victim.Afflictions.Advance(GameTime.SecondsPerRound, dice);
            Assert.AreEqual(stageAfter, victim.Afflictions.Find(Venom).Stage);
        }

        [Test]
        public void FastRecovery_ACriticalSuccessDropsThree()
        {
            var dice = new ScriptedDiceRoller();
            var victim = ThirdStage(true, dice);
            dice.Enqueue(20);
            victim.Afflictions.Advance(GameTime.SecondsPerRound, dice);
            Assert.IsNull(victim.Afflictions.Find(Venom), "stage 3 - 3: cured");
        }

        [Test]
        public void FastRecovery_FeatSetsTheFlag()
        {
            var build = Registry.Get<BuildData>(Fighter).Clone();
            var character = CharacterFactory.Create(build, Registry).Character;
            Assert.IsFalse(character.FastAfflictionRecovery);
            FeatEffects.Apply(character, Registry.Get<FeatData>("feat.fast-recovery"), null);
            Assert.IsTrue(character.FastAfflictionRecovery);
        }

        // ---------- Terrain feats ----------

        [Test]
        public void FeatherStep_StepsIntoDifficultTerrain_ButNotGreater_AndStillPaysForStrides()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var encounter = StartWithFirstActing(dice, null, fighter, Enemy(0, 80, 1));
            fighter.TerrainIgnores.AddRange(DifficultTerrain.IgnoresFrom(Registry, new[] { "feat.feather-step" }));
            encounter.TerrainAreas.Add(TerrainArea.Circle("mud", TerrainDifficulty.Difficult, new GroundPoint(0, 8), 4));
            encounter.TerrainAreas.Add(TerrainArea.Circle("thorns", TerrainDifficulty.Greater, new GroundPoint(-8, 0), 4));

            Assert.IsNull(CombatActions.Step.WhyNot(encounter, fighter, ActionTarget.At(new GroundPoint(0, 5))));
            StringAssert.Contains("difficult terrain", CombatActions.Step.WhyNot(encounter, fighter, ActionTarget.At(new GroundPoint(-5, 0))));
            Assert.AreEqual(TerrainDifficulty.Difficult, DifficultTerrain.At(encounter, fighter, new GroundPoint(0, 8)), "it still costs extra");
        }

        [Test]
        public void RockRunner_IgnoresStoneAndEarth_NotPlants()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var encounter = StartWithFirstActing(dice, null, fighter, Enemy(0, 80, 1));
            fighter.TerrainIgnores.AddRange(DifficultTerrain.IgnoresFrom(Registry, new[] { "feat.rock-runner" }));
            encounter.TerrainAreas.Add(TerrainArea.Circle("rubble", TerrainDifficulty.Difficult, new GroundPoint(0, 10), 4, new[] { "stone" }));
            encounter.TerrainAreas.Add(TerrainArea.Circle("upheaved", TerrainDifficulty.Difficult, new GroundPoint(10, 10), 4, new[] { "earth" }));
            encounter.TerrainAreas.Add(TerrainArea.Circle("brambles", TerrainDifficulty.Difficult, new GroundPoint(20, 10), 4, new[] { "plants" }));

            Assert.AreEqual(TerrainDifficulty.None, DifficultTerrain.At(encounter, fighter, new GroundPoint(0, 10)));
            Assert.AreEqual(TerrainDifficulty.None, DifficultTerrain.At(encounter, fighter, new GroundPoint(10, 10)));
            Assert.AreEqual(TerrainDifficulty.Difficult, DifficultTerrain.At(encounter, fighter, new GroundPoint(20, 10)));
        }

        // ---------- Darkvision elixirs ----------

        [Test]
        public void DarkvisionElixir_GivesDarkvision_WhileItLasts()
        {
            var member = new PartyMember(Registry.Get<BuildData>("build.vance").Clone(), Registry);
            Assume.That(Lighting.VisionOf(member, Registry), Is.EqualTo(Vision.Normal), "a human");

            member.Buffs.Drink(Item("item.darkvision-elixir-lesser"), 0);
            Assert.AreEqual(Vision.Darkvision, Lighting.VisionOf(member, Registry));

            member.Buffs.Expire(10 * 60 + 1);
            Assert.AreEqual(Vision.Normal, Lighting.VisionOf(member, Registry));
        }
    }
}
