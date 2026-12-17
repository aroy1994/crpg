using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Holdings
{
    /// <summary>
    /// One sitting of court, chosen by the player (H5). Opening it ran the Ledger and called the Court; the player then
    /// rules (or explicitly leaves) every matter heard, starts works and sends errands, and closes it for the summary.
    /// </summary>
    public sealed class Reckoning
    {
        private readonly HoldingService _holding;

        internal Reckoning(HoldingService holding)
        {
            _holding = holding;
        }

        public int Day => _holding.State.Open.Day;

        /// <summary>The roll seed drawn when it opened; stored in the save so a reload rolls the same (H12).</summary>
        public int Seed => _holding.State.Open.Seed;

        /// <summary>The matters heard at this court.</summary>
        public IReadOnlyList<string> Heard => _holding.State.Open.Heard;

        /// <summary>Heard matters still waiting for the lord.</summary>
        public IReadOnlyList<string> Undecided => _holding.Undecided;

        /// <summary>In steward mode, the story matters the steward won't rule ("needs the lord").</summary>
        public IReadOnlyList<string> NeedsTheLord => _holding.Undecided.Where(m => _holding.Catalog.Matter(m).Story).ToList();

        public int LordsShareOffered => _holding.State.Open.LordsShare;

        public IReadOnlyList<HoldingLogEntry> Log => _holding.State.Open.Log;

        public int TakeLordsShare() => _holding.TakeLordsShare();

        public RulingOutcome Rule(string matterId, string rulingId) => _holding.Rule(matterId, rulingId);

        public void LeaveIt(string matterId) => _holding.LeaveIt(matterId);

        public void Build(int plot, string structureId) => _holding.Build(plot, structureId);

        public void Upgrade(int plot) => _holding.Upgrade(plot);

        public void StartProject(string projectId) => _holding.StartProject(projectId);

        public void SendErrand(string errandId, string followerId) => _holding.SendErrand(errandId, followerId);

        public ReckoningSummary Close() => _holding.CloseReckoning();
    }
}
