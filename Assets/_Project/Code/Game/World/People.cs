using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Party;

namespace Crpg.Game.World
{
    /// <summary>FF-2: the week, from the party's day number (day 1 is 3 Leaffall 812).</summary>
    public static class Week
    {
        public static PeopleSettingsData Settings(ContentRegistry registry) =>
            registry?.OfType<SettingsData>().Select(s => s.WorldLife?.People).FirstOrDefault(p => p != null) ?? new PeopleSettingsData();

        public static string Weekday(int partyDay, PeopleSettingsData settings)
        {
            var first = Math.Max(0, settings.Weekdays.IndexOf(settings.FirstWeekday));
            var index = ((first + partyDay - 1) % 7 + 7) % 7;
            return settings.Weekdays[index];
        }

        public static string Weekday(long clockMinutes, PeopleSettingsData settings) =>
            Weekday((int)(clockMinutes / PartyClock.MinutesPerDay) + 1, settings);
    }

    /// <summary>
    /// FF-2: what a townsperson feels the want of, from 0 (seen to) to 1 (pressing): hunger, tiredness, the want of
    /// prayer and of company. Worked out from their day so far (what each hour's activity sees to), so it needs no
    /// state and is the same for everyone who asks.
    /// </summary>
    public sealed class Needs
    {
        public double Hunger { get; private set; }

        public double Tiredness { get; private set; }

        public double Faith { get; private set; }

        public double Company { get; private set; }

        /// <summary>Their needs at this time, from their day since they woke (or the last 24 hours).</summary>
        public static Needs At(PersonData person, ScheduleData schedule, long clockMinutes, PeopleSettingsData settings)
        {
            var needs = new Needs();
            var faithRate = settings.FaithPerHour * (person != null && person.Has("devout") ? settings.DevoutFaithScale : 1);
            var companyRate = settings.CompanyPerHour * (person != null && person.Has("gossip") ? settings.GossipCompanyScale : 1);
            // Walk the last day hour by hour; each hour's activity sees to some needs and lets the others grow.
            for (var back = 23; back >= 0; back--)
            {
                var at = clockMinutes - (back * 60L);
                var weekday = Week.Weekday(at, settings);
                var slot = DailyLife.SlotAt(schedule, at, weekday);
                var activity = slot?.Activity ?? ScheduleData.Work;
                var spot = slot?.Spots.FirstOrDefault() ?? string.Empty;
                if (activity == ScheduleData.Sleep)
                {
                    needs.Tiredness = 0;
                    needs.Hunger = Math.Min(1, needs.Hunger + (settings.HungerPerHour * 0.3));
                    continue;
                }

                needs.Tiredness = Math.Min(1, needs.Tiredness + settings.TirednessPerHour);
                needs.Hunger = activity == ScheduleData.Meal || activity == ScheduleData.Tavern ? 0 : Math.Min(1, needs.Hunger + settings.HungerPerHour);
                needs.Faith = spot.Contains("chapel") || spot.Contains("graveyard") ? 0 : Math.Min(1, needs.Faith + faithRate);
                var withOthers = activity == ScheduleData.Tavern || activity == ScheduleData.Meal || spot.Contains("green") || spot.Contains("market");
                needs.Company = withOthers ? 0 : Math.Min(1, needs.Company + companyRate);
            }

            return needs;
        }

        public bool Pressing(double need, PeopleSettingsData settings) => need >= settings.NeedPressing;
    }

    /// <summary>What's going on around a townsperson that changes their day or their greeting.</summary>
    public sealed class PeopleContext
    {
        public bool Raining { get; set; }

        public Func<string, bool> FlagSet { get; set; } = _ => false;

        /// <summary>A fight is on near them: they go in and shut the door.</summary>
        public bool FightNear { get; set; }

        /// <summary>FF-15: the town's events on now (market day, the burying...), which gather people.</summary>
        public IReadOnlyList<Crpg.Data.TownEventData> Events { get; set; }
    }

    /// <summary>
    /// FF-2: a townsperson's day with their needs and nature on top of their schedule: a drinker goes to the tavern
    /// on a free evening (from the afternoon while the mine is shut, if they're a miner), the devout to the evening
    /// bell, the grieving to the graves on Corvinsday; whoever is hungry eats and whoever wants company finds it; a
    /// fight nearby sends everyone indoors.
    /// </summary>
    public static class TownPeople
    {
        public const string Tavern = "silverdell.lucky-strike";
        public const string ChapelSteps = "silverdell.chapel-steps";
        public const string Graveyard = "silverdell.graveyard";
        public const string Green = "silverdell.green";

