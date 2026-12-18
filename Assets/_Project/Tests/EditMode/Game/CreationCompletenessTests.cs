using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// HH-12 done test (owner requirement, 2026-12-18): every Player Core level-1 choice of every pickable class,
    /// ancestry, heritage and background is offered by character creation with all its options, and level-up offers
    /// every level 2–3 choice (and the boosts at 5). The expected choices are read straight from the content data;
    /// the offered ones from <see cref="CharacterDraft"/> and <see cref="LevelUpPlan"/>, which the creation and
    /// level-up screens draw. A choice the engine can't run yet must be named in <see cref="NotSupportedYet"/>.
    ///
    /// The walk is factored by source instead of the full class × ancestry × heritage × background product (about
    /// 150,000 heroes): an ancestry's, heritage's, background's and class's choices don't depend on each other, except
    /// which feats qualify, and that is checked for every class × ancestry pair.
    /// </summary>
    public class CreationCompletenessTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>
        /// Choices the rules give that creation or level-up can't offer yet, each with the reason. Keyed by the class
        /// (or "all") so the Batch 15 summary can list them. Never skip a choice without naming it here.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> NotSupportedYet = new Dictionary<string, string>
        {
            ["all: needsEngineSupport feats and spells"] = "Feats and spells marked needsEngineSupport are hidden in creation and level-up (they'd do nothing in play); list in docs/rules/engine-gaps.md.",
            ["all: optional deity"] = "Player Core lets any hero name a deity; only classes that need one (choosesSaint) pick a saint. A saint for others would also give the cleric's divine skill in CharacterFactory.",
            ["all: buy gear instead of the kit"] = "Every hero gets the class kit plus 15 gp; spending the 15 gp on gear piece by piece instead of the kit isn't offered.",
            ["class.oracle: saint"] = "Owner decision pending (HH-4): the rules don't make oracles pick a deity; the lore says they do.",
            ["class.exemplar: ikons"] = "An exemplar chooses three ikons at 1st level; ikons aren't data yet (HH-5: keepsake picks not built).",
            ["class.commander: tactics"] = "A commander's folio of tactics (and the three prepared) isn't built yet (HH-5).",
            ["class.kineticist: dual gate's second element"] = "A dual gate opens onto two elements; the element choice holds one subclass (multiple picks of one choice aren't built).",
            ["class.animist: second apparition"] = "An animist attunes to two apparitions at 1st level; only the primary apparition is a choice (HH-5: multiple apparitions not built).",
            ["class.alchemist: level-1 class feats"] = "Every alchemist level-1 class feat is needsEngineSupport, so creation offers them all marked \"rules not automated yet\" (they do nothing in play yet) rather than leave the slot empty.",
            ["class.alchemist: starting formulas"] = "The alchemist's formula book picks (common 1st-level alchemical formulas) wait for Create Consumable and advanced alchemy (HH-4).",
            ["class.witch: familiar abilities"] = "Familiars aren't built (HH-3), so the witch's familiar ability picks aren't offered; the familiar's spells are (the Spells step).",
            ["class.inventor: innovation item"] = "The weapon or armor innovation's own item (and the construct's form) isn't picked; the innovation and its modification are.",
        };

        /// <summary>Class features at level 1–5 whose pick isn't offered yet, by feature ID (none today).</summary>
        private static readonly HashSet<string> UnsupportedFeatureChoices = new HashSet<string>();

        // ---------- the walk ----------

        [Test]
        public void EveryPickableAncestryHeritageClassAndBackground_IsOffered()
        {
            var draft = new CharacterDraft(Registry);
            CollectionAssert.AreEquivalent(
                Registry.OfType<AncestryData>().Where(a => GameRelease.IsSelectable(a.PlayerSelectableFrom)).Select(a => a.Id),
                draft.AncestryOptions.Select(a => a.Id), "ancestries");
            CollectionAssert.AreEquivalent(
                Registry.OfType<ClassData>().Where(c => GameRelease.IsSelectable(c.PlayerSelectableFrom) && Crpg.Game.Settings.FirearmsGate.Allows(Registry, c)).Select(c => c.Id),
                draft.ClassOptions.Select(c => c.Id), "classes");
            CollectionAssert.AreEquivalent(Registry.OfType<BackgroundData>().Select(b => b.Id), draft.BackgroundOptions.Select(b => b.Id), "backgrounds");
            foreach (var ancestry in draft.AncestryOptions.ToList())
            {
                draft.SetAncestry(ancestry.Id);
                var expected = Registry.OfType<HeritageData>().Where(h => h.IsPlayerSelectable && (h.AncestryId == null || h.AncestryId == ancestry.Id)).Select(h => h.Id);
                CollectionAssert.AreEquivalent(expected, draft.HeritageOptions.Select(h => h.Id), ancestry.Id + " heritages (versatile ones included)");
                Assert.IsTrue(draft.HeritageOptions.Any(h => h.AncestryId == null) || !Registry.OfType<HeritageData>().Any(h => h.AncestryId == null && h.IsPlayerSelectable), "versatile heritages are offered");
            }
        }

        [Test]
        public void EveryStep_IsThere()
        {
            var draft = new CharacterDraft(Registry);
            var expected = new[]
            {
                CreationStep.Ancestry, CreationStep.Heritage, CreationStep.Background, CreationStep.Class, CreationStep.Boosts, CreationStep.Skills,
                CreationStep.Languages, CreationStep.Feats, CreationStep.Spells, CreationStep.Kit, CreationStep.Appearance, CreationStep.Voice,
                CreationStep.Portrait, CreationStep.Name, CreationStep.Review,
            };
            CollectionAssert.IsSubsetOf(expected, draft.Steps.ToList());
            CollectionAssert.IsNotEmpty(CreationCatalog.Voices, "voice sets");
            CollectionAssert.IsNotEmpty(CreationCatalog.Portraits, "portraits");
            CollectionAssert.IsNotEmpty(CreationCatalog.Pronouns, "pronouns");
            Assert.IsNotNull(draft.Voice, "a voice is picked to start with");
        }

        [Test]
        public void EveryAncestryAndHeritage_OffersItsLevel1Choices()
        {
            var failures = new List<string>();
            var probe = new CharacterDraft(Registry);
            foreach (var ancestry in probe.AncestryOptions.ToList())
            {
                probe.SetAncestry(ancestry.Id);
                foreach (var heritage in probe.HeritageOptions.ToList())
                {
                    var label = $"{ancestry.Id} / {heritage.Id}";
                    var draft = Fighter(ancestry.Id, heritage.Id);

                    // Boosts: the ancestry's free boosts, the two-free alternative, voluntary flaws (Player Core).
                    draft.AncestryTwoFree = false;
                    draft.AncestryFreeBoosts.Clear();
                    Expect(failures, draft.AncestryFreeBoostCount == ancestry.AttributeBoosts.Count(b => b == AncestryData.FreeBoost), label, "free ancestry boosts");
                    draft.AncestryTwoFree = true;
                    Expect(failures, draft.AncestryFreeBoostCount == 2 && !draft.AncestryFlaws.Any(), label, "two free boosts instead");
                    draft.AncestryTwoFree = false;
                    var flawed = ancestry.AttributeFlaws.Count;
                    Expect(failures, draft.VoluntaryFlawOptions.Count() == 6 - flawed, label, "voluntary flaws on every attribute the ancestry doesn't flaw");

                    // Heritage skill.
                    if (heritage.TrainsChosenSkill)
                    {
                        draft.HeritageSkill = null;
                        Expect(failures, draft.Problems(CreationStep.Heritage).Any(), label, "asks for the heritage's skill");
                    }

                    // Languages: the ancestry's own, plus its extras and one per point of Intelligence.
                    draft.AncestryTwoFree = true;
                    draft.AncestryFreeBoosts.Clear();
                    draft.AncestryFreeBoosts.AddRange(new[] { CoreAttribute.Strength, CoreAttribute.Constitution });
                    var intelligence = System.Math.Max(0, draft.Attributes()[CoreAttribute.Intelligence]);
                    var extra = ancestry.AdditionalLanguages + (ancestry.AdditionalLanguagesFromIntelligence ? intelligence : 0);
                    Expect(failures, draft.LanguageCount == extra, label, $"{extra} extra language(s), offered {draft.LanguageCount}");
                    Expect(failures, draft.AncestryLanguages.SequenceEqual(ancestry.Languages), label, "the ancestry's languages");
                    var world = Registry.OfType<SettingsData>().Where(s => s.Languages != null).SelectMany(s => s.Languages.Languages).Where(l => l?.Id != null).Select(l => l.Id)
                        .Concat(Registry.OfType<AncestryData>().SelectMany(a => a.Languages)).Distinct().Except(ancestry.Languages);
                    var offered = draft.LanguageOptions.ToList();
                    Expect(failures, world.All(offered.Contains), label, "every language of the setting it doesn't already speak");

                    // Feat slots: the class's ancestry slot, plus any the heritage grants.
                    var slots = draft.FeatSlots;
                    Expect(failures, slots.Count(s => s.Type == FeatRules.AncestrySlot) >= 1, label, "an ancestry feat slot");
                    foreach (var granted in heritage.GrantedFeatSlots)
                    {
                        Expect(failures, slots.Any(s => s.Type == granted && s.Source == heritage.Name), label, $"the heritage's {granted} feat slot");
                    }

                    CheckFeatSlots(draft, label, failures);
                }
            }

            CollectionAssert.IsEmpty(failures);
        }

        [Test]
        public void EveryBackground_OffersItsChoices()
        {
            var failures = new List<string>();
            foreach (var background in Registry.OfType<BackgroundData>().ToList())
            {
                var draft = CharacterCreationTests.HumanFighter();
                draft.SetBackground(background.Id);
                var label = background.Id;
                foreach (var option in background.AttributeBoostOptions)
                {
                    draft.BackgroundBoost = option;
                    draft.BackgroundFreeBoost = option == CoreAttribute.Wisdom ? CoreAttribute.Charisma : CoreAttribute.Wisdom;
                    Expect(failures, !draft.Problems(CreationStep.Boosts).Any(p => p.Contains("background boost")), label, $"{option} as its boost");
                }

                if (background.TrainedOneOf.Count > 0)
                {
                    Expect(failures, draft.Problems(CreationStep.Skills).Any(p => p.Contains("background")), label, "asks for its one-of skill");
                    foreach (var skill in background.TrainedOneOf)
                    {
                        draft.BackgroundOneOfSkill = skill;
                        Expect(failures, !draft.Problems(CreationStep.Skills).Any(p => p.Contains("background")), label, $"{skill} as its one-of skill");
                    }
                }

                Expect(failures, draft.AutomaticFeats.Contains(background.SkillFeat), label, "its skill feat is given");
                CheckAutomaticChoices(draft, label, failures);
            }

            CollectionAssert.IsEmpty(failures);
        }

        [Test]
        public void EveryPickableClass_OffersEveryLevel1Choice()
        {
            var failures = new List<string>();
            foreach (var cls in new CharacterDraft(Registry).ClassOptions.ToList())
            {
                var label = cls.Id;
                var draft = ClassDraft(cls.Id);

                // Subclass choices (doctrine, bloodline, instinct, cause, muse, order, patron, hunter's edge, racket,
                // methodology, mystery, style, research field, element, implement...): each with all its options.
                var expectedChoices = cls.SubclassChoices.Where(c => c.Level <= 1).Select(c => c.Key).ToList();
                CollectionAssert.AreEquivalent(expectedChoices, draft.SubclassChoices.Select(c => c.Key).ToList(), label + " subclass choices");
                foreach (var choice in draft.SubclassChoices.ToList())
                {
                    var all = Registry.OfType<SubclassData>().Where(s => s.ClassId == cls.Id && s.Choice == choice.Key && Crpg.Game.Settings.FirearmsGate.Allows(Registry, s)).ToList();
                    var parents = all.Select(s => s.RequiresSubclass).Distinct().ToList();
                    foreach (var parent in parents)
                    {
                        // Options that need another subclass show once that one is chosen (an armor innovation's modifications).
                        var withParent = ClassDraft(cls.Id, parent);
                        var offered = withParent.SubclassOptions(choice.Key).Select(s => s.Id).ToList();
                        var expected = all.Where(s => s.RequiresSubclass == null || s.RequiresSubclass == parent).Select(s => s.Id);
                        Expect(failures, expected.All(offered.Contains), label, $"{choice.Key} options{(parent != null ? " with " + parent : string.Empty)}: missing {string.Join(", ", expected.Except(offered))}");
                    }

                    foreach (var subclass in all)
                    {
                        CheckSubclass(cls, choice.Key, subclass, failures);
                    }
                }

                // Saint where the class needs one.
                if (cls.ChoosesSaint)
                {
                    Expect(failures, draft.IsCleric && draft.SaintOptions.Count() == Registry.OfType<SaintData>().Count(), label, "every saint offered");
                }

                // Key attribute and skills.
                var keys = cls.KeyAttributeOptions.Concat(draft.SubclassData.Where(s => s.KeyAttributeOption.HasValue).Select(s => s.KeyAttributeOption.Value)).Distinct();
                CollectionAssert.AreEquivalent(keys, draft.KeyAttributeOptions.ToList(), label + " key attribute options");
                if (cls.SkillTraining.TrainedOneOf.Count > 0)
                {
                    draft.ClassOneOfSkill = null;
                    Expect(failures, draft.Problems(CreationStep.Skills).Any(p => p.Contains("for your class")), label, "asks for the class's one-of skill");
                }

                // Class features with a pick at level 1.
                foreach (var featureId in cls.Levels.Where(l => l.Level == 1).SelectMany(l => l.Features))
                {
                    if (Registry.TryGet<ClassFeatureData>(featureId, out var feature) && feature.Choice != null && !UnsupportedFeatureChoices.Contains(featureId))
                    {
                        failures.Add($"{label}: level-1 feature {featureId} asks for a pick that creation doesn't offer (add it, or name it in UnsupportedFeatureChoices)");
                    }
                }

                // Spells: cantrips and rank 1 (repertoire, spellbook or familiar); prepared casters choose each day.
                CheckSpells(draft, label, failures);

                // Kit and money.
                if (!string.IsNullOrEmpty(cls.StartingKit))
                {
                    Expect(failures, draft.KitItems.Any(), label, "the kit's items are shown");
                }

                Expect(failures, CharacterDraft.StartingGold == 15, label, "15 gp (Player Core, step 8)");
            }

            CollectionAssert.IsEmpty(failures);
        }

        [Test]
        public void EveryClassAndAncestry_CanFillEveryFeatSlot()
        {
            var failures = new List<string>();
            var probe = new CharacterDraft(Registry);
            foreach (var cls in probe.ClassOptions.ToList())
            {
                foreach (var ancestry in probe.AncestryOptions.ToList())
                {
                    probe.SetAncestry(ancestry.Id);
                    var heritage = probe.HeritageOptions.First(h => h.AncestryId == ancestry.Id);
                    var draft = ClassDraft(cls.Id, null, ancestry.Id, heritage.Id);
                    CheckFeatSlots(draft, $"{cls.Id} / {ancestry.Id}", failures);
                }
            }

            CollectionAssert.IsEmpty(failures);
        }

        [Test]
        public void LevelUp_OffersEveryChoiceAt2And3_AndTheBoostsAt5()
        {
            var failures = new List<string>();
            foreach (var cls in new CharacterDraft(Registry).ClassOptions.ToList())
            {
                Assert.IsNotNull(cls.StartingKit, cls.Id + " has a starting kit to level up");
                foreach (var newLevel in new[] { 2, 3, 5 })
                {
                    var build = Registry.Get<BuildData>(cls.StartingKit).Clone();
                    build.Level = newLevel - 1;
                    build.LevelUps.Clear();
                    var plan = new LevelUpPlan(build, Registry);
                    var label = $"{cls.Id} level {newLevel}";
                    var subclasses = build.SubclassIds.Select(Registry.Get<SubclassData>).ToList();
                    var gains = cls.Levels.Concat(subclasses.SelectMany(s => s.Levels)).Where(l => l.Level == newLevel).ToList();

                    // General, skill, class and ancestry feats: every slot, each with something to take.
                    CollectionAssert.AreEquivalent(gains.SelectMany(l => l.FeatSlots).ToList(), plan.FeatSlots.ToList(), label + " feat slots");
                    for (var i = 0; i < plan.FeatSlots.Count; i++)
                    {
                        Expect(failures, plan.FeatOptions(i).Any(), label, $"something to take in the {plan.FeatSlots[i]} slot");
                    }

                    // Skill increases and attribute boosts.
                    Expect(failures, plan.SkillIncreaseCount == gains.Sum(l => l.SkillIncreases), label, "skill increases");
                    if (plan.SkillIncreaseCount > 0)
                    {
                        Expect(failures, plan.SkillIncreaseOptions.Any(), label, "skills to increase");
                    }

                    Expect(failures, plan.AttributeBoostCount == gains.Sum(l => l.AttributeBoosts), label, "attribute boosts");
                    if (newLevel == 5)
                    {
                        Expect(failures, plan.AttributeBoostCount == 4, label, "four boosts at 5 (Player Core)");
                        Expect(failures, plan.FeatSlots.Contains(FeatRules.AncestrySlot), label, "an ancestry feat at 5");
                    }

                    // Subclass choices made at this level (a champion's blessing, an exemplar's root epithet).
                    foreach (var choice in cls.SubclassChoices.Where(c => c.Level == newLevel))
                    {
                        var expected = Registry.OfType<SubclassData>().Where(s => s.ClassId == cls.Id && s.Choice == choice.Key && s.RequiresSubclass == null && Crpg.Game.Settings.FirearmsGate.Allows(Registry, s)).Select(s => s.Id);
                        Expect(failures, plan.SubclassChoices.Any(c => c.Key == choice.Key), label, $"the {choice.Key} choice");
                        var offered = plan.SubclassOptions(choice.Key).Select(s => s.Id).ToList();
                        Expect(failures, expected.All(offered.Contains), label, $"every {choice.Key}: missing {string.Join(", ", expected.Except(offered))}");
                    }

                    // Class features that ask for a pick.
                    foreach (var featureId in gains.SelectMany(l => l.Features))
                    {
                        if (Registry.TryGet<ClassFeatureData>(featureId, out var feature) && feature.Choice != null && !UnsupportedFeatureChoices.Contains(featureId))
                        {
                            Expect(failures, plan.ChoiceFeatures.Any(f => f.Id == featureId) && plan.FeatureChoiceOptions(feature).Any(), label, $"the pick for {featureId}");
                        }
                    }

                    // Feats granted at this level that ask for a pick aren't offered by level-up yet: none may exist.
                    foreach (var featId in gains.SelectMany(l => l.GrantedFeats))
                    {
                        if (Registry.TryGet<FeatData>(featId, out var feat) && feat.Choice != null)
                        {
                            failures.Add($"{label}: granted feat {featId} asks for a pick that level-up doesn't offer");
                        }
                    }

                    // New spells: repertoire additions, signature spells, spellbook additions.
                    var casting = cls.Spellcasting;
                    if (casting?.Type == CastingType.Spontaneous && casting.Repertoire.Count > 0)
                    {
                        for (var rank = 0; rank <= SpellcastingData.MaxRank; rank++)
                        {
                            if (casting.RepertoireAt(newLevel, rank) > casting.RepertoireAt(newLevel - 1, rank))
                            {
                                Expect(failures, plan.SpellGroups.Any(g => g.Key == $"repertoire.{rank}"), label, $"new rank {rank} repertoire spells");
                            }
                        }

                        if (casting.SignatureSpellsFrom == newLevel)
                        {
                            Expect(failures, plan.SpellGroups.Any(g => g.Signature), label, "signature spells");
                        }
                    }

                    if (casting?.SpellbookStart != null && casting.SpellbookStart.SpellsPerLevel > 0)
                    {
                        Expect(failures, plan.SpellGroups.Any(g => g.Key == "spellbook"), label, "new spellbook spells");
                    }
                }
            }

            CollectionAssert.IsEmpty(failures);
        }

        [Test]
        public void TheAllowList_NamesRealClasses()
        {
            foreach (var key in NotSupportedYet.Keys)
            {
                var owner = key.Substring(0, key.IndexOf(':'));
                Assert.IsTrue(owner == "all" || Registry.TryGet<ClassData>(owner, out _), $"\"{key}\" names a class that exists");
                Assert.IsFalse(string.IsNullOrWhiteSpace(NotSupportedYet[key]), key + " says why");
            }
        }

        [Test]
        public void NewChoices_RoundTripThroughTheBuild()
        {
            var draft = CharacterCreationTests.HumanFighter();
            draft.VoluntaryFlaws.Add(CoreAttribute.Charisma);
            draft.Languages.Add(draft.LanguageOptions.First());
            draft.Pronouns = "they/them";
            draft.Age = 31;
            draft.Voice = CreationCatalog.Voices[2].Id;
            CollectionAssert.IsEmpty(draft.Steps.SelectMany(draft.Problems));

            var build = draft.ToBuild("build.player");
            var built = CharacterFactory.Create(build, Registry);
            Assert.AreEqual(-1, built.Character.Attributes[CoreAttribute.Charisma], "the voluntary flaw lowers Charisma");
            var copy = CharacterDraft.FromBuild(build.Clone(), Registry);
            CollectionAssert.AreEqual(draft.VoluntaryFlaws, copy.VoluntaryFlaws);
            CollectionAssert.AreEqual(draft.Languages, copy.Languages);
            Assert.AreEqual("they/them", copy.Pronouns);
            Assert.AreEqual(31, copy.Age);
            Assert.AreEqual(draft.Voice, copy.Voice);

            draft.VoluntaryFlaws.Add(CoreAttribute.Charisma);
            Assert.That(draft.Problems(CreationStep.Boosts), Has.Some.Contains("different attribute"));
        }

        [Test]
        public void DraconicSorcerer_PicksItsDragon_WhichSetsTraditionAndSkill()
        {
            if (!Registry.TryGet<SubclassData>("subclass.sorcerer.draconic", out var draconic) || draconic.Variants.Count == 0)
            {
                Assert.Ignore("no draconic bloodline in the data");
            }

            var draft = new CharacterDraft(Registry);
            draft.SetClass("class.sorcerer");
            draft.SetSubclass("bloodline", draconic.Id);
            Assert.That(draft.Problems(CreationStep.Class), Has.Some.Contains(draconic.Name));
            Assert.IsNull(draft.Tradition, "no tradition until the dragon is picked");
            var variant = draconic.Variants.First(v => v.Tradition != null && v.TrainedSkill != null);
            draft.SubclassVariant = variant.Name;
            CollectionAssert.IsEmpty(draft.Problems(CreationStep.Class));
            Assert.AreEqual(variant.Tradition, draft.Tradition);
            Assert.IsFalse(draft.SubclassOneOfChoices.Contains(draconic), "the dragon settles the bloodline's skill");
            Assert.AreEqual(variant.Name, draft.ToBuild("build.x").SubclassVariant);
            Assert.Contains(variant.TrainedSkill, draft.ToBuild("build.x").TrainedSkills);
        }

        // ---------- checks ----------

        private static void CheckSubclass(ClassData cls, string choiceKey, SubclassData subclass, List<string> failures)
        {
            var label = $"{cls.Id} {subclass.Id}";
            var draft = ClassDraft(cls.Id, subclass.RequiresSubclass);
            draft.SetSubclass(choiceKey, subclass.Id);
            FillChoices(draft, null, withVariant: false); // a new innovation drops the old one's modification
            draft.SubclassVariant = null;
            if (subclass.Variants.Count > 0)
            {
                Expect(failures, draft.VariantOptions.Count == subclass.Variants.Count, label, "all its versions");
                Expect(failures, draft.Problems(CreationStep.Class).Any(), label, "asks for its version");
                draft.SubclassVariant = subclass.Variants[0].Name;
            }

            if (subclass.TrainedOneOf.Count > 0 && draft.SubclassOneOfChoices.Contains(subclass))
            {
                draft.SubclassOneOfSkills.Remove(subclass.Id); // ClassDraft already answered it
                Expect(failures, draft.Problems(CreationStep.Skills).Any(p => p.Contains(subclass.Name)), label, "asks for its one-of skill");
            }

            foreach (var slot in subclass.Levels.Where(l => l.Level == 1).SelectMany(l => l.FeatSlots))
            {
                Expect(failures, draft.FeatSlots.Any(s => s.Type == slot && s.Source == subclass.Name), label, $"its level-1 {slot} feat slot");
            }

            foreach (var featureId in subclass.Levels.Where(l => l.Level == 1).SelectMany(l => l.Features))
            {
                if (Registry.TryGet<ClassFeatureData>(featureId, out var feature) && feature.Choice != null && !UnsupportedFeatureChoices.Contains(featureId))
                {
                    failures.Add($"{label}: level-1 feature {featureId} asks for a pick that creation doesn't offer");
                }
            }

            CheckAutomaticChoices(draft, label, failures);
            CheckSpells(draft, label, failures);
        }

        /// <summary>Granted feats that ask for a pick (Domain Initiate's domain, an animal order's companion) offer it.</summary>
        private static void CheckAutomaticChoices(CharacterDraft draft, string label, List<string> failures)
        {
            var preview = draft.Preview(includeFeats: false);
            if (preview == null)
            {
                failures.Add($"{label}: no preview");
                return;
            }

            var context = FeatRules.ContextFor(preview, Registry, draft.AutomaticFeats);
            var offered = draft.AutomaticChoices().ToList();
            foreach (var id in draft.AutomaticFeats.Distinct())
            {
                if (!Registry.TryGet<FeatData>(id, out var feat) || feat.Choice == null || FeatChoiceRules.Required(feat, context) == 0)
                {
                    continue;
                }

                var shown = offered.FirstOrDefault(o => o.feat.Id == id);
                Expect(failures, shown.feat != null, label, $"the pick for granted feat {id}");
                if (shown.feat != null)
                {
                    var expected = FeatChoiceRules.Options(feat, context, Registry).ToList();
                    Expect(failures, expected.All(o => shown.options.Contains(o)), label, $"every option of {id}: missing {string.Join(", ", expected.Except(shown.options))}");
                }
            }
        }

        /// <summary>Every slot offers every feat that fits and qualifies; any it leaves out must be needsEngineSupport.</summary>
        private static void CheckFeatSlots(CharacterDraft draft, string label, List<string> failures)
        {
            var preview = draft.Preview(includeFeats: false);
            if (preview == null)
            {
                failures.Add($"{label}: no preview");
                return;
            }

            var context = FeatRules.ContextFor(preview, Registry, draft.AutomaticFeats);
            var slots = draft.FeatSlots;
            var saved = draft.Feats.ToList();
            draft.Feats.Clear();
            for (var i = 0; i < slots.Count; i++)
            {
                var expected = Registry.OfType<FeatData>()
                    .Where(f => FeatRules.FitsSlot(f, slots[i].Type, context) && !FeatRules.UnmetPrerequisites(f, context).Any() && Crpg.Game.Settings.FirearmsGate.Allows(Registry, f))
                    .Where(f => f.Repeatable || !context.Feats.Contains(f.Id))
                    .Select(f => f.Id).ToList();
                draft.HideUnsupportedFeats = false;
                var all = draft.FeatOptions(i).Select(f => f.Id).ToList();
                draft.HideUnsupportedFeats = true;
                var shown = draft.FeatOptions(i).ToList();
                Expect(failures, expected.All(all.Contains), label, $"{slots[i].Type} slot ({slots[i].Source}) misses {string.Join(", ", expected.Except(all))}");
                Expect(failures, shown.Count > 0, label, $"something to take in the {slots[i].Type} slot ({slots[i].Source})");

                // Left out only when the engine can't run it (NotSupportedYet "all: needsEngineSupport feats and spells").
                var hidden = all.Except(shown.Select(f => f.Id)).Select(Registry.Get<FeatData>).Where(f => !f.NeedsEngineSupport).Select(f => f.Id).ToList();
                Expect(failures, hidden.Count == 0, label, $"hides feats that work: {string.Join(", ", hidden)}");
            }

            draft.Feats.AddRange(saved);
        }

        private static void CheckSpells(CharacterDraft draft, string label, List<string> failures)
        {
            var casting = draft.Class?.Spellcasting;
            if (casting == null)
            {
                return;
            }

            if (draft.VariantSubclass != null && draft.ChosenVariant == null)
            {
                draft.SubclassVariant = draft.VariantOptions[0].Name;
            }

            Expect(failures, draft.Tradition != null, label, "a spell tradition once every choice is made");
            if (casting.SpellbookStart != null)
            {
                Expect(failures, draft.ChoosesSpells, label, "picks its starting spellbook (or familiar's) spells");
                Expect(failures, draft.SpellsToChoose(true) == System.Math.Min(casting.SpellbookStart.Cantrips, draft.SpellOptions(true).Count()), label, "spellbook cantrips");
                Expect(failures, draft.SpellsToChoose(false) == System.Math.Min(casting.SpellbookStart.Spells, draft.SpellOptions(false).Count()), label, "spellbook rank-1 spells");
            }
            else if (casting.Type == CastingType.Spontaneous)
            {
                var row = casting.Repertoire.FirstOrDefault(r => r.Level == 1);
                Expect(failures, row != null && draft.ChoosesSpells, label, "picks a repertoire");
                if (row != null)
                {
                    Expect(failures, draft.SpellsToChoose(true) == System.Math.Min(row.Cantrips, draft.SpellOptions(true).Count()), label, "repertoire cantrips");
                    Expect(failures, draft.SpellsToChoose(false) == System.Math.Min(row.Ranks.FirstOrDefault(), draft.SpellOptions(false).Count()), label, "repertoire rank-1 spells");
                }
            }

            if (draft.ChoosesSpells && draft.Tradition != null)
            {
                Expect(failures, draft.SpellOptions(true).Any(), label, "cantrips to pick");
            }
        }

        // ---------- helpers ----------

        private static void Expect(List<string> failures, bool ok, string label, string what)
        {
            if (!ok)
            {
                failures.Add($"{label}: {what}");
            }
        }

        /// <summary>The finished human fighter moved to another ancestry and heritage.</summary>
        private static CharacterDraft Fighter(string ancestryId, string heritageId)
        {
            var draft = CharacterCreationTests.HumanFighter();
            draft.SetAncestry(ancestryId);
            draft.HeritageId = heritageId;
            if (draft.Heritage.TrainsChosenSkill)
            {
                draft.HeritageSkill = "skill.arcana";
            }

            draft.AncestryTwoFree = true;
            draft.AncestryFreeBoosts.Clear();
            draft.AncestryFreeBoosts.AddRange(new[] { CoreAttribute.Strength, CoreAttribute.Constitution });
            return draft;
        }

        /// <summary>
        /// A draft of the class with every class choice made (first option each; <paramref name="parent"/> first where
        /// a choice offers it, so options that need it show).
        /// </summary>
        private static CharacterDraft ClassDraft(string classId, string parent = null, string ancestryId = "ancestry.human", string heritageId = "heritage.versatile-human")
        {
            var draft = new CharacterDraft(Registry);
            draft.SetAncestry(ancestryId);
            draft.HeritageId = heritageId;
            if (draft.Heritage.TrainsChosenSkill)
            {
                draft.HeritageSkill = "skill.arcana";
            }

            draft.SetBackground("background.guard");
            draft.SetClass(classId);
            FillChoices(draft, parent, withVariant: true);
            if (draft.IsCleric)
            {
                draft.SaintId = draft.SaintOptions.First().Id;
            }

            draft.ClassOneOfSkill = draft.Class.SkillTraining.TrainedOneOf.FirstOrDefault();
            return draft;
        }

        /// <summary>Makes every level-1 subclass choice not made yet (the first option, or the parent where offered).</summary>
        private static void FillChoices(CharacterDraft draft, string parent, bool withVariant)
        {
            foreach (var choice in draft.SubclassChoices.ToList())
            {
                if (draft.Subclasses.TryGetValue(choice.Key, out var made) && made != null)
                {
                    continue;
                }

                var options = draft.SubclassOptions(choice.Key).ToList();
                var pick = options.FirstOrDefault(s => s.Id == parent) ?? options.FirstOrDefault();
                if (pick != null)
                {
                    draft.SetSubclass(choice.Key, pick.Id);
                }
            }

            if (withVariant && draft.VariantSubclass != null && draft.ChosenVariant == null)
            {
                draft.SubclassVariant = draft.VariantOptions[0].Name;
            }

            foreach (var subclass in draft.SubclassOneOfChoices.ToList())
            {
                draft.SubclassOneOfSkills[subclass.Id] = subclass.TrainedOneOf[0];
            }
        }
    }
}
