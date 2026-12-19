using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Dialogue;
using Crpg.Game.Party;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;

namespace Crpg.Game.World
{
    /// <summary>
    /// FF-4: what the party has done of the valley's small things, saved with the game: which patches, runs, pools
    /// and shrines were used today, the herbs they know, what they've given the memorial, the job board's jobs done,
    /// and being thrown out of the Lucky Strike for the night.
    /// </summary>
    public sealed class ActivityLog
    {
        private readonly Dictionary<string, (int day, int uses)> _used = new Dictionary<string, (int, int)>();
        private readonly HashSet<string> _known = new HashSet<string>();
        private readonly HashSet<string> _jobsDone = new HashSet<string>();
        private readonly HashSet<string> _beaten = new HashSet<string>();

        /// <summary>Contributions to the blast memorial (a penny or a stone each).</summary>
        public int MemorialGiven { get; set; }

        /// <summary>Thrown out of the Lucky Strike until this party-clock minute (caught cheating at dice).</summary>
        public long BarredUntilMinute { get; set; }

        /// <summary>What the last tracking found (an item id), waiting for the Strike; null when nothing is tracked.</summary>
        public string Tracking { get; set; }

        /// <summary>The rare fish is on the line, waiting to be landed.</summary>
        public bool RareHooked { get; set; }

        /// <summary>What the last activity gave or earned, for the Yarn line after it.</summary>
        public string LastResult { get; set; } = string.Empty;

        public int UsesToday(string spotId, int day) => _used.TryGetValue(spotId, out var u) && u.day == day ? u.uses : 0;

        public void Use(string spotId, int day) => _used[spotId] = (day, UsesToday(spotId, day) + 1);

        public bool Knows(string herbItem) => _known.Contains(herbItem ?? string.Empty);

        public void Learn(string herbItem) => _known.Add(herbItem);

        public IEnumerable<string> Known => _known.OrderBy(k => k);

        public bool JobDone(string jobId, int cycle) => _jobsDone.Contains($"{jobId}@{cycle}");

        public void FinishJob(string jobId, int cycle) => _jobsDone.Add($"{jobId}@{cycle}");

        public int JobsDoneEver => _jobsDone.Count;

        public bool HasBeaten(string personId) => _beaten.Contains(personId);

        public void Beat(string personId) => _beaten.Add(personId);

        public ActivityLogState Export() => new ActivityLogState
        {
            Used = _used.Select(u => new ActivityUseState { Spot = u.Key, Day = u.Value.day, Uses = u.Value.uses }).OrderBy(u => u.Spot).ToList(),
            Known = _known.OrderBy(k => k).ToList(),
            JobsDone = _jobsDone.OrderBy(j => j).ToList(),
            Beaten = _beaten.OrderBy(b => b).ToList(),
            MemorialGiven = MemorialGiven,
            BarredUntilMinute = BarredUntilMinute,
        };

        /// <summary>Saves from before FF-4 have none of this: everything starts fresh.</summary>
        public void Import(ActivityLogState state)
        {
            _used.Clear();
            _known.Clear();
            _jobsDone.Clear();
            _beaten.Clear();
            Tracking = null;
            RareHooked = false;
            if (state == null)
            {
                MemorialGiven = 0;
                BarredUntilMinute = 0;
                return;
            }

            foreach (var use in state.Used ?? new List<ActivityUseState>())
            {
                _used[use.Spot] = (use.Day, use.Uses);
            }

            _known.UnionWith(state.Known ?? new List<string>());
            _jobsDone.UnionWith(state.JobsDone ?? new List<string>());
            _beaten.UnionWith(state.Beaten ?? new List<string>());
            MemorialGiven = state.MemorialGiven;
            BarredUntilMinute = state.BarredUntilMinute;
        }
    }

    public sealed class ActivityLogState
    {
        public List<ActivityUseState> Used { get; set; } = new List<ActivityUseState>();

        public List<string> Known { get; set; } = new List<string>();

        public List<string> JobsDone { get; set; } = new List<string>();

        public List<string> Beaten { get; set; } = new List<string>();

        public int MemorialGiven { get; set; }

        public long BarredUntilMinute { get; set; }
    }

