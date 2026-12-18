using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// GG-5 to GG-7: a living economy. Prices start from the rules price (Player Core / GM Core item Price) and swing
    /// with scarcity and the story, never more than <see cref="MaxSwing"/> either way. Shops' stock runs out and comes
    /// back. Haggling and the keeper's opinion shift prices a little more, inside the same limit.
    /// </summary>
    public sealed class EconomySettingsData
    {
        /// <summary>The most any price moves from the rules price, either way (0.25: 75% to 125%).</summary>
        public double MaxSwing { get; set; } = 0.25;

        /// <summary>Days between restocks: a shop is back to its full stock this often.</summary>
        public int RestockDays { get; set; } = 3;

        /// <summary>How many of each thing a shop has after a restock, by item type (weapon, armor, consumable...).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public Dictionary<string, int> StockByType { get; set; } = new Dictionary<string, int>();

        /// <summary>For types not listed.</summary>
        public int DefaultStock { get; set; } = 3;

        /// <summary>Scarcity: with this many or fewer left, the price rises by <see cref="ScarcityFactor"/>.</summary>
        public int ScarceAt { get; set; } = 1;

        public double ScarcityFactor { get; set; } = 1.1;

        /// <summary>Kinds of goods, by item ID (a trailing "-" matches a prefix) or item type.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<GoodsData> Goods { get; set; } = new List<GoodsData>();

        /// <summary>The story's pull on prices and supply.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<PriceEventData> Events { get; set; } = new List<PriceEventData>();

        /// <summary>GG-5: the assayer's silver board: copper paid for a pound of good ore, before events (draft figure).</summary>
        public int SilverBase { get; set; } = 20;

        /// <summary>Above or below the base by this share, the miners are cheerful or sour (barks read the flags).</summary>
        public double SilverMoodShare { get; set; } = 0.1;

        /// <summary>GG-6: price shifts for a haggle, by degree (critical success, success, failure, critical failure).</summary>
        public double HaggleCriticalSuccess { get; set; } = -0.1;

        public double HaggleSuccess { get; set; } = -0.05;

        public double HaggleFailure { get; set; }

        public double HaggleCriticalFailure { get; set; } = 0.05;

        /// <summary>GG-6: standing with the keeper (or their faction) this high gets the friend's price; this low, the cold one.</summary>
        public int FriendStanding { get; set; } = 20;

        public double FriendFactor { get; set; } = 0.95;

        public int ColdStanding { get; set; } = -20;

        public double ColdFactor { get; set; } = 1.1;

        /// <summary>GG-7: costs of living, by ID (a room, a meal, stabling, the bathhouse, a tithe, the Collegium licence).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<LivingCostData> Living { get; set; } = new List<LivingCostData>();

        /// <summary>GG-7: the bank (House Fennimore's agent): the fee for holding coin, per deposit, as a share.</summary>
        public double BankFee { get; set; } = 0.02;

        /// <summary>GG-7: the most the agent will lend, by the party's level (copper), the flat charge on a loan, and the days to repay.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> LoanLimitByLevel { get; set; } = new List<int>();

        public double LoanCharge { get; set; } = 0.1;

        public int LoanDays { get; set; } = 30;

        /// <summary>GG-7: standing with the bank lost for a missed repayment.</summary>
        public int MissedPaymentLoss { get; set; } = 10;

        public string BankFaction { get; set; } = "faction.house-fennimore";

        /// <summary>GG-6: what making amends with a robbed keeper costs (copper), before they trade again.</summary>
        public int AmendsCopper { get; set; } = 100;

        public int StockOf(ItemData item)
        {
            var type = TypeName(item);
            var match = StockByType.Keys.FirstOrDefault(k => string.Equals(k, type, System.StringComparison.OrdinalIgnoreCase));
            return match != null ? StockByType[match] : DefaultStock;
        }

        /// <summary>The item's type as the data names it ("weapon", "magicItem").</summary>
        public static string TypeName(ItemData item) => item == null ? null : char.ToLowerInvariant(item.ItemType.ToString()[0]) + item.ItemType.ToString().Substring(1);

        public GoodsData GoodsOf(string goodsId) => Goods.FirstOrDefault(g => g.Id == goodsId);

        public IEnumerable<string> Check()
        {
            if (MaxSwing < 0 || MaxSwing >= 1 || RestockDays < 1 || DefaultStock < 0 || StockByType.Values.Any(v => v < 0))
            {
                yield return "economy: the swing is 0 to below 1, restocks at least a day apart, stock 0 or more";
            }

            foreach (var e in Events)
            {
                if (string.IsNullOrEmpty(e.Id) || e.Factor <= 0 || e.Supply <= 0 || (e.Goods != "all" && GoodsOf(e.Goods) == null))
                {
                    yield return $"economy: event {e.Id} needs an id, positive factors and known goods";
                }
            }

            foreach (var cost in Living)
            {
                if (string.IsNullOrEmpty(cost.Id) || cost.Copper < 0)
                {
                    yield return $"economy: living cost {cost.Id} needs an id and a price";
                }
            }
        }
    }

    public sealed class GoodsData
    {
        public string Id { get; set; }

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Items { get; set; } = new List<string>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Types { get; set; } = new List<string>();

        public bool Has(ItemData item) =>
            item != null && (Types.Any(t => string.Equals(t, EconomySettingsData.TypeName(item), System.StringComparison.OrdinalIgnoreCase)) || Items.Any(i => i.EndsWith("-") ? item.Id.StartsWith(i, System.StringComparison.Ordinal) : item.Id == i));
    }

    /// <summary>A story event's pull: while its flags hold, a kind of goods costs more or less, and shops have more or less of it.</summary>
    public sealed class PriceEventData
    {
        public string Id { get; set; }

        /// <summary>Set for it to hold, and not set (both may be empty).</summary>
        public string Flag { get; set; }

        public string NotFlag { get; set; }

        /// <summary>A goods ID, or "all".</summary>
        public string Goods { get; set; }

        /// <summary>The price factor (1.15: 15% dearer).</summary>
        public double Factor { get; set; } = 1;

        /// <summary>The share of usual stock shops have (0.5: half).</summary>
        public double Supply { get; set; } = 1;

        /// <summary>How it moves the silver board (a factor; 1 for none).</summary>
        public double Silver { get; set; } = 1;

        /// <summary>What the shopkeeper says about it (draft).</summary>
        public string Note { get; set; }
    }

    public sealed class LivingCostData
    {
        public string Id { get; set; }

        public string Name { get; set; }

        /// <summary>The price, in copper.</summary>
        public int Copper { get; set; }

        /// <summary>How often: "night", "meal", "visit", "year".</summary>
        public string Per { get; set; }

        /// <summary>Where the rules price comes from, or "draft" for a setting price.</summary>
        public string Source { get; set; }
    }
}
