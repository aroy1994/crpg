using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Creatures;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Characters
{
    /// <summary>The facts about a character that feat prerequisites and slots look at.</summary>
    public sealed class FeatContext
    {
        public FeatContext(Character character, IEnumerable<string> feats, string heritageId, IEnumerable<string> subclassIds, IEnumerable<string> ancestryTraits, string classTrait)
        {
            Character = character ?? throw new ArgumentNullException(nameof(character));
            Feats = new HashSet<string>(feats ?? Enumerable.Empty<string>());
            HeritageId = heritageId;
            SubclassIds = new HashSet<string>(subclassIds ?? Enumerable.Empty<string>());
            AncestryTraits = new HashSet<string>(ancestryTraits ?? Enumerable.Empty<string>());
            ClassTrait = classTrait;
        }

        public Character Character { get; }

        public ISet<string> Feats { get; }

        public string HeritageId { get; }

        public ISet<string> SubclassIds { get; }

        /// <summary>Traits whose ancestry feats the character may take (ancestry plus heritage, e.g. half-elf adds elf).</summary>
        public ISet<string> AncestryTraits { get; }

        /// <summary>The class's trait, e.g. "trait.rogue".</summary>
        public string ClassTrait { get; }

        /// <summary>The cleric's saint, whose domains a domain feat picks from.</summary>
        public string SaintId { get; set; }

        /// <summary>The character's spell tradition, or null for non-casters (cantrip choices).</summary>
        public string SpellTradition { get; set; }

        /// <summary>A spontaneous caster (picks Cantrip Expansion's cantrips; a prepared caster just prepares more).</summary>
        public bool SpontaneousCaster { get; set; }

        public int Level => Character.Level;
    }

    /// <summary>Which feats fit a slot, and whether a character meets a feat's prerequisites.</summary>
    public static class FeatRules
    {
        public const string AncestrySlot = "ancestry";
        public const string ClassSlot = "class";
        public const string GeneralSlot = "general";
        public const string SkillSlot = "skill";

        public static string ClassTraitFor(string classId) => classId == null ? null : "trait." + classId.Substring(classId.IndexOf('.') + 1);

        /// <summary>
        /// A feat fits a slot when its type matches and its level is no higher than the character's. A general slot
        /// also takes skill feats, because skill feats are general feats. Ancestry and class feats need the
        /// character's ancestry or class trait.
        /// </summary>
        public static bool FitsSlot(FeatData feat, string slot, FeatContext context)
        {
            if (feat.Level > context.Level)
            {
                return false;
            }

            var traits = feat.Traits ?? new List<string>();
            switch (slot)
            {
                case AncestrySlot:
                    return feat.FeatType == FeatType.Ancestry && traits.Any(context.AncestryTraits.Contains);
                case ClassSlot:
                    return feat.FeatType == FeatType.Class && traits.Contains(context.ClassTrait);
                case SkillSlot:
                    return feat.FeatType == FeatType.Skill;
                case GeneralSlot:
                    return feat.FeatType == FeatType.General || feat.FeatType == FeatType.Skill;
                default:
                    return false;
            }
        }

        /// <summary>Unmet prerequisites, in words (empty when the character qualifies). Text-only ones can't be checked and count as met.</summary>
        public static IEnumerable<string> UnmetPrerequisites(FeatData feat, FeatContext context)
        {
            return feat.Prerequisites.Where(p => !IsMet(p, context)).Select(Describe);
        }

        public static bool IsMet(FeatPrerequisite p, FeatContext context)
        {
            if (p.Feat != null)
            {
                return context.Feats.Contains(p.Feat);
            }

            if (p.Proficiency != null)
            {
                return context.Character.Proficiencies[p.Proficiency] >= (p.Rank ?? ProficiencyRank.Trained);
            }

            if (p.Attribute != null && Known.TryParseAttribute(p.Attribute, out var attribute))
            {
                return context.Character.Attributes[attribute] >= (p.Minimum ?? 0);
            }

            if (p.ClassFeature != null)
            {
                return context.Character.Features.Contains(p.ClassFeature);
            }

            if (p.Heritage != null)
            {
                return context.HeritageId == p.Heritage;
            }

            if (p.Subclass != null)
            {
                return context.SubclassIds.Contains(p.Subclass);
            }

            if (p.AnyOf != null)
            {
                return p.AnyOf.Any(a => IsMet(a, context));
            }

            return true;
        }

        public static string Describe(FeatPrerequisite p)
        {
            if (p.Feat != null)
            {
                return p.Feat;
            }

            if (p.Proficiency != null)
            {
                return $"{Proficiency.Name(p.Rank ?? ProficiencyRank.Trained)} in {p.Proficiency}";
            }

            if (p.Attribute != null)
            {
                return $"{p.Attribute} {p.Minimum:+0;-0}";
            }

            if (p.AnyOf != null)
            {
                return "one of: " + string.Join(", ", p.AnyOf.Select(Describe));
            }

            return p.ClassFeature ?? p.Heritage ?? p.Subclass ?? p.Text;
        }

        /// <summary>A build's spell tradition: the class's, or its subclass's (a sorcerer's bloodline).</summary>
        public static string TraditionOf(BuildData build, ContentRegistry registry)
        {
            var casting = registry.Get<ClassData>(build.ClassId).Spellcasting;
            if (casting == null)
            {
                return null;
            }

            var subclasses = build.SubclassIds.Select(registry.Get<SubclassData>).ToList();
            var variant = subclasses.SelectMany(s => s.Variants).FirstOrDefault(v => v.Name == build.SubclassVariant);
            return casting.Tradition ?? variant?.Tradition ?? subclasses.Select(s => s.Tradition).FirstOrDefault(t => t != null);
        }

        /// <summary>The feat context for a built character (its ancestry and heritage traits, class trait, subclasses).</summary>
        public static FeatContext ContextFor(BuiltCharacter built, ContentRegistry registry, IEnumerable<string> feats, IEnumerable<string> extraAncestryTraits = null)
        {
            var build = built.Build;
            var ancestry = registry.Get<AncestryData>(build.AncestryId);
            var heritage = registry.Get<HeritageData>(build.HeritageId);
            var traits = ancestry.Traits.Concat(heritage.Traits).Concat(FeatChoiceRules.AdoptedAncestryTraits(built.FeatChoices, registry)).Concat(extraAncestryTraits ?? Enumerable.Empty<string>());
            return new FeatContext(built.Character, feats, build.HeritageId, build.SubclassIds, traits, ClassTraitFor(build.ClassId)) { SaintId = build.SaintId, SpellTradition = TraditionOf(build, registry), SpontaneousCaster = registry.Get<ClassData>(build.ClassId).Spellcasting?.Type == CastingType.Spontaneous };
        }

        /// <summary>Feats the character could take in a slot now: fits, qualifies, not already taken (unless repeatable).</summary>
        public static IEnumerable<FeatData> Options(ContentRegistry registry, string slot, FeatContext context, IEnumerable<string> takenElsewhere = null)
        {
            var taken = new HashSet<string>(context.Feats.Concat(takenElsewhere ?? Enumerable.Empty<string>()));
            return registry.OfType<FeatData>()
                .Where(f => FitsSlot(f, slot, context))
                .Where(f => Settings.FirearmsGate.Allows(registry, f))
                .Where(f => f.Repeatable || !taken.Contains(f.Id))
                .Where(f => !UnmetPrerequisites(f, context).Any())
                .OrderBy(f => f.Level).ThenBy(f => f.Name, StringComparer.Ordinal);
        }
    }
}
