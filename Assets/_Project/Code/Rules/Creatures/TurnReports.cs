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

        /// <summary>One hit dealing at least this many times max HP kills outright.</summary>
        public const int MassiveDamageMultiplier = 2;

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

namespace Crpg.Rules.Creatures
{
    /// <summary>What happened when a creature took damage.</summary>
    public sealed class DamageTaken
    {
        public DamageTaken(int amount)
        {
            Amount = amount;
        }

        /// <summary>Damage after defenses.</summary>
        public int Amount { get; }

        public int AbsorbedByTemporaryHitPoints { get; internal set; }

        public int HitPointsLost { get; internal set; }

        public bool Killed { get; internal set; }

        /// <summary>It would have fallen but was healed first (Responsive Recovery).</summary>
        public bool Saved { get; internal set; }

        /// <summary>Damage soaked by Hardness (construct armor).</summary>
        public int Hardness { get; internal set; }

        /// <summary>This damage broke the creature's construct armor.</summary>
        public bool ArmorBroke { get; internal set; }

        /// <summary>Per-type breakdown of defenses, when the damage came from a roll.</summary>
        public System.Collections.Generic.IReadOnlyList<Crpg.Rules.Damage.DamageTypeOutcome> ByType { get; internal set; }
    }
}