    public sealed class ActivityUseState
    {
        public string Spot { get; set; }

        public int Day { get; set; }

        public int Uses { get; set; }
    }

    /// <summary>
    /// FF-4: the rules of the valley's activities: gathering, hunting, fishing, the tavern's games, the job board,
    /// shrine blessings, candles, the bell and the memorial. Every number comes from <see cref="ActivitySettingsData"/>;
    /// checks are rolled by the dialogue (Yarn options with #check tags), and these read the result.
    /// </summary>
    public static class Activities
    {
        public const string BlessingPrefix = "item.blessing-";
        public const string BlessingImmunity = "blessing";
        public const string CandleImmunity = "candle";
        public const string HerbPrefix = "item.herb-";

        public static ActivitySettingsData Settings(ContentRegistry registry) =>
            registry?.OfType<SettingsData>().Select(s => s.Activities).FirstOrDefault(a => a != null) ?? new ActivitySettingsData();

        public static ActivitySpotData Spot(ContentRegistry registry, string spotId) =>
            registry?.OfType<ActivitySetData>().SelectMany(s => s.Spots).FirstOrDefault(s => s.Id == spotId);

        public static int Hour(PartyState party) => (int)(party.Clock.Minutes % PartyClock.MinutesPerDay / 60);

        public static bool IsNight(PartyState party)
        {
            var s = Settings(party.Registry);
            var hour = Hour(party);
            return hour >= s.NightStarts || hour < s.NightEnds;
        }

        // ---- Once a day ----

        public static bool CanUse(PartyState party, string spotId) =>
            party.Activities.UsesToday(spotId, party.Clock.Day) < Settings(party.Registry).UsesPerDay;

        public static void Use(PartyState party, string spotId) => party.Activities.Use(spotId, party.Clock.Day);

        // ---- Gathering ----

        /// <summary>
        /// What a search of the patch turns up, from the search's result: any of its plants whose DC the total meets
        /// (one, or two on a critical success). Nothing on a failure. Marks the patch used today and passes the time.
        /// </summary>
        public static IReadOnlyList<ItemData> Gather(PartyState party, ActivitySpotData spot, CheckAttempt attempt, Func<int, int> pick)
        {
            var settings = Settings(party.Registry);
            Use(party, spot.Id);
            party.Clock.Advance(settings.GatherMinutes);
            var found = new List<ItemData>();
            if (attempt == null || !attempt.Succeeded)
            {
                party.Activities.LastResult = "nothing worth the picking";
                return found;
            }

            var reachable = spot.Finds.Where(f => (settings.Herb(f)?.Dc ?? int.MaxValue) <= attempt.Total).ToList();
            if (reachable.Count == 0)
            {
                party.Activities.LastResult = "nothing worth the picking";
                return found;
            }

            var item = party.Registry.Get<ItemData>(reachable[pick(reachable.Count)]);
            var count = attempt.Degree == DegreeOfSuccess.CriticalSuccess ? 2 : 1;
            for (var i = 0; i < count; i++)
            {
                found.Add(item);
            }

            party.Activities.LastResult = count == 1 ? item.Name : $"{item.Name} (two)";
            return found;
        }

        /// <summary>Herbs the party carries and doesn't yet know the use of.</summary>
        public static IEnumerable<string> UnknownCarried(PartyState party) =>
            party.Members.SelectMany(m => m.Inventory.AllItems).Select(i => i.Item.Id)
                .Where(id => Settings(party.Registry).Herb(id) != null && !party.Activities.Knows(id)).Distinct();

        /// <summary>Learns what every carried herb is for (a Medicine or Nature check, or asking Pike).</summary>
        public static int LearnCarried(PartyState party)
        {
            var unknown = UnknownCarried(party).ToList();
            foreach (var herb in unknown)
            {
                party.Activities.Learn(herb);
            }

            // No colon in it: the line it goes into would read as a speaker's name.
            party.Activities.LastResult = string.Join(" ", unknown.Select(h => $"{party.Registry.Get<ItemData>(h).Name} \u2014 \"{Settings(party.Registry).Herb(h).Use}\""));
            return unknown.Count;
        }

        // ---- Hunting ----

