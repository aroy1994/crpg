using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Rules.Creatures;
using Crpg.Rules.Items;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Data
{
    /// <summary>The 4-3f equipment data: counts, hand-checked numbers (Player Core, GM Core) and runes working from data.</summary>
    public class ItemContentTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static List<T> All<T>() => Registry.All.OfType<T>().ToList();

        private static T Item<T>(string id) where T : ItemData => Registry.Get<T>(id);

        private static List<RuneData> Runes(params string[] ids) => ids.Select(Item<RuneData>).ToList();

        [Test]
        public void Counts_CoverTheBooks()
        {
            Assert.AreEqual(83, All<WeaponData>().Count(w => !w.Id.StartsWith("item.curio-") && !w.Traits.Contains("trait.firearms-gated")), "Player Core weapons (story curios such as Brannoc's pick use their rules but are not new weapons)");
            Assert.AreEqual(12, All<ArmorData>().Count, "Player Core armor");
            Assert.AreEqual(4, All<ShieldData>().Count, "Player Core shields");
            Assert.AreEqual(72, All<RuneData>().Count, "GM Core runes");
            Assert.Greater(All<ConsumableData>().Count, 250);
            Assert.Greater(All<MagicItemData>().Count, 300);
            Assert.Greater(All<GearData>().Count, 120);
        }

        [Test]
        public void OldIds_AreKept()
        {
            foreach (var id in new[]
            {
                "item.longsword", "item.dagger", "item.greatsword", "item.shortsword", "item.shortbow", "item.crossbow", "item.chain-mail",
                "item.leather-armor", "item.scale-mail", "item.steel-shield", "item.rope", "item.healers-toolkit", "item.minor-healing-potion",
                "item.weapon-potency-rune-1",
            })
            {
                Assert.IsTrue(Registry.TryGet<ItemData>(id, out _), id);
            }
        }

        [TestCase("item.dagger", 1, 2)]
        [TestCase("item.longsword", 1, 3)]
        [TestCase("item.greatsword", 2, 4)]
        [TestCase("item.full-plate", 2, 3)]
        [TestCase("item.minor-healing-potion", 1, 1)]
        public void GridSizes_MatchTheOwnersExamples(string id, int width, int height)
        {
            var item = Item<ItemData>(id);
            Assert.AreEqual(width, item.GridWidth, "width");
            Assert.AreEqual(height, item.GridHeight, "height");
        }

        [Test]
        public void EveryItem_HasAGridSizeAndBulk()
        {
            foreach (var item in All<ItemData>())
            {
                Assert.IsTrue(item.GridWidth >= 1 && item.GridHeight >= 1, item.Id);
                Assert.DoesNotThrow(() => _ = item.BulkValue, item.Id);
            }
        }

        [TestCase("item.minor-healing-potion", "1d8")]
        [TestCase("item.healing-potion-lesser", "2d8+5")]
        [TestCase("item.healing-potion-moderate", "3d8+10")]
        [TestCase("item.elixir-of-life-moderate", "5d6+12")]
        public void Healing_ComesFromEachGrade(string id, string healing)
        {
            Assert.AreEqual(healing, Item<ConsumableData>(id).Healing);
        }

        [Test]
        public void FullPlate_HasPlayerCoreNumbers()
        {
            var plate = Item<ArmorData>("item.full-plate");
            Assert.AreEqual(6, plate.AcBonus);
            Assert.AreEqual(0, plate.DexCap);
            Assert.AreEqual(-3, plate.CheckPenalty);
            Assert.AreEqual(-10, plate.SpeedPenalty);
            Assert.AreEqual(4, plate.Strength);
            Assert.AreEqual("4", plate.Bulk);
        }

        [Test]
        public void FundamentalRunes_HaveGmCoreValues()
        {
            for (var i = 1; i <= 3; i++)
            {
                var weapon = Item<RuneData>($"item.weapon-potency-rune-{i}");
                Assert.AreEqual(i, weapon.ItemBonus);
                Assert.AreEqual(i, weapon.PropertyRuneSlots);
                Assert.AreEqual(i, Item<RuneData>($"item.armor-potency-rune-{i}").ItemBonus);
            }

            Assert.AreEqual(1, Item<RuneData>("item.striking-rune").StrikingDice);
            Assert.AreEqual(2, Item<RuneData>("item.striking-rune-greater").StrikingDice);
            Assert.AreEqual(3, Item<RuneData>("item.striking-rune-major").StrikingDice);
            Assert.AreEqual(1, Item<RuneData>("item.resilient-rune").SaveBonus);
            Assert.AreEqual(2, Item<RuneData>("item.resilient-rune-greater").SaveBonus);
            Assert.AreEqual(3, Item<RuneData>("item.resilient-rune-major").SaveBonus);
            Assert.AreEqual(2, Item<RuneData>("item.weapon-potency-rune-1").Level);
            Assert.AreEqual(10, Item<RuneData>("item.weapon-potency-rune-2").Level);
            Assert.AreEqual(4, Item<RuneData>("item.striking-rune").Level);
        }

        [Test]
        public void Longsword_WithPlusTwoGreaterStriking_AttacksAtPlusTwoForThreeDice()
        {
            var magic = Item<MagicItemData>("item.magic-weapon-2-greater-striking");
            var runes = magic.Runes.Select(Item<RuneData>).ToList();
            var profile = ItemRunes.Weapon(Item<WeaponData>("item.longsword"), runes);

            Assert.AreEqual(2, profile.ItemBonus);
            Assert.AreEqual(3, profile.DamageDice.Count);
            Assert.AreEqual(8, profile.DamageDice.Sides);
        }

        [Test]
        public void RuneProblems_AreCaught()
        {
            var longsword = Item<WeaponData>("item.longsword");
            var flaming = Item<RuneData>("item.flaming");
            Assert.IsEmpty(ItemRunes.Problems(longsword, Runes("item.weapon-potency-rune-1", "item.striking-rune")));
            Assert.IsEmpty(ItemRunes.Problems(longsword, new List<RuneData> { Item<RuneData>("item.weapon-potency-rune-1"), flaming }));
            Assert.IsNotEmpty(ItemRunes.Problems(longsword, new List<RuneData> { flaming }), "a property rune needs potency");
            Assert.IsNotEmpty(ItemRunes.Problems(longsword, Runes("item.weapon-potency-rune-1", "item.weapon-potency-rune-2")), "one potency rune");
            Assert.IsNotEmpty(ItemRunes.Problems(longsword, Runes("item.resilient-rune")), "armor rune on a weapon");
            Assert.Throws<ArgumentException>(() => ItemRunes.Weapon(longsword, new List<RuneData> { flaming }));
        }

        [TestCase(1)]
        [TestCase(20)]
        public void FullPlateWithRunes_RaisesAcAndSaves(int level)
        {
            var hero = new Character("Test", level, new AttributeSet(4, 0, 2, 0, 1, 0), 8, 10, CoreAttribute.Strength);
            hero.Proficiencies[ProficiencyKeys.HeavyArmor] = ProficiencyRank.Trained;
            hero.Proficiencies[StandardStatistics.Fortitude] = ProficiencyRank.Trained;
            var plate = Item<ArmorData>("item.full-plate");

            ItemRunes.Wear(hero, plate, null);
            var ac = hero.ArmorClass().Dc;
            var fortitude = hero.GetStatistic(StandardStatistics.Fortitude).Modifier;

            ItemRunes.Wear(hero, plate, Runes("item.armor-potency-rune-2", "item.resilient-rune-greater"));
            Assert.AreEqual(ac + 2, hero.ArmorClass().Dc);
            Assert.AreEqual(fortitude + 2, hero.GetStatistic(StandardStatistics.Fortitude).Modifier);

            ItemRunes.Wear(hero, plate, null);
            Assert.AreEqual(fortitude, hero.GetStatistic(StandardStatistics.Fortitude).Modifier, "taking the runes off removes the save bonus");
        }

        [Test]
        public void ScrollsAndWands_AreGenericPerRank()
        {
            var scrolls = All<ConsumableData>().Where(c => c.ConsumableType == "scroll" && c.SpellRank.HasValue).ToList();
            CollectionAssert.AreEquivalent(Enumerable.Range(1, 10), scrolls.Select(s => s.SpellRank.Value));
            var wands = All<MagicItemData>().Where(m => m.Id.StartsWith("item.magic-wand-") && m.SpellRank.HasValue).ToList();
            CollectionAssert.AreEquivalent(Enumerable.Range(1, 9), wands.Select(w => w.SpellRank.Value));
        }

        [Test]
        public void Crossbow_FiresBolts()
        {
            Assert.AreEqual("item.bolts", Item<WeaponData>("item.crossbow").Ammunition);
        }

        [Test]
        public void HeftyHauler_RaisesBothLimits()
        {
            var hero = new Character("Test", 1, new AttributeSet(2, 0, 0, 0, 0, 0), 8, 10, CoreAttribute.Strength);
            Assert.AreEqual(7, hero.EncumberedBulkLimit);
            FeatEffects.Apply(hero, Registry.Get<FeatData>("feat.hefty-hauler"));
            Assert.AreEqual(9, hero.EncumberedBulkLimit);
            Assert.AreEqual(14, hero.MaximumBulkLimit);
            Assert.AreEqual(EncumbranceLevel.Unencumbered, hero.UpdateEncumbrance(Bulk.Of(9)));
        }

        [Test]
        public void NoSettingNames_InItems()
        {
            var banned = new[] { "golarion", "pathfinder society", "wayfinder", "witchwarg", "torag", "absalom", "avistan", "droskar", "cytillesh" };
            foreach (var item in All<ItemData>())
            {
                var text = (item.Name + " " + item.Description).ToLowerInvariant();
                foreach (var word in banned)
                {
                    Assert.IsFalse(Regex.IsMatch(text, $@"\b{word}"), $"{item.Id} mentions {word}");
                }
            }
        }
    }
}
