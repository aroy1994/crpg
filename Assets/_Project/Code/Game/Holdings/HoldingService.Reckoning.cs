using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Checks;
using Crpg.Rules.Modifiers;

namespace Crpg.Game.Holdings
{
    /// <summary>The Reckoning (H5): Ledger, Court, Works, Errands, Summary.</summary>
    public sealed partial class HoldingService
    {
        private static readonly Random SeedSource = new Random();

        /// <summary>
        /// A Reckoning never starts on its own: the player chooses to sit court, at least the settings' gap (7 days)
        /// after the last one, and not while one is already open.
        /// </summary>
        public bool CanHoldReckoning(int day)
        {
            return State.Open == null && (State.LastReckoningDay == null || day - State.LastReckoningDay.Value >= Settings.ReckoningGapDays);
        }

        /// <summary>Days until a Reckoning can be held (0: now).</summary>
        public int DaysUntilReckoning(int day) => State.LastReckoningDay == null ? 0 : Math.Max(0, State.LastReckoningDay.Value + Settings.ReckoningGapDays - day);

        /// <summary>
        /// Opens a Reckoning: draws and stores its seed (H12: every check in it uses that seed, so reloading changes
        /// nothing), runs the Ledger and calls the Court.
        /// </summary>
        public Reckoning OpenReckoning(int day, Func<int> drawSeed = null)
        {
            if (State.Open != null)
            {
                throw new InvalidOperationException("A Reckoning is already open; resume it.");
            }

            if (!CanHoldReckoning(day))
            {
                throw new InvalidOperationException($"The next Reckoning can be held in {DaysUntilReckoning(day)} days.");
            }

            int seed;
            lock (SeedSource)
            {
                seed = drawSeed?.Invoke() ?? SeedSource.Next();
            }

            State.Open = new OpenReckoningState { Day = day, Seed = seed };
            Ledger(day);
            CallCourt();
            return new Reckoning(this);
        }

        /// <summary>The open Reckoning (after a load), with the seed it was opened with.</summary>
        public Reckoning Resume()
        {
            RequireOpen();
            return new Reckoning(this);
        }

        // ---- Step 1: the Ledger ----

        private void Ledger(int day)
        {
            CheckRecovery();
            UpdateRavensShadow();
            Accrue(day);

            var crowns = State.BankedCrowns;
            var stores = State.BankedStores;
            var periods = State.BankedReckonings;
            State.BankedCrowns = 0;
            State.BankedStores = 0;
            State.BankedReckonings = 0;
            State.Resources.Crowns = Math.Max(0, State.Resources.Crowns + crowns);
            State.Resources.Stores += stores;
            State.Open.Income = Math.Max(0, crowns);
            Log("income", "crowns", crowns, $"{periods} Reckoning(s) of income");
            Log("income", "stores", stores, "income less upkeep");
            var toBank = IncomeToTheBank() * periods;
            if (toBank > 0)
            {
                Log("lien", null, toBank, "income of plots under lien, to the bank");
            }

            if (State.Resources.Stores < 0)
            {
                State.Resources.Stores = 0;
                ChangeStrain(Settings.Income.ShortageStrain, "the Stores ran out");
            }

            State.Resources.Labour = LabourPerReckoning;
            PayDues();
            FinishWorks();

            State.Open.LordsShare = (int)Math.Floor(State.Open.Income * Settings.LordsShare);
            Log("lordsShare", null, State.Open.LordsShare, "offered");

            CheckAdvisors();
            foreach (var plot in State.Plots.Where(IsOpen).ToList())
            {
                ChangeStrain(LevelData(plot).StrainPerReckoning, plot.Structure);
            }
        }

        private void PayDues()
        {
            var dues = Tenure.Dues;
            switch (dues.Kind)
            {
                case DuesKind.Service:
                    // Service is a request (a flag the story answers), never coin.
                    _flags.Set(dues.ServiceFlag, _flags.GetInt(dues.ServiceFlag) + 1);
                    Log("dues", dues.ServiceFlag, 1, "service asked");
                    break;
                case DuesKind.Tithe:
                    var tithe = Math.Min(State.Resources.Crowns, (int)Math.Floor(State.Open.Income * Settings.TitheShare));
                    State.Resources.Crowns -= tithe;
                    Log("dues", "tithe", -tithe, "the tithe");
                    break;
                case DuesKind.Note:
                case DuesKind.RavensDue:
                    if (State.Resources.Crowns >= dues.Amount)
                    {
                        State.Resources.Crowns -= dues.Amount;
                        Log("dues", dues.Kind == DuesKind.Note ? "note" : "ravensDue", -dues.Amount, "paid");
                    }
                    else
                    {
                        MissPayment(dues);
                    }

                    break;
            }
        }