        /// <summary>Tracking (Survival): on a success, the hardest animal of the run the total can follow; null otherwise.</summary>
        public static string Track(PartyState party, ActivitySpotData spot, CheckAttempt attempt)
        {
            var settings = Settings(party.Registry);
            Use(party, spot.Id);
            party.Clock.Advance(settings.HuntMinutes);
            party.Activities.Tracking = attempt == null || !attempt.Succeeded ? null :
                spot.Finds.Where(f => settings.Animal(f) != null && settings.Animal(f).TrackDc <= attempt.Total)
                    .OrderByDescending(f => settings.Animal(f).TrackDc).FirstOrDefault();
            party.Activities.LastResult = party.Activities.Tracking == null ? string.Empty : party.Registry.Get<ItemData>(party.Activities.Tracking).Name;
            return party.Activities.Tracking;
        }

        /// <summary>The party's best attack (any member, any weapon they carry) against small game, and who makes it.</summary>
        public static (PartyMember member, int modifier) BestStrike(PartyState party)
        {
            var best = (member: (PartyMember)null, modifier: int.MinValue);
            foreach (var member in party.Members.Where(m => !m.Character.IsDead))
            {
                foreach (var weapon in CombatantFactory.WithFist(member.Built.Weapons, party.Registry).Select(CombatWeapon.From))
                {
                    var modifier = member.Character.AttackRoll(weapon.Profile).Modifier;
                    if (modifier > best.modifier)
                    {
                        best = (member, modifier);
                    }
                }
            }

            return best;
        }

        /// <summary>One Strike at the tracked animal (one hit takes it): true and the animal in hand on a hit.</summary>
        public static bool Strike(PartyState party, IDiceRoller dice)
        {
            var tracked = party.Activities.Tracking;
            party.Activities.Tracking = null;
            if (tracked == null)
            {
                return false;
            }

            var (member, modifier) = BestStrike(party);
            var total = dice.Roll(20) + modifier;
            var hit = member != null && total >= Settings(party.Registry).SmallGameAc;
            party.Activities.LastResult = hit ? party.Registry.Get<ItemData>(tracked).Name : string.Empty;
            return hit;
        }

        // ---- Fishing ----

        /// <summary>
        /// One cast (Survival): below the mine, a boot; at the Deep Pool a natural 20 hooks the rare one (land it with
        /// Athletics); otherwise the best fish of that water whose DC the total meets, or bait when nothing else bites.
        /// Returns the catch's item id (null when nothing bites, or the rare one is hooked).
        /// </summary>
        public static string Cast(PartyState party, ActivitySpotData spot, CheckAttempt attempt)
        {
            var settings = Settings(party.Registry);
            Use(party, spot.Id);
            party.Clock.Advance(settings.CastMinutes);
            party.Activities.RareHooked = false;
            string caught;
            if (spot.Water == ActivityKinds.Below)
            {
                caught = settings.BootItem;
            }
            else if (attempt != null && attempt.NaturalRoll == 20 && settings.Fish.Any(f => f.Rare && f.Waters.Contains(spot.Water)) &&
                     !settings.Fish.Where(f => f.Rare && !string.IsNullOrEmpty(f.LandedFlag)).All(f => party.Flags.IsSet(f.LandedFlag)))
            {
                party.Activities.RareHooked = true;
                party.Activities.LastResult = string.Empty;
                return null;
            }
            else
            {
                var total = attempt?.Total ?? 0;
                var water = settings.Fish.Where(f => !f.Rare && f.Waters.Contains(spot.Water)).ToList();
                caught = water.Where(f => f.Dc > 0 && f.Dc <= total).OrderByDescending(f => f.Dc).Select(f => f.Item).FirstOrDefault()
                    ?? water.Where(f => f.Dc == 0).Select(f => f.Item).FirstOrDefault();
            }

            party.Activities.LastResult = caught == null ? string.Empty : party.Registry.Get<ItemData>(caught).Name;
            return caught;
        }

