using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Reactions;
using Crpg.Game.Party;
using Crpg.Game.Spells;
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
        Standing,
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
        private readonly StandingView _standing;

        public CharacterSheetView(PartyScreens screens, VisualElement body)
        {
            _screens = screens;
            _standing = new StandingView(screens);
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
                (SheetTab.Spells, "Spells"), (SheetTab.Conditions, "Conditions"), (SheetTab.Standing, "Standing"),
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
                case SheetTab.Standing: _standing.Build(_content, _screens.Party); break;
            }
        }

        private void Summary(PartyMember member)
        {
            var row = UiKit.Box("sheet-summary");
            var left = UiKit.Box("sheet-left");
            var portrait = new Image { image = PortraitLibrary.For(member.Build), scaleMode = ScaleMode.ScaleAndCrop };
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

                if (Crpg.Unity.Story.StoryDirector.TalkNodeFor(_screens.Party, member) != null)
                {
                    left.Add(UiKit.Button($"Talk to {member.Name}", () => _screens.TalkTo(member)));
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

                // P-4 fix 21: the cheats are for developers only.
                if (Crpg.Unity.Session.DeveloperMode.IsOn)
                {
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
            }

            var summary = new CharacterSummaryView(_registry, _screens.Tip);
            summary.Show(member.Built, withSkillsAndFeats: false);
            summary.Root.AddToClassList("sheet-right");
            var bulk = member.Inventory.TotalBulk;
            summary.Root.Add(UiKit.Section("Carrying"));
            summary.Root.Add(UiKit.Label($"Bulk {bulk} (encumbered over {member.Character.EncumberedBulkLimit}, can't carry more than {member.Character.MaximumBulkLimit})", "muted"));
            summary.Root.Add(UiKit.Section("Strikes"));
            foreach (var weapon in Crpg.Game.Combat.CombatantFactory.WithFist(member.Built.Weapons, _registry))
            {
                var attack = member.Character.AttackRoll(weapon.ToWeaponProfile());
                var line = UiKit.Label($"{weapon.Name} {UiKit.Signed(attack.Modifier)} · {weapon.Damage} {weapon.DamageType}", "feat-line");
                _screens.Tip.Attach(line, () => UiKit.Breakdown($"{weapon.Name} attack", attack));
                summary.Root.Add(line);
            }

            HeroPointsSection(member, summary.Root);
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
        /// <summary>Hero points (4-9): how many, what they do, and whether to be asked about spending them.</summary>
        private static void HeroPointsSection(PartyMember member, VisualElement parent)
        {
            var points = member.HeroPoints;
            parent.Add(UiKit.Section("Hero points"));
            var pips = new string('◆', points.Current) + new string('◇', points.Max - points.Current);
            parent.Add(UiKit.Label($"{pips}  {points.Current} of {points.Max}", "sheet-line"));
            parent.Add(UiKit.Label("Spend 1 to reroll a failed check (the second roll stands), or all of them to pull back from dying. A full rest tops you up to 1.", "muted"));
            var toggle = new Toggle("Ask to use hero points") { value = points.Ask };
            toggle.AddToClassList("feat-line");
            toggle.RegisterValueChangedCallback(e => points.Ask = e.newValue);
            parent.Add(toggle);
            LightCantripToggle(member, parent);
        }

        /// <summary>A-2: the light cantrip's orb is a standing choice (it lasts until the next daily preparations).</summary>
        private static void LightCantripToggle(PartyMember member, VisualElement parent)
        {
            if (!Crpg.Game.Exploration.Lighting.KnowsLightCantrip(member))
            {
                return;
            }

            parent.Add(UiKit.Section("Light cantrip"));
            var toggle = new Toggle("Keep an orb of light up") { value = member.LightOrbOn };
            toggle.name = "light-orb-toggle";
            toggle.AddToClassList("feat-line");
            toggle.RegisterValueChangedCallback(e => member.LightOrbOn = e.newValue);
            parent.Add(toggle);
            parent.Add(UiKit.Label("Bright light in 20 feet and dim light 20 feet beyond, until your next daily preparations.", "muted"));
        }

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
                // Z-4 (R5-26): the healer's name used to be inside the button and ran past its edge in the narrow column.
                parent.Add(UiKit.Label($"Healer: {healer.Name}", "muted"));
                parent.Add(CareButton("Treat Wounds (10 min)", () => Care(PartyCare.TreatWounds(party, healer, Roller))));
                parent.Add(CareButton("Treat Wounds (1 hour, double)", () => Care(PartyCare.TreatWounds(party, healer, Roller, fullHour: true))));
            }
            else
            {
                parent.Add(UiKit.Label("Nobody can Treat Wounds (needs Medicine and a healer's toolkit).", "muted"));
            }

            parent.Add(CareButton("Rest 8 hours", () =>
            {
                // Z-4 (R5-20): the sheet covers the view, so no fade here: the line says the time went by.
                var lines = PartyCare.Rest(party).ToList();
                if (lines.Count > 0 && !lines.Any(l => l.StartsWith(PartyCare.TooSoonPrefix)))
                {
                    lines.Insert(0, Crpg.Game.Exploration.Resting.PassedMessage());
                }

                Care(lines);
            }));
        }

        /// <summary>A camp button that keeps to the column's width: its words wrap instead of running over the edge.</summary>
        private static Button CareButton(string text, System.Action act)
        {
            var button = UiKit.Button(text, act);
            button.style.whiteSpace = WhiteSpace.Normal;
            button.style.flexShrink = 1;
            button.style.alignSelf = Align.Stretch;
            return button;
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
                    _screens.Tip.Attach(line, () => $"<b>{feat.Name}</b>\n{feat.Description}", () => feat.Id);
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
            _screens.Tip.Attach(heritageLine, () => $"<b>{heritage.Name}</b>\n{heritage.Description}", () => heritage.Id);
            scroll.Add(heritageLine);
            _content.Add(scroll);
        }

        private void Spells(PartyMember member)
        {
            var c = member.Character;
            var caster = member.Spells;
            if (c.SpellcastingAttribute == null && (caster == null || !caster.Focus.HasPool))
            {
                _content.Add(UiKit.Label($"{member.Name} doesn't cast spells.", "muted"));
                return;
            }

            var scroll = new ScrollView();
            scroll.AddToClassList("sheet-full");
            _content.Add(scroll);
            if (caster.IsCaster)
            {
                scroll.Add(UiKit.Label($"{Names.Title(caster.Tradition ?? "?")} {caster.Casting.Type.ToString().ToLowerInvariant()} caster ({c.SpellcastingAttribute})", "sheet-line"));
            }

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

            scroll.Add(grid);
            SpellResources(member, scroll);
            if (!_screens.InCombat)
            {
                var buttons = new List<VisualElement>();
                if (caster.IsPrepared)
                {
                    buttons.Add(UiKit.Button("Prepare Spells", () => _screens.OpenPrepareSpells(member), "crpg-button--primary"));
                }

                if (caster.IsCaster)
                {
                    buttons.Add(UiKit.Button(caster.Spellbook != null ? "Spellbook" : caster.IsSpontaneous ? "Repertoire" : "Spell list", () => _screens.OpenSpellbook(member)));
                }

                scroll.Add(UiKit.Row(buttons.ToArray()));
            }

            foreach (var group in caster.CastOptions().GroupBy(GroupName))
            {
                scroll.Add(UiKit.Section(group.Key));
                foreach (var option in group)
                {
                    scroll.Add(SpellLine(member, option));
                }
            }

            if (!_screens.InCombat && caster.CastOptions().Any(OutOfCombatCasting.CanQuickCast))
            {
                scroll.Add(UiKit.Label("Healing spells can be cast here between fights: pick who to cast on.", "muted"));
            }
        }

        private void SpellResources(PartyMember member, VisualElement parent)
        {
            var caster = member.Spells;
            var parts = new List<string>();
            if (caster.Slots != null)
            {
                parts.AddRange(Enumerable.Range(1, caster.HighestRank).Where(r => caster.Slots.Total(r) > 0).Select(r => $"Rank {r}: {caster.Slots.Remaining(r)}/{caster.Slots.Total(r)} slots"));
            }

            if (caster.Focus.HasPool)
            {
                parts.Add($"Focus Points {caster.Focus.Current}/{caster.Focus.Max}");
            }

            if (parts.Count > 0)
            {
                parent.Add(UiKit.Label(string.Join("    ", parts), "sheet-line"));
            }

            if (caster.Planned != null)
            {
                parent.Add(UiKit.Label("New preparations are waiting for the next rest.", "muted"));
            }

            if (!_screens.InCombat && caster.Focus.HasPool && caster.Focus.Current < caster.Focus.Max)
            {
                parent.Add(UiKit.Button($"Refocus ({Rules.Spells.FocusPool.RefocusMinutes} min)", () => Care(new[] { OutOfCombatCasting.Refocus(_screens.Party, member) })));
            }
        }

        private static string GroupName(SpellCastOption option)
        {
            switch (option.Kind)
            {
                case SpellSourceKind.Cantrip: return "Cantrips";
                case SpellSourceKind.Focus: return "Focus spells";
                case SpellSourceKind.Scroll: return "Scrolls";
                case SpellSourceKind.Wand: return "Wands (once a day)";
                case SpellSourceKind.Staff: return option.Item != null ? $"{option.Item.Item.Name} ({option.Item.Charges} charges)" : "Staff";
                default: return $"Rank {option.Rank}";
            }
        }

        private VisualElement SpellLine(PartyMember member, SpellCastOption option)
        {
            var notes = new List<string>();
            if (option.Label != null)
            {
                notes.Add(option.Label);
            }

            if (option.IsHeightened)
            {
                notes.Add($"heightened to {option.Rank}");
            }

            if (!option.Usable)
            {
                notes.Add(option.Kind == SpellSourceKind.Focus ? "no Focus Points" : "spent");
            }

            if (option.Spell.Effect == null)
            {
                notes.Add("not in combat yet");
            }

            var text = notes.Count > 0 ? $"{option.Spell.Name} <color=#9a9080>({string.Join(", ", notes)})</color>" : option.Spell.Name;
            var line = UiKit.Label(text, "feat-line");
            line.enableRichText = true;
            _screens.Tip.Attach(line, () => SpellbookView.Describe(option.Spell), () => option.Spell.Id);
            if (_screens.InCombat || !option.Usable || !OutOfCombatCasting.CanQuickCast(option))
            {
                return line;
            }

            // Quick-cast: one button per party member it could help.
            var row = UiKit.Row(line);
            foreach (var patient in _screens.Party.Members)
            {
                var p = patient;
                var why = OutOfCombatCasting.WhyNot(member, option, p);
                var button = UiKit.Button($"Cast on {p.Name}", () => Care(new[] { OutOfCombatCasting.Cast(member, option, p, Roller) }), "crpg-button--quiet");
                button.SetEnabled(why == null);
                var hp = $"{p.Name}: {p.Character.HitPoints}/{p.Character.MaxHitPoints} HP";
                _screens.Tip.Attach(button, () => why == null ? hp : why);
                row.Add(button);
            }

            return row;
        }

        private void Conditions(PartyMember member)
        {
            var c = member.Character;
            _content.Add(UiKit.Label($"HP {c.HitPoints}/{c.MaxHitPoints}" + (c.TemporaryHitPoints > 0 ? $" (+{c.TemporaryHitPoints} temporary)" : string.Empty), "sheet-line"));
            foreach (var affliction in c.Afflictions.Active)
            {
                var state = affliction.InOnset ? "not yet taken hold" : $"stage {affliction.Stage} of {affliction.Definition.HighestStage}";
                var line = UiKit.Label($"{affliction.Definition.Name} ({state})", "feat-line");
                var description = _registry.TryGet<AfflictionData>(affliction.Definition.Id, out var data) ? data.Description : string.Empty;
                _screens.Tip.Attach(line, () => $"<b>{affliction.Definition.Name}</b>\n{description}\n{Names.Title(affliction.Definition.SaveId)} DC {affliction.Dc} at the end of each stage.");
                _content.Add(line);
            }

            if (c.Conditions.Active.Count == 0)
            {
                _content.Add(UiKit.Label("No conditions.", "muted"));
                return;
            }

            foreach (var condition in c.Conditions.Active)
            {
                var line = UiKit.Label(Names.Title(condition.DisplayName), "feat-line");
                var description = _registry.TryGet<ConditionData>(condition.Id, out var data) ? data.Description : string.Empty;
                var conditionId = condition.Id;
                _screens.Tip.Attach(line, () => $"<b>{Names.Title(condition.DisplayName)}</b>\n{description}", () => conditionId);
                _content.Add(line);
            }
        }

        /// <summary>Writes the build (every choice, as content IDs) to Documents/CRPG/Exports.</summary>
        public string Export(PartyMember member)
        {
            var folder = Path.Combine(Crpg.Game.Saves.DataFolder.Documents, "Exports");
            Directory.CreateDirectory(folder);
            var safeName = string.Concat((member.Name ?? "character").Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));
            LastExportPath = Path.Combine(folder, $"{safeName}.json");
            File.WriteAllText(LastExportPath, member.Build.ToJson());
            Refresh();
            return LastExportPath;
        }
    }
}
