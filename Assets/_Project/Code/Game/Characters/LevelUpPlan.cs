using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Creatures;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Characters
{
    /// <summary>
    /// The choices for reaching the next level, read from the class (and subclass) data: feat slots, skill increases,
    /// attribute boosts, new class features. The player fills them in; <see cref="Apply"/> records them in the build.
    /// Works for any level 2–20.
    /// </summary>
    public sealed partial class LevelUpPlan
    {
        private readonly ContentRegistry _registry;
        private readonly BuildData _build;

        public LevelUpPlan(BuildData build, ContentRegistry registry)
        {
            _build = build ?? throw new ArgumentNullException(nameof(build));
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            if (build.Level >= Character.MaxLevel)
            {
                throw new InvalidOperationException($"{build.Name} is already level {Character.MaxLevel}.");
            }

            var classData = registry.Get<ClassData>(build.ClassId);
            var levels = classData.Levels.Concat(build.SubclassIds.Select(registry.Get<SubclassData>).SelectMany(s => s.Levels))
                .Where(l => l.Level == NewLevel).ToList();
            FeatSlots = levels.SelectMany(l => l.FeatSlots).ToList();
            Features = levels.SelectMany(l => l.Features).ToList();
            SkillIncreaseCount = levels.Sum(l => l.SkillIncreases);
            AttributeBoostCount = levels.Sum(l => l.AttributeBoosts);
            FeatPicks = new FeatPicks(registry);
            Before = CharacterFactory.Create(build, registry);
        }

        public int NewLevel => _build.Level + 1;

        public BuiltCharacter Before { get; }

        public IReadOnlyList<string> FeatSlots { get; }

        /// <summary>Class feature IDs gained at the new level.</summary>
        public IReadOnlyList<string> Features { get; }

        public int SkillIncreaseCount { get; }

        public int AttributeBoostCount { get; }

        /// <summary>Picks for feats that ask for a choice, by slot.</summary>
        public FeatPicks FeatPicks { get; private set; }

        /// <summary>The feat for each slot, by index.</summary>
        public List<string> Feats { get; } = new List<string>();

        public List<string> SkillIncreases { get; } = new List<string>();

        public List<CoreAttribute> AttributeBoosts { get; } = new List<CoreAttribute>();

        public void SetFeat(int slot, string featId)
        {
            while (Feats.Count <= slot)
            {
                Feats.Add(null);
            }

            if (Feats[slot] != featId)
            {
                FeatPicks.Clear(slot);
            }

            Feats[slot] = featId;
        }

        public string FeatAt(int slot) => slot < Feats.Count ? Feats[slot] : null;

        /// <summary>Max HP gained (class HP + Con, plus per-level feat bonuses like Toughness).</summary>
        public int HitPointGain => (Preview(includeFeats: false)?.Character.MaxHitPoints ?? Before.Character.MaxHitPoints) - Before.Character.MaxHitPoints;

        /// <summary>Skills a skill increase may raise now (trained → expert at any level, master from 7, legendary from 15).</summary>
        public IEnumerable<string> SkillIncreaseOptions
        {
            get
            {
                var character = Before.Character;
                return StandardStatistics.Skills.Select(s => s.Id)
                    .Concat(character.Proficiencies.All.Keys.Where(k => k.StartsWith("skill.lore.", StringComparison.Ordinal)))
                    .Distinct()
                    .Where(s => CanRaise(character.Proficiencies[s] + SkillIncreases.Count(x => x == s)))
                    .OrderBy(s => s);
            }
        }

        public IEnumerable<FeatData> FeatOptions(int slot)
        {
            if (slot >= FeatSlots.Count)
            {
                return Enumerable.Empty<FeatData>();
            }

            var context = Context(exceptSlot: slot);
            return context == null ? Enumerable.Empty<FeatData>() : EngineSupport.Offered(FeatRules.Options(_registry, FeatSlots[slot], context), HideUnsupported);
        }

        /// <summary>
        /// Z-3 (R5-17): leave out feats and spells marked needsEngineSupport, as creation does (on for this release:
        /// they would do nothing in play). A feat slot with nothing else to offer still shows them, so a level can
        /// always be finished.
        /// </summary>
        public bool HideUnsupported { get; set; } = true;

        /// <summary>The feat whose choice is shown for a slot: the slot's feat, or the feat it grants.</summary>
        public FeatData ChoiceFeat(int slot, bool forGranted)
        {
            var id = FeatAt(slot);
            if (id == null)
            {
                return null;
            }

            return forGranted ? FeatPicks.GrantedFeat(slot, id) : _registry.Get<FeatData>(id);
        }

        /// <summary>What may be picked for a slot's feat (or the feat it grants), and how many picks it needs.</summary>
        public IReadOnlyList<string> ChoiceOptions(int slot, bool forGranted, out int required)
        {
            var feat = ChoiceFeat(slot, forGranted);
            var context = Context(exceptSlot: slot);
            required = feat == null || context == null ? 0 : FeatChoiceRules.Required(feat, context);
            return required == 0 ? new List<string>() : EngineSupport.OfferedPicks(feat, FeatChoiceRules.Options(feat, context, _registry).ToList(), _registry, HideUnsupported);
        }

        public IEnumerable<string> Problems()
        {
            if (AttributeBoosts.Count != AttributeBoostCount || AttributeBoosts.Distinct().Count() != AttributeBoosts.Count)
            {
                yield return $"Assign {AttributeBoostCount} attribute boosts to different attributes.";
            }

            if (SkillIncreases.Count != SkillIncreaseCount)
            {
                yield return $"Choose {SkillIncreaseCount} skill increase(s).";
            }

            var current = Before.Character.Proficiencies;
            foreach (var group in SkillIncreases.GroupBy(s => s))
            {
                var rank = current[group.Key] + group.Count();
                if (!Known.IsSkill(group.Key) || !CanRaise(rank - 1))
                {
                    yield return $"{group.Key} can't be raised that far at level {NewLevel}.";
                }
            }

            for (var i = 0; i < FeatSlots.Count; i++)
            {
                var id = FeatAt(i);
                if (id == null)
                {
                    yield return $"Choose {Crpg.Game.Text.Sentences.WithArticle(FeatSlots[i] + " feat")}.";
                    continue;
                }

                var feat = _registry.Get<FeatData>(id);
                var slotContext = Context(exceptSlot: i);
                if (!FeatRules.FitsSlot(feat, FeatSlots[i], slotContext))
                {
                    yield return $"{feat.Name} doesn't fit a {FeatSlots[i]} feat slot.";
                }

                foreach (var unmet in FeatRules.UnmetPrerequisites(feat, slotContext))
                {
                    yield return $"{feat.Name} needs {unmet}.";
                }

                if (!feat.Repeatable && slotContext.Feats.Contains(id))
                {
                    yield return $"{feat.Name} is already taken.";
                }

                foreach (var problem in FeatPicks.Problems(i, feat, slotContext))
                {
                    yield return problem;
                }
            }

            foreach (var problem in ChoiceProblems())
            {
                yield return problem;
            }

        }

        public bool IsValid => !Problems().Any();

        /// <summary>The build with this level added. Doesn't change the original build.</summary>
        public BuildData Apply()
        {
            var problems = Problems().ToList();
            if (problems.Count > 0)
            {
                throw new InvalidOperationException(string.Join(" ", problems));
            }

            return WithThisLevel(includeFeats: true);
        }

        /// <summary>The character at the new level with the choices so far (incomplete boosts and increases are left out).</summary>
        public BuiltCharacter Preview(bool includeFeats = true)
        {
            var build = WithThisLevel(includeFeats);
            var levelUp = build.LevelUps.Last();
            if (levelUp.AttributeBoosts.Count != AttributeBoostCount || levelUp.AttributeBoosts.Distinct().Count() != levelUp.AttributeBoosts.Count)
            {
                levelUp.AttributeBoosts.Clear();
            }

            var current = Before.Character.Proficiencies;
            levelUp.SkillIncreases.RemoveAll(s => !Known.IsSkill(s));
            if (levelUp.SkillIncreases.Count > SkillIncreaseCount || levelUp.SkillIncreases.GroupBy(s => s).Any(g => !CanRaise(current[g.Key] + g.Count() - 1)))
            {
                levelUp.SkillIncreases.Clear();
            }

            try
            {
                return CharacterFactory.Create(build, _registry);
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        private BuildData WithThisLevel(bool includeFeats)
        {
            var build = _build.Clone();
            build.Level = NewLevel;

            // Builds made before per-level choices were recorded get empty entries for the levels in between.
            while (build.LevelUps.Count < NewLevel - 2)
            {
                build.LevelUps.Add(new BuildLevelUpData { Level = build.LevelUps.Count + 2 });
            }

            var levelUp = new BuildLevelUpData
            {
                Level = NewLevel,
                Feats = includeFeats ? Feats.Where(f => f != null).ToList() : new List<string>(),
                FeatChoices = includeFeats ? FeatPicks.ToChoices(Feats) : new List<BuildFeatChoiceData>(),
                SkillIncreases = SkillIncreases.ToList(),
                AttributeBoosts = AttributeBoosts.ToList(),
            };
            build.LevelUps.Add(levelUp);
            ApplySubclassPicks(build); // HH-12: a blessing or epithet chosen at this level

            // Feature picks can add feats (Combat Flexibility), so they stay out of the feat-free preview used for feat options.
            if (includeFeats)
            {
                ApplyChoices(build, levelUp);
            }

            return build;
        }

        private bool CanRaise(ProficiencyRank rank)
        {
            var next = rank + 1;
            return next <= ProficiencyRank.Legendary
                && (next != ProficiencyRank.Master || NewLevel >= Character.MasterSkillLevel)
                && (next != ProficiencyRank.Legendary || NewLevel >= Character.LegendarySkillLevel);
        }

        private FeatContext Context(int exceptSlot)
        {
            var preview = Preview(includeFeats: false) ?? Before;
            var chosen = Feats.Where((f, i) => f != null && i != exceptSlot).Concat(FeatPicks.GrantedFeatIds(Feats, exceptSlot));
            var adopted = FeatChoiceRules.AdoptedAncestryTraits(FeatPicks.ToChoices(Feats, exceptSlot), _registry);
            return FeatRules.ContextFor(preview, _registry, preview.Feats.Concat(chosen), adopted);
        }
    }
}