        private void MissPayment(DuesData dues)
        {
            Log("dues", dues.Kind == DuesKind.Note ? "note" : "ravensDue", 0, "missed");
            ChangeStrain(Settings.Income.MissedDuesStrain, "dues missed");
            if (dues.Kind != DuesKind.Note)
            {
                return;
            }

            State.MissedPayments++;
            State.Arrears += dues.Amount;
            for (var i = 0; i < Settings.Liens.PlotsPerMissedPayment; i++)
            {
                AddLien();
            }

            if (State.MissedPayments >= Settings.Liens.ClerkAfterMissedPayments && State.ClerkSeat == null && Tenure.LienClerk != null)
            {
                var seat = Settings.Liens.ClerkSeat;
                var displaced = SeatHolder(seat);
                State.Seats.RemoveAll(s => s.Seat == seat || s.Holder == Tenure.LienClerk);
                State.Seats.Add(new SeatState { Seat = seat, Holder = Tenure.LienClerk });
                State.ClerkSeat = seat;
                Log("clerk", seat, 0, displaced == null ? Tenure.LienClerk : $"{Tenure.LienClerk} replaces {displaced}");
            }
        }

        /// <summary>A lien on one plot: the best-earning standing structure, or the first empty plot. Never the whole holding.</summary>
        private void AddLien()
        {
            var liened = State.Plots.Count(p => p.Lien);
            if (liened >= Settings.Liens.MaxPlots || liened >= PlotCount - 1)
            {
                return;
            }

            var target = State.Plots.Where(p => p.Index != 0 && !p.Lien && IsOpen(p))
                .OrderByDescending(p => LevelData(p).Income.Crowns + LevelData(p).Income.Stores).ThenBy(p => p.Index).FirstOrDefault();
            if (target == null)
            {
                var free = Enumerable.Range(1, Math.Max(0, PlotCount - 1)).FirstOrDefault(i => PlotAt(i)?.Lien != true);
                if (free == 0)
                {
                    return;
                }

                target = PlotAt(free);
                if (target == null)
                {
                    target = new PlotState { Index = free };
                    State.Plots.Add(target);
                }
            }

            target.Lien = true;
            Log("lien", target.Structure, target.Index, "a lien on the plot");
        }

        private void FinishWorks()
        {
            foreach (var work in State.Works.Where(w => w.Remaining <= 0).ToList())
            {
                State.Works.Remove(work);
                var plot = PlotAt(work.Plot);
                if (plot == null)
                {
                    plot = new PlotState { Index = work.Plot };
                    State.Plots.Add(plot);
                }

                plot.Structure = work.Structure;
                plot.Level = work.ToLevel;
                plot.Derelict = false;
                var gains = Catalog.Structure(work.Structure).Levels[work.ToLevel - 1].StatGains;
                Log("work", work.Structure, work.ToLevel, "finished");
                foreach (HoldingStat stat in Enum.GetValues(typeof(HoldingStat)))
                {
                    ChangeStat(stat, gains.Get(stat), work.Structure);
                }
            }

            foreach (var project in State.Projects.Where(p => p.Remaining <= 0).ToList())
            {
                State.Projects.Remove(project);
                Log("project", project.Project, 0, "finished");
                Apply(Catalog.Project(project.Project).Results, project.Project);
            }
        }

        /// <summary>Advisors whose approval has fallen to Disillusioned or worse are warned once, then give up the seat.</summary>
        private void CheckAdvisors()
        {
            foreach (var seat in State.Seats.ToList())
            {
                var holder = seat.Holder;
                if (holder == null || seat.Seat == State.ClerkSeat)
                {
                    continue;
                }

                if (!GivesUpSeat(holder))
                {
                    State.SeatWarnings.Remove(holder);
                }
                else if (State.SeatWarnings.Contains(holder))
                {
                    State.Seats.Remove(seat);
                    State.SeatWarnings.Remove(holder);
                    Log("seat", seat.Seat, 0, $"{holder} gives up the seat");
                }
                else
                {
                    State.SeatWarnings.Add(holder);
                    Log("warning", holder, 0, $"{holder} warns they'll give up the {seat.Seat} seat");
                }
            }
        }

