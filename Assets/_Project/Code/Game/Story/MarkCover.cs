using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Story
{
    /// <summary>
    /// Whether worn items hide the Mark at its current stage (B-7). Each stage lists where the Mark shows (settings
    /// data): on the hand and wrist at Spreading and Marked, so gloves are enough; from Claimed it has spread up the arm
    /// to the neck, so it takes gloves and a high collar or hood.
    /// </summary>
    public static class MarkCover
    {
        public static bool IsCovered(MarkStageData stage, IEnumerable<ItemData> worn)
        {
            var covered = new HashSet<string>(worn.SelectMany(i => i.CoveredMarkAreas()));
            return stage.MustCover.All(covered.Contains);
        }

        /// <summary>The areas still showing at this stage, for the HUD and tooltips.</summary>
        public static IReadOnlyList<string> Showing(MarkStageData stage, IEnumerable<ItemData> worn)
        {
            var covered = new HashSet<string>(worn.SelectMany(i => i.CoveredMarkAreas()));
            return stage.MustCover.Where(a => !covered.Contains(a)).ToList();
        }
    }
}
