using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// FF-5: comfort, not survival (no hunger or thirst). A square meal leaves the party well fed and a proper bed
    /// leaves it well rested, each until the next rest; a cloak or hood keeps someone dry in the rain; shops keep
    /// hours and the chapel is barred at night. Nothing here is needed to play. Numbers from
    /// docs/world/dell-valley-numbers.md sections 2-3.
    /// </summary>
    public sealed class ComfortSettingsData
    {
        /// <summary>The effect a square meal gives (an elixir-like item: temporary HP by level until the next rest).</summary>
        public string FedItem { get; set; }

        /// <summary>The effect a bed gives (+1 status to Perception until the next rest).</summary>
        public string RestedItem { get; set; }

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<MealSettingData> Meals { get; set; } = new List<MealSettingData>();

        /// <summary>What can go in the pot at a camp fire: one makes a square meal for one person.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> CookItems { get; set; } = new List<string>();

        public int CookMinutes { get; set; } = 60;

        public int MealMinutes { get; set; } = 30;

        /// <summary>Worn items that keep their wearer dry (cloaks and hoods).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> RainGear { get; set; } = new List<string>();

        /// <summary>What a companion says, once a wet spell, when the rain soaks them: companion ID to lines.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public Dictionary<string, List<string>> SoakedLines { get; set; } = new Dictionary<string, List<string>>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<ShopHoursData> ShopHours { get; set; } = new List<ShopHoursData>();

        /// <summary>Doors barred by night: entering these scenes by their door is refused in these hours.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<NightLockData> NightLocks { get; set; } = new List<NightLockData>();

        /// <summary>The hours the Compact's crews change at the mine gate (the shift horn).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> ShiftHours { get; set; } = new List<int>();

        public string ShiftBark { get; set; }

        public MealSettingData Meal(string id) => Meals.FirstOrDefault(m => m.Id == id);

        public ShopHoursData Hours(string merchantId) => ShopHours.FirstOrDefault(h => h.Merchant == merchantId);

        public IEnumerable<string> Check()
        {
            if (string.IsNullOrWhiteSpace(FedItem) || string.IsNullOrWhiteSpace(RestedItem))
            {
                yield return "comfort: fedItem and restedItem are needed.";
            }

            foreach (var meal in Meals.Where(m => string.IsNullOrWhiteSpace(m.Id) || !m.Id.StartsWith("meal.") || m.PriceCopper < 0))
            {
                yield return $"comfort: meal \"{meal.Id}\" needs an id starting \"meal.\" and a price.";
            }

            foreach (var hours in ShopHours.Concat<HoursData>(NightLocks).Where(h => h.Open < 0 || h.Open > 23 || h.Close < 0 || h.Close > 24))
            {
                yield return "comfort: hours run 0 to 24.";
            }
        }
    }

    public sealed class MealSettingData
    {
        public string Id { get; set; }

        public string Name { get; set; }

        /// <summary>Per person.</summary>
        public int PriceCopper { get; set; }

        /// <summary>A square meal leaves you well fed; a poor one or a drink doesn't.</summary>
        public bool Square { get; set; }

        /// <summary>"tavern" or "stall".</summary>
        public string Where { get; set; }

        /// <summary>Only on the menu once this flag is set (Dewberry's trout).</summary>
        public string RequiresFlag { get; set; }

        /// <summary>Cheaper once this flag is set (Sybil's pies after her favour).</summary>
        public string CheaperAfterFlag { get; set; }

        public int CheaperCopper { get; set; }

        /// <summary>Only served at night or in the rain (hot cider).</summary>
        public bool NightOrRain { get; set; }
    }

    public abstract class HoursData
    {
        /// <summary>The hour it opens (0-23).</summary>
        public int Open { get; set; }

        /// <summary>The hour it closes (1-24); a close before the open runs past midnight.</summary>
        public int Close { get; set; } = 24;

        /// <summary>Said when it's shut; "{open}" is the opening hour.</summary>
        public string ClosedLine { get; set; }

        public bool IsOpen(int hour) => Open <= Close ? hour >= Open && hour < Close : hour >= Open || hour < Close;
    }

    public sealed class ShopHoursData : HoursData
    {
        public string Merchant { get; set; }
    }

    /// <summary>A door barred by night: <see cref="HoursData.Open"/> is when it's unbarred, <see cref="HoursData.Close"/> when barred.</summary>
    public sealed class NightLockData : HoursData
    {
        public string Scene { get; set; }
    }
}