        /// <summary>The Raven's shadow advances only when one of the named main-story flags is set, never with time.</summary>
        public void UpdateRavensShadow()
        {
            if (!Tenure.RavensShadow)
            {
                return;
            }

            foreach (var flag in Settings.RavensShadowFlags.Where(f => !State.ShadowFlagsCounted.Contains(f) && _flags.IsSet(f)))
            {
                State.ShadowFlagsCounted.Add(flag);
                if (State.RavensShadow < Settings.RavensShadowMax)
                {
                    State.RavensShadow++;
                    Log("shadow", flag, 1, "the Raven's shadow lengthens");
                }
            }
        }

        // ---- Step 2: the Court ----

        private void CallCourt()
        {
            foreach (var matter in Catalog.Matters.Where(m => CanComeToCourt(m) && State.Court.All(c => c.Matter != m.Id)))
            {
                State.Court.Add(new CourtEntry { Matter = matter.Id });
            }

            // Story matters first, then whatever has waited longest; the rest wait (and don't worsen for it, H5).
            var heard = State.Court
                .Select((entry, index) => (entry, index, story: Catalog.Matter(entry.Matter).Story))
                .OrderByDescending(x => x.story).ThenByDescending(x => x.entry.Waited).ThenBy(x => x.index)
                .Take(Settings.CourtMax).Select(x => x.entry).ToList();
            foreach (var entry in State.Court)
            {
                entry.Waited = heard.Contains(entry) ? 0 : entry.Waited + 1;
            }

            State.Open.Heard = heard.Select(e => e.Matter).ToList();
            if (!State.StewardMode)
            {
                return;
            }

            // H6: steward mode rules the everyday matters safely; story matters still need the lord.
            foreach (var id in State.Open.Heard.ToList())
            {
                var matter = Catalog.Matter(id);
                if (!matter.Story)
                {
                    Rule(id, matter.Rulings.First(r => r.Tags.Contains("safe")).Id, "steward");
                }
            }
        }

        public bool CanComeToCourt(MatterData matter)
        {
            if (matter.TenureOnly && !Tenure.UnlocksMatters.Contains(matter.Id))
            {
                return false;
            }

            if (!matter.Repeatable && State.Ruled.Contains(matter.Id))
            {
                return false;
            }

            var c = matter.Conditions;
            if (c.Tier.HasValue && State.Tier < c.Tier.Value)
            {
                return false;
            }

            if (State.Strain < c.MinStrain)
            {
                return false;
            }

            foreach (HoldingStat stat in Enum.GetValues(typeof(HoldingStat)))
            {
                if (GetStat(stat) < c.MinStats.Get(stat))
                {
                    return false;
                }
            }

            return c.RequiresFlags.All(_flags.IsSet);
        }

        /// <summary>Matters heard at the open court that the lord must rule (story matters in steward mode, everything otherwise).</summary>
        public IReadOnlyList<string> Undecided => State.Open == null ? new List<string>() : State.Open.Heard.Where(m => !State.Open.Decided.Contains(m)).ToList();

        public RulingOutcome Rule(string matterId, string rulingId, string by = null)
        {
            var (matter, entry) = HeardMatter(matterId);
            var ruling = matter.Rulings.FirstOrDefault(r => r.Id == rulingId) ?? throw new ArgumentException($"{matterId} has no ruling \"{rulingId}\".", nameof(rulingId));
            Log("ruling", matterId, 0, by == null ? ruling.Id : $"{ruling.Id} ({by})");
            Apply(ruling.Results, matterId);
            CheckResult check = null;
            if (ruling.Rolls)
            {
                check = HoldingCheck(matter.Check.Seat, matter.Check.DcStep, entry.TimesLeft * matter.LeaveIt.DcPerTimeLeft, "matter:" + matterId);
                Log("check", matterId, check.Total - check.Dc, check.Degree.ToString());
                Apply(ByDegree(check.Degree, ruling.OnCriticalSuccess, ruling.OnSuccess, ruling.OnFailure, ruling.OnCriticalFailure), matterId);
            }

            State.Court.Remove(entry);
            if (!matter.Repeatable)
            {
                State.Ruled.Add(matterId);
            }

            State.Open.Decided.Add(matterId);
            return new RulingOutcome(matterId, rulingId, check);
        }

        /// <summary>H5: an explicit choice. The matter stays, and it's worse each time it's left.</summary>
        public void LeaveIt(string matterId)
        {
            var (matter, entry) = HeardMatter(matterId);
            entry.TimesLeft++;
            Log("leftIt", matterId, entry.TimesLeft, "left for now");
            Apply(matter.LeaveIt.Results, matterId + " (left)", entry.TimesLeft);
            State.Open.Decided.Add(matterId);
        }

