using System.Linq;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>FF-4: each kind of activity plays through its real Yarn (checks roll a natural 20 unless said otherwise).</summary>
    public class ActivityPlayTests
    {
        private static YarnRun Run(Crpg.Game.Party.PartyState party, params string[] prefer)
        {
            var run = new YarnRun(party, prefer) { PreferOnce = true, RollChecks = true };
            run.Dice.Value = 20;
            return run;
        }

        private static int Carried(Crpg.Game.Party.PartyState party, string item) =>
            party.Members.SelectMany(m => m.Inventory.AllItems).Where(i => i.Item.Id == item).Sum(i => System.Math.Max(1, i.Quantity));

        [Test]
        public void Gathering_ThenLearning_ThenSellingToPike()
        {
            var party = YarnRun.NewParty();
            var run = Run(party, "eye for plants", "Work out").Play("Act_Herbs_DampDitch");
            Assert.That(run.Said("come away with"), Is.True, run.Transcript);
            Assert.That(Carried(party, "item.herb-knitbone"), Is.EqualTo(2), "a natural 20 is a critical success: two");
            Assert.That(party.Activities.Knows("item.herb-knitbone"), Is.True);
            Assert.That(Run(party, "eye for plants").Play("Act_Herbs_DampDitch").Said("picked this over"), Is.True, "once a day");
            var copper = party.Purse.Copper;
            Run(party, "Sell her your herbs").Play("Act_PikeCounter");
            Assert.That(party.Purse.Copper, Is.EqualTo(copper + 4));
        }

        [Test]
        public void Hunting_AndSellingToTheKitchen()
        {
            var party = YarnRun.NewParty();
            var run = Run(party, "tracks", "Take the shot").Play("Act_Game_RabbitRuns");
            Assert.That(run.Said("A clean strike"), Is.True, run.Transcript);
            Assert.That(Carried(party, "item.game-rabbit"), Is.EqualTo(1));
            var copper = party.Purse.Copper;
            Run(party, "Sell your catch").Play("Act_Bar");
            Assert.That(party.Purse.Copper, Is.EqualTo(copper + 2));
        }

        [Test]
        public void OldBishop_IsLanded_AtTheDeepPool()
        {
            var party = YarnRun.NewParty();
            var run = Run(party, "Cast a line", "Land him").Play("Act_Fish_DeepPool");
            Assert.That(run.Said("Old Bishop"), Is.True, run.Transcript);
            Assert.That(Carried(party, "item.fish-old-bishop"), Is.EqualTo(1));
            Assert.That(party.Flags.GetBool("flag.old-bishop-landed"), Is.True);
        }

        [Test]
        public void StGerard_TakesAPenny_AndBlesses()
        {
            var party = YarnRun.NewParty();
            party.Purse.Add(5);
            var copper = party.Purse.Copper;
            var run = Run(party, "Leave a penny").Play("Act_Shrine_Gerard");
            Assert.That(run.Said("the road is kinder"), Is.True, run.Transcript);
            Assert.That(party.Purse.Copper, Is.EqualTo(copper - 1));
            Assert.That(party.MainCharacter.Buffs.Active.Select(b => b.Item.Id), Does.Contain("item.blessing-gerard"));
        }

        [Test]
        public void TheBell_OnTheHour_AndOutOfIt()
        {
            var party = YarnRun.NewParty();
            party.Clock.Advance((18 * 60) - (int)(party.Clock.Minutes % Crpg.Game.Party.PartyClock.MinutesPerDay) + Crpg.Game.Party.PartyClock.MinutesPerDay);
            var run = Run(party, "Ring the bell").Play("Act_Bell");
            Assert.That(run.Cues, Is.EqualTo(new[] { "bark.silverdell-bell" }), run.Transcript);
            party.Clock.Advance(Crpg.Game.Party.PartyClock.MinutesPerDay + 120);
            Assert.That(Run(party, "Ring the bell").Play("Act_Bell").Cues, Is.EqualTo(new[] { "bark.silverdell-bell-wrong" }));
        }

        [Test]
        public void TheMemorial_TakesAStone()
        {
            var party = YarnRun.NewParty();
            Run(party, "Pick a stone").Play("Act_Stones");
            var run = Run(party, "Add a stone").Play("Act_Memorial");
            Assert.That(run.Said("heap of grey mine stones"), Is.True, run.Transcript);
            Assert.That(party.Activities.MemorialGiven, Is.EqualTo(1));
            Assert.That(Carried(party, "item.mine-stone"), Is.Zero);
        }

        [Test]
        public void AJob_FromTheBoard_PaysForTheWork()
        {
            var party = YarnRun.NewParty();
            var job = Activities.Board(party).First(j => !string.IsNullOrEmpty(j.Skill) && j.PayCopper > 0);
            var copper = party.Purse.Copper;
            var run = Run(party, job.Notice.Substring(0, 12), "Do the work").Play("Act_Board");
            Assert.That(party.Purse.Copper, Is.EqualTo(copper + job.PayCopper), run.Transcript);
            Assert.That(Activities.Board(party).Select(j => j.Id), Has.None.EqualTo(job.Id));
        }

        [Test]
        public void TheCellarJob_IsAFight()
        {
            var party = YarnRun.NewParty();
            for (var i = 0; i < 40 && !Activities.Board(party).Any(j => j.Id == "job.strike-cellar"); i++)
            {
                party.Clock.Advance(Crpg.Game.Party.PartyClock.MinutesPerDay * 3);
            }

            var run = Run(party, "Rats in the Lucky", "Take the job").Play("Act_Board");
            Assert.That(run.Ran("fight encounter.strike-cellar-rats"), Is.True, run.Transcript);
        }

        [Test]
        public void Dice_AFairThrow_ThenGettingUp()
        {
            var party = YarnRun.NewParty();
            party.Purse.Add(10);
            var run = Run(party, "Rab Grieve", "Three pennies", "Throw fair", "Get up").Play("Act_Dice");
            Assert.That(run.Chosen, Does.Contain("Throw fair."), run.Transcript);
            Assert.That(run.Said("call it even"), Is.True, "both always throw 6s: draw after draw, nobody takes it");
        }

        [Test]
        public void ArmWrestling_Col_BestOfThree()
        {
            var party = YarnRun.NewParty();
            party.Purse.Add(20);
            var copper = party.Purse.Copper;
            var run = Run(party, "Col Beckett", "Grip and push", "Grip and push", "Grip and push").Play("Act_Wrestle");
            Assert.That(run.Said("You take the round"), Is.True, run.Transcript);
            Assert.That(party.Purse.Copper, Is.EqualTo(copper + 10));
            Assert.That(Run(party).Play("Act_Wrestle").WasOffered("Col Beckett"), Is.False, "once a day each");
        }

        [Test]
        public void TheFiddler_PlaysAtNight_ForAPenny()
        {
            var party = YarnRun.NewParty();
            party.Purse.Add(5);
            party.Clock.Advance(12 * 60);
            Assert.That(Run(party).Play("Act_Fiddler").Said("Humphrey plays at night"), Is.True);
            party.Clock.Advance((21 * 60) - (int)(party.Clock.Minutes % Crpg.Game.Party.PartyClock.MinutesPerDay) + Crpg.Game.Party.PartyClock.MinutesPerDay);
            var copper = party.Purse.Copper;
            var run = Run(party, "Lamp Goes Down").Play("Act_Fiddler");
            Assert.That(run.Said("sing them slow"), Is.True, run.Transcript);
            Assert.That(party.Purse.Copper, Is.EqualTo(copper - 1));
        }

        [Test]
        public void ABed_AtTheLuckyStrike()
        {
            var party = YarnRun.NewParty();
            party.Purse.Add(20);
            var run = Run(party, "Take a bed").Play("Act_Bar");
            Assert.That(run.Said("wake to grey morning"), Is.True, run.Transcript);
            Assert.That(Activities.Hour(party), Is.EqualTo(7));
        }
    }
}
