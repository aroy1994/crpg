using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Party;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// EE-3: named townsfolk's days. Every schedule in the data covers the whole day with a time to wake, work, eat and
    /// sleep; the plan at an hour follows the slots; rain sends people out of doors to shelter (work goes on); the night
    /// puts a lantern in hand out of doors; a story flag pins someone to their post; a seen theft makes folk wary; the
    /// journal line reads well; rain on a DD-9 routine sends wanderers in.
    /// </summary>
    public class DailyLifeTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static long At(int hour, int minute = 0) => (hour * 60) + minute;

        private static ScheduleData Schedule(string id) => Registry.Get<ScheduleData>(id);

        [Test]
        public void EveryNamedPersonInSilverdell_HasASchedule()
        {
            var people = Registry.OfType<ScheduleData>().Select(s => s.Person).ToList();
            foreach (var name in new[]
            {
                "Inquisitor Rook", "Lady Elinor Thorne", "Father Tobin", "Hettie Larch", "Magister Aurelian Vance", "Master Ludo Brack",
                "Master Osric Penn", "Brunna Ironvein", "Gil Haddow", "Nell Hesketh (Hesketh's Wares)", "Ironvein Smithy", "St. Wendel's Stores",
                "Fennick's Alchemicals", "Goodwife Agna Pike", "Sir Garrick Vane", "Captain Hale", "Tobs", "Bishop Anselm", "Factor Lucan Teague",
                "Captain Edwin Harrow", "Hester Coombs", "Gerta Stone", "Old Hamm", "Nab Fletch", "Brother Kell", "Pratt", "Jem Tarrow",
                "Brother Osgood", "Will Thatcher", "Elsa Reed",
            })
            {
                Assert.That(people, Does.Contain(name), name + " has no schedule");
            }
        }

        [Test]
        public void EverySchedule_CoversTheDay_WithWakeWorkMealAndSleep()
        {
            var schedules = Registry.OfType<ScheduleData>().ToList();
            Assert.That(schedules.Count, Is.GreaterThanOrEqualTo(30));
            foreach (var schedule in schedules)
            {
                Assert.That(schedule.CheckFields(), Is.Empty, schedule.Id);
                for (var hour = 0; hour < 24; hour++)
                {
                    Assert.That(DailyLife.SlotAt(schedule, At(hour, 30)), Is.Not.Null, $"{schedule.Id} at {hour}:30");
                }

                // FF-2: a visitor away all the ordinary week lives their whole day on their weekday.
                var slots = schedule.Slots.All(s => s.Activity == ScheduleData.Away) ? schedule.Days.SelectMany(d => d.Slots).ToList() : schedule.Slots;
                foreach (var activity in ScheduleData.Required)
                {
                    Assert.That(slots.Any(s => s.Activity == activity), Is.True, $"{schedule.Id}: no {activity}");
                }
            }
        }

        [Test]
        public void CheckFields_RefusesAGapOrAnOverlap()
        {
            var gap = new ScheduleData
            {
                Id = "schedule.test", Name = "Test", Person = "Test",
                Slots = new List<ScheduleSlotData>
                {
                    new ScheduleSlotData { From = 22, To = 6, Activity = "sleep", Spots = { "post" }, Where = "asleep" },
                    new ScheduleSlotData { From = 6, To = 12, Activity = "work", Spots = { "post" }, Where = "at work" },
                    new ScheduleSlotData { From = 11, To = 13, Activity = "meal", Spots = { "post" }, Where = "eating" },
                },
            };
            var problems = gap.CheckFields().ToList();
            Assert.That(problems, Has.Some.Contains("hour 11 is in more than one slot"));
            Assert.That(problems, Has.Some.Contains("hour 13 isn't covered"));
            Assert.That(problems, Has.Some.Contains("no wake"));
        }

        [Test]
        public void TheSmith_IsAtTheForgeByDay_AtTheTavernAtEvening_AndAsleepAtNight()
        {
            var smith = Schedule("schedule.durgan-ironvein");
            var day = DailyLife.Now(smith, At(10), false, _ => false);
            Assert.That(day.Activity, Is.EqualTo(ScheduleData.Work));
            Assert.That(day.Spot, Is.EqualTo(ScheduleData.Post));
            Assert.That(day.Indoors, Is.False);
            Assert.That(DailyLife.Now(smith, At(20), false, _ => false).Activity, Is.EqualTo(ScheduleData.Tavern));
            var night = DailyLife.Now(smith, At(2), false, _ => false);
            Assert.That(night.Activity, Is.EqualTo(ScheduleData.Sleep));
            Assert.That(night.Indoors, Is.True);
            Assert.That(DailyLife.Now(smith, At(12, 30), false, _ => false).Activity, Is.EqualTo(ScheduleData.Meal));
        }

        [Test]
        public void Rain_SendsAnEveningWalkToShelter_ButNotWork()
        {
            var tobin = Schedule("schedule.father-tobin");
            var walk = DailyLife.Now(tobin, At(18, 30), true, _ => false);
            Assert.That(walk.Sheltering, Is.True);
            Assert.That(walk.Spot, Is.EqualTo(tobin.Shelter));
            Assert.That(walk.Where, Is.EqualTo(tobin.ShelterWhere));
            var work = DailyLife.Now(tobin, At(10), true, _ => false);
            Assert.That(work.Sheltering, Is.False);
            Assert.That(work.Spot, Is.EqualTo(ScheduleData.Post));
            Assert.That(DailyLife.Now(tobin, At(18, 30), false, _ => false).Sheltering, Is.False, "dry: the walk goes on");
        }

        [Test]
        public void TheNight_PutsALanternInHand_OutOfDoors_NotIndoors()
        {
            var tobin = Schedule("schedule.father-tobin");
            Assert.That(DailyLife.Now(tobin, At(19), false, _ => false).Lantern, Is.True, "a walk at dusk");
            Assert.That(DailyLife.Now(tobin, At(10), false, _ => false).Lantern, Is.False, "broad day");
            Assert.That(DailyLife.Now(tobin, At(1), false, _ => false).Lantern, Is.False, "asleep indoors");
        }

        [Test]
        public void AStoryFlag_KeepsSomeoneAtTheirPost_AtAnyHour()
        {
            var bishop = Schedule("schedule.bishop-anselm");
            Assert.That(DailyLife.Now(bishop, At(2), false, _ => false).Indoors, Is.True);
            var pinned = DailyLife.Now(bishop, At(2), false, f => f == "flag.m7-started");
            Assert.That(pinned.Pinned, Is.True);
            Assert.That(pinned.Spot, Is.EqualTo(ScheduleData.Post));
            Assert.That(pinned.Indoors, Is.False);
        }

        [Test]
        public void ASeenTheft_MakesTownsfolkWary_AndOnlyInThatScene()
        {
            var party = new PartyState(Registry);
            Assert.That(DailyLife.ReactionTo(party, "Silverdell"), Is.EqualTo(PartyReaction.Greet));
            party.Thefts.AddSeen("Silverdell");
            Assert.That(DailyLife.ReactionTo(party, "Silverdell"), Is.EqualTo(PartyReaction.Wary));
            Assert.That(DailyLife.ReactionTo(party, "Road_BurntMill"), Is.EqualTo(PartyReaction.Greet));
            Assert.That(DailyLife.LinesFor(PartyReaction.Wary, At(10)), Is.Not.Empty);
        }

        [Test]
        public void Greetings_FollowTheHour()
        {
            Assert.That(DailyLife.LinesFor(PartyReaction.Greet, At(8)), Does.Contain("Morning."));
            Assert.That(DailyLife.LinesFor(PartyReaction.Greet, At(14)), Does.Contain("Good day."));
            Assert.That(DailyLife.LinesFor(PartyReaction.Greet, At(19)), Does.Contain("Evening."));
            Assert.That(DailyLife.LinesFor(PartyReaction.Greet, At(23)), Does.Contain("Late to be about."));
        }

        [Test]
        public void TheJournalLine_SaysWhereTheyUsuallyAre()
        {
            var smith = Schedule("schedule.durgan-ironvein");
            Assert.That(DailyLife.JournalLine(smith.Name, DailyLife.Now(smith, At(10), false, _ => false)),
                Is.EqualTo("Durgan Ironvein: usually at the forge at this hour."));
            var tobin = Schedule("schedule.father-tobin");
            Assert.That(DailyLife.JournalLine(tobin.Name, DailyLife.Now(tobin, At(18, 30), true, _ => false)), Does.EndWith("out of the rain."));
        }

        [Test]
        public void TheJournal_ListsPeopleOfAreasVisited()
        {
            var party = new PartyState(Registry);
            var all = Registry.OfType<ScheduleData>().ToList();
            Assert.That(DailyLife.Known(all, party), Is.Empty);
            party.VisitedAreas.Add("area.silverdell-old-dell");
            var known = DailyLife.Known(all, party).ToList();
            Assert.That(known.Select(s => s.Person), Does.Contain("Father Tobin"));
            Assert.That(known.Select(s => s.Person), Does.Not.Contain("Ironvein Smithy"), "the Diggings not visited yet");
            Assert.That(known.Select(s => s.Person), Does.Not.Contain("Bishop Anselm"), "not come to Silverdell yet");
            party.Flags.Set("flag.m7-started", true);
            Assert.That(DailyLife.Known(all, party).Select(s => s.Person), Does.Contain("Bishop Anselm"));
            party.Flags.Set("flag.m7-done", true);
            Assert.That(DailyLife.Known(all, party).Select(s => s.Person), Does.Not.Contain("Bishop Anselm"), "gone after the council");
        }

        [Test]
        public void RainOnARoutine_SendsWanderersToShelter_AndLeavesWorkAlone()
        {
            var shopper = Registry.Get<RoutineData>("routine.silverdell-shopper");
            var wander = shopper.Slots.First(s => s.Activity == RoutineData.Wander);
            var wet = DailyLife.RoutineInRain(wander);
            Assert.That(wet.Activity, Is.EqualTo(RoutineData.Work));
            Assert.That(wet.Spots, Is.EqualTo(new[] { wander.Shelter }));
            var child = Registry.Get<RoutineData>("routine.silverdell-child").Slots.First(s => s.Activity == RoutineData.Wander);
            Assert.That(DailyLife.RoutineInRain(child).Activity, Is.EqualTo(RoutineData.Home), "children go home");
            var vendor = Registry.Get<RoutineData>("routine.silverdell-market-vendor").Slots.First(s => s.Activity == RoutineData.Work);
            Assert.That(DailyLife.RoutineInRain(vendor), Is.SameAs(vendor));
        }
    }
}
