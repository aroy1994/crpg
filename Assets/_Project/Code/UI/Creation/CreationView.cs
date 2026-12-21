using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Rules.Statistics;
using Crpg.UI.Common;
using Crpg.Unity.Characters;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Creation
{
    /// <summary>
    /// The character creation flow (M3 spec section 1): one step at a time, with the live sheet beside it and the
    /// problems of the current step under it. All rules come from <see cref="CharacterDraft"/>; this class only shows
    /// choices and records clicks. Used by the creation scene and, for respecs, as an overlay in the test scene.
    /// </summary>
    public sealed class CreationView
    {
        private static readonly CoreAttribute[] AttributeOrder =
        {
            CoreAttribute.Strength, CoreAttribute.Dexterity, CoreAttribute.Constitution,
            CoreAttribute.Intelligence, CoreAttribute.Wisdom, CoreAttribute.Charisma,
        };

        private static readonly Dictionary<CreationStep, string> StepTitles = new Dictionary<CreationStep, string>
        {
            [CreationStep.Ancestry] = "Ancestry",
            [CreationStep.Heritage] = "Heritage",
            [CreationStep.Background] = "Background",
            [CreationStep.Class] = "Class",
            [CreationStep.Boosts] = "Attribute Boosts",
            [CreationStep.Skills] = "Skills",
            [CreationStep.Languages] = "Languages",
            [CreationStep.Feats] = "Feats",
            [CreationStep.Spells] = "Spells",
            [CreationStep.Kit] = "Kit and Money",
            [CreationStep.Appearance] = "Appearance",
            [CreationStep.Voice] = "Voice",
            [CreationStep.Portrait] = "Portrait",
            [CreationStep.Name] = "Name",
            [CreationStep.Review] = "Review",
        };

        private readonly ContentRegistry _registry;
        private readonly HoverTip _tip;
        private readonly string _finishText;
        private readonly ScrollView _steps;
        private readonly ScrollView _options;
        private readonly CharacterSummaryView _sheet;
        private readonly Label _problems;
        private readonly Button _back;
        private readonly Button _next;
        private string _portraitFolder = PortraitLibrary.DefaultFolder;

        /// <summary>Counts step changes, so a scroll put back after a click can't land on the next step's page.</summary>
        private int _page;

        public CreationView(ContentRegistry registry, VisualElement root, CharacterDraft draft, string title, string finishText, HoverTip tip)
        {
            _registry = registry;
            _tip = tip;
            if (_tip != null)
            {
                // P-3 fix 19: in creation the tip sits beside the card it describes.
                _tip.BesideElement = true;
            }

            _finishText = finishText;
            Draft = draft;

            Root = UiKit.Box("creation");
            // QB-8: the shared header strip and title, and each column in the dark frame.
            var header = UiFrame.AsHeader(UiKit.Box("creation-header"));
            header.Add(UiFrame.AsTitle(UiKit.Label(title, "screen-title")));
            Cancel = UiKit.Button("Cancel", () => Cancelled?.Invoke(), "crpg-button--quiet");
            header.Add(Cancel);
            Root.Add(header);

            var body = UiKit.Box("creation-body");
            // QA H-1: the step list scrolls in its own column on a short screen rather than running out of it.
            _steps = new ScrollView(ScrollViewMode.Vertical);
            _steps.AddToClassList("steps");
            UiFrame.Apply(_steps, UiFrame.Dark);
            _steps.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _options = new ScrollView(ScrollViewMode.Vertical);
            _options.AddToClassList("options");
            UiFrame.Apply(_options, UiFrame.Dark);

            // Z-3 (R5-18): the scroll bar is always there, so a long step (Spells) doesn't narrow the column when the
            // bar appears, which re-wrapped the lines under the step title and nudged the page sideways.
            _options.verticalScrollerVisibility = ScrollerVisibility.AlwaysVisible;
            _options.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            var stage = UiKit.Box("stage");
            stage.pickingMode = PickingMode.Ignore;
            _sheet = new CharacterSummaryView(registry, tip);

            // P-3 fix 19: the live sheet scrolls on its own, so a long one never pushes the page.
            var sheetScroll = new ScrollView(ScrollViewMode.Vertical);
            sheetScroll.AddToClassList("live-sheet");
            UiFrame.Apply(sheetScroll, UiFrame.Dark);
            sheetScroll.Add(_sheet.Root);
            body.Add(_steps);
            body.Add(_options);
            body.Add(stage);
            body.Add(sheetScroll);
            Root.Add(body);

            var footer = UiFrame.Apply(UiKit.Box("creation-footer"), UiFrame.Dark);
            _problems = UiKit.Label(string.Empty, "problems");
            _back = UiKit.Button("Back", () => Go(Step - 1));
            _next = UiKit.Button("Next", Next, "crpg-button--primary");
            footer.Add(_problems);
            footer.Add(_back);
            footer.Add(_next);
            Root.Add(footer);

            root.Add(Root);
            Render();
        }

        public VisualElement Root { get; }

        public CharacterDraft Draft { get; }

        public CreationStep Step { get; private set; } = CreationStep.Ancestry;

        public Button Cancel { get; }

        /// <summary>Raised with the finished draft when the player confirms on the Review step.</summary>
        public event Action<CharacterDraft> Finished;

        public event Action Cancelled;

        /// <summary>Raised after every change, with the preview (null until the core choices are made), for the 3D figure.</summary>
        public event Action<BuiltCharacter> Changed;

        public void Go(CreationStep step)
        {
            var max = Enum.GetValues(typeof(CreationStep)).Cast<CreationStep>().Max();
            Step = (CreationStep)Mathf.Clamp((int)step, 0, (int)max);
            _page++;

            // QA H-1: every step opens at its top, now and after the new page's first layout.
            _options.scrollOffset = Vector2.zero;
            Render();
            _options.scrollOffset = Vector2.zero;
            var page = _page;
            _options.schedule.Execute(() =>
            {
                if (page == _page)
                {
                    _options.scrollOffset = Vector2.zero;
                }
            });
        }

        /// <summary>The Next button: the next step, or on Review, finish (if everything is chosen).</summary>
        public void Next()
        {
            if (Step == CreationStep.Review)
            {
                if (Draft.Steps.All(Draft.IsValid))
                {
                    Finished?.Invoke(Draft);
                }

                return;
            }

            var missing = Step == CreationStep.Class ? MissingClassChoice() : null;
            if (missing != null)
            {
                // P-3 fix 17: the doctrine and saint sit below the classes; Next shows them instead of moving on.
                var target = _options.Q(SectionName(missing));
                if (target != null)
                {
                    _options.ScrollTo(target);
                }

                _problems.text = missing == "saint" ? "Choose your saint (below the classes)."
                    : missing == VariantKey ? $"Choose your {Draft.VariantSubclass.Name.ToLowerInvariant()} (below the classes)."
                    : "Choose your " + Draft.SubclassChoices.First(c => c.Key == missing).Name.ToLowerInvariant() + " (below the classes).";
                return;
            }

            Go(Step + 1);
        }

        /// <summary>The class step's first unmade choice below the class cards (a subclass key, or "saint"), or null.</summary>
        private string MissingClassChoice()
        {
            if (Draft.Class == null)
            {
                return null;
            }

            foreach (var choice in Draft.SubclassChoices)
            {
                if (!Draft.Subclasses.TryGetValue(choice.Key, out var picked) || string.IsNullOrEmpty(picked))
                {
                    return choice.Key;
                }
            }

            if (Draft.VariantSubclass != null && Draft.ChosenVariant == null)
            {
                return VariantKey;
            }

            return Draft.IsCleric && string.IsNullOrEmpty(Draft.SaintId) ? "saint" : null;
        }

        /// <summary>HH-12: the section name of a subclass's versions (a draconic bloodline's dragon).</summary>
        private const string VariantKey = "variant";

        private static string SectionName(string key) => "class-choice-" + key;

        /// <summary>P-3 fix 17: what a saint gives a cleric, and the first of their edicts as a one-line creed.</summary>
        private string SaintFacts(SaintData saint)
        {
            var domains = string.Join(", ", saint.Domains.Select(d => Names.Of(_registry, d)));
            var facts = $"{Names.Title(saint.DivineFont ?? string.Empty)} font · domains {domains} · favoured weapon {Names.Of(_registry, saint.FavoredWeapon)} · divine skill {Names.Of(_registry, saint.DivineSkill)}";
            var creed = saint.Edicts?.FirstOrDefault();
            return string.IsNullOrEmpty(creed) ? facts : facts + $"\n<i>“{char.ToUpperInvariant(creed[0])}{creed.Substring(1)}.”</i>";
        }

        /// <summary>Records a change and redraws everything, keeping the options list where it was scrolled.</summary>
        private void Change(Action change)
        {
            var scroll = _options.scrollOffset;
            var page = _page;
            change();
            Render();

            // Z-3 (R5-18): put the list back at once (the rebuilt list is as long as the old one in nearly every case),
            // and again after the next layout in case its length changed. Waiting a frame alone made the page jump.
            _options.scrollOffset = scroll;
            _options.schedule.Execute(() =>
            {
                if (page == _page)
                {
                    _options.scrollOffset = scroll;
                }
            });
        }

        private void Render()
        {
            _tip?.Hide();

            // P-3 fix 20: a class with one possible key attribute has it picked already.
            var keyOptions = Draft.KeyAttributeOptions.ToList();
            if (keyOptions.Count == 1 && Draft.KeyAttribute != keyOptions[0])
            {
                Draft.KeyAttribute = keyOptions[0];
            }

            RenderSteps();
            _options.Clear();
            _options.Add(UiKit.Label(StepTitles[Step], "step-title"));
            switch (Step)
            {
                case CreationStep.Ancestry: RenderAncestry(); break;
                case CreationStep.Heritage: RenderHeritage(); break;
                case CreationStep.Background: RenderBackground(); break;
                case CreationStep.Class: RenderClass(); break;
                case CreationStep.Boosts: RenderBoosts(); break;
                case CreationStep.Skills: RenderSkills(); break;
                case CreationStep.Languages: RenderLanguages(); break;
                case CreationStep.Feats: RenderFeats(); break;
                case CreationStep.Spells: RenderSpells(); break;
                case CreationStep.Kit: RenderKit(); break;
                case CreationStep.Appearance: RenderAppearance(); break;
                case CreationStep.Voice: RenderVoice(); break;
                case CreationStep.Portrait: RenderPortrait(); break;
                case CreationStep.Name: RenderName(); break;
                case CreationStep.Review: RenderReview(); break;
            }

            RefreshSummary();
        }

        /// <summary>The parts outside the options list: the live sheet, the step's problems and the Back/Next buttons.</summary>
        private void RefreshSummary()
        {
            var preview = SafePreview();
            var shown = preview?.Build;
            if (shown != null)
            {
                shown.Name = string.IsNullOrWhiteSpace(Draft.Name) ? "Unnamed" : Draft.Name;
            }

            _sheet.Show(preview);
            var problems = Draft.Problems(Step).ToList();
            _problems.text = problems.Count == 0 ? string.Empty : string.Join("\n", problems.Take(3));
            _back.SetEnabled(Step > CreationStep.Ancestry);
            _next.text = Step == CreationStep.Review ? _finishText : "Next";
            _next.SetEnabled(Step != CreationStep.Review || Draft.Steps.All(Draft.IsValid));
            Changed?.Invoke(preview);
        }

        private BuiltCharacter SafePreview()
        {
            try
            {
                return Draft.Preview();
            }
            catch (Exception e) when (e is InvalidOperationException || e is ArgumentException || e is KeyNotFoundException)
            {
                // A half-made build can still trip the factory (a feat from a class you just changed away from).
                return Draft.Preview(includeFeats: false);
            }
        }

        private void RenderSteps()
        {
            _steps.Clear();
            foreach (var step in Draft.Steps)
            {
                var s = step;
                var button = UiKit.Button((Draft.IsValid(step) ? "✓ " : "   ") + StepTitles[step], () => Go(s), "step");
                button.EnableInClassList("step--current", step == Step);
                button.EnableInClassList("step--done", Draft.IsValid(step));
                _steps.Add(button);
            }
        }

        // ---- Steps ----

        private void RenderAncestry()
        {
            foreach (var ancestry in Draft.AncestryOptions)
            {
                var a = ancestry;
                var boosts = string.Join(", ", a.AttributeBoosts.Select(b => b == AncestryData.FreeBoost ? "free" : Names.Title(b)));
                var flaws = a.AttributeFlaws.Count > 0 ? $"; flaw {string.Join(", ", a.AttributeFlaws.Select(Names.Title))}" : string.Empty;
                var facts = $"{a.HitPoints} HP · {Names.Title(a.Size)} · {a.Speed} ft · boosts {boosts}{flaws}";
                _options.Add(UiKit.Option(a.Name, facts, Describe(a), Draft.AncestryId == a.Id, () => Change(() => Draft.SetAncestry(a.Id)), _tip));
            }
        }

        private void RenderHeritage()
        {
            if (Draft.Ancestry == null)
            {
                _options.Add(UiKit.Label("Choose an ancestry first.", "muted"));
                return;
            }

            foreach (var heritage in Draft.HeritageOptions)
            {
                var h = heritage;
                _options.Add(UiKit.Option(h.Name, FirstSentence(h.Description), h.Description, Draft.HeritageId == h.Id, () => Change(() =>
                {
                    Draft.HeritageId = h.Id;
                    Draft.HeritageSkill = null;
                }), _tip));
            }

            if (Draft.Heritage != null && Draft.Heritage.TrainsChosenSkill)
            {
                _options.Add(UiKit.Section("Skill to train"));
                AddChoiceButtons(StandardStatistics.Skills.Select(s => s.Id), id => Draft.HeritageSkill == id, id => Draft.HeritageSkill = id);
            }
        }

        private void RenderBackground()
        {
            foreach (var background in Draft.BackgroundOptions)
            {
                var b = background;
                var skills = b.TrainedSkills.Select(s => Names.Of(_registry, s)).ToList();
                if (b.TrainedOneOf.Count > 0)
                {
                    skills.Add("one of " + string.Join("/", b.TrainedOneOf.Select(s => Names.Of(_registry, s))));
                }

                var facts = $"{string.Join(" or ", b.AttributeBoostOptions.Select(UiKit.AttributeShort))} · {string.Join(", ", skills)} · {Names.Of(_registry, "skill.lore." + (b.LoreTopic ?? string.Empty))} · {Names.Of(_registry, b.SkillFeat)}";
                _options.Add(UiKit.Option(b.Name, facts, b.Description, Draft.BackgroundId == b.Id, () => Change(() => Draft.SetBackground(b.Id)), _tip));
            }
        }

        private void RenderClass()
        {
            foreach (var classData in Draft.ClassOptions)
            {
                var c = classData;
                var facts = $"{c.HitPoints} HP per level · key {string.Join(" or ", CharacterFactory.KeyAttributeOptions(c, Enumerable.Empty<SubclassData>()).Select(UiKit.AttributeShort))}";
                _options.Add(UiKit.Option(c.Name, facts, c.Description, Draft.ClassId == c.Id, () => Change(() => Draft.SetClass(c.Id)), _tip));
            }

            foreach (var choice in Draft.SubclassChoices)
            {
                var key = choice.Key;
                var section = UiKit.Section(choice.Name);
                section.name = SectionName(key);
                _options.Add(section);
                var subclassOptions = Draft.SubclassOptions(key).ToList();
                if (subclassOptions.Count == 0)
                {
                    // HH-12: an inventor's modifications wait for the innovation they belong to.
                    _options.Add(UiKit.Label("Make the choice above first.", "muted"));
                }

                foreach (var subclass in subclassOptions)
                {
                    var s = subclass;
                    var selected = Draft.Subclasses.TryGetValue(key, out var current) && current == s.Id;
                    // Z-3 (R5-18): every subclass card (a bloodline, a doctrine…) carries a one-line summary.
                    _options.Add(UiKit.Option(s.Name, FirstSentence(s.Description), s.Description, selected, () => Change(() => Draft.SetSubclass(key, s.Id)), _tip));
                }
            }

            // HH-12: a subclass that comes in versions (a draconic bloodline's dragon, an elemental bloodline's element).
            var variantOf = Draft.VariantSubclass;
            if (variantOf != null)
            {
                var variantSection = UiKit.Section(variantOf.Name);
                variantSection.name = SectionName(VariantKey);
                _options.Add(variantSection);
                foreach (var variant in Draft.VariantOptions)
                {
                    var v = variant;
                    var facts = string.Join(" · ", new[]
                    {
                        v.Tradition != null ? v.Tradition + " tradition" : null,
                        v.TrainedSkill != null ? "trains " + Names.Of(_registry, v.TrainedSkill) : null,
                        v.DamageType != null ? v.DamageType + " damage" : null,
                    }.Where(f => f != null));
                    _options.Add(UiKit.Option(v.Name, string.IsNullOrEmpty(facts) ? null : facts, $"<b>{v.Name}</b> ({variantOf.Name})", Draft.SubclassVariant == v.Name, () => Change(() => Draft.SubclassVariant = v.Name), _tip));
                }
            }

            if (Draft.IsCleric)
            {
                var saintSection = UiKit.Section("Saint");
                saintSection.name = SectionName("saint");
                _options.Add(saintSection);
                foreach (var saint in Draft.SaintOptions)
                {
                    var s = saint;
                    _options.Add(UiKit.Option(s.Name, SaintFacts(s), s.Description, Draft.SaintId == s.Id, () => Change(() => Draft.SaintId = s.Id), _tip));
                }
            }
        }

        private void RenderBoosts()
        {
            if (Draft.Ancestry == null || Draft.Background == null || Draft.Class == null)
            {
                _options.Add(UiKit.Label("Choose an ancestry, background and class first.", "muted"));
                return;
            }

            _options.Add(UiKit.Label("Each boost adds +1. Boosts from one source go to different attributes, and no attribute can start above +4.", "muted"));

            _options.Add(UiKit.Section($"Ancestry: {Draft.Ancestry.Name}"));

            // P-3 fix 20: the "two free boosts" swap only shows where it changes something (not for a human, whose
            // boosts are already two free ones with no flaw).
            var givesOnlyFree = Draft.Ancestry.AttributeBoosts.All(b => b == AncestryData.FreeBoost) && Draft.Ancestry.AttributeFlaws.Count == 0;
            if (!givesOnlyFree || Draft.AncestryTwoFree)
            {
                var twoFree = new Toggle("Take two free boosts instead (no flaw)") { value = Draft.AncestryTwoFree };
                twoFree.RegisterValueChangedCallback(e => Change(() =>
                {
                    Draft.AncestryTwoFree = e.newValue;
                    Draft.AncestryFreeBoosts.Clear();
                }));
                _options.Add(twoFree);
            }

            var fixedBoosts = Draft.AncestryFixedBoosts.ToList();
            var flaws = Draft.AncestryFlaws.ToList();
            if (fixedBoosts.Count > 0 || flaws.Count > 0)
            {
                _options.Add(UiKit.Label($"Fixed: {string.Join(", ", fixedBoosts.Select(UiKit.AttributeName))}" + (flaws.Count > 0 ? $"; flaw: {string.Join(", ", flaws.Select(UiKit.AttributeName))}" : string.Empty), "muted"));
            }

            _options.Add(UiKit.Label($"Free boosts: {Draft.AncestryFreeBoosts.Count}/{Draft.AncestryFreeBoostCount}", "muted"));
            AddAttributeToggles(Draft.AncestryFreeBoosts, Draft.AncestryFreeBoostCount, fixedBoosts);

            // HH-12: Player Core's optional voluntary flaws (roleplaying only: they give nothing back).
            _options.Add(UiKit.Section($"Voluntary flaws (optional, {Draft.VoluntaryFlaws.Count} taken)"));
            _options.Add(UiKit.Label("Each lowers an attribute by 1 and gives nothing in return, for a hero with a real weakness. One per attribute.", "muted"));
            AddAttributeToggles(Draft.VoluntaryFlaws, AttributeOrder.Length, AttributeOrder.Except(Draft.VoluntaryFlawOptions).ToList());

            _options.Add(UiKit.Section($"Background: {Draft.Background.Name}"));
            AddAttributePicker(Draft.Background.AttributeBoostOptions, () => Draft.BackgroundBoost, a => Draft.BackgroundBoost = a);
            _options.Add(UiKit.Label("Free boost (not the same attribute):", "muted"));
            AddAttributePicker(AttributeOrder, () => Draft.BackgroundFreeBoost, a => Draft.BackgroundFreeBoost = a);

            _options.Add(UiKit.Section($"Class: {Draft.Class.Name} key attribute"));
            AddAttributePicker(Draft.KeyAttributeOptions, () => Draft.KeyAttribute, a => Draft.KeyAttribute = a);

            _options.Add(UiKit.Section($"Four free boosts ({Draft.FreeBoosts.Count}/{CharacterDraft.FreeBoostCount})"));
            AddAttributeToggles(Draft.FreeBoosts, CharacterDraft.FreeBoostCount, new List<CoreAttribute>());

            var totals = Draft.Attributes();
            var row = UiKit.Box("attribute-row");
            foreach (var attribute in AttributeOrder)
            {
                var cell = UiKit.Box("attribute");
                cell.Add(UiKit.Label(UiKit.AttributeShort(attribute), "attribute-name"));
                cell.Add(UiKit.Label(UiKit.Signed(totals[attribute]), "attribute-value"));
                cell.EnableInClassList("attribute--over", totals[attribute] > CharacterDraft.MaxStartingModifier);
                row.Add(cell);
            }

            _options.Add(UiKit.Section("Result"));
            _options.Add(row);
        }

        private void RenderSkills()
        {
            if (Draft.Class == null || Draft.Background == null)
            {
                _options.Add(UiKit.Label("Choose a background and class first.", "muted"));
                return;
            }

            var automatic = Draft.TrainedSkills.Except(Draft.FreeSkills).Select(s => Names.Of(_registry, s));
            _options.Add(UiKit.Label("Already trained: " + string.Join(", ", automatic), "muted"));
            if (Draft.Class.SkillTraining.TrainedOneOf.Count > 0)
            {
                _options.Add(UiKit.Section($"{Draft.Class.Name}: trained in one of"));
                AddChoiceButtons(Draft.Class.SkillTraining.TrainedOneOf, id => Draft.ClassOneOfSkill == id, id => Draft.ClassOneOfSkill = id);
            }

            if (Draft.Background.TrainedOneOf.Count > 0)
            {
                _options.Add(UiKit.Section($"{Draft.Background.Name}: trained in one of"));
                AddChoiceButtons(Draft.Background.TrainedOneOf, id => Draft.BackgroundOneOfSkill == id, id => Draft.BackgroundOneOfSkill = id);
            }

            // HH-12: a subclass that trains one skill from a list (a mastermind's field of study).
            foreach (var subclass in Draft.SubclassOneOfChoices.ToList())
            {
                var id = subclass.Id;
                _options.Add(UiKit.Section($"{subclass.Name}: trained in one of"));
                AddChoiceButtons(subclass.TrainedOneOf, skill => Draft.SubclassOneOfSkills.TryGetValue(id, out var picked) && picked == skill, skill => Draft.SubclassOneOfSkills[id] = skill);
            }

            _options.Add(UiKit.Section($"Choose {Draft.FreeSkillCount} more ({Draft.FreeSkills.Count} chosen)"));
            _options.Add(UiKit.Label("Class skills plus your Intelligence modifier; a skill trained twice gives another pick.", "muted"));

            // Z-3 (R5-18): Lore skills sit in their own group under the ordinary skills.
            var standard = new HashSet<string>(StandardStatistics.Skills.Select(s => s.Id));
            var options = Draft.FreeSkillOptions.ToList();
            AddFreeSkillButtons(options.Where(standard.Contains));
            var lores = options.Where(id => !standard.Contains(id)).ToList();
            if (lores.Count > 0)
            {
                _options.Add(UiKit.Section("Lore"));
                _options.Add(UiKit.Label("A Lore is a narrow field of knowledge. It counts as one of your skill picks.", "muted"));
                AddFreeSkillButtons(lores);
            }
        }

        private void AddFreeSkillButtons(IEnumerable<string> skills)
        {
            var grid = UiKit.Box("choice-grid");
            foreach (var skill in skills)
            {
                var id = skill;
                var chosen = Draft.FreeSkills.Contains(id);
                var button = UiKit.Button(Names.Of(_registry, id), () => Change(() =>
                {
                    if (!Draft.FreeSkills.Remove(id) && Draft.FreeSkills.Count < Draft.FreeSkillCount)
                    {
                        Draft.FreeSkills.Add(id);
                    }
                }), "choice");
                button.EnableInClassList("choice--selected", chosen);
                grid.Add(button);
            }

            _options.Add(grid);
        }

        private void RenderFeats()
        {
            var slots = Draft.FeatSlots;
            if (slots.Count == 0)
            {
                _options.Add(UiKit.Label("Choose an ancestry, heritage and class first.", "muted"));
                return;
            }

            var automatic = Draft.AutomaticFeats.Select(id => Names.Of(_registry, id)).ToList();
            if (automatic.Count > 0)
            {
                _options.Add(UiKit.Label("Granted automatically: " + string.Join(", ", automatic), "muted"));
            }

            // Granted feats can still ask for a choice: a cleric's Domain Initiate needs one of the saint's domains.
            foreach (var (feat, options, required) in Draft.AutomaticChoices().ToList())
            {
                _options.Add(UiKit.Section($"{feat.Name} (granted)"));
                _options.Add(FeatChoiceView.Render(feat, options, required, Draft.PicksForAutomatic(feat.Id), _registry, _tip, Change));
            }

            for (var i = 0; i < slots.Count; i++)
            {
                var slot = i;
                _options.Add(UiKit.Section($"{Names.Title(slots[i].Type)} feat ({slots[i].Source})"));
                var options = Draft.FeatOptions(slot).ToList();
                if (options.Count == 0)
                {
                    _options.Add(UiKit.Label("Nothing qualifies yet: check your skills.", "muted"));
                }

                foreach (var feat in options)
                {
                    var f = feat;
                    var facts = f.NeedsEngineSupport ? "rules not automated yet" : null;
                    _options.Add(UiKit.Option(f.Name, facts, $"<b>{f.Name}</b> (level {f.Level})\n{f.Description}", Draft.FeatAt(slot) == f.Id, () => Change(() => Draft.SetFeat(slot, f.Id)), _tip));
                }

                AddFeatChoices(slot);
            }
        }

        /// <summary>The pick a chosen feat asks for, and the pick of the feat it grants (General Training).</summary>
        private void AddFeatChoices(int slot)
        {
            foreach (var granted in new[] { false, true })
            {
                var feat = Draft.ChoiceFeat(slot, granted);
                var options = Draft.ChoiceOptions(slot, granted, out var required);
                if (feat?.Choice != null && required > 0)
                {
                    var picks = granted ? Draft.FeatPicks.ForGranted(slot) : Draft.FeatPicks.For(slot);
                    _options.Add(FeatChoiceView.Render(feat, options, required, picks, _registry, _tip, Change));
                }
            }
        }

        /// <summary>P-2 fix 11: one line on what preparing spells means.</summary>
        private const string PreparingLine = "Each day you prepare spells into your slots. You start with fight-ready spells; change them with Prepare Spells on the character sheet.";

        private void RenderSpells()
        {
            if (!Draft.ChoosesSpells)
            {
                _options.Add(UiKit.Label(Draft.Class == null ? "Choose a class first." : $"{Draft.Class.Name}s don't choose spells at creation.", "muted"));
                if (Draft.Class?.Spellcasting?.Type == CastingType.Prepared)
                {
                    _options.Add(UiKit.Label(PreparingLine, "muted"));
                }

                return;
            }

            var spellbook = Draft.Class.Spellcasting.SpellbookStart != null;
            _options.Add(UiKit.Label(spellbook
                ? $"Your spellbook ({Draft.Tradition} tradition): you prepare your spells each day from these."
                : $"Your repertoire ({Draft.Tradition} tradition): the spells you know and can cast.", "muted"));
            if (Draft.Class.Spellcasting.Type == CastingType.Prepared)
            {
                _options.Add(UiKit.Label(PreparingLine, "muted"));
            }
            foreach (var cantrips in new[] { true, false })
            {
                var count = Draft.SpellsToChoose(cantrips);
                var chosen = Draft.Spells.Count(id => _registry.Get<SpellData>(id).Rank == 0 == cantrips);
                _options.Add(UiKit.Section(cantrips ? $"Cantrips ({chosen}/{count})" : $"1st-rank spells ({chosen}/{count})"));
                foreach (var spell in Draft.SpellOptions(cantrips))
                {
                    var s = spell;
                    var isCantrip = cantrips;
                    _options.Add(UiKit.Option(s.Name, null, s.Description, Draft.Spells.Contains(s.Id), () => Change(() =>
                    {
                        if (!Draft.Spells.Remove(s.Id) && Draft.Spells.Count(id => _registry.Get<SpellData>(id).Rank == 0 == isCantrip) < Draft.SpellsToChoose(isCantrip))
                        {
                            Draft.Spells.Add(s.Id);
                        }
                    }), _tip));
                }
            }

            if (Draft.CurriculumToChoose == 0)
            {
                return;
            }

            // A school change leaves old picks behind; drop the ones that aren't on the new curriculum.
            var curriculum = Draft.CurriculumOptions.ToList();
            Draft.CurriculumSpells.RemoveAll(id => curriculum.All(s => s.Id != id));
            _options.Add(UiKit.Section($"Curriculum spells ({Draft.CurriculumSpells.Count}/{Draft.CurriculumToChoose})"));
            foreach (var spell in curriculum)
            {
                var s = spell;
                _options.Add(UiKit.Option(s.Name, null, s.Description, Draft.CurriculumSpells.Contains(s.Id), () => Change(() =>
                {
                    if (!Draft.CurriculumSpells.Remove(s.Id) && Draft.CurriculumSpells.Count < Draft.CurriculumToChoose)
                    {
                        Draft.CurriculumSpells.Add(s.Id);
                    }
                }), _tip));
            }
        }

        /// <summary>HH-12: the ancestry's languages, and the extra ones Intelligence (and a human's extra) allows.</summary>
        private void RenderLanguages()
        {
            if (Draft.Ancestry == null)
            {
                _options.Add(UiKit.Label("Choose an ancestry first.", "muted"));
                return;
            }

            _options.Add(UiKit.Label("You speak " + Crpg.Game.Text.LanguageNames.List(_registry, Draft.AncestryLanguages) + ".", "muted"));
            var count = Draft.LanguageCount;
            _options.Add(UiKit.Section($"Extra languages ({Draft.Languages.Count}/{count})"));
            _options.Add(UiKit.Label(count == 0
                ? "An Intelligence modifier of +1 or more lets you learn more languages (raise it on the Attribute Boosts step)."
                : "One for each point of Intelligence" + (Draft.Ancestry.AdditionalLanguages > 0 ? $", plus {Draft.Ancestry.AdditionalLanguages} from your ancestry" : string.Empty) + ". Any you leave open can be learned later.", "muted"));
            foreach (var language in Draft.LanguageOptions)
            {
                var id = language;
                var name = Crpg.Game.Text.LanguageNames.Of(_registry, id);
                _options.Add(UiKit.Option(name, Crpg.Game.Text.LanguageNames.NoteOf(_registry, id), $"<b>{name}</b>\n{Crpg.Game.Text.LanguageNames.NoteOf(_registry, id)}", Draft.Languages.Contains(id), () => Change(() =>
                {
                    if (!Draft.Languages.Remove(id) && Draft.Languages.Count < Draft.LanguageCount)
                    {
                        Draft.Languages.Add(id);
                    }
                }), _tip));
            }
        }

        /// <summary>HH-12: what the class kit holds, and the starting money.</summary>
        private void RenderKit()
        {
            if (Draft.Class == null)
            {
                _options.Add(UiKit.Label("Choose a class first.", "muted"));
                return;
            }

            _options.Add(UiKit.Label($"You start with the {Draft.Class.Name}'s kit and {CharacterDraft.StartingGold} gp to spend in town.", "muted"));
            _options.Add(UiKit.Section("Kit"));
            var items = Draft.KitItems.ToList();
            _options.Add(UiKit.Label(items.Count == 0 ? "—" : string.Join(", ", items.Select(i => Names.Of(_registry, ItemSpec.ItemId(i)))), "muted"));
            _options.Add(UiKit.Section("Money"));
            _options.Add(UiKit.Label($"{CharacterDraft.StartingGold} gp", "muted"));
        }

        /// <summary>HH-12: the voice set (stand-in names until HH-11's recorded sets).</summary>
        private void RenderVoice()
        {
            AddPresetRow("Voice", CreationCatalog.Voices, () => Draft.Voice, v => Draft.Voice = v);
            _options.Add(UiKit.Label("Your hero's barks and battle cries.", "muted"));
        }

        private void RenderAppearance()
        {
            // HH-12: the UMA generator replaces the old picker when bodies are generated.
            if (Crpg.UI.Creation.Appearance.AppearanceGeneratorView.Render(_options, Draft, _registry, Change))
            {
                return;
            }

            var a = Draft.Appearance;

            // BB-5: the ancestry's real models when this computer has them, else the stand-in presets.
            AddPresetRow("Body", Draft.OfferedBodies, () => a.Body, v => Draft.SetBody(v));
            if (Draft.HasModelBody)
            {
                // A model is one painted figure: its head, hair, skin and eyes are its own, and only the clothes can
                // be recolored, so the rows that shape the stand-in figure are left out.
                AddClothingTintRow();
                return;
            }

            AddPresetRow("Head", CreationCatalog.Heads, () => a.Head, v => a.Head = v);
            AddPresetRow("Hair", CreationCatalog.Hair, () => a.Hair, v => a.Hair = v);
            AddSwatchRow("Skin", CreationCatalog.SkinColors, () => a.SkinColor, v => a.SkinColor = v);
            AddSwatchRow("Hair color", CreationCatalog.HairColors, () => a.HairColor, v => a.HairColor = v);
            AddSwatchRow("Eyes", CreationCatalog.EyeColors, () => a.EyeColor, v => a.EyeColor = v);
            AddSwatchRow("Clothing", CreationCatalog.ClothingColors, () => a.ClothingColor, v => a.ClothingColor = v);
        }

        private void RenderPortrait()
        {
            _options.Add(UiKit.Section("Portraits"));
            var grid = UiKit.Box("portrait-grid");
            foreach (var option in CreationCatalog.Portraits)
            {
                grid.Add(PortraitButton(option.Id, option.Label));
            }

            _options.Add(grid);

            // V-2: painted from the appearance chosen in the last step (it follows any change made there).
            _options.Add(UiKit.Section("From your appearance"));
            var yours = UiKit.Box("portrait-grid");
            foreach (var option in CreationCatalog.AppearancePortraits)
            {
                yours.Add(PortraitButton(option.Id, option.Label));
            }

            _options.Add(yours);

            _options.Add(UiKit.Section("Your own image (PNG or JPG)"));
            var folder = new TextField("Folder") { value = _portraitFolder };
            folder.AddToClassList("wide-field");
            folder.RegisterCallback<FocusOutEvent>(_ => Change(() => _portraitFolder = folder.value));
            _options.Add(folder);
            _options.Add(UiKit.Row(
                UiKit.Button("Refresh", () => Change(() => _portraitFolder = folder.value)),
                UiKit.Button("Open folder", () =>
                {
                    System.IO.Directory.CreateDirectory(_portraitFolder);
                    Application.OpenURL("file:///" + _portraitFolder.Replace('\\', '/'));
                })));

            var files = PortraitLibrary.ImageFiles(_portraitFolder);
            if (files.Count == 0)
            {
                _options.Add(UiKit.Label("No images there yet. Put PNG or JPG files in the folder, then Refresh, or paste a file's full path below.", "muted"));
            }

            var custom = UiKit.Box("portrait-grid");
            foreach (var file in files.Take(24))
            {
                custom.Add(PortraitButton(CreationCatalog.CustomPortraitPrefix + file, System.IO.Path.GetFileNameWithoutExtension(file)));
            }

            _options.Add(custom);
            var path = new TextField("File") { value = CreationCatalog.IsCustomPortrait(Draft.Portrait) ? Draft.Portrait.Substring(CreationCatalog.CustomPortraitPrefix.Length) : string.Empty };
            path.AddToClassList("wide-field");
            _options.Add(path);
            var status = UiKit.Label(string.Empty, "problems");
            _options.Add(UiKit.Row(UiKit.Button("Use this file", () =>
            {
                var file = path.value.Trim().Trim('"');
                if (PortraitLibrary.Load(file) == null)
                {
                    status.text = "That file couldn't be read as a PNG or JPG.";
                    return;
                }

                Change(() => Draft.Portrait = CreationCatalog.CustomPortraitPrefix + file);
            }), status));
        }

        private VisualElement PortraitButton(string id, string label)
        {
            var button = new Button();
            UiKit.ActOnPress(button, () => Change(() => Draft.Portrait = id));
            button.AddToClassList("portrait");
            button.EnableInClassList("portrait--selected", Draft.Portrait == id);
            var image = new Image { image = PortraitPicture(id), scaleMode = ScaleMode.ScaleAndCrop };
            image.AddToClassList("portrait-image");
            button.Add(image);
            button.Add(UiKit.Label(label, "portrait-label"));
            return button;
        }

        /// <summary>A portrait's picture; one from the appearance is rendered from the hero as they look now.</summary>
        private Texture PortraitPicture(string id)
        {
            if (!CreationCatalog.IsAppearancePortrait(id))
            {
                return PortraitLibrary.Get(id);
            }

            _registry.TryGet<AncestryData>(Draft.AncestryId, out var ancestry);
            return AppearancePortraits.Get(id, Draft.Appearance, ancestry) ?? PortraitLibrary.Get(null);
        }

        private void RenderName()
        {
            var field = new TextField("Name") { value = Draft.Name, maxLength = 40 };
            field.AddToClassList("wide-field");
            field.RegisterValueChangedCallback(e =>
            {
                Draft.Name = e.newValue;
                _problems.text = string.Join("\n", Draft.Problems(CreationStep.Name));
                RenderSteps();
            });

            // Z-3: leaving the box updates the sheet and the step list but doesn't rebuild this page. Rebuilding it
            // replaced the "Random name" button in the middle of a click, so its first press was lost (R5-16).
            field.RegisterCallback<FocusOutEvent>(_ =>
            {
                RenderSteps();
                RefreshSummary();
            });
            _options.Add(field);

            // P-3 fix 20: the box is ready to type in, and a button offers a name that fits the setting.
            field.schedule.Execute(() => field.Focus());
            _options.Add(UiKit.Row(UiKit.Button("Random name", () => Change(() => Draft.Name = RandomName()))));

            // HH-12 (Player Core, step 10): pronouns and age, both optional and without rules effects.
            _options.Add(UiKit.Section("Pronouns (optional)"));
            AddPresetRow(null, CreationCatalog.Pronouns.Select(p => new PresetOption(p, p)), () => Draft.Pronouns, v => Draft.Pronouns = Draft.Pronouns == v ? null : v);
            var pronouns = new TextField("Your own") { value = CreationCatalog.Pronouns.Contains(Draft.Pronouns) ? string.Empty : Draft.Pronouns ?? string.Empty, maxLength = 24 };
            pronouns.AddToClassList("wide-field");
            pronouns.RegisterCallback<FocusOutEvent>(_ => Change(() => Draft.Pronouns = string.IsNullOrWhiteSpace(pronouns.value) ? Draft.Pronouns : pronouns.value.Trim()));
            _options.Add(pronouns);
            _options.Add(UiKit.Section("Age (optional)"));
            var age = new TextField("Years") { value = Draft.Age?.ToString() ?? string.Empty, maxLength = 3 };
            age.AddToClassList("wide-field");
            age.RegisterCallback<FocusOutEvent>(_ => Change(() => Draft.Age = int.TryParse(age.value.Trim(), out var years) ? years : (int?)null));
            _options.Add(age);
            var portrait = new Image { image = PortraitPicture(Draft.Portrait), scaleMode = ScaleMode.ScaleAndCrop };
            portrait.AddToClassList("portrait-large");
            _options.Add(portrait);
        }

        private void RenderReview()
        {
            var lines = new List<(string, string)>
            {
                ("Name", string.IsNullOrWhiteSpace(Draft.Name) ? "—" : Draft.Name),
                ("Ancestry", $"{Names.Of(_registry, Draft.AncestryId)} ({Names.Of(_registry, Draft.HeritageId)})"),
                ("Background", Names.Of(_registry, Draft.BackgroundId)),
                ("Class", Names.Of(_registry, Draft.ClassId) + string.Concat(Draft.Subclasses.Values.Select(v => ", " + Names.Of(_registry, v)))),
                ("Skills", string.Join(", ", Draft.TrainedSkills.Select(s => Names.Of(_registry, s)))),
                ("Languages", Crpg.Game.Text.LanguageNames.List(_registry, Draft.AncestryLanguages.Concat(Draft.Languages).Distinct())),
                // P-3 fix 19: every feat the character will have, granted ones included (General Training's pick).
                ("Feats", string.Join(", ", (SafePreview()?.Feats ?? Draft.Feats.Where(f => f != null).Concat(Draft.AutomaticFeats)).Distinct().Select(f => Names.Of(_registry, f)))),
            };
            if (Draft.Saint != null)
            {
                lines.Add(("Saint", Draft.Saint.Name));
            }

            // HH-12: the other choices made on the new steps.
            if (Draft.ChosenVariant != null)
            {
                lines.Add((Draft.VariantSubclass.Name, Draft.ChosenVariant.Name));
            }

            if (Draft.VoluntaryFlaws.Count > 0)
            {
                lines.Add(("Voluntary flaws", string.Join(", ", Draft.VoluntaryFlaws.Select(UiKit.AttributeName))));
            }

            lines.Add(("Kit", string.Join(", ", Draft.KitItems.Select(i => Names.Of(_registry, ItemSpec.ItemId(i)))) + $" · {CharacterDraft.StartingGold} gp"));
            lines.Add(("Voice", CreationCatalog.Voices.FirstOrDefault(v => v.Id == Draft.Voice)?.Label ?? "—"));
            if (!string.IsNullOrWhiteSpace(Draft.Pronouns))
            {
                lines.Add(("Pronouns", Draft.Pronouns));
            }

            if (Draft.Age.HasValue)
            {
                lines.Add(("Age", Draft.Age.Value.ToString()));
            }

            // Z-3 (R5-18): the spells picked on the Spells step (a spellbook's curriculum picks included).
            if (Draft.ChoosesSpells)
            {
                var spells = Draft.Spells.Concat(Draft.CurriculumSpells).Distinct()
                    .Select(id => _registry.TryGet<SpellData>(id, out var spell) ? spell : null)
                    .Where(s => s != null).OrderBy(s => s.Name).ToList();
                lines.Add(("Cantrips", SpellNames(spells.Where(s => s.IsCantrip))));
                lines.Add(("Spells", SpellNames(spells.Where(s => !s.IsCantrip))));
            }

            // P-3 fix 19: what granted feats asked for (a cleric's domain).
            foreach (var (feat, _, _) in Draft.AutomaticChoices().ToList())
            {
                var picks = Draft.PicksForAutomatic(feat.Id);
                if (picks.Count > 0)
                {
                    lines.Add((feat.Choice?.Kind == FeatChoiceKind.Domain ? "Domain" : feat.Name, string.Join(", ", picks.Select(p => Names.Of(_registry, p)))));
                }
            }

            foreach (var (name, value) in lines)
            {
                _options.Add(UiKit.Row(UiKit.Label(name, "review-name"), UiKit.Label(value, "review-value")));
            }

            var problems = Draft.Steps.SelectMany(s => Draft.Problems(s).Select(p => (s, p))).ToList();
            if (problems.Count == 0)
            {
                _options.Add(UiKit.Label($"Everything is chosen. Press {_finishText} when you're ready.", "good"));
                return;
            }

            _options.Add(UiKit.Section("Still to do"));
            foreach (var (step, problem) in problems)
            {
                var s = step;
                _options.Add(UiKit.Button($"{StepTitles[step]}: {problem}", () => Go(s), "problem-link"));
            }
        }

        // ---- Pieces ----

        private static string SpellNames(IEnumerable<SpellData> spells)
        {
            var names = spells.Select(s => s.Name).ToList();
            return names.Count == 0 ? "—" : string.Join(", ", names);
        }

        private void AddChoiceButtons(IEnumerable<string> ids, Func<string, bool> isChosen, Action<string> choose)
        {
            var grid = UiKit.Box("choice-grid");
            foreach (var id in ids)
            {
                var value = id;
                var button = UiKit.Button(Names.Of(_registry, id), () => Change(() => choose(value)), "choice");
                button.EnableInClassList("choice--selected", isChosen(id));
                grid.Add(button);
            }

            _options.Add(grid);
        }

        private void AddAttributePicker(IEnumerable<CoreAttribute> options, Func<CoreAttribute?> current, Action<CoreAttribute> choose)
        {
            var grid = UiKit.Box("choice-grid");
            foreach (var attribute in options)
            {
                var a = attribute;
                var button = UiKit.Button(UiKit.AttributeName(a), () => Change(() => choose(a)), "choice");
                button.EnableInClassList("choice--selected", current() == a);
                grid.Add(button);
            }

            _options.Add(grid);
        }

        /// <summary>Toggles for a list of boosts to different attributes; when full, a new pick replaces the oldest.</summary>
        private void AddAttributeToggles(List<CoreAttribute> chosen, int max, IList<CoreAttribute> unavailable)
        {
            var grid = UiKit.Box("choice-grid");
            foreach (var attribute in AttributeOrder)
            {
                var a = attribute;
                var button = UiKit.Button(UiKit.AttributeName(a), () => Change(() =>
                {
                    if (!chosen.Remove(a))
                    {
                        if (chosen.Count >= max && chosen.Count > 0)
                        {
                            chosen.RemoveAt(0);
                        }

                        if (max > 0)
                        {
                            chosen.Add(a);
                        }
                    }
                }), "choice");
                button.EnableInClassList("choice--selected", chosen.Contains(a));
                button.SetEnabled(!unavailable.Contains(a));
                grid.Add(button);
            }

            _options.Add(grid);
        }

        private void AddPresetRow(string title, IEnumerable<PresetOption> options, Func<string> current, Action<string> choose)
        {
            if (title != null)
            {
                _options.Add(UiKit.Section(title));
            }

            var grid = UiKit.Box("choice-grid");
            foreach (var option in options)
            {
                var id = option.Id;
                var button = UiKit.Button(option.Label, () => Change(() => choose(id)), "choice");
                button.EnableInClassList("choice--selected", current() == id);
                grid.Add(button);
            }

            _options.Add(grid);
        }

        /// <summary>BB-5: the chosen model's clothes: as the model was painted, or one of its tints.</summary>
        private void AddClothingTintRow()
        {
            var a = Draft.Appearance;
            var tints = Draft.OfferedClothingTints;
            if (tints.Count == 0)
            {
                return;
            }

            _options.Add(UiKit.Section("Clothing"));
            var row = UiKit.Box("choice-grid");
            var own = UiKit.Button("Own colours", () => Change(() => a.ClothingTint = null), "choice");
            own.EnableInClassList("choice--selected", string.IsNullOrEmpty(a.ClothingTint));
            row.Add(own);
            foreach (var tint in tints)
            {
                var id = tint.Id;
                var swatch = UiKit.Swatch(tint.Color, a.ClothingTint == id, () => Change(() => a.ClothingTint = id));
                swatch.name = "clothing-tint-" + id;
                var tintName = tint.Name;
                _tip?.Attach(swatch, () => tintName); // QB-13: tooltip only shows in the Editor
                row.Add(swatch);
            }

            _options.Add(row);
            _options.Add(UiKit.Label("Hair, skin and eyes are the model's own.", "muted"));
        }

        private void AddSwatchRow(string title, IEnumerable<string> colors, Func<string> current, Action<string> choose)
        {
            _options.Add(UiKit.Section(title));
            var row = UiKit.Box("choice-grid");
            foreach (var color in colors)
            {
                var hex = color;
                row.Add(UiKit.Swatch(hex, string.Equals(current(), hex, StringComparison.OrdinalIgnoreCase), () => Change(() => choose(hex))));
            }

            _options.Add(row);
        }

        private static readonly System.Random NamePicker = new System.Random();

        /// <summary>A name from the chosen ancestry's list (any ancestry's if none is chosen), never the current one.</summary>
        private string RandomName()
        {
            var pool = (Draft.Ancestry?.SampleNames.Count > 0 ? Draft.Ancestry.SampleNames : _registry.OfType<AncestryData>().SelectMany(a => a.SampleNames))
                .Where(n => n != Draft.Name).ToList();
            return pool.Count == 0 ? Draft.Name : pool[NamePicker.Next(pool.Count)];
        }

        /// <summary>P-3 fix 20: the first sentence of a description, for a card's one-line summary.</summary>
        internal static string FirstSentence(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            var end = text.IndexOf(". ", StringComparison.Ordinal);
            return end < 0 ? text.Trim() : text.Substring(0, end + 1);
        }

        private static string Describe(AncestryData ancestry)
        {
            var features = ancestry.Features.Select(f => $"<b>{f.Name}</b>: {f.Description}");
            return string.Join("\n", new[] { ancestry.Description }.Concat(features));
        }
    }
}
