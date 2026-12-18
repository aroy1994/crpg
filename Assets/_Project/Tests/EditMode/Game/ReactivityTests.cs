using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Party;
using Crpg.Game.World;
using Crpg.Rules.Dice;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-7: the world remembers. Town states follow the story and the calendar (each one on in its moment and off
    /// outside it); companions have their own words for places, each said once; the town remembers deeds (thanks for
    /// the saved, word of a thief, a household that answers the door by what one of them remembers).
    /// </summary>
    public class ReactivityTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static TownStateData State(string id) => Registry.Get<TownStateData>("townstate.silverdell." + id);

        private static void Set(PartyState party, string flag)
        {
            if (Registry.Get<FlagData>(flag).Type == FlagType.Int)
            {
                party.Flags.Set(flag, 4);
            }
            else
            {
                party.Flags.Set(flag, true);
            }
        }

        private static PartyState With(params string[] flags)
        {
            var party = new PartyState(Registry);
            foreach (var flag in flags)
            {
                Set(party, flag);
            }

            return party;
        }

        // (state, flags, day, hour, expected): each state's moment, and a moment just outside it.
        private static IEnumerable<TestCaseData> Moments()
        {
            object[] Case(string state, string[] flags, int day, int hour, bool on) => new object[] { state, flags, day, hour, on };
            var none = Array.Empty<string>();
            var rows = new[]
            {
                Case("mourning", none, 1, 12, true),
                Case("mourning", new[] { "flag.m4-started" }, 3, 12, false),
                Case("funeral", none, 8, 12, true),
                Case("funeral", none, 8, 17, false),
                Case("funeral", none, 7, 12, false),
                Case("funeral", none, 15, 12, false),
                Case("graves-flowered", none, 9, 12, true),
                Case("graves-flowered", none, 8, 12, false),
                Case("rook-posters", new[] { "flag.rook-arrived" }, 3, 12, true),
                Case("rook-posters", new[] { "flag.rook-arrived", "flag.m4-started" }, 5, 12, true),
                Case("rook-posters", none, 3, 12, false),
                Case("rook-posters", new[] { "flag.rook-arrived", "flag.night-before-started" }, 9, 12, false),
                Case("blackwood-diggings", new[] { "flag.m4-vane-visited" }, 6, 12, true),
                Case("blackwood-diggings", new[] { "flag.m4-vane-visited" }, 6, 22, false),
                Case("blackwood-diggings", new[] { "flag.m4-vane-visited", "flag.m7-done" }, 9, 12, false),
                Case("night-before-company", new[] { "flag.night-before-started" }, 9, 21, true),
                Case("night-before-company", new[] { "flag.night-before-started", "flag.night-before-done" }, 9, 21, false),
                Case("after-council-glad", new[] { "flag.m7-done", "flag.m7-sale-cancelled" }, 10, 12, true),
                Case("after-council-glad", new[] { "flag.m7-done" }, 10, 12, false),
                Case("after-council-sullen", new[] { "flag.m7-done" }, 10, 12, true),
                Case("after-council-sullen", new[] { "flag.m7-done", "flag.m7-sale-cancelled" }, 10, 12, false),
                Case("blackwood-sold", new[] { "flag.m7-done", "flag.m7-proof-blackwood" }, 10, 12, true),
                Case("blackwood-sold", new[] { "flag.m7-proof-blackwood" }, 8, 12, false),
                Case("frost", none, 18, 6, true),
                Case("frost", none, 18, 10, false),
                Case("frost", none, 17, 6, false),
                Case("corvins-night", none, 29, 20, true),
                Case("corvins-night", none, 28, 20, false),
                Case("corvins-night", none, 29, 12, false),
            };
            return rows.Select(r => new TestCaseData(r).SetName($"TownState_{r[0]}_{((string[])r[1]).Length}flags_day{r[2]}_{r[3]}h_{((bool)r[4] ? "On" : "Off")}"));
        }

        [TestCaseSource(nameof(Moments))]
        public void EachTownState_ShowsInItsMoment_AndNotOutsideIt(string state, string[] flags, int day, int hour, bool on)
        {
            var party = With(flags);
            Assert.That(TownStates.IsOn(party, State(state), day, hour), Is.EqualTo(on));
        }

        [Test]
        public void TheTownStates_CoverTheSpec_AndEachShowsOrHidesSomething()
        {
            var states = Registry.OfType<TownStateData>().Where(s => s.Scene == "Silverdell").ToList();
            Assert.That(states.Count, Is.GreaterThanOrEqualTo(10));
            foreach (var id in new[] { "mourning", "funeral", "graves-flowered", "rook-posters", "blackwood-diggings", "night-before-company", "after-council-glad", "after-council-sullen", "frost", "corvins-night" })
            {
                Assert.That(Registry.TryGet<TownStateData>("townstate.silverdell." + id, out var s), Is.True, id);
                Assert.That(s.Vignettes.Count + s.Wear.Count + s.People.Count + s.Hide.Count, Is.Positive, id);
                Assert.That(s.Why, Is.Not.Empty, id);
            }

            Assert.That(State("frost").Wear.All(w => w.Kind == "frost"), Is.True);
            Assert.That(State("funeral").People.Count, Is.EqualTo(6));
            Assert.That(states.SelectMany(s => s.Vignettes).SelectMany(v => v.Pieces).All(p => !p.Model.Contains("PH_")), Is.True, "no placeholders");
        }

        [Test]
        public void Hours_WrapPastMidnight()
        {
            Assert.That(TownStates.InHours(22, 20, 5), Is.True);
            Assert.That(TownStates.InHours(3, 20, 5), Is.True);
            Assert.That(TownStates.InHours(12, 20, 5), Is.False);
            Assert.That(TownStates.InHours(12, null, null), Is.True);
            Assert.That(TownStates.InHours(9, 5, 9), Is.False, "the end hour is out");
        }

        // ---- Companion lines ----

        private static List<BarkData> Lines(string companion = null) =>
            Registry.OfType<BarkData>().Where(b => b.Companion != null && (companion == null || b.Companion == companion)).ToList();

        [Test]
        public void TheCompanions_HaveAboutFortyLinesForPlaces_EachAtAKnownPlace()
        {
            Assert.That(Lines().Count, Is.InRange(36, 44));
            foreach (var companion in new[] { "companion.wren-ashby", "companion.tobias-underhill", "companion.aurelian-vance" })
            {
                Assert.That(Lines(companion).Count, Is.GreaterThanOrEqualTo(12), companion);
            }

            var spots = new HashSet<string>(Registry.OfType<ActivitySetData>().SelectMany(s => s.Spots).Select(s => s.Id));
            foreach (var line in Lines().Where(l => l.Spot != null))
            {
                Assert.That(spots, Does.Contain(line.Spot), line.Id);
            }

            Assert.That(Lines().Count(l => l.Spot == "act.silverdell.dice"), Is.GreaterThanOrEqualTo(5), "reactions to the dice game");
        }

        [Test]
        public void ACompanionLine_IsSaidOnce_OnlyNearItsPlace()
        {
            var party = new PartyState(Registry);
            var fresh = Registry.Get<BarkData>("bark.wren.fresh-row");
            Assert.That(CompanionLines.Due(party, "companion.wren-ashby", b => false), Is.Empty, "nowhere near");
            Assert.That(CompanionLines.Due(party, "companion.wren-ashby", b => b == fresh).Single(), Is.EqualTo(fresh));
            Assert.That(CompanionLines.Due(party, "companion.tobias-underhill", b => b == fresh), Is.Empty, "Wren's, not Tobs's");
            CompanionLines.Said(party, fresh);
            Assert.That(CompanionLines.Due(party, "companion.wren-ashby", b => b == fresh), Is.Empty, "once");
        }

        [Test]
        public void TheDiceTable_WrenAfterABigWin_TobsAfterACaughtCheat()
        {
            var party = new PartyState(Registry);
            bool AtDice(BarkData b) => b.Spot == "act.silverdell.dice";
            Assert.That(CompanionLines.Due(party, "companion.wren-ashby", AtDice).First().Id, Is.EqualTo("bark.wren.dice"));
            Activities.DiceRound(party, 5, new ScriptedDiceRoller(6, 6, 1, 1));
            Assert.That(party.Flags.GetBool("flag.dice-won-big"), Is.True, "a round won at the top stake");
            Assert.That(CompanionLines.Due(party, "companion.wren-ashby", AtDice).First().Id, Is.EqualTo("bark.wren.dice-won"), "the win comes first");

            Assert.That(CompanionLines.Due(party, "companion.tobias-underhill", AtDice).Select(b => b.Id), Is.EqualTo(new[] { "bark.tobs.dice" }));
            party.Flags.Set("flag.dice-caught", true);
            Assert.That(CompanionLines.Due(party, "companion.tobias-underhill", AtDice).First().Id, Is.EqualTo("bark.tobs.dice-caught"));
        }

        [Test]
        public void TobsOnShackLane_OnlyAtNight()
        {
            var party = new PartyState(Registry);
            var lane = Registry.Get<BarkData>("bark.tobs.shack-lane");
            party.Clock.Advance(12 * 60);
            Assert.That(CompanionLines.Due(party, "companion.tobias-underhill", b => b == lane), Is.Empty);
            party.Clock.Advance(10 * 60);
            Assert.That(CompanionLines.Due(party, "companion.tobias-underhill", b => b == lane).Single(), Is.EqualTo(lane));
        }

        [Test]
        public void TheTownsfolk_NeverSayACompanionsLine()
        {
            var party = new PartyState(Registry);
            party.Flags.Set("flag.dice-won-big", true);
            var heard = BarkPicker.Current(Registry.OfType<BarkData>(), "area.silverdell-diggings", party).ToList();
            Assert.That(heard.Any(b => b.Companion != null), Is.False);
        }

        // ---- Deeds ----

        [Test]
        public void TheSavedMiners_AreRemembered_ByTheIntFlag()
        {
            var party = new PartyState(Registry);
            PeopleReactions.RememberStory(party, Week.Settings(Registry));
            Assert.That(party.People.Remembers("person.durgan-ironvein", "helped"), Is.False);
            party.Flags.Set("flag.m3-miners-saved", 2);
            PeopleReactions.RememberStory(party, Week.Settings(Registry));
            Assert.That(party.People.Remembers("person.durgan-ironvein", "helped"), Is.True, "an int flag counts when above zero");
        }

        [Test]
        public void ThoseSaved_ThankTheParty_InTheirOwnWords()
        {
            var settings = Week.Settings(Registry);
            var party = new PartyState(Registry);
            var dace = Registry.Get<PersonData>("person.dace-hollin");
            Assert.That(PeopleReactions.DeedLines(dace, party, settings), Is.Null);
            party.Flags.Set("flag.m1-miner-saved", true);
            Assert.That(PeopleReactions.GreetingFor(dace, party, settings), Is.EqualTo(Greeting.Warm));
            Assert.That(PeopleReactions.DeedLines(dace, party, settings), Is.EqualTo(settings.Memory("saved-them").Lines));
        }

        [Test]
        public void WordOfATheft_GoesRound_ForAWeek()
        {
            var settings = Week.Settings(Registry);
            var party = new PartyState(Registry);
            var brack = Registry.Get<PersonData>("person.ludo-brack");
            var word = Registry.Get<BarkData>("bark.silverdell-thief-word");
            Assert.That(PeopleReactions.GreetingFor(brack, party, settings), Is.EqualTo(Greeting.Polite));
            party.Flags.Set(settings.ThiefDayFlag, party.Clock.Day);
            Assert.That(PeopleReactions.GreetingFor(brack, party, settings), Is.EqualTo(Greeting.Wary));
            Assert.That(BarkPicker.Current(new[] { word }, null, party), Is.Not.Empty);

            party.Clock.Advance(settings.ThiefWordDays * PartyClock.MinutesPerDay);
            Assert.That(PeopleReactions.GreetingFor(brack, party, settings), Is.EqualTo(Greeting.Polite), "forgotten after a week");
            Assert.That(BarkPicker.Current(new[] { word }, null, party), Is.Empty);
        }

        [Test]
        public void AHousehold_TakesThePartyAsOneOfItTakesIt()
        {
            var settings = Week.Settings(Registry);
            var touch = Comfort.Settings(Registry).Touch;
            var coombs = touch.Home("home.coombs");
            Assert.That(coombs.Welcome, Is.Not.Empty);
            Assert.That(coombs.Shut, Is.Not.Empty);
            var hester = Registry.Get<PersonData>("person.hester-coombs");

            var kind = new PartyState(Registry);
            kind.People.Remember("person.pip-coombs", "mem.pip-coombs.lucky-stone-kind");
            Assert.That(PeopleReactions.Warmth(hester.Id, kind, settings), Is.EqualTo(1), "half of Pip's warmth");
            kind.People.Remember("person.hester-coombs", "helped");
            Assert.That(PeopleReactions.GreetingFor(hester, kind, settings), Is.EqualTo(Greeting.Warm));
            kind.Clock.Advance(19 * 60);
            Assert.That(Touch.Knock(kind, "home.coombs"), Is.EqualTo(coombs.Welcome), "home in the evening, and glad of the party");

            var thief = new PartyState(Registry);
            thief.People.Remember("person.hester-coombs", "stole");
            thief.Clock.Advance(12 * 60);
            Assert.That(Touch.HomeLocked(thief, "home.coombs"), Is.Not.Null, "barred at noon");
            Assert.That(Touch.Knock(thief, "home.coombs"), Is.EqualTo(coombs.Shut));
        }
    }
}
