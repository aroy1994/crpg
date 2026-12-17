using System.Collections.Generic;
using Crpg.Data;

namespace Crpg.Game.Holdings
{
    /// <summary>
    /// Everything about the player's holding, by ID, as the save stores it (the "holdings" section). It keeps no
    /// reputation, approval or morality of its own: those live in PlayerStanding and the story flags (H-A rule 4).
    /// Lists, not dictionaries, so the same state always writes the same file.
    /// </summary>
    public sealed class HoldingState
    {
        public string Holding { get; set; }

        public string Tenure { get; set; }

        public HoldingTier Tier { get; set; } = HoldingTier.Manor;

        public HoldingStatsData Stats { get; set; } = new HoldingStatsData();

        /// <summary>Crowns and Stores carry over; Labour is the hands free for this Reckoning.</summary>
        public HoldingResourcesData Resources { get; set; } = new HoldingResourcesData();

        public int Strain { get; set; }

        /// <summary>Plots that hold something (a structure, standing or derelict); a plot not listed is empty.</summary>
        public List<PlotState> Plots { get; set; } = new List<PlotState>();

        public List<SeatState> Seats { get; set; } = new List<SeatState>();

        /// <summary>Advisors warned once that they'll give up their seat.</summary>
        public List<string> SeatWarnings { get; set; } = new List<string>();

        /// <summary>The court queue, in the order it was filled.</summary>
        public List<CourtEntry> Court { get; set; } = new List<CourtEntry>();

        /// <summary>Matters ruled that don't come back.</summary>
        public List<string> Ruled { get; set; } = new List<string>();

        public List<WorkState> Works { get; set; } = new List<WorkState>();

        public List<ProjectState> Projects { get; set; } = new List<ProjectState>();

        public List<ErrandState> Errands { get; set; } = new List<ErrandState>();

        /// <summary>Followers resting after a critical failure on an errand.</summary>
        public List<RestingState> Resting { get; set; } = new List<RestingState>();

        /// <summary>Game day of the last Reckoning (none yet: one can be held at once).</summary>
        public int? LastReckoningDay { get; set; }

        /// <summary>Income is banked for each whole gap since this day.</summary>
        public int LastAccrualDay { get; set; }

        public int BankedReckonings { get; set; }

        public int BankedCrowns { get; set; }

        public int BankedStores { get; set; }

        public List<SiteState> Sites { get; set; } = new List<SiteState>();

        /// <summary>Blackwood's hidden pressure (0 to the settings' max).</summary>
        public int RavensShadow { get; set; }

        /// <summary>Main-story flags already counted toward the Raven's shadow.</summary>
        public List<string> ShadowFlagsCounted { get; set; } = new List<string>();

        /// <summary>The Reckoning in progress, with its stored roll seed (no reload luck, H12); null between Reckonings.</summary>
        public OpenReckoningState Open { get; set; }

        /// <summary>Plots whose structure is closed while Strain is Troubled.</summary>
        public List<int> ClosedPlots { get; set; } = new List<int>();

        public bool Wardship { get; set; }

        /// <summary>Note payments missed since the arrears were last cleared.</summary>
        public int MissedPayments { get; set; }

        /// <summary>Crowns owed from missed payments.</summary>
        public int Arrears { get; set; }

        /// <summary>The seat the lender's clerk holds while there are arrears.</summary>
        public string ClerkSeat { get; set; }

        public bool StewardMode { get; set; }

        public int ReckoningsHeld { get; set; }

        public int CrisesFired { get; set; }
    }

    public sealed class PlotState
    {
        public int Index { get; set; }

        public string Structure { get; set; }

        /// <summary>1 to 3 when standing; 0 while derelict.</summary>
        public int Level { get; set; }

        public bool Derelict { get; set; }

        /// <summary>Under the bank's lien: its income goes to the bank.</summary>
        public bool Lien { get; set; }
    }

    public sealed class SeatState
    {
        public string Seat { get; set; }

        public string Holder { get; set; }
    }

    public sealed class CourtEntry
    {
        public string Matter { get; set; }

        /// <summary>Times it was heard and left (each worsens it).</summary>
        public int TimesLeft { get; set; }

        /// <summary>Reckonings it waited without being heard (it doesn't worsen for that).</summary>
        public int Waited { get; set; }
    }

    public sealed class WorkState
    {
        public int Plot { get; set; }

        public string Structure { get; set; }

        public int ToLevel { get; set; }

        /// <summary>Reckonings left; 0 means finished, applied at the next Ledger.</summary>
        public int Remaining { get; set; }
    }

    public sealed class ProjectState
    {
        public string Project { get; set; }

        public int Remaining { get; set; }
    }

    public sealed class ErrandState
    {
        public string Errand { get; set; }

        public string Follower { get; set; }

        /// <summary>Reckonings away; resolved by check when it reaches 0.</summary>
        public int Remaining { get; set; }
    }

    public sealed class RestingState
    {
        public string Person { get; set; }

        public int Remaining { get; set; }
    }

    public sealed class SiteState
    {
        public string Site { get; set; }

        public SiteTerms Terms { get; set; }
    }

    /// <summary>A Reckoning that has opened and not closed: its day, its seed, and what's been done so far.</summary>
    public sealed class OpenReckoningState
    {
        public int Day { get; set; }

        public int Seed { get; set; }

        /// <summary>Matters heard at this court.</summary>
        public List<string> Heard { get; set; } = new List<string>();

        /// <summary>Heard matters already ruled or left.</summary>
        public List<string> Decided { get; set; } = new List<string>();

        /// <summary>Every change so far, for the summary.</summary>
        public List<HoldingLogEntry> Log { get; set; } = new List<HoldingLogEntry>();

        /// <summary>Crowns brought in by this Ledger (what the tithe and the lord's share are worked out from).</summary>
        public int Income { get; set; }

        /// <summary>The lord's share offered at this Ledger, and whether the player took it.</summary>
        public int LordsShare { get; set; }

        public bool LordsShareTaken { get; set; }
    }

    /// <summary>One change during a Reckoning, for the summary (and the UI later).</summary>
    public sealed class HoldingLogEntry
    {
        public HoldingLogEntry()
        {
        }

        public HoldingLogEntry(string kind, string id, int amount, string note)
        {
            Kind = kind;
            Id = id;
            Amount = amount;
            Note = note;
        }

        /// <summary>stat, resource, strain, standing, flag, income, dues, lordsShare, work, project, errand, ruling, leftIt, seat, lien, clerk, band, crisis, wardship, warning, shadow, tier, site.</summary>
        public string Kind { get; set; }

        public string Id { get; set; }

        public int Amount { get; set; }

        public string Note { get; set; }

        public override string ToString() => $"{Kind} {Id} {Amount:+0;-0;0} {Note}";
    }
}