        public static LifeStep Now(PersonData person, ScheduleData schedule, long clockMinutes, PeopleContext context, PeopleSettingsData settings)
        {
            context ??= new PeopleContext();
            var weekday = Week.Weekday(clockMinutes, settings);
            var step = DailyLife.Now(schedule, clockMinutes, context.Raining, context.FlagSet, weekday);
            if (step == null || step.Pinned || person == null)
            {
                return step;
            }

            if (context.FightNear && !step.Indoors)
            {
                return Indoors(step, schedule, "gone indoors, the door barred against the fighting");
            }

            // FF-15: a market, a burying, a drill: the calendar's day comes before needs and habits.
            if (TownEvents.Gather(context.Events, person, step, clockMinutes) is LifeStep gathered)
            {
                return gathered;
            }

            // Only free time changes: work, sleep, a meal and the weekday's own plans stay as they are.
            var free = step.Activity == ScheduleData.Wander || step.Activity == ScheduleData.Home;
            if (!free || step.Sheltering)
            {
                return step;
            }

            var hour = (int)TimeOfDay.HourOfDay(clockMinutes);
            if (person.Has("grieving") && weekday == settings.GraveDay && hour == settings.GraveHour)
            {
                return Go(step, Graveyard, "at the graves, with flowers", outdoors: true, clockMinutes);
            }

            if (person.Has("devout") && hour == settings.EveningBellHour)
            {
                return Go(step, ChapelSteps, "at the chapel for the evening bell", outdoors: true, clockMinutes);
            }

            var mineShut = string.IsNullOrEmpty(settings.MineOpenFlag) || !context.FlagSet(settings.MineOpenFlag);
            var miner = (person.Role ?? string.Empty).IndexOf("miner", StringComparison.OrdinalIgnoreCase) >= 0;
            if (person.Has("drinker") && (hour >= settings.DrinkerTavernFrom || (miner && mineShut && hour >= settings.IdleMinerTavernFrom)))
            {
                return Go(step, Tavern, miner && mineShut && hour < settings.DrinkerTavernFrom ? "drinking away a lost shift at the Lucky Strike" : "drinking at the Lucky Strike", outdoors: false, clockMinutes);
            }

            var needs = Needs.At(person, schedule, clockMinutes, settings);
            if (needs.Pressing(needs.Hunger, settings) && step.Activity == ScheduleData.Wander)
            {
                return Go(step, Tavern, "getting a bite at the Lucky Strike", outdoors: false, clockMinutes);
            }

            if (needs.Pressing(needs.Company, settings) && step.Activity == ScheduleData.Wander && !person.Has("quiet"))
            {
                return Go(step, Green, "passing the time with neighbours on the green", outdoors: true, clockMinutes);
            }

            return step;
        }

        private static LifeStep Go(LifeStep from, string spot, string where, bool outdoors, long clockMinutes) => new LifeStep
        {
            Activity = ScheduleData.Wander, Spot = spot, Spots = new[] { spot }, Task = "talk", Where = where, Indoors = false,
            Lantern = outdoors && TimeOfDay.LampsLit(clockMinutes), Reason = "need",
        };

        private static LifeStep Indoors(LifeStep from, ScheduleData schedule, string where)
        {
            var home = schedule.Slots.FirstOrDefault(s => s.Activity == ScheduleData.Sleep)?.Spots.FirstOrDefault() ?? from.Spot;
            return new LifeStep
            {
                Activity = ScheduleData.Home, Spot = home, Spots = new[] { home }, Where = where, Indoors = true, Reason = "fight",
            };
        }
    }

    /// <summary>How a townsperson greets the party.</summary>
    public enum Greeting
    {
        Warm,
        Polite,
        Cold,

        /// <summary>The party sold the valley to Blackwood: they spit at the party's feet.</summary>
        Spit,

        /// <summary>The Mark shows: they cross themselves and step away.</summary>
        Fearful,

        /// <summary>FF-7: word has gone round that the party steals: they keep a hand on their purse.</summary>
        Wary,
    }

    /// <summary>FF-2: how a townsperson takes the party: standing, what they remember, the Mark and the story.</summary>
    public static class PeopleReactions
    {
        /// <summary>What the story has done that townsfolk remember (idempotent; asked before any greeting or price).</summary>
        public static void RememberStory(PartyState party, PeopleSettingsData settings)
        {
            foreach (var when in settings.RememberWhen.Where(w => NoticeBoard.IsSet(party, w.Flag)))
            {
                party.People.Remember(when.Person, when.Memory);
            }
        }

