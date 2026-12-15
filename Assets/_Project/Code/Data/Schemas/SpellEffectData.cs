using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Dice;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// What a spell does, in terms the engine can run: damage, healing, temporary HP, persistent damage, conditions by
    /// degree of success, and bonuses or penalties for a duration. How the spell is aimed (range, area, defense) lives
    /// on <see cref="SpellData"/>. Anything a spell does beyond this stays described in its text only.
    /// </summary>
    public sealed class SpellEffectData
    {
        public const string Enemy = "enemy";
        public const string Ally = "ally";

        /// <summary>
        /// An affliction the spell inflicts (spider sting's venom). The spell's save is the initial save: failure gives
        /// stage 1, critical failure stage 2.
        /// </summary>
        public string Affliction { get; set; }
        public const string Creature = "creature";
        public const string Self = "self";

        /// <summary>Who a targeted spell may pick: enemy, ally (including the caster), creature (anyone) or self. Ignored for areas.</summary>
        public string Target { get; set; } = Creature;

        /// <summary>How many creatures a targeted spell can pick (all with one roll each).</summary>
        public int MaxTargets { get; set; } = 1;

        /// <summary>Area spells: the caster is never affected (most emanations from the caster still are unless this is set).</summary>
        public bool ExcludeSelf { get; set; }

        /// <summary>Area spells: only these sides are affected ("enemy" or "ally"); null for everyone in the area.</summary>
        public string AreaAffects { get; set; }

        /// <summary>
        /// Only these creatures are affected: "living" (vitality spells), "undead" (void), or "own-minion" (a creature the
        /// caster summoned: Fortify Summoning, Final Sacrifice).
        /// </summary>
        public string OnlyCreatures { get; set; }

        public const string OwnMinion = "own-minion";

        public const string CounteractConditions = "conditions";
        public const string CounteractDispel = "dispel";
        public const string CounteractAffliction = "affliction";

        /// <summary>A-3, Unimpeded Stride: magical holds of the spell's rank or lower end (no check), then a free Stride ignoring terrain and Speed penalties.</summary>
        public const string CounteractFreeMovement = "free-movement";

        /// <summary>
        /// A counteracting spell: "conditions" (end one of <see cref="Conditions"/>: Clear Mind, Sound Body), "dispel"
        /// (end a hostile spell on the target: Dispel Magic) or "affliction" (lower an affliction's stage: Cleanse Affliction).
        /// </summary>
        public string Counteract { get; set; }

        /// <summary>The conditions a "conditions" counteract can end.</summary>
        public List<string> Conditions { get; set; } = new List<string>();

        public const string ManeuverTripOrShove = "trip-or-shove";

        /// <summary>An Athletics maneuver made with a spell attack (Telekinetic Maneuver): "trip-or-shove".</summary>
        public string Maneuver { get; set; }

        /// <summary>
        /// The target (the caster's own minion) is slain and the spell's damage hits everyone within this many feet of it
        /// (Final Sacrifice).
        /// </summary>
        public int SacrificeBurstFeet { get; set; }

        public List<SpellDamageData> Damage { get; set; } = new List<SpellDamageData>();

        /// <summary>
        /// Save spells whose damage isn't a basic save: the degrees that take full damage, and those that take double.
        /// Empty for a basic save (the default for damage with a save).
        /// </summary>
        public List<string> DamageOn { get; set; } = new List<string>();

        public List<string> DamageDoubleOn { get; set; } = new List<string>();

        /// <summary>Conditions the spell ends on its targets (Stabilize: dying).</summary>
        public List<string> RemoveConditions { get; set; } = new List<string>();

        /// <summary>How many times the damage is dealt (missiles); each instance is rolled separately.</summary>
        public int Instances { get; set; } = 1;

        /// <summary>Healing dice (e.g. "1d8"), for allies; undead take it as damage only if <see cref="HealingHarmsUndead"/>.</summary>
        public string Healing { get; set; }

        public int HealingBonus { get; set; }

        /// <summary>Heal and harm: the opposite creatures (undead / the living) take the healing amount as damage instead.</summary>
        public string HealingHarms { get; set; }

        public int TempHp { get; set; }

        /// <summary>Persistent damage on a failed save (worse on a critical failure: doubled) or a hit (doubled on a critical).</summary>
        public SpellDamageData Persistent { get; set; }

        /// <summary>BB-7: a successful save still takes half the persistent damage (Blood Vendetta); a critical success takes none.</summary>
        public bool PersistentHalfOnSuccess { get; set; }

        /// <summary>BB-7: for a spell cast as a reaction: what sets it off and what the reaction itself does.</summary>
        public SpellReactionData Reaction { get; set; }

        public List<SpellOutcomeData> Outcomes { get; set; } = new List<SpellOutcomeData>();

        public List<SpellBonusData> Bonuses { get; set; } = new List<SpellBonusData>();

        /// <summary>What heightening adds (matched against the spell's heightened steps).</summary>
        public List<SpellHeightenEffectData> Heighten { get; set; } = new List<SpellHeightenEffectData>();

        /// <summary>Spells cast with a variable number of actions: what changes with each count.</summary>
        public List<SpellActionVariantData> ByActions { get; set; } = new List<SpellActionVariantData>();

        /// <summary>Spells whose only effect is narrative or out of combat (a light, a message): casting them is enough.</summary>
        public bool Narrative { get; set; }

        /// <summary>A summoning: the kinds of creature it can call (any of these traits), at the rank's level limit.</summary>
        public SpellSummonData Summon { get; set; }

        /// <summary>The area stays after casting (Grease, Mist, Darkness): see <see cref="SpellZoneData"/>.</summary>
        public SpellZoneData Zone { get; set; }

        internal IEnumerable<string> Check(SpellData spell)
        {
            if (!new[] { Enemy, Ally, Creature, Self }.Contains(Target))
            {
                yield return $"effect.target \"{Target}\" must be enemy, ally, creature or self";
            }

            if (AreaAffects != null && AreaAffects != Enemy && AreaAffects != Ally)
            {
                yield return "effect.areaAffects must be enemy or ally";
            }

            if (OnlyCreatures != null && OnlyCreatures != "living" && OnlyCreatures != "undead" && OnlyCreatures != OwnMinion)
            {
                yield return "effect.onlyCreatures must be living, undead or own-minion";
            }

            if (Counteract != null && Counteract != CounteractConditions && Counteract != CounteractDispel && Counteract != CounteractAffliction && Counteract != CounteractFreeMovement)
            {
                yield return "effect.counteract must be conditions, dispel, affliction or free-movement";
            }

            if (Maneuver != null && Maneuver != ManeuverTripOrShove)
            {
                yield return "effect.maneuver must be trip-or-shove";
            }

            if (HealingHarms != null && HealingHarms != "living" && HealingHarms != "undead")
            {
                yield return "effect.healingHarms must be living or undead";
            }

            if (DamageOn.Concat(DamageDoubleOn).Any(d => !SpellOutcomeData.Degrees.Contains(d)))
            {
                yield return "effect.damageOn has an unknown degree";
            }

            foreach (var m in Reaction?.Check() ?? Enumerable.Empty<string>())
            {
                yield return m;
            }

            if (Reaction == null && spell.CastTime == "reaction" && !Narrative)
            {
                yield return "effect: a spell cast as a reaction needs effect.reaction";
            }

            if (MaxTargets < 1 || Instances < 1)
            {
                yield return "effect.maxTargets and effect.instances must be at least 1";
            }

            foreach (var dice in Damage.Select(d => d.Dice).Append(Healing).Append(Persistent?.Dice).Concat(Heighten.SelectMany(h => h.Damage.Select(d => d.Dice).Append(h.Healing).Append(h.Persistent))))
            {
                if (dice != null && !DiceExpression.TryParse(dice, out _))
                {
                    yield return $"effect: \"{dice}\" isn't a dice expression";
                }
            }

            if (Damage.Append(Persistent).Any(d => d != null && d.Type == null))
            {
                yield return "effect: damage needs a type";
            }

            foreach (var outcome in Outcomes)
            {
                foreach (var m in outcome.Problems())
                {
                    yield return m;
                }
            }

            if (Zone != null)
            {
                foreach (var m in Zone.Check().Concat(Zone.Effect?.Check(spell) ?? Enumerable.Empty<string>()))
                {
                    yield return m;
                }
            }

            foreach (var bonus in Bonuses)
            {
                foreach (var m in bonus.Check())
                {
                    yield return m;
                }
            }

            var steps = new HashSet<string>(spell.Heightened.Select(h => h.Step));
            foreach (var h in Heighten.Where(h => !steps.Contains(h.Step)))
            {
                yield return $"effect.heighten step \"{h.Step}\" isn't one of the spell's heightened steps";
            }

            foreach (var v in ByActions.Where(v => v.Actions < 1 || v.Actions > 3 || !spell.CastActions.Contains(v.Actions)))
            {
                yield return $"effect.byActions {v.Actions} isn't one of the spell's action counts";
            }
        }

        public IEnumerable<string> ConditionIds() => Outcomes.Where(o => o.Condition != null).Select(o => o.Condition).Concat(RemoveConditions).Concat(Conditions);
    }

    /// <summary>
    /// BB-7: a spell cast as a reaction (Player Core). The trigger says when the caster may answer; the spell's own
    /// range limits how far away it can happen. A triggering foe is then the spell's target and the rest of the effect
    /// (save, damage, outcomes) resolves as for any spell; <see cref="RedirectDamage"/> is for reactions that change the
    /// triggering damage instead.
    /// </summary>
    public sealed class SpellReactionData
    {
        /// <summary>An ally in range is about to take damage (Protector's Sacrifice).</summary>
        public const string AllyDamaged = "ally-damaged";

        /// <summary>A creature in range damaged the caster, with one of <see cref="DamageTypes"/> if any are listed (Blood Vendetta).</summary>
        public const string DamagedBy = "damaged-by";

        /// <summary>The caster critically failed a save against a foe's effect (Schadenfreude).</summary>
        public const string CriticalFailedSave = "critical-failed-save";

        public static readonly string[] Triggers = { AllyDamaged, DamagedBy, CriticalFailedSave };

        [JsonProperty(Required = Required.Always)]
        public string Trigger { get; set; }

        /// <summary>For damaged-by: the damage must include one of these types; empty for any damage.</summary>
        public List<string> DamageTypes { get; set; } = new List<string>();

        /// <summary>
        /// For ally-damaged: this much of the damage is taken off the ally and dealt to the caster instead, ignoring the
        /// caster's resistances, weaknesses and immunities. A heightened step's valueIncrease adds to it.
        /// </summary>
        public int RedirectDamage { get; set; }

        internal IEnumerable<string> Check()
        {
            if (!Triggers.Contains(Trigger))
            {
                yield return $"effect.reaction.trigger \"{Trigger}\" must be one of {string.Join(", ", Triggers)}";
            }

            if (RedirectDamage < 0 || (RedirectDamage > 0 && Trigger != AllyDamaged))
            {
                yield return "effect.reaction.redirectDamage only goes with the ally-damaged trigger";
            }

            if (Trigger == AllyDamaged && RedirectDamage == 0)
            {
                yield return "effect.reaction: ally-damaged needs redirectDamage";
            }
        }
    }

    /// <summary>What a summoning spell calls: a creature with any of these traits (e.g. trait.animal).</summary>
    public sealed class SpellSummonData
    {
        public List<string> Traits { get; set; } = new List<string>();
    }

    /// <summary>A spell area that lingers: difficult terrain, concealment, darkness, and a save for creatures caught in it.</summary>
    public sealed class SpellZoneData
    {
        public const string OnCast = "cast";
        public const string OnEnter = "enter";
        public const string OnStartOfTurn = "start";

        public static readonly string[] TriggerKinds = { OnCast, OnEnter, OnStartOfTurn };

        /// <summary>Moving through it costs double (fliers ignore it).</summary>
        public bool Difficult { get; set; }

        /// <summary>A-3: greater difficult terrain instead (each 5 feet costs 10 more).</summary>
        public bool GreaterDifficult { get; set; }

        /// <summary>A-3: what the terrain is made of ("plants", "fungi", "mud"), for abilities that ignore some kinds.</summary>
        public List<string> TerrainTags { get; set; } = new List<string>();

        /// <summary>A-3: it hinders fliers too (webs strung through the air); otherwise it's on the ground and fliers pass over.</summary>
        public bool HindersFliers { get; set; }

        /// <summary>Creatures inside are concealed, and those outside are concealed to those inside (Mist).</summary>
        public bool Concealing { get; set; }

        /// <summary>Magical darkness: no light inside, so only darkvision sees in or out of it.</summary>
        public bool Darkness { get; set; }

        /// <summary>When creatures roll against it: "cast" (in the area when cast), "enter" (moving in), "start" (starting a turn inside).</summary>
        public List<string> Triggers { get; set; } = new List<string>();

        /// <summary>The save they roll (reflex, fortitude, will).</summary>
        public string Defense { get; set; }

        /// <summary>What happens to them, by the degree of their save.</summary>
        public SpellEffectData Effect { get; set; }

        /// <summary>What it does to a creature ends when the creature leaves the area (Entangling Flora's Speed penalty).</summary>
        public bool WhileInside { get; set; }

        internal IEnumerable<string> Check()
        {
            if (Triggers.Any(t => !TriggerKinds.Contains(t)))
            {
                yield return "effect.zone.triggers must be cast, enter or start";
            }

            if (Triggers.Count > 0 && (Effect == null || Defense == null))
            {
                yield return "effect.zone: triggers need a defense and an effect";
            }
        }
    }

    public sealed class SpellDamageData
    {
        [JsonProperty(Required = Required.Always)]
        public string Dice { get; set; }

        /// <summary>Damage type (fire, force...). Heightening entries may leave it out to add to the first damage.</summary>
        public string Type { get; set; }

        /// <summary>Add the caster's spellcasting attribute modifier.</summary>
        public bool AddAttribute { get; set; }
    }

    /// <summary>Something that happens to a target on certain degrees (the target's save, or the caster's attack).</summary>
    public sealed class SpellOutcomeData
    {
        public static readonly string[] Degrees = { "criticalSuccess", "success", "failure", "criticalFailure" };

        /// <summary>Which degrees trigger it: of the target's save, or of the caster's spell attack. Left out: always.</summary>
        public List<string> On { get; set; } = new List<string>();

        /// <summary>A condition ID (with Value for valued conditions).</summary>
        public string Condition { get; set; }

        public int Value { get; set; }

        /// <summary>A status penalty to Speed in feet (instead of a condition).</summary>
        public int SpeedPenalty { get; set; }

        /// <summary>Rounds it lasts; 0 means the spell's duration (or 1 round if it has none).</summary>
        public int Rounds { get; set; }

        /// <summary>Lasts until the start of the caster's next turn instead.</summary>
        public bool UntilCasterNextTurn { get; set; }

        /// <summary>The condition stays until removed its own way (frightened counts down; prone until it stands).</summary>
        public bool Lasting { get; set; }

        public const string SeeInvisible = "see-invisible";
        public const string Fortune = "fortune";
        public const string Misfortune = "misfortune";
        public const string Sanctuary = "sanctuary";
        public const string Resistance = "resistance";
        public const string Weakness = "weakness";
        public const string StrikeDamage = "strike-damage";
        public const string Striking = "striking";
        public const string SpiritLink = "spirit-link";
        public const string HealingBonus = "healing-bonus";
        public const string HealingHalo = "healing-halo";

        /// <summary>A resistance type chosen when cast: the energy type the caster's foes deal most (Resist Energy).</summary>
        public const string ChooseEnergy = "choose-energy";

        public static readonly string[] Effects = { SeeInvisible, Fortune, Misfortune, Sanctuary, Resistance, Weakness, StrikeDamage, Striking, SpiritLink, HealingBonus, HealingHalo };

        /// <summary>A special effect instead of a condition: see-invisible, fortune, misfortune, sanctuary, resistance, weakness, strike-damage, striking.</summary>
        public string Effect { get; set; }

        /// <summary>Fortune and misfortune: the kinds of roll ("attack", "save", "skill", "perception").</summary>
        public List<string> Rolls { get; set; } = new List<string>();

        /// <summary>Used up by the next roll of one of <see cref="Rolls"/>.</summary>
        public bool NextRollOnly { get; set; }

        /// <summary>The attack ignores concealment and hidden flat checks (Sure Strike).</summary>
        public bool IgnoresConcealment { get; set; }

        /// <summary>Resistance, weakness or extra Strike damage: the damage type (or choose-energy).</summary>
        public string DamageType { get; set; }

        /// <summary>Extra Strike damage dice (Infuse Vitality).</summary>
        public string Dice { get; set; }

        /// <summary>Striking: unarmed attacks only (Runic Body).</summary>
        public bool UnarmedOnly { get; set; }

        /// <summary>It ends when the target uses a hostile action (Invisibility).</summary>
        public bool EndsOnHostileAction { get; set; }

        /// <summary>Actions the target loses at the start of its next turn (Command).</summary>
        public int LoseActions { get; set; }

        /// <summary>
        /// The condition depends on the target's highest attribute modifier: Strength enfeebled, Dexterity clumsy,
        /// Constitution drained, a mental one stupefied (Jealous Hex). Leave Condition empty.
        /// </summary>
        public bool ByHighestAttribute { get; set; }

        /// <summary>The target can attempt this save again at the start of each of the caster's turns, ending it on a success.</summary>
        public string SaveToEnd { get; set; }

        /// <summary>Everything wrong with the outcome, in words (also used by feats that add outcomes to a spell).</summary>
        public IEnumerable<string> Problems()
        {
            // An empty list means always (a spell with no save or attack, like Blur).
            if (On.Any(d => !Degrees.Contains(d)))
            {
                yield return "effect.outcomes.on must list criticalSuccess, success, failure or criticalFailure";
            }

            var kinds = (Condition != null ? 1 : 0) + (SpeedPenalty != 0 ? 1 : 0) + (Effect != null ? 1 : 0) + (LoseActions > 0 ? 1 : 0) + (ByHighestAttribute ? 1 : 0);
            if (kinds == 0 || (Condition != null && SpeedPenalty != 0) || (Effect != null && (Condition != null || SpeedPenalty != 0)))
            {
                yield return "effect.outcomes: each outcome needs one of a condition, a speedPenalty, an effect, loseActions or byHighestAttribute";
            }

            if (Effect != null && !Effects.Contains(Effect))
            {
                yield return $"effect.outcomes.effect \"{Effect}\" must be one of {string.Join(", ", Effects)}";
            }

            if ((Effect == Resistance || Effect == Weakness || Effect == StrikeDamage) && DamageType == null)
            {
                yield return "effect.outcomes: resistance, weakness and strike-damage need a damageType";
            }

            if (Effect == StrikeDamage && !Known.IsDice(Dice ?? string.Empty))
            {
                yield return "effect.outcomes: strike-damage needs dice";
            }

            if ((Effect == Fortune || Effect == Misfortune || NextRollOnly) && Rolls.Count == 0)
            {
                yield return "effect.outcomes: fortune, misfortune and next-roll effects need rolls";
            }
        }
    }

    /// <summary>A bonus or penalty a spell puts on its targets for a while (Bless, Mystic Armor, Enfeeble-like debuffs).</summary>
    public sealed class SpellBonusData
    {
        /// <summary>Statistic tags it applies to: "attack", "ac", "save", "fortitude", "skill", "damage", "perception"...</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> Targets { get; set; } = new List<string>();

        /// <summary>"status", "circumstance" or "item".</summary>
        public string Type { get; set; } = "status";

        [JsonProperty(Required = Required.Always)]
        public int Value { get; set; }

        /// <summary>A status bonus to Speed in feet.</summary>
        public int Speed { get; set; }

        /// <summary>Rounds; 0 means the spell's duration.</summary>
        public int Rounds { get; set; }

        /// <summary>Lasts until the start of the caster's next turn instead (Shield).</summary>
        public bool UntilCasterNextTurn { get; set; }

        /// <summary>Used up by the target's next roll the bonus applies to (Guidance).</summary>
        public bool NextRollOnly { get; set; }

        /// <summary>A-3: the target also ignores this difficult terrain for as long (Agile Feet).</summary>
        public TerrainIgnoreData IgnoresDifficultTerrain { get; set; }

        /// <summary>Only on these degrees of the target's save (for penalties); empty for always.</summary>
        public List<string> On { get; set; } = new List<string>();

        internal IEnumerable<string> Check()
        {
            if (Targets.Count == 0 && Speed == 0)
            {
                yield return "effect.bonuses needs targets";
            }

            if (Type != "status" && Type != "circumstance" && Type != "item")
            {
                yield return $"effect.bonuses type \"{Type}\" must be status, circumstance or item";
            }

            if (On.Any(d => !SpellOutcomeData.Degrees.Contains(d)))
            {
                yield return "effect.bonuses.on has an unknown degree";
            }
        }
    }

    /// <summary>What one heightened step adds (for "+N" steps, once per repeat; for a fixed rank, once from that rank).</summary>
    public sealed class SpellHeightenEffectData
    {
        [JsonProperty(Required = Required.Always)]
        public string Step { get; set; }

        public List<SpellDamageData> Damage { get; set; } = new List<SpellDamageData>();

        public string Healing { get; set; }

        public int HealingBonus { get; set; }

        public int TempHp { get; set; }

        public string Persistent { get; set; }

        public int MaxTargets { get; set; }

        public int Instances { get; set; }

        /// <summary>Extra instances for each action spent casting (Force Barrage: one more sliver per action).</summary>
        public int InstancesPerAction { get; set; }

        /// <summary>A replacement value for valued conditions and bonuses (e.g. a status bonus of +2 instead of +1).</summary>
        public int BonusValue { get; set; }

        /// <summary>Added to valued outcomes each time this step applies (Spirit Link: +2 HP per rank).</summary>
        public int ValueIncrease { get; set; }

        /// <summary>A-3: more conditions a counteracting spell can end at this rank (Clear Mind 4th: slowed).</summary>
        public List<string> Conditions { get; set; } = new List<string>();
    }

    /// <summary>One action count of a variable-action spell (Heal, Force Barrage).</summary>
    public sealed class SpellActionVariantData
    {
        [JsonProperty(Required = Required.Always)]
        public int Actions { get; set; }

        public int? RangeFeet { get; set; }

        public SpellAreaData Area { get; set; }

        public int? HealingBonus { get; set; }

        public int? Instances { get; set; }

        public int? MaxTargets { get; set; }

        /// <summary>BB-7: this version rolls this many times the damage dice, heightened dice included (Concordant Choir's 2 and 3 actions: 2).</summary>
        public int DamageDiceMultiplier { get; set; } = 1;

        /// <summary>This version attacks or forces a save on the opposite creatures (Heal's 3 actions: basic Fortitude for undead).</summary>
        public string Defense { get; set; }
    }
}
