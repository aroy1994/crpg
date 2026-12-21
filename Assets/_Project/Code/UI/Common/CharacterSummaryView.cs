using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Creatures;
using Crpg.Rules.Statistics;
using UnityEngine.UIElements;

namespace Crpg.UI.Common
{
    /// <summary>
    /// The compact character sheet: identity, defenses, attributes, skills and feats, every number with a hover
    /// breakdown. Used as the live sheet during creation and on the Summary and Skills tabs of the character sheet.
    /// </summary>
    public sealed class CharacterSummaryView
    {
        private readonly ContentRegistry _registry;
        private readonly HoverTip _tip;

        public CharacterSummaryView(ContentRegistry registry, HoverTip tip)
        {
            _registry = registry;
            _tip = tip;
            Root = new ScrollView();
            Root.AddToClassList("summary");
        }

        public ScrollView Root { get; }

        public void Show(BuiltCharacter built, string emptyText = "Choose an ancestry, heritage, background and class to see the character.", bool withSkillsAndFeats = true)
        {
            Root.Clear();
            if (built == null)
            {
                Root.Add(UiKit.Label(emptyText, "muted"));
                return;
            }

            var build = built.Build;
            var c = built.Character;
            Root.Add(UiKit.Label(string.IsNullOrWhiteSpace(build.Name) ? "Unnamed" : build.Name, "sheet-name"));
            var subclasses = build.SubclassIds.Select(id => Names.Of(_registry, id));
            Root.Add(UiKit.Label($"Level {c.Level} {Names.Of(_registry, build.HeritageId)} {Names.Of(_registry, build.ClassId)}", "sheet-line"));
            Root.Add(UiKit.Label(string.Join(" · ", new[] { Names.Of(_registry, build.BackgroundId) }.Concat(subclasses).Concat(build.SaintId != null ? new[] { Names.Of(_registry, build.SaintId) } : new string[0])), "muted"));
            AddLanguages(build);

            AddDefenses(built);
            AddAttributes(c);
            if (withSkillsAndFeats)
            {
                AddSkills(c);
                AddFeats(built);
            }
        }

        /// <summary>Just the skills list (the character sheet's Skills tab).</summary>
        public void ShowSkills(BuiltCharacter built)
        {
            Root.Clear();
            AddSkills(built.Character);
        }

        /// <summary>DD-1: the languages the ancestry gives, by their in-world names (Westerish, Holdspeech...).</summary>
        private void AddLanguages(BuildData build)
        {
            if (build.AncestryId == null || !_registry.TryGet<AncestryData>(build.AncestryId, out var ancestry) || ancestry.Languages.Count == 0)
            {
                return;
            }

            // HH-12: plus the languages picked at creation.
            var spoken = ancestry.Languages.Concat(build.Languages ?? new List<string>()).Distinct().ToList();
            var line = UiKit.Label("Speaks " + Crpg.Game.Text.LanguageNames.List(_registry, spoken), "muted");
            _tip.Attach(line, () => string.Join("\n", spoken.Select(id => $"<b>{Crpg.Game.Text.LanguageNames.Of(_registry, id)}</b>: {Crpg.Game.Text.LanguageNames.NoteOf(_registry, id)}")));
            Root.Add(line);
        }

        private void AddDefenses(BuiltCharacter built)
        {
            var c = built.Character;
            var grid = UiKit.Box("stat-grid");
            Stat(grid, "HP", $"{c.HitPoints}/{c.MaxHitPoints}", () =>
                $"<b>Hit Points</b>: {c.MaxHitPoints}\n  {c.AncestryHitPoints} ancestry\n  ({c.ClassHitPoints} class {UiKit.Signed(c.Attributes[CoreAttribute.Constitution])} Con" +
                (c.BonusHitPointsPerLevel != 0 ? $" {UiKit.Signed(c.BonusHitPointsPerLevel)} feats" : string.Empty) + $") × level {c.Level}" +
                (c.BonusHitPoints != 0 ? $"\n  {UiKit.Signed(c.BonusHitPoints)} other" : string.Empty));
            var ac = c.ArmorClass();
            Stat(grid, "AC", ac.Dc.ToString(), () => UiKit.Breakdown("Armour Class", ac, asDc: true) + (built.Shield != null ? $"\n  (+{built.Shield.AcBonus} more with {built.Shield.Name} raised)" : string.Empty));
            Stat(grid, "Speed", $"{c.Speed} ft", () => $"<b>Speed</b>: {c.Speed} feet" + (c.Speed != c.BaseSpeed ? $"\n  {c.BaseSpeed} base, {UiKit.Signed(c.Speed - c.BaseSpeed)} from armour, conditions or Bulk" : string.Empty));
            foreach (var id in new[] { StandardStatistics.Perception, StandardStatistics.Fortitude, StandardStatistics.Reflex, StandardStatistics.Will, StandardStatistics.ClassDc })
            {
                var value = c.GetStatistic(id);
                var definition = id == StandardStatistics.ClassDc ? StandardStatistics.ForAttribute(id, c.KeyAttribute) : StandardStatistics.Get(id);
                var isDc = definition.IsDc;
                Stat(grid, definition.DisplayName, isDc ? value.Dc.ToString() : UiKit.Signed(value.Modifier), () => UiKit.Breakdown(definition.DisplayName, value, isDc));
            }

            Root.Add(grid);
        }

