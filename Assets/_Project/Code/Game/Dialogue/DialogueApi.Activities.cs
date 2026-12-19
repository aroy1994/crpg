using System.Linq;
using Crpg.Game.World;

namespace Crpg.Game.Dialogue
{
    /// <summary>
    /// FF-4: the valley's activities, for the generated Activities.yarn. Each act_* call that does something is used
    /// as <c>&lt;&lt;set $x = act_...()&gt;&gt;</c> right after the option whose #check it reads (<see cref="LastCheck"/>).
    /// </summary>
    public sealed partial class DialogueApi
    {
        private Crpg.Data.ActivitySpotData ActivitySpot(string spotId) => Activities.Spot(Party.Registry, spotId);

        public bool ActivityOpen(string key) => Activities.CanUse(Party, key);

        public void ActivityUse(string key) => Activities.Use(Party, key);

        public string ActivityResult() => Party.Activities.LastResult ?? string.Empty;

        public bool ActivityNight() => Activities.IsNight(Party);

        public bool ActivityBarred() => Activities.Barred(Party);

        public bool ActivityBellHour() => Activities.BellHour(Party);

        public int ActivityMemorial() => Activities.MemorialStage(Party);

        public int ActivityGiven() => Party.Activities.MemorialGiven;

        public bool ActivityRareHooked() => Party.Activities.RareHooked;

        public int ActivityUnknownHerbs() => Activities.UnknownCarried(Party).Count();

        public bool ActivityHasToSell(string buyer) => Activities.HasToSell(Party, buyer);

        public bool ActivityJobUp(string jobId) => Activities.Board(Party).Any(j => j.Id == jobId);

        public bool ActivityBoardEmpty() => Activities.Board(Party).Count == 0;

        public int ActivityGather(string spotId)
        {
            var found = Activities.Gather(Party, ActivitySpot(spotId), LastCheck, n => Dice.Roll(n) - 1);
            foreach (var item in found)
            {
                GiveItem(item.Id);
            }

            return found.Count;
        }

        public bool ActivityTrack(string spotId) => Activities.Track(Party, ActivitySpot(spotId), LastCheck) != null;

        public bool ActivityStrike()
        {
            var animal = Party.Activities.Tracking;
            var hit = Activities.Strike(Party, Dice);
            if (hit)
            {
                GiveItem(animal);
            }

            return hit;
        }

        public string ActivityCast(string spotId)
        {
            var caught = Activities.Cast(Party, ActivitySpot(spotId), LastCheck);
            if (caught != null)
            {
                GiveItem(caught);
            }

            return Party.Activities.LastResult;
        }

        public bool ActivityLand()
        {
            var fish = Activities.Land(Party, LastCheck);
            if (fish != null)
            {
                GiveItem(fish);
            }

            return fish != null;
        }

        public int ActivityLearn() => Activities.LearnCarried(Party);

        public int ActivitySell(string buyer)
        {
            var paid = Activities.SellAll(Party, buyer);
            if (paid > 0)
            {
                Report($"Received {Crpg.Game.Inventory.Purse.Format(paid)}.");
            }

            return paid;
        }

        public string ActivityPray(string saintId)
        {
            var settings = Activities.Settings(Party.Registry).Blessing(saintId);
            if (settings != null && settings.OfferingCopper > 0 && !Party.Purse.TrySpend(settings.OfferingCopper))
            {
                return "poor";
            }

            var result = Activities.Pray(Party, saintId);
            if (result == Activities.Blessed)
            {
                Report($"Blessing: {Party.Activities.LastResult}");
            }

            return result;
        }

        public bool ActivityCandle(string spotId) => Activities.LightCandle(Party, spotId);

        public bool ActivityGive(bool stone) => Activities.Contribute(Party, stone);

        public bool ActivityTithe(string spotId) => Activities.PayTithe(Party, spotId);

        public int ActivityTitheCopper() => Activities.TitheCopper(Party.Registry);

        public int ActivityJob(string jobId) => Activities.DoJob(Party, jobId, LastCheck);

        public int ActivityDice(int stake) => Activities.DiceRound(Party, stake, Dice);

        public int ActivityCheat(int stake, string personId) => Activities.CheatRound(Party, stake, personId, LastCheck);

        public int ActivityWrestled(string personId, bool won) => Activities.Wrestled(Party, personId, won);

        public bool ActivityBed() => Activities.RentBed(Party);
    }
}
