using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>The actions a combatant has available, built from its gear and feats.</summary>
    public static class CombatActions
    {
        public static readonly StrideAction Stride = new StrideAction();
        public static readonly StepAction Step = new StepAction();
        public static readonly RaiseShieldAction RaiseShield = new RaiseShieldAction();
        public static readonly DemoralizeAction Demoralize = new DemoralizeAction();
        public static readonly TakeCoverAction TakeCover = new TakeCoverAction();
        public static readonly AdministerFirstAidAction FirstAid = new AdministerFirstAidAction();

        public static IReadOnlyList<StrikeAction> StrikesFor(Combatant combatant)
        {
            return combatant.Weapons.Select(w => new StrikeAction(w)).ToList();
        }

        /// <summary>Everything to show on the action bar, in a sensible order.</summary>
        public static IReadOnlyList<ICombatAction> For(Combatant combatant)
        {
            var actions = new List<ICombatAction> { Stride, Step };
            actions.AddRange(StrikesFor(combatant));
            if (combatant.Feats.Contains(ViciousSwingAction.FeatId) && combatant.MeleeWeapon != null)
            {
                actions.Add(new ViciousSwingAction(combatant.MeleeWeapon));
            }

            if (combatant.ShieldBonus > 0)
            {
                actions.Add(RaiseShield);
            }

            actions.Add(TakeCover);
            actions.Add(Demoralize);
            if (combatant.HasHealersToolkit)
            {
                actions.Add(FirstAid);
            }

            return actions;
        }
    }
}
