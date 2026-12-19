using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Spells;
using Crpg.UI.Common;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    /// <summary>
    /// The list of spells a caster can draw on, by rank: a wizard's spellbook, a cleric's tradition plus their saint's
    /// spells, or a sorcerer's repertoire. Hover a spell for its details.
    /// </summary>
    public static class SpellbookView
    {
        public static VisualElement Build(ContentRegistry registry, Spellcaster caster, HoverTip tip)
        {
            var root = new ScrollView();
            root.Add(UiKit.Section(Title(caster)));
            var spells = Spells(registry, caster).ToList();
            if (spells.Count == 0)
            {
                root.Add(UiKit.Label("No spells.", "muted"));
            }

            foreach (var group in spells.GroupBy(s => s.IsCantrip ? 0 : s.Rank).OrderBy(g => g.Key))
            {
                root.Add(UiKit.Label(group.Key == 0 ? "Cantrips" : $"Rank {group.Key}", "sheet-line"));
                foreach (var spell in group.OrderBy(s => s.Name))
                {
                    var note = spell.Effect == null ? " <color=#9a9080>· not in combat yet</color>" : string.Empty;
                    var line = UiKit.Label($"{spell.Name}{note}", "feat-line");
                    line.enableRichText = true;
                    tip.Attach(line, () => Describe(spell), () => spell.Id);
                    root.Add(line);
                }
            }

            if (spells.Any(s => s.Effect == null))
            {
                root.Add(UiKit.Label("* Spells marked \"not in combat yet\" can be prepared, but the engine can't cast them in a fight yet.", "muted"));
            }

            return root;
        }

        public static string Title(Spellcaster caster)
        {
            if (caster.Spellbook != null)
            {
                return $"Spellbook ({caster.Spellbook.Count} spells)";
            }

            return caster.IsSpontaneous ? "Repertoire" : "Spells you can prepare";
        }

        public static IEnumerable<SpellData> Spells(ContentRegistry registry, Spellcaster caster)
        {
            if (caster.Spellbook != null)
            {
                return caster.Spellbook.Select(registry.Get<SpellData>);
            }

            if (caster.IsSpontaneous)
            {
                return caster.Repertoire.Spells.Select(registry.Get<SpellData>);
            }

            if (caster.IsPrepared)
            {
                // Everything that fits any of today's slots, plus every preparable cantrip.
                // Z-3 (R5-17): the same list Prepare Spells offers, so nothing shows here that can't be picked there.
                var slots = caster.Prepared.Slots.SelectMany(caster.OfferedFor);
                var cantrips = Enumerable.Range(0, caster.CantripCount).SelectMany(caster.OfferedCantrips);
                return slots.Concat(cantrips).GroupBy(s => s.Id).Select(g => g.First());
            }

            return Enumerable.Empty<SpellData>();
        }

        /// <summary>Hover text: rank, traditions, cast actions, range, area, defense, description and heightening.</summary>
        public static string Describe(SpellData spell)
        {
            var lines = new List<string> { $"<b>{spell.Name}</b>  {(spell.IsCantrip ? "cantrip" : spell.IsFocus ? "focus " + spell.Rank : "rank " + spell.Rank)}" };
            var facts = new List<string>();
            if (spell.CastActions.Count > 0)
            {
                facts.Add(string.Join(" or ", spell.CastActions) + (spell.CastActions.Max() == 1 ? " action" : " actions"));
            }

            if (spell.Range != null)
            {
                facts.Add("range " + spell.Range);
            }

            if (spell.Area != null)
            {
                facts.Add(spell.Area.SizeFeet > 0 ? $"{spell.Area.SizeFeet}-foot {spell.Area.Shape}" : spell.Area.Shape);
            }

            if (!string.IsNullOrEmpty(spell.Defense))
            {
                facts.Add(spell.Defense == "ac" ? "spell attack" : spell.Defense + " save");
            }

            if (facts.Count > 0)
            {
                lines.Add(string.Join(" · ", facts));
            }

            lines.Add(spell.Description);
            foreach (var heighten in spell.Heightened)
            {
                lines.Add($"<i>Heightened ({heighten.Step})</i>: {heighten.Description}");
            }

            if (spell.Effect == null)
            {
                lines.Add("<color=#d08a6a>The engine can't cast this one in combat yet.</color>");
            }

            return string.Join("\n", lines);
        }
    }
}
