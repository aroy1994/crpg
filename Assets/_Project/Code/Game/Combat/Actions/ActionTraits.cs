using Crpg.Game.Combat.Spells;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>An action that says itself whether it has the attack or manipulate trait.</summary>
    public interface ITraitedAction
    {
        bool IsAttack { get; }

        bool IsManipulate { get; }
    }

    /// <summary>
    /// The two action traits conditions care about: restrained forbids attack and manipulate actions, and grabbed puts
    /// a flat check on manipulate ones. Older actions are classified here so they don't each need changing.
    /// </summary>
    public static class ActionTraits
    {
        public const string AttackTrait = "trait.attack";
        public const string ManipulateTrait = "trait.manipulate";

        public static bool IsAttack(ICombatAction action)
        {
            switch (action)
            {
                case ITraitedAction traited: return traited.IsAttack;
                case StrikeAction _: return true;
                case CastSpellAction cast: return cast.Spell.Traits.Contains(AttackTrait);
                default: return false;
            }
        }

        public const string MoveTrait = "trait.move";
        public const string MentalTrait = "trait.mental";

        /// <summary>A-3: actions with the move trait (all a fleeing creature may do, besides breaking free).</summary>
        public static bool IsMove(ICombatAction action)
        {
            switch (action)
            {
                case StrideAction _:
                case StepAction _:
                case CrawlAction _:
                case StandAction _:
                case SneakAction _:
                case SlipAwayAction _:
                case GrantedStrideAction _:
                case FollowShoveAction _:
                    return true;
                case CastSpellAction cast: return cast.Spell.Traits.Contains(MoveTrait);
                default: return false;
            }
        }

        /// <summary>
        /// A-3: purely mental actions, all a paralyzed creature may do: Recall Knowledge, or a mental action with no
        /// attack, manipulate or move trait (casting nearly always has manipulate, so spells rarely qualify).
        /// </summary>
        public static bool IsPurelyMental(ICombatAction action)
        {
            if (action is RecallKnowledgeAction)
            {
                return true;
            }

            return action is CastSpellAction cast && cast.Spell.Traits.Contains(MentalTrait) && !IsAttack(action) && !IsManipulate(action) && !IsMove(action);
        }

        public static bool IsManipulate(ICombatAction action)
        {
            switch (action)
            {
                case ITraitedAction traited: return traited.IsManipulate;
                case CastSpellAction cast: return cast.Spell.Traits.Contains(ManipulateTrait);
                case AdministerFirstAidAction _:
                case BattleMedicineAction _:
                case UseHealingItemAction _:
                    return true;
                default: return false;
            }
        }
    }
}
