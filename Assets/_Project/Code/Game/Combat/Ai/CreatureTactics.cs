using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Movement;
using Crpg.Game.Spells;

namespace Crpg.Game.Combat.Ai
{
    /// <summary>
    /// When a creature's own abilities beat a plain Strike: turning an aura on, Hunt Prey, healing itself or an ally,
    /// a save effect or spell that catches several foes, a damaging spell at range, a special Strike, Grab right after a
    /// hit, Sudden Charge to close in, and raising a shield with a spare action. Each rule is simple and readable; the
    /// brain asks these first and falls back to its usual Strike-and-move plan.
    /// </summary>
    public static class CreatureTactics
    {
        /// <summary>Heal someone at or below this fraction of their HP.</summary>
        public const float HealAtFraction = 0.5f;

        /// <summary>Things to do before deciding on a Strike or a move this action.</summary>
        public static AiDecision Before(Encounter encounter, Combatant self, Combatant target)
        {
            var actions = self.Creature.Turn.ActionsRemaining;
            var special = CreatureActions.For(encounter, self).ToList();

            // Grab straight after a hit.
            foreach (var grab in special.OfType<GrabAction>())
            {
                var last = self.Abilities.LastHit;
                if (last.HasValue && grab.WhyNot(encounter, self, ActionTarget.For(last.Value.Target)) == null)
                {
                    return AiDecision.Use(grab, ActionTarget.For(last.Value.Target), $"grabs {last.Value.Target.Name}");
                }
            }

            // An aura that has to be started: start it once foes are near.
            foreach (var aura in special.OfType<AuraOnAction>())
            {
                if (aura.WhyNot(encounter, self, ActionTarget.None) == null && aura.Cost(encounter, self, ActionTarget.None) <= actions
                    && encounter.FoesOf(self).Any(f => f.CanFight && CombatGeometry.Distance(self, f) <= aura.Ability.Aura.RadiusFeet))
                {
                    return AiDecision.Use(aura, ActionTarget.None, $"begins its {aura.Ability.Name}");
                }
            }

            // Hunt Prey on the foe it means to fight, while it still has actions to use the edge.
            foreach (var hunt in special.OfType<HuntPreyAction>())
            {
                if (actions >= 2 && (self.Abilities.Prey == null || self.Abilities.Prey.IsRemoved) && hunt.WhyNot(encounter, self, ActionTarget.For(target)) == null)
                {
                    return AiDecision.Use(hunt, ActionTarget.For(target), $"marks {target.Name} as its prey");
                }
            }

            var casts = special.OfType<CastSpellAction>().Concat(CastSpellAction.For(self).Where(c => c.Option.Kind == SpellSourceKind.Creature)).ToList();
            var heal = BestHeal(encounter, self, casts, actions);
            if (heal != null)
            {
                return heal;
            }

            var buff = SelfBuff(encounter, self, casts, actions);
            if (buff != null)
            {
                return buff;
            }

            var offense = BestOffense(encounter, self, target, casts, actions);
            if (offense != null)
            {
                return offense;
            }

            return SpecialStrike(encounter, self, target, special, actions);
        }

        /// <summary>Sudden Charge when the target is out of reach but within two Strides.</summary>
        public static AiDecision Charge(Encounter encounter, Combatant self, Combatant target)
        {
            if (!self.Feats.Contains(SuddenChargeAction.FeatId) || self.Creature.Turn.ActionsRemaining < 2)
            {
                return null;
            }

            var charge = CombatActions.SuddenCharge;
            return charge.WhyNot(encounter, self, ActionTarget.For(target)) == null ? AiDecision.Use(charge, ActionTarget.For(target), $"charges {target.Name}") : null;
        }

        /// <summary>A spare last action with a shield it hasn't raised: raise it.</summary>
        public static AiDecision RaiseShield(Encounter encounter, Combatant self)
        {
            if (self.Shield == null || self.ShieldRaised || self.Creature.Turn.ActionsRemaining != 1 || CombatActions.RaiseShield.WhyNot(encounter, self, ActionTarget.None) != null)
            {
                return null;
            }

            return AiDecision.Use(CombatActions.RaiseShield, ActionTarget.None, "raises its shield");
        }

        private static bool Harmful(SpellEffectData effect) => effect != null && (effect.Damage.Count > 0 || effect.Outcomes.Count > 0 || effect.Persistent != null || effect.Affliction != null);

        private static bool Fits(Encounter encounter, Combatant self, CastSpellAction cast, ActionTarget target, int actions)
        {
            return cast.IsSupported && cast.Cost(encounter, self, target) <= actions && cast.WhyNot(encounter, self, target) == null;
        }

