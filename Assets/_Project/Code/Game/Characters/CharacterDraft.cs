using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Characters
{
    public enum CreationStep
    {
        Ancestry,
        Heritage,
        Background,
        Class,
        Boosts,
        Skills,
        Languages,
        Feats,
        Spells,
        Kit,
        Appearance,
        Voice,
        Portrait,
        Name,
        Review,
    }

    /// <summary>One feat slot at creation: its type and where it comes from.</summary>
    public sealed class FeatSlot
    {
        public FeatSlot(string type, string source)
        {
            Type = type;
            Source = source;
        }

        public string Type { get; }

        public string Source { get; }
    }

    /// <summary>
    /// A level-1 character being built step by step (CG-1). Holds every choice, says what's wrong with each step
    /// (Player Core rules: boosts, skills, feats), previews the character live, and turns into a <see cref="BuildData"/>
    /// that <see cref="CharacterFactory"/> builds like any other.
    /// </summary>
    public sealed partial class CharacterDraft
    {
        /// <summary>No attribute modifier may start above this (Player Core, step 6).</summary>
        public const int MaxStartingModifier = 4;

        private readonly ContentRegistry _registry;

        public CharacterDraft(ContentRegistry registry)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            FeatPicks = new FeatPicks(registry);
        }

        public string AncestryId { get; private set; }

        public string HeritageId { get; set; }

        public string BackgroundId { get; private set; }

        public string ClassId { get; private set; }

        /// <summary>Subclass picked for each of the class's choices, by choice key (racket, doctrine, bloodline…).</summary>
        public Dictionary<string, string> Subclasses { get; } = new Dictionary<string, string>();

        public string SaintId { get; set; }

        public List<CoreAttribute> AncestryFreeBoosts { get; } = new List<CoreAttribute>();

        public bool AncestryTwoFree { get; set; }

        public CoreAttribute? BackgroundBoost { get; set; }

        public CoreAttribute? BackgroundFreeBoost { get; set; }

        public CoreAttribute? KeyAttribute { get; set; }

        public List<CoreAttribute> FreeBoosts { get; } = new List<CoreAttribute>();

        /// <summary>The pick for a class "trained in one of" list (Fighter: Acrobatics or Athletics).</summary>
        public string ClassOneOfSkill { get; set; }

        public string BackgroundOneOfSkill { get; set; }

        public string HeritageSkill { get; set; }

        /// <summary>Freely chosen skills (class extras, Intelligence, replacements for doubled training).</summary>
        public List<string> FreeSkills { get; } = new List<string>();

        /// <summary>Picks for feats that ask for a choice (Skill Training's skill...), by slot.</summary>
        public FeatPicks FeatPicks { get; }

        /// <summary>Picks for feats the character gets without choosing them (a cleric's Domain Initiate domain), by feat ID.</summary>
        public Dictionary<string, List<string>> AutomaticPicks { get; } = new Dictionary<string, List<string>>();

        /// <summary>Automatic feats that ask for a choice (and how many picks each needs).</summary>
        public IEnumerable<(FeatData feat, IReadOnlyList<string> options, int required)> AutomaticChoices()
        {
            var context = Context(exceptSlot: -1);
            if (context == null)
            {
                yield break;
            }

            foreach (var id in AutomaticFeats.Distinct())
            {
                if (!_registry.TryGet<FeatData>(id, out var feat) || feat.Choice == null)
                {
                    continue;
                }

                var required = FeatChoiceRules.Required(feat, context);
                if (required > 0)
                {
                    yield return (feat, FeatChoiceRules.Options(feat, context, _registry).ToList(), required);
                }
            }
        }

        public List<string> PicksForAutomatic(string featId)
        {
            if (!AutomaticPicks.TryGetValue(featId, out var picks))
            {
                picks = new List<string>();
                AutomaticPicks[featId] = picks;
            }

            return picks;
        }

        /// <summary>The feat chosen for each slot in <see cref="FeatSlots"/>, by index (null = not chosen).</summary>
        public List<string> Feats { get; } = new List<string>();

        public List<string> Spells { get; } = new List<string>();

        public BuildAppearanceData Appearance { get; } = new BuildAppearanceData
        {
            Body = CreationCatalog.Bodies[1].Id,
            Head = CreationCatalog.Heads[0].Id,
            Hair = CreationCatalog.Hair[1].Id,
            SkinColor = CreationCatalog.SkinColors[1],
            HairColor = CreationCatalog.HairColors[1],
            EyeColor = CreationCatalog.EyeColors[0],
            ClothingColor = CreationCatalog.ClothingColors[0],
        };

        /// <summary>
        /// BB-5: says whether a model body ("body.model.*") can be shown on this computer; the creation screen sets it
        /// from the scene's figure library. Null (the default: tests, tools, a copy without the models) means none can,
        /// and the stand-in presets are offered as before. Setting it refits the appearance's body to the ancestry.
        /// </summary>
        public Func<string, bool> CanShowBody
        {
            get => _canShowBody;
            set
            {
                _canShowBody = value;
                FitBody();
            }
        }

        private Func<string, bool> _canShowBody;

        /// <summary>The bodies the Appearance step offers for the chosen ancestry (see <see cref="HeroBodies"/>).</summary>
        public IReadOnlyList<PresetOption> OfferedBodies => HeroBodies.Offered(_registry, AncestryId, _canShowBody);

        /// <summary>The clothes tints of the chosen body; empty for a stand-in preset.</summary>
        public IReadOnlyList<HeroBodyTintData> OfferedClothingTints => HeroBodies.TintsFor(_registry, Appearance.Body);

        /// <summary>True when the chosen body is a model: head, hair and the color swatches don't apply to it.</summary>
        public bool HasModelBody => HeroBodies.IsModel(Appearance.Body);

        /// <summary>Picks a body, dropping a clothes tint the new body doesn't have.</summary>
        public void SetBody(string bodyId)
        {
            Appearance.Body = bodyId;
            if (HeroBodies.Find(_registry, bodyId)?.Tint(Appearance.ClothingTint) == null)
            {
                Appearance.ClothingTint = null;
            }
        }

        private void FitBody() => HeroBodies.Fit(Appearance, _registry, AncestryId, _canShowBody);

        public string Portrait { get; set; } = CreationCatalog.DefaultPortrait;

        public string Name { get; set; } = "";

        public AncestryData Ancestry => AncestryId != null ? _registry.Get<AncestryData>(AncestryId) : null;

        public HeritageData Heritage => HeritageId != null ? _registry.Get<HeritageData>(HeritageId) : null;

        public BackgroundData Background => BackgroundId != null ? _registry.Get<BackgroundData>(BackgroundId) : null;

        public ClassData Class => ClassId != null ? _registry.Get<ClassData>(ClassId) : null;

        public IEnumerable<SubclassData> SubclassData => Subclasses.Values.Where(v => v != null).Select(_registry.Get<SubclassData>);

        public SaintData Saint => SaintId != null ? _registry.Get<SaintData>(SaintId) : null;

        /// <summary>HH-1 (G12): the class chooses a saint in creation (the name stays from when only clerics did).</summary>
        public bool IsCleric => Class?.ChoosesSaint == true;

        // ---------- choices that reset what depends on them ----------

        public void SetAncestry(string id)
        {
            if (id == AncestryId)
            {
                return;
            }

            AncestryId = id;
            FitBody(); // BB-5: a dwarf doesn't keep a human's body
            if (Appearance.Look != null && Appearance.Look.Ancestry != id)
            {
                Appearance.Look = null; // HH-12: the generator makes a fresh look for the new ancestry
            }

            HeritageId = null;
            HeritageSkill = null;
            AncestryFreeBoosts.Clear();
            VoluntaryFlaws.Clear();
            Languages.Clear();
            Feats.Clear();
            FeatPicks?.ClearAll();
            AutomaticPicks?.Clear();
        }

        public void SetBackground(string id)
        {
            if (id == BackgroundId)
            {
                return;
            }

            BackgroundId = id;
            BackgroundBoost = null;
            BackgroundFreeBoost = null;
            BackgroundOneOfSkill = null;
        }

        public void SetClass(string id)
        {
            if (id == ClassId)
            {
                return;
            }

            ClassId = id;
            Subclasses.Clear();
            SaintId = null;
            KeyAttribute = null;
            ClassOneOfSkill = null;
            Feats.Clear();
            FeatPicks?.ClearAll();
            AutomaticPicks?.Clear();
            Spells.Clear();
            CurriculumSpells.Clear();
            SubclassVariant = null;
            SubclassOneOfSkills.Clear();
        }

        // ---------- options ----------

        public IEnumerable<AncestryData> AncestryOptions => _registry.OfType<AncestryData>().Where(a => GameRelease.IsSelectable(a.PlayerSelectableFrom)).OrderBy(a => a.Name);

        public IEnumerable<HeritageData> HeritageOptions => _registry.OfType<HeritageData>()
            .Where(h => h.IsPlayerSelectable && (h.AncestryId == null || h.AncestryId == AncestryId)).OrderBy(h => h.Name);

        public IEnumerable<BackgroundData> BackgroundOptions => _registry.OfType<BackgroundData>().OrderBy(b => b.Name);

        public IEnumerable<ClassData> ClassOptions => _registry.OfType<ClassData>().Where(c => GameRelease.IsSelectable(c.PlayerSelectableFrom) && Settings.FirearmsGate.Allows(_registry, c)).OrderBy(c => c.Name);

        public IEnumerable<SubclassChoiceData> SubclassChoices => Class?.SubclassChoices.Where(c => c.Level <= 1) ?? Enumerable.Empty<SubclassChoiceData>();

        public IEnumerable<SubclassData> SubclassOptions(string choiceKey) => _registry.OfType<SubclassData>().Where(s => s.ClassId == ClassId && s.Choice == choiceKey && Settings.FirearmsGate.Allows(_registry, s) && MeetsRequirement(s)).OrderBy(s => s.Name);

        public IEnumerable<SaintData> SaintOptions => _registry.OfType<SaintData>().OrderBy(s => s.Name);

        public IEnumerable<CoreAttribute> KeyAttributeOptions => Class != null ? CharacterFactory.KeyAttributeOptions(Class, SubclassData) : Enumerable.Empty<CoreAttribute>();

        /// <summary>The ancestry's fixed boosts (none when taking two free boosts).</summary>
        public IEnumerable<CoreAttribute> AncestryFixedBoosts => Ancestry == null || AncestryTwoFree
            ? Enumerable.Empty<CoreAttribute>()
            : Ancestry.AttributeBoosts.Where(b => b != AncestryData.FreeBoost).Select(ParseAttribute);

        public IEnumerable<CoreAttribute> AncestryFlaws => Ancestry == null || AncestryTwoFree
            ? Enumerable.Empty<CoreAttribute>()
            : Ancestry.AttributeFlaws.Select(ParseAttribute);

        public int AncestryFreeBoostCount => Ancestry == null ? 0 : AncestryTwoFree ? 2 : Ancestry.AttributeBoosts.Count(b => b == AncestryData.FreeBoost);

        public const int FreeBoostCount = 4;

        // ---------- attributes ----------

        /// <summary>Attribute modifiers from the choices made so far (unfinished choices simply don't count yet).</summary>
        public AttributeSet Attributes()
        {
            var attributes = AttributeSet.Zero();
            foreach (var boost in AncestryFixedBoosts.Concat(AncestryFreeBoosts.Take(AncestryFreeBoostCount)))
            {
                attributes.Boost(boost);
            }

            foreach (var flaw in AncestryFlaws.Concat(VoluntaryFlaws.Distinct()))
            {
                attributes.Flaw(flaw);
            }

            if (BackgroundBoost.HasValue)
            {
                attributes.Boost(BackgroundBoost.Value);
            }

            if (BackgroundFreeBoost.HasValue)
            {
                attributes.Boost(BackgroundFreeBoost.Value);
            }

            if (KeyAttribute.HasValue)
            {
                attributes.Boost(KeyAttribute.Value);
            }

            foreach (var boost in FreeBoosts.Take(FreeBoostCount))
            {
                attributes.Boost(boost);
            }

            return attributes;
        }

        // ---------- skills ----------

        /// <summary>Skills the character gets without choosing (class, background, Lore, subclass, saint), with repeats.</summary>
        private List<string> AutomaticSkills()
        {
            var list = new List<string>();
            if (Class != null)
            {
                list.AddRange(Class.SkillTraining.Trained);
            }

            if (Background != null)
            {
                list.AddRange(Background.TrainedSkills);
                if (Background.LoreTopic != null)
                {
                    list.Add(StandardStatistics.Lore(Background.LoreTopic).Id);
                }
            }

            list.AddRange(SubclassData.SelectMany(s => s.TrainedSkills));
            list.AddRange(SubclassSkillPicks());
            if (IsCleric && Saint?.DivineSkill != null)
            {
                list.Add(Saint.DivineSkill);
            }

            foreach (var pick in new[] { ClassOneOfSkill, BackgroundOneOfSkill, HeritageSkill })
            {
                if (pick != null)
                {
                    list.Add(pick);
                }
            }

            return list;
        }

        /// <summary>
        /// Free skill picks: the class's extra skills plus the Intelligence modifier, plus one for each time two
        /// sources would train the same skill (Player Core: you pick another skill instead).
        /// </summary>
        public int FreeSkillCount
        {
            get
            {
                if (Class == null)
                {
                    return 0;
                }

                var training = Class.SkillTraining;
                var intelligence = training.AddIntelligence ? Math.Max(0, Attributes()[CoreAttribute.Intelligence]) : 0;
                var automatic = AutomaticSkills();
                return training.AdditionalSkills + intelligence + (automatic.Count - automatic.Distinct().Count());
            }
        }

        public IEnumerable<string> TrainedSkills => AutomaticSkills().Concat(FreeSkills).Distinct();

        /// <summary>Skills that can still be picked freely: every skill and known Lore not already trained another way.</summary>
        public IEnumerable<string> FreeSkillOptions
        {
            get
            {
                var automatic = new HashSet<string>(AutomaticSkills());
                var lores = _registry.OfType<BackgroundData>().Where(b => b.LoreTopic != null).Select(b => StandardStatistics.Lore(b.LoreTopic).Id);
                return StandardStatistics.Skills.Select(s => s.Id).Concat(lores).Distinct().Where(s => !automatic.Contains(s)).OrderBy(s => s);
            }
        }

        // ---------- feats ----------

        /// <summary>Level-1 feat slots: the class's, plus any the heritage grants. The background's skill feat is automatic.</summary>
        public IReadOnlyList<FeatSlot> FeatSlots
        {
            get
            {
                var slots = new List<FeatSlot>();
                var first = Class?.Levels.FirstOrDefault(l => l.Level == 1);
                if (first != null)
                {
                    // P-3 fix 18: a level-1 ancestry feat comes from the ancestry, so it says so (not "Ancestry feat (Cleric)").
                    slots.AddRange(first.FeatSlots.Select(s => new FeatSlot(s, s == "ancestry" && Ancestry != null ? Ancestry.Name : Class.Name)));
                }

                // HH-12: a subclass can add level-1 slots (a fury barbarian's extra class feat, a kineticist gate's impulses).
                foreach (var subclass in SubclassData)
                {
                    slots.AddRange(subclass.Levels.Where(l => l.Level == 1).SelectMany(l => l.FeatSlots).Select(s => new FeatSlot(s, subclass.Name)));
                }

                if (Heritage != null)
                {
                    slots.AddRange(Heritage.GrantedFeatSlots.Select(s => new FeatSlot(s, Heritage.Name)));
                }

                return slots;
            }
        }

        public string FeatAt(int slot) => slot < Feats.Count ? Feats[slot] : null;

        public void SetFeat(int slot, string featId)
        {
            while (Feats.Count <= slot)
            {
                Feats.Add(null);
            }

            if (Feats[slot] != featId)
            {
                FeatPicks.Clear(slot);
            }

            Feats[slot] = featId;
        }

        /// <summary>Feats that fit a slot and whose prerequisites the character meets with their other choices.</summary>
        public IEnumerable<FeatData> FeatOptions(int slot)
        {
            var slots = FeatSlots;
            var context = Context(exceptSlot: slot);
            if (slot >= slots.Count || context == null)
            {
                return Enumerable.Empty<FeatData>();
            }

            // P-3 fix 18 (owner choice 4): this release hides feats whose rules the game doesn't carry out yet.
            // HH-12: as in level-up, a slot whose every feat waits on the engine (the alchemist's level-1 feats) offers them all
            // anyway, marked "rules not automated yet", so the hero can still be finished.
            return EngineSupport.Offered(FeatRules.Options(_registry, slots[slot].Type, context), HideUnsupportedFeats);
        }

        /// <summary>Leave out feats marked needsEngineSupport (on for this release: they would do nothing in play).</summary>
        public bool HideUnsupportedFeats { get; set; } = true;


        /// <summary>The feat whose choice is shown for a slot: the slot's feat, or the feat it grants.</summary>
        public FeatData ChoiceFeat(int slot, bool forGranted)
        {
            var id = FeatAt(slot);
            if (id == null)
            {
                return null;
            }

            return forGranted ? FeatPicks.GrantedFeat(slot, id) : _registry.Get<FeatData>(id);
        }

        /// <summary>What may be picked for a slot's feat (or the feat it grants), and how many picks it needs.</summary>
        public IReadOnlyList<string> ChoiceOptions(int slot, bool forGranted, out int required)
        {
            var feat = ChoiceFeat(slot, forGranted);
            var context = Context(exceptSlot: slot);
            required = feat == null || context == null ? 0 : FeatChoiceRules.Required(feat, context);
            return required == 0 ? new List<string>() : EngineSupport.OfferedPicks(feat, FeatChoiceRules.Options(feat, context, _registry).ToList(), _registry, HideUnsupportedFeats);
        }

        /// <summary>Feats the character has without picking them (background skill feat, class-granted feats).</summary>
        public IEnumerable<string> AutomaticFeats
        {
            get
            {
                if (Background?.SkillFeat != null)
                {
                    yield return Background.SkillFeat;
                }

                var granted = (Class?.Levels ?? new List<ClassLevelData>()).Concat(SubclassData.SelectMany(s => s.Levels)).Where(l => l.Level <= 1).SelectMany(l => l.GrantedFeats);
                foreach (var id in granted)
                {
                    yield return id;
                }
            }
        }

        private FeatContext Context(int exceptSlot)
        {
            var preview = Preview(includeFeats: false);
            if (preview == null)
            {
                return null;
            }

            var chosen = Feats.Where((f, i) => f != null && i != exceptSlot).Concat(FeatPicks.GrantedFeatIds(Feats, exceptSlot));
            var traits = (Ancestry?.Traits ?? new List<string>()).Concat(Heritage?.Traits ?? new List<string>())
                .Concat(FeatChoiceRules.AdoptedAncestryTraits(FeatPicks.ToChoices(Feats, exceptSlot), _registry));
            return new FeatContext(preview.Character, AutomaticFeats.Concat(chosen), HeritageId, Subclasses.Values, traits, FeatRules.ClassTraitFor(ClassId)) { SaintId = SaintId, SpellTradition = Tradition, SpontaneousCaster = Class?.Spellcasting?.Type == CastingType.Spontaneous };
        }

        // ---------- spells ----------

        /// <summary>The spell tradition (class's, or the subclass's for sorcerers), or null for non-casters.</summary>
        public string Tradition => Class?.Spellcasting == null ? null : Class.Spellcasting.Tradition ?? ChosenVariant?.Tradition ?? SubclassData.Select(s => s.Tradition).FirstOrDefault(t => t != null);

        /// <summary>Spontaneous casters pick a repertoire at creation; prepared casters choose spells each day instead.</summary>
        public bool ChoosesSpells => Class?.Spellcasting?.Type == CastingType.Spontaneous || Class?.Spellcasting?.SpellbookStart != null;

        /// <summary>Wizards: the rank 1 curriculum spells picked for the spellbook (kept apart so they don't use up the free picks).</summary>
        public List<string> CurriculumSpells { get; } = new List<string>();

        /// <summary>Rank 1 spells from the chosen school's curriculum.</summary>
        public IEnumerable<SpellData> CurriculumOptions => EngineSupport.Offered(
            SubclassData.SelectMany(s => s.Curriculum).Where(c => c.Rank == 1).SelectMany(c => c.Spells)
                .Distinct().Select(id => _registry.TryGet<SpellData>(id, out var s) ? s : null).Where(s => s != null),
            HideUnsupportedSpells).OrderBy(s => s.Name);

        /// <summary>Z-3 (R5-17): leave out spells marked needsEngineSupport, as feats are (they couldn't be cast in play).</summary>
        public bool HideUnsupportedSpells { get; set; } = true;

        public int CurriculumToChoose => Math.Min(Class?.Spellcasting?.SpellbookStart?.CurriculumSpells ?? 0, CurriculumOptions.Count());

        public IEnumerable<SpellData> SpellOptions(bool cantrips) => Tradition == null
            ? Enumerable.Empty<SpellData>()
            : EngineSupport.Offered(
                _registry.OfType<SpellData>().Where(s => !s.IsFocus && s.Traditions.Contains(Tradition) && (cantrips ? s.IsCantrip : s.Rank == 1)),
                HideUnsupportedSpells).OrderBy(s => s.Name);

        /// <summary>How many spells to pick (the repertoire), capped by what the spell data has so far.</summary>
        public int SpellsToChoose(bool cantrips)
        {
            var start = Class?.Spellcasting?.SpellbookStart;
            if (start != null)
            {
                return Math.Min(cantrips ? start.Cantrips : start.Spells, SpellOptions(cantrips).Count());
            }

            var row = Class?.Spellcasting?.Repertoire.FirstOrDefault(r => r.Level == 1);
            if (!ChoosesSpells || row == null)
            {
                return 0;
            }

            var wanted = cantrips ? row.Cantrips : row.Ranks.FirstOrDefault();
            return Math.Min(wanted, SpellOptions(cantrips).Count());
        }

        // ---------- validation ----------

        public IEnumerable<CreationStep> Steps => Enum.GetValues(typeof(CreationStep)).Cast<CreationStep>();

        public bool IsValid(CreationStep step) => !Problems(step).Any();

        /// <summary>Everything wrong with a step's choices, in words (empty when the step is done).</summary>
        public IEnumerable<string> Problems(CreationStep step)
        {
            switch (step)
            {
                case CreationStep.Ancestry:
                    return AncestryId == null ? new[] { "Choose an ancestry." } : Array.Empty<string>();
                case CreationStep.Heritage:
                    return HeritageProblems();
                case CreationStep.Background:
                    return BackgroundId == null ? new[] { "Choose a background." } : Array.Empty<string>();
                case CreationStep.Class:
                    return ClassProblems();
                case CreationStep.Boosts:
                    return BoostProblems();
                case CreationStep.Skills:
                    return SkillProblems().Concat(SubclassSkillProblems());
                case CreationStep.Languages:
                    return LanguageProblems();
                case CreationStep.Kit:
                    return Array.Empty<string>();
                case CreationStep.Voice:
                    return string.IsNullOrEmpty(Voice) ? new[] { "Choose a voice." } : Array.Empty<string>();
                case CreationStep.Feats:
                    return FeatProblems();
                case CreationStep.Spells:
                    return SpellProblems();
                case CreationStep.Appearance:
                    return Appearance.Body == null || Appearance.Head == null ? new[] { "Choose a body and a head." } : Array.Empty<string>();
                case CreationStep.Portrait:
                    return string.IsNullOrEmpty(Portrait) ? new[] { "Choose a portrait." } : Array.Empty<string>();
                case CreationStep.Name:
                    return NameProblems();
                case CreationStep.Review:
                    return Steps.Where(s => s != CreationStep.Review).SelectMany(Problems).ToList();
                default:
                    return Array.Empty<string>();
            }
        }

        private IEnumerable<string> HeritageProblems()
        {
            if (HeritageId == null || !HeritageOptions.Any(h => h.Id == HeritageId))
            {
                yield return "Choose a heritage.";
                yield break;
            }

            if (Heritage.TrainsChosenSkill && HeritageSkill == null)
            {
                yield return $"{Heritage.Name}: choose the skill it trains.";
            }
        }

        private IEnumerable<string> ClassProblems()
        {
            if (Class == null)
            {
                yield return "Choose a class.";
                yield break;
            }

            foreach (var choice in SubclassChoices)
            {
                if (!Subclasses.TryGetValue(choice.Key, out var id) || id == null)
                {
                    yield return $"Choose {Crpg.Game.Text.Sentences.WithArticle(choice.Name.ToLowerInvariant())}.";
                }
            }

            if (IsCleric && SaintId == null)
            {
                yield return "Choose a saint.";
            }

            foreach (var problem in VariantProblems())
            {
                yield return problem;
            }
        }

        private IEnumerable<string> BoostProblems()
        {
            if (Ancestry == null || Background == null || Class == null)
            {
                yield return "Choose an ancestry, background and class first.";
                yield break;
            }

            var ancestryBoosts = AncestryFixedBoosts.Concat(AncestryFreeBoosts).ToList();
            if (AncestryFreeBoosts.Count != AncestryFreeBoostCount)
            {
                yield return $"Assign {AncestryFreeBoostCount} free ancestry boost(s).";
            }
            else if (ancestryBoosts.Distinct().Count() != ancestryBoosts.Count)
            {
                yield return "Ancestry boosts must go to different attributes.";
            }

            if (!BackgroundBoost.HasValue || !Background.AttributeBoostOptions.Contains(BackgroundBoost.Value))
            {
                yield return $"Choose the background boost ({string.Join(" or ", Background.AttributeBoostOptions)}).";
            }

            if (Background.FreeAttributeBoost && !BackgroundFreeBoost.HasValue)
            {
                yield return "Choose the background's free boost.";
            }
            else if (BackgroundFreeBoost.HasValue && BackgroundFreeBoost == BackgroundBoost)
            {
                yield return "The background's two boosts must go to different attributes.";
            }

            if (!KeyAttribute.HasValue || !KeyAttributeOptions.Contains(KeyAttribute.Value))
            {
                yield return "Choose the class's key attribute.";
            }

            if (FreeBoosts.Count != FreeBoostCount || FreeBoosts.Distinct().Count() != FreeBoostCount)
            {
                yield return "Assign four free boosts to four different attributes.";
            }

            foreach (var problem in VoluntaryFlawProblems())
            {
                yield return problem;
            }

            var attributes = Attributes();
            foreach (CoreAttribute attribute in Enum.GetValues(typeof(CoreAttribute)))
            {
                if (attributes[attribute] > MaxStartingModifier)
                {
                    yield return $"{AttributeSet.Name(attribute)} would be +{attributes[attribute]}; no attribute can start above +{MaxStartingModifier}.";
                }
            }
        }

        private IEnumerable<string> SkillProblems()
        {
            if (Class == null)
            {
                yield return "Choose a class first.";
                yield break;
            }

            if (Class.SkillTraining.TrainedOneOf.Count > 0 && !Class.SkillTraining.TrainedOneOf.Contains(ClassOneOfSkill))
            {
                yield return $"Choose {string.Join(" or ", Class.SkillTraining.TrainedOneOf)} for your class.";
            }

            if (Background != null && Background.TrainedOneOf.Count > 0 && !Background.TrainedOneOf.Contains(BackgroundOneOfSkill))
            {
                yield return $"Choose {string.Join(" or ", Background.TrainedOneOf)} for your background.";
            }

            var options = new HashSet<string>(FreeSkillOptions);
            if (FreeSkills.Any(s => !options.Contains(s)) || FreeSkills.Distinct().Count() != FreeSkills.Count)
            {
                yield return "Each free skill must be a different skill you aren't already trained in.";
            }

            var count = FreeSkillCount;
            if (FreeSkills.Count != count)
            {
                yield return $"Choose {count} skill(s) ({FreeSkills.Count} chosen).";
            }
        }

        private IEnumerable<string> FeatProblems()
        {
            var slots = FeatSlots;
            if (Class == null || Ancestry == null)
            {
                yield return "Choose an ancestry and class first.";
                yield break;
            }

            var automatic = new HashSet<string>(AutomaticFeats);
            for (var i = 0; i < slots.Count; i++)
            {
                var id = FeatAt(i);
                if (id == null)
                {
                    yield return $"Choose {Crpg.Game.Text.Sentences.WithArticle(slots[i].Type + " feat")}.";
                    continue;
                }

                var feat = _registry.Get<FeatData>(id);
                var context = Context(exceptSlot: i);
                if (context == null)
                {
                    continue;
                }

                if (!FeatRules.FitsSlot(feat, slots[i].Type, context))
                {
                    yield return $"{feat.Name} doesn't fit a {slots[i].Type} feat slot.";
                }

                foreach (var unmet in FeatRules.UnmetPrerequisites(feat, context))
                {
                    yield return $"{feat.Name} needs {unmet}.";
                }

                if (!feat.Repeatable && (automatic.Contains(id) || Feats.Where((f, j) => j != i).Contains(id)))
                {
                    yield return $"{feat.Name} is already taken.";
                }

                foreach (var problem in FeatPicks.Problems(i, feat, context))
                {
                    yield return problem;
                }
            }

            var all = Context(exceptSlot: -1);
            foreach (var (feat, _, _) in all == null ? Enumerable.Empty<(FeatData, IReadOnlyList<string>, int)>() : AutomaticChoices())
            {
                foreach (var problem in FeatChoiceRules.Problems(feat, PicksForAutomatic(feat.Id), all, _registry))
                {
                    yield return problem;
                }
            }
        }

        private IEnumerable<string> SpellProblems()
        {
            foreach (var cantrips in new[] { true, false })
            {
                var options = new HashSet<string>(SpellOptions(cantrips).Select(s => s.Id));
                var chosen = Spells.Count(options.Contains);
                var wanted = SpellsToChoose(cantrips);
                if (chosen != wanted)
                {
                    yield return $"Choose {wanted} {(cantrips ? "cantrip(s)" : "1st-rank spell(s)")} ({chosen} chosen).";
                }
            }

            var curriculum = new HashSet<string>(CurriculumOptions.Select(s => s.Id));
            var fromCurriculum = CurriculumSpells.Count(curriculum.Contains);
            if (fromCurriculum != CurriculumToChoose)
            {
                yield return $"Choose {CurriculumToChoose} curriculum spell(s) ({fromCurriculum} chosen).";
            }

            if (Spells.Distinct().Count() != Spells.Count || CurriculumSpells.Distinct().Count() != CurriculumSpells.Count || CurriculumSpells.Any(Spells.Contains))
            {
                yield return "Each spell can be chosen once.";
            }
        }

        // ---------- results ----------

        /// <summary>
        /// The character as chosen so far, or null until ancestry, heritage, background, class and its subclass picks
        /// are made. Unassigned boosts just don't count yet.
        /// </summary>
        public BuiltCharacter Preview(bool includeFeats = true)
        {
            if (Ancestry == null || HeritageId == null || Background == null || Class == null || SubclassChoices.Any(c => !Subclasses.ContainsKey(c.Key)))
            {
                return null;
            }

            var build = ToBuild("build.preview", includeFeats);
            build.Boosts.Key = KeyAttribute ?? KeyAttributeOptions.First();
            return CharacterFactory.Create(build, _registry, Attributes());
        }

        /// <summary>The finished choices as build data (give it a new ID; the player's character uses "build.player").</summary>
        public BuildData ToBuild(string id, bool includeFeats = true)
        {
            var subclassIds = SubclassChoices.Select(c => Subclasses.TryGetValue(c.Key, out var s) ? s : null).Where(s => s != null).ToList();
            return new BuildData
            {
                Id = id,
                SchemaVersion = 1,
                Pack = "player",
                Name = string.IsNullOrWhiteSpace(Name) ? "Unnamed" : Name.Trim(),
                Description = "",
                AncestryId = AncestryId,
                HeritageId = HeritageId,
                BackgroundId = BackgroundId,
                ClassId = ClassId,
                SubclassIds = subclassIds,
                SaintId = IsCleric ? SaintId : null,
                HeritageSkill = Heritage != null && Heritage.TrainsChosenSkill ? HeritageSkill : null,
                Boosts = new BuildBoostsData
                {
                    Ancestry = AncestryFreeBoosts.ToList(),
                    AncestryTwoFree = AncestryTwoFree,
                    Background = BackgroundBoost ?? CoreAttribute.Strength,
                    BackgroundFree = BackgroundFreeBoost,
                    Key = KeyAttribute ?? CoreAttribute.Strength,
                    Free = FreeBoosts.ToList(),
                    VoluntaryFlaws = VoluntaryFlaws.Distinct().ToList(),
                },
                TrainedSkills = new[] { ClassOneOfSkill, BackgroundOneOfSkill }.Where(s => s != null).Concat(SubclassSkillPicks()).Concat(FreeSkills).Distinct().ToList(),
                SubclassVariant = ChosenVariant?.Name,
                Languages = Languages.Distinct().ToList(),
                Pronouns = string.IsNullOrWhiteSpace(Pronouns) ? null : Pronouns.Trim(),
                Age = Age,
                Voice = Voice,
                Feats = includeFeats ? Feats.Where(f => f != null).ToList() : new List<string>(),
                FeatChoices = includeFeats
                    ? FeatPicks.ToChoices(Feats).Concat(AutomaticFeats.Distinct().Where(id => AutomaticPicks.TryGetValue(id, out var p) && p.Count > 0).Select(id => new BuildFeatChoiceData { Feat = id, Values = AutomaticPicks[id].ToList() })).ToList()
                    : new List<BuildFeatChoiceData>(),
                Spells = Spells.Concat(CurriculumSpells.Where(id => CurriculumOptions.Any(s => s.Id == id))).ToList(),
                Appearance = Appearance,
                Portrait = Portrait,
                Weapons = KitWeapons(),
                Armor = SubclassData.Select(s => s.StartingArmor).FirstOrDefault(id => Exists<ArmorData>(id)) ?? Kit?.Armor,
                Shield = SubclassData.Select(s => s.StartingShield).FirstOrDefault(id => Exists<ShieldData>(id)) ?? Kit?.Shield,
                Gear = Kit?.Gear?.ToList() ?? new List<string>(),
            };
        }

        /// <summary>
        /// Z-3 (D12): the kit's weapons. Where the class says so (a cleric), the saint's favored weapon takes the place
        /// of the kit's first weapon, if that weapon is in the item data; otherwise the kit's own weapon stays.
        /// </summary>
        private List<string> KitWeapons()
        {
            var weapons = Kit?.Weapons?.ToList() ?? new List<string>();
            var favored = Class != null && Class.StartingKitUsesFavoredWeapon ? Saint?.FavoredWeapon : null;
            if (!Exists<WeaponData>(favored))
            {
                return weapons;
            }

            weapons.Remove(favored);
            if (weapons.Count > 0)
            {
                weapons[0] = favored;
            }
            else
            {
                weapons.Add(favored);
            }

            return weapons;
        }

        private bool Exists<T>(string id) where T : ContentItem => !string.IsNullOrEmpty(id) && _registry.TryGet<T>(id, out _);

        /// <summary>P-1 (playtest fix 4): the build whose kit this class starts with, or null.</summary>
        private BuildData Kit =>
            Class != null && !string.IsNullOrEmpty(Class.StartingKit) && _registry.TryGet<BuildData>(Class.StartingKit, out var kit) ? kit : null;

        /// <summary>
        /// A draft holding a level-1 build's choices, so ready-made builds (quick start) can be checked with the same
        /// rules, or used as the starting point of a respec.
        /// </summary>
        public static CharacterDraft FromBuild(BuildData build, ContentRegistry registry)
        {
            var draft = new CharacterDraft(registry);
            draft.SetAncestry(build.AncestryId);
            draft.HeritageId = build.HeritageId;
            draft.HeritageSkill = build.HeritageSkill;
            draft.SetBackground(build.BackgroundId);
            draft.SetClass(build.ClassId);
            foreach (var id in build.SubclassIds)
            {
                draft.Subclasses[registry.Get<SubclassData>(id).Choice] = id;
            }

            draft.SaintId = build.SaintId;
            draft.SubclassVariant = build.SubclassVariant;
            draft.VoluntaryFlaws.AddRange(build.Boosts.VoluntaryFlaws ?? new List<CoreAttribute>());
            draft.Languages.AddRange(build.Languages ?? new List<string>());
            draft.Pronouns = build.Pronouns;
            draft.Age = build.Age;
            draft.Voice = build.Voice ?? draft.Voice;
            draft.AncestryTwoFree = build.Boosts.AncestryTwoFree;
            draft.AncestryFreeBoosts.AddRange(build.Boosts.Ancestry);
            draft.BackgroundBoost = build.Boosts.Background;
            draft.BackgroundFreeBoost = build.Boosts.BackgroundFree;
            draft.KeyAttribute = build.Boosts.Key;
            draft.FreeBoosts.AddRange(build.Boosts.Free);

            var skills = build.TrainedSkills.ToList();
            draft.ClassOneOfSkill = skills.FirstOrDefault(draft.Class.SkillTraining.TrainedOneOf.Contains);
            skills.Remove(draft.ClassOneOfSkill);
            draft.BackgroundOneOfSkill = skills.FirstOrDefault(draft.Background.TrainedOneOf.Contains);
            skills.Remove(draft.BackgroundOneOfSkill);
            foreach (var subclass in draft.SubclassOneOfChoices)
            {
                var pick = skills.FirstOrDefault(subclass.TrainedOneOf.Contains);
                if (pick != null)
                {
                    draft.SubclassOneOfSkills[subclass.Id] = pick;
                    skills.Remove(pick);
                }
            }

            skills.RemoveAll(s => s == draft.ChosenVariant?.TrainedSkill);
            draft.FreeSkills.AddRange(skills);

            // Feats go to the first open slot they fit, in the build's order.
            var slots = draft.FeatSlots;
            var context = draft.Context(exceptSlot: -1);
            foreach (var id in build.Feats)
            {
                var feat = registry.Get<FeatData>(id);
                for (var i = 0; i < slots.Count; i++)
                {
                    if (draft.FeatAt(i) == null && context != null && FeatRules.FitsSlot(feat, slots[i].Type, context))
                    {
                        draft.SetFeat(i, id);
                        break;
                    }
                }
            }

            draft.FeatPicks.Load(draft.Feats, build.FeatChoices);
            foreach (var id in draft.AutomaticFeats.Distinct())
            {
                var pick = build.FeatChoices.FirstOrDefault(c => c.Feat == id && !draft.Feats.Contains(id));
                if (pick != null)
                {
                    draft.PicksForAutomatic(id).AddRange(pick.Values);
                }
            }

            // The first curriculum spells in the spellbook count as the curriculum picks; the rest are free picks.
            var curriculumIds = new HashSet<string>(draft.CurriculumOptions.Select(s => s.Id));
            foreach (var id in build.Spells)
            {
                if (curriculumIds.Contains(id) && draft.CurriculumSpells.Count < draft.CurriculumToChoose)
                {
                    draft.CurriculumSpells.Add(id);
                }
                else
                {
                    draft.Spells.Add(id);
                }
            }
            if (build.Appearance != null)
            {
                draft.Appearance.Body = build.Appearance.Body;
                draft.Appearance.Head = build.Appearance.Head;
                draft.Appearance.Hair = build.Appearance.Hair;
                draft.Appearance.SkinColor = build.Appearance.SkinColor;
                draft.Appearance.HairColor = build.Appearance.HairColor;
                draft.Appearance.EyeColor = build.Appearance.EyeColor;
                draft.Appearance.ClothingColor = build.Appearance.ClothingColor;
                draft.Appearance.ClothingTint = build.Appearance.ClothingTint;
                draft.Appearance.Look = build.Appearance.Look?.Clone();
            }

            // A build with no portrait has been shown with the silhouette so far; a respec doesn't change its face.
            draft.Portrait = build.Portrait ?? CreationCatalog.UnchosenPortrait;
            draft.Name = build.Name;
            return draft;
        }

        private static CoreAttribute ParseAttribute(string name)
        {
            Known.TryParseAttribute(name, out var attribute);
            return attribute;
        }
    }
}
