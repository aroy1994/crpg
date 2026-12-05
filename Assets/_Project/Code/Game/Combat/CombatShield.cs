using System;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// A shield in a fight: its AC bonus when raised, and the Hardness and Hit Points Shield Block wears down. At or
    /// below its Broken Threshold it's broken and gives no bonus (Player Core, Broken); at 0 HP it's destroyed.
    /// </summary>
    public sealed class CombatShield
    {
        public CombatShield(string itemId, string name, int acBonus, int hardness, int maxHitPoints, int breakThreshold)
        {
            ItemId = itemId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            AcBonus = acBonus;
            Hardness = hardness;
            MaxHitPoints = maxHitPoints;
            BreakThreshold = breakThreshold;
            HitPoints = maxHitPoints;
        }

        public string ItemId { get; }

        public string Name { get; }

        public int AcBonus { get; }

        public int Hardness { get; }

        public int MaxHitPoints { get; }

        public int BreakThreshold { get; }

        public int HitPoints { get; private set; }

        public bool IsBroken => HitPoints <= BreakThreshold;

        public bool IsDestroyed => HitPoints <= 0;

        /// <summary>Damage taken so far (kept on the item between fights).</summary>
        public int Damage
        {
            get => MaxHitPoints - HitPoints;
            set => HitPoints = Math.Max(0, Math.Min(MaxHitPoints, MaxHitPoints - value));
        }

        public void TakeDamage(int amount)
        {
            HitPoints = Math.Max(0, HitPoints - Math.Max(0, amount));
        }
    }
}