        /// <summary>Heal the most hurt ally (or itself) at or below half HP.</summary>
        private static AiDecision BestHeal(Encounter encounter, Combatant self, List<CastSpellAction> casts, int actions)
        {
            var hurt = encounter.Combatants.Where(c => !c.IsRemoved && !self.IsFoeOf(c) && c.HitPointFraction <= HealAtFraction && !c.Creature.HarmedByVitality)
                .OrderBy(c => c.HitPointFraction).ToList();
            foreach (var patient in hurt)
            {
                foreach (var cast in casts.Where(c => c.Spell.Effect?.Healing != null).OrderByDescending(c => c.Option.Rank).ThenByDescending(c => c.Actions))
                {
                    var target = cast.TargetKind == ActionTargetKind.None ? ActionTarget.None : ActionTarget.For(patient);
                    if ((cast.TargetKind != ActionTargetKind.None || patient == self) && Fits(encounter, self, cast, target, actions))
                    {
                        return AiDecision.Use(cast, target, $"heals {patient.Name}");
                    }
                }
            }

            return null;
        }

        /// <summary>A protective spell or ability on itself that isn't already running (mystic armor, Zealous Frenzy, Cower when badly hurt).</summary>
        private static AiDecision SelfBuff(Encounter encounter, Combatant self, List<CastSpellAction> casts, int actions)
        {
            foreach (var cast in casts.Where(c => c.Spell.Effect != null && c.Spell.Effect.Target == SpellEffectData.Self && c.Spell.Effect.Bonuses.Count > 0 && c.Spell.Effect.Healing == null))
            {
                if (self.Effects.Any(e => e.SpellId == cast.Spell.Id) || !Fits(encounter, self, cast, ActionTarget.None, actions))
                {
                    continue;
                }

                // Defensive ones (an AC bonus with an attack penalty: Cower) only when badly hurt; others whenever a foe is close.
                var defensive = cast.Spell.Effect.Bonuses.Any(b => b.Value < 0);
                var close = encounter.FoesOf(self).Any(f => f.CanFight && CombatGeometry.Distance(self, f) <= 30f);
                if ((defensive && self.HitPointFraction <= 0.4f && actions == 1) || (!defensive && close))
                {
                    return AiDecision.Use(cast, ActionTarget.None, $"uses {cast.Spell.Name}");
                }
            }

            return null;
        }

        /// <summary>
        /// The harmful spell or save effect that catches the most foes (and no friends): an area on two or more, or the
        /// last foe standing; a targeted one at a foe it can't Strike right now (or when it has nothing better).
        /// </summary>
        private static AiDecision BestOffense(Encounter encounter, Combatant self, Combatant target, List<CastSpellAction> casts, int actions)
        {
            var foesLeft = encounter.FoesOf(self).Count(f => f.CanFight);
            var inReach = self.MeleeWeapon != null && CombatGeometry.InReach(self, target, self.MeleeWeapon);
            AiDecision best = null;
            var bestScore = 0f;
            foreach (var cast in casts.Where(c => Harmful(c.Spell.Effect)))
            {
                var aim = cast.TargetKind == ActionTargetKind.None ? ActionTarget.None : cast.TargetKind == ActionTargetKind.Ground ? ActionTarget.At(target.Position) : ActionTarget.For(target);
                if (!Fits(encounter, self, cast, aim, actions))
                {
                    continue;
                }

                var hit = SpellResolver.Targets(encounter, self, cast.Spell, cast.Numbers, aim).Where(c => !c.IsRemoved).ToList();
                var foes = hit.Count(c => self.IsFoeOf(c) && c.CanFight);
                var friends = hit.Count(c => !self.IsFoeOf(c) && c != self);
                if (foes == 0 || friends > 0)
                {
                    continue;
                }

                var area = cast.Numbers.Area != null;
                var limited = cast.Option.Kind == SpellSourceKind.Ability || (cast.Option.Source is CreatureAbilities.CreatureSpellUse use && use.UsesLeft > 0);
                if (area && foes < 2 && foesLeft > 1 && limited)
                {
                    continue; // save limited area uses for a crowd
                }

                // A targeted spell when it can't Strike from here, or a limited one worth spending.
                if (!area && inReach && !limited)
                {
                    continue;
                }

                var score = foes * 10f + cast.Option.Rank + (cast.Spell.Effect.Damage.Count > 0 ? 3f : 0f) - cast.Actions;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = AiDecision.Use(cast, aim, foes > 1 ? $"uses {cast.Spell.Name} on {foes} foes" : $"uses {cast.Spell.Name} on {target.Name}");
                }
            }

            return best;
        }

        /// <summary>A special Strike in place of a plain one: on the first attack, when it has the actions for it.</summary>
        private static AiDecision SpecialStrike(Encounter encounter, Combatant self, Combatant target, List<ICombatAction> special, int actions)
        {
            if (self.Creature.Turn.AttacksThisTurn > 0)
            {
                return null;
            }

            foreach (var strike in special.OfType<CreatureStrikeAction>().OrderByDescending(s => s.Cost(encounter, self, ActionTarget.For(target))))
            {
                var aim = ActionTarget.For(target);
                if (strike.Cost(encounter, self, aim) <= actions && strike.WhyNot(encounter, self, aim) == null
                    && !(strike.Ability.Activity.GrabOnHit && Grapples.IsHeldBy(target, self)))
                {
                    return AiDecision.Use(strike, aim, $"uses {strike.Name} on {target.Name}");
                }
            }

            return null;
        }
    }
}
