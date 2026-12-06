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
