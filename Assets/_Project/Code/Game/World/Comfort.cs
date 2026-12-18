using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.World
{
    /// <summary>
    /// FF-5: living in the world, for comfort and not survival. A square meal (bought at the Lucky Strike or a stall,
    /// or cooked at a camp fire from what the party gathered, hunted or caught) leaves everyone well fed: temporary HP
    /// equal to their level until the next rest. A rented bed or a camp bunk leaves them well rested: +1 status bonus
    /// to Perception until the next rest. Sleeping rough gives neither. A cloak or hood keeps its wearer dry. Shops
    /// keep hours and the chapel is barred at night. None of it is needed to play.
    /// </summary>
    public static class Comfort
    {
        public const string Tavern = "tavern";
        public const string Stall = "stall";

        public const string Fed = "fed";
        public const string Eaten = "eaten";
        public const string Poor = "poor";
        public const string NotServed = "not-served";

        /// <summary>Whether it's raining where the party is now (the Unity side tells it; plain tests set it).</summary>
        public static Func<PartyState, bool> RainingNow { get; set; } = _ => false;

        public static ComfortSettingsData Settings(ContentRegistry registry) =>
            registry.OfType<SettingsData>().Select(s => s.Comfort).FirstOrDefault(c => c != null) ?? new ComfortSettingsData();

        private static IEnumerable<PartyMember> Eaters(PartyState party) => party.Members.Where(m => !m.Character.IsDead);

        // ---- Meals ----

        /// <summary>On the menu now: its flag is set, and a night-or-rain drink only at night or in the rain.</summary>
        public static bool OnMenu(PartyState party, MealSettingData meal)
        {
            if (meal == null || (!string.IsNullOrEmpty(meal.RequiresFlag) && !party.Flags.GetBool(meal.RequiresFlag)))
            {
                return false;
            }

            return !meal.NightOrRain || Activities.IsNight(party) || RainingNow(party);
        }

        /// <summary>The price per person now (cheaper after a favour).</summary>
        public static int PriceOf(PartyState party, MealSettingData meal) =>
            !string.IsNullOrEmpty(meal.CheaperAfterFlag) && party.Flags.GetBool(meal.CheaperAfterFlag) ? meal.CheaperCopper : meal.PriceCopper;

        /// <summary>The price for the whole party.</summary>
        public static int PartyPrice(PartyState party, MealSettingData meal) => PriceOf(party, meal) * Eaters(party).Count();

        /// <summary>Buys a meal for everyone. Returns <see cref="Fed"/> (a square meal), <see cref="Eaten"/> (anything else), <see cref="Poor"/> or <see cref="NotServed"/>.</summary>
        public static string BuyMeal(PartyState party, string mealId)
        {
            var settings = Settings(party.Registry);
            var meal = settings.Meal(mealId);
            if (!OnMenu(party, meal))
            {
                return NotServed;
            }

            if (!party.Purse.TrySpend(PartyPrice(party, meal)))
            {
                return Poor;
            }

            party.Clock.Advance(settings.MealMinutes);
            if (!meal.Square)
            {
                return Eaten;
            }

            foreach (var member in Eaters(party))
            {
                WellFed(party, member);
            }

            return Fed;
        }

        /// <summary>Gives one member the well-fed effect until the next rest.</summary>
        public static void WellFed(PartyState party, PartyMember member) =>
            Give(party, member, Settings(party.Registry).FedItem);

        public static void WellRested(PartyState party, PartyMember member) =>
            Give(party, member, Settings(party.Registry).RestedItem);

        private static void Give(PartyState party, PartyMember member, string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || !party.Registry.TryGet<ItemData>(itemId, out var item) || !(item is ConsumableData comfort) || comfort.Elixir == null)
            {
                return;
            }

            // "Until your next rest": a day at most.
            member.Buffs.Comfort(comfort, party.Clock.Seconds + (PartyClock.MinutesPerDay * 60L));
        }

        public static bool IsWellFed(PartyState party, PartyMember member) => member.Buffs.Has(Settings(party.Registry).FedItem);

        public static bool IsWellRested(PartyState party, PartyMember member) => member.Buffs.Has(Settings(party.Registry).RestedItem);

        // ---- Cooking ----

        /// <summary>How many in the pot the party carries (each feeds one).</summary>
        public static int CanCook(PartyState party)
        {
            var cook = Settings(party.Registry).CookItems;
            return party.Members.SelectMany(m => m.Inventory.AllItems).Where(i => cook.Contains(i.Item.Id)).Sum(i => Math.Max(1, i.Quantity));
        }

        /// <summary>
        /// Cooks at a camp fire: one thing from the pot list for each member who isn't yet well fed, as far as they go.
        /// Returns how many ate.
        /// </summary>
        public static int Cook(PartyState party)
        {
            var settings = Settings(party.Registry);
            var fed = 0;
            foreach (var member in Eaters(party).Where(m => !IsWellFed(party, m)).ToList())
            {
                var carrier = party.Members.FirstOrDefault(m => m.Inventory.AllItems.Any(i => settings.CookItems.Contains(i.Item.Id)));
                if (carrier == null)
                {
                    break;
                }

                // The cheapest catch goes in first, so Old Bishop is the last thing eaten.
                var food = carrier.Inventory.AllItems.Where(i => settings.CookItems.Contains(i.Item.Id)).OrderBy(i => i.Item.PriceCopper).First();
                PartyCare.TakeOne(carrier, food);
                WellFed(party, member);
                fed++;
            }

            if (fed > 0)
            {
                party.Clock.Advance(settings.CookMinutes);
            }

            return fed;
        }

        // ---- Beds ----

        /// <summary>A rest would help now (the last began a day or more ago).</summary>
        public static bool CanRest(PartyState party) =>
            !party.Clock.LastRestStarted.HasValue || party.Clock.Minutes - party.Clock.LastRestStarted.Value >= PartyClock.MinutesPerDay;

        /// <summary>A proper bed (the Lucky Strike, a camp bunk): a rest, then everyone well rested. False if the rest didn't help (too soon).</summary>
        public static bool SleepInBed(PartyState party)
        {
            var lines = PartyCare.Rest(party);
            if (lines.Any(l => l.StartsWith(PartyCare.TooSoonPrefix)))
            {
                return false;
            }

            foreach (var member in Eaters(party))
            {
                WellRested(party, member);
            }

            return true;
        }

        // ---- Rain ----

        /// <summary>Wearing a cloak or hood.</summary>
        public static bool HasRainGear(ComfortSettingsData settings, PartyMember member) =>
            member.Inventory.Equipment.Worn.Any(i => settings.RainGear.Contains(i.Item.Id));

        /// <summary>Soaked: out in the rain with nothing to keep it off. Only a look and a grumble; no penalty.</summary>
        public static bool IsSoaked(ComfortSettingsData settings, PartyMember member, bool raining) => raining && !HasRainGear(settings, member);

        /// <summary>A grumble for a soaked companion, or null (the hero and companions with no lines say nothing).</summary>
        public static string Grumble(ComfortSettingsData settings, PartyMember member, Random random)
        {
            var id = member.Build.CompanionId;
            return id != null && settings.SoakedLines.TryGetValue(id, out var lines) && lines.Count > 0 ? lines[random.Next(lines.Count)] : null;
        }

        // ---- Hours ----

        /// <summary>The line to show when a shop is shut now, or null when it's open (or keeps no hours).</summary>
        public static string ShopClosed(PartyState party, string merchantId)
        {
            var hours = string.IsNullOrEmpty(merchantId) ? null : Settings(party.Registry).Hours(merchantId);
            return hours == null || hours.IsOpen(Activities.Hour(party)) ? null : Closed(hours);
        }

        /// <summary>The line to show when the door into <paramref name="scene"/> is barred now, or null.</summary>
        public static string DoorBarred(PartyState party, string scene)
        {
            var lockData = Settings(party.Registry).NightLocks.FirstOrDefault(l => l.Scene == scene);
            return lockData == null || lockData.IsOpen(Activities.Hour(party)) ? null : Closed(lockData);
        }

        private static string Closed(HoursData hours) =>
            (hours.ClosedLine ?? "Shut. It opens at {open}:00.").Replace("{open}", hours.Open.ToString("00"));

        /// <summary>Whether <paramref name="hour"/> is one of the mine's shift changes.</summary>
        public static bool IsShiftChange(ComfortSettingsData settings, int hour) => settings.ShiftHours.Contains(hour);
    }
}
