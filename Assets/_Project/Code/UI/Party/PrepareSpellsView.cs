using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Spells;
using Crpg.UI.Common;
using Crpg.Unity.Content;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    /// <summary>
    /// The Prepare Spells screen (M4 spec): a prepared caster picks a spell for every cantrip and spell slot, plus any
    /// Spell Blending trades. Applied at once if nothing has been cast since the last rest, otherwise at the next rest.
    /// </summary>
    public sealed class PrepareSpellsView
    {
        private const string Empty = "(empty)";

        private readonly PartyScreens _screens;
        private readonly PartyMember _member;
        private readonly Spellcaster _caster;
        private readonly ContentRegistry _registry = ContentSource.Registry;
        private readonly ScrollView _slots;
        private readonly Label _problems;

        public PrepareSpellsView(PartyScreens screens, VisualElement modal, PartyMember member)
        {
            _screens = screens;
            _member = member;
            _caster = member.Spells;
            Draft = _caster.NextPreparation.Clone();

            var root = UiFrame.Apply(UiKit.Box("creation"), UiFrame.Wood); // QB-8
            var header = UiFrame.AsHeader(UiKit.Box("creation-header"));
            header.Add(UiKit.Label($"{member.Name}: Prepare Spells", "screen-title"));
            header.Add(UiKit.Button("Cancel", screens.CloseModal, "crpg-button--quiet"));
            root.Add(header);

            var body = UiKit.Box("creation-body");
            _slots = new ScrollView();
            _slots.AddToClassList("options");
            body.Add(_slots);
            var gap = UiKit.Box("stage");
            gap.pickingMode = PickingMode.Ignore;
            body.Add(gap);
            var book = SpellbookView.Build(_registry, _caster, screens.Tip);
            book.AddToClassList("live-sheet");
            body.Add(book);
            root.Add(body);

            var footer = UiKit.Box("creation-footer");
            _problems = UiKit.Label(string.Empty, "problems");
            footer.Add(_problems);
            footer.Add(UiKit.Button(_caster.UntouchedToday ? "Prepare" : "Prepare at next rest", Confirm, "crpg-button--primary"));
            root.Add(footer);
            modal.Add(root);
            Render();
        }

        /// <summary>The choices so far (tests fill it directly, then call <see cref="Confirm"/>).</summary>
        public SpellPreparation Draft { get; }

        public void Confirm()
        {
            var problems = _caster.ChoosePreparation(Draft);
            _screens.CloseModal();
            _screens.RefreshAll();
            var when = _caster.Planned != null ? "These spells will be prepared after the next rest." : $"{_member.Name} has prepared spells.";
            _screens.Say(problems.Count == 0 ? when : when + "\n" + string.Join("\n", problems));
        }

        private void Render()
        {
            _slots.Clear();
            if (!_caster.UntouchedToday)
            {
                _slots.Add(UiKit.Label("A spell has been cast since the last rest, so these choices take effect after the next 8-hour rest.", "muted"));
            }

            var slots = _caster.SlotsWith(Draft.Blends, out var blendProblems);
            Blends();

            _slots.Add(UiKit.Section("Cantrips"));
            var cantripCount = _caster.CantripCount - (_caster.LastPreparation?.Blends.Count(b => b.ToRank == 0) * 2 ?? 0) + (Draft.Blends.Count(b => b.ToRank == 0) * 2);
            Fit(Draft.Cantrips, cantripCount);
            for (var i = 0; i < cantripCount; i++)
            {
                var index = i;
                var options = WithCurrent(_caster.OfferedCantrips(i), _caster.PreparableCantrips(i), Draft.Cantrips[i]);
                _slots.Add(Row($"Cantrip {i + 1}", options, Draft.Cantrips[i], id => Draft.Cantrips[index] = id));
            }

            Fit(Draft.Slots, slots.Count);
            foreach (var rank in slots.Select(s => s.Rank).Distinct().OrderBy(r => r))
            {
                _slots.Add(UiKit.Section($"Rank {rank}"));
                for (var i = 0; i < slots.Count; i++)
                {
                    if (slots[i].Rank != rank)
                    {
                        continue;
                    }

                    var index = i;
                    var title = slots[i].Label != null ? $"Rank {rank} ({slots[i].Label})" : $"Rank {rank}";
                    var options = WithCurrent(_caster.OfferedFor(slots[i]), _caster.PreparableFor(slots[i]), Draft.Slots[i]);
                    _slots.Add(Row(title, options, Draft.Slots[i], id => Draft.Slots[index] = id));
                }
            }

            _problems.text = string.Join("\n", blendProblems);
        }

        /// <summary>Spell Blending thesis: trade two slots for one higher, or one slot for two extra cantrips.</summary>
        private void Blends()
        {
            if (!_caster.HasThesis(WizardTheses.SpellBlending))
            {
                return;
            }

            _slots.Add(UiKit.Section("Spell Blending"));
            foreach (var blend in Draft.Blends.ToList())
            {
                var text = blend.ToRank == 0 ? $"One rank {blend.FromRank} slot → two extra cantrips" : $"Two rank {blend.FromRank} slots → one rank {blend.ToRank} slot";
                _slots.Add(UiKit.Row(UiKit.Label(text, "feat-line"), UiKit.Button("Undo", () => { Draft.Blends.Remove(blend); Render(); }, "crpg-button--quiet")));
            }

            var offers = new List<(string text, SpellBlend blend)>();
            for (var rank = 1; rank <= _caster.HighestRank; rank++)
            {
                offers.Add(($"Trade a rank {rank} slot for two cantrips", new SpellBlend { FromRank = rank, ToRank = 0 }));
                for (var up = rank + 1; up <= rank + 2 && up <= _caster.HighestRank; up++)
                {
                    offers.Add(($"Trade two rank {rank} slots for a rank {up} slot", new SpellBlend { FromRank = rank, ToRank = up }));
                }
            }

            var add = new DropdownField("Add a trade", offers.Select(o => o.text).ToList(), -1);
            add.RegisterValueChangedCallback(e =>
            {
                var offer = offers.FirstOrDefault(o => o.text == e.newValue);
                if (offer.blend != null)
                {
                    Draft.Blends.Add(offer.blend);
                    Render();
                }
            });
            _slots.Add(add);
        }

        /// <summary>
        /// Z-3 (R5-17): the spells to list for a slot. Spells the engine can't cast yet are left out; one that is
        /// already in the slot (prepared before this change) stays listed, so the row shows what is really there.
        /// </summary>
        private static List<SpellData> WithCurrent(IEnumerable<SpellData> offered, IEnumerable<SpellData> allowed, string current)
        {
            var options = offered.ToList();
            if (current != null && options.All(o => o.Id != current))
            {
                var kept = allowed.FirstOrDefault(s => s.Id == current);
                if (kept != null)
                {
                    options.Add(kept);
                }
            }

            return options;
        }

        private VisualElement Row(string title, List<SpellData> options, string current, System.Action<string> set)
        {
            var names = new List<string> { Empty };
            names.AddRange(options.OrderBy(s => s.Rank).ThenBy(s => s.Name).Select(Display));
            var chosen = current != null && _registry.TryGet<SpellData>(current, out var spell) && options.Any(o => o.Id == current) ? Display(spell) : Empty;
            var field = new DropdownField(title, names, names.IndexOf(chosen));
            field.AddToClassList("spell-slot");
            field.RegisterValueChangedCallback(e =>
            {
                var picked = options.FirstOrDefault(o => Display(o) == e.newValue);
                set(picked?.Id);
            });
            _screens.Tip.Attach(field, () =>
            {
                var id = options.FirstOrDefault(o => Display(o) == field.value)?.Id;
                return id == null ? title : SpellbookView.Describe(_registry.Get<SpellData>(id));
            });
            return field;
        }

        private static string Display(SpellData spell) =>
            spell.IsCantrip ? spell.Name : $"{spell.Name} (rank {spell.Rank}){(spell.Effect == null ? " *" : string.Empty)}";

        private static void Fit(List<string> list, int count)
        {
            while (list.Count < count)
            {
                list.Add(null);
            }

            if (list.Count > count)
            {
                list.RemoveRange(count, list.Count - count);
            }
        }
    }
}
