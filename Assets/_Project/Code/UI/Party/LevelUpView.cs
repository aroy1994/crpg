using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Party;
using Crpg.Rules.Statistics;
using Crpg.UI.Common;
using Crpg.Unity.Content;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    /// <summary>
    /// The level-up screen (M3 spec section 3): what the class gives at the new level (HP, features, feat slots,
    /// skill increases, attribute boosts at 5/10/15/20), the choices, and the character after them.
    /// </summary>
    public sealed class LevelUpView
    {
        private static readonly CoreAttribute[] AttributeOrder =
        {
            CoreAttribute.Strength, CoreAttribute.Dexterity, CoreAttribute.Constitution,
            CoreAttribute.Intelligence, CoreAttribute.Wisdom, CoreAttribute.Charisma,
        };

        private readonly PartyScreens _screens;
        private readonly PartyMember _member;
        private readonly ContentRegistry _registry = ContentSource.Registry;
        private readonly ScrollView _choices;
        private readonly CharacterSummaryView _preview;
        private readonly Label _problems;
        private readonly Button _confirm;

        public LevelUpView(PartyScreens screens, VisualElement modal, PartyMember member)
        {
            _screens = screens;
            _member = member;
            Plan = member.PlanLevelUp();

            var root = UiFrame.Apply(UiKit.Box("creation"), UiFrame.Wood); // QB-8
            var header = UiFrame.AsHeader(UiKit.Box("creation-header"));
            header.Add(UiKit.Label($"{member.Name}: level {Plan.NewLevel}", "screen-title"));
            header.Add(UiKit.Button("Cancel", screens.CloseModal, "crpg-button--quiet"));
            root.Add(header);

            var body = UiKit.Box("creation-body");
            _choices = new ScrollView();
            _choices.AddToClassList("options");
            _preview = new CharacterSummaryView(_registry, screens.Tip);
            _preview.Root.AddToClassList("live-sheet");
            body.Add(_choices);
            var gap = UiKit.Box("stage");
            gap.pickingMode = PickingMode.Ignore;
            body.Add(gap);
            body.Add(_preview.Root);
            root.Add(body);

            var footer = UiKit.Box("creation-footer");
            _problems = UiKit.Label(string.Empty, "problems");
            _confirm = UiKit.Button("Confirm", Confirm, "crpg-button--primary");
            footer.Add(_problems);
            footer.Add(_confirm);
            root.Add(footer);
            modal.Add(root);
            Render();
        }

        public LevelUpPlan Plan { get; }

        public void Confirm()
        {
            if (!Plan.IsValid)
            {
                return;
            }

            _member.LevelUp(Plan);
            _screens.CloseModal();
            _screens.RefreshAll();
        }

        /// <summary>Redraws after a choice (tests call it after filling the plan directly).</summary>
        public void Render()
        {
            _screens.Tip.Hide();
            var scroll = _choices.scrollOffset;
            _choices.Clear();
            _choices.Add(UiKit.Label($"+{Plan.HitPointGain} Hit Points", "step-title"));

            if (Plan.Features.Count > 0)
            {
                _choices.Add(UiKit.Section("New class features"));
                _choices.Add(UiKit.Label(string.Join(", ", Plan.Features.Select(f => Names.Of(_registry, f))), "muted"));
            }

            // HH-12: a subclass choice made at this level (a champion's blessing, an exemplar's root epithet).
            foreach (var choice in Plan.SubclassChoices)
            {
                var key = choice.Key;
                _choices.Add(UiKit.Section(choice.Name));
                foreach (var subclass in Plan.SubclassOptions(key))
                {
                    var s = subclass;
                    var selected = Plan.SubclassPicks.TryGetValue(key, out var picked) && picked == s.Id;
                    _choices.Add(UiKit.Option(s.Name, null, $"<b>{s.Name}</b>\n{s.Description}", selected, () => Change(() => Plan.SubclassPicks[key] = s.Id), _screens.Tip));
                }
            }

            if (Plan.AttributeBoostCount > 0)
            {
                _choices.Add(UiKit.Section($"Attribute boosts ({Plan.AttributeBoosts.Count}/{Plan.AttributeBoostCount}, different attributes)"));
                _choices.Add(UiKit.Label("A boost adds +1, or +½ toward the next point once an attribute is +4 or more.", "muted"));
                var grid = UiKit.Box("choice-grid");
                foreach (var attribute in AttributeOrder)
                {
                    var a = attribute;
                    var button = UiKit.Button(attribute.ToString(), () => Change(() =>
                    {
                        if (!Plan.AttributeBoosts.Remove(a) && Plan.AttributeBoosts.Count < Plan.AttributeBoostCount)
                        {
                            Plan.AttributeBoosts.Add(a);
                        }
                    }), "choice");
                    button.EnableInClassList("choice--selected", Plan.AttributeBoosts.Contains(a));
                    grid.Add(button);
                }

                _choices.Add(grid);
            }

            if (Plan.SkillIncreaseCount > 0)
            {
                _choices.Add(UiKit.Section($"Skill increase ({Plan.SkillIncreases.Count}/{Plan.SkillIncreaseCount})"));
                _choices.Add(UiKit.Label("Raises a skill one rank: untrained to trained, trained to expert (master from level 7, legendary from 15).", "muted"));
                var grid = UiKit.Box("choice-grid");
                var options = Plan.SkillIncreaseOptions.Concat(Plan.SkillIncreases).Distinct().OrderBy(s => Names.Of(_registry, s));
                foreach (var skill in options)
                {
                    var s = skill;
                    var rank = Plan.Before.Character.Proficiencies[s];
                    var button = UiKit.Button($"{Names.Of(_registry, s)} ({Proficiency.Name(rank)})", () => Change(() =>
                    {
                        if (!Plan.SkillIncreases.Remove(s) && Plan.SkillIncreases.Count < Plan.SkillIncreaseCount)
                        {
                            Plan.SkillIncreases.Add(s);
                        }
                    }), "choice");
                    button.EnableInClassList("choice--selected", Plan.SkillIncreases.Contains(s));
                    grid.Add(button);
                }

                _choices.Add(grid);
            }

            for (var i = 0; i < Plan.FeatSlots.Count; i++)
            {
                var slot = i;
                _choices.Add(UiKit.Section($"{Names.Title(Plan.FeatSlots[i])} feat"));
                foreach (var feat in Plan.FeatOptions(slot).Concat(Plan.FeatAt(slot) != null ? new[] { _registry.Get<FeatData>(Plan.FeatAt(slot)) } : new FeatData[0]).Distinct().OrderBy(f => f.Level).ThenBy(f => f.Name))
                {
                    var f = feat;
                    var facts = $"level {f.Level}" + (f.NeedsEngineSupport ? " · rules not automated yet" : string.Empty);
                    _choices.Add(UiKit.Option(f.Name, facts, $"<b>{f.Name}</b>\n{f.Description}", Plan.FeatAt(slot) == f.Id, () => Change(() => Plan.SetFeat(slot, f.Id)), _screens.Tip));
                }

                foreach (var granted in new[] { false, true })
                {
                    var chosenFeat = Plan.ChoiceFeat(slot, granted);
                    var choiceOptions = Plan.ChoiceOptions(slot, granted, out var required);
                    if (chosenFeat?.Choice != null && required > 0)
                    {
                        var picks = granted ? Plan.FeatPicks.ForGranted(slot) : Plan.FeatPicks.For(slot);
                        _choices.Add(FeatChoiceView.Render(chosenFeat, choiceOptions, required, picks, _registry, _screens.Tip, Change));
                    }
                }
            }

            foreach (var feature in Plan.ChoiceFeatures)
            {
                var id = feature.Id;
                _choices.Add(UiKit.Section(feature.Name));
                _choices.Add(UiKit.Label(feature.Description, "muted"));
                var options = Plan.FeatureChoiceOptions(feature);
                if (options.Count == 0)
                {
                    _choices.Add(UiKit.Label("Nothing to pick from yet.", "muted"));
                }

                var grid = UiKit.Box("choice-grid");
                foreach (var option in options)
                {
                    var value = option;
                    var label = _registry.TryGet<FeatData>(value, out var feat) ? $"{feat.Name} ({feat.Level})" : Names.Title(value);
                    var button = UiKit.Button(label, () => Change(() => Plan.FeatureChoices[id] = value), "choice");
                    button.EnableInClassList("choice--selected", Plan.FeatureChoices.TryGetValue(id, out var picked) && picked == value);
                    grid.Add(button);
                }

                _choices.Add(grid);
            }

            foreach (var group in Plan.SpellGroups)
            {
                var picks = Plan.PicksFor(group.Key);
                _choices.Add(UiKit.Section($"{group.Label} ({picks.Count}/{group.Count})"));
                if (group.Options.Count == 0)
                {
                    _choices.Add(UiKit.Label(group.Signature ? "No spells of this rank known yet." : "No spells of this rank can be cast in the game yet.", "muted"));
                }

                foreach (var spell in group.Options)
                {
                    var s = spell;
                    var facts = s.IsCantrip ? "cantrip" : $"rank {s.Rank}";
                    _choices.Add(UiKit.Option(s.Name, facts, $"<b>{s.Name}</b>\n{s.Description}", picks.Contains(s.Id), () => Change(() =>
                    {
                        if (!picks.Remove(s.Id) && picks.Count < group.Count)
                        {
                            picks.Add(s.Id);
                        }
                    }), _screens.Tip));
                }
            }

            _choices.schedule.Execute(() => _choices.scrollOffset = scroll);
            _preview.Show(Plan.Preview() ?? Plan.Before, withSkillsAndFeats: true);
            var problems = Plan.Problems().ToList();
            _problems.text = string.Join("\n", problems.Take(3));
            _confirm.SetEnabled(problems.Count == 0);
        }

        private void Change(System.Action change)
        {
            change();
            Render();
        }
    }
}
