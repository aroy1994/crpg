using System;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;

namespace Crpg.Game.Trade
{
    /// <summary>
    /// GG-5 and GG-6: connects one open shop to the economy: its stock, its prices (story, scarcity, the keeper's
    /// memory and standing, the day, haggles), what it buys, and a robbed keeper's refusal.
    /// </summary>
    public static class ShopEconomy
    {
        public const string StoleMemory = "stole";
        public const string AmendsMemory = "made-amends";

        /// <param name="memoryFactor">FF-2: the keeper's memories of the party as a price factor.</param>
        /// <param name="dayFactor">FF-15: the day's own pull on an item (market day's food), by item ID.</param>
        public static void Wire(Merchant shop, MerchantData data, PartyState party, ContentRegistry registry, double memoryFactor, Func<string, double> dayFactor)
        {
            var settings = Economy.Settings(registry);
            Economy.RestockIfDue(party, data.Id, settings);
            var standing = KeeperStanding(data, party, registry);
            var keeper = memoryFactor * Economy.StandingFactor(standing, settings);
            shop.PriceFactor = keeper;
            shop.BuyFactor = item => Economy.BuyFactor(party, data.Id, item, settings, keeper, dayFactor?.Invoke(item.Id) ?? 1, shop.Haggles.TryGetValue(item.Id, out var h) ? h : 0);
            shop.SellFactor = item => Economy.SellFactor(party, item, settings, keeper, shop.Haggles.TryGetValue(item.Id, out var h) ? h : 0);
            shop.Left = item => Economy.Left(party, data.Id, item, settings);
            shop.Sold = item => party.Trade.AddSold(data.Id, item.Id);
            shop.Refuses = item => Refuses(data, party) ?? Economy.WhyNotBuy(data, item, registry, settings);
        }

        /// <summary>Why the keeper won't trade at all (robbed, no amends), or null.</summary>
        public static string Refuses(MerchantData data, PartyState party) =>
            !string.IsNullOrEmpty(data?.Keeper) && party.People.Remembers(data.Keeper, StoleMemory) ? $"{data.Name} won't deal with you until you make amends." : null;

        /// <summary>GG-6: pays the robbed keeper back; they trade again (still remembering, a little).</summary>
        public static string MakeAmends(MerchantData data, PartyState party, ContentRegistry registry)
        {
            var cost = Economy.Settings(registry).AmendsCopper;
            if (Refuses(data, party) == null)
            {
                return "There's nothing to make amends for.";
            }

            if (!party.Purse.TrySpend(cost))
            {
                return $"Amends cost {Purse.Format(cost)}.";
            }

            party.People.Forget(data.Keeper, StoleMemory);
            party.People.Remember(data.Keeper, AmendsMemory);
            return null;
        }

        /// <summary>Standing with the keeper, or else their faction.</summary>
        public static int KeeperStanding(MerchantData data, PartyState party, ContentRegistry registry)
        {
            if (data == null || string.IsNullOrEmpty(data.Keeper) || !registry.TryGet<PersonData>(data.Keeper, out var person))
            {
                return 0;
            }

            if (!string.IsNullOrEmpty(person.IndividualId))
            {
                return party.Standing.Get(person.IndividualId);
            }

            return string.IsNullOrEmpty(person.FactionId) ? 0 : party.Standing.Get(person.FactionId);
        }
    }
}