        /// <summary>Landing the rare one (Athletics): the fish in hand and its flag set on a success; it's gone otherwise.</summary>
        public static string Land(PartyState party, CheckAttempt attempt)
        {
            var rare = Settings(party.Registry).Fish.FirstOrDefault(f => f.Rare);
            var hooked = party.Activities.RareHooked;
            party.Activities.RareHooked = false;
            if (!hooked || rare == null || attempt == null || !attempt.Succeeded)
            {
                party.Activities.LastResult = string.Empty;
                return null;
            }

            if (!string.IsNullOrEmpty(rare.LandedFlag))
            {
                party.Flags.Set(rare.LandedFlag, true);
            }

            party.Activities.LastResult = party.Registry.Get<ItemData>(rare.Item).Name;
            return rare.Item;
        }

        // ---- Selling what you've found ----

        /// <summary>What a buyer pays for one item: Pike for herbs, the Lucky Strike for fish and game.</summary>
        public static int PriceOf(ActivitySettingsData settings, string itemId, string buyer) =>
            buyer == "herbs" ? settings.Herb(itemId)?.PriceCopper ?? 0
            : buyer == "kitchen" ? settings.Fish.Where(f => f.Item == itemId).Select(f => f.PriceCopper).FirstOrDefault() + (settings.Animal(itemId)?.PriceCopper ?? 0)
            : 0;

        /// <summary>Sells everything the party carries that this buyer takes. Returns the copper paid (and adds it).</summary>
        public static int SellAll(PartyState party, string buyer)
        {
            var settings = Settings(party.Registry);
            var total = 0;
            var sold = 0;
            foreach (var member in party.Members)
            {
                foreach (var item in member.Inventory.AllItems.ToList())
                {
                    var price = PriceOf(settings, item.Item.Id, buyer);
                    if (price <= 0 || !member.Inventory.Remove(item))
                    {
                        continue;
                    }

                    total += price * Math.Max(1, item.Quantity);
                    sold += Math.Max(1, item.Quantity);
                }
            }

            party.Purse.Add(total);
            party.Activities.LastResult = sold == 0 ? string.Empty : Crpg.Game.Inventory.Purse.Format(total);
            return total;
        }

        /// <summary>Anything this buyer would take?</summary>
        public static bool HasToSell(PartyState party, string buyer)
        {
            var settings = Settings(party.Registry);
            return party.Members.SelectMany(m => m.Inventory.AllItems).Any(i => PriceOf(settings, i.Item.Id, buyer) > 0);
        }

        // ---- Shrines ----

        public const string Refused = "refused";
        public const string Blessed = "blessed";
        public const string Already = "already";

        /// <summary>
        /// Prays at a saint's shrine: each member not yet blessed today takes the saint's blessing (a cleric of that
        /// saint for twice as long; St. Mara's heals at once). A cleric whose own saint forbids the Mark's bargains and
        /// who has an anathema strike is refused by that saint, and so is the prayer, while the strike stands.
        /// </summary>
        public static string Pray(PartyState party, string saintId)
        {
            var settings = Settings(party.Registry);
            var blessing = settings.Blessing(saintId);
            if (blessing == null)
            {
                return Refused;
            }

            var strikes = party.Flags.GetInt(PartyState.AnathemaStrikesFlag);
            var own = party.MainCharacter?.Build;
            if (strikes > 0 && own != null && ClassData.FollowsSaint(party.Registry, own.ClassId) && own.SaintId == saintId &&
                party.Registry.TryGet<SaintData>(saintId, out var saint) && saint.ForbidsMarkBargains)
            {
                party.Activities.LastResult = string.Empty;
                return Refused;
            }

            var item = party.Registry.Get<ItemData>(blessing.Item) as ConsumableData;
            var now = party.Clock.Seconds;
            var blessedAny = false;
            foreach (var member in party.Members.Where(m => !m.Character.IsDead))
            {
                if (party.Clock.IsImmune(BlessingImmunity, member.Build.Id))
                {
                    continue;
                }

                party.Clock.SetImmune(BlessingImmunity, member.Build.Id, party.Clock.Minutes + PartyClock.MinutesPerDay);
                blessedAny = true;
                var twice = ClassData.FollowsSaint(party.Registry, member.Build.ClassId) && member.Build.SaintId == saintId;
                if (blessing.HealsLevel)
                {
                    member.Character.Heal(member.Character.Level * (twice ? 2 : 1));
                }

                if (item?.Elixir != null && item.Elixir.Modifiers.Count + item.Elixir.SaveRules.Count > 0)
                {
                    // "Until your next rest" lasts a day at most; it ends sooner when the party rests.
                    var minutes = item.Elixir.EndsOnRest ? PartyClock.MinutesPerDay : item.Elixir.DurationMinutes * (twice ? 2 : 1);
                    member.Buffs.Bless(item, now + (minutes * 60L), BlessingPrefix);
                }
            }

            party.Activities.LastResult = blessedAny ? item?.Name ?? string.Empty : string.Empty;
            return blessedAny ? Blessed : Already;
        }

