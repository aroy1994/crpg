using System;
using System.Collections.Generic;

namespace Crpg.Game.Inventory
{
    /// <summary>
    /// Party money, kept in copper. 10 cp = 1 sp, 10 sp = 1 gp, 10 gp = 1 pp (Player Core). Shown broken down into
    /// coins, largest first, under the vale's names (crowns, shillings, pennies, sovereigns).
    /// </summary>
    public sealed class Purse
    {
        public const int CopperPerSilver = 10;
        public const int CopperPerGold = 100;
        public const int CopperPerPlatinum = 1000;

        /// <summary>Amounts below 100 gp are shown in gold rather than platinum.</summary>
        public const int PlatinumShownFrom = 100 * CopperPerGold;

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

        /// <summary>
        /// U-1: shown in the vale's coin names (calendar-coin-customs.md): penny (cp), shilling (sp), crown (gp),
        /// sovereign (pp). PF2e prices are mostly in gold, so sovereigns only appear from 100 crowns up
        /// ("12 sovereigns 3 crowns 4 shillings 5 pennies"). Values stay in copper; this is display only.
        /// </summary>
        public static string Format(int copper)
        {
            if (copper == 0)
            {
                return "0 pennies";
            }

            var parts = new List<string>();
            var pp = copper >= PlatinumShownFrom ? copper / CopperPerPlatinum : 0;
            var gp = (copper - pp * CopperPerPlatinum) / CopperPerGold;
            var sp = copper % CopperPerGold / CopperPerSilver;
            var cp = copper % CopperPerSilver;
            Add(parts, pp, "sovereign", "sovereigns");
            Add(parts, gp, "crown", "crowns");
            Add(parts, sp, "shilling", "shillings");
            Add(parts, cp, "penny", "pennies");
            return string.Join(" ", parts);
        }

        private static void Add(List<string> parts, int count, string one, string many)
        {
            if (count > 0)
            {
                parts.Add($"{count} {(count == 1 ? one : many)}");
            }
        }
    }
}