        private (MatterData matter, CourtEntry entry) HeardMatter(string matterId)
        {
            RequireOpen();
            var matter = Catalog.Matter(matterId);
            if (!State.Open.Heard.Contains(matterId) || State.Open.Decided.Contains(matterId))
            {
                throw new InvalidOperationException($"{matterId} isn't waiting for a ruling at this court.");
            }

            return (matter, State.Court.First(c => c.Matter == matterId));
        }

        private static HoldingResultsData ByDegree(DegreeOfSuccess degree, HoldingResultsData criticalSuccess, HoldingResultsData success, HoldingResultsData failure, HoldingResultsData criticalFailure)
        {
            switch (degree)
            {
                case DegreeOfSuccess.CriticalSuccess: return criticalSuccess ?? success;
                case DegreeOfSuccess.Success: return success;
                case DegreeOfSuccess.Failure: return failure;
                default: return criticalFailure ?? failure;
            }
        }

        // ---- Lord's share ----

        /// <summary>Takes the lord's share offered at this Ledger out of the treasury; returns the crowns for the player's purse.</summary>
        public int TakeLordsShare()
        {
            RequireOpen();
            if (State.Open.LordsShareTaken)
            {
                return 0;
            }

            var share = Math.Min(State.Resources.Crowns, State.Open.LordsShare);
            State.Resources.Crowns -= share;
            State.Open.LordsShareTaken = true;
            Log("lordsShare", null, -share, "taken");
            return share;
        }

        // ---- Steps 4 and 5: errands and the summary ----

        /// <summary>Ends the Reckoning: errands come back, time passes for works, Strain is judged, and the summary is returned.</summary>
        public ReckoningSummary CloseReckoning()
        {
            RequireOpen();
            var undecided = Undecided;
            if (undecided.Count > 0)
            {
                throw new InvalidOperationException("Every matter heard needs a ruling or an explicit \"leave it\": " + string.Join(", ", undecided));
            }

            foreach (var resting in State.Resting.ToList())
            {
                if (--resting.Remaining <= 0)
                {
                    State.Resting.Remove(resting);
                }
            }

            foreach (var errand in State.Errands.Where(e => e.Remaining <= 0).ToList())
            {
                State.Errands.Remove(errand);
                ResolveErrand(errand);
            }

            foreach (var errand in State.Errands)
            {
                errand.Remaining = Math.Max(0, errand.Remaining - 1);
            }

            foreach (var work in State.Works)
            {
                work.Remaining = Math.Max(0, work.Remaining - 1);
            }

            foreach (var project in State.Projects)
            {
                project.Remaining = Math.Max(0, project.Remaining - 1);
            }

            var crisis = JudgeStrain();
            var open = State.Open;
            State.LastReckoningDay = open.Day;
            State.ReckoningsHeld++;
            State.Open = null;
            return new ReckoningSummary(open, State, Band.Id, crisis);
        }

        private void ResolveErrand(ErrandState state)
        {
            var errand = Catalog.Errand(state.Errand);
            var modifier = _skills.SkillModifier(state.Follower, errand.Skill) ?? 0;
            var check = Check.Resolve(Dice($"errand:{errand.Id}:{state.Follower}").Roll(Check.DieSides), new[] { new Modifier(state.Follower, modifier) }, Dc(errand.DcStep));
            Log("errand", errand.Id, check.Total - check.Dc, $"{state.Follower}: {check.Degree}");
            switch (check.Degree)
            {
                case DegreeOfSuccess.CriticalSuccess:
                    Apply(errand.OnCriticalSuccess, errand.Id);
                    break;
                case DegreeOfSuccess.Success:
                    Apply(errand.OnSuccess, errand.Id);
                    break;
                case DegreeOfSuccess.Failure:
                    Log("errand", errand.Id, 0, $"{state.Follower} comes back empty-handed");
                    break;
                default:
                    // No one dies on an errand: the worst is a Reckoning's rest.
                    State.Resting.Add(new RestingState { Person = state.Follower, Remaining = 1 });
                    Log("errand", errand.Id, 0, $"{state.Follower} comes back hurt and rests a Reckoning");
                    break;
            }
        }

