using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    public sealed class SpellData : ContentItem
    {
        /// <summary>Spell rank 1–10; 0 for a cantrip.</summary>
        [JsonProperty(Required = Required.Always)]
        public int Rank { get; set; }

        /// <summary>Traditions that can cast it: arcane, divine, occult, primal. Empty for focus spells.</summary>
        public List<string> Traditions { get; set; } = new List<string>();

        /// <summary>Focus spell (cast with Focus Points, granted by a class feature or feat).</summary>
        public bool IsFocus { get; set; }

        /// <summary>common, uncommon or rare.</summary>
        public string Rarity { get; set; } = "common";

        /// <summary>Action counts it can be cast with, e.g. [1, 2, 3] for a spell with variable actions. Empty when <see cref="CastTime"/> is set.</summary>
        public List<int> CastActions { get; set; } = new List<int>();

        /// <summary>For spells not cast with 1–3 actions: "reaction", "free", or a time such as "10 minutes".</summary>
        public string CastTime { get; set; }

        /// <summary>Casting time in minutes for spells that take minutes or hours.</summary>
        public int? CastMinutes { get; set; }

        /// <summary>For reactions (and some free actions): what lets you cast it.</summary>
        public string Trigger { get; set; }

        public string Requirements { get; set; }

        /// <summary>A material cost, as text.</summary>
        public string Cost { get; set; }

        /// <summary>Range as written ("30 feet", "touch", "planetary"...).</summary>
        public string Range { get; set; }

        /// <summary>Range in feet when it has one (touch is 0); null for self, varies, planetary and the like.</summary>
        public int? RangeFeet { get; set; }

        public SpellAreaData Area { get; set; }

        public string Targets { get; set; }

        /// <summary>Save or defense: "basic reflex", "will", "ac"... A few spells have a compound form with "see text".</summary>
        public string Defense { get; set; }

        public string Duration { get; set; }

        /// <summary>Duration in seconds when it's a fixed time (a round is 6); null otherwise.</summary>
        public int? DurationSeconds { get; set; }

        /// <summary>The caster can Sustain it.</summary>
        public bool Sustained { get; set; }

        public List<HeightenData> Heightened { get; set; } = new List<HeightenData>();

        /// <summary>True until the engine can cast it with all its effects.</summary>
        public bool NeedsEngineSupport { get; set; }

        /// <summary>
        /// For the status doc: what the engine leaves out of a working spell, why a flagged one isn't built, or what a
        /// narrative one does outside combat. Plain words for the owner; not shown in game.
        /// </summary>
        public string EngineNotes { get; set; }

        /// <summary>What the engine does when the spell is cast; null while the spell still needs engine support.</summary>
        public SpellEffectData Effect { get; set; }

        public bool IsCantrip => Rank == 0;

        public static readonly IReadOnlyCollection<string> Saves = new[] { "fortitude", "reflex", "will" };

        public static bool IsKnownDefense(string defense)
        {
            if (defense == "ac")
            {
                return true;
            }

            var save = defense.StartsWith("basic ") ? defense.Substring(6) : defense;
            return Saves.Contains(save) || defense.Contains("see text") || defense.Contains(" and ") || defense.Contains(" or ");
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var id in Effect?.ConditionIds() ?? Enumerable.Empty<string>())
            {
                yield return new ContentReference("effect.outcomes", id, typeof(ConditionData));
            }

            if (Effect?.Affliction != null)
            {
                yield return new ContentReference("effect.affliction", Effect.Affliction, typeof(AfflictionData));
            }
        }

        public override IEnumerable<string> CheckFields()
        {
            if (Rank < 0 || Rank > 10)
            {
                yield return "rank must be 0 (cantrip) to 10";
            }

            if (CastActions.Count == 0 && string.IsNullOrEmpty(CastTime))
            {
                yield return "needs castActions or a castTime";
            }

            foreach (var m in Checks.Each(CastActions, a => a >= 1 && a <= 3, a => $"castActions: {a} must be 1 to 3"))
            {
                yield return m;
            }

            foreach (var m in Checks.Each(Traditions, Known.Traditions.Contains, t => $"traditions: unknown tradition \"{t}\""))
            {
                yield return m;
            }

            if (!IsFocus && Traditions.Count == 0)
            {
                yield return "a spell that isn't a focus spell needs at least one tradition";
            }

            if (Rarity != "common" && Rarity != "uncommon" && Rarity != "rare")
            {
                yield return $"unknown rarity \"{Rarity}\"";
            }

            if (Defense != null && !IsKnownDefense(Defense))
            {
                yield return $"unknown defense \"{Defense}\"";
            }

            foreach (var m in Area?.Check() ?? Enumerable.Empty<string>())
            {
                yield return "area: " + m;
            }

            foreach (var m in Checks.Each(Heightened, h => h.IsValidStep, h => $"heightened: step \"{h.Step}\" must be +1 to +4 or a rank 1–10"))
            {
                yield return m;
            }
            foreach (var m in Effect?.Check(this) ?? Enumerable.Empty<string>())
            {
                yield return m;
            }

            if (Effect != null && NeedsEngineSupport)
            {
                yield return "a spell with an effect shouldn't also need engine support";
            }
        }
    }

    public sealed class SpellAreaData
    {
        public static readonly IReadOnlyCollection<string> Shapes = new[] { "burst", "cone", "line", "emanation", "other" };

        /// <summary>burst, cone, line or emanation; "other" for walls, squares and the like (see <see cref="Text"/>).</summary>
        [JsonProperty(Required = Required.Always)]
        public string Shape { get; set; }

        public int SizeFeet { get; set; }

        /// <summary>The area as written, for "other" shapes.</summary>
        public string Text { get; set; }

        public IEnumerable<string> Check()
        {
            if (!Shapes.Contains(Shape))
            {
                yield return $"unknown shape \"{Shape}\"";
            }
            else if (Shape != "other" && SizeFeet <= 0)
            {
                yield return "sizeFeet must be positive";
            }
            else if (Shape == "other" && string.IsNullOrEmpty(Text))
            {
                yield return "an \"other\" area needs text";
            }
        }
    }

    public sealed class HeightenData
    {
        /// <summary>"+1" (or +2...) for every rank(s) above the base, or a specific rank such as "3".</summary>
        [JsonProperty(Required = Required.Always)]
        public string Step { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Description { get; set; }

        [JsonIgnore]
        public bool IsValidStep => (Step.StartsWith("+") && int.TryParse(Step.Substring(1), out var n) && n >= 1 && n <= 4)
            || (int.TryParse(Step, out var rank) && rank >= 1 && rank <= 10);
    }

    /// <summary>A cleric domain: a theme a saint grants, with its initial and advanced domain (focus) spells.</summary>
    public sealed class DomainData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public string DomainSpell { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string AdvancedDomainSpell { get; set; }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            yield return new ContentReference("domainSpell", DomainSpell, typeof(SpellData));
            yield return new ContentReference("advancedDomainSpell", AdvancedDomainSpell, typeof(SpellData));
        }
    }

    /// <summary>A spell granted at a rank (a saint's cleric spells, a bloodline's sorcerous gifts).</summary>
    public sealed class RankedSpellData
    {
        [JsonProperty(Required = Required.Always)]
        public int Rank { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Spell { get; set; }
    }

    /// <summary>Spells listed at one rank (a wizard school's curriculum).</summary>
    public sealed class RankSpellsData
    {
        [JsonProperty(Required = Required.Always)]
        public int Rank { get; set; }

        public List<string> Spells { get; set; } = new List<string>();
    }
}
