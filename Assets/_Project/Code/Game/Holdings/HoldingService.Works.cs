using System;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Holdings
{
    /// <summary>Works, errands, seats, sites, the tier and the bank's arrears.</summary>
    public sealed partial class HoldingService
    {
        // ---- Step 3: works (time counted in Reckonings, never days) ----

        public bool CanAfford(int crowns, int stores, int labour) =>
            State.Resources.Crowns >= crowns && State.Resources.Stores >= stores && State.Resources.Labour >= labour;

        private void Pay(int crowns, int stores, int labour, string reason)
        {
            if (!CanAfford(crowns, stores, labour))
            {
                throw new InvalidOperationException($"Not enough to pay for {reason} ({crowns} crowns, {stores} stores, {labour} labour).");
            }

            ChangeResource("crowns", -crowns, reason);
            ChangeResource("stores", -stores, reason);
            ChangeResource("labour", -labour, reason);
        }

        /// <summary>Why a structure can't be started on a plot now, or null if it can.</summary>
        public string WhyNotBuild(int plotIndex, string structureId)
        {
            if (State.Open == null)
            {
                return "works are started at a Reckoning";
            }

            var structure = Catalog.Structure(structureId);
            if (plotIndex < 1 || plotIndex >= PlotCount)
            {
                return $"plot {plotIndex} isn't open (plots 1 to {PlotCount - 1}; plot 0 is the hall)";
            }

            var plot = PlotAt(plotIndex);
            if (plot?.Structure != null && !(plot.Derelict && plot.Structure == structureId))
            {
                return $"plot {plotIndex} already holds {plot.Structure}";
            }

            if (State.Works.Any(w => w.Plot == plotIndex))
            {
                return $"plot {plotIndex} already has work going on";
            }

            if (structure.Tier > State.Tier)
            {
                return $"{structureId} needs the {structure.Tier}";
            }

            // H19: excluded structures can't both stand (a derelict one doesn't count).
            var standing = State.Plots.Where(p => p.Structure != null && !p.Derelict).Select(p => p.Structure).Concat(State.Works.Select(w => w.Structure)).ToList();
            var clash = standing.FirstOrDefault(s => structure.Excludes.Contains(s) || Catalog.Structure(s).Excludes.Contains(structureId));
            if (clash != null)
            {
                return $"{structureId} can't stand with {clash}";
            }

            var level = structure.Levels[0];
            return CanAfford(level.Crowns, level.Stores, level.Labour) ? null : "not enough crowns, stores or labour";
        }

        public void Build(int plotIndex, string structureId)
        {
            var why = WhyNotBuild(plotIndex, structureId);
            if (why != null)
            {
                throw new InvalidOperationException(why);
            }

            var level = Catalog.Structure(structureId).Levels[0];
            Pay(level.Crowns, level.Stores, level.Labour, structureId);
            State.Works.Add(new WorkState { Plot = plotIndex, Structure = structureId, ToLevel = 1, Remaining = level.Reckonings });
            Log("work", structureId, 1, $"started on plot {plotIndex}");
        }

        public string WhyNotUpgrade(int plotIndex)
        {
            if (State.Open == null)
            {
                return "works are started at a Reckoning";
            }

            var plot = PlotAt(plotIndex);
            if (plot?.Structure == null || plot.Derelict || plot.Level < 1)
            {
                return $"nothing stands on plot {plotIndex}";
            }

            if (plot.Level >= 3)
            {
                return $"{plot.Structure} is at its last level";
            }

            if (State.Works.Any(w => w.Plot == plotIndex))
            {
                return $"plot {plotIndex} already has work going on";
            }

            var level = Catalog.Structure(plot.Structure).Levels[plot.Level];
            return CanAfford(level.Crowns, level.Stores, level.Labour) ? null : "not enough crowns, stores or labour";
        }

        public void Upgrade(int plotIndex)
        {
            var why = WhyNotUpgrade(plotIndex);
            if (why != null)
            {
                throw new InvalidOperationException(why);
            }

            var plot = PlotAt(plotIndex);
            var level = Catalog.Structure(plot.Structure).Levels[plot.Level];
            Pay(level.Crowns, level.Stores, level.Labour, plot.Structure);
            State.Works.Add(new WorkState { Plot = plotIndex, Structure = plot.Structure, ToLevel = plot.Level + 1, Remaining = level.Reckonings });
            Log("work", plot.Structure, plot.Level + 1, $"upgrade started on plot {plotIndex}");
        }

        public string WhyNotStartProject(string projectId)
        {
            var project = Catalog.Project(projectId);
            if (State.Open == null)
            {
                return "projects are started at a Reckoning";
            }

            if (project.Tier > State.Tier)
            {
                return $"{projectId} needs the {project.Tier}";
            }

            if (State.Projects.Any(p => p.Project == projectId))
            {
                return $"{projectId} is already under way";
            }

            return CanAfford(project.Costs.Crowns, project.Costs.Stores, project.Costs.Labour) ? null : "not enough crowns, stores or labour";
        }

        public void StartProject(string projectId)
        {
            var why = WhyNotStartProject(projectId);
            if (why != null)
            {
                throw new InvalidOperationException(why);
            }

            var project = Catalog.Project(projectId);
            Pay(project.Costs.Crowns, project.Costs.Stores, project.Costs.Labour, projectId);
            State.Projects.Add(new ProjectState { Project = projectId, Remaining = project.Reckonings });
            Log("project", projectId, project.Reckonings, "started");
        }

        // ---- Step 4: errands ----

        /// <summary>Whether a person is free: not seated, not away on an errand, not resting.</summary>
        public bool IsFree(string personId) =>
            State.Seats.All(s => s.Holder != personId) && State.Errands.All(e => e.Follower != personId) && State.Resting.All(r => r.Person != personId);

        public void SendErrand(string errandId, string followerId)
        {
            RequireOpen();
            var errand = Catalog.Errand(errandId);
            Catalog.CheckPerson(followerId);
            if (!IsFree(followerId))
            {
                throw new InvalidOperationException($"{followerId} is seated, away or resting.");
            }

            Pay(errand.Costs.Crowns, errand.Costs.Stores, errand.Costs.Labour, errandId);
            State.Errands.Add(new ErrandState { Errand = errandId, Follower = followerId, Remaining = errand.Reckonings });
            Log("errand", errandId, errand.Reckonings, $"{followerId} sets out");
        }

        // ---- Seats ----

        public void AssignSeat(string seatId, string personId)
        {
            var seat = Catalog.Seat(seatId);
            Catalog.CheckPerson(personId);
            if (seat.Tier > State.Tier)
            {
                throw new InvalidOperationException($"{seatId} opens at the {seat.Tier}.");
            }

            if (seatId == State.ClerkSeat)
            {
                throw new InvalidOperationException($"The bank's clerk holds {seatId} until the arrears are paid.");
            }

            if (State.Errands.Any(e => e.Follower == personId) || State.Resting.Any(r => r.Person == personId))
            {
                throw new InvalidOperationException($"{personId} is away or resting.");
            }

            State.Seats.RemoveAll(s => s.Seat == seatId || s.Holder == personId);
            State.Seats.Add(new SeatState { Seat = seatId, Holder = personId });
            State.Seats.Sort((a, b) => string.CompareOrdinal(a.Seat, b.Seat));
            State.SeatWarnings.Remove(personId);
            Log("seat", seatId, 0, personId);
        }

        public void ClearSeat(string seatId)
        {
            Catalog.Seat(seatId);
            if (seatId == State.ClerkSeat)
            {
                throw new InvalidOperationException($"The bank's clerk holds {seatId} until the arrears are paid.");
            }

            State.Seats.RemoveAll(s => s.Seat == seatId);
            Log("seat", seatId, 0, "empty");
        }

        /// <summary>Pays the arrears of missed note payments: the liens lift and the clerk leaves his seat.</summary>
        public void PayArrears()
        {
            if (State.Arrears <= 0)
            {
                return;
            }

            if (State.Resources.Crowns < State.Arrears)
            {
                throw new InvalidOperationException($"The arrears are {State.Arrears} crowns.");
            }

            State.Resources.Crowns -= State.Arrears;
            Log("lien", null, -State.Arrears, "arrears paid; the liens lift");
            State.Arrears = 0;
            State.MissedPayments = 0;
            foreach (var plot in State.Plots)
            {
                plot.Lien = false;
            }

            State.Plots.RemoveAll(p => p.Structure == null && p.Index != 0);
            if (State.ClerkSeat != null)
            {
                State.Seats.RemoveAll(s => s.Seat == State.ClerkSeat);
                Log("clerk", State.ClerkSeat, 0, "the clerk goes home");
                State.ClerkSeat = null;
            }
        }

        // ---- Tier 2 and sites ----

        /// <summary>Tier 2 needs every stat at the settings' minimum, the main-story flag and the recognition flag.</summary>
        public string WhyNotBarony()
        {
            if (State.Tier != HoldingTier.Manor)
            {
                return "already a barony";
            }

            foreach (HoldingStat stat in Enum.GetValues(typeof(HoldingStat)))
            {
                if (GetStat(stat) < Settings.BaronyMinStats)
                {
                    return $"{stat} is below {Settings.BaronyMinStats}";
                }
            }

            if (!_flags.GetBool(Settings.BaronyStoryFlag))
            {
                return "the story hasn't reached it";
            }

            return _flags.GetBool(Settings.BaronyRecognitionFlag) ? null : "the holding isn't recognised yet";
        }

        public bool CanRiseToBarony => WhyNotBarony() == null;

        public void RiseToBarony()
        {
            var why = WhyNotBarony();
            if (why != null)
            {
                throw new InvalidOperationException(why);
            }

            State.Tier = HoldingTier.Barony;
            Log("tier", HoldingData.TierKey(HoldingTier.Barony), 2, "the holding is a barony");
        }

        public void AddSite(string siteId, SiteTerms terms)
        {
            var site = Catalog.Site(siteId);
            if (State.Tier != HoldingTier.Barony)
            {
                throw new InvalidOperationException("Sites come under the banner of a barony.");
            }

            if (State.Sites.Count >= Settings.BaronyMaxSites)
            {
                throw new InvalidOperationException($"A barony holds at most {Settings.BaronyMaxSites} sites.");
            }

            if (State.Sites.Any(s => s.Site == siteId))
            {
                throw new InvalidOperationException($"{siteId} is already under the banner.");
            }

            if (!site.Terms.Contains(terms))
            {
                throw new InvalidOperationException($"{siteId} can't come under the banner as {terms}.");
            }

            State.Sites.Add(new SiteState { Site = siteId, Terms = terms });
            Log("site", siteId, site.Plots, terms.ToString());
        }
    }
}
