using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;

namespace Crpg.Game.Holdings
{
    /// <summary>
    /// The holdings engine (H-A): stats, resources, Strain, works, seats, liens, wardship and the Reckoning. It works on a
    /// <see cref="HoldingState"/> and writes standing and flags only through the services it's given. Every number comes
    /// from settings.holdings.
    /// </summary>
    public sealed partial class HoldingService
    {
        private readonly IHoldingStanding _standing;
        private readonly IHoldingFlags _flags;
        private readonly IHoldingSkills _skills;
        private readonly Func<int> _partyLevel;
        private readonly List<HoldingLogEntry> _outsideLog = new List<HoldingLogEntry>();

        public HoldingService(HoldingsCatalog catalog, HoldingState state, IHoldingStanding standing, IHoldingFlags flags, IHoldingSkills skills, Func<int> partyLevel)
        {
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            State = state ?? throw new ArgumentNullException(nameof(state));
            _standing = standing ?? throw new ArgumentNullException(nameof(standing));
            _flags = flags ?? throw new ArgumentNullException(nameof(flags));
            _skills = skills ?? throw new ArgumentNullException(nameof(skills));
            _partyLevel = partyLevel ?? (() => 1);
            Tenure = catalog.Tenure(state.Tenure);
            Holding = catalog.Holding(state.Holding);
        }

        /// <summary>The party's holding, wired to its standing, flags and characters.</summary>
        public static HoldingService ForParty(PartyState party, HoldingsCatalog catalog)
        {
            if (party?.Holding == null)
            {
                throw new InvalidOperationException("The party has no holding.");
            }

            return new HoldingService(catalog, party.Holding, new StandingService(party.Standing), new FlagService(party.Flags), new PartySkills(party), () => party.MainCharacter?.Level ?? 1);
        }

        /// <summary>A new holding on a tenure's terms, granted on the given game day.</summary>
        public static HoldingState Begin(HoldingsCatalog catalog, string tenureId, int day)
        {
            var tenure = catalog.Tenure(tenureId);
            var holding = catalog.Holding(tenure.Holding);
            catalog.Structure(holding.HallStructure);
            var settings = catalog.Settings;
            var cap = CapOf(holding, settings, HoldingTier.Manor);
            int Clamp(int v) => Math.Max(settings.StatMin, Math.Min(cap, v));
            var state = new HoldingState
            {
                Holding = holding.Id,
                Tenure = tenure.Id,
                Tier = HoldingTier.Manor,
                Stats = new HoldingStatsData
                {
                    Hearth = Clamp(tenure.StartingStats.Hearth),
                    Purse = Clamp(tenure.StartingStats.Purse),
                    Wall = Clamp(tenure.StartingStats.Wall),
                    Word = Clamp(tenure.StartingStats.Word),
                },
                Resources = new HoldingResourcesData { Crowns = tenure.StartingResources.Crowns, Stores = tenure.StartingResources.Stores, Labour = tenure.StartingResources.Labour },
                Strain = Math.Max(0, Math.Min(settings.StrainMax, tenure.StartingStrain)),
                LastAccrualDay = day,
            };
            state.Plots.Add(new PlotState { Index = 0, Structure = holding.HallStructure, Level = 1 });
            foreach (var s in tenure.StartingStructures.OrderBy(s => s.Plot))
            {
                catalog.Structure(s.Structure);
                state.Plots.Add(new PlotState { Index = s.Plot, Structure = s.Structure, Level = s.Derelict ? 0 : Math.Max(1, Math.Min(3, s.Level)), Derelict = s.Derelict });
            }

            return state;
        }

        public HoldingsCatalog Catalog { get; }

        public HoldingState State { get; }

        public HoldingsSettingsData Settings => Catalog.Settings;

        public TenureData Tenure { get; }

        public HoldingData Holding { get; }

        /// <summary>Changes made outside a Reckoning (tier, seats, arrears...), for tests and the UI.</summary>
        public IReadOnlyList<HoldingLogEntry> OutsideLog => _outsideLog;

        public int PartyLevel => Math.Max(1, _partyLevel());

        // ---- Stats ----

        /// <summary>The stat cap at the current tier (the Manor's 5, the Barony's 10).</summary>
        public int Cap => CapOf(Holding, Settings, State.Tier);

