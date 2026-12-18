using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.World;
using Crpg.Rules.Dice;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>FF-15: market day and the town's calendar events run on schedule (a two-week time-lapse).</summary>
    public class TownEventTests
    {
        private const string Scene = "Silverdell";

        private static void At(PartyState party, int day, int hour)
        {
            var target = ((day - 1) * (long)PartyClock.MinutesPerDay) + (hour * 60L);
            party.Clock.Advance((int)(target - party.Clock.Minutes));
        }

        private static Crpg.Game.Exploration.LifeStep StepOf(PartyState party, string personId)
        {
            var person = party.Registry.Get<PersonData>(personId);
            if (string.IsNullOrEmpty(person.ScheduleId) || !party.Registry.TryGet<ScheduleData>(person.ScheduleId, out var schedule))
            {
                return null; // someone with no day of their own (a traveller, the party's own)
            }

            var context = new PeopleContext { FlagSet = party.Flags.GetBool, Events = TownEvents.On(party, party.Clock.Day, Activities.Hour(party)) };
            return TownPeople.Now(person, schedule, party.Clock.Minutes, context, Week.Settings(party.Registry));
        }

        [Test]
        public void TimeLapse_TwoWeeks_EveryEventOnItsDays()
        {
            var party = YarnRun.NewParty();
            var seen = new Dictionary<string, List<(int day, int hour)>>();
            for (var day = 1; day <= 14; day++)
            {
                for (var hour = 0; hour < 24; hour++)
                {
                    foreach (var e in TownEvents.On(party, day, hour))
                    {
                        (seen.TryGetValue(e.Id, out var list) ? list : seen[e.Id] = new List<(int, int)>()).Add((day, hour));
                    }
                }
            }

            string Weekday(int day) => Week.Weekday(day, Week.Settings(party.Registry));
            var market = seen["event.silverdell.market-day"];
            Assert.That(market.Select(s => s.day).Distinct(), Is.EquivalentTo(new[] { 3, 10 }), "market day falls on Wendelsday each week");
            Assert.That(market.All(s => Weekday(s.day) == "Wendelsday" && s.hour >= 7 && s.hour < 16), Is.True);
            Assert.That(seen["event.silverdell.funeral"].Select(s => s.day).Distinct(), Is.EquivalentTo(new[] { 8 }), "the burying on the first Marasday after the blast");
            Assert.That(seen["event.silverdell.dice-night"].All(s => Weekday(s.day) == "Isoldesday" && s.hour >= 19), Is.True);
            Assert.That(seen["event.silverdell.dice-night"].Select(s => s.day).Distinct().Count(), Is.EqualTo(2));
            Assert.That(seen["event.silverdell.company-drill"].All(s => Weekday(s.day) == "Aldricsday" && s.hour >= 8 && s.hour < 11), Is.True);
            Assert.That(seen["event.silverdell.compact-moot"].Select(s => s.day).Distinct().Count(), Is.EqualTo(2));
            Assert.That(seen["event.silverdell.wedding-feast"].Select(s => s.day).Distinct(), Is.EquivalentTo(new[] { 13 }));
            Assert.IsFalse(seen.ContainsKey("event.silverdell.wendels-day"), "Wendel's Day falls before the story in the first release");
        }

        [Test]
        public void Events_MovePeople_ForTheirHours()
        {
            var party = YarnRun.NewParty();
            At(party, 3, 10); // market day, mid-morning
            var miners = party.Registry.OfType<PersonData>().Where(p => (p.Role ?? string.Empty).Contains("miner")).ToList();
            Assert.That(miners.Count(m => StepOf(party, m.Id)?.Reason == "event"), Is.GreaterThan(0), "miners spend their day off at the market");
            At(party, 8, 12); // the burying
            Assert.AreEqual("at the burying", StepOf(party, "person.father-tobin").Where);
            Assert.AreEqual("at the burying", StepOf(party, "person.hester-coombs").Where);
            At(party, 9, 19); // Corvinsday evening: the Compact moot
            Assert.AreEqual("at the Compact moot in the guildhall", StepOf(party, "person.brunna-ironvein").Where);
            At(party, 13, 17); // the wedding feast
            Assert.That(party.Registry.OfType<PersonData>().Count(p => StepOf(party, p.Id)?.Where == "at the wedding feast on the green"), Is.GreaterThan(10));
            At(party, 13, 23); // after the feast, people are home again
            Assert.That(party.Registry.OfType<PersonData>().Count(p => StepOf(party, p.Id)?.Reason == "event"), Is.Zero);
        }

        [Test]
        public void MarketDay_CheaperFood_OwnMusic_FlagsInStep()
        {
            var party = YarnRun.NewParty();
            At(party, 3, 10);
            Assert.AreEqual(0.8, TownEvents.FoodFactor(party, Scene, "item.rations"), 1e-9);
            Assert.AreEqual(1.0, TownEvents.FoodFactor(party, Scene, "item.rapier"), 1e-9);
            Assert.AreEqual("audio.music.lucky-strike", TownEvents.Music(party, Scene, "area.silverdell-diggings"));
            Assert.IsNull(TownEvents.Music(party, Scene, "area.silverdell-old-dell"));
            TownEvents.Sync(party);
            Assert.IsTrue(party.Flags.GetBool("flag.event-market-day"));
            At(party, 4, 10);
            TownEvents.Sync(party);
            Assert.IsFalse(party.Flags.GetBool("flag.event-market-day"));
            Assert.AreEqual(1.0, TownEvents.FoodFactor(party, Scene, "item.rations"), 1e-9);
        }

        [Test]
        public void Pickpocket_StealsOnASuccess_IsCaughtOnAFailure_OnceADay()
        {
            var party = YarnRun.NewParty();
            party.Purse.Add(1000);
            At(party, 3, 10);
            Assert.IsNull(TownEvents.TryPickpocket(party, Scene, "area.silverdell-old-dell", new ScriptedDiceRoller(20)), "only in the Diggings");
            var before = party.Purse.Copper;
            StringAssert.Contains("lighter", TownEvents.TryPickpocket(party, Scene, "area.silverdell-diggings", new ScriptedDiceRoller(20)));
            Assert.AreEqual(before - System.Math.Min(300, before / 10), party.Purse.Copper);
            Assert.IsNull(TownEvents.TryPickpocket(party, Scene, "area.silverdell-diggings", new ScriptedDiceRoller(20)), "once a day");
            At(party, 10, 10); // next market day: a natural 1 fails
            StringAssert.Contains("empty-handed", TownEvents.TryPickpocket(party, Scene, "area.silverdell-diggings", new ScriptedDiceRoller(1)));
            Assert.IsTrue(party.Flags.GetBool("flag.pickpocket-caught"));
            At(party, 17, 10);
            Assert.IsNull(TownEvents.TryPickpocket(party, Scene, "area.silverdell-diggings", new ScriptedDiceRoller(20)), "caught once, he keeps away");
        }
    }
}
