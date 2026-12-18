using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-2: the valley's people. Each has a home, work, household, two or three ties and a nature; their days change
    /// by weekday; needs and nature move their free time (drink, prayer, graves, food, company); a fight sends them in;
    /// greetings and prices follow standing, the Mark, the story and what they remember; memories and the met list
    /// survive a save.
    /// </summary>
    public class PeopleTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static PeopleSettingsData Settings => Week.Settings(Registry);

        private static PersonData Person(string slug) => Registry.Get<PersonData>("person." + slug);

        private static ScheduleData ScheduleOf(PersonData person) => Registry.Get<ScheduleData>(person.ScheduleId);

        /// <summary>Clock minutes on a party day (day 1 is the first day) at an hour.</summary>
        private static long On(int day, int hour, int minute = 0) => ((day - 1) * 1440L) + (hour * 60) + minute;

        private static int DayOf(string weekday) => Enumerable.Range(1, 7).First(d => Week.Weekday(d, Settings) == weekday);

        [Test]
        public void TheValley_HasSixtyPeople_EachWithAHomeWorkHouseholdTiesAndNature()
        {
            var people = Registry.OfType<PersonData>().ToList();
            var valley = people.Where(p => p.Scene == "Silverdell").ToList();
            Assert.That(valley.Count, Is.GreaterThanOrEqualTo(60));
            foreach (var person in people)
            {
                Assert.That(person.CheckFields(), Is.Empty, person.Id);
                Assert.That(person.Ties.Count, Is.InRange(2, 3), person.Id);
                Assert.That(person.Traits.Count, Is.InRange(1, 3), person.Id);
                Assert.That(person.Home, Is.Not.Empty, person.Id);
                Assert.That(person.Household, Is.Not.Empty, person.Id);
                foreach (var tie in person.Ties)
                {
                    Assert.That(Registry.Contains(tie.Person), Is.True, $"{person.Id}: tie to {tie.Person}");
                    Assert.That(PersonData.TieKinds, Does.Contain(tie.Kind), $"{person.Id}: tie kind {tie.Kind}");
                }
            }

            Assert.That(people.Select(p => p.Name).Distinct().Count(), Is.EqualTo(people.Count), "no two people share a name");
        }

        [Test]
        public void NoNamelessExtras_EveryExtraLookBelongsToOnePerson()
        {
            var looks = Registry.OfType<PersonData>().Where(p => !string.IsNullOrEmpty(p.Look)).Select(p => p.Look).ToList();
            for (var extra = 1; extra <= 42; extra++)
            {
                Assert.That(looks.Count(l => l == "extra-" + extra), Is.EqualTo(1), "extra " + extra);
            }
        }

        [Test]
        public void EverySchedule_ForAPerson_UsesTheirFigureName_AndRealWeekdays()
        {
            var settings = Settings;
            foreach (var person in Registry.OfType<PersonData>().Where(p => p.ScheduleId != null))
            {
                var schedule = ScheduleOf(person);
                Assert.That(schedule.Person, Is.EqualTo(person.FigureName), person.Id);
                foreach (var day in schedule.Days)
                {
                    Assert.That(day.On, Is.SubsetOf(settings.Weekdays), schedule.Id);
                }
            }
        }

        [Test]
        public void TheWeek_StartsOnTheFirstWeekday_AndWraps()
        {
            var settings = Settings;
            Assert.That(Week.Weekday(1, settings), Is.EqualTo(settings.FirstWeekday));
            Assert.That(Week.Weekday(8, settings), Is.EqualTo(settings.FirstWeekday));
            Assert.That(Week.Weekday(On(2, 0), settings), Is.EqualTo(Week.Weekday(2, settings)));
            Assert.That(Enumerable.Range(1, 7).Select(d => Week.Weekday(d, settings)).Distinct().Count(), Is.EqualTo(7));
        }

        [Test]
        public void AWeekdayChange_ReplacesTheOrdinaryDay()
        {
            // The travelling clerk is away on the road except on his weekday, when he keeps a table in town.
            var quill = Person("master-quill");
            var schedule = ScheduleOf(quill);
            var his = schedule.Days.First().On.First();
            var other = Settings.Weekdays.First(d => !schedule.Days.Any(x => x.On.Contains(d)));
            Assert.That(DailyLife.SlotAt(schedule, On(DayOf(other), 11), other).Activity, Is.EqualTo(ScheduleData.Away));
            var there = DailyLife.Now(schedule, On(DayOf(his), 11), false, _ => false, his);
            Assert.That(there.Activity, Is.Not.EqualTo(ScheduleData.Away));
            Assert.That(DailyLife.Now(schedule, On(DayOf(other), 11), false, _ => false, other).Indoors, Is.True, "away is out of sight");
        }

        [Test]
        public void Needs_GrowThroughTheDay_AndMealsAndSleepSeeToThem()
        {
            var person = Person("durgan-ironvein");
            var schedule = ScheduleOf(person);
            var settings = Settings;
            var afterLunch = Needs.At(person, schedule, On(1, 13, 30), settings);
            var evening = Needs.At(person, schedule, On(1, 18, 30), settings);
            Assert.That(evening.Hunger, Is.GreaterThan(afterLunch.Hunger));
            Assert.That(evening.Tiredness, Is.GreaterThan(afterLunch.Tiredness));
            var morning = Needs.At(person, schedule, On(2, 7), settings);
            Assert.That(morning.Tiredness, Is.LessThan(evening.Tiredness), "a night's sleep rests them");
        }

        [Test]
        public void Nature_MovesFreeTime_DrinkerToTheTavern_DevoutToTheBell_GrievingToTheGraves()
        {
            var settings = Settings;
            foreach (var person in Registry.OfType<PersonData>().Where(p => p.ScheduleId != null && !p.Absent && p.Scene == "Silverdell"))
            {
                var schedule = ScheduleOf(person);
                for (var day = 1; day <= 7; day++)
                {
                    for (var hour = 0; hour < 24; hour++)
                    {
                        var step = TownPeople.Now(person, schedule, On(day, hour, 30), new PeopleContext(), settings);
                        Assert.That(step, Is.Not.Null, $"{person.Id} day {day} {hour}:30");
                        if (step.Reason != "need")
                        {
                            continue;
                        }

                        if (step.Spot == TownPeople.Tavern && step.Where.Contains("drinking"))
                        {
                            Assert.That(person.Has("drinker"), Is.True, person.Id);
                        }

                        if (step.Spot == TownPeople.Graveyard)
                        {
                            Assert.That(person.Has("grieving"), Is.True, person.Id);
                            Assert.That(Week.Weekday(day, settings), Is.EqualTo(settings.GraveDay));
                        }
                    }
                }
            }

            // Some drinker with a free evening hour (at home or wandering) spends it at the tavern.
            var found = false;
            foreach (var drinker in Registry.OfType<PersonData>().Where(p => p.Has("drinker") && p.ScheduleId != null && !p.Absent))
            {
                for (var hour = settings.DrinkerTavernFrom; hour < 24 && !found; hour++)
                {
                    var plain = DailyLife.Now(ScheduleOf(drinker), On(1, hour, 30), false, _ => false, Week.Weekday(1, settings));
                    if (plain.Activity == ScheduleData.Wander || plain.Activity == ScheduleData.Home)
                    {
                        var step = TownPeople.Now(drinker, ScheduleOf(drinker), On(1, hour, 30), new PeopleContext(), settings);
                        Assert.That(step.Spot, Is.EqualTo(TownPeople.Tavern), $"{drinker.Id} at {hour}:30 spends a free evening drinking");
                        found = true;
                    }
                }
            }

            Assert.That(found, Is.True, "some drinker has a free evening");
        }

        [Test]
        public void Nature_AGrievingPerson_VisitsTheGravesOnTheirDay()
        {
            var settings = Settings;
            var grieving = Registry.OfType<PersonData>().Where(p => p.Has("grieving") && p.ScheduleId != null && !p.Absent).ToList();
            var graveDay = DayOf(settings.GraveDay);
            var went = grieving.Where(p =>
                TownPeople.Now(p, ScheduleOf(p), On(graveDay, settings.GraveHour, 20), new PeopleContext(), settings).Spot == TownPeople.Graveyard).ToList();
            Assert.That(went, Is.Not.Empty, "someone grieving free at the grave hour goes to the graves");
        }

        [Test]
        public void AFightNearby_SendsEveryoneOutOfDoorsIndoors()
        {
            var settings = Settings;
            var fight = new PeopleContext { FightNear = true };
            foreach (var person in Registry.OfType<PersonData>().Where(p => p.ScheduleId != null && !p.Absent && p.Scene == "Silverdell"))
            {
                var step = TownPeople.Now(person, ScheduleOf(person), On(1, 11), fight, settings);
                Assert.That(step.Indoors || step.Pinned, Is.True, person.Id);
            }
        }

        [Test]
        public void Greetings_FollowStandingMemoryTheMarkAndTheSale()
        {
            var settings = Settings;
            var hester = Person("hester-coombs");
            var party = new PartyState(Registry);
            Assert.That(PeopleReactions.GreetingFor(hester, party, settings), Is.EqualTo(Greeting.Polite));

            party.People.Remember(hester.Id, "saved-kin");
            Assert.That(PeopleReactions.GreetingFor(hester, party, settings), Is.EqualTo(Greeting.Warm));
            party.People.Forget(hester.Id, "saved-kin");
            party.People.Remember(hester.Id, "stole");
            Assert.That(PeopleReactions.GreetingFor(hester, party, settings), Is.EqualTo(Greeting.Cold));

            party.People.Forget(hester.Id, "stole");
            party.Flags.Set(settings.SoldOutFlag, true);
            Assert.That(PeopleReactions.GreetingFor(hester, party, settings), Is.EqualTo(Greeting.Spit));

            var marked = new PartyState(Registry);
            marked.Standing.Change(StandingIds.Mark, 80, "test");
            Assert.That(PeopleReactions.GreetingFor(hester, marked, settings), Is.EqualTo(Greeting.Fearful));
        }

        [Test]
        public void Prices_FollowWhatTheyRemember()
        {
            var settings = Settings;
            var nell = Person("nell-hesketh");
            var party = new PartyState(Registry);
            Assert.That(PeopleReactions.PriceFactor(nell, party, settings), Is.EqualTo(1).Within(1e-9));
            party.People.Remember(nell.Id, "helped");
            Assert.That(PeopleReactions.PriceFactor(nell, party, settings), Is.EqualTo(settings.Memory("helped").PriceFactor).Within(1e-9));
            party.People.Remember(nell.Id, "stole");
            Assert.That(PeopleReactions.PriceFactor(nell, party, settings), Is.GreaterThan(1));
        }

        [Test]
        public void TheStory_IsRemembered_GilSavedWarmsBrunna()
        {
            var settings = Settings;
            var party = new PartyState(Registry);
            party.Flags.Set("flag.m3-gil-saved", true);
            var brunna = Person("brunna-ironvein");
            Assert.That(PeopleReactions.PriceFactor(brunna, party, settings), Is.LessThan(1));
            Assert.That(party.People.Remembers("person.gil-haddow", "saved-kin"), Is.True);
            foreach (var when in settings.RememberWhen)
            {
                Assert.That(Registry.Contains(when.Person), Is.True, when.Person);
                Assert.That(Registry.Contains(when.Flag), Is.True, when.Flag);
            }
        }

        [Test]
        public void Memory_AndTheMetList_SurviveExportAndImport()
        {
            var party = new PartyState(Registry);
            party.People.Meet("person.hester-coombs");
            party.People.Remember("person.nell-hesketh", "rude");
            var state = Newtonsoft.Json.JsonConvert.SerializeObject(party.People.Export());
            var loaded = new PartyState(Registry);
            loaded.People.Import(Newtonsoft.Json.JsonConvert.DeserializeObject<PeopleMemoryState>(state));
            Assert.That(loaded.People.HasMet("person.hester-coombs"), Is.True);
            Assert.That(loaded.People.Remembers("person.nell-hesketh", "rude"), Is.True);
            Assert.That(loaded.People.HasMet("person.nell-hesketh"), Is.False);
            loaded.People.Import(null);
            Assert.That(loaded.People.HasMet("person.hester-coombs"), Is.False, "an older save starts with no one met");
        }

        [Test]
        public void Meetings_SpeakByTie_AndRivalsArgue()
        {
            var people = Registry.OfType<PersonData>().ToList();
            var rival = people.First(p => p.Ties.Any(t => t.Kind == "rival" || t.Kind == "grudge"));
            var other = Registry.Get<PersonData>(rival.Ties.First(t => t.Kind == "rival" || t.Kind == "grudge").Person);
            Assert.That(Meetings.Argue(rival, other), Is.True);
            Assert.That(Meetings.Lines(rival, other, On(1, 12)), Is.Not.Empty);
            var friend = people.First(p => p.Ties.Any(t => t.Kind == "friend"));
            var pal = Registry.Get<PersonData>(friend.Ties.First(t => t.Kind == "friend").Person);
            Assert.That(Meetings.Argue(friend, pal), Is.EqualTo(pal.Ties.Any(t => t.Person == friend.Id && (t.Kind == "rival" || t.Kind == "grudge"))));
            Assert.That(Meetings.Lines(friend, pal, On(1, 12)).All(l => !string.IsNullOrEmpty(l.Line)), Is.True);
        }

        [Test]
        public void PeopleSettings_AreChecked()
        {
            Assert.That(Settings.Check(), Is.Empty);
            Assert.That(Settings.Weekdays.Count, Is.EqualTo(7));
        }
    }
}
