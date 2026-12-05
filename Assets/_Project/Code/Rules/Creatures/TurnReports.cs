using System.Collections.Generic;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;

namespace Crpg.Rules.Creatures
{
    /// <summary>Numbers for dying and persistent damage.</summary>
    public static class DyingRules
    {
        public const int BaseDeathThreshold = 4;
        public const int RecoveryCheckBaseDc = 10;
        public const int PersistentDamageFlatCheckDc = 15;

        /// <summary>How much a recovery check changes the dying value.</summary>
        public static int RecoveryChange(DegreeOfSuccess degree)
        {
            switch (degree)
            {
                case DegreeOfSuccess.CriticalSuccess: return -2;
                case DegreeOfSuccess.Success: return -1;
                case DegreeOfSuccess.Failure: return 1;
                default: return 2;
            }
        }
    }

    public sealed class TurnStartReport
    {
        public TurnStartReport(CheckResult recoveryCheck, int actionsLost, int extraActions)
        {
            RecoveryCheck = recoveryCheck;
            ActionsLost = actionsLost;
            ExtraActions = extraActions;
        }

        /// <summary>The recovery check, if the creature was dying; otherwise null.</summary>
        public CheckResult RecoveryCheck { get; }

        public int ActionsLost { get; }

        public int ExtraActions { get; }
    }

    public sealed class PersistentDamageTick
    {
        public PersistentDamageTick(string damageType, DiceRollResult roll, int damageTaken, CheckResult flatCheck, bool ended)
        {
            DamageType = damageType;
            Roll = roll;
            DamageTaken = damageTaken;
            FlatCheck = flatCheck;
            Ended = ended;
        }

        public string DamageType { get; }

        public DiceRollResult Roll { get; }

        /// <summary>Damage after resistances and weaknesses.</summary>
        public int DamageTaken { get; }

        public CheckResult FlatCheck { get; }

        public bool Ended { get; }
    }

    public sealed class TurnEndReport
    {
        public TurnEndReport(IReadOnlyList<PersistentDamageTick> persistentDamage)
        {
            PersistentDamage = persistentDamage;
        }

        public IReadOnlyList<PersistentDamageTick> PersistentDamage { get; }
    }
}
