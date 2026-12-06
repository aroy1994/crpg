using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>A shield a stat-block creature carries: raised with Raise a Shield, and used by Shield Block.</summary>
    public sealed class CreatureShieldData
    {
        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        public int AcBonus { get; set; } = 2;

        public int Hardness { get; set; }

        public int HitPoints { get; set; }

        public int BreakThreshold { get; set; }
    }

    /// <summary>
    /// One spellcasting entry from a stat block ("Arcane Prepared Spells DC 20, attack +12"): the spells and how often
    /// each can be cast. Prepared and spontaneous entries are cast like innate ones here: each listed spell has its uses.
    /// </summary>
    public sealed class CreatureSpellcastingData
    {
        public const string Innate = "innate";
        public const string Prepared = "prepared";
        public const string Spontaneous = "spontaneous";
        public static readonly IReadOnlyCollection<string> Kinds = new[] { Innate, Prepared, Spontaneous };

        [JsonProperty(Required = Required.Always)]
        public string Tradition { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Kind { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int Dc { get; set; }

        /// <summary>Spell attack modifier (0 when the block lists none).</summary>
        public int Attack { get; set; }

        public List<CreatureSpellData> Spells { get; set; } = new List<CreatureSpellData>();

        public IEnumerable<string> Check()
        {
            if (!Kinds.Contains(Kind))
            {
                yield return $"spellcasting kind \"{Kind}\" must be innate, prepared or spontaneous";
            }

            if (Dc < 10)
            {
                yield return "spellcasting dc must be 10 or more";
            }

            foreach (var spell in Spells.Where(s => s.Rank < 0 || s.Rank > SpellcastingData.MaxRank || s.Uses < 0))
            {
                yield return $"spellcasting: {spell.Spell} needs a rank 0–10 and uses 0 or more";
            }
        }
    }

    /// <summary>A spell in a creature's list: cast at this rank, this many times a day (0 = at will; cantrips are at will).</summary>
    public sealed class CreatureSpellData
    {
        [JsonProperty(Required = Required.Always)]
        public string Spell { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int Rank { get; set; }

        public int Uses { get; set; } = 1;

        /// <summary>Self only (an imp's invisibility).</summary>
        public bool SelfOnly { get; set; }
    }

    /// <summary>
    /// A save-or-suffer effect from a creature ability (a moan, a wave of filth, bursting on death), resolved like a spell
    /// with a fixed DC. The effect uses the spell effect format.
    /// </summary>
    public sealed class CreatureEffectData
    {
        /// <summary>"fortitude", "reflex", "will", or null (no save: self effects, healing).</summary>
        public string Defense { get; set; }

        public int Dc { get; set; }

        /// <summary>An area around the creature (emanation) or aimed (burst, cone, line); null for a self or single target.</summary>
        public SpellAreaData Area { get; set; }

        /// <summary>Range in feet for a single target or an aimed area (0 = self or touch).</summary>
        public int RangeFeet { get; set; }

        /// <summary>How long its bonuses and conditions last, in rounds (0: 1 round).</summary>
        public int DurationRounds { get; set; }

        [JsonProperty(Required = Required.Always)]
        public SpellEffectData Effect { get; set; }
    }

    /// <summary>
    /// An aura (Monster Core): creatures that enter it or start their turn in it are affected. One with an action cost on
    /// its ability starts off and turns on when the creature uses it.
    /// </summary>
    public sealed class AuraData
    {
        [JsonProperty(Required = Required.Always)]
        public int RadiusFeet { get; set; }

        /// <summary>A save the aura forces (null for an aura with no save).</summary>
        public CreatureEffectData Save { get; set; }

        /// <summary>A creature that succeeds is immune to this aura for the rest of the fight (the rules: 1 minute).</summary>
        public bool ImmuneAfterSave { get; set; } = true;
    }

    /// <summary>What an active creature ability does when the creature uses it.</summary>
    public sealed class CreatureActivityData
    {
        /// <summary>A save effect, a self effect or healing (resolved like a spell).</summary>
        public const string Effect = "effect";

        /// <summary>A special Strike (Careful Aim, Combat Grab, Frenzied Slashes, Channel Smite).</summary>
        public const string Strike = "strike";

        /// <summary>Grab: after a hit with the named Strike, the target is grabbed.</summary>
        public const string Grab = "grab";

        /// <summary>Hunt Prey: marks one foe as its prey.</summary>
        public const string HuntPrey = "hunt-prey";

        /// <summary>Turns the ability's aura on.</summary>
        public const string AuraOn = "aura-on";

        public static readonly IReadOnlyCollection<string> Kinds = new[] { Effect, Strike, Grab, HuntPrey, AuraOn };

        public const string PerRound = "round";
        public const string PerMinute = "minute";
        public const string PerDay = "day";
        public static readonly IReadOnlyCollection<string> Frequencies = new[] { PerRound, PerMinute, PerDay };

        [JsonProperty(Required = Required.Always)]
        public string Kind { get; set; }

        /// <summary>How often: once per "round", "minute" (once a fight) or "day"; null for no limit.</summary>
        public string Frequency { get; set; }

        /// <summary>Only after the creature has taken damage this fight (Zealous Frenzy).</summary>
        public bool AfterDamaged { get; set; }

        public CreatureEffectData Use { get; set; }

        /// <summary>Strike kinds: which of the creature's Strikes (by name); null for any melee one.</summary>
        public string StrikeName { get; set; }

        /// <summary>Strike kinds: added to each attack roll (Careful Aim +1, Frenzied Slashes −2).</summary>
        public int AttackBonus { get; set; }

        /// <summary>Strike kinds: how many Strikes, all at the same target and counting once for the multiple attack penalty.</summary>
        public int StrikeCount { get; set; } = 1;

        /// <summary>Strike kinds: ignores concealment and lesser or standard cover, and treats greater cover as standard.</summary>
        public bool IgnoresCover { get; set; }

        /// <summary>Strike kinds: on a hit the target is grabbed until the end of the creature's next turn.</summary>
        public bool GrabOnHit { get; set; }

        /// <summary>Strike kinds: a spell spent and delivered on a hit, its save failed automatically (Channel Smite: heal or harm).</summary>
        public List<string> SpendsSpell { get; set; } = new List<string>();

        /// <summary>Conditions the creature takes after using it (Frenzied Slashes: clumsy 2 until its next turn).</summary>
        public List<AfflictionConditionData> SelfConditionsAfter { get; set; } = new List<AfflictionConditionData>();

        public IEnumerable<string> Check()
        {
            if (!Kinds.Contains(Kind))
            {
                yield return $"activity kind \"{Kind}\" must be one of {string.Join(", ", Kinds)}";
            }

            if (Frequency != null && !Frequencies.Contains(Frequency))
            {
                yield return $"activity frequency \"{Frequency}\" must be round, minute or day";
            }

            if (Kind == Effect && Use == null)
            {
                yield return "an effect activity needs \"use\"";
            }
        }
    }

    /// <summary>Extra damage a Strike deals on top of its own (acid on a pseudopod, splash around a target).</summary>
    public sealed class StrikeExtraDamageData
    {
        [JsonProperty(Required = Required.Always)]
        public string Damage { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string DamageType { get; set; }

        /// <summary>Persistent damage instead of a one-off amount.</summary>
        public bool Persistent { get; set; }

        /// <summary>Splash: also hits every other creature within 5 feet of the target (and the target), even on a miss... only on a hit here.</summary>
        public bool Splash { get; set; }

        /// <summary>Only on a critical hit (Vicious Criticals).</summary>
        public bool CriticalOnly { get; set; }
    }

    /// <summary>What a creature's Strike does to the target besides damage.</summary>
    public sealed class StrikeRiderData
    {
        /// <summary>Conditions on the target.</summary>
        public List<AfflictionConditionData> Conditions { get; set; } = new List<AfflictionConditionData>();

        /// <summary>An Escape DC when the condition holds the target (a web's immobilized: DC 17).</summary>
        public int EscapeDc { get; set; }
    }

    /// <summary>The spells a built-in reaction spends (Responsive Recovery casts heal).</summary>
    public sealed class CreatureReactionUseData
    {
        public List<string> Spells { get; set; } = new List<string>();
    }
}
