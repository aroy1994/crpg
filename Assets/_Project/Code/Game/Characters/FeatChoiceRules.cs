using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Characters
{
    /// <summary>
    /// What a feat's choice may offer a character (Skill Training's untrained skills, Canny Acumen's saves, General
    /// Training's feats...) and what's wrong with a set of picks.
    /// </summary>
    public static class FeatChoiceRules
    {
        private static readonly string[] SaveKeys =
        {
            StandardStatistics.Fortitude, StandardStatistics.Reflex, StandardStatistics.Will, StandardStatistics.Perception,
        };

        /// <summary>How many picks the feat needs right now (Weapon Proficiency only asks once martial weapons are trained).</summary>
        public static int Required(FeatData feat, FeatContext context)
        {
            var choice = feat?.Choice;
            if (choice == null)
            {
                return 0;
            }

            if (choice.RequiredWhenTrainedIn != null && context.Character.Proficiencies[choice.RequiredWhenTrainedIn] < ProficiencyRank.Trained)
            {
                return 0;
            }

            // Prepared casters just prepare more cantrips; only spontaneous casters pick them.
            if (choice.Kind == FeatChoiceKind.Cantrip && (!context.SpontaneousCaster || context.SpellTradition == null))
            {
                return 0;
            }

            return choice.Count;
        }

        /// <summary>Allowed picks as content or statistic IDs, sorted by name.</summary>
        public static IEnumerable<string> Options(FeatData feat, FeatContext context, ContentRegistry registry, IEnumerable<string> takenElsewhere = null)
        {
            var choice = feat?.Choice;
            if (choice == null)
            {
                return Enumerable.Empty<string>();
            }

            var proficiencies = context.Character.Proficiencies;
            switch (choice.Kind)
            {
                case FeatChoiceKind.Skill:
                    return StandardStatistics.Skills.Where(s => !s.Tags.Contains(StatTags.Lore)).Select(s => s.Id)
                        .Where(id => choice.Options.Count == 0 || choice.Options.Contains(id))
                        .Where(id => !choice.Untrained || proficiencies[id] == ProficiencyRank.Untrained);
                case FeatChoiceKind.Lore:
                    return LoreSkills(registry).Where(id => !choice.Untrained || proficiencies[id] == ProficiencyRank.Untrained);
                case FeatChoiceKind.Save:
                    // Picking one you're already an expert in would do nothing.
                    return SaveKeys.Where(k => proficiencies[k] < ProficiencyRank.Expert);
                case FeatChoiceKind.Weapon:
                    return Weapons(choice, registry).Where(w => context.Character.WeaponRank(w.ToWeaponProfile()) == ProficiencyRank.Untrained).OrderBy(w => w.Name).Select(w => w.Id);
                case FeatChoiceKind.Feat:
                    return FeatRules.Options(registry, choice.FeatSlot, context, takenElsewhere)
                        .Where(f => f.Level <= choice.MaxFeatLevel && f.Id != feat.Id)
                        .Select(f => f.Id);
                case FeatChoiceKind.AnimalCompanion:
                    return registry.OfType<AnimalCompanionData>()
                        .Where(c => c.RequiresFeature.Count == 0 || c.RequiresFeature.Any(f => context.Character.Features.Contains(f)))
                        .OrderBy(c => c.Name).Select(c => c.Id);
                case FeatChoiceKind.Domain:
                    return context.SaintId != null && registry.TryGet<SaintData>(context.SaintId, out var saint)
                        ? saint.Domains.Where(d => registry.TryGet<DomainData>(d, out _)).OrderBy(d => registry.Get<DomainData>(d).Name)
                        : Enumerable.Empty<string>();
                case FeatChoiceKind.Cantrip:
                    // Z-3 (R5-17): a cantrip the engine can't cast yet is never offered.
                    return EngineSupport.Offered(registry.OfType<SpellData>().Where(s => s.IsCantrip && !s.IsFocus && context.SpellTradition != null && s.Traditions.Contains(context.SpellTradition)))
                        .OrderBy(s => s.Name).Select(s => s.Id);
                case FeatChoiceKind.Ancestry:
                    return registry.OfType<AncestryData>().Where(a => !a.Traits.Any(context.AncestryTraits.Contains)).OrderBy(a => a.Name).Select(a => a.Id);
                default:
                    return Enumerable.Empty<string>();
            }
        }

        /// <summary>Everything wrong with the picks for a feat, in words.</summary>
        public static IEnumerable<string> Problems(FeatData feat, IReadOnlyList<string> picks, FeatContext context, ContentRegistry registry, IEnumerable<string> takenElsewhere = null)
        {
            var required = Required(feat, context);
            var chosen = picks ?? Array.Empty<string>();
            if (required == 0)
            {
                yield break;
            }

            if (chosen.Count != required || chosen.Distinct().Count() != chosen.Count)
            {
                yield return $"{feat.Name}: choose {required} different {Noun(feat.Choice.Kind)}{(required > 1 ? "s" : string.Empty)}.";
                yield break;
            }

            var allowed = new HashSet<string>(Options(feat, context, registry, takenElsewhere));
            foreach (var pick in chosen.Where(p => !allowed.Contains(p)))
            {
                yield return $"{feat.Name}: {pick} can't be chosen.";
            }
        }

        /// <summary>The traits of ancestries adopted through a feat (Adopted Ancestry), so their ancestry feats open up.</summary>
        public static IEnumerable<string> AdoptedAncestryTraits(IEnumerable<BuildFeatChoiceData> choices, ContentRegistry registry)
        {
            foreach (var choice in choices ?? Enumerable.Empty<BuildFeatChoiceData>())
            {
                if (!registry.TryGet<FeatData>(choice.Feat, out var feat) || feat.Choice?.Kind != FeatChoiceKind.Ancestry)
                {
                    continue;
                }

                foreach (var id in choice.Values)
                {
                    if (registry.TryGet<AncestryData>(id, out var ancestry))
                    {
                        foreach (var trait in ancestry.Traits)
                        {
                            yield return trait;
                        }
                    }
                }
            }
        }

        /// <summary>Lore skills the game knows about (from backgrounds), as skill IDs.</summary>
        public static IEnumerable<string> LoreSkills(ContentRegistry registry)
        {
            return registry.OfType<BackgroundData>().Where(b => b.LoreTopic != null).Select(b => StandardStatistics.Lore(b.LoreTopic).Id).Distinct().OrderBy(s => s);
        }

        public static string Noun(FeatChoiceKind kind)
        {
            switch (kind)
            {
                case FeatChoiceKind.Save: return "save";
                case FeatChoiceKind.Lore: return "Lore";
                case FeatChoiceKind.Weapon: return "weapon";
                case FeatChoiceKind.Feat: return "feat";
                case FeatChoiceKind.Ancestry: return "ancestry";
                case FeatChoiceKind.Domain: return "domain";
                default: return "skill";
            }
        }

        private static IEnumerable<WeaponData> Weapons(FeatChoiceData choice, ContentRegistry registry)
        {
            var ancestryTraits = new HashSet<string>(registry.OfType<AncestryData>().SelectMany(a => a.Traits));
            return registry.OfType<WeaponData>()
                .Where(w => w.Category != WeaponCategory.Unarmed)
                .Where(w => choice.WeaponCategories.Count == 0 || choice.WeaponCategories.Contains(w.Category.ToString().ToLowerInvariant()))
                .Where(w => !choice.AncestryWeapon || w.Traits.Any(ancestryTraits.Contains));
        }
    }
}