        public static Greeting GreetingFor(PersonData person, PartyState party, PeopleSettingsData settings)
        {
            if (party == null || person == null)
            {
                return Greeting.Polite;
            }

            RememberStory(party, settings);

            var standing = Standing(person, party);
            if (party.Standing.GetMarkStage() >= settings.FearMarkStage && !party.Standing.IsMarkHidden && !party.MarkCoveredByClothes)
            {
                return Greeting.Fearful;
            }

            var warmth = Warmth(person.Id, party, settings);
            if (!string.IsNullOrEmpty(settings.SoldOutFlag) && party.Flags.GetBool(settings.SoldOutFlag) && warmth < 2
                && (person.FactionId == null || !person.FactionId.Contains("blackwood")))
            {
                return Greeting.Spit;
            }

            warmth += standing >= settings.WarmStanding ? 2 : standing <= settings.ColdStanding ? -2 : 0;
            if (warmth < 2 && KnownThief(party, settings))
            {
                return Greeting.Wary;
            }

            return warmth >= 2 ? Greeting.Warm : warmth <= -2 ? Greeting.Cold : Greeting.Polite;
        }

        /// <summary>
        /// FF-7: how warm a person is from what they remember, plus a share of what the rest of their household
        /// remembers (a home in the touch settings): help one of the Coombses and the whole house is kinder.
        /// </summary>
        public static int Warmth(string personId, PartyState party, PeopleSettingsData settings)
        {
            int Own(string id) => party.People.Memories(id).Sum(m => settings.Memory(m)?.Warmth ?? 0);
            var warmth = Own(personId);
            var home = Comfort.Settings(party.Registry).Touch?.Homes.FirstOrDefault(h => h.Household.Contains(personId));
            if (home != null)
            {
                var rest = home.Household.Where(id => id != personId).Sum(Own);
                warmth += (int)System.Math.Truncate(rest * settings.HouseholdShare);
            }

            return warmth;
        }

        /// <summary>FF-7: the party was seen stealing within the last few days, and word has gone round.</summary>
        public static bool KnownThief(PartyState party, PeopleSettingsData settings)
        {
            if (string.IsNullOrEmpty(settings.ThiefDayFlag) || !party.Registry.TryGet<FlagData>(settings.ThiefDayFlag, out _))
            {
                return false;
            }

            var day = party.Flags.GetInt(settings.ThiefDayFlag);
            return day > 0 && party.Clock.Day - day < settings.ThiefWordDays;
        }

        /// <summary>FF-7: the person's own words for the deed they remember most warmly (or coldly), or null.</summary>
        public static IReadOnlyList<string> DeedLines(PersonData person, PartyState party, PeopleSettingsData settings)
        {
            if (person == null || party == null)
            {
                return null;
            }

            RememberStory(party, settings);
            return party.People.Memories(person.Id).Select(settings.Memory).Where(m => m != null && m.Lines.Count > 0)
                .OrderByDescending(m => System.Math.Abs(m.Warmth)).FirstOrDefault()?.Lines;
        }

        /// <summary>Their prices for the party: what they remember, multiplied together.</summary>
        public static double PriceFactor(PersonData person, PartyState party, PeopleSettingsData settings)
        {
            if (person == null || party == null)
            {
                return 1;
            }

            RememberStory(party, settings);

            return party.People.Memories(person.Id).Aggregate(1.0, (f, m) => f * (settings.Memory(m)?.PriceFactor ?? 1));
        }

        private static int Standing(PersonData person, PartyState party)
        {
            if (!string.IsNullOrEmpty(person.IndividualId))
            {
                return party.Standing.Get(person.IndividualId);
            }

            return string.IsNullOrEmpty(person.FactionId) ? 0 : party.Standing.Get(person.FactionId);
        }

        /// <summary>Draft words for each greeting (a nod for the hour stays with <see cref="DailyLife"/>).</summary>
        public static IReadOnlyList<string> Lines(Greeting greeting) => greeting switch
        {
            Greeting.Warm => new[] { "There they are! Good to see you.", "Saints keep you, friend.", "Come by any time." },
            Greeting.Cold => new[] { "Hm.", "Keep walking.", "I've nothing to say to you." },
            Greeting.Spit => new[] { "Blackwood's dogs.", "You sold us. Don't you forget it.", "Get out of my sight." },
            Greeting.Fearful => new[] { "Saints preserve us...", "Keep back. Please.", "Don't touch me." },
            Greeting.Wary => new[] { "Hands where I can see them.", "I've heard about you. Keep walking.", "My purse stays on my belt, thank you." },
            _ => new[] { "Good day.", "Mind how you go.", "Morning." },
        };
    }

    /// <summary>
    /// FF-2: what each townsperson remembers of the party (helped them, stole from them, saved their kin, was rude)
    /// and whom the party has met. Saved with the game.
    /// </summary>
    public sealed class PeopleMemory
    {
        private readonly Dictionary<string, HashSet<string>> _memories = new Dictionary<string, HashSet<string>>();
        private readonly HashSet<string> _met = new HashSet<string>();
        private readonly HashSet<string> _heard = new HashSet<string>();

