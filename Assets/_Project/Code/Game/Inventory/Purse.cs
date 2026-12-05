using System;
using System.Collections.Generic;

namespace Crpg.Game.Inventory
{
    /// <summary>
    /// Party money, kept in copper. 10 cp = 1 sp, 10 sp = 1 gp, 10 gp = 1 pp (Player Core). Shown broken down into
    /// coins, largest first.
    /// </summary>
    public sealed class Purse
    {
        public const int CopperPerSilver = 10;
        public const int CopperPerGold = 100;
        public const int CopperPerPlatinum = 1000;

        public Purse(int copper = 0)
        {
            if (copper < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(copper));
            }

            Copper = copper;
        }

        public int Copper { get; private set; }

        public event Action Changed;

        public bool CanAfford(int copper) => copper <= Copper;

        public void Add(int copper)
        {
            if (copper < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(copper));
            }

            Copper += copper;
            Changed?.Invoke();
        }

        public bool TrySpend(int copper)
        {
            if (copper < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(copper));
            }

            if (!CanAfford(copper))
            {
                return false;
            }

            Copper -= copper;
            Changed?.Invoke();
            return true;
        }

        public override string ToString() => Format(Copper);

        /// <summary>"12 gp 3 sp" style; platinum shown from 10 gp up (a pile of gold is easier to read as pp).</summary>
        public static string Format(int copper)
        {
            if (copper == 0)
            {
                return "0 cp";
            }

            var parts = new List<string>();
            var pp = copper / CopperPerPlatinum;
            var gp = copper % CopperPerPlatinum / CopperPerGold;
            var sp = copper % CopperPerGold / CopperPerSilver;
            var cp = copper % CopperPerSilver;
            if (pp > 0)
            {
                parts.Add($"{pp} pp");
            }

            if (gp > 0)
            {
                parts.Add($"{gp} gp");
            }

            if (sp > 0)
            {
                parts.Add($"{sp} sp");
            }

            if (cp > 0)
            {
                parts.Add($"{cp} cp");
            }

            return string.Join(" ", parts);
        }
    }
}
