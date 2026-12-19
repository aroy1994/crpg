using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.UI.Common;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    /// <summary>
    /// The sheet's Standing tab: the morality label, the factions and people the player has met, and the companions,
    /// each as a word (never a number). Out of combat it also has the debug tools: change any value, meet anyone, and
    /// read the hidden values and the standing log.
    /// </summary>
    public sealed class StandingView
    {
        private readonly PartyScreens _screens;
        private string _debugId = StandingIds.GoodEvil;
        private int _debugAmount = 10;

        public StandingView(PartyScreens screens)
        {
            _screens = screens;
        }

        public void Build(VisualElement content, PartyState party)
        {
            var standing = party.Standing;
            var registry = party.Registry;
            var scroll = new ScrollView();
            scroll.AddToClassList("sheet-full");
            content.Add(scroll);

            scroll.Add(UiKit.Section("Outlook"));
            scroll.Add(UiKit.Label(standing.GetMoralityLabel(), "sheet-line"));

            Group(scroll, "Companions", CompanionIds(party, registry), standing, registry);
            Group(scroll, "Factions", registry.OfType<FactionData>().Where(f => standing.HasMet(f.Id)).Select(f => f.Id), standing, registry);
            Group(scroll, "People", registry.OfType<IndividualData>().Where(i => standing.HasMet(i.Id)).Select(i => i.Id), standing, registry);

            if (!_screens.InCombat)
            {
                if (Crpg.Unity.Session.DeveloperMode.IsOn)
                {
                    // P-4 fix 21: setting standing by hand is a developer tool.
                    Debug(scroll, party);
                }
            }
        }

        /// <summary>Companions in the party, then any others the player has met (and those who left).</summary>
        private static IEnumerable<string> CompanionIds(PartyState party, ContentRegistry registry)
        {
            var inParty = party.Members.Where(m => m.IsCompanion).Select(m => m.Build.CompanionId).ToList();
            return inParty.Concat(registry.OfType<CompanionData>().Select(c => c.Id).Where(id => !inParty.Contains(id) && party.Standing.HasMet(id)));
        }

        private void Group(VisualElement parent, string title, IEnumerable<string> ids, PlayerStanding standing, ContentRegistry registry)
        {
            var list = ids.ToList();
            parent.Add(UiKit.Section(title));
            if (list.Count == 0)
            {
                parent.Add(UiKit.Label("No one yet.", "muted"));
                return;
            }

            foreach (var id in list)
            {
                var item = registry.Get<ContentItem>(id);
                var word = standing.GetWord(id);
                var row = UiKit.Row(UiKit.Label(item.Name, "standing-name"), UiKit.Label(word, "standing-word", "standing-word--" + word.ToLowerInvariant()));
                row.AddToClassList("standing-row");
                if (standing.HasLeft(id))
                {
                    row.Add(UiKit.Label("left the party", "muted"));
                }

                // QA H-2 (owner): a writers' note is never shown; the name stands alone then.
                var description = Crpg.Game.Text.ShownText.StandingDescription(item);
                _screens.Tip.Attach(row, () => description == null ? $"<b>{item.Name}</b>" : $"<b>{item.Name}</b>\n{description}");
                parent.Add(row);
            }
        }

        private void Debug(VisualElement parent, PartyState party)
        {
            var standing = party.Standing;
            var registry = party.Registry;
            parent.Add(UiKit.Section("Debug"));
            var ids = new List<string> { StandingIds.GoodEvil, StandingIds.LawChaos, StandingIds.Mark }
                .Concat(registry.OfType<FactionData>().Select(f => f.Id))
                .Concat(registry.OfType<IndividualData>().Select(i => i.Id))
                .Concat(registry.OfType<CompanionData>().Select(c => c.Id))
                .ToList();
            var pick = new DropdownField("Standing", ids, Math.Max(0, ids.IndexOf(_debugId)));
            pick.AddToClassList("wide-field");
            pick.RegisterValueChangedCallback(e => _debugId = e.newValue);
            var amount = new IntegerField("Amount") { value = _debugAmount };
            amount.RegisterValueChangedCallback(e => _debugAmount = e.newValue);
            parent.Add(pick);
            parent.Add(amount);
            parent.Add(UiKit.Row(
                UiKit.Button("Change", () => Act(() => standing.Change(_debugId, _debugAmount, "debug panel"))),
                UiKit.Button("Meet", () => Act(() => standing.Meet(_debugId))),
                UiKit.Button("Meet everyone", () => Act(() =>
                {
                    foreach (var id in ids.Skip(3))
                    {
                        standing.Meet(id);
                    }
                }))));
            parent.Add(UiKit.Row(
                UiKit.Button("Mark: favor", () => Act(() => standing.ChangeMark("favor", "debug panel"))),
                UiKit.Button("Mark: gift", () => Act(() => standing.ChangeMark("gift", "debug panel"))),
                UiKit.Button("Mark: rite", () => Act(() => standing.ChangeMark("rite", "debug panel")))));

            parent.Add(UiKit.Label(
                $"Good/Evil {standing.Get(StandingIds.GoodEvil)} · Law/Chaos {standing.Get(StandingIds.LawChaos)} · Mark {standing.Get(StandingIds.Mark)} ({standing.MarkStageId})" +
                (standing.IsMarkHidden ? " · hidden" : string.Empty), "muted"));
            foreach (var pair in standing.Values.Where(p => standing.KindOf(p.Key) != StandingKind.Morality && standing.KindOf(p.Key) != StandingKind.Mark && standing.KindOf(p.Key) != StandingKind.Suspicion))
            {
                parent.Add(UiKit.Label($"{standing.NoteName(pair.Key)}: {pair.Value}", "muted"));
            }

            parent.Add(UiKit.Section("Story flags"));
            var flags = party.Flags;
            foreach (var flag in flags.Declared.OrderBy(f => f.Id, StringComparer.Ordinal))
            {
                var id = flag.Id;
                var value = flag.Type == FlagType.Bool ? (flags.GetBool(id) ? "true" : "false") : flags.GetInt(id).ToString();
                var button = flag.Type == FlagType.Bool
                    ? UiKit.Button("Toggle", () => Act(() => flags.Set(id, !flags.GetBool(id))))
                    : UiKit.Button("+1", () => Act(() => flags.Increment(id)));
                var row = UiKit.Row(UiKit.Label($"{id} = {value}", flags.IsSet(id) ? "sheet-line" : "muted"), button);
                row.AddToClassList("standing-row");
                _screens.Tip.Attach(row, () => $"<b>{flag.Name}</b>\n{flag.Description}\nSet by: {flag.SetBy}");
                parent.Add(row);
            }

            parent.Add(UiKit.Section("Standing log"));
            if (standing.Log.Count == 0)
            {
                parent.Add(UiKit.Label("Empty.", "muted"));
            }

            foreach (var entry in standing.Log.Reverse().Take(25))
            {
                var minutes = entry.GameSeconds / 60;
                parent.Add(UiKit.Label($"Day {minutes / Crpg.Game.Party.PartyClock.MinutesPerDay + 1}, {minutes % Crpg.Game.Party.PartyClock.MinutesPerDay / 60:00}:{minutes % 60:00} · {entry.Id} {UiKit.Signed(entry.Amount)} · {entry.Reason}", "log-line"));
            }
        }

        private void Act(Action change)
        {
            change();
            _screens.Sheet.Refresh();
        }
    }
}