        // ---- Candles and the bell ----

        /// <summary>A candle for the dead: once a day. False when one is already lit today, or the party can't pay.</summary>
        public static bool LightCandle(PartyState party, string spotId)
        {
            if (!CanUse(party, spotId) || !party.Purse.TrySpend(Settings(party.Registry).CandleCopper))
            {
                return false;
            }

            Use(party, spotId);
            return true;
        }

        // ---- The tithe ----

        /// <summary>The tithe's price in copper, from the cost of living (0 when the data has none).</summary>
        public static int TitheCopper(ContentRegistry registry)
        {
            var id = Settings(registry).TitheLiving;
            return Crpg.Game.Trade.Economy.Settings(registry).Living.FirstOrDefault(l => l.Id == id)?.Copper ?? 0;
        }

        /// <summary>
        /// Pays the tithe into the offering box (once a day): the coin goes, and standing with the Church rises.
        /// False when it was paid today or the purse is short.
        /// </summary>
        public static bool PayTithe(PartyState party, string spotId)
        {
            var settings = Settings(party.Registry);
            var copper = TitheCopper(party.Registry);
            if (copper <= 0 || !CanUse(party, spotId) || !party.Purse.TrySpend(copper))
            {
                return false;
            }

            Use(party, spotId);
            party.Standing.Change(settings.TitheFaction, settings.TitheStanding, "tithe");
            return true;
        }

        /// <summary>Is it one of the bell's hours (within the hour)?</summary>
        public static bool BellHour(PartyState party) => Settings(party.Registry).BellHours.Contains(Hour(party));

        // ---- The memorial ----

        /// <summary>0 the cairn, 1 the painted board, 2 the cut stone, 3 the ending's line.</summary>
        public static int MemorialStage(PartyState party)
        {
            var settings = Settings(party.Registry).Memorial;
            var stage = settings.Stages.Where(s => s.AnyFlags.Any(party.Flags.IsSet)).Select(s => s.Stage).DefaultIfEmpty(0).Max();
            if (party.Activities.MemorialGiven >= settings.StoneAfter)
            {
                stage = Math.Max(stage, 2);
            }

            return stage;
        }

        /// <summary>Adds to the memorial: a stone carried from the mine if the party has one, otherwise a penny.</summary>
        public static bool Contribute(PartyState party, bool stone)
        {
            var settings = Settings(party.Registry);
            if (stone)
            {
                var carrier = party.Members.FirstOrDefault(m => m.Inventory.AllItems.Any(i => i.Item.Id == settings.StoneItem));
                var item = carrier?.Inventory.AllItems.First(i => i.Item.Id == settings.StoneItem);
                if (item == null || !carrier.Inventory.Remove(item))
                {
                    return false;
                }
            }
            else if (!party.Purse.TrySpend(settings.Memorial.ContributionCopper))
            {
                return false;
            }

            party.Activities.MemorialGiven++;
            return true;
        }

        // ---- The job board ----

        /// <summary>The board's cycle: it changes every few days.</summary>
        public static int Cycle(PartyState party) => (party.Clock.Day - 1) / Math.Max(1, Settings(party.Registry).Jobs.RefreshDays);

        /// <summary>The jobs pinned up this cycle (2 or 3, the same all cycle; done ones come down).</summary>
        public static IReadOnlyList<JobSettingData> Board(PartyState party)
        {
            var board = Settings(party.Registry).Jobs;
            var cycle = Cycle(party);
            var random = new Random(9173 + (cycle * 7919));
            var open = board.Jobs.Where(j => j.Requires.All(party.Flags.IsSet)).OrderBy(j => j.Id).ToList();
            var shown = Math.Min(open.Count, board.MinShown + random.Next(board.MaxShown - board.MinShown + 1));
            return open.OrderBy(_ => random.Next()).Take(shown).Where(j => !party.Activities.JobDone(j.Id, cycle)).ToList();
        }

