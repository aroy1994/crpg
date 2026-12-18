using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.World
{
    /// <summary>
    /// FF-6: the small things in town the party can touch: knocking on a door (someone answers by their schedule), the
    /// shop bell, the well, feeding the stray dog, and homes locked at night. Seats, lamps and gates are only looks and
    /// live in Crpg.Unity; what they say comes from here.
    /// </summary>
    public static class Touch
    {
        public static TouchSettingsData Settings(PartyState party) => Comfort.Settings(party.Registry).Touch ?? new TouchSettingsData();

        /// <summary>Homes are locked at night: the line to show, or null when the door opens.</summary>
        public static string HomeLocked(PartyState party, string homeId)
        {
            if (Sneaking.Crime.BrokenInto(party, homeId))
            {
                return null; // GG-3: the party picked its lock tonight
            }

            var touch = Settings(party);
            var home = touch.Home(homeId);
            if (home != null && !string.IsNullOrEmpty(home.Shut) && Feeling(party, home) <= -HouseholdFeeling)
            {
                return touch.HomeLocked;
            }

            return home != null && touch.HomesLocked(Activities.Hour(party)) ? touch.HomeLocked : null;
        }

        /// <summary>FF-7: a household this warm (or this cold) toward the party answers the door differently.</summary>
        public const int HouseholdFeeling = 2;

        /// <summary>FF-7: the household's feeling for the party: what its people remember, added up.</summary>
        public static int Feeling(PartyState party, HomeSettingData home)
        {
            var people = Week.Settings(party.Registry);
            PeopleReactions.RememberStory(party, people);
            return home.Household.Sum(id => party.People.Memories(id).Sum(m => people.Memory(m)?.Warmth ?? 0));
        }

        /// <summary>Who's behind a door now: an answer, a sleepy voice, or nobody (by the household's schedules).</summary>
        public static string Knock(PartyState party, string homeId, PeopleContext context = null)
        {
            var home = Settings(party).Home(homeId);
            if (home == null)
            {
                return null;
            }

            var feeling = Feeling(party, home);
            if (feeling <= -HouseholdFeeling && !string.IsNullOrEmpty(home.Shut))
            {
                return home.Shut;
            }

            context ??= new PeopleContext { Raining = Comfort.RainingNow?.Invoke(party) ?? false, FlagSet = party.Flags.GetBool, Events = TownEvents.On(party, party.Clock.Day, Activities.Hour(party)) };
            var people = Week.Settings(party.Registry);
            var steps = home.Household
                .Select(id => (party.Registry.TryGet<PersonData>(id, out var person) ? person : null))
                .Where(p => p != null)
                .Select(p => TownPeople.Now(p, (party.Registry.TryGet<ScheduleData>(p.ScheduleId, out var schedule) ? schedule : null), party.Clock.Minutes, context, people))
                .Where(s => s != null)
                .ToList();
            return steps.Any(s => s.Activity == ScheduleData.Home) ? (feeling >= HouseholdFeeling && !string.IsNullOrEmpty(home.Welcome) ? home.Welcome : home.Answer)
                : steps.Any(s => s.Activity == ScheduleData.Sleep) ? home.Asleep
                : home.Nobody;
        }

        /// <summary>The shop bell: someone calls from the back if it's open; nobody comes after hours.</summary>
        public static string RingBell(PartyState party, string merchantId, string shopName)
        {
            var touch = Settings(party);
            var line = Comfort.ShopClosed(party, merchantId) == null ? touch.BellOpen : touch.BellShut;
            return (line ?? string.Empty).Replace("{who}", shopName);
        }

        /// <summary>A drink from the well: one of its lines, a different one each hour.</summary>
        public static string DrinkWell(PartyState party)
        {
            var lines = Settings(party).WellLines;
            return lines.Count == 0 ? null : lines[(int)(party.Clock.Minutes / 60 % lines.Count)];
        }

        public static bool HasDogFood(PartyState party)
        {
            var food = Settings(party).DogFood;
            return party.Members.Any(m => m.Inventory.AllItems.Any(i => food.Contains(i.Item.Id)));
        }

        /// <summary>Gives the dog the cheapest scrap carried; false when there's nothing it would take.</summary>
        public static bool FeedDog(PartyState party)
        {
            var food = Settings(party).DogFood;
            var carrier = party.Members.FirstOrDefault(m => m.Inventory.AllItems.Any(i => food.Contains(i.Item.Id)));
            if (carrier == null)
            {
                return false;
            }

            PartyCare.TakeOne(carrier, carrier.Inventory.AllItems.Where(i => food.Contains(i.Item.Id)).OrderBy(i => i.Item.PriceCopper).First());
            return true;
        }
    }
}
