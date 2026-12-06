using Crpg.Data;
using Crpg.Game.Combat.Reactions;
using Crpg.Game.Healing;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>Shared checks for actions done to yourself or an adjacent ally.</summary>
    internal static class Touch
    {
        public static string WhyNot(Combatant actor, Combatant patient)
        {
            if (patient == null || !patient.IsOnTeamOf(actor) || patient.IsRemoved)
            {
                return "Pick yourself or an ally.";
            }

            if (patient.Creature.IsDead)
            {
                return $"{patient.Name} is dead.";
            }

            return patient == actor || CombatGeometry.Distance(actor, patient) <= CombatGeometry.SpaceFeet + CombatGeometry.HalfSpace + CombatGeometry.ToleranceFeet
                ? null
                : "Move next to them first.";
        }

        /// <summary>A manipulate action can draw Reactive Strike, and a critical hit disrupts it. True if it was stopped.</summary>
        public static bool Interrupted(Encounter encounter, Combatant actor, Combatant patient, string what)
        {
            var trigger = encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Manipulate, actor, patient));
            if (trigger.Disrupted || trigger.ActorStopped)
            {
                encounter.Log.Add($"{actor.Name}'s {what} is interrupted.");
                return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Battle Medicine (general skill feat 1): 1 action, manipulate, a healer's toolkit; you or an adjacent ally. The Treat
    /// Wounds check and healing (the tier with the best average is used), but wounded stays. The patient can't get
    /// your Battle Medicine again for a day. (Player Core gives no range; adjacent, like First Aid, is our reading.)
    /// </summary>
    public sealed class BattleMedicineAction : ICombatAction
    {
        public string Id => "action.battle-medicine";

        public string Name => "Battle Medicine";

        public ActionTargetKind TargetKind => ActionTargetKind.Ally;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (!actor.HasHealersToolkit || !(actor.Creature is Character))
            {
                return "Needs a healer's toolkit.";
            }

            var patient = target.Creature;
            var touch = Touch.WhyNot(actor, patient);
            if (touch != null)
            {
                return touch;
            }

            if (patient.BattleMedicineFrom.Contains(actor.Id))
            {
                return $"{patient.Name} has had {actor.Name}'s Battle Medicine today.";
            }

            return patient.Creature.HitPoints < patient.Creature.MaxHitPoints ? null : $"{patient.Name} isn't hurt.";
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var patient = target.Creature;
            if (Touch.Interrupted(encounter, actor, patient, Name))
            {
                return new ActionOutcome($"{actor.Name}'s {Name} is interrupted.");
            }

            // Natural Medicine covers Treat Wounds only, so this is always Medicine.
            var healer = (Character)actor.Creature;
            var tier = Medicine.BestTier(healer, Medicine.MedicineSkill);
            var result = Medicine.Roll(encounter.Roller, healer, Medicine.MedicineSkill, tier);
            var change = Medicine.Apply(result, patient.Creature, endsWounded: false);
            patient.BattleMedicineFrom.Add(actor.Id);
            encounter.Log.Float(patient, change > 0 ? $"+{change} HP" : change < 0 ? $"-{-change} HP" : "No effect", change > 0 ? FloatingTextKind.Heal : FloatingTextKind.Info);
            var effect = change > 0 ? $"{patient.Name} regains {change} HP" : change < 0 ? $"{patient.Name} takes {-change} damage" : "no effect";
            var summary = $"{actor.Name} uses Battle Medicine on {patient.Name}: {CombatLog.DescribeDegree(result.Check.Degree)}, {effect}.";
            encounter.Log.Add(summary, "Medicine: " + CombatLog.DescribeCheck(result.Check, $"DC ({tier})"));
            encounter.CheckForEnd();
            return new ActionOutcome(summary);
        }
    }

    /// <summary>
    /// Drink a potion or elixir (healing, or an elixir's timed bonuses), or give it to an adjacent ally: 2 actions in
    /// combat (Interact to draw it, then the 1-action manipulate activation). Can be disrupted like any manipulate action.
    /// </summary>
    public sealed class UseHealingItemAction : ICombatAction
    {
        public const int DrawActions = 1;

        public UseHealingItemAction(ConsumableData item)
        {
            Item = item;
        }

        public ConsumableData Item { get; }

        public string Id => "action.use-item:" + Item.Id;

        public string Name => Item.Name;

        public ActionTargetKind TargetKind => ActionTargetKind.Ally;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => DrawActions + 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (actor.Pack.Count(Item.Id) <= 0)
            {
                return $"No {Item.Name} left.";
            }

            if (Item.Elixir != null && target.Creature != null && !(target.Creature.Creature is Character))
            {
                return "Only party members can use elixirs here.";
            }

            return Touch.WhyNot(actor, target.Creature);
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var patient = target.Creature;
            if (Touch.Interrupted(encounter, actor, patient, Item.Name))
            {
                return new ActionOutcome($"{actor.Name} doesn't get to use the {Item.Name}.");
            }

            actor.Pack.Use(Item.Id);
            var who = patient == actor ? $"{actor.Name} drinks" : $"{actor.Name} gives {patient.Name}";
            if (Item.Elixir != null)
            {
                patient.Buffs = patient.Buffs ?? new Characters.TimedBuffs((Character)patient.Creature);
                var line = patient.Buffs.Drink(Item, encounter.Now());
                encounter.Log.Float(patient, Item.Name);
                var drank = $"{who} a {Item.Name}. {line}";
                encounter.Log.Add(drank);
                encounter.CheckForEnd();
                return new ActionOutcome(drank);
            }

            var rolled = DiceExpression.Parse(Item.Healing).Roll(encounter.Roller).Total;
            var restored = patient.Creature.Heal(rolled);
            encounter.Log.Float(patient, $"+{restored} HP", FloatingTextKind.Heal);
            var summary = $"{who} a {Item.Name}: {restored} HP.";
            encounter.Log.Add(summary, $"{Item.Healing} = {rolled}");
            encounter.CheckForEnd();
            return new ActionOutcome(summary);
        }
    }
}
