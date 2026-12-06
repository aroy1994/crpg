using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Conditions;
using Crpg.Rules.Modifiers;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>A condition as JSON. Converts to the rules engine's <see cref="ConditionDefinition"/>.</summary>
    public sealed class ConditionData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public bool HasValue { get; set; }

        public List<ConditionModifierData> Modifiers { get; set; } = new List<ConditionModifierData>();

        /// <summary>Condition IDs this one brings with it.</summary>
        public List<string> Implies { get; set; } = new List<string>();

        public ConditionEnding Ending { get; set; } = ConditionEnding.Manual;

        public ConditionActionEffect ActionEffect { get; set; } = ConditionActionEffect.None;

        public bool Immobilizes { get; set; }

        public int MaxHitPointsLostPerLevelPerValue { get; set; }

        /// <summary>Feet taken off all Speeds while the condition lasts.</summary>
        public int SpeedPenalty { get; set; }

        /// <summary>Flat check DC to target another creature (dazzled 5, blinded 11).</summary>
        public int TargetingFlatCheckDc { get; set; }

        /// <summary>Flat check DC for others to target this creature (concealed 5, invisible 11).</summary>
        public int TargetedFlatCheckDc { get; set; }

        /// <summary>Flat check DC for manipulate actions (grabbed 5).</summary>
        public int ManipulateFlatCheckDc { get; set; }

        /// <summary>No attack or manipulate actions except to break free (restrained).</summary>
        public bool BlocksAttackAndManipulate { get; set; }

        /// <summary>Fleeing: every action must go to escaping the source (move actions or breaking free); no Delay or Ready.</summary>
        public bool MustFlee { get; set; }

        /// <summary>Paralyzed: only Recall Knowledge and purely mental actions.</summary>
        public bool OnlyMentalActions { get; set; }

        public ConditionDefinition ToDefinition()
        {
            return new ConditionDefinition(
                Id,
                Name,
                HasValue,
                Modifiers.Select(m => new ConditionModifier(m.Type, m.Fixed, m.PerValue, m.Targets.ToArray())),
                Implies,
                Ending,
                ActionEffect,
                Immobilizes,
                MaxHitPointsLostPerLevelPerValue,
                SpeedPenalty,
                TargetingFlatCheckDc,
                ManipulateFlatCheckDc,
                BlocksAttackAndManipulate,
                TargetedFlatCheckDc,
                MustFlee,
                OnlyMentalActions);
        }

        public override IEnumerable<string> CheckFields()
        {
            foreach (var modifier in Modifiers)
            {
                if (modifier.Fixed == 0 && modifier.PerValue == 0)
                {
                    yield return "a modifier needs a fixed or perValue amount";
                }

                if (modifier.PerValue != 0 && !HasValue)
                {
                    yield return "perValue modifiers need hasValue: true";
                }

                foreach (var m in Checks.Each(modifier.Targets, Known.IsStatTag, t => $"modifier target \"{t}\" is not a statistic tag"))
                {
                    yield return m;
                }
            }

            if (Implies.Contains(Id))
            {
                yield return "a condition can't imply itself";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var implied in Implies)
            {
                yield return new ContentReference("implies", implied, typeof(ConditionData));
            }
        }
    }

    public sealed class ConditionModifierData
    {
        [JsonProperty(Required = Required.Always)]
        public ModifierType Type { get; set; }

        public int Fixed { get; set; }

        public int PerValue { get; set; }

        /// <summary>Statistic tags affected; empty means every check and DC.</summary>
        public List<string> Targets { get; set; } = new List<string>();
    }

    public static class ConditionContent
    {
        /// <summary>Puts every loaded condition (and affliction) into the rules engine's catalogs, replacing what was there.</summary>
        public static void LoadIntoCatalog(ContentRegistry registry)
        {
            ConditionCatalog.Load(registry.OfType<ConditionData>().Select(c => c.ToDefinition()));

            // Afflictions hand out conditions, so they load with them.
            Crpg.Rules.Afflictions.AfflictionCatalog.Load(registry.OfType<AfflictionData>().Select(d => d.ToDefinition()));
        }
    }
}