        private static int CapOf(HoldingData holding, HoldingsSettingsData settings, HoldingTier tier)
        {
            var cap = holding.StatCaps.TryGetValue(HoldingData.TierKey(tier), out var own) ? own : settings.CapFor(tier);
            return Math.Min(settings.StatMax, cap);
        }

        public int GetStat(HoldingStat stat) => State.Stats.Get(stat);

        public void ChangeStat(HoldingStat stat, int amount, string reason)
        {
            if (amount == 0)
            {
                return;
            }

            var old = GetStat(stat);
            var value = Math.Max(Settings.StatMin, Math.Min(Cap, old + amount));
            switch (stat)
            {
                case HoldingStat.Hearth: State.Stats.Hearth = value; break;
                case HoldingStat.Purse: State.Stats.Purse = value; break;
                case HoldingStat.Wall: State.Stats.Wall = value; break;
                default: State.Stats.Word = value; break;
            }

            if (value != old)
            {
                Log("stat", stat.ToString().ToLowerInvariant(), value - old, reason);
            }
        }

        // ---- Strain ----

        public StrainBandData Band => BandFor(State.Strain);

        public StrainBandData BandFor(int strain) => Settings.StrainBands.LastOrDefault(b => strain >= b.Min) ?? Settings.StrainBands[0];

        /// <summary>The lowest Strain that is a crisis.</summary>
        public int CrisisAt => Settings.StrainBands.Where(b => b.Crisis).Select(b => b.Min).DefaultIfEmpty(Settings.StrainMax + 1).Min();

        /// <summary>The lowest Strain at which a structure closes.</summary>
        public int ClosesAt => Settings.StrainBands.Where(b => b.ClosesStructure).Select(b => b.Min).DefaultIfEmpty(Settings.StrainMax + 1).Min();

        public void ChangeStrain(int amount, string reason)
        {
            if (amount == 0)
            {
                return;
            }

            SetStrain(State.Strain + amount, reason);
        }

        private void SetStrain(int value, string reason)
        {
            var max = Settings.StrainMax;

            // H6: steward mode plays safe; it can never reach a crisis.
            if (State.StewardMode)
            {
                max = Math.Min(max, CrisisAt - 1);
            }

            var old = State.Strain;
            State.Strain = Math.Max(0, Math.Min(max, value));
            if (State.Strain != old)
            {
                Log("strain", null, State.Strain - old, reason);
            }
        }

        /// <summary>H6: steward mode on or off. Turning it on can't leave the holding at a crisis.</summary>
        public void SetStewardMode(bool on)
        {
            State.StewardMode = on;
            if (on)
            {
                SetStrain(State.Strain, "steward mode");
            }
        }

        // ---- Resources and income ----

        public void ChangeResource(string resource, int amount, string reason)
        {
            if (amount == 0)
            {
                return;
            }

            var r = State.Resources;
            switch (resource)
            {
                case "crowns": r.Crowns = Math.Max(0, r.Crowns + amount); break;
                case "stores": r.Stores = Math.Max(0, r.Stores + amount); break;
                case "labour": r.Labour = Math.Max(0, r.Labour + amount); break;
                default: throw new ArgumentException($"\"{resource}\" isn't a holding resource.", nameof(resource));
            }

            Log("resource", resource, amount, reason);
        }

        public PlotState PlotAt(int index) => State.Plots.FirstOrDefault(p => p.Index == index);

        /// <summary>A standing, open structure: not derelict, not closed by Strain, not empty.</summary>
        public bool IsOpen(PlotState plot) => plot != null && plot.Structure != null && !plot.Derelict && plot.Level >= 1 && !State.ClosedPlots.Contains(plot.Index);

        public StructureLevelData LevelData(PlotState plot) => Catalog.Structure(plot.Structure).Levels[plot.Level - 1];

        /// <summary>Plots open to build on at the current tier (a thin case until the hall's first upgrade).</summary>
        public int PlotCount
        {
            get
            {
                var count = Holding.PlotsAt(State.Tier);
                if (State.Tier == HoldingTier.Barony)
                {
                    count += State.Sites.Sum(s => Catalog.Site(s.Site).Plots);
                }

                var hall = PlotAt(0);
                if (Holding.PlotsBeforeHallUpgrade > 0 && (hall?.Level ?? 0) < 2)
                {
                    count = Math.Min(count, Holding.PlotsBeforeHallUpgrade);
                }

                return count;
            }
        }

