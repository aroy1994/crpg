using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Audio
{
    /// <summary>
    /// DD-11: which handling sound goes with which thing: a barrel lid, a drawer, a sack's drawstring, a chest's hinge;
    /// and for what is picked up, coins, glass, paper or metal (else the plain loot sound). Read from model and item
    /// IDs, so new content picks the right sound without code.
    /// </summary>
    public static class Foley
    {
        private static readonly string[] Barrels = { "barrel", "keg", "bucket", "jar", "crock", "pot" };
        private static readonly string[] Drawers = { "desk", "shelf", "cupboard", "drawer", "bench", "table" };
        private static readonly string[] Sacks = { "sack", "satchel", "pack", "pouch", "purse", "basket", "bag", "bedroll", "bundle" };
        private static readonly string[] Glass = { "potion", "bottle", "flask", "vial", "elixir", "oil", "holy-water", "glass" };
        private static readonly string[] Paper = { "letter", "scroll", "book", "note", "map", "ledger", "parchment", "page" };
        private static readonly string[] Gems = { "gem", "-ore", "ore-", "crystal", "jewel", "garnet", "amethyst", "quartz", "opal", "agate" };
        private static readonly string[] StoneDoors = { "elder", "stone door", "vault", "ward", "breach", "sealed" };
        private static readonly string[] CreakingDoors = { "chapel", "gate", "mill", "barn", "lychgate", "crypt", "shed" };
        private static readonly string[] Metal = { "key", "sword", "axe", "mace", "dagger", "spear", "shield", "mail", "iron", "nails", "chain", "lantern", "cup", "tool", "pick" };

        /// <summary>The sound of opening a container made with this model.</summary>
        public static string OpenCue(string model)
        {
            var name = (model ?? string.Empty).ToLowerInvariant();
            if (Barrels.Any(name.Contains))
            {
                return AudioIds.OpenBarrel;
            }

            if (Drawers.Any(name.Contains))
            {
                return AudioIds.OpenDrawer;
            }

            return Sacks.Any(name.Contains) ? AudioIds.OpenSack : AudioIds.Chest;
        }

        /// <summary>The sound of picking these up (coins alone chink; otherwise the first item that has a sound of its own).</summary>
        public static string PickupCue(IEnumerable<string> itemIds, int copper)
        {
            var items = (itemIds ?? Enumerable.Empty<string>()).Select(i => (i ?? string.Empty).ToLowerInvariant()).ToList();
            if (items.Count == 0)
            {
                return copper > 0 ? AudioIds.Coins : AudioIds.Loot;
            }

            foreach (var id in items)
            {
                // QB-9: gems and silver ore click like stones in the hand.
                if (Gems.Any(id.Contains))
                {
                    return AudioIds.PickupGem;
                }

                if (Glass.Any(id.Contains))
                {
                    return AudioIds.PickupGlass;
                }

                if (Paper.Any(id.Contains))
                {
                    return AudioIds.PickupPaper;
                }

                if (Metal.Any(id.Contains))
                {
                    return AudioIds.PickupMetal;
                }
            }

            return AudioIds.Loot;
        }

        /// <summary>
        /// QB-9: the sound of a door by what it is (its name or the place it opens on): Elder Age stone grinds, the
        /// chapel's door and old gates creak on their hinges, any other door opens plainly (<paramref name="plain"/>).
        /// Closing is the close sound for wood and the grind again for stone.
        /// </summary>
        public static string DoorCue(string name, bool closing, string plain)
        {
            var door = (name ?? string.Empty).ToLowerInvariant();
            if (StoneDoors.Any(door.Contains))
            {
                return AudioIds.DoorStone;
            }

            if (closing)
            {
                return AudioIds.DoorClose;
            }

            return CreakingDoors.Any(door.Contains) ? AudioIds.DoorCreak : plain;
        }
    }
}
