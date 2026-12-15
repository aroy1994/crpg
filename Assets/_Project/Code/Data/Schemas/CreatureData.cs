using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>A stat-block creature: finished numbers, as in a bestiary entry.</summary>
    public sealed class CreatureData : ContentItem
    {
        /// <summary>A-3: difficult terrain this lets its owner ignore (null for none).</summary>
        public TerrainIgnoreData IgnoresDifficultTerrain { get; set; }

        /// <summary>Any level (stat blocks run from −1 to 25 and beyond).</summary>
        [JsonProperty(Required = Required.Always)]
        public int Level { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Size { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int Perception { get; set; }

        public List<string> Senses { get; set; } = new List<string>();

        public List<string> Languages { get; set; } = new List<string>();

        /// <summary>T-5: what Recall Knowledge can tell about it in the world's words (docs/world/bestiary-lore.md),
        /// learned in order before the numbers (weakest save, weaknesses).</summary>
        public List<string> LoreFacts { get; set; } = new List<string>();

        /// <summary>Attribute modifiers by name, e.g. "dexterity": 4.</summary>
        [JsonProperty(Required = Required.Always)]
        public Dictionary<string, int> Attributes { get; set; }

        /// <summary>Skill modifiers by statistic ID, e.g. "skill.stealth": 7.</summary>
        public Dictionary<string, int> Skills { get; set; } = new Dictionary<string, int>();

        [JsonProperty(Required = Required.Always)]
        public int ArmorClass { get; set; }

        [JsonProperty(Required = Required.Always)]
        public SavesData Saves { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int HitPoints { get; set; }

        /// <summary>Land Speed in feet.</summary>
        [JsonProperty(Required = Required.Always)]
        public int Speed { get; set; }

        /// <summary>Other movement in feet: "climb", "fly", "swim", "burrow". Shown, not yet used by combat movement.</summary>
        public Dictionary<string, int> OtherSpeeds { get; set; } = new Dictionary<string, int>();

        public static readonly IReadOnlyCollection<string> OtherSpeedKinds = new[] { "climb", "fly", "swim", "burrow" };

        /// <summary>Item IDs the creature drops when defeated (its gear); repeat an ID for more than one.</summary>
        public List<string> Loot { get; set; } = new List<string>();

        /// <summary>Coins it carries, in copper.</summary>
        public int LootCopper { get; set; }

        public List<string> Immunities { get; set; } = new List<string>();

        public Dictionary<string, int> Weaknesses { get; set; } = new Dictionary<string, int>();

        public Dictionary<string, int> Resistances { get; set; } = new Dictionary<string, int>();

        public List<StrikeData> Strikes { get; set; } = new List<StrikeData>();

        public List<AbilityData> Abilities { get; set; } = new List<AbilityData>();

        /// <summary>A shield it carries (raised with Raise a Shield; Shield Block if an ability grants it).</summary>
        public CreatureShieldData Shield { get; set; }

        /// <summary>Hardness, as for objects (construct armor); 0 for none.</summary>
        public int Hardness { get; set; }

        /// <summary>Construct armor: the AC once the Hardness is gone (below half HP, or after a critical hit). Null if it doesn't break.</summary>
        public int? BrokenArmorClass { get; set; }

        /// <summary>Damage types its resistance to "all" doesn't cover (incorporeal: force, spirit, vitality).</summary>
        public List<string> ResistanceExceptions { get; set; } = new List<string>();

        /// <summary>Its resistances double against non-magical damage (incorporeal).</summary>
        public bool DoubleResistanceVsNonMagical { get; set; }

        /// <summary>Spellcasting entries (innate, prepared, spontaneous).</summary>
        public List<CreatureSpellcastingData> Spellcasting { get; set; } = new List<CreatureSpellcastingData>();

        /// <summary>Faction the creature belongs to, if any.</summary>
        public string FactionId { get; set; }

        /// <summary>BB-3: the sound it makes when it is hit (an audio cue: a squeal, a hiss, a grunt). Empty: none.</summary>
        public string Sound { get; set; }

        /// <summary>
        /// BB-4: how its body moves when it has no humanoid rig ("lurch", "scuttle", "flutter", "drift", "rigid", "ooze").
        /// Leave it out and the game works it out from the traits and speeds; set it only where that guess is wrong.
        /// </summary>
        public string Motion { get; set; }

        public static readonly IReadOnlyCollection<string> MotionKinds = new[] { "lurch", "scuttle", "flutter", "drift", "rigid", "ooze" };

        public const string UndeadTrait = "trait.undead";

        public StatBlockCreature ToStatBlockCreature()
        {
            var creature = new StatBlockCreature(Name, Level, ArmorClass, HitPoints)
            {
                Speed = Speed,
                HarmedByVitality = Traits.Contains(UndeadTrait),
                Size = CreatureSizes.Parse(Size),
                FlySpeed = OtherSpeeds.TryGetValue("fly", out var fly) ? fly : 0,
                Hardness = Hardness,
                HardnessBreaks = BrokenArmorClass.HasValue,
                BrokenArmorClass = BrokenArmorClass,
            };
            creature.Defenses.DoubleResistanceAgainstNonMagical = DoubleResistanceVsNonMagical;
            foreach (var type in ResistanceExceptions)
            {
                creature.Defenses.ResistanceExceptions.Add(type);
            }

            // The first spellcasting entry sets the spell DC and attack (one entry per creature in the roster so far).
            var casting = Spellcasting.FirstOrDefault();
            if (casting != null)
            {
                creature.With(StandardStatistics.SpellDc, casting.Dc);
                creature.With(StandardStatistics.SpellAttack, casting.Attack);

                // The block gives the DC and attack outright; the attribute only marks the creature as a caster.
                creature.SpellcastingAttribute = casting.Tradition == "arcane" ? CoreAttribute.Intelligence
                    : casting.Tradition == "divine" && casting.Kind != CreatureSpellcastingData.Innate ? CoreAttribute.Wisdom
                    : CoreAttribute.Charisma;
            }

            creature.With(StandardStatistics.Perception, Perception)
                .With(StandardStatistics.Fortitude, Saves.Fortitude)
                .With(StandardStatistics.Reflex, Saves.Reflex)
                .With(StandardStatistics.Will, Saves.Will);

            foreach (var attribute in Attributes)
            {
                Known.TryParseAttribute(attribute.Key, out var parsed);
                creature.With(StatBlockCreature.AttributeKey(parsed), attribute.Value);
            }

            foreach (var skill in Skills)
            {
                creature.With(skill.Key, skill.Value);
            }

            foreach (var immunity in Immunities)
            {
                creature.Defenses.Immune(immunity);
            }

            foreach (var weakness in Weaknesses)
            {
                creature.Defenses.Weakness(weakness.Key, weakness.Value);
            }

            foreach (var resistance in Resistances)
            {
                creature.Defenses.Resistance(resistance.Key, resistance.Value);
            }

            return creature;
        }

        public override IEnumerable<string> CheckFields()
        {
            if (!Known.Sizes.Contains(Size))
            {
                yield return $"unknown size \"{Size}\"";
            }

            if (Motion != null && !MotionKinds.Contains(Motion))
            {
                yield return $"unknown motion \"{Motion}\" (use one of: {string.Join(", ", MotionKinds)})";
            }

            if (HitPoints <= 0 || Speed < 0 || ArmorClass <= 0)
            {
                yield return "hitPoints and armorClass must be above 0, and speed can't be negative";
            }

            foreach (var m in Checks.Each(Attributes.Keys, Known.IsAttribute, a => $"attributes: \"{a}\" is not an attribute"))
            {
                yield return m;
            }

            foreach (var m in Checks.Each(Skills.Keys, Known.IsSkill, s => $"skills: \"{s}\" is not a skill"))
            {
                yield return m;
            }

            foreach (var m in Checks.Each(OtherSpeeds.Keys, k => OtherSpeedKinds.Contains(k), k => $"otherSpeeds: \"{k}\" must be climb, fly, swim or burrow"))
            {
                yield return m;
            }

            foreach (var m in Checks.Each(Immunities, Known.IsImmunityKey, k => $"immunities: \"{k}\" is not a damage type, effect kind or condition"))
            {
                yield return m;
            }

            var defenseKeys = Weaknesses.Keys.Concat(Resistances.Keys).Concat(ResistanceExceptions);
            foreach (var m in Checks.Each(defenseKeys, Known.IsDefenseKey, k => $"\"{k}\" is not a damage type or group"))
            {
                yield return m;
            }

            foreach (var strike in Strikes)
            {
                if (Checks.IsBlank(strike.Name))
                {
                    yield return "every strike needs a name";
                }

                if (!Known.IsDice(strike.Damage))
                {
                    yield return $"strike \"{strike.Name}\": damage \"{strike.Damage}\" is not a dice expression";
                }

                if (!Known.IsDamageType(strike.DamageType))
                {
                    yield return $"strike \"{strike.Name}\": unknown damageType \"{strike.DamageType}\"";
                }

                if (strike.ReachFeet.HasValue && (strike.Ranged || strike.ReachFeet.Value <= 0 || strike.ReachFeet.Value % 5 != 0))
                {
                    yield return $"strike \"{strike.Name}\": reachFeet is for melee strikes and must be a positive multiple of 5";
                }

                if (strike.Ranged != strike.RangeFeet.HasValue)
                {
                    yield return $"strike \"{strike.Name}\": ranged strikes need rangeFeet, melee strikes don't have one";
                }
            }

            if (Hardness < 0 || (BrokenArmorClass.HasValue && BrokenArmorClass.Value >= ArmorClass))
            {
                yield return "hardness can't be negative, and brokenArmorClass must be below armorClass";
            }

            if (Speed == 0 && !OtherSpeeds.ContainsKey("fly"))
            {
                yield return "a creature with no land Speed needs a fly Speed";
            }

            foreach (var m in Spellcasting.SelectMany(s => s.Check()))
            {
                yield return m;
            }

            foreach (var ability in Abilities)
            {
                foreach (var m in ability.Activity?.Check() ?? Enumerable.Empty<string>())
                {
                    yield return $"ability \"{ability.Name}\": {m}";
                }

                if (ability.ActionsPerTurn != null && !DiceExpression.TryParse(ability.ActionsPerTurn, out _))
                {
                    yield return $"ability \"{ability.Name}\": actionsPerTurn \"{ability.ActionsPerTurn}\" is not a dice expression";
                }

                if (ability.Aura != null && (ability.Aura.RadiusFeet <= 0 || ability.Aura.RadiusFeet % 5 != 0))
                {
                    yield return $"ability \"{ability.Name}\": aura radiusFeet must be a positive multiple of 5";
                }
            }

            foreach (var strike in Strikes)
            {
                foreach (var extra in strike.ExtraDamage.Where(e => !DiceExpression.TryParse(e.Damage, out _)))
                {
                    yield return $"strike \"{strike.Name}\": extra damage \"{extra.Damage}\" is not a dice expression";
                }
            }

            foreach (var ability in Abilities)
            {
                if (Checks.IsBlank(ability.Name) || Checks.IsBlank(ability.Description))
                {
                    yield return "every ability needs a name and description";
                }

                if (ability.PrecisionDiceVsOffGuard != null && !Known.IsDice(ability.PrecisionDiceVsOffGuard))
                {
                    yield return $"ability \"{ability.Name}\": precisionDiceVsOffGuard \"{ability.PrecisionDiceVsOffGuard}\" is not a dice expression";
                }

                if (ability.NeedsEngineSupport && Checks.IsBlank(ability.EngineSupportReason))
                {
                    yield return $"ability \"{ability.Name}\": needsEngineSupport needs an engineSupportReason";
                }

                if (ability.Actions != null && !Known.ActionCosts.Contains(ability.Actions))
                {
                    yield return $"ability \"{ability.Name}\": actions \"{ability.Actions}\" must be 1, 2, 3, free or reaction";
                }
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            if (!string.IsNullOrEmpty(Sound))
            {
                yield return new ContentReference("sound", Sound, typeof(AudioCueData));
            }

            foreach (var spec in Loot)
            {
                yield return new ContentReference("loot", ItemSpec.ItemId(spec), typeof(ItemData));
                if (ItemSpec.SpellId(spec) != null)
                {
                    yield return new ContentReference("loot spell", ItemSpec.SpellId(spec), typeof(SpellData));
                }
            }

            foreach (var strike in Strikes.Where(s => s.Affliction != null))
            {
                yield return new ContentReference($"strikes[{strike.Name}].affliction", strike.Affliction, typeof(AfflictionData));
            }

            foreach (var strike in Strikes)
            {
                foreach (var trait in strike.Traits)
                {
                    yield return new ContentReference($"strikes[{strike.Name}].traits", trait, typeof(TraitData));
                }
            }

            foreach (var spell in Spellcasting.SelectMany(s => s.Spells))
            {
                yield return new ContentReference("spellcasting.spells", spell.Spell, typeof(SpellData));
            }

            foreach (var ability in Abilities)
            {
                foreach (var spell in ability.Activity?.SpendsSpell ?? new List<string>())
                {
                    yield return new ContentReference($"abilities[{ability.Name}].activity.spendsSpell", spell, typeof(SpellData));
                }

                foreach (var spell in ability.Use?.Spells ?? new List<string>())
                {
                    yield return new ContentReference($"abilities[{ability.Name}].reaction spell", spell, typeof(SpellData));
                }
            }

            foreach (var ability in Abilities)
            {
                foreach (var trait in ability.Traits)
                {
                    yield return new ContentReference($"abilities[{ability.Name}].traits", trait, typeof(TraitData));
                }
            }

            if (FactionId != null)
            {
                yield return new ContentReference("factionId", FactionId, typeof(FactionData));
            }
        }
    }

    public sealed class SavesData
    {
        [JsonProperty(Required = Required.Always)]
        public int Fortitude { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int Reflex { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int Will { get; set; }
    }

    public sealed class StrikeData
    {
        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        public bool Ranged { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int AttackBonus { get; set; }

        /// <summary>Damage including the modifier, e.g. "1d6+2".</summary>
        [JsonProperty(Required = Required.Always)]
        public string Damage { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string DamageType { get; set; }

        public List<string> Traits { get; set; } = new List<string>();

        public int? RangeFeet { get; set; }

        /// <summary>An affliction a hit exposes the target to ("plus giant centipede venom"), optional.</summary>
        public string Affliction { get; set; }

        /// <summary>Melee reach in feet when it isn't 5 (stat blocks list "reach 10 feet" on the Strike).</summary>
        public int? ReachFeet { get; set; }

        /// <summary>Damage added on a hit (a second damage type, persistent damage, splash, critical-only bleed).</summary>
        public List<StrikeExtraDamageData> ExtraDamage { get; set; } = new List<StrikeExtraDamageData>();

        /// <summary>What a hit does besides damage (a web: immobilized until it Escapes DC 17).</summary>
        public StrikeRiderData OnHit { get; set; }

        /// <summary>Damage types it may deal instead of its own (Phantom Touch: spirit); the engine picks the best against the target.</summary>
        public List<string> AlternateDamageTypes { get; set; } = new List<string>();

        /// <summary>A Strike that deals no damage (a web): only <see cref="OnHit"/> applies.</summary>
        public bool NoDamage { get; set; }

        public WeaponProfile ToWeaponProfile()
        {
            return new WeaponProfile(
                Name,
                ProficiencyKeys.UnarmedAttacks,
                isRanged: Ranged,
                isFinesse: Traits.Contains("trait.finesse"),
                isAgile: Traits.Contains("trait.agile"),
                damageDice: DiceExpression.Parse(Damage),
                damageType: DamageType).WithFixedAttackBonus(AttackBonus);
        }
    }

    /// <summary>A special ability, described in words until abilities get structured effects.</summary>
    public sealed class AbilityData
    {
        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        /// <summary>"1", "2", "3", "free" or "reaction"; null for passive abilities.</summary>
        public string Actions { get; set; }

        public List<string> Traits { get; set; } = new List<string>();

        [JsonProperty(Required = Required.Always)]
        public string Description { get; set; }

        /// <summary>
        /// Extra precision damage dice (e.g. "1d6") the creature adds when it Strikes an off-guard target with an agile
        /// or finesse melee weapon or a ranged weapon: sneak attack. Null for abilities without this effect.
        /// </summary>
        public string PrecisionDiceVsOffGuard { get; set; }

        /// <summary>
        /// Feats and class features whose engine rules the creature uses as written (Reactive Strike, Shield Block,
        /// Sudden Charge, Bravery...), by ID.
        /// </summary>
        public List<string> Grants { get; set; } = new List<string>();

        /// <summary>An aura around the creature.</summary>
        public AuraData Aura { get; set; }

        /// <summary>What it does when used (active abilities).</summary>
        public CreatureActivityData Activity { get; set; }

        /// <summary>What happens around it when it drops to 0 HP (Bursting Death).</summary>
        public CreatureEffectData OnDeath { get; set; }

        /// <summary>Actions it gets each turn, rolled (Sloth: "1d4", at most 3).</summary>
        public string ActionsPerTurn { get; set; }

        /// <summary>A built-in reaction by key ("wing-thrash", "responsive-recovery"), for reactions no feat covers.</summary>
        public string Reaction { get; set; }

        /// <summary>Spells a reaction casts (Responsive Recovery: heal).</summary>
        public CreatureReactionUseData Use { get; set; }

        /// <summary>Extra precision damage against its hunted prey, first hit each round (Precision Edge: "1d8").</summary>
        public string PreyPrecisionDice { get; set; }

        /// <summary>True when the ability's rules aren't applied in combat yet; the reason says what's missing.</summary>
        public bool NeedsEngineSupport { get; set; }

        public string EngineSupportReason { get; set; }
    }
}