        /// <summary>One Reckoning's income at today's stats and structures (liened plots' income goes to the bank).</summary>
        public HoldingResourcesData IncomePerReckoning()
        {
            var income = Settings.Income;
            var crowns = income.CrownsBase + (income.CrownsPerPurse * State.Stats.Purse);
            var stores = income.StoresBase;
            foreach (var plot in State.Plots.Where(p => IsOpen(p) && !p.Lien))
            {
                var level = LevelData(plot);
                crowns += level.Income.Crowns;
                stores += level.Income.Stores;
            }

            if (State.Tier == HoldingTier.Barony)
            {
                foreach (var site in State.Sites.Select(s => Catalog.Site(s.Site)))
                {
                    crowns += site.Bonus.Crowns;
                    stores += site.Bonus.Stores;
                }
            }

            if (State.Wardship)
            {
                crowns = (int)Math.Floor(crowns * Settings.Wardship.IncomeShare);
                stores = (int)Math.Floor(stores * Settings.Wardship.IncomeShare);
            }

            return new HoldingResourcesData { Crowns = crowns, Stores = stores };
        }

        /// <summary>What the liened plots would have brought in: it goes to the bank.</summary>
        public int IncomeToTheBank() => State.Plots.Where(p => IsOpen(p) && p.Lien).Sum(p => LevelData(p).Income.Crowns + LevelData(p).Income.Stores);

        public int LabourPerReckoning => Settings.Income.LabourBase + (Settings.Income.LabourPerHearth * State.Stats.Hearth);

        public int UpkeepPerReckoning => Settings.Income.StoresPerHearthUpkeep * State.Stats.Hearth;

        /// <summary>
        /// Banks income for every whole Reckoning gap since the last accrual, up to the settings' cap (four weeks'
        /// worth): being away longer than that earns nothing more.
        /// </summary>
        public void Accrue(int day)
        {
            var gap = Settings.ReckoningGapDays;
            var periods = (day - State.LastAccrualDay) / gap;
            if (periods <= 0)
            {
                return;
            }

            State.LastAccrualDay += periods * gap;
            var banked = Math.Min(periods, Math.Max(0, Settings.MaxBankedReckonings - State.BankedReckonings));
            var income = IncomePerReckoning();
            for (var i = 0; i < banked; i++)
            {
                State.BankedCrowns += income.Crowns;
                State.BankedStores += income.Stores - UpkeepPerReckoning;
            }

            State.BankedReckonings += banked;
        }

        /// <summary>The tags of every open structure's adventure effects (a wardship keeps only the hall, rest and stash).</summary>
        public IEnumerable<string> ActiveEffectTags()
        {
            return State.Plots.Where(IsOpen).SelectMany(p => LevelData(p).Effects)
                .Where(e => !State.Wardship || e.KeptInWardship).Select(e => e.Tag).Distinct().OrderBy(t => t, StringComparer.Ordinal);
        }

        // ---- Results, standing and flags ----

        /// <summary>Applies results (times <paramref name="times"/>): stats, resources, Strain, standing and flags.</summary>
        public void Apply(HoldingResultsData results, string reason, int times = 1)
        {
            if (results == null)
            {
                return;
            }

            foreach (HoldingStat stat in Enum.GetValues(typeof(HoldingStat)))
            {
                ChangeStat(stat, results.Stats.Get(stat) * times, reason);
            }

            ChangeResource("crowns", results.Resources.Crowns * times, reason);
            ChangeResource("stores", results.Resources.Stores * times, reason);
            ChangeResource("labour", results.Resources.Labour * times, reason);
            ChangeStrain(results.Strain * times, reason);
            foreach (var change in results.Standing)
            {
                _standing.Change(change.Id, change.Amount * times, reason);
                Log("standing", change.Id, change.Amount * times, reason);
            }

            foreach (var flag in results.Flags)
            {
                if (flag.Set.HasValue)
                {
                    _flags.Set(flag.Id, flag.Set.Value);
                }
                else if (flag.Value.HasValue)
                {
                    _flags.Set(flag.Id, flag.Value.Value);
                }
                else
                {
                    _flags.Set(flag.Id, _flags.GetInt(flag.Id) + (flag.Add.Value * times));
                }

                Log("flag", flag.Id, 0, reason);
            }
        }

