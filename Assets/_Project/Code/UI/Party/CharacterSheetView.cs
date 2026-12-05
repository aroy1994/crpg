using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Reactions;
using Crpg.Game.Party;
using Crpg.Rules.Progression;
using Crpg.Rules.Statistics;
using Crpg.UI.Common;
using Crpg.Unity.Characters;
using Crpg.Unity.Content;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    public enum SheetTab
    {
        Summary,
        Skills,
        FeatsAndFeatures,
        Spells,
        Conditions,
    }

    /// <summary>
    /// The character sheet (C): Summary, Skills, Feats &amp; Features, Spells and Conditions tabs, every number with its
    /// breakdown on hover. Out of combat it also has the Level Up button and the debug tools (XP, respec, export).
    /// </summary>
    public sealed class CharacterSheetView
    {
        private readonly PartyScreens _screens;
        private readonly VisualElement _tabs;
        private readonly VisualElement _content;
        private readonly ContentRegistry _registry = ContentSource.Registry;

        public CharacterSheetView(PartyScreens screens, VisualElement body)
        {
            _screens = screens;
            _tabs = UiKit.Box("tab-bar");
            _content = UiKit.Box("sheet-content");
            body.Add(_tabs);
            body.Add(_content);
        }

        public SheetTab Tab { get; private set; } = SheetTab.Summary;

        /// <summary>Path of the last exported build, for the message and tests.</summary>
        public string LastExportPath { get; private set; }

        public void ShowTab(SheetTab tab)
        {
            Tab = tab;
            Refresh();
        }

        public void Refresh()
        {
            _tabs.Clear();
            foreach (var (tab, title) in new[]
            {
                (SheetTab.Summary, "Summary"), (SheetTab.Skills, "Skills"), (SheetTab.FeatsAndFeatures, "Feats & Features"),
                (SheetTab.Spells, "Spells"), (SheetTab.Conditions, "Conditions"),
            })
            {
                var t = tab;
                var button = UiKit.Button(title, () => ShowTab(t), "tab");
                button.EnableInClassList("tab--selected", tab == Tab);
                _tabs.Add(button);
            }

            _content.Clear();
            var member = _screens.SelectedMember;
            switch (Tab)
            {
                case SheetTab.Summary: Summary(member); break;
                case SheetTab.Skills: Skills(member); break;
                case SheetTab.FeatsAndFeatures: Feats(member); break;
                case SheetTab.Spells: Spells(member); break;
                case SheetTab.Conditions: Conditions(member); break;
            }
        }

        private void Summary(PartyMember member)
        {
            var row = UiKit.Box("sheet-summary");
            var left = UiKit.Box("sheet-left");
            var portrait = new Image { image = PortraitLibrary.Get(member.Build.Portrait), scaleMode = ScaleMode.ScaleAndCrop };
            portrait.AddToClassList("portrait-large");
            left.Add(portrait);
            var xp = member.Level >= Rules.Creatures.Character.MaxLevel ? "Max level" : $"XP {member.Experience} / {ExperienceRules.PerLevel}";
            left.Add(UiKit.Label(xp, "sheet-line"));
            if (member.PendingRespecLevels > 0)
            {
                left.Add(UiKit.Label($"{member.PendingRespecLevels} level(s) to retake after the respec", "muted"));
            }

            if (_screens.InCombat)
            {
                left.Add(UiKit.Label("In combat: the sheet is read-only.", "muted"));
            }
            else
            {
                if (member.CanLevelUp)
                {
                    left.Add(UiKit.Button($"Level Up to {member.Level + 1}", () => _screens.OpenLevelUp(member), "crpg-button--primary"));
                }

                Camp(left);
                if (member.Buffs.Active.Count > 0)
                {
                    left.Add(UiKit.Section("Elixirs"));
                    foreach (var buff in member.Buffs.Active)
                    {
                        var minutesLeft = System.Math.Max(1, (buff.EndsAtSecond - _screens.Party.Clock.Seconds + 59) / 60);
                        left.Add(UiKit.Label($"{buff.Item.Name}: {minutesLeft} min left", "muted"));
                    }
                }

                left.Add(UiKit.Section("Debug"));
                left.Add(UiKit.Button($"+{ExperienceRules.PerLevel} XP", () => member.AddExperience(ExperienceRules.PerLevel)));
                left.Add(UiKit.Button($"Respec ({Game.Inventory.Purse.Format(Respec.Fee(member.Level))})", () => _screens.OpenRespec(member)));
                left.Add(UiKit.Button("Export to JSON", () => Export(member)));
                if (LastExportPath != null)
                {
                    var saved = UiKit.Label("Saved " + LastExportPath, "muted");
                    saved.style.maxWidth = 200;
                    left.Add(saved);
                }
            }

            var summary = new CharacterSummaryView(_registry, _screens.Tip);
            summary.Show(member.Built, withSkillsAndFeats: false);
            summary.Root.AddToClassList("sheet-right");
            var bulk = member.Inventory.TotalBulk;
            summary.Root.Add(UiKit.Section("Carrying"));
            summary.Root.Add(UiKit.Label($"Bulk {bulk} (encumbered over {member.Character.EncumberedBulkLimit}, can't carry more than {member.Character.MaximumBulkLimit})", "muted"));
            summary.Root.Add(UiKit.Section("Strikes"));
            foreach (var weapon in member.Built.Weapons)
            {
                var attack = member.Character.AttackRoll(weapon.ToWeaponProfile());
                var line = UiKit.Label($"{weapon.Name} {UiKit.Signed(attack.Modifier)} · {weapon.Damage} {weapon.DamageType}", "feat-line");
                _screens.Tip.Attach(line, () => UiKit.Breakdown($"{weapon.Name} attack", attack));
                summary.Root.Add(line);
            }

            row.Add(left);
            row.Add(summary.Root);
            _content.Add(row);
        }

        private void Skills(PartyMember member)
        {
            var view = new CharacterSummaryView(_registry, _screens.Tip);
            view.ShowSkills(member.Built);
            view.Root.AddToClassList("sheet-full");
            _content.Add(view.Root);
        }

        /// <summary>
        /// Reactions fire on their own when their trigger happens (no mid-action prompts); these switches let the player
        /// keep one from firing, e.g. hold Reactive Strike so a fighter isn't baited. They work in combat too.
        /// </summary>
        private void Reactions(PartyMember member, VisualElement parent)
        {
            var reactions = CombatReactions.For(member.Built.Feats, member.Character.Features).ToList();
            if (reactions.Count == 0)
            {
                return;
            }

            parent.Add(UiKit.Section("Reactions (used automatically when on)"));
            foreach (var reaction in reactions)
            {
                var toggle = new Toggle(reaction.Name) { value = !member.DisabledReactions.Contains(reaction.Id) };
                toggle.AddToClassList("feat-line");
                toggle.RegisterValueChangedCallback(e =>
                {
                    if (e.newValue)
                    {
                        member.DisabledReactions.Remove(reaction.Id);
                    }
                    else
                    {
                        member.DisabledReactions.Add(reaction.Id);
                    }
                });
                parent.Add(toggle);
            }

            var shield = member.Inventory.Equipment.OffHand;
            if (shield?.Item is ShieldData data && reactions.Contains(CombatReactions.ShieldBlock))
            {
                var hp = data.HitPoints - shield.Damage;
                var state = hp <= 0 ? " · destroyed" : hp <= data.BreakThreshold ? " · broken (no AC bonus)" : string.Empty;
                parent.Add(UiKit.Label($"{data.Name}: Hardness {data.Hardness}, {hp}/{data.HitPoints} HP, breaks at {data.BreakThreshold}{state}", "muted"));
            }
        }

        /// <summary>
        /// Party care between fights: Treat Wounds by the party's best healer (10 minutes, or an hour for double
        /// healing) and an 8-hour rest. Results go to the message line; the party clock shows the time.
        /// </summary>
        private void Camp(VisualElement parent)
        {
            var party = _screens.Party;
            parent.Add(UiKit.Section("Camp"));
            parent.Add(UiKit.Label(party.Clock.ToString(), "muted"));
            var healer = PartyCare.BestHealer(party);
            if (healer != null)
            {
                parent.Add(UiKit.Button($"Treat Wounds, 10 min ({healer.Name})", () => Care(PartyCare.TreatWounds(party, healer, Roller))));
                parent.Add(UiKit.Button("Treat Wounds, 1 hour (double)", () => Care(PartyCare.TreatWounds(party, healer, Roller, fullHour: true))));
            }
            else
            {
                parent.Add(UiKit.Label("Nobody can Treat Wounds (needs Medicine and a healer's toolkit).", "muted"));
            }

            parent.Add(UiKit.Button("Rest 8 hours", () => Care(PartyCare.Rest(party))));
        }

        private static readonly Rules.Dice.IDiceRoller Roller = new Rules.Dice.RandomDiceRoller();

        private void Care(IReadOnlyList<string> lines)
        {
            _screens.RefreshAll();
            _screens.Say(string.Join("\n", lines));
        }

        private void Feats(PartyMember member)
        {
            var scroll = new ScrollView();
            scroll.AddToClassList("sheet-full");
            var feats = member.Built.Feats.Select(id => _registry.TryGet<FeatData>(id, out var f) ? f : null).Where(f => f != null).ToList();
            Reactions(member, scroll);
            foreach (var group in feats.GroupBy(f => f.FeatType).OrderBy(g => g.Key))
            {
                scroll.Add(UiKit.Section($"{group.Key} feats"));
                foreach (var feat in group.OrderBy(f => f.Level))
                {
                    var picked = member.Built.ChosenFor(feat.Id).Select(v => Names.Of(_registry, v)).ToList();
                    var name = picked.Count > 0 ? $"{feat.Name}: {string.Join(", ", picked)}" : feat.Name;
                    var line = UiKit.Label($"{name} <color=#9a9080>(level {feat.Level}){(feat.NeedsEngineSupport ? " · rules not automated yet" : string.Empty)}</color>", "feat-line");
                    line.enableRichText = true;
                    _screens.Tip.Attach(line, () => $"<b>{feat.Name}</b>\n{feat.Description}");
                    scroll.Add(line);
                }
            }

            scroll.Add(UiKit.Section("Class features"));
            foreach (var id in member.Character.Features)
            {
                scroll.Add(UiKit.Label(Names.Of(_registry, id), "feat-line"));
            }

            var ancestry = _registry.Get<AncestryData>(member.Build.AncestryId);
            var heritage = _registry.Get<HeritageData>(member.Build.HeritageId);
            scroll.Add(UiKit.Section("Ancestry features"));
            foreach (var feature in ancestry.Features)
            {
                var line = UiKit.Label(feature.Name, "feat-line");
                _screens.Tip.Attach(line, () => $"<b>{feature.Name}</b>\n{feature.Description}");
                scroll.Add(line);
            }

            var heritageLine = UiKit.Label($"{heritage.Name} (heritage)", "feat-line");
            _screens.Tip.Attach(heritageLine, () => $"<b>{heritage.Name}</b>\n{heritage.Description}");
            scroll.Add(heritageLine);
            _content.Add(scroll);
        }

        private void Spells(PartyMember member)
        {
            var c = member.Character;
            if (c.SpellcastingAttribute == null)
            {
                _content.Add(UiKit.Label($"{member.Name} doesn't cast spells.", "muted"));
                return;
            }

            var classData = _registry.Get<ClassData>(member.Build.ClassId);
            var tradition = classData.Spellcasting.Tradition ?? member.Build.SubclassIds.Select(id => _registry.Get<SubclassData>(id).Tradition).FirstOrDefault(t => t != null);
            _content.Add(UiKit.Label($"{Names.Title(tradition ?? "?")} {classData.Spellcasting.Type.ToString().ToLowerInvariant()} caster ({c.SpellcastingAttribute})", "sheet-line"));
            var grid = UiKit.Box("stat-grid");
            foreach (var (id, title, isDc) in new[] { (StandardStatistics.SpellAttack, "Spell attack", false), (StandardStatistics.SpellDc, "Spell DC", true) })
            {
                var value = c.GetStatistic(id);
                var cell = UiKit.Box("stat");
                cell.Add(UiKit.Label(title, "stat-name"));
                cell.Add(UiKit.Label(isDc ? value.Dc.ToString() : UiKit.Signed(value.Modifier), "stat-value"));
                _screens.Tip.Attach(cell, () => UiKit.Breakdown(title, value, isDc));
                grid.Add(cell);
            }

            _content.Add(grid);
            _content.Add(UiKit.Section("Known spells"));
            if (member.Build.Spells.Count == 0)
            {
                _content.Add(UiKit.Label("None recorded yet. Preparing and casting spells come with the spell data (task 4-3e) and M4.", "muted"));
            }

            foreach (var id in member.Build.Spells)
            {
                var spell = _registry.Get<SpellData>(id);
                var line = UiKit.Label($"{spell.Name} <color=#9a9080>({(spell.Rank == 0 ? "cantrip" : "rank " + spell.Rank)})</color>", "feat-line");
                line.enableRichText = true;
                _screens.Tip.Attach(line, () => $"<b>{spell.Name}</b>\n{spell.Description}");
                _content.Add(line);
            }
        }

        private void Conditions(PartyMember member)
        {
            var c = member.Character;
            _content.Add(UiKit.Label($"HP {c.HitPoints}/{c.MaxHitPoints}" + (c.TemporaryHitPoints > 0 ? $" (+{c.TemporaryHitPoints} temporary)" : string.Empty), "sheet-line"));
            if (c.Conditions.Active.Count == 0)
            {
                _content.Add(UiKit.Label("No conditions.", "muted"));
                return;
            }

            foreach (var condition in c.Conditions.Active)
            {
                var line = UiKit.Label(Names.Title(condition.DisplayName), "feat-line");
                var description = _registry.TryGet<ConditionData>(condition.Id, out var data) ? data.Description : string.Empty;
                _screens.Tip.Attach(line, () => $"<b>{Names.Title(condition.DisplayName)}</b>\n{description}");
                _content.Add(line);
            }
        }

        /// <summary>Writes the build (every choice, as content IDs) to Documents/CRPG/Exports.</summary>
        public string Export(PartyMember member)
        {
            var folder = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "CRPG", "Exports");
            Directory.CreateDirectory(folder);
            var safeName = string.Concat((member.Name ?? "character").Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));
            LastExportPath = Path.Combine(folder, $"{safeName}.json");
            File.WriteAllText(LastExportPath, member.Build.ToJson());
            Refresh();
            return LastExportPath;
        }
    }
}