        /// <summary>
        /// Does a job from the board: the time passes, it's done for this cycle, and (on a success, or for a fight, now:
        /// the fight follows) it pays. Returns the pay.
        /// </summary>
        public static int DoJob(PartyState party, string jobId, CheckAttempt attempt)
        {
            var job = Settings(party.Registry).Jobs.Job(jobId);
            if (job == null || !Board(party).Contains(job))
            {
                return 0;
            }

            party.Activities.FinishJob(job.Id, Cycle(party));
            party.Clock.Advance(job.Minutes);
            var paid = string.IsNullOrEmpty(job.Skill) || (attempt != null && attempt.Succeeded) ? job.PayCopper : 0;
            if (paid > 0)
            {
                party.Purse.Add(paid);
                foreach (var flag in job.Sets)
                {
                    party.Flags.Set(flag, true);
                }
            }

            party.Activities.LastResult = paid > 0 ? Crpg.Game.Inventory.Purse.Format(paid) : string.Empty;
            return paid;
        }

        // ---- The Lucky Strike's dice ----

        public static bool Barred(PartyState party) => party.Clock.Minutes < party.Activities.BarredUntilMinute;

        /// <summary>
        /// One fair round: both throw 2d6, high wins the stake (a draw throws again). Returns +stake, or −stake.
        /// </summary>
        public static int DiceRound(PartyState party, int stake, IDiceRoller dice)
        {
            stake = Math.Max(1, Math.Min(stake, Settings(party.Registry).Dice.MaxStakeCopper));
            for (var i = 0; i < 20; i++)
            {
                var mine = dice.Roll(6) + dice.Roll(6);
                var theirs = dice.Roll(6) + dice.Roll(6);
                if (mine != theirs)
                {
                    return Settle(party, mine > theirs ? stake : -stake);
                }
            }

            return Settle(party, 0);
        }

        /// <summary>A cheat (Deception or Thievery against their Perception DC): success wins, failure loses; a critical failure is caught.</summary>
        public static int CheatRound(PartyState party, int stake, string personId, CheckAttempt attempt)
        {
            var settings = Settings(party.Registry);
            stake = Math.Max(1, Math.Min(stake, settings.Dice.MaxStakeCopper));
            foreach (var approval in settings.Dice.CheatApproval)
            {
                if (party.Members.Any(m => m.Build.CompanionId == approval.Key))
                {
                    party.Standing.Change(approval.Key, approval.Value, "cheating at dice");
                }
            }

            if (attempt != null && attempt.Degree == DegreeOfSuccess.CriticalFailure)
            {
                Caught(party, personId);
                return Settle(party, -stake);
            }

            return Settle(party, attempt != null && attempt.Succeeded ? stake : -stake);
        }

        private static void Caught(PartyState party, string personId)
        {
            var settings = Settings(party.Registry);
            // Barred until the next morning's wake hour, whatever hour they were caught.
            var now = party.Clock.Minutes;
            var wake = now - (now % PartyClock.MinutesPerDay) + (settings.WakeHour * 60);
            if (wake <= now)
            {
                wake += PartyClock.MinutesPerDay;
            }

            party.Activities.BarredUntilMinute = wake;
            if (!string.IsNullOrEmpty(settings.Dice.CaughtFlag))
            {
                party.Flags.Set(settings.Dice.CaughtFlag, true);
            }

            var memory = settings.Dice.Opponents.FirstOrDefault(o => o.Person == personId)?.Memory;
            if (!string.IsNullOrEmpty(memory))
            {
                party.People.Remember(personId, memory);
            }
        }

        private static int Settle(PartyState party, int won)
        {
            if (won > 0)
            {
                party.Purse.Add(won);
                var dice = Settings(party.Registry).Dice;
                if (won >= dice.BigWinCopper && !string.IsNullOrEmpty(dice.BigWinFlag))
                {
                    party.Flags.Set(dice.BigWinFlag, true);
                }
            }
            else if (won < 0)
            {
                party.Purse.TrySpend(Math.Min(-won, party.Purse.Copper));
            }

            party.Activities.LastResult = won == 0 ? string.Empty : Crpg.Game.Inventory.Purse.Format(Math.Abs(won));
            return won;
        }