        // ---- Holding checks (H11) ----

        public string SeatHolder(string seatId) => State.Seats.FirstOrDefault(s => s.Seat == seatId)?.Holder;

        public int ApprovalModifier(string personId)
        {
            var word = _standing.ApprovalWord(personId);
            return Settings.ApprovalModifiers.FirstOrDefault(a => a.Word == word)?.Modifier ?? 0;
        }

        private bool GivesUpSeat(string personId)
        {
            var word = _standing.ApprovalWord(personId);
            return Settings.ApprovalModifiers.FirstOrDefault(a => a.Word == word)?.GivesUpSeat ?? false;
        }

        /// <summary>
        /// The modifiers of a holding check for a seat: the seated advisor's best skill for the seat (through the rules
        /// engine), the matching stat ÷ 3, their approval modifier and the Strain band's; an empty seat uses the
        /// player's own skill at −2.
        /// </summary>
        public IReadOnlyList<Modifier> CheckModifiers(string seatId)
        {
            var seat = Catalog.Seat(seatId);
            var modifiers = new List<Modifier>();
            var holder = SeatHolder(seatId);
            if (holder != null)
            {
                modifiers.Add(new Modifier(holder, seat.Skills.Max(s => _skills.SkillModifier(holder, s) ?? 0)));
                modifiers.Add(new Modifier("approval", ApprovalModifier(holder)));
            }
            else
            {
                modifiers.Add(new Modifier("the lord's own skill", seat.Skills.Max(s => _skills.PlayerSkillModifier(s))));
                modifiers.Add(new Modifier("empty seat", Settings.EmptySeatModifier));
            }

            if (seat.Stat.HasValue)
            {
                modifiers.Add(new Modifier(seat.Stat.Value.ToString().ToLowerInvariant(), GetStat(seat.Stat.Value) / Settings.StatBonusDivisor));
            }

            modifiers.Add(new Modifier("strain", Band.CheckModifier));
            return modifiers.Where(m => m.Value != 0).ToList();
        }

        /// <summary>The DC for a step: the existing level-based DC for the party's level, plus the step and any extra.</summary>
        public int Dc(string dcStep, int extra = 0) => LevelBasedDc.ForLevel(PartyLevel) + Catalog.DcStep(dcStep) + extra;

        /// <summary>A holding check in the open Reckoning: its die comes from the Reckoning's stored seed and the check's key.</summary>
        public CheckResult HoldingCheck(string seatId, string dcStep, int extraDc, string key)
        {
            return Check.Resolve(Dice(key).Roll(Check.DieSides), CheckModifiers(seatId), Dc(dcStep, extraDc));
        }

        /// <summary>H12: the same seed and key always roll the same, whatever order the choices are made in.</summary>
        private IDiceRoller Dice(string key)
        {
            RequireOpen();
            return new SeededDice(State.Open.Seed, key);
        }

        private void RequireOpen()
        {
            if (State.Open == null)
            {
                throw new InvalidOperationException("No Reckoning is open.");
            }
        }

        private void Log(string kind, string id, int amount, string note)
        {
            var entry = new HoldingLogEntry(kind, id, amount, note);
            if (State.Open != null)
            {
                State.Open.Log.Add(entry);
            }
            else
            {
                _outsideLog.Add(entry);
            }
        }
    }

    /// <summary>
    /// Dice from a seed and a key (splitmix64), the same on every machine and runtime, so a stored seed replays
    /// exactly (H12).
    /// </summary>
    public sealed class SeededDice : IDiceRoller
    {
        private ulong _state;

        public SeededDice(int seed, string key)
        {
            var hash = 14695981039346656037UL;
            foreach (var c in key ?? string.Empty)
            {
                hash = (hash ^ c) * 1099511628211UL;
            }

            _state = hash ^ (ulong)(uint)seed;
        }

        public int Roll(int sides)
        {
            if (sides < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(sides), sides, "A die needs at least one side.");
            }

            _state += 0x9E3779B97F4A7C15UL;
            var z = _state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            z ^= z >> 31;
            return (int)(z % (ulong)sides) + 1;
        }
    }
}