        public IEnumerable<string> Met => _met.OrderBy(m => m);

        /// <summary>FF-3: the Ask-about topics the party has heard.</summary>
        public IEnumerable<string> Heard => _heard.OrderBy(h => h);

        public bool HasHeard(string topicId) => _heard.Contains(topicId ?? string.Empty);

        public void Hear(string topicId)
        {
            if (!string.IsNullOrEmpty(topicId))
            {
                _heard.Add(topicId);
            }
        }

        public bool HasMet(string personId) => _met.Contains(personId);

        public void Meet(string personId)
        {
            if (!string.IsNullOrEmpty(personId))
            {
                _met.Add(personId);
            }
        }

        public void Remember(string personId, string memory)
        {
            if (string.IsNullOrEmpty(personId) || string.IsNullOrEmpty(memory))
            {
                return;
            }

            if (!_memories.TryGetValue(personId, out var set))
            {
                _memories[personId] = set = new HashSet<string>();
            }

            set.Add(memory);
        }

        public void Forget(string personId, string memory)
        {
            if (_memories.TryGetValue(personId, out var set))
            {
                set.Remove(memory);
            }
        }

        public IReadOnlyCollection<string> Memories(string personId) =>
            _memories.TryGetValue(personId ?? string.Empty, out var set) ? (IReadOnlyCollection<string>)set : Array.Empty<string>();

        public bool Remembers(string personId, string memory) => Memories(personId).Contains(memory);

        /// <summary>For the save: a list (saves camel-case map keys, and IDs must stay as they are).</summary>
        public PeopleMemoryState Export() => new PeopleMemoryState
        {
            Met = _met.OrderBy(m => m).ToList(),
            Heard = _heard.OrderBy(h => h).ToList(),
            Memories = _memories.Where(p => p.Value.Count > 0).OrderBy(p => p.Key)
                .Select(p => new PersonMemoryState { Person = p.Key, Memories = p.Value.OrderBy(m => m).ToList() }).ToList(),
        };

        public void Import(PeopleMemoryState state)
        {
            _met.Clear();
            _heard.Clear();
            _memories.Clear();
            if (state == null)
            {
                return;
            }

            foreach (var id in state.Met ?? new List<string>())
            {
                Meet(id);
            }

            foreach (var topic in state.Heard ?? new List<string>())
            {
                Hear(topic);
            }

            foreach (var person in state.Memories ?? new List<PersonMemoryState>())
            {
                foreach (var memory in person.Memories ?? new List<string>())
                {
                    Remember(person.Person, memory);
                }
            }
        }
    }

    public sealed class PeopleMemoryState
    {
        public List<string> Met { get; set; } = new List<string>();

        /// <summary>FF-3: topics heard (saves from before FF-3 have none).</summary>
        public List<string> Heard { get; set; } = new List<string>();

        public List<PersonMemoryState> Memories { get; set; } = new List<PersonMemoryState>();
    }

    public sealed class PersonMemoryState
    {
        public string Person { get; set; }

        public List<string> Memories { get; set; } = new List<string>();
    }

    /// <summary>FF-2: what two townsfolk say when they meet, by how they're tied (draft lines).</summary>
    public static class Meetings
    {
        public static IReadOnlyList<(bool First, string Line)> Lines(PersonData a, PersonData b, long clockMinutes)
        {
            var tie = a?.Ties.FirstOrDefault(t => t.Person == b?.Id) ?? b?.Ties.FirstOrDefault(t => t.Person == a?.Id);
            var kind = tie?.Kind ?? "neighbour";
            var morning = TimeOfDay.HourOfDay(clockMinutes) < 12;
            switch (kind)
            {
                case "rival":
                case "grudge":
                    return new[] { (true, "You've a nerve, showing your face."), (false, "Say that again, I dare you."), (true, "Saints give me patience.") };
                case "debt":
                    return new[] { (true, "About what you owe..."), (false, "Next week. I swear it.") };
                case "spouse":
                case "sibling":
                case "parent":
                case "child":
                case "kin":
                    return new[] { (true, morning ? "Did you eat?" : "Home soon?"), (false, "Don't fuss.") };
                case "friend":
                    return new[] { (true, "There you are!"), (false, "Walk with me a bit.") };
                case "employer":
                case "worker":
                    return new[] { (true, "Is it done?"), (false, "Near enough.") };
                default:
                    return new[] { (true, morning ? "Morning." : "Evening."), (false, "Keeping well?") };
            }
        }

        public static bool Argue(PersonData a, PersonData b) =>
            a?.Ties.Any(t => t.Person == b?.Id && (t.Kind == "rival" || t.Kind == "grudge")) == true
            || b?.Ties.Any(t => t.Person == a?.Id && (t.Kind == "rival" || t.Kind == "grudge")) == true;
    }
}