        /// <summary>The Strain bands' effects, at the end of each Reckoning. Returns what happened to a crisis.</summary>
        private CrisisOutcome JudgeStrain()
        {
            var band = Band;
            Log("band", band.Id, State.Strain, "Strain");
            if (band.AdvisorWarning)
            {
                Log("warning", band.Id, 0, "an advisor warns that the holding is grumbling");
            }

            if (State.Strain >= ClosesAt)
            {
                if (State.ClosedPlots.Count == 0)
                {
                    var plot = State.Plots.Where(p => p.Index != 0 && IsOpen(p)).OrderByDescending(p => p.Level).ThenBy(p => p.Index).FirstOrDefault();
                    if (plot != null)
                    {
                        State.ClosedPlots.Add(plot.Index);
                        Log("closed", plot.Structure, plot.Index, "closed until Strain drops");
                    }
                }
            }
            else if (State.ClosedPlots.Count > 0)
            {
                Log("reopened", null, State.ClosedPlots.Count, "Strain has dropped");
                State.ClosedPlots.Clear();
            }

            if (band.Confrontation)
            {
                _flags.Set(Settings.ConfrontationFlag, true);
                Log("flag", Settings.ConfrontationFlag, 0, "a confrontation waits");
            }

            if (!band.Crisis)
            {
                return CrisisOutcome.None;
            }

            // Ruling by fear: while Wall is at least Strain, no crisis fires (Strain still rises; nothing is cured).
            if (Settings.WallMasksCrisis && State.Stats.Wall >= State.Strain)
            {
                Log("crisis", null, 0, "held down by the Wall");
                return CrisisOutcome.HeldByWall;
            }

            var unresolved = _flags.GetBool(Settings.CrisisFlag);
            _flags.Set(Settings.CrisisFlag, true);
            State.CrisesFired++;
            Log("crisis", Settings.CrisisFlag, 0, "a crisis");
            SetStrain(Settings.StrainAfterCrisis, "after the crisis");
            if (unresolved && !State.Wardship)
            {
                BeginWardship();
                return CrisisOutcome.Wardship;
            }

            return CrisisOutcome.Fired;
        }

        /// <summary>The worst crisis outcome: the patron runs part of the holding. Never game over; never lost for good.</summary>
        public void BeginWardship()
        {
            State.Wardship = true;
            _flags.Set(Settings.Wardship.RecoveryFlag, false);
            Log("wardship", Tenure.Patron, 1, "the patron takes over part of the holding");
        }

        /// <summary>A wardship ends when its recovery flag is set (checked at every Ledger).</summary>
        public void CheckRecovery()
        {
            if (State.Wardship && _flags.GetBool(Settings.Wardship.RecoveryFlag))
            {
                State.Wardship = false;
                Log("wardship", Tenure.Patron, -1, "the holding is the player's again");
            }
        }
    }

    public enum CrisisOutcome
    {
        None,
        Fired,
        HeldByWall,
        Wardship,
    }

    public sealed class RulingOutcome
    {
        public RulingOutcome(string matter, string ruling, CheckResult check)
        {
            Matter = matter;
            Ruling = ruling;
            Check = check;
        }

        public string Matter { get; }

        public string Ruling { get; }

        /// <summary>The check, if the ruling rolled.</summary>
        public CheckResult Check { get; }
    }

    /// <summary>Step 5: every change of one Reckoning, for the UI later.</summary>
    public sealed class ReckoningSummary
    {
        public ReckoningSummary(OpenReckoningState open, HoldingState state, string band, CrisisOutcome crisis)
        {
            Day = open.Day;
            Seed = open.Seed;
            Entries = open.Log.ToList();
            Heard = open.Heard.ToList();
            Income = open.Income;
            LordsShare = open.LordsShare;
            LordsShareTaken = open.LordsShareTaken;
            Band = band;
            Crisis = crisis;
            Strain = state.Strain;
            Stats = new HoldingStatsData { Hearth = state.Stats.Hearth, Purse = state.Stats.Purse, Wall = state.Stats.Wall, Word = state.Stats.Word };
            Crowns = state.Resources.Crowns;
            Stores = state.Resources.Stores;
        }

        public int Day { get; }

        public int Seed { get; }

        public IReadOnlyList<HoldingLogEntry> Entries { get; }

        public IReadOnlyList<string> Heard { get; }

        public int Income { get; }

        public int LordsShare { get; }

        public bool LordsShareTaken { get; }

        public string Band { get; }

        public CrisisOutcome Crisis { get; }

        public int Strain { get; }

        public HoldingStatsData Stats { get; }

        public int Crowns { get; }

        public int Stores { get; }

        public override string ToString() => string.Join("\n", Entries);
    }
}
