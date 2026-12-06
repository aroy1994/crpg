using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Afflictions;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// A poison, disease or curse with stages (Player Core, Afflictions). Items, creature Strikes, traps and spells point
    /// at one by ID, and saves store a case by that ID.
    /// </summary>
    public sealed class AfflictionData : ContentItem
    {
        public static readonly IReadOnlyCollection<string> Kinds = new[] { "poison", "disease", "curse" };

        public static readonly IReadOnlyCollection<string> Saves = new[] { "fortitude", "reflex", "will" };

        /// <summary>poison, disease or curse.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Kind { get; set; }

        public int Level { get; set; }

        /// <summary>fortitude, reflex or will.</summary>
        public string Save { get; set; } = "fortitude";

        /// <summary>The save DC. 0 for afflictions only spells cause: those use the caster's spell DC.</summary>
        public int Dc { get; set; }

        /// <summary>Time before stage 1 takes hold after a failed initial save, like "10 minutes" (optional).</summary>
        public string Onset { get; set; }

        /// <summary>The longest it can last, like "6 rounds" (optional: otherwise only saves end it).</summary>
        public string MaximumDuration { get; set; }

        public bool Virulent { get; set; }

        [JsonProperty(Required = Required.Always)]
        public List<AfflictionStageData> Stages { get; set; } = new List<AfflictionStageData>();

        public override IEnumerable<string> CheckFields()
        {
            if (!Kinds.Contains(Kind))
            {
                yield return $"kind \"{Kind}\" must be poison, disease or curse";
            }

            if (!Saves.Contains(Save))
            {
                yield return $"save \"{Save}\" must be fortitude, reflex or will";
            }

            if (Dc < 0)
            {
                yield return "dc can't be below 0 (0 means the caster's spell DC)";
            }

            if (Onset != null && !GameTime.TryParse(Onset, out _))
            {
                yield return $"onset \"{Onset}\" is not a length of time like \"10 minutes\"";
            }

            if (MaximumDuration != null && !GameTime.TryParse(MaximumDuration, out _))
            {
                yield return $"maximumDuration \"{MaximumDuration}\" is not a length of time like \"6 rounds\"";
            }

            if (Stages.Count == 0)
            {
                yield return "an affliction needs at least one stage";
            }

            for (var i = 0; i < Stages.Count; i++)
            {
                var stage = Stages[i];
                if (!GameTime.TryParse(stage.Interval, out _) && !stage.Dead)
                {
                    yield return $"stage {i + 1}: interval \"{stage.Interval}\" is not a length of time like \"1 round\"";
                }

                if (stage.Damage != null && !Known.IsDice(stage.Damage))
                {
                    yield return $"stage {i + 1}: damage \"{stage.Damage}\" is not a dice expression";
                }

                if (stage.Damage != null && !Known.IsDamageType(stage.DamageType ?? "poison"))
                {
                    yield return $"stage {i + 1}: unknown damageType \"{stage.DamageType}\"";
                }
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var reference in base.References())
            {
                yield return reference;
            }

            foreach (var condition in Stages.SelectMany(s => s.Conditions))
            {
                yield return new ContentReference("stages.conditions", condition.Id, typeof(ConditionData));
            }
        }

        private static readonly ConcurrentDictionary<AfflictionData, AfflictionDefinition> Built = new ConcurrentDictionary<AfflictionData, AfflictionDefinition>();

        /// <summary>The rules engine's version (built once per data item).</summary>
        public AfflictionDefinition ToDefinition()
        {
            return Built.GetOrAdd(this, data => new AfflictionDefinition(
                data.Id,
                data.Name,
                (AfflictionKind)Enum.Parse(typeof(AfflictionKind), data.Kind, ignoreCase: true),
                data.Level,
                data.Save,
                data.Dc,
                data.Stages.Select(s => new AfflictionStage(
                    s.Dead ? GameTime.Parse("1 round") : GameTime.Parse(s.Interval),
                    s.Damage != null ? Rules.Dice.DiceExpression.Parse(s.Damage) : null,
                    s.DamageType,
                    s.Conditions.Select(c => new StageCondition(c.Id, c.Value)),
                    s.Dead)),
                data.Onset != null ? GameTime.Parse(data.Onset) : (GameTime?)null,
                data.MaximumDuration != null ? GameTime.Parse(data.MaximumDuration) : (GameTime?)null,
                data.Virulent));
        }
    }

    public sealed class AfflictionStageData
    {
        /// <summary>How long the stage lasts before the next save, like "1 round" or "1d4 hours".</summary>
        public string Interval { get; set; }

        /// <summary>Damage on reaching the stage, like "1d6" (optional).</summary>
        public string Damage { get; set; }

        /// <summary>Defaults to poison.</summary>
        public string DamageType { get; set; }

        public List<AfflictionConditionData> Conditions { get; set; } = new List<AfflictionConditionData>();

        /// <summary>Reaching this stage kills.</summary>
        public bool Dead { get; set; }
    }

    public sealed class AfflictionConditionData
    {
        [JsonProperty(Required = Required.Always)]
        public string Id { get; set; }

        /// <summary>The value for valued conditions (clumsy 1); leave out for others.</summary>
        public int Value { get; set; }
    }
}
