using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Spells;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Modifiers;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>An action whose attacks ignore concealment (Careful Aim): no flat check for a concealed target.</summary>
    public interface IIgnoresConcealment
    {
    }

    /// <summary>The actions a stat-block creature's abilities give it (special Strikes, Grab, Hunt Prey, auras, effects).</summary>
    public static class CreatureActions
    {
        public static IEnumerable<ICombatAction> For(Encounter encounter, Combatant combatant)
        {
            var abilities = combatant.Abilities;
            if (abilities == null)
            {
                yield break;
            }

            foreach (var ability in combatant.StatBlock.Abilities.Where(a => a.Activity != null))
            {
                switch (ability.Activity.Kind)
                {
                    case CreatureActivityData.Strike:
                        yield return new CreatureStrikeAction(ability);
                        break;
                    case CreatureActivityData.Grab:
                        yield return new GrabAction(ability);
                        break;
                    case CreatureActivityData.HuntPrey:
                        yield return new HuntPreyAction(ability);
                        break;
                    case CreatureActivityData.AuraOn:
                        yield return new AuraOnAction(ability);
                        break;
                }
            }

            foreach (var option in abilities.AbilityOptions(encounter.Round))
            {
                yield return new CastSpellAction(option, option.Spell.CastActions.FirstOrDefault());
            }
        }

        /// <summary>The creature's Strike with this name, or its first melee one.</summary>
        public static CombatWeapon WeaponFor(Combatant combatant, string strikeName)
        {
            return strikeName != null ? combatant.Weapons.FirstOrDefault(w => w.Name == strikeName) : combatant.MeleeWeapon;
        }

        public static int Cost(AbilityData ability) => int.TryParse(ability.Actions, out var n) ? n : 1;
    }

    /// <summary>
    /// A special Strike from a stat block: Careful Aim (+1, ignoring concealment and lesser or standard cover), Combat Grab
    /// (grab on a hit), Frenzied Slashes (three Strikes at −2, counted together), Channel Smite (a heal or harm delivered
    /// on a hit, its save failed automatically).
    /// </summary>
    public sealed class CreatureStrikeAction : ICombatAction, ITraitedAction, IIgnoresConcealment
    {
        public CreatureStrikeAction(AbilityData ability)
        {
            Ability = ability;
        }

        public AbilityData Ability { get; }

        private CreatureActivityData Activity => Ability.Activity;

        public string Id => "action.creature-strike:" + Ability.Name;

        public string Name => Ability.Name;

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        public bool IsAttack => true;

        public bool IsManipulate => false;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => CreatureActions.Cost(Ability);

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var weapon = CreatureActions.WeaponFor(actor, Activity.StrikeName);
            if (weapon == null)
            {
                return "No Strike for it.";
            }

            if (!actor.Abilities.CanUse(Ability, encounter.Round))
            {
                return $"{Ability.Name} isn't available again yet.";
            }

            if (Activity.SpendsSpell.Count > 0 && SmiteSpell(actor, target.Creature) == null)
            {
                return "No heal or harm spell left to channel.";
            }

            return new StrikeAction(weapon).WhyNot(encounter, actor, target);
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var weapon = CreatureActions.WeaponFor(actor, Activity.StrikeName);
            var foe = target.Creature;
            actor.Abilities.MarkUsed(Ability, encounter.Round);
            encounter.Log.Float(actor, Ability.Name);
            var bonus = Activity.AttackBonus != 0 ? new Modifier(Ability.Name, Activity.AttackBonus, Activity.AttackBonus > 0 ? ModifierType.Circumstance : ModifierType.Untyped) : null;
            var counted = Activity.StrikeCount > 1;
            ActionOutcome last = null;
            for (var i = 0; i < Activity.StrikeCount && !foe.IsRemoved && actor.CanFight; i++)
            {
                last = new CreatureStrike(weapon, Ability.Name, !counted, bonus, Activity.IgnoresCover).Execute(encounter, actor, target);
                var hit = last.Strike != null && last.Strike.Degree.IsSuccess();
                if (hit && Activity.GrabOnHit && !foe.IsRemoved)
                {
                    Grapples.Hold(encounter, actor, foe, ConditionCatalog.Grabbed);
                    encounter.Log.Add($"{foe.Name} is grabbed until the end of {actor.Name}'s next turn.");
                }

                if (hit && Activity.SpendsSpell.Count > 0 && !foe.IsRemoved)
                {
                    Smite(encounter, actor, foe, last.Strike.Degree);
                }
            }

            if (counted)
            {
                actor.Creature.Turn.RecordAttack(Activity.StrikeCount);
            }

            foreach (var condition in Activity.SelfConditionsAfter)
            {
                var effect = new CombatEffect(Ability.Name, CombatEffectKind.Condition, actor, condition.Value) { ConditionId = condition.Id };
                encounter.AddEffect(actor, effect.UntilStartOfNextTurn(actor));
            }

            return last ?? new ActionOutcome($"{actor.Name} uses {Ability.Name}.");
        }

        /// <summary>The heal or harm it can channel: harm against the living, heal against the undead.</summary>
        private SpellCastOption SmiteSpell(Combatant actor, Combatant foe)
        {
            var undead = foe?.Creature.HarmedByVitality == true;
            return actor.Abilities.CastOptions()
                .Where(o => Activity.SpendsSpell.Contains(o.Spell.Id) && (o.Spell.Effect?.HealingHarms == "undead") == undead)
                .OrderBy(o => o.Rank).LastOrDefault();
        }

        /// <summary>Channel Smite: the 1-action version of the spell, its save an automatic failure (critical failure on a critical hit).</summary>
        private void Smite(Encounter encounter, Combatant actor, Combatant foe, DegreeOfSuccess hit)
        {
            var spell = SmiteSpell(actor, foe);
            if (spell == null)
            {
                return;
            }

            actor.Abilities.Spend(spell, encounter.Round);
            spell.ForcedDegree = hit == DegreeOfSuccess.CriticalSuccess ? DegreeOfSuccess.CriticalFailure : DegreeOfSuccess.Failure;
            SpellResolver.Affect(encounter, actor, spell, new[] { foe }, $"{actor.Name} channels {spell.Spell.Name} through the blow.");
        }
    }

    /// <summary>A Strike inside a creature's special action: its own name, attack bonus and cover rules.</summary>
    public sealed class CreatureStrike : FeatStrike
    {
        private readonly bool _ignoresCover;

        public CreatureStrike(CombatWeapon weapon, string name, bool countsTowardPenalty, Modifier attackModifier, bool ignoresCover)
            : base(weapon, name, countsTowardPenalty, attackModifier)
        {
            _ignoresCover = ignoresCover;
        }

        /// <summary>Careful Aim: no lesser or standard cover, and greater cover counts as standard.</summary>
        protected override CoverLevel AdjustCover(CoverLevel cover)
        {
            if (!_ignoresCover)
            {
                return cover;
            }

            return cover == CoverLevel.Greater ? CoverLevel.Standard : CoverLevel.None;
        }
    }

    /// <summary>Grab (Monster Core, 1 action): right after a hit with the named Strike, the target is grabbed.</summary>
    public sealed class GrabAction : ICombatAction, ITraitedAction
    {
        public GrabAction(AbilityData ability)
        {
            Ability = ability;
        }

        public AbilityData Ability { get; }

        public string Id => "action.grab:" + Ability.Name;

        public string Name => Ability.Name;

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        public bool IsAttack => true;

        public bool IsManipulate => false;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var last = actor.Abilities?.LastHit;
            var foe = target.Creature;
            if (foe == null || last == null || last.Value.Target != foe || last.Value.Round != encounter.Round || last.Value.ActionsLeft != actor.Creature.Turn.ActionsRemaining
                || (Ability.Activity.StrikeName != null && last.Value.Weapon != Ability.Activity.StrikeName))
            {
                return "Only right after a hit on that creature.";
            }

            return Grapples.IsHeldBy(foe, actor) ? $"{foe.Name} is already grabbed." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            Grapples.Hold(encounter, actor, target.Creature, ConditionCatalog.Grabbed);
            var summary = $"{actor.Name} grabs {target.Creature.Name}.";
            encounter.Log.Add(summary);
            encounter.Log.Float(target.Creature, "Grabbed");
            return new ActionOutcome(summary);
        }
    }

    /// <summary>Hunt Prey (1 action, concentrate): designates a foe it can see as its prey.</summary>
    public sealed class HuntPreyAction : ICombatAction
    {
        public HuntPreyAction(AbilityData ability)
        {
            Ability = ability;
        }

        public AbilityData Ability { get; }

        public string Id => "action.hunt-prey";

        public string Name => Ability.Name;

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var foe = target.Creature;
            if (foe == null || foe.IsRemoved || !actor.IsFoeOf(foe))
            {
                return "Choose a foe.";
            }

            return actor.Abilities.Prey == foe ? $"{foe.Name} is already its prey." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            actor.Abilities.Prey = target.Creature;
            var summary = $"{actor.Name} marks {target.Creature.Name} as its prey.";
            encounter.Log.Add(summary);
            return new ActionOutcome(summary);
        }
    }

    /// <summary>Starts an aura that has to be switched on (a grothlut's Piteous Moan).</summary>
    public sealed class AuraOnAction : ICombatAction
    {
        public AuraOnAction(AbilityData ability)
        {
            Ability = ability;
        }

        public AbilityData Ability { get; }

        public string Id => "action.aura:" + Ability.Name;

        public string Name => Ability.Name;

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => CreatureActions.Cost(Ability);

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target) => actor.Abilities.AurasOn.Contains(Ability) ? $"{Ability.Name} is already going." : null;

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            actor.Abilities.AurasOn.Add(Ability);
            var summary = $"{actor.Name} begins its {Ability.Name}.";
            encounter.Log.Add(summary);
            encounter.Log.Float(actor, Ability.Name);

            // Everyone already in the aura is affected now, as if they'd started their turn in it.
            foreach (var creature in encounter.Combatants.Where(c => c != actor && !c.IsRemoved).ToList())
            {
                encounter.AurasInside.Remove(creature);
                CreatureHooks.AfterAction(encounter, creature);
            }

            return new ActionOutcome(summary);
        }
    }
}
