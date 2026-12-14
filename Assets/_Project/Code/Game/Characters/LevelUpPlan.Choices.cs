using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Characters
{
    /// <summary>
    /// The level-up picks beyond feats, skills and boosts: class features that ask for a choice (Fighter Weapon Mastery's
    /// weapon group, Combat Flexibility's feat) and new spells (a sorcerer's repertoire and signature spells, a wizard's
    /// spellbook and curriculum spells). All of it comes from the class data, so it works at any level 2–20.
    /// </summary>
    public sealed partial class LevelUpPlan
    {
        // ---------- class feature choices ----------

        /// <summary>The new level's class features that ask for a pick.</summary>
        public IReadOnlyList<ClassFeatureData> ChoiceFeatures => Features
            .Select(id => _registry.TryGet<ClassFeatureData>(id, out var f) ? f : null)
            .Where(f => f?.Choice != null)
            .ToList();

        /// <summary>The pick for each feature, by feature ID (a weapon group, or a feat ID).</summary>
        public Dictionary<string, string> FeatureChoices { get; } = new Dictionary<string, string>();

        public IReadOnlyList<string> FeatureChoiceOptions(ClassFeatureData feature)
        {
            switch (feature.Choice.Kind)
            {
                case FeatureChoiceData.WeaponGroup:
                    return _registry.OfType<WeaponData>().Select(w => w.Group).Where(g => !string.IsNullOrEmpty(g)).Distinct().OrderBy(g => g).ToList();
                case FeatureChoiceData.ClassFeat:
                    var context = Context(exceptSlot: -1);
                    var otherPicks = FeatureChoices.Where(p => p.Key != feature.Id).Select(p => p.Value);
                    return EngineSupport.Offered(
                            _registry.OfType<FeatData>()
                                .Where(f => f.Level <= feature.Choice.MaxFeatLevel && FeatRules.FitsSlot(f, FeatRules.ClassSlot, context)
                                    && !FeatRules.UnmetPrerequisites(f, context).Any() && !context.Feats.Contains(f.Id) && !otherPicks.Contains(f.Id)),
                            HideUnsupported)
                        .OrderBy(f => f.Level).ThenBy(f => f.Name)
                        .Select(f => f.Id)
                        .ToList();
                default:
                    return Array.Empty<string>();
            }
        }

        // ---------- spells ----------

        /// <summary>One group of spells to pick at this level: how many, of which ranks, from where.</summary>
        public sealed class SpellPickGroup
        {
            public SpellPickGroup(string key, string label, int count, IReadOnlyList<SpellData> options, bool signature)
            {
                Key = key;
                Label = label;
                Count = Math.Min(count, options.Count);
                Options = options;
                Signature = signature;
            }

            public string Key { get; }

            public string Label { get; }

            /// <summary>How many to pick (capped by what the spell data has so far).</summary>
            public int Count { get; }

            public IReadOnlyList<SpellData> Options { get; }

            /// <summary>A signature spell pick (from the repertoire) rather than a new spell.</summary>
            public bool Signature { get; }
        }

        /// <summary>The picks made for each spell group, by its key.</summary>
        public Dictionary<string, List<string>> SpellPicks { get; } = new Dictionary<string, List<string>>();

        public List<string> PicksFor(string key)
        {
            if (!SpellPicks.TryGetValue(key, out var picks))
            {
                picks = new List<string>();
                SpellPicks[key] = picks;
            }

            return picks;
        }

        public IReadOnlyList<SpellPickGroup> SpellGroups
        {
            get
            {
                var classData = _registry.Get<ClassData>(_build.ClassId);
                var casting = classData.Spellcasting;
                var groups = new List<SpellPickGroup>();
                if (casting == null)
                {
                    return groups;
                }

                var tradition = casting.Tradition ?? _build.SubclassIds.Select(_registry.Get<SubclassData>).Select(s => s.Tradition).FirstOrDefault(t => t != null);
                var known = KnownSpells();
                var newRank = casting.HighestRankAt(NewLevel) > casting.HighestRankAt(_build.Level) ? casting.HighestRankAt(NewLevel) : 0;
                if (casting.Type == CastingType.Spontaneous && casting.Repertoire.Count > 0)
                {
                    for (var rank = 0; rank <= SpellcastingData.MaxRank; rank++)
                    {
                        var count = casting.RepertoireAt(NewLevel, rank) - casting.RepertoireAt(_build.Level, rank);
                        if (count > 0)
                        {
                            var label = rank == 0 ? "New cantrips" : $"New rank {rank} spells";
                            groups.Add(new SpellPickGroup($"repertoire.{rank}", label, count, TraditionSpells(tradition, rank, rank, known), false));
                        }
                    }

                    // A signature spell for each newly reached rank, from what's known at that rank (once signatures start).
                    var from = casting.SignatureSpellsFrom;
                    if (from.HasValue && NewLevel >= from.Value)
                    {
                        var ranks = NewLevel == from.Value ? Enumerable.Range(1, casting.HighestRankAt(NewLevel)) : newRank > 0 ? new[] { newRank } : Enumerable.Empty<int>();
                        foreach (var rank in ranks)
                        {
                            var thisLevel = groups.Where(g => g.Key == $"repertoire.{rank}").SelectMany(g => PicksFor(g.Key));
                            var options = known.Concat(thisLevel).Distinct()
                                .Select(id => _registry.TryGet<SpellData>(id, out var s) ? s : null)
                                .Where(s => s != null && s.Rank == rank)
                                .OrderBy(s => s.Name).ToList();
                            groups.Add(new SpellPickGroup($"signature.{rank}", $"Signature spell (rank {rank})", 1, options, true));
                        }
                    }
                }

                var book = casting.SpellbookStart;
                if (book != null)
                {
                    var highest = casting.HighestRankAt(NewLevel);
                    if (book.SpellsPerLevel > 0)
                    {
                        groups.Add(new SpellPickGroup("spellbook", $"New spellbook spells (rank 1–{highest})", book.SpellsPerLevel, TraditionSpells(tradition, 1, highest, known), false));
                    }

                    if (newRank > 0 && book.CurriculumSpellsPerNewRank > 0)
                    {
                        var curriculum = EngineSupport.Offered(
                                _build.SubclassIds.Select(_registry.Get<SubclassData>).SelectMany(s => s.Curriculum).Where(c => c.Rank == newRank).SelectMany(c => c.Spells)
                                    .Distinct().Where(id => !known.Contains(id))
                                    .Select(id => _registry.TryGet<SpellData>(id, out var s) ? s : null).Where(s => s != null),
                                HideUnsupported)
                            .OrderBy(s => s.Name).ToList();
                        groups.Add(new SpellPickGroup("curriculum", $"Curriculum spell (rank {newRank})", book.CurriculumSpellsPerNewRank, curriculum, false));
                    }
                }

                return groups;
            }
        }

        /// <summary>Spells the build has learned so far (repertoire or spellbook).</summary>
        private HashSet<string> KnownSpells() => new HashSet<string>(_build.Spells.Concat(_build.LevelUps.SelectMany(l => l.Spells)));

        private IReadOnlyList<SpellData> TraditionSpells(string tradition, int minRank, int maxRank, HashSet<string> known)
        {
            if (tradition == null)
            {
                return Array.Empty<SpellData>();
            }

            return EngineSupport.Offered(
                    _registry.OfType<SpellData>()
                        .Where(s => !s.IsFocus && s.Traditions.Contains(tradition) && s.Rank >= minRank && s.Rank <= maxRank && !known.Contains(s.Id)),
                    HideUnsupported)
                .OrderBy(s => s.Rank).ThenBy(s => s.Name)
                .ToList();
        }

        private IEnumerable<string> ChoiceProblems()
        {
            foreach (var feature in ChoiceFeatures)
            {
                if (!FeatureChoices.TryGetValue(feature.Id, out var pick) || pick == null)
                {
                    yield return $"Make a choice for {feature.Name}.";
                }
                else if (!FeatureChoiceOptions(feature).Contains(pick))
                {
                    yield return $"{pick} isn't a valid choice for {feature.Name}.";
                }
            }

            var allNew = new List<string>();
            foreach (var group in SpellGroups)
            {
                var picks = PicksFor(group.Key);
                if (picks.Count != group.Count)
                {
                    yield return $"{group.Label}: pick {group.Count}.";
                }

                if (picks.Any(p => group.Options.All(o => o.Id != p)))
                {
                    yield return $"{group.Label}: one of the picks isn't allowed.";
                }

                if (!group.Signature)
                {
                    allNew.AddRange(picks);
                }
            }

            if (allNew.Distinct().Count() != allNew.Count)
            {
                yield return "The same spell is picked twice.";
            }
        }

        /// <summary>Writes the feature and spell picks into the new level's entry (and signature spells into the build).</summary>
        private void ApplyChoices(BuildData build, BuildLevelUpData levelUp)
        {
            foreach (var feature in ChoiceFeatures)
            {
                if (FeatureChoices.TryGetValue(feature.Id, out var pick) && pick != null)
                {
                    levelUp.FeatureChoices.Add(new BuildFeatChoiceData { Feat = feature.Id, Values = new List<string> { pick } });
                }
            }

            foreach (var group in SpellGroups)
            {
                var picks = PicksFor(group.Key);
                if (group.Signature)
                {
                    build.SignatureSpells.AddRange(picks.Where(p => !build.SignatureSpells.Contains(p)));
                }
                else
                {
                    levelUp.Spells.AddRange(picks);
                }
            }
        }
    }
}
