using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Reactions;
using Crpg.Game.Spells;
using Crpg.Rules.Actions;
using Crpg.Rules.Checks;
using Crpg.Rules.Creatures;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Spells;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat.Spells
{
    /// <summary>A sustained spell a caster has going: its effects end unless the caster Sustains it each turn.</summary>
    public sealed class ActiveSpell
    {
        public ActiveSpell(SpellData spell, int rank)
        {
            Spell = spell;
            Rank = rank;
        }

        public SpellData Spell { get; }

        public int Rank { get; }

        public List<(Combatant Owner, CombatEffect Effect)> Effects { get; } = new List<(Combatant, CombatEffect)>();

        /// <summary>Gone once none of its effects are left on anyone.</summary>
        public bool IsOver => Effects.All(e => !e.Owner.Effects.Contains(e.Effect));
    }

    /// <summary>
    /// Casting a spell in combat (Player Core): spend the slot or Focus Point, let manipulate draw reactions, then for
    /// each target roll the spell attack (with the multiple attack penalty) or the target's save against the spell DC
    /// and apply damage, healing and effects by degree of success. Everything rolled goes to the log.
    /// </summary>
    public static class SpellResolver
    {
        public const string ManipulateTrait = "trait.manipulate";
        public const string AttackTrait = "trait.attack";
        public const string IncapacitationTrait = "trait.incapacitation";
        public const string FearTrait = "trait.fear";
        public const string SorcerousPotencyFeature = "feature.sorcerer.sorcerous-potency";
        public const float TouchReachFeet = 5f;
        public const int SecondsPerRound = 6;

        /// <summary>How far the spell reaches: its range in feet, 5 feet for touch, or 0 for spells centred on the caster.</summary>
        public static float RangeFeet(SpellData spell, SpellNumbers numbers)
        {
            // HH-5: a touch spell whose data also says "rangeFeet": 0 still reaches an adjacent creature.
            var touch = string.Equals(spell.Range, "touch", StringComparison.OrdinalIgnoreCase);
            if (numbers.RangeFeet.HasValue)
            {
                return touch ? Math.Max(numbers.RangeFeet.Value, TouchReachFeet) : numbers.RangeFeet.Value;
            }

            return touch ? TouchReachFeet : 0f;
        }

        /// <summary>The spell's area as a shape the engine can place, or null for targeted spells (and walls, which it can't yet).</summary>
        public static SpellArea AreaFor(Combatant caster, SpellNumbers numbers, Movement.GroundPoint aim)
        {
            var area = numbers.Area;
            if (area == null || !SpellArea.TryParseShape(area.Shape, out var shape))
            {
                return null;
            }

            return new SpellArea(shape, area.SizeFeet, caster.Position, aim);
        }

        public static ActionOutcome Cast(Encounter encounter, Combatant caster, SpellCastOption option, int actions, ActionTarget target)
        {
            var spell = option.Spell;
            var rank = option.Kind == SpellSourceKind.Creature || option.Kind == SpellSourceKind.Ability
                ? caster.Abilities.Spend(option, encounter.Round)
                : caster.Caster.Spend(option);
            var numbers = SpellNumbers.For(option.WithRank(rank), actions);
            var heading = $"{caster.Name} casts {spell.Name}{RankNote(spell, rank)}";
            caster.TakingCover = false;

            if (spell.Traits.Contains(ManipulateTrait))
            {
                var trigger = encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Manipulate, caster, target.Creature));
                if (trigger.Disrupted || trigger.ActorStopped)
                {
                    var lost = $"{heading}, but the spell is disrupted and lost.";
                    encounter.Log.Add(lost);
                    return new ActionOutcome(lost);
                }
            }

            var effect = spell.Effect ?? new SpellEffectData { Narrative = true };
            var details = new List<string>();
            var targets = Targets(encounter, caster, spell, numbers, target).ToList();
            if (effect.Narrative)
            {
                encounter.Log.Add($"{heading}.", details.ToArray());
                return new ActionOutcome(heading);
            }

            // A summoning: the creature appears at the chosen spot (or beside the caster) and acts at once.
            if (effect.Summon != null)
            {
                encounter.Log.Add($"{heading}.", details.ToArray());
                var spot = target.Point ?? target.Creature?.Position ?? caster.Position;
                var rounds = Math.Max(1, (spell.DurationSeconds ?? SecondsPerRound) / SecondsPerRound);
                Ai.Minions.Summon(encounter, caster, option.WithRank(rank), spot, rounds);
                return new ActionOutcome(heading);
            }

            // A lingering area (Grease, Mist): it's laid down, and anyone it catches is handled by the zone.
            if (effect.Zone != null && target.Point.HasValue && AreaFor(caster, numbers, target.Point.Value) is SpellArea zoneArea)
            {
                encounter.Log.Add($"{heading}.", details.ToArray());
                var rounds = Math.Max(1, (spell.DurationSeconds ?? SecondsPerRound) / SecondsPerRound);
                SpellZones.Place(encounter, caster, option.WithRank(rank), zoneArea, rounds);
                return new ActionOutcome(heading);
            }

            var context = new CastContext(encounter, caster, spell, option, rank, numbers, details);
            if (effect.SacrificeBurstFeet > 0)
            {
                targets = Sacrifice(context, targets.FirstOrDefault(), effect.SacrificeBurstFeet);
            }

            if (spell.Traits.Contains(AttackTrait) || numbers.Defense == "ac")
            {
                context.AttacksBefore = caster.Creature.Turn.AttacksThisTurn;
            }

            ExactFigure(context, targets);
            encounter.Log.Fx(new CombatFx(CombatFxKind.SpellCast, caster, target.Creature ?? targets.FirstOrDefault())
            {
                SpellId = spell.Id,
                DamageType = numbers.Damage.Select(d => d.Type).FirstOrDefault(),
                Healing = effect.HealingHarms != null || spell.Traits.Contains("trait.healing"),
                Ranged = true,
                IsAttack = numbers.Defense == "ac" || spell.Traits.Contains(AttackTrait), // BB-4: a thrown bolt rather than a beam
                Area = target.Point.HasValue ? AreaFor(caster, numbers, target.Point.Value) : null,
            });

            foreach (var creature in targets)
            {
                Resolve(context, creature);
            }

            AfterCasting(context);
            if (numbers.Defense == "ac" || spell.Traits.Contains(AttackTrait))
            {
                // A spell attack counts toward the multiple attack penalty once, however many targets it had.
                caster.Creature.Turn.RecordAttack();
            }

            if (targets.Count == 0)
            {
                details.Add("No one is affected.");
            }

            if (context.Active.Effects.Count > 0 && spell.Sustained)
            {
                caster.ActiveSpells.Add(context.Active);
            }

            encounter.Log.Add($"{heading}.", details.ToArray());
            return new ActionOutcome(heading);
        }

        /// <summary>
        /// Resolves an effect on creatures already chosen (an aura on the creature that walked into it, a death burst on
        /// everyone around): no casting, nothing spent, no reactions.
        /// </summary>
        public static void Affect(Encounter encounter, Combatant source, SpellCastOption option, IEnumerable<Combatant> targets, string heading)
        {
            var spell = option.Spell;
            var actions = spell.CastActions.Count > 0 ? spell.CastActions[0] : 1;
            var numbers = SpellNumbers.For(option, actions);
            var details = new List<string>();
            var context = new CastContext(encounter, source, spell, option, option.Rank, numbers, details);
            var list = targets.ToList();
            foreach (var creature in list)
            {
                Resolve(context, creature);
            }

            if (list.Count == 0)
            {
                details.Add("No one is affected.");
            }

            encounter.Log.Add(heading, details.ToArray());
        }

        /// <summary>Who the spell affects: everyone fitting in its area, or the chosen creature (plus the nearest others if it takes more).</summary>
        public static IEnumerable<Combatant> Targets(Encounter encounter, Combatant caster, SpellData spell, SpellNumbers numbers, ActionTarget target)
        {
            var effect = spell.Effect ?? new SpellEffectData();
            var area = AreaFor(caster, numbers, target.Point ?? target.Creature?.Position ?? caster.Position);
            if (area != null)
            {
                return area.Affected(encounter.Combatants).Where(c => Fits(effect, caster, c, area: true));
            }

            if (effect.Target == SpellEffectData.Self)
            {
                return new[] { caster };
            }

            var first = target.Creature;
            if (first == null)
            {
                return Enumerable.Empty<Combatant>();
            }

            var range = RangeFeet(spell, numbers);
            var others = encounter.Combatants
                .Where(c => c != first && !c.IsRemoved && Fits(effect, caster, c, area: false) && CombatGeometry.InReach(caster, c, range) && c.IsOnTeamOf(first))
                .OrderBy(c => CombatGeometry.Distance(first, c))
                .Take(numbers.MaxTargets - 1);
            return new[] { first }.Concat(others);
        }

        /// <summary>Whether a creature is a valid target for the spell's effect (side and living/undead limits).</summary>
        public static bool Fits(SpellEffectData effect, Combatant caster, Combatant creature, bool area)
        {
            if (area)
            {
                if (effect.ExcludeSelf && creature == caster)
                {
                    return false;
                }

                if ((effect.AreaAffects == SpellEffectData.Enemy && !caster.IsFoeOf(creature)) || (effect.AreaAffects == SpellEffectData.Ally && caster.IsFoeOf(creature)))
                {
                    return false;
                }
            }
            else if ((effect.Target == SpellEffectData.Enemy && !caster.IsFoeOf(creature)) || (effect.Target == SpellEffectData.Ally && caster.IsFoeOf(creature)))
            {
                return false;
            }

            if (effect.OnlyCreatures == SpellEffectData.OwnMinion)
            {
                return creature.SummonedBy == caster;
            }

            var undead = creature.Creature.HarmedByVitality;
            return effect.OnlyCreatures == null || (effect.OnlyCreatures == "undead") == undead;
        }

        private static void Resolve(CastContext context, Combatant target)
        {
            var spell = context.Spell;
            var effect = spell.Effect;
            var numbers = context.Numbers;
            var harmed = effect.HealingHarms != null && (effect.HealingHarms == "undead") == target.Creature.HarmedByVitality;
            var defense = numbers.Defense;
            var immuneTo = spell.Traits.FirstOrDefault(t => target.Creature.Defenses.IsImmuneToTrait(t));
            if (immuneTo != null)
            {
                context.Details.Add($"{target.Name}: immune ({immuneTo.Replace("trait.", string.Empty)} effects)");
                return;
            }

            if (effect.HealingHarms != null && !harmed)
            {
                defense = null; // the 3-action Heal: living allies just heal, only the undead save
            }

            DegreeOfSuccess? degree = null;
            string rollText = null;
            var isAttack = defense == "ac";
            if (isAttack)
            {
                var check = SpellAttack(context, target);
                degree = check.Degree;
                if (spell.Traits.Contains(IncapacitationTrait))
                {
                    degree = Incapacitation.AdjustCasterCheck(degree.Value, target.Creature.Level, context.Rank);
                }

                rollText = "spell attack " + CombatLog.DescribeCheck(check, "AC");
            }
            else if (SaveFor(defense) is string save)
            {
                var dc = context.Option.Dc ?? context.Caster.Creature.GetStatistic(StandardStatistics.SpellDc).Dc;
                var traits = spell.Traits;
                var modifiers = CombatEffects.StatisticModifiers(target, save).Concat(SaveTraits.Modifiers(target, save, traits, spell.Id)).Concat(context.SaveModifiers);
                var check = CombatEffects.Roll(context.Encounter, target, target.Creature.GetStatistic(save, modifiers), dc, CombatEffects.SaveRoll);

                // A-4: saves that know the spell's traits (Forlorn against emotion, Unwavering Mien against sleep).
                degree = context.Option.ForcedDegree ?? SaveTraits.Adjust(target, save, traits, check.Degree, spell.Id);
                if (spell.Traits.Contains(IncapacitationTrait))
                {
                    degree = Incapacitation.AdjustSave(degree.Value, target.Creature.Level, context.Rank);
                }

                // Bravery: a Will success against fear is a critical success.
                if (degree == DegreeOfSuccess.Success && save == StandardStatistics.Will && spell.Traits.Contains(FearTrait) && target.Features.Contains(CombatantFactory.BraveryFeatureId))
                {
                    degree = DegreeOfSuccess.CriticalSuccess;
                }

                rollText = $"{Capitalize(save)} save " + CombatLog.DescribeCheck(check, "spell DC");
                if (degree != check.Degree)
                {
                    rollText += $" (incapacitation: {CombatLog.DescribeDegree(degree.Value)})";
                }
            }

            var line = new List<string>();
            var floating = new List<string>();
            var dealt = 0;
            string dealtType = null;
            var criticallyFailedSave = !isAttack && degree == DegreeOfSuccess.CriticalFailure;

            // Damage: rolled per target for attacks (a critical hit doubles), once for everyone on a save spell.
            // A heal-or-harm spell with healing dice deals that same roll to those it harms (below), not its listed
            // damage as well: the listed damage is then only what the spell shows and how it's aimed.
            var healingIsTheDamage = effect.HealingHarms != null && (numbers.Healing != null || !harmed);
            if (numbers.Damage.Count > 0 && !healingIsTheDamage)
            {
                DamageRollResult damage = null;
                if (isAttack && degree.Value.IsSuccess())
                {
                    damage = RollDamage(context, degree == DegreeOfSuccess.CriticalSuccess);
                }
                else if (!isAttack)
                {
                    damage = context.SharedDamage ?? (context.SharedDamage = RollDamage(context, false));
                    if (degree.HasValue)
                    {
                        damage = effect.DamageOn.Count + effect.DamageDoubleOn.Count == 0 ? Scale(damage, degree.Value) : ByDegree(effect, damage, degree.Value);
                    }
                }

                // 4c-2: the Mark's Cold Surge rides on the first target a spell from the marked hero harms.
                var surge = damage != null && damage.Total > 0 ? context.Encounter.ColdSurge?.Offer(context.Caster, target) : null;
                if (surge != null)
                {
                    damage = ColdSurge.AddTo(damage, surge, context.Encounter.Roller, isAttack && degree == DegreeOfSuccess.CriticalSuccess);
                    context.Details.Add(ColdSurge.IsHarmless(target) ? $"Cold Surge: +{ColdSurge.Dice} void (it doesn't harm {target.Name})." : $"Cold Surge: +{ColdSurge.Dice} void.");
                }

                if (damage != null && damage.Total > 0)
                {
                    // BB-7: reactions that answer damage (Protector's Sacrifice) may lower it first.
                    damage = context.Encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Damage, context.Caster, target) { Damage = damage }).Damage;
                }

                if (damage != null && damage.Total > 0)
                {
                    var taken = target.Creature.TakeDamage(damage);
                    dealt = taken.Amount;
                    dealtType = damage.Amounts.First().Type;
                    var basic = effect.DamageOn.Count + effect.DamageDoubleOn.Count == 0;
                    line.Add($"{taken.Amount} {string.Join("/", damage.Amounts.Select(a => a.Type).Distinct())} damage" + (degree.HasValue && !isAttack && basic ? $" ({BasicSave.Describe(degree.Value)})" : string.Empty));
                }
            }

            // Healing, or the same amount as damage for creatures it harms.
            if (numbers.Healing != null || numbers.HealingBonus > 0)
            {
                var amount = context.SharedHealing ?? (context.SharedHealing = RollHealing(context)).Value;
                if (harmed)
                {
                    var type = effect.HealingHarms == "undead" ? DamageTypes.Vitality : DamageTypes.Void;
                    // The flat extra of the 2-action version only adds to healing, never to the damage.
                    amount -= numbers.HealingBonus;
                    var hurt = degree.HasValue && !isAttack ? BasicSave.Damage(amount, degree.Value) : (degree == DegreeOfSuccess.CriticalSuccess ? amount * 2 : (degree == null || degree.Value.IsSuccess() ? amount : 0));
                    if (hurt > 0)
                    {
                        var harm = context.Encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Damage, context.Caster, target) { Damage = DamageRollResult.Flat(hurt, type) }).Damage;
                        dealt = target.Creature.TakeDamage(harm).Amount;
                        dealtType = type;
                        line.Add($"{dealt} {type} damage");
                        if (dealt > 0 && !target.Creature.HarmedByVitality && target != context.Caster)
                        {
                            context.DamagedLiving = true;
                        }

                        // BB-7: feats that add to what the spell does to those it harms (Panic the Dead), by their save.
                        foreach (var extra in context.Rules.SelectMany(r => r.HarmedOutcomes).Where(o => degree.HasValue && !isAttack && o.On.Contains(DegreeName(degree.Value))))
                        {
                            if (!target.Creature.IsDead)
                            {
                                line.Add(ApplyOutcome(context, target, extra));
                            }
                        }
                    }
                }
                else if (!target.Creature.IsDead)
                {
                    var healed = target.Creature.Heal(amount + SpellWards.ExtraHealing(context.Encounter, context.Spell, context.Rank, target));
                    context.Healed.Add(target);
                    line.Add($"heals {healed} HP");
                    floating.Add($"+{healed} HP");
                }
            }

            foreach (var condition in effect.RemoveConditions.Where(c => target.Creature.Conditions.ValueOf(c) > 0 || target.Creature.Conditions.IsAffectedBy(c)))
            {
                target.Creature.Conditions.Remove(condition);
                line.Add($"no longer {ConditionName(condition, 0).ToLowerInvariant()}");
            }

            if (effect.Counteract != null)
            {
                line.Add(CounteractOn(context, target));
            }

            if (effect.Maneuver != null)
            {
                line.Add(TelekineticManeuver(context, target));
            }

            if (numbers.TempHp > 0)
            {
                target.Creature.GainTemporaryHitPoints(numbers.TempHp);
                line.Add($"{numbers.TempHp} temporary HP");
            }

            var degreeName = degree.HasValue ? DegreeName(degree.Value) : null;
            // BB-7: some saves still take half the persistent damage on a success (Blood Vendetta): half the dice.
            var halved = effect.PersistentHalfOnSuccess && !isAttack && degree == DegreeOfSuccess.Success;
            if (numbers.Persistent != null && degreeName != null && (isAttack ? degree.Value.IsSuccess() : !degree.Value.IsSuccess() || halved) && !target.Creature.IsDead)
            {
                var doubled = degree == DegreeOfSuccess.CriticalSuccess || degree == DegreeOfSuccess.CriticalFailure;
                var whole = numbers.Persistent.Dice;
                var dice = doubled ? new DiceExpression(whole.Count * 2, whole.Sides, whole.Modifier * 2)
                    : halved ? new DiceExpression(Math.Max(1, whole.Count / 2), whole.Sides, whole.Modifier / 2)
                    : whole;
                target.Creature.Conditions.AddPersistentDamage(dice, numbers.Persistent.Type);
                line.Add($"{dice} persistent {numbers.Persistent.Type}");
            }

            var affliction = Rules.Afflictions.AfflictionCatalog.Find(effect.Affliction);
            if (affliction != null && degree.HasValue && !degree.Value.IsSuccess() && !target.Creature.IsDead)
            {
                // The spell's save is the initial save; the affliction's later saves use the caster's spell DC.
                if (Actions.StrikeAfflictions.IsImmune(target, affliction))
                {
                    line.Add($"immune to {affliction.Name}");
                }
                else
                {
                    var spellDc = affliction.Dc > 0 ? affliction.Dc : context.Caster.Creature.GetStatistic(StandardStatistics.SpellDc).Dc;
                    line.Add(target.Creature.Afflictions.Afflict(affliction, degree.Value, context.Encounter.Roller, dc: spellDc).TrimEnd('.'));
                }
            }

            foreach (var outcome in effect.Outcomes.Where(o => degreeName == null || o.On.Count == 0 || o.On.Contains(degreeName)))
            {
                if (target.Creature.IsDead)
                {
                    break;
                }

                line.Add(ApplyOutcome(context, target, outcome));
                floating.Add(outcome.Condition != null ? ConditionName(outcome.Condition, ValueFor(outcome, numbers))
                    : outcome.SpeedPenalty != 0 ? $"−{outcome.SpeedPenalty} ft Speed" : spell.Name);
            }

            foreach (var bonus in effect.Bonuses.Where(b => b.On.Count == 0 || (degreeName != null && b.On.Contains(degreeName))))
            {
                line.Add(ApplyBonus(context, target, bonus));
            }

            if (target.Creature.IsDead)
            {
                line.Add("killed");
            }
            else if (target.IsDying)
            {
                line.Add("falls, dying");
            }

            context.Details.Add($"{target.Name}: " + string.Join("; ", new[] { rollText }.Concat(line).Where(s => !string.IsNullOrEmpty(s))));
            if (criticallyFailedSave && context.Caster.IsFoeOf(target))
            {
                // BB-7: reactions that answer a critically failed save against a foe's effect (Schadenfreude).
                context.Encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.CriticalFailedSave, context.Caster, target));
            }

            context.Encounter.Log.Float(target, FloatText(degree, isAttack, dealt, dealtType, floating), FloatKind(degree, isAttack, dealt, floating));
            context.Encounter.Log.Fx(new CombatFx(CombatFxKind.SpellHit, context.Caster, target)
            {
                SpellId = spell.Id,
                Degree = degree,
                IsAttack = isAttack,
                DamageType = dealtType,
                Amount = dealt,
                Healing = floating.Any(t => t.StartsWith("+")),
            });
        }

        private static CheckResult SpellAttack(CastContext context, Combatant target)
        {
            var caster = context.Caster;
            var modifiers = new List<Modifier>();
            var penalty = MultipleAttackPenalty.AsModifier(context.AttacksBefore, agile: false);
            if (penalty != null)
            {
                modifiers.Add(penalty);
            }

            modifiers.AddRange(CombatEffects.AttackModifiers(caster, target));
            var ac = new List<Modifier>();
            var cover = CombatGeometry.CoverAgainst(caster, target, context.Encounter.Combatants, context.Encounter.Terrain);
            if (cover != CoverLevel.None)
            {
                ac.Add(new Modifier($"{cover.ToString().ToLowerInvariant()} cover", CombatGeometry.CoverBonus(cover), ModifierType.Circumstance));
            }

            if (target.ShieldRaised && target.ShieldBonus > 0)
            {
                ac.Add(new Modifier("raised shield", target.ShieldBonus, ModifierType.Circumstance));
            }

            var melee = CombatGeometry.Distance(caster, target) <= TouchReachFeet + CombatGeometry.ToleranceFeet;
            ac.AddRange(CombatEffects.ArmorClassModifiers(target, caster, melee));
            var attack = caster.Creature.GetStatistic(StandardStatistics.SpellAttack, modifiers);
            var result = CombatEffects.Roll(context.Encounter, caster, attack, target.Creature.ArmorClass(ac).Dc, CombatEffects.AttackRoll);
            CombatEffects.UseUpAfterAttack(caster, target, melee);
            return result;
        }

        private static DamageRollResult RollDamage(CastContext context, bool critical)
        {
            var numbers = context.Numbers;
            var modifiers = new List<Modifier>();
            if (numbers.DamageAddsAttribute && context.Caster.Creature is Character character && character.SpellcastingAttribute.HasValue)
            {
                var attribute = character.SpellcastingAttribute.Value;
                modifiers.Add(new Modifier(attribute.ToString().ToLowerInvariant(), character.Attributes[attribute], ModifierType.Untyped));
            }

            var potency = Potency(context);
            if (potency > 0)
            {
                modifiers.Add(new Modifier(SorcerousPotency.Source, potency, ModifierType.Status));
            }

            // Several instances (missiles) against one target are added together before resistances.
            var results = Enumerable.Range(0, numbers.Instances).Select(i => new DamageRoll(numbers.Damage, i == 0 ? modifiers : null).Roll(context.Encounter.Roller, critical)).ToList();
            if (results.Count == 1)
            {
                return results[0];
            }

            var amounts = results.SelectMany(r => r.Amounts).GroupBy(a => a.Type).Select(g => new DamageAmount(g.Key, g.Sum(a => a.BeforeCritical), g.Sum(a => a.Amount))).ToList();
            return new DamageRollResult(amounts, results.SelectMany(r => r.Rolls).ToList(), results[0].Modifiers, critical);
        }

        private static int? RollHealing(CastContext context)
        {
            var numbers = context.Numbers;
            var rolled = HealingDice(numbers.Healing, context.Rules)?.Roll(context.Encounter.Roller).Total ?? 0;
            return rolled + numbers.HealingBonus + Potency(context);
        }

        /// <summary>BB-7: the spell's healing dice, with a feat's bigger die if the caster has one for this spell (Healing Hands).</summary>
        public static DiceExpression HealingDice(DiceExpression dice, IEnumerable<FeatSpellRuleData> rules)
        {
            var sides = rules?.Select(r => r.HealingDieSides).DefaultIfEmpty(0).Max() ?? 0;
            return dice == null || sides <= dice.Sides ? dice : new DiceExpression(dice.Count, sides, dice.Modifier);
        }

        /// <summary>The caster's feat rules for this spell.</summary>
        public static IEnumerable<FeatSpellRuleData> RulesFor(Combatant caster, SpellData spell)
        {
            return caster.SpellRules.Where(r => r.Spells.Contains(spell.Id));
        }

        /// <summary>
        /// BB-7: what the caster's feats add once every target is resolved. Sap Life: the caster regains the spell's rank
        /// in HP when it damaged a living creature. Communal Healing: when it healed a single creature, the most
        /// wounded other living ally in range (the caster included) regains the spell's rank in HP.
        /// </summary>
        private static void AfterCasting(CastContext context)
        {
            var caster = context.Caster;
            foreach (var rule in context.Rules)
            {
                if (rule.CasterHealsRankOnDamage && context.DamagedLiving && !caster.Creature.HarmedByVitality && !caster.Creature.IsDead)
                {
                    var healed = caster.Creature.Heal(context.Rank);
                    context.Details.Add($"{caster.Name}: regains {healed} HP from the life drawn out.");
                }

                if (rule.AnotherHealsRank && context.Numbers.Area == null && context.Healed.Count == 1)
                {
                    var range = RangeFeet(context.Spell, context.Numbers);
                    var other = context.Encounter.Combatants
                        .Where(c => c != context.Healed[0] && !c.IsRemoved && !caster.IsFoeOf(c) && !c.Creature.HarmedByVitality && c.Creature.HitPoints < c.Creature.MaxHitPoints)
                        .Where(c => c == caster || CombatGeometry.InReach(caster, c, range))
                        .OrderBy(c => c.HitPointFraction)
                        .FirstOrDefault();
                    if (other != null)
                    {
                        var healed = other.Creature.Heal(context.Rank);
                        context.Details.Add($"{other.Name}: heals {healed} HP as well.");
                        context.Encounter.Log.Float(other, $"+{healed} HP", FloatingTextKind.Heal);
                    }
                }
            }
        }

        /// <summary>Sorcerous Potency: a sorcerer's slot spells add their rank to damage or healing.</summary>
        private static int Potency(CastContext context)
        {
            return context.Caster.Features.Contains(SorcerousPotencyFeature)
                ? SorcerousPotency.Bonus(context.Rank, context.Option.Kind == SpellSourceKind.SpontaneousSlot || context.Option.Kind == SpellSourceKind.PreparedSlot)
                : 0;
        }

        /// <summary>
        /// U-1: Vance's Devoted move, The Exact Figure (free action, once per fight): as he casts a spell that calls for
        /// a save, every target takes a -2 status penalty to that save. Used on the first such spell with a foe in it.
        /// </summary>
        private static void ExactFigure(CastContext context, IReadOnlyCollection<Combatant> targets)
        {
            var caster = context.Caster;
            if (!caster.Feats.Contains(DevotedMoves.ExactFigureFeatId) || caster.FightUses.Contains(DevotedMoves.ExactFigureFeatId)
                || SaveFor(context.Numbers.Defense) == null || !targets.Any(caster.IsFoeOf))
            {
                return;
            }

            caster.FightUses.Add(DevotedMoves.ExactFigureFeatId);
            context.SaveModifiers.Add(new Modifier("The Exact Figure", -ExactFigurePenalty, ModifierType.Status));
            context.Details.Add($"{caster.Name}: \"Hold still. This is exact.\" (The Exact Figure: -{ExactFigurePenalty} to the save)");
            context.Encounter.Log.Float(caster, "The Exact Figure");
        }

        public const int ExactFigurePenalty = 2;

        /// <summary>A non-basic save's damage: full or double on the listed degrees, none otherwise.</summary>
        private static DamageRollResult ByDegree(SpellEffectData effect, DamageRollResult damage, DegreeOfSuccess save)
        {
            var name = DegreeName(save);
            var factor = effect.DamageDoubleOn.Contains(name) ? 2 : effect.DamageOn.Contains(name) ? 1 : 0;
            var amounts = damage.Amounts.Select(a => new DamageAmount(a.Type, a.BeforeCritical, a.Amount * factor)).ToList();
            return new DamageRollResult(amounts, damage.Rolls, damage.Modifiers, damage.Critical);
        }

        private static DamageRollResult Scale(DamageRollResult damage, DegreeOfSuccess save)
        {
            var amounts = damage.Amounts.Select(a => new DamageAmount(a.Type, a.BeforeCritical, BasicSave.Damage(a.Amount, save))).ToList();
            return new DamageRollResult(amounts, damage.Rolls, damage.Modifiers, damage.Critical);
        }

        /// <summary>Final Sacrifice: the minion is slain and everyone within the burst around it is the spell's target.</summary>
        private static List<Combatant> Sacrifice(CastContext context, Combatant minion, int feet)
        {
            if (minion == null || minion.SummonedBy != context.Caster)
            {
                return new List<Combatant>();
            }

            var around = context.Encounter.Combatants
                .Where(c => c != minion && !c.IsRemoved && CombatGeometry.Distance(minion, c) <= feet + CombatGeometry.ToleranceFeet)
                .ToList();
            if (minion.SummonHolder != null)
            {
                CombatEffects.Remove(context.Caster, minion.SummonHolder);
            }

            minion.IsBanished = true;
            context.Details.Add($"{minion.Name} bursts apart.");
            return around;
        }

        private static string CounteractOn(CastContext context, Combatant target)
        {
            var effect = context.Spell.Effect;
            switch (effect.Counteract)
            {
                case SpellEffectData.CounteractConditions:
                    return Counteract.Conditions(context.Encounter, context.Caster, context.Rank, target, effect.Conditions.Concat(context.Numbers.ExtraConditions).ToList(), context.Spell.Name);
                case SpellEffectData.CounteractDispel:
                    return Counteract.Dispel(context.Encounter, context.Caster, context.Rank, target);
                case SpellEffectData.CounteractFreeMovement:
                    return Counteract.FreeMovement(context.Encounter, context.Caster, context.Rank, target, context.Spell.Name);
                default:
                    var worst = target.Creature.Afflictions.Active.OrderByDescending(a => a.Stage).FirstOrDefault();
                    if (worst == null)
                    {
                        return "no affliction";
                    }

                    return target.Creature.Afflictions.ReduceOnce(worst.Definition.Id, context.Encounter.Roller)
                        ? $"{worst.Definition.Name} eases to stage {worst.Stage}"
                        : $"{worst.Definition.Name} can't be eased further";
            }
        }

        /// <summary>
        /// Telekinetic Maneuver: a spell attack against the target's Reflex DC to trip it, or its Fortitude DC to shove it
        /// 5 feet (10 on a critical success) if it's already prone. A critical failure knocks the caster prone, as the
        /// maneuvers do.
        /// </summary>
        private static string TelekineticManeuver(CastContext context, Combatant target)
        {
            var trip = !target.Creature.Conditions.Has(Rules.Conditions.ConditionCatalog.Prone);
            var save = trip ? StandardStatistics.Reflex : StandardStatistics.Fortitude;
            var modifiers = new List<Modifier>();
            var penalty = MultipleAttackPenalty.AsModifier(context.AttacksBefore, agile: false);
            if (penalty != null)
            {
                modifiers.Add(penalty);
            }

            var attack = context.Caster.Creature.GetStatistic(StandardStatistics.SpellAttack, modifiers);
            var check = CombatEffects.Roll(context.Encounter, context.Caster, attack, target.Creature.GetStatistic(save).Dc, CombatEffects.AttackRoll);
            var text = (trip ? "trip " : "shove ") + CombatLog.DescribeCheck(check, "DC");
            if (check.Degree == DegreeOfSuccess.CriticalFailure)
            {
                context.Caster.Creature.Conditions.Add(Rules.Conditions.ConditionCatalog.Prone);
                return text + $"; {context.Caster.Name} falls prone";
            }

            if (!check.Degree.IsSuccess())
            {
                return text;
            }

            if (trip)
            {
                target.Creature.Conditions.Add(Rules.Conditions.ConditionCatalog.Prone);
                if (check.Degree == DegreeOfSuccess.CriticalSuccess)
                {
                    var taken = target.Creature.TakeDamage(new DamageRoll(Actions.TripAction.CriticalDamage, DamageTypes.Bludgeoning).Roll(context.Encounter.Roller));
                    return text + $"; prone, {taken.Amount} bludgeoning";
                }

                return text + "; prone";
            }

            var feet = Actions.ShoveAction.Push(context.Encounter, context.Caster, target,
                check.Degree == DegreeOfSuccess.CriticalSuccess ? Actions.ShoveAction.CriticalPushFeet : Actions.ShoveAction.PushFeet);
            return text + $"; pushed {feet} ft";
        }

        private static string ApplyOutcome(CastContext context, Combatant target, SpellOutcomeData outcome)
        {
            var value = ValueFor(outcome, context.Numbers);
            if (outcome.Effect != null || outcome.LoseActions > 0)
            {
                return ApplySpecial(context, target, outcome, value);
            }

            if (outcome.ByHighestAttribute)
            {
                var chosen = SpellWards.ConditionForHighestAttribute(target.Creature);
                var hex = new CombatEffect(context.Spell.Name, CombatEffectKind.Condition, context.Caster, value) { ConditionId = chosen, SaveToEnd = outcome.SaveToEnd };
                Time(context, target, hex, outcome.Rounds, outcome.UntilCasterNextTurn);
                return ConditionName(chosen, value);
            }

            if (outcome.Lasting && outcome.Condition != null)
            {
                if (target.Creature.Conditions.ValueOf(outcome.Condition) < Math.Max(1, value))
                {
                    target.Creature.Conditions.SetValue(outcome.Condition, Math.Max(1, value));
                }

                return ConditionName(outcome.Condition, value);
            }

            var effect = outcome.Condition != null
                ? new CombatEffect(context.Spell.Name, CombatEffectKind.Condition, context.Caster, value) { ConditionId = outcome.Condition }
                : new CombatEffect(context.Spell.Name, CombatEffectKind.SpeedPenalty, context.Caster, outcome.SpeedPenalty);
            effect.EndsOnHostileAction = outcome.EndsOnHostileAction;
            effect.SaveToEnd = outcome.SaveToEnd;
            Time(context, target, effect, outcome.Rounds, outcome.UntilCasterNextTurn);
            return outcome.Condition != null ? ConditionName(outcome.Condition, value) : $"−{outcome.SpeedPenalty} ft Speed";
        }

        /// <summary>The effects that aren't conditions: fortune, wards, resistances, extra Strike damage, lost actions.</summary>
        private static string ApplySpecial(CastContext context, Combatant target, SpellOutcomeData outcome, int value)
        {
            var name = context.Spell.Name;
            if (outcome.Effect == null)
            {
                var lose = new CombatEffect(name, CombatEffectKind.LoseActions, context.Caster, outcome.LoseActions);
                Time(context, target, lose, 2, false);
                return $"loses {outcome.LoseActions} action(s) next turn";
            }

            var kind = SpecialKinds[outcome.Effect];
            var type = outcome.DamageType == SpellOutcomeData.ChooseEnergy ? EnergyFoesDeal(context.Encounter, target) : outcome.DamageType;
            var effect = new CombatEffect(name, kind, context.Caster, value)
            {
                RollKinds = outcome.Rolls.ToArray(),
                NextRollOnly = outcome.NextRollOnly,
                IgnoresConcealment = outcome.IgnoresConcealment,
                DamageType = type,
                Dice = outcome.Dice != null ? DiceExpression.Parse(outcome.Dice) : null,
                UnarmedOnly = outcome.UnarmedOnly,
                EndsOnHostileAction = outcome.EndsOnHostileAction,
                Dc = context.Option.Dc ?? context.Caster.Creature.GetStatistic(StandardStatistics.SpellDc).Dc,
            };

            // A new casting of the same spell replaces the old one on this target.
            // (A spell that gives two weaknesses or resistances keeps both: only the same damage type is replaced.)
            foreach (var old in target.Effects.Where(e => e.SpellId == context.Spell.Id && e.Kind == kind && e.DamageType == type).ToList())
            {
                CombatEffects.Remove(target, old);
            }

            Time(context, target, effect, outcome.Rounds, outcome.UntilCasterNextTurn);
            switch (kind)
            {
                case CombatEffectKind.Resistance: return $"resistance {value} to {type}";
                case CombatEffectKind.Weakness: return $"weakness {value} to {type}";
                case CombatEffectKind.StrikeDamage: return $"Strikes deal +{outcome.Dice} {type}";
                case CombatEffectKind.Striking: return outcome.UnarmedOnly ? $"+{value} striking unarmed attacks" : $"+{value} striking weapons";
                case CombatEffectKind.Fortune: return $"rolls twice on {string.Join("/", outcome.Rolls)}";
                case CombatEffectKind.Misfortune: return $"must roll twice (worse) on {string.Join("/", outcome.Rolls)}";
                case CombatEffectKind.Sanctuary: return "warded by sanctuary";
                case CombatEffectKind.SpiritLink: return SpellWards.SpiritTransfer(context.Encounter, context.Caster, target, effect);
                case CombatEffectKind.HealingBonus: return $"+{value} HP from healing spells";
                case CombatEffectKind.HealingHalo: return "a healing halo";
                default: return "sees the invisible";
            }
        }

        private static readonly Dictionary<string, CombatEffectKind> SpecialKinds = new Dictionary<string, CombatEffectKind>
        {
            [SpellOutcomeData.SeeInvisible] = CombatEffectKind.SeeInvisible,
            [SpellOutcomeData.Fortune] = CombatEffectKind.Fortune,
            [SpellOutcomeData.Misfortune] = CombatEffectKind.Misfortune,
            [SpellOutcomeData.Sanctuary] = CombatEffectKind.Sanctuary,
            [SpellOutcomeData.Resistance] = CombatEffectKind.Resistance,
            [SpellOutcomeData.Weakness] = CombatEffectKind.Weakness,
            [SpellOutcomeData.StrikeDamage] = CombatEffectKind.StrikeDamage,
            [SpellOutcomeData.Striking] = CombatEffectKind.Striking,
            [SpellOutcomeData.SpiritLink] = CombatEffectKind.SpiritLink,
            [SpellOutcomeData.HealingBonus] = CombatEffectKind.HealingBonus,
            [SpellOutcomeData.HealingHalo] = CombatEffectKind.HealingHalo,
        };

        public static readonly string[] EnergyTypes = { "fire", "cold", "electricity", "acid", "sonic" };

        /// <summary>Resist Energy's choice: the energy type the target's foes deal most (by their Strikes and spells), else fire.</summary>
        public static string EnergyFoesDeal(Encounter encounter, Combatant target)
        {
            var types = encounter.Combatants.Where(c => !c.IsRemoved && target.IsFoeOf(c))
                .SelectMany(c => c.Weapons.Select(w => w.Profile.DamageType)
                    .Concat(c.Weapons.Where(w => w.Strike != null).SelectMany(w => w.Strike.ExtraDamage.Select(x => x.DamageType)))
                    .Concat(CastSpellAction.For(c).SelectMany(s => s.Spell.Effect?.Damage.Select(d => d.Type) ?? Enumerable.Empty<string>())))
                .Where(t => EnergyTypes.Contains(t))
                .GroupBy(t => t).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
            return types ?? "fire";
        }

        private static string ApplyBonus(CastContext context, Combatant target, SpellBonusData bonus)
        {
            var value = context.Numbers.BonusValue != 0 ? context.Numbers.BonusValue * Math.Sign(bonus.Value == 0 ? 1 : bonus.Value) : bonus.Value;
            if (bonus.Speed != 0)
            {
                Time(context, target, new CombatEffect(context.Spell.Name, CombatEffectKind.SpeedBonus, context.Caster, bonus.Speed), bonus.Rounds, bonus.UntilCasterNextTurn);
            }

            if (bonus.IgnoresDifficultTerrain != null)
            {
                Time(context, target, new CombatEffect(context.Spell.Name, CombatEffectKind.TerrainIgnore, context.Caster) { TerrainIgnore = bonus.IgnoresDifficultTerrain }, bonus.Rounds, bonus.UntilCasterNextTurn);
            }

            if (value == 0)
            {
                var parts = new[] { bonus.Speed != 0 ? $"+{bonus.Speed} ft Speed" : null, bonus.IgnoresDifficultTerrain != null ? "ignores difficult terrain" : null }.Where(p => p != null).ToList();
                return parts.Count > 0 ? string.Join(", ", parts) : null;
            }

            var type = bonus.Type == "item" ? ModifierType.Item : bonus.Type == "circumstance" ? ModifierType.Circumstance : ModifierType.Status;
            var modifier = new Modifier(context.Spell.Name, value, type, bonus.Targets);
            var held = new CombatEffect(context.Spell.Name, CombatEffectKind.Modifier, context.Caster) { Bonus = modifier, NextRollOnly = bonus.NextRollOnly, RollKinds = bonus.Targets.ToArray() };
            Time(context, target, held, bonus.Rounds, bonus.UntilCasterNextTurn);
            return $"{value:+0;-0} {bonus.Type} to {string.Join(", ", bonus.Targets)}";
        }

        /// <summary>Sets how long an effect lasts: sustained spells run on the caster's turns; others for rounds or the spell's duration.</summary>
        private static void Time(CastContext context, Combatant target, CombatEffect effect, int rounds, bool untilCasterNextTurn)
        {
            effect.SpellId = context.Spell.Id;
            effect.SpellRank = context.Rank;
            if (effect.Dc == 0)
            {
                effect.Dc = context.Option.Dc ?? (context.Caster.Creature.SpellcastingAttribute != null ? context.Caster.Creature.GetStatistic(StandardStatistics.SpellDc).Dc : 0);
            }
            if (untilCasterNextTurn)
            {
                effect.UntilStartOfNextTurn(context.Caster);
            }
            else if (context.Spell.Sustained && rounds == 0)
            {
                effect.UntilEndOfTurn(context.Encounter, context.Caster, next: true);
                context.Active.Effects.Add((target, effect));
            }
            else
            {
                var spellRounds = (context.Spell.DurationSeconds ?? 0) / SecondsPerRound;
                var lasting = rounds > 0 ? rounds : Math.Max(1, spellRounds);
                if (context.Caster.IsFoeOf(target))
                {
                    // A-4, Unwavering Mien: a foe's mental effect lasting 2 rounds or more is 1 round shorter.
                    lasting = SaveTraits.MentalRounds(target, context.Spell.Traits, lasting);
                }

                effect.ForRounds(target, lasting);
            }

            context.Encounter.AddEffect(target, effect);
        }

        private static int ValueFor(SpellOutcomeData outcome, SpellNumbers numbers) => outcome.Value <= 0 ? outcome.Value : (numbers.BonusValue != 0 ? numbers.BonusValue : outcome.Value) + numbers.ValueIncrease;

        private static string SaveFor(string defense)
        {
            if (defense == null)
            {
                return null;
            }

            var save = defense.StartsWith("basic ", StringComparison.Ordinal) ? defense.Substring(6) : defense;
            return save == StandardStatistics.Fortitude || save == StandardStatistics.Reflex || save == StandardStatistics.Will ? save : null;
        }

        public static string DegreeName(DegreeOfSuccess degree)
        {
            switch (degree)
            {
                case DegreeOfSuccess.CriticalSuccess:
                    return "criticalSuccess";
                case DegreeOfSuccess.Success:
                    return "success";
                case DegreeOfSuccess.Failure:
                    return "failure";
                default:
                    return "criticalFailure";
            }
        }

        private static string FloatText(DegreeOfSuccess? degree, bool isAttack, int dealt, string type, List<string> extra)
        {
            string head;
            if (degree == null)
            {
                head = null;
            }
            else if (isAttack)
            {
                head = degree == DegreeOfSuccess.CriticalSuccess ? "Critical hit!" : degree.Value.IsSuccess() ? "Hit!" : "Miss";
            }
            else
            {
                head = degree == DegreeOfSuccess.CriticalSuccess ? "Crit saved" : degree == DegreeOfSuccess.Success ? "Saved" : degree == DegreeOfSuccess.Failure ? "Failed" : "Crit failed";
            }

            var parts = new List<string>();
            if (dealt > 0)
            {
                parts.Add($"{dealt} {type}");
            }

            parts.AddRange(extra);
            var tail = string.Join(", ", parts);
            return head == null ? tail : tail.Length == 0 ? head : $"{head}: {tail}";
        }

        private static FloatingTextKind FloatKind(DegreeOfSuccess? degree, bool isAttack, int dealt, List<string> extra)
        {
            if (dealt == 0 && extra.Any(e => e.EndsWith(" HP")))
            {
                return FloatingTextKind.Heal;
            }

            if (degree == null)
            {
                return FloatingTextKind.Info;
            }

            var good = isAttack ? degree.Value.IsSuccess() : !degree.Value.IsSuccess();
            var crit = degree == DegreeOfSuccess.CriticalSuccess ? isAttack : degree == DegreeOfSuccess.CriticalFailure;
            return !good ? FloatingTextKind.Miss : crit ? FloatingTextKind.CriticalHit : FloatingTextKind.Hit;
        }

        private static string ConditionName(string id, int value)
        {
            var name = id.Substring(id.IndexOf('.') + 1).Replace('-', ' ');
            name = char.ToUpperInvariant(name[0]) + name.Substring(1);
            return value > 0 ? $"{name} {value}" : name;
        }

        private static string RankNote(SpellData spell, int rank)
        {
            if (spell.IsCantrip || spell.IsFocus)
            {
                return string.Empty;
            }

            return rank > spell.Rank ? $" (heightened to rank {rank})" : string.Empty;
        }

        private static string Capitalize(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

        private sealed class CastContext
        {
            public CastContext(Encounter encounter, Combatant caster, SpellData spell, SpellCastOption option, int rank, SpellNumbers numbers, List<string> details)
            {
                Encounter = encounter;
                Caster = caster;
                Spell = spell;
                Option = option;
                Rank = rank;
                Numbers = numbers;
                Details = details;
                Active = new ActiveSpell(spell, rank);
                Rules = RulesFor(caster, spell).ToList();
            }

            /// <summary>BB-7: the caster's feat rules for this spell (Healing Hands, Sap Life...).</summary>
            public List<FeatSpellRuleData> Rules { get; }

            /// <summary>BB-7: the casting harmed at least one living creature other than the caster.</summary>
            public bool DamagedLiving { get; set; }

            /// <summary>BB-7: the creatures this casting healed.</summary>
            public List<Combatant> Healed { get; } = new List<Combatant>();

            public Encounter Encounter { get; }

            public Combatant Caster { get; }

            public SpellData Spell { get; }

            public SpellCastOption Option { get; }

            public int Rank { get; }

            public SpellNumbers Numbers { get; }

            public List<string> Details { get; }

            public ActiveSpell Active { get; }

            public int AttacksBefore { get; set; }

            /// <summary>U-1: extra modifiers to every target's save against this casting (The Exact Figure).</summary>
            public List<Modifier> SaveModifiers { get; } = new List<Modifier>();

            public DamageRollResult SharedDamage { get; set; }

            public int? SharedHealing { get; set; }
        }
    }
}