        private void AddAttributes(Character c)
        {
            Root.Add(UiKit.Section("Attributes"));
            var row = UiKit.Box("attribute-row");
            foreach (var attribute in new[] { CoreAttribute.Strength, CoreAttribute.Dexterity, CoreAttribute.Constitution, CoreAttribute.Intelligence, CoreAttribute.Wisdom, CoreAttribute.Charisma })
            {
                var cell = UiKit.Box("attribute");
                cell.Add(UiKit.Label(UiKit.AttributeShort(attribute), "attribute-name"));
                cell.Add(UiKit.Label(UiKit.Signed(c.Attributes[attribute]), "attribute-value"));
                if (attribute == c.KeyAttribute)
                {
                    cell.AddToClassList("attribute--key");
                }

                _tip?.Attach(cell, () => $"<b>{attribute}</b> {UiKit.Signed(c.Attributes[attribute])}" + (attribute == c.KeyAttribute ? "\nKey attribute (class DC)" : string.Empty));
                row.Add(cell);
            }

            Root.Add(row);
        }

        private void AddSkills(Character c)
        {
            Root.Add(UiKit.Section("Skills"));
            var lores = c.Proficiencies.All.Keys.Where(k => k.StartsWith("skill.lore.", System.StringComparison.Ordinal))
                .Select(k => StandardStatistics.Lore(k.Substring("skill.lore.".Length))).ToList();

            // P-3 fix 20: Lores sit in their own group under the skills.
            var groups = new[] { (heading: (string)null, list: StandardStatistics.Skills.OrderBy(s => Names.Of(_registry, s.Id)).ToList()), (heading: "Lore", list: lores.OrderBy(s => Names.Of(_registry, s.Id)).ToList()) };
            foreach (var (heading, list) in groups)
            {
                if (heading != null && list.Count > 0)
                {
                    Root.Add(UiKit.Label($"<color=#c8b48a>{heading}</color>", "feat-group"));
                }

                foreach (var skill in list)
                {
                    AddSkillRow(c, skill);
                }
            }
        }

        private void AddSkillRow(Character c, StatisticDefinition skill)
        {
            var value = c.GetStatistic(skill);
            var rank = c.Proficiencies[skill.Id];
            var row = UiKit.Box("skill-row");
            row.EnableInClassList("skill-row--trained", rank > ProficiencyRank.Untrained);
            var name = Names.Of(_registry, skill.Id);
            row.Add(UiKit.Label(Proficiency.Name(rank).Substring(0, 1).ToUpperInvariant(), "skill-rank"));
            row.Add(UiKit.Label(name, "skill-name"));
            row.Add(UiKit.Label(UiKit.Signed(value.Modifier), "skill-value"));
            _tip?.Attach(row, () => UiKit.Breakdown($"{name} ({Proficiency.Name(rank)})", value));
            Root.Add(row);
        }

        private void AddFeats(BuiltCharacter built)
        {
            Root.Add(UiKit.Section("Feats"));

            // P-3 fix 18: each feat once, under the heading of its kind (a skill feat like Battle Medicine under Skill).
            var feats = built.Feats.Distinct().Select(id => _registry.TryGet<FeatData>(id, out var feat) ? feat : null).Where(f => f != null);
            foreach (var group in feats.GroupBy(f => f.FeatType).OrderBy(g => g.Key))
            {
                Root.Add(UiKit.Label($"<color=#c8b48a>{group.Key} feats</color>", "feat-group"));
                foreach (var feat in group)
                {
                    var shown = feat;
                    var label = UiKit.Label($"{feat.Name} <color=#9a9080>(level {feat.Level})</color>", "feat-line");
                    label.enableRichText = true;
                    _tip?.Attach(label, () => $"<b>{shown.Name}</b>\n{shown.Description}");
                    Root.Add(label);
                }
            }
        }

        private void Stat(VisualElement grid, string name, string value, System.Func<string> breakdown)
        {
            var cell = UiKit.Box("stat");
            cell.Add(UiKit.Label(name, "stat-name"));
            cell.Add(UiKit.Label(value, "stat-value"));
            _tip?.Attach(cell, breakdown);
            grid.Add(cell);
        }
    }
}
