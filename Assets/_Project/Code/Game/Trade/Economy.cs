using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Trade
{
    /// <summary>
    /// GG-5 and GG-6: prices and stock. A shop's price starts at the rules price (GM Core: items are bought at their
    /// Price and sold for half, art, gems and raw materials at full) and moves with the story, scarcity, the keeper's
    /// opinion and haggling, together never more than the settings' swing (±25%). Stock runs out and is back to full
    /// every few days; story events can thin it.
    /// </summary>
    public static class Economy
    {
        public static EconomySettingsData Settings(ContentRegistry registry) =>
            registry?.OfType<SettingsData>().Select(s => s.Economy).FirstOrDefault(s => s != null) ?? new EconomySettingsData();

        /// <summary>The story events holding now.</summary>
        public static IEnumerable<PriceEventData> Holding(PartyState party, EconomySettingsData settings) =>
            settings.Events.Where(e => (string.IsNullOrEmpty(e.Flag) || party.Flags.GetBool(e.Flag)) && (string.IsNullOrEmpty(e.NotFlag) || !party.Flags.GetBool(e.NotFlag)));

        private static bool Covers(PriceEventData e, ItemData item, EconomySettingsData settings) =>
            e.Goods == "all" || (settings.GoodsOf(e.Goods)?.Has(item) ?? false);

        /// <summary>The story's pull on an item's price now (before the limit).</summary>
        public static double StoryFactor(PartyState party, ItemData item, EconomySettingsData settings) =>
            Holding(party, settings).Where(e => Covers(e, item, settings)).Aggregate(1.0, (f, e) => f * e.Factor);

        /// <summary>How many of an item a shop has when full, with the story's supply.</summary>
        public static int FullStock(PartyState party, ItemData item, EconomySettingsData settings)
        {
            var supply = Holding(party, settings).Where(e => Covers(e, item, settings)).Aggregate(1.0, (f, e) => f * e.Supply);
            return Math.Max(0, (int)Math.Round(settings.StockOf(item) * supply));
        }

        /// <summary>Brings a shop back to full stock if its restock day has come.</summary>
        public static void RestockIfDue(PartyState party, string merchantId, EconomySettingsData settings)
        {
            var day = party.Clock.Day;
            var last = party.Trade.RestockedOn(merchantId);
            if (last == 0 || day - last >= settings.RestockDays)
            {
                party.Trade.Restock(merchantId, last == 0 ? day : day - ((day - last) % settings.RestockDays));
            }
        }

        public static int Left(PartyState party, string merchantId, ItemData item, EconomySettingsData settings) =>
            Math.Max(0, FullStock(party, item, settings) - party.Trade.Sold(merchantId, item.Id));

        /// <summary>Days until the shop restocks.</summary>
        public static int DaysToRestock(PartyState party, string merchantId, EconomySettingsData settings) =>
            Math.Max(1, settings.RestockDays - (party.Clock.Day - party.Trade.RestockedOn(merchantId)));

        /// <summary>Keeps a factor inside the swing.</summary>
        public static double Clamp(double factor, EconomySettingsData settings) =>
            Math.Max(1 - settings.MaxSwing, Math.Min(1 + settings.MaxSwing, factor));

        /// <summary>
        /// The whole factor on an item's rules price at this shop now: story, scarcity, the keeper's opinion
        /// (<paramref name="keeperFactor"/>), the day's own pull (<paramref name="dayFactor"/>: market day) and a
        /// haggle, inside the limit.
        /// </summary>
        public static double BuyFactor(PartyState party, string merchantId, ItemData item, EconomySettingsData settings, double keeperFactor = 1, double dayFactor = 1, double haggle = 0)
        {
            var scarce = Left(party, merchantId, item, settings) <= settings.ScarceAt ? settings.ScarcityFactor : 1;
            return Clamp(StoryFactor(party, item, settings) * scarce * keeperFactor * dayFactor * (1 + haggle), settings);
        }

        /// <summary>What the keeper pays for an item (half the rules price, or full for art, gems and raw materials), with the story and the haggle, inside the limit.</summary>
        public static double SellFactor(PartyState party, ItemData item, EconomySettingsData settings, double keeperFactor = 1, double haggle = 0) =>
            Clamp(StoryFactor(party, item, settings) / keeperFactor * (1 - haggle), settings);

        /// <summary>
        /// GG-6: whether the keeper buys this kind of thing: what their data says they buy, or else the kinds of
        /// things they sell. Returns why not, or null.
        /// </summary>
        public static string WhyNotBuy(MerchantData merchant, ItemData item, ContentRegistry registry, EconomySettingsData settings)
        {
            if (merchant == null || item == null)
            {
                return null;
            }

            if (merchant.Buys.Count > 0)
            {
                return merchant.Buys.Any(g => settings.GoodsOf(g)?.Has(item) ?? false) ? null : $"{merchant.Name} has no use for {item.Name}.";
            }

            var types = merchant.Stock.Select(s => registry.TryGet<ItemData>(ItemSpec.ItemId(s), out var i) ? i.ItemType : (ItemType?)null).Where(t => t != null).ToList();
            return types.Contains(item.ItemType) ? null : $"{merchant.Name} doesn't deal in that.";
        }

        /// <summary>GG-6: the keeper's opinion of the party (standing with them or their faction), as a price factor.</summary>
        public static double StandingFactor(int standing, EconomySettingsData settings) =>
            standing >= settings.FriendStanding ? settings.FriendFactor : standing <= settings.ColdStanding ? settings.ColdFactor : 1;

        /// <summary>GG-6: the haggling DC: GM Core's level-based DC for the keeper's level.</summary>
        public static int HaggleDc(int level)
        {
            int[] byLevel = { 14, 15, 16, 18, 19, 20, 22, 23, 24, 26, 27, 28, 30, 31, 32, 34, 35, 36, 38, 39, 40, 42, 44, 46, 48, 50 };
            return byLevel[Math.Max(0, Math.Min(byLevel.Length - 1, level))];
        }

        /// <summary>GG-6: the price shift a haggle of this degree earns (negative: cheaper for the party).</summary>
        public static double HaggleShift(DegreeOfSuccess degree, EconomySettingsData settings) => degree switch
        {
            DegreeOfSuccess.CriticalSuccess => settings.HaggleCriticalSuccess,
            DegreeOfSuccess.Success => settings.HaggleSuccess,
            DegreeOfSuccess.CriticalFailure => settings.HaggleCriticalFailure,
            _ => settings.HaggleFailure,
        };

        /// <summary>GG-6: one haggle: the skill (Diplomacy, Deception or Intimidation) against the keeper's DC.</summary>
        public static CheckResult Haggle(PartyMember haggler, string skillId, int keeperLevel, IDiceRoller roller) =>
            haggler.Character.GetStatistic(skillId).Roll(roller, HaggleDc(keeperLevel));

        /// <summary>GG-5: the assayer's board: copper paid for a pound of good ore now.</summary>
        public static int SilverPrice(PartyState party, EconomySettingsData settings) =>
            (int)Math.Round(settings.SilverBase * Holding(party, settings).Aggregate(1.0, (f, e) => f * e.Silver));

        /// <summary>GG-6: leaning on a keeper is remembered, whatever it wins.</summary>
        public const string IntimidationSkill = "skill.intimidation";

        public const string SilverHighFlag = "flag.silver-high";
        public const string SilverLowFlag = "flag.silver-low";

        /// <summary>Sets the miners' mood flags from the board (barks read them).</summary>
        public static void UpdateSilverMood(PartyState party, EconomySettingsData settings)
        {
            var price = SilverPrice(party, settings);
            var high = price >= settings.SilverBase * (1 + settings.SilverMoodShare);
            var low = price <= settings.SilverBase * (1 - settings.SilverMoodShare);
            if (party.Flags.IsDeclared(SilverHighFlag))
            {
                party.Flags.Set(SilverHighFlag, high);
            }

            if (party.Flags.IsDeclared(SilverLowFlag))
            {
                party.Flags.Set(SilverLowFlag, low);
            }
        }
    }
}
