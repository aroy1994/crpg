using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Party;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>V-1: time of day, routines on the clock, overheard barks by story flags, and waking in the morning.</summary>
    public class TownLifeTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static long At(int day, int hour, int minute = 0) => ((day - 1) * PartyClock.MinutesPerDay) + (hour * 60) + minute;

        [TestCase(0, DayPhase.Night)]
        [TestCase(5, DayPhase.Dawn)]
        [TestCase(7, DayPhase.Day)]
        [TestCase(12, DayPhase.Day)]
        [TestCase(18, DayPhase.Dusk)]
        [TestCase(21, DayPhase.Night)]
        public void ThePhases_FollowTheClock(int hour, DayPhase phase)
        {
            Assert.AreEqual(phase, TimeOfDay.Phase(At(3, hour)));
        }

        [Test]
        public void Daylight_RampsThroughDawnAndDusk()
        {
            Assert.AreEqual(1, TimeOfDay.Daylight(At(1, 12)));
            Assert.AreEqual(0, TimeOfDay.Daylight(At(1, 23)));
            Assert.AreEqual(0.5, TimeOfDay.Daylight(At(1, 6)), 0.001);
            Assert.AreEqual(0.5, TimeOfDay.Daylight(At(1, 19, 30)), 0.001);
            Assert.AreEqual(1, TimeOfDay.Twilight(At(1, 19, 30)), 0.001, "dusk's warm light peaks mid-way");
            Assert.IsFalse(TimeOfDay.LampsLit(At(1, 12)));
            Assert.IsTrue(TimeOfDay.LampsLit(At(1, 19)));
        }

        [Test]
        public void MinutesUntilHour_GoesToTheNextOne()
        {
            Assert.AreEqual(9 * 60, TimeOfDay.MinutesUntilHour(At(1, 0), 9));
            Assert.AreEqual(23 * 60, TimeOfDay.MinutesUntilHour(At(2, 10), 9), "past nine: tomorrow's");
            Assert.AreEqual(PartyClock.MinutesPerDay, TimeOfDay.MinutesUntilHour(At(2, 9), 9), "a whole day when it's nine now");
        }

        [Test]
        public void Routines_FollowTheHour_AndWrapPastMidnight()
        {
            var watch = Registry.Get<RoutineData>("routine.silverdell-watch");
            Assert.AreEqual(RoutineData.Work, Routines.SlotAt(watch, At(2, 12)).Activity);
            var night = Routines.SlotAt(watch, At(2, 2));
            Assert.AreEqual(RoutineData.Patrol, night.Activity, "the 18-6 slot runs past midnight");
            Assert.IsTrue(night.Lantern);
            var child = Registry.Get<RoutineData>("routine.silverdell-child");
            Assert.IsTrue(Routines.IsOut(child, At(2, 10)));
            Assert.IsFalse(Routines.IsOut(child, At(2, 22)), "children are home before dark");
        }

        [Test]
        public void TheTown_IsBusyAtMidday_AndQuietAtNight()
        {
            // The builder's 35 extras, by routine (GreyboxBuilder.Life.cs). Z-4: two more stallholders for the two-row
            // market, and a second washerwoman so each washing line has someone at it by day.
            var people = new (string routine, int count)[]
            {
                ("routine.silverdell-miner", 5), ("routine.silverdell-market-vendor", 5), ("routine.silverdell-shopper", 4),
                ("routine.silverdell-old-dell-folk", 3), ("routine.silverdell-child", 4), ("routine.silverdell-laundress", 2),
                ("routine.silverdell-watch", 2), ("routine.silverdell-carter", 2), ("routine.silverdell-tavern-regular", 2),
                ("routine.silverdell-company-soldier", 3), ("routine.silverdell-prospector", 3),
            };
            int Out(long when) => people.Sum(p => Routines.IsOut(Registry.Get<RoutineData>(p.routine), when) ? p.count : 0);
            Assert.AreEqual(35, people.Sum(p => p.count));
            Assert.That(Out(At(2, 12)), Is.InRange(25, 35), "midday");
            Assert.That(Out(At(2, 2)), Is.LessThan(12), "the small hours: the watch, the camp and a few late drinkers");
        }

        [Test]
        public void Barks_TwoPerVisit_NoRepeats_ANewAreaStartsAgain()
        {
            var party = YarnRun.NewParty();
            var barks = Registry.OfType<BarkData>().ToList();
            var picker = new BarkPicker();
            picker.Enter("area.silverdell-diggings");
            var first = picker.Next(barks, party, n => 0);
            var second = picker.Next(barks, party, n => 0);
            Assert.IsNotNull(first);
            Assert.IsNotNull(second);
            Assert.AreNotEqual(first, second);
            Assert.IsNull(picker.Next(barks, party, n => 0), "two per visit");
            picker.Enter("area.silverdell-old-dell");
            Assert.IsNotNull(picker.Next(barks, party, n => 0), "a new area, a new visit");
        }

        [Test]
        public void Barks_ChangeWithTheStory()
        {
            var party = YarnRun.NewParty();
            var barks = Registry.OfType<BarkData>().ToList();
            string[] Lines(string area) => BarkPicker.Current(barks, area, party).SelectMany(b => b.Lines).ToArray();

            Assert.Contains("No digging till the guild says so. Not one pick.", Lines("area.silverdell-diggings"));
            Assert.IsFalse(Lines("area.silverdell-diggings").Any(l => l.Contains("ring-stones")), "the ring-stones rumor waits for M6");

            party.Flags.Set("flag.m5-done", true);
            Assert.IsFalse(Lines("area.silverdell-diggings").Contains("No digging till the guild says so. Not one pick."), "after M5 the gate is open");
            Assert.Contains("Hired swords set that blast. Not gas, not bad luck.", Lines("area.silverdell-diggings"));

            party.Flags.Set("flag.m6-done", true);
            Assert.IsTrue(Lines("area.silverdell-old-dell").Any(l => l.Contains("ring-stones")));

            party.Flags.Set("flag.m7-done", true);
            Assert.Contains("Lords and bankers fighting over our silver. Same as ever.", Lines("area.silverdell-old-dell"));
            Assert.IsFalse(Lines("area.silverdell-old-dell").Any(l => l.Contains("ring-stones")));
        }

        [Test]
        public void TheGlovesLine_OnlyWhenTheMarkShowsButIsCovered()
        {
            var party = YarnRun.NewParty();
            var gloves = Registry.Get<BarkData>("bark.silverdell-gloves");
            Assert.IsFalse(BarkPicker.Current(new[] { gloves }, null, party).Any(), "no Mark showing yet");
        }

        [Test]
        public void BarkLines_KeepTheTownsfolkWording()
        {
            foreach (var bark in Registry.OfType<BarkData>())
            {
                foreach (var line in bark.Lines)
                {
                    StringAssert.DoesNotContain("Vigil", line, bark.Id);
                    StringAssert.DoesNotContain("ward stone", line, bark.Id);
                    StringAssert.DoesNotContain(": ", line, bark.Id);
                    Assert.That(line.Split(' ').Length, Is.LessThan(20), bark.Id);
                }
            }
        }

        [Test]
        public void WakingInTheChapel_IsThreeDaysLater_InTheMorning()
        {
            var party = YarnRun.NewParty();
            new YarnRun(party).Play("Chapel_Waking");
            Assert.AreEqual(4, party.Clock.Day);
            Assert.AreEqual(9 * 60, TimeOfDay.MinuteOfDay(party.Clock.Minutes));
        }
    }
}