        // ---- Arm-wrestling ----

        /// <summary>Settles a bout of arm-wrestling: the stake either way, and beating them is remembered.</summary>
        public static int Wrestled(PartyState party, string personId, bool won)
        {
            var settings = Settings(party.Registry).Wrestle;
            if (won)
            {
                party.Activities.Beat(personId);
                var memory = settings.Opponents.FirstOrDefault(o => o.Person == personId)?.Memory;
                if (!string.IsNullOrEmpty(memory))
                {
                    party.People.Remember(personId, memory);
                }
            }

            return Settle(party, won ? settings.StakeCopper : -settings.StakeCopper);
        }

        // ---- A bed at the Lucky Strike ----

        /// <summary>Pays for a bed, sleeps (a full rest if one is due) and wakes at the morning hour. False when the party can't pay.</summary>
        public static bool RentBed(PartyState party)
        {
            var settings = Settings(party.Registry);
            if (!Comfort.CanRest(party) || !party.Purse.TrySpend(settings.BedCopper))
            {
                return false;
            }

            SleepTillMorning(party);
            return true;
        }

        /// <summary>FF-5: a free bunk at the Grey Company camp: the same night's sleep as a bed, for nothing.</summary>
        public static bool Bunk(PartyState party) => SleepTillMorning(party);

        /// <summary>A night in a proper bed (well rested, FF-5), waking at the wake hour. False if it was too soon to rest.</summary>
        private static bool SleepTillMorning(PartyState party)
        {
            var settings = Settings(party.Registry);
            if (!Comfort.SleepInBed(party))
            {
                return false;
            }

            var wakeDay = Hour(party) < settings.WakeHour ? party.Clock.Day - 1 : party.Clock.Day;
            var wake = ((long)wakeDay * PartyClock.MinutesPerDay) + (settings.WakeHour * 60);
            if (wake > party.Clock.Minutes)
            {
                party.Clock.Advance((int)(wake - party.Clock.Minutes));
            }

            return true;
        }

        // ---- The balance test's arithmetic ----

        /// <summary>
        /// The most a party could earn from every activity over <paramref name="days"/> days, if every roll went its way
        /// (each patch, run and pool worked daily and its best catch sold, every job taken, every bout won, the rare fish
        /// landed once). Dice are left out: a fair game earns nothing over time, and cheating costs more than it wins.
        /// </summary>
        public static int BestIncome(ContentRegistry registry, int days)
        {
            var settings = Settings(registry);
            var spots = registry.OfType<ActivitySetData>().SelectMany(s => s.Spots).ToList();
            var perDay = 0;
            foreach (var spot in spots)
            {
                if (spot.Kind == ActivityKinds.Herbs)
                {
                    perDay += 2 * spot.Finds.Select(f => settings.Herb(f)?.PriceCopper ?? 0).DefaultIfEmpty(0).Max();
                }
                else if (spot.Kind == ActivityKinds.Game)
                {
                    perDay += spot.Finds.Select(f => settings.Animal(f)?.PriceCopper ?? 0).DefaultIfEmpty(0).Max();
                }
                else if (spot.Kind == ActivityKinds.Fish)
                {
                    perDay += settings.Fish.Where(f => !f.Rare && f.Waters.Contains(spot.Water)).Select(f => f.PriceCopper).DefaultIfEmpty(0).Max();
                }
            }

            perDay *= settings.UsesPerDay;
            var cycles = (days + settings.Jobs.RefreshDays - 1) / settings.Jobs.RefreshDays;
            var jobs = cycles * settings.Jobs.Jobs.OrderByDescending(j => j.PayCopper).Take(settings.Jobs.MaxShown).Sum(j => j.PayCopper);
            var wrestling = settings.Wrestle.Opponents.Count * settings.Wrestle.StakeCopper * days;
            var rare = settings.Fish.Where(f => f.Rare).Sum(f => f.PriceCopper);
            return (perDay * days) + jobs + wrestling + rare;
        }
    }
}
