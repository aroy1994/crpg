using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Characters
{
    /// <summary>
    /// HH-12 (owner, 2026-12-18): the creation choices added so every Player Core choice is offered: subclass versions
    /// (a draconic bloodline's dragon), a subclass's "trained in one of" skill, subclasses that need another subclass
    /// (an inventor's modifications), voluntary flaws, languages, the kit and starting money, voice, pronouns and age.
    /// All of it reads the content data; nothing here names a class.
    /// </summary>
    public sealed partial class CharacterDraft
    {
        /// <summary>Starting money of a 1st-level character (Player Core, step 8: 15 gp), given on top of the class kit.</summary>
        public const int StartingGold = 15;

        // ---------- subclasses ----------

        /// <summary>The name of the chosen subclass's version (<see cref="SubclassVariantData.Name"/>), or null.</summary>
        public string SubclassVariant { get; set; }

        /// <summary>The skill picked for each chosen subclass that trains "one of" a list, by subclass ID.</summary>
        public Dictionary<string, string> SubclassOneOfSkills { get; } = new Dictionary<string, string>();

        /// <summary>
        /// Picks a subclass for a choice, dropping what depended on the old one: its version, its skill pick and any
        /// subclass that needed it (an armor modification once the innovation changes).
        /// </summary>
        public void SetSubclass(string choiceKey, string subclassId)
        {
            Subclasses.TryGetValue(choiceKey, out var old);
            if (old == subclassId)
            {
                return;
            }

            Subclasses[choiceKey] = subclassId;
            if (old != null)
            {
                SubclassOneOfSkills.Remove(old);
                foreach (var key in Subclasses.Where(p => p.Value != null && _registry.TryGet<SubclassData>(p.Value, out var s) && s.RequiresSubclass == old).Select(p => p.Key).ToList())
                {
                    Subclasses.Remove(key);
                }
            }

            if (VariantSubclass == null || VariantSubclass.Variants.All(v => v.Name != SubclassVariant))
            {
                SubclassVariant = null;
            }
        }

        /// <summary>True when a subclass's required subclass (if any) is among the picks.</summary>
        private bool MeetsRequirement(SubclassData subclass) =>
            subclass.RequiresSubclass == null || Subclasses.Values.Contains(subclass.RequiresSubclass);

        /// <summary>The chosen subclass that comes in versions (a draconic bloodline), or null.</summary>
        public SubclassData VariantSubclass => SubclassData.FirstOrDefault(s => s.Variants.Count > 0);

        public IReadOnlyList<SubclassVariantData> VariantOptions => VariantSubclass?.Variants ?? new List<SubclassVariantData>();

        public SubclassVariantData ChosenVariant => VariantOptions.FirstOrDefault(v => v.Name == SubclassVariant);

        /// <summary>
        /// Chosen subclasses that train one skill from a list. A version that names the skill (a draconic bloodline's
        /// dragon decides it) settles the pick, so that subclass isn't listed.
        /// </summary>
        public IEnumerable<SubclassData> SubclassOneOfChoices => SubclassData
            .Where(s => s.TrainedOneOf.Count > 0 && !(s == VariantSubclass && ChosenVariant?.TrainedSkill != null && s.TrainedOneOf.Contains(ChosenVariant.TrainedSkill)));

        /// <summary>Skills that come from subclass picks: the version's skill and each "one of" pick.</summary>
        private IEnumerable<string> SubclassSkillPicks()
        {
            if (ChosenVariant?.TrainedSkill != null)
            {
                yield return ChosenVariant.TrainedSkill;
            }

            foreach (var subclass in SubclassOneOfChoices)
            {
                if (SubclassOneOfSkills.TryGetValue(subclass.Id, out var skill) && skill != null)
                {
                    yield return skill;
                }
            }
        }

        private IEnumerable<string> VariantProblems()
        {
            var subclass = VariantSubclass;
            if (subclass != null && ChosenVariant == null)
            {
                yield return $"{subclass.Name}: choose one ({string.Join(", ", subclass.Variants.Select(v => v.Name))}).";
            }

            foreach (var picked in SubclassData.Where(s => !MeetsRequirement(s)))
            {
                yield return $"{picked.Name} needs {SubclassName(picked.RequiresSubclass)}.";
            }
        }

        private IEnumerable<string> SubclassSkillProblems()
        {
            foreach (var subclass in SubclassOneOfChoices)
            {
                if (!SubclassOneOfSkills.TryGetValue(subclass.Id, out var skill) || !subclass.TrainedOneOf.Contains(skill))
                {
                    yield return $"Choose {string.Join(" or ", subclass.TrainedOneOf)} for {subclass.Name}.";
                }
            }
        }

        // ---------- voluntary flaws ----------

        /// <summary>Player Core's optional voluntary flaws (see <see cref="BuildBoostsData.VoluntaryFlaws"/>).</summary>
        public List<CoreAttribute> VoluntaryFlaws { get; } = new List<CoreAttribute>();

        /// <summary>Attributes a voluntary flaw can go on: any the ancestry doesn't already flaw.</summary>
        public IEnumerable<CoreAttribute> VoluntaryFlawOptions => Enum.GetValues(typeof(CoreAttribute)).Cast<CoreAttribute>().Except(AncestryFlaws);

        private IEnumerable<string> VoluntaryFlawProblems()
        {
            if (VoluntaryFlaws.Distinct().Count() != VoluntaryFlaws.Count)
            {
                yield return "Each voluntary flaw must go to a different attribute.";
            }

            foreach (var flaw in VoluntaryFlaws.Intersect(AncestryFlaws))
            {
                yield return $"{AttributeSet.Name(flaw)} already has your ancestry's flaw; a voluntary flaw can't go there too.";
            }
        }

        // ---------- languages ----------

        /// <summary>Languages picked on top of the ancestry's, by data ID.</summary>
        public List<string> Languages { get; } = new List<string>();

        /// <summary>The languages the ancestry gives.</summary>
        public IEnumerable<string> AncestryLanguages => Ancestry?.Languages ?? Enumerable.Empty<string>();

        /// <summary>How many extra languages to pick: the ancestry's own extras plus the Intelligence modifier (if positive).</summary>
        public int LanguageCount
        {
            get
            {
                if (Ancestry == null)
                {
                    return 0;
                }

                var intelligence = Ancestry.AdditionalLanguagesFromIntelligence ? Math.Max(0, Attributes()[CoreAttribute.Intelligence]) : 0;
                return Ancestry.AdditionalLanguages + intelligence;
            }
        }

        /// <summary>
        /// Every language of the setting not already spoken: the named languages in settings.languages plus any an
        /// ancestry lists. (Player Core lets the extras come from the ancestry's list or the region; Westerland's
        /// languages are all spoken in the region.)
        /// </summary>
        public IEnumerable<string> LanguageOptions
        {
            get
            {
                var known = new HashSet<string>(AncestryLanguages);
                var named = _registry.OfType<SettingsData>().Where(s => s.Languages != null).SelectMany(s => s.Languages.Languages).Where(l => l?.Id != null).Select(l => l.Id);
                return named.Concat(_registry.OfType<AncestryData>().SelectMany(a => a.Languages)).Distinct().Where(l => !known.Contains(l)).OrderBy(l => l);
            }
        }

        /// <summary>
        /// Wrong picks are problems; picks not yet made are not (a hero can learn them later, and builds from before
        /// HH-12 have none), so the step only says how many are left.
        /// </summary>
        private IEnumerable<string> LanguageProblems()
        {
            if (Ancestry == null)
            {
                yield return "Choose an ancestry first.";
                yield break;
            }

            var options = new HashSet<string>(LanguageOptions);
            if (Languages.Any(l => !options.Contains(l)) || Languages.Distinct().Count() != Languages.Count)
            {
                yield return "Each extra language must be a different language you don't already speak.";
            }

            if (Languages.Count > LanguageCount)
            {
                yield return $"You can learn {LanguageCount} extra language(s); {Languages.Count} are chosen.";
            }
        }

        // ---------- kit ----------

        /// <summary>The kit's items (weapons, armor, shield, gear) as the build will start with them.</summary>
        public IEnumerable<string> KitItems
        {
            get
            {
                var build = ToBuild("build.kit-preview", includeFeats: false);
                return build.Weapons.Concat(new[] { build.Armor, build.Shield }.Where(i => i != null)).Concat(build.Gear);
            }
        }

        // ---------- voice, pronouns, age ----------

        public string Voice { get; set; } = CreationCatalog.Voices[0].Id;

        public string Pronouns { get; set; }

        public int? Age { get; set; }

        private IEnumerable<string> NameProblems()
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                yield return "Enter a name.";
            }

            if (Age.HasValue && (Age.Value < CreationCatalog.MinAge || Age.Value > CreationCatalog.MaxAge))
            {
                yield return $"Age must be {CreationCatalog.MinAge} to {CreationCatalog.MaxAge}, or left empty.";
            }
        }

        private string SubclassName(string id) => id != null && _registry.TryGet<SubclassData>(id, out var s) ? s.Name : id;
    }
}
