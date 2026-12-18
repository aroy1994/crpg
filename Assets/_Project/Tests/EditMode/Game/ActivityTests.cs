using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Dialogue;
using Crpg.Game.Party;
using Crpg.Game.World;
using Crpg.Rules.Checks;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-4: things to do in the valley. Gathering, hunting and fishing (once a day per patch, run or pool, by the
    /// check's total), selling to Pike and the kitchen, shrine blessings (one a day, status bonuses that replace each
    /// other, longer for the saint's own cleric, refused while a strike stands), candles, the memorial's stages, the
    /// job board's cycles, fair and cheated dice, arm-wrestling, a bed; none of it pays better than the story; all of
    /// it saved.
    /// </summary>
    public class ActivityTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static ActivitySettingsData Settings => Activities.Settings(Registry);

        private static ActivitySpotData Spot(string id) => Activities.Spot(Registry, id);

        private static CheckAttempt Attempt(int total, int natural = 10, DegreeOfSuccess? degree = null) => new CheckAttempt
        {
            Total = total,
            NaturalRoll = natural,
            Degree = degree ?? (total >= 15 ? DegreeOfSuccess.Success : DegreeOfSuccess.Failure),
        };

        private static int Carried(PartyState party, string item) =>
            party.Members.SelectMany(m => m.Inventory.AllItems).Where(i => i.Item.Id == item).Sum(i => System.Math.Max(1, i.Quantity));

        private static void Give(PartyState party, string item) => new DialogueApi(party).GiveItem(item);

        /// <summary>Rolls a set sequence of numbers, then repeats the last.</summary>
        private sealed class Sequence : Crpg.Rules.Dice.IDiceRoller
        {
            private readonly Queue<int> _rolls;
            private int _last = 1;

            public Sequence(params int[] rolls) => _rolls = new Queue<int>(rolls);

            public int Roll(int sides)
            {
                if (_rolls.Count > 0)
                {
                    _last = _rolls.Dequeue();
                }

                return System.Math.Max(1, System.Math.Min(_last, sides));
            }
        }

        [Test]
        public void TheSettings_AreSound_AndEverySpotIsPlayable()
        {
            Assert.That(Settings.Check(), Is.Empty);
            foreach (var set in Registry.OfType<ActivitySetData>())
            {
                Assert.That(set.CheckFields(), Is.Empty, set.Id);
                foreach (var spot in set.Spots)
                {
                    Assert.That(YarnRun.NodeExists(spot.Node), Is.True, spot.Id + " " + spot.Node);
                }
            }

            foreach (var item in Settings.Herbs.Select(h => h.Item).Concat(Settings.Game.Select(g => g.Item)).Concat(Settings.Fish.Select(f => f.Item))
                         .Concat(Settings.Blessings.Select(b => b.Item)).Concat(new[] { Settings.BootItem, Settings.StoneItem }))
            {
                Assert.That(Registry.TryGet<ItemData>(item, out _), Is.True, item);
            }

            foreach (var flag in Settings.Jobs.Jobs.SelectMany(j => j.Requires.Concat(j.Sets)).Concat(Settings.Memorial.Stages.SelectMany(s => s.AnyFlags))
                         .Concat(Settings.Fish.Where(f => f.LandedFlag != null).Select(f => f.LandedFlag)).Append(Settings.Dice.CaughtFlag))
            {
                Assert.That(Registry.TryGet<FlagData>(flag, out _), Is.True, flag);
            }

            // Every saint with a shrine in Silverdell has a blessing (St. Morwen has none there).
            Assert.That(Settings.Blessings.Select(b => b.Saint), Is.EquivalentTo(new[] { "saint.wendel", "saint.mara", "saint.corvin", "saint.gerard", "saint.aldric", "saint.isolde", "saint.hilde" }));
            var shrines = Registry.OfType<ActivitySetData>().SelectMany(s => s.Spots).Where(s => s.Kind == ActivityKinds.Shrine).Select(s => s.Saint);
            Assert.That(shrines, Is.EquivalentTo(Settings.Blessings.Select(b => b.Saint)));
            Assert.That(Settings.Jobs.Jobs.Count, Is.EqualTo(9));
            Assert.That(Registry.TryGet<EncounterData>(Settings.Jobs.Job("job.strike-cellar").Encounter, out _), Is.True);
        }

        [Test]
        public void Gathering_FindsWhatTheTotalReaches_OnceADay()
        {
            var party = YarnRun.NewParty();
            var ditch = Spot("act.silverdell.damp-ditch");
            Assert.That(Activities.Gather(party, ditch, Attempt(16), n => 0), Is.Empty, "knitbone needs 18");
            Assert.That(Activities.CanUse(party, ditch.Id), Is.False, "once a day");
            party.Clock.Advance(PartyClock.MinutesPerDay);
            Assert.That(Activities.CanUse(party, ditch.Id), Is.True, "tomorrow");
            Assert.That(Activities.Gather(party, ditch, Attempt(18), n => 0).Select(i => i.Id), Is.EqualTo(new[] { "item.herb-knitbone" }));

            var field = Spot("act.silverdell.field-edge");
            var two = Activities.Gather(party, field, Attempt(25, 18, DegreeOfSuccess.CriticalSuccess), n => 1);
            Assert.That(two.Select(i => i.Id), Is.EqualTo(new[] { "item.herb-yarrow", "item.herb-yarrow" }), "a critical success finds two");
            Assert.That(Activities.Gather(party, Spot("act.silverdell.road-verge"), Attempt(9), n => 0), Is.Empty, "a failure finds nothing");
        }

        [Test]
        public void Herbs_AreLearned_AndPikePaysByTheNumbers()
        {
            var party = YarnRun.NewParty();
            Give(party, "item.herb-knitbone");
            Give(party, "item.herb-feverfew");
            Assert.That(Activities.UnknownCarried(party).Count(), Is.EqualTo(2));
            Assert.That(Activities.LearnCarried(party), Is.EqualTo(2));
            Assert.That(party.Activities.LastResult, Does.Contain("For the head").And.Not.Contain(": "));
            Assert.That(Activities.UnknownCarried(party), Is.Empty);
            var before = party.Purse.Copper;
            Assert.That(Activities.SellAll(party, "herbs"), Is.EqualTo(3), "knitbone 2 cp, feverfew 1 cp");
            Assert.That(party.Purse.Copper, Is.EqualTo(before + 3));
            Assert.That(Carried(party, "item.herb-knitbone"), Is.Zero);
        }

        [Test]
        public void Hunting_TracksByTotal_AndOneStrikeTakesIt()
        {
            var party = YarnRun.NewParty();
            var stubble = Spot("act.silverdell.stubble");
            Assert.That(Activities.Track(party, stubble, Attempt(16)), Is.EqualTo("item.game-rabbit"), "16 follows a rabbit, not a hare");
            Assert.That(Activities.Strike(party, new Sequence(20)), Is.True);
            party.Clock.Advance(PartyClock.MinutesPerDay);
            Assert.That(Activities.Track(party, stubble, Attempt(18)), Is.EqualTo("item.game-brown-hare"));
            var (_, modifier) = Activities.BestStrike(party);
            Assert.That(1 + modifier, Is.LessThan(Settings.SmallGameAc), "a natural 1 misses at level 1");
            Assert.That(Activities.Strike(party, new Sequence(1)), Is.False);
            Assert.That(party.Activities.Tracking, Is.Null, "one Strike per tracking");
            Assert.That(Settings.Game.Select(g => g.Item), Has.None.Contains("deer"), "the Lady's deer are never hunted");
        }

        [Test]
        public void Fishing_FollowsTheWater_AndTheRareOneNeedsLanding()
        {
            var party = YarnRun.NewParty();
            Assert.That(Activities.Cast(party, Spot("act.silverdell.grey-water"), Attempt(30)), Is.EqualTo("item.junk-old-boot"));
            Assert.That(Activities.Cast(party, Spot("act.silverdell.riffles"), Attempt(16)), Is.EqualTo("item.fish-brown-trout"));
            Assert.That(Activities.Cast(party, Spot("act.silverdell.clearspring-brook"), Attempt(5)), Is.EqualTo("item.fish-minnows"), "bait needs no check");
            Assert.That(Activities.Cast(party, Spot("act.silverdell.deep-pool"), Attempt(18)), Is.EqualTo("item.fish-grayling"));
            party.Clock.Advance(PartyClock.MinutesPerDay);
            Assert.That(Activities.Cast(party, Spot("act.silverdell.deep-pool"), Attempt(5, 1, DegreeOfSuccess.CriticalFailure)), Is.EqualTo("item.fish-stone-loach"));
            party.Clock.Advance(PartyClock.MinutesPerDay);
            Assert.That(Activities.Cast(party, Spot("act.silverdell.deep-pool"), Attempt(26, 20, DegreeOfSuccess.CriticalSuccess)), Is.Null);
            Assert.That(party.Activities.RareHooked, Is.True, "a natural 20 at the Deep Pool");
            Assert.That(Activities.Land(party, Attempt(20, 10, DegreeOfSuccess.Failure)), Is.Null, "Athletics DC 25 failed: gone");
            party.Clock.Advance(PartyClock.MinutesPerDay);
            Activities.Cast(party, Spot("act.silverdell.deep-pool"), Attempt(26, 20, DegreeOfSuccess.CriticalSuccess));
            Assert.That(Activities.Land(party, Attempt(25, 15, DegreeOfSuccess.Success)), Is.EqualTo("item.fish-old-bishop"));
            Assert.That(party.Flags.GetBool("flag.old-bishop-landed"), Is.True);
            party.Clock.Advance(PartyClock.MinutesPerDay);
            Activities.Cast(party, Spot("act.silverdell.deep-pool"), Attempt(26, 20, DegreeOfSuccess.CriticalSuccess));
            Assert.That(party.Activities.RareHooked, Is.False, "there's only one Old Bishop");
        }

        [Test]
        public void ABlessing_IsAStatusBonus_OnceADay_AndANewOneReplacesIt()
        {
            var party = YarnRun.NewParty();
            var hero = party.MainCharacter;
            var survival = hero.Character.GetStatistic("skill.survival").Modifier;
            Assert.That(Activities.Pray(party, "saint.gerard"), Is.EqualTo(Activities.Blessed));
            Assert.That(hero.Character.GetStatistic("skill.survival").Modifier, Is.EqualTo(survival + 1));
            Assert.That(Activities.Pray(party, "saint.wendel"), Is.EqualTo(Activities.Already), "once a day per character");

            party.Clock.Advance(PartyClock.MinutesPerDay);
            var athletics = hero.Character.GetStatistic("skill.athletics").Modifier;
            Assert.That(Activities.Pray(party, "saint.wendel"), Is.EqualTo(Activities.Blessed));
            Assert.That(hero.Character.GetStatistic("skill.athletics").Modifier, Is.EqualTo(athletics + 1));
            Assert.That(hero.Character.GetStatistic("skill.survival").Modifier, Is.EqualTo(survival), "the new blessing replaces the old");

            // "Until your next rest": a rest ends St. Gerard's.
            party.Clock.Advance(PartyClock.MinutesPerDay);
            Activities.Pray(party, "saint.gerard");
            PartyCare.Rest(party);
            Assert.That(hero.Character.GetStatistic("skill.survival").Modifier, Is.EqualTo(survival));
        }

        [Test]
        public void TheSaintsOwnCleric_IsBlessedTwiceAsLong_AndRefusedWithAStrike()
        {
            var party = new PartyState(Registry);
            var cleric = Registry.Get<BuildData>("build.quickstart-cleric").Clone();
            cleric.SaintId = "saint.hilde";
            party.Add(cleric);
            Assert.That(Activities.Pray(party, "saint.hilde"), Is.EqualTo(Activities.Blessed));
            var buff = party.MainCharacter.Buffs.Active.Single(b => b.Item.Id == "item.blessing-hilde");
            Assert.That(buff.EndsAtSecond - party.Clock.Seconds, Is.EqualTo(120 * 60), "two hours, not one");

            party.Clock.Advance(PartyClock.MinutesPerDay);
            party.Flags.Set(PartyState.AnathemaStrikesFlag, 1);
            Assert.That(Activities.Pray(party, "saint.hilde"), Is.EqualTo(Activities.Refused), "Hilde forbids the Mark's bargains");
            Assert.That(Activities.Pray(party, "saint.mara"), Is.EqualTo(Activities.Blessed), "other saints still hear");
        }

        [Test]
        public void StMara_HealsLevelHitPoints_AtOnce()
        {
            var party = YarnRun.NewParty();
            var c = party.MainCharacter.Character;
            c.TakeDamage(5);
            var hp = c.HitPoints;
            Activities.Pray(party, "saint.mara");
            Assert.That(c.HitPoints, Is.EqualTo(hp + c.Level));
        }

        [Test]
        public void TheMemorial_GrowsWithTheStory_AndWithGifts()
        {
            var party = YarnRun.NewParty();
            party.Purse.Add(20);
            Assert.That(Activities.MemorialStage(party), Is.EqualTo(0));
            party.Flags.Set("flag.rook-arrived", true);
            Assert.That(Activities.MemorialStage(party), Is.EqualTo(1));
            Give(party, "item.mine-stone");
            Assert.That(Activities.Contribute(party, true), Is.True);
            Assert.That(Carried(party, "item.mine-stone"), Is.Zero);
            Assert.That(Activities.Contribute(party, true), Is.False, "no stone left");
            var copper = party.Purse.Copper;
            for (var i = 0; i < 9; i++)
            {
                Assert.That(Activities.Contribute(party, false), Is.True);
            }

            Assert.That(party.Purse.Copper, Is.EqualTo(copper - 9));
            Assert.That(Activities.MemorialStage(party), Is.EqualTo(2), "ten contributions bring the cut stone");
            party.Flags.Set("flag.m7-done", true);
            Assert.That(Activities.MemorialStage(party), Is.EqualTo(3));
        }

        [Test]
        public void TheJobBoard_ShowsTwoOrThree_TheSameAllCycle_AndPaysForGoodWork()
        {
            var party = YarnRun.NewParty();
            var seen = new HashSet<string>();
            for (var cycle = 0; cycle < 12; cycle++)
            {
                var board = Activities.Board(party).Select(j => j.Id).ToList();
                Assert.That(board.Count, Is.InRange(Settings.Jobs.MinShown, Settings.Jobs.MaxShown));
                Assert.That(board, Has.None.EqualTo("job.pike-escort"), "Pike wants company only after Rook comes");
                party.Clock.Advance(PartyClock.MinutesPerDay);
                Assert.That(Activities.Board(party).Select(j => j.Id), Is.EqualTo(board), "the same within a cycle");
                party.Clock.Advance(PartyClock.MinutesPerDay * (Settings.Jobs.RefreshDays - 1));
                seen.UnionWith(board);
            }

            Assert.That(seen.Count, Is.GreaterThanOrEqualTo(6), "the board changes");
            party.Flags.Set("flag.rook-arrived", true);
            var job = Activities.Board(party).First(j => !string.IsNullOrEmpty(j.Skill));
            var before = party.Purse.Copper;
            Assert.That(Activities.DoJob(party, job.Id, Attempt(9)), Is.Zero, "bad work isn't paid");
            Assert.That(Activities.Board(party).Select(j => j.Id), Has.None.EqualTo(job.Id), "done jobs come down");
            Assert.That(party.Purse.Copper, Is.EqualTo(before));
            var next = Activities.Board(party).FirstOrDefault();
            if (next != null)
            {
                Assert.That(Activities.DoJob(party, next.Id, Attempt(20)), Is.EqualTo(next.PayCopper));
            }
        }

        [Test]
        public void Dice_AreFair_AndCheatsCaughtAreThrownOut()
        {
            var party = YarnRun.NewParty(("build.wren-ashby", 0));
            party.Purse.Add(50);
            Assert.That(Activities.DiceRound(party, 3, new Sequence(6, 6, 1, 1)), Is.EqualTo(3));
            Assert.That(Activities.DiceRound(party, 9, new Sequence(1, 1, 6, 6)), Is.EqualTo(-5), "no stake above 5 cp");
            Assert.That(Activities.DiceRound(party, 2, new Sequence(3, 3, 3, 3, 6, 6, 1, 1)), Is.EqualTo(2), "a draw throws again");
            var wren = party.Standing.Get("companion.wren-ashby");
            Assert.That(Activities.CheatRound(party, 5, "person.rab-grieve", Attempt(20)), Is.EqualTo(5));
            Assert.That(party.Standing.Get("companion.wren-ashby"), Is.EqualTo(wren - 3), "Wren disapproves");
            Assert.That(Activities.Barred(party), Is.False);
            Assert.That(Activities.CheatRound(party, 5, "person.rab-grieve", Attempt(2, 1, DegreeOfSuccess.CriticalFailure)), Is.EqualTo(-5));
            Assert.That(Activities.Barred(party), Is.True);
            Assert.That(party.Flags.GetBool("flag.dice-caught"), Is.True);
            Assert.That(party.People.Remembers("person.rab-grieve", "mem.rab.dice-caught"), Is.True);
            party.Clock.Advance(PartyClock.MinutesPerDay);
            Assert.That(Activities.Barred(party), Is.False, "welcome again in the morning");
        }

        [Test]
        public void ArmWrestling_PaysAShilling_AndBeatingUrselIsRemembered()
        {
            var party = YarnRun.NewParty();
            party.Purse.Add(30);
            var copper = party.Purse.Copper;
            Assert.That(Activities.Wrestled(party, "person.ursel-gill", true), Is.EqualTo(10));
            Assert.That(party.People.Remembers("person.ursel-gill", "mem.ursel.arm-wrestle-won"), Is.True);
            Assert.That(Activities.Wrestled(party, "person.durgan-ironvein", false), Is.EqualTo(-10));
            Assert.That(party.Purse.Copper, Is.EqualTo(copper));
        }

        [Test]
        public void ABed_CostsAShilling_AndWakesYouAtSeven()
        {
            var party = YarnRun.NewParty();
            party.Purse.Add(10);
            party.Clock.Advance((21 * 60) - (int)(party.Clock.Minutes % PartyClock.MinutesPerDay) + PartyClock.MinutesPerDay);
            var day = party.Clock.Day;
            var copper = party.Purse.Copper;
            Assert.That(Activities.RentBed(party), Is.True);
            Assert.That(party.Purse.Copper, Is.EqualTo(copper - 10));
            Assert.That(party.Clock.Day, Is.EqualTo(day + 1));
            Assert.That(Activities.Hour(party), Is.EqualTo(7));
        }

        [Test]
        public void NoActivity_PaysBetterThanTheStory()
        {
            var questCoin = Registry.OfType<QuestData>().Where(q => !q.Id.StartsWith("quest.test-")).Sum(q => q.Rewards?.Copper ?? 0);
            Assert.That(questCoin + 1000, Is.GreaterThanOrEqualTo(Settings.StoryIncomeCopper), "the yardstick: S1's and S4's rewards and the Lady's 10 crowns");
            var best = Activities.BestIncome(Registry, Settings.StoryDays);
            Assert.That(best, Is.LessThan(Settings.StoryIncomeCopper / 2), $"every activity at its best for {Settings.StoryDays} days earns {best} cp");
            Assert.That(Settings.Jobs.Jobs.Max(j => j.PayCopper), Is.LessThanOrEqualTo(30), "no job pays more than 3 sp");
            Assert.That(Settings.Dice.Stakes.Max(), Is.LessThanOrEqualTo(5));
        }

        [Test]
        public void WhatWasDone_SurvivesASave()
        {
            var party = YarnRun.NewParty();
            party.Activities.Use("act.silverdell.riffles", party.Clock.Day);
            party.Activities.Learn("item.herb-yarrow");
            party.Activities.MemorialGiven = 4;
            party.Activities.FinishJob("job.millrace", 2);
            party.Activities.Beat("person.ursel-gill");
            party.Activities.BarredUntilMinute = 999;
            var copy = new ActivityLog();
            copy.Import(Newtonsoft.Json.JsonConvert.DeserializeObject<ActivityLogState>(Newtonsoft.Json.JsonConvert.SerializeObject(party.Activities.Export())));
            Assert.That(copy.UsesToday("act.silverdell.riffles", party.Clock.Day), Is.EqualTo(1));
            Assert.That(copy.Knows("item.herb-yarrow"), Is.True);
            Assert.That(copy.MemorialGiven, Is.EqualTo(4));
            Assert.That(copy.JobDone("job.millrace", 2), Is.True);
            Assert.That(copy.HasBeaten("person.ursel-gill"), Is.True);
            Assert.That(copy.BarredUntilMinute, Is.EqualTo(999));
            copy.Import(null);
            Assert.That(copy.MemorialGiven, Is.Zero, "a save from before FF-4 starts fresh");
        }
    }
}
