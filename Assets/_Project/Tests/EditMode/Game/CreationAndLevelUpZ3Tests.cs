using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Party;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// Z-3: unbuilt spells and feats are never offered (creation, Prepare Spells, level-up), and a home-made cleric's
    /// starting kit follows their saint and doctrine.
    /// </summary>
    public class CreationAndLevelUpZ3Tests
    {
        private const string Doctrine = "doctrine";
        private const string Warpriest = "subclass.cleric.warpriest";
        private const string Cloistered = "subclass.cleric.cloistered";
        private const string ClericKit = "build.quickstart-cleric";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>The quick-start cleric's choices with another doctrine and saint: a complete home-made cleric.</summary>
        private static CharacterDraft Cleric(string doctrine, string saintId)
        {
            var draft = CharacterDraft.FromBuild(Registry.Get<BuildData>(ClericKit), Registry);
            draft.Subclasses[Doctrine] = doctrine;
            draft.SaintId = saintId;
            return draft;
        }

        // ---------- starting kit (D12) ----------

        [Test]
        public void AWarpriestMadeFromScratch_StartsInArmorTheyAreTrainedIn_WithAShield()
        {
            var kit = Registry.Get<BuildData>(ClericKit);
            var build = Cleric(Warpriest, kit.SaintId).ToBuild("build.player");

            Assert.IsNotNull(build.Shield, "a warpriest starts with a shield");
            Assert.IsTrue(Registry.TryGet<ShieldData>(build.Shield, out _), build.Shield);
            Assert.IsTrue(Registry.TryGet<ArmorData>(build.Armor, out var armor), "a warpriest starts with armor");
            Assert.IsTrue(armor.Category == ArmorCategory.Light || armor.Category == ArmorCategory.Medium, $"{armor.Name} is real armor, not clothing");

            var member = new PartyMember(build, Registry);
            Assert.GreaterOrEqual(member.Character.Proficiencies[ArmorData.ProficiencyKeyFor(armor.Category)], ProficiencyRank.Trained, "trained in the armor they start in");
            Assert.IsTrue(member.Built.HasFeat("feat.shield-block"), "the first doctrine gives Shield Block, so the shield is of use");
            Assert.AreEqual(build.Armor, member.Inventory.Equipment.Armor?.ItemId, "the armor is worn");
            Assert.AreEqual(build.Shield, member.Inventory.Equipment.OffHand?.ItemId, "the shield is in the off hand");
            Assert.IsNotNull(member.Inventory.Equipment.MainHand, "and a weapon in the other");
        }

        [Test]
        public void ACloisteredCleric_KeepsTheClassKitsClothing_AndNoShield()
        {
            var kit = Registry.Get<BuildData>(ClericKit);
            var build = Cleric(Cloistered, kit.SaintId).ToBuild("build.player");
            Assert.AreEqual(kit.Armor, build.Armor);
            Assert.AreEqual(kit.Shield, build.Shield);
        }

        [Test]
        public void AHomeMadeCleric_StartsWithTheirSaintsFavoredWeapon()
        {
            var kit = Registry.Get<BuildData>(ClericKit);
            foreach (var saint in Registry.OfType<SaintData>())
            {
                foreach (var doctrine in new[] { Cloistered, Warpriest })
                {
                    var build = Cleric(doctrine, saint.Id).ToBuild("build.player");
                    Assert.IsTrue(Registry.TryGet<WeaponData>(saint.FavoredWeapon, out _), $"{saint.Id}: {saint.FavoredWeapon} is in the item data");
                    Assert.AreEqual(saint.FavoredWeapon, build.Weapons.First(), $"{saint.Id} {doctrine}");
                    Assert.AreEqual(kit.Weapons.Count, build.Weapons.Count, "it takes the place of the kit's weapon; nothing is added");
                    Assert.AreEqual(build.Weapons.Count, build.Weapons.Distinct().Count(), "no weapon twice");
                    CollectionAssert.AreEqual(kit.Gear, build.Gear);
                }
            }
        }

        [Test]
        public void WithNoFavoredWeaponToGive_TheKitsOwnWeaponStays()
        {
            // No saint chosen yet stands in for "the favored weapon isn't in the item data": the same fallback runs.
            var kit = Registry.Get<BuildData>(ClericKit);
            var build = Cleric(Cloistered, null).ToBuild("build.player");
            CollectionAssert.AreEqual(kit.Weapons, build.Weapons);
            CollectionAssert.Contains(build.Weapons, "item.mace");
        }

        [Test]
        public void OnlyClassesThatSaySo_SwapInAFavoredWeapon()
        {
            Assert.IsTrue(Registry.Get<ClassData>("class.cleric").StartingKitUsesFavoredWeapon);
            var fighter = CharacterCreationTests.HumanFighter();
            fighter.SaintId = Registry.OfType<SaintData>().First().Id;
            CollectionAssert.AreEqual(Registry.Get<BuildData>("build.quickstart-fighter").Weapons, fighter.ToBuild("build.player").Weapons);
        }

        // ---------- unbuilt spells and feats (R5-17, D11) ----------

        /// <summary>A draft of each spellcasting class with each of its subclass options in turn (the rest set to the first).</summary>
        private static IEnumerable<CharacterDraft> CasterDrafts()
        {
            foreach (var cls in Registry.OfType<ClassData>().Where(c => c.Spellcasting != null))
            {
                var choices = cls.SubclassChoices.Where(c => c.Level <= 1).ToList();
                var plain = new CharacterDraft(Registry);
                plain.SetClass(cls.Id);
                foreach (var choice in choices)
                {
                    plain.Subclasses[choice.Key] = plain.SubclassOptions(choice.Key).First().Id;
                }

                yield return plain;
                foreach (var choice in choices)
                {
                    foreach (var option in plain.SubclassOptions(choice.Key).ToList())
                    {
                        var draft = new CharacterDraft(Registry);
                        draft.SetClass(cls.Id);
                        foreach (var other in choices)
                        {
                            draft.Subclasses[other.Key] = other.Key == choice.Key ? option.Id : draft.SubclassOptions(other.Key).First().Id;
                        }

                        yield return draft;
                    }
                }
            }
        }

        [Test]
        public void Creation_NeverOffersASpellTheGameCantCastYet()
        {
            var checkedSome = false;
            foreach (var draft in CasterDrafts())
            {
                var label = $"{draft.ClassId} {string.Join("/", draft.Subclasses.Values)}";
                foreach (var cantrips in new[] { true, false })
                {
                    var options = draft.SpellOptions(cantrips).ToList();
                    Assert.IsFalse(options.Any(s => s.NeedsEngineSupport), $"{label}: {string.Join(", ", options.Where(s => s.NeedsEngineSupport).Select(s => s.Name))}");

                    // A bloodline whose tradition comes from a later pick (draconic) has no list yet.
                    if (draft.ChoosesSpells && draft.Tradition != null)
                    {
                        Assert.IsNotEmpty(options, $"{label}: still something to pick ({(cantrips ? "cantrips" : "rank 1")})");
                        checkedSome = true;
                    }
                }

                Assert.IsFalse(draft.CurriculumOptions.Any(s => s.NeedsEngineSupport), $"{label}: curriculum");
            }

            Assert.IsTrue(checkedSome, "at least one class picks spells at creation");
        }

        [Test]
        public void Creation_HidingSpells_IsASwitch_LikeFeats()
        {
            var unbuilt = Registry.OfType<SpellData>().Where(s => s.NeedsEngineSupport && !s.IsFocus && s.Rank == 1).ToList();
            Assert.IsNotEmpty(unbuilt, "the data still has rank 1 spells the engine can't cast (if not, this test can go)");
            var draft = CasterDrafts().First(d => d.Tradition != null && unbuilt.Any(s => s.Traditions.Contains(d.Tradition)));
            Assert.IsTrue(draft.HideUnsupportedSpells, "on by default");
            var hidden = draft.SpellOptions(cantrips: false).Count();
            draft.HideUnsupportedSpells = false;
            Assert.Greater(draft.SpellOptions(cantrips: false).Count(), hidden);
        }

        [Test]
        public void PrepareSpells_OffersOnlySpellsTheGameCanCast()
        {
            var cleric = new PartyMember(Registry.Get<BuildData>(ClericKit).Clone(), Registry).Spells;
            Assert.IsTrue(cleric.IsPrepared);
            Assert.IsNotEmpty(cleric.Prepared.Slots);
            foreach (var slot in cleric.Prepared.Slots)
            {
                var offered = cleric.OfferedFor(slot).ToList();
                Assert.IsNotEmpty(offered, $"rank {slot.Rank} {slot.Label}");
                Assert.IsFalse(offered.Any(s => s.NeedsEngineSupport), string.Join(", ", offered.Where(s => s.NeedsEngineSupport).Select(s => s.Name)));
                var allowed = cleric.PreparableFor(slot).Select(s => s.Id).ToList();
                CollectionAssert.IsSubsetOf(offered.Select(s => s.Id).ToList(), allowed, "offered spells are all allowed ones");
            }

            for (var i = 0; i < cleric.CantripCount; i++)
            {
                var offered = cleric.OfferedCantrips(i).ToList();
                Assert.IsNotEmpty(offered, $"cantrip {i}");
                Assert.IsFalse(offered.Any(s => s.NeedsEngineSupport));
            }
        }

        [TestCase("build.quickstart-fighter")]
        [TestCase("build.quickstart-rogue")]
        [TestCase("build.quickstart-cleric")]
        [TestCase("build.quickstart-sorcerer")]
        [TestCase("build.vance")]
        public void LevelUp_HidesUnbuiltFeatsAndSpells_AtLevels2And3(string buildId)
        {
            var build = Registry.Get<BuildData>(buildId).Clone();
            while (build.Level < 3)
            {
                var plan = new LevelUpPlan(build, Registry);
                Assert.IsTrue(plan.HideUnsupported, "on by default");
                for (var slot = 0; slot < plan.FeatSlots.Count; slot++)
                {
                    var options = plan.FeatOptions(slot).ToList();

                    // A slot with nothing built to offer shows everything instead (so the level can be finished).
                    Assert.IsTrue(options.All(f => !f.NeedsEngineSupport) || options.All(f => f.NeedsEngineSupport),
                        $"{buildId} level {plan.NewLevel} {plan.FeatSlots[slot]}: {string.Join(", ", options.Where(f => f.NeedsEngineSupport).Select(f => f.Name))}");
                }

                foreach (var group in plan.SpellGroups.Where(g => !g.Signature))
                {
                    Assert.IsFalse(group.Options.Any(s => s.NeedsEngineSupport), $"{buildId} level {plan.NewLevel} {group.Label}");
                }

                // Go on to the next level with everything allowed, so this test only depends on the hiding above.
                var fill = new LevelUpPlan(build, Registry) { HideUnsupported = false };
                build = LevelingTests.AutoFill(fill).Apply();
            }
        }

        [Test]
        public void LevelUp_WithHidingOff_OffersMore()
        {
            var build = Registry.Get<BuildData>("build.quickstart-fighter").Clone();
            var plan = new LevelUpPlan(build, Registry);
            var classSlot = plan.FeatSlots.ToList().IndexOf(FeatRules.ClassSlot);
            Assert.GreaterOrEqual(classSlot, 0, "a fighter picks a class feat at level 2");
            var hidden = plan.FeatOptions(classSlot).ToList();
            Assert.IsNotEmpty(hidden);
            Assert.IsFalse(hidden.Any(f => f.NeedsEngineSupport));
            plan.HideUnsupported = false;
            Assert.Greater(plan.FeatOptions(classSlot).Count(), hidden.Count, "the level 2 fighter feats the engine can't run yet come back");
        }

        [Test]
        public void OfferedFeats_FallBackToEverything_WhenNothingIsBuilt()
        {
            var built = new FeatData { Id = "feat.test-built", Name = "Built" };
            var unbuilt = new FeatData { Id = "feat.test-unbuilt", Name = "Unbuilt", NeedsEngineSupport = true };

            CollectionAssert.AreEqual(new[] { built }, EngineSupport.Offered(new[] { built, unbuilt }));
            CollectionAssert.AreEqual(new[] { unbuilt }, EngineSupport.Offered(new[] { unbuilt }), "never an empty slot");
            CollectionAssert.AreEqual(new[] { built, unbuilt }, EngineSupport.Offered(new[] { built, unbuilt }, hide: false));
            CollectionAssert.IsEmpty(EngineSupport.Offered(new[] { new SpellData { Id = "spell.test", NeedsEngineSupport = true } }).ToList(), "spells have no fallback: a pick group just gets smaller");
        }
    }
}
