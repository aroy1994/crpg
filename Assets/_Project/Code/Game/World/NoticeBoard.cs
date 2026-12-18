using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.World
{
    /// <summary>
    /// FF-4/FF-6: the first release's story stages in Silverdell (docs/world/dell-valley-numbers.md section 12):
    /// A the aftermath, B the Ashen in town, C the digging-out, D the night before, E after the council.
    /// </summary>
    public static class StoryStage
    {
        public static int Of(PartyState party)
        {
            var flags = party.Flags;
            return flags.GetBool("flag.m7-done") ? 4
                : flags.GetBool("flag.night-before-started") ? 3
                : flags.GetBool("flag.m4-started") ? 2
                : flags.GetBool("flag.rook-arrived") ? 1
                : 0;
        }

        public static string Letter(PartyState party) => NoticeData.Stages[Of(party)];
    }

    /// <summary>
    /// FF-6: what a notice board shows now. A stage's notices go up at that stage and stay until the stage after next
    /// (so for two stages); the party's deeds put up their own. Newest on top, at most <see cref="MaxShown"/>.
    /// </summary>
    public static class NoticeBoard
    {
        public const int MaxShown = 5;

        /// <summary>How long the stages' papers stay: up at their stage, gone at the stage after next.</summary>
        public const int StagesUp = 2;

        public static bool IsUp(PartyState party, NoticeData notice, int stage)
        {
            if (notice.Stage != null)
            {
                var at = Array.IndexOf(NoticeData.Stages, notice.Stage);
                if (stage < at || stage >= at + StagesUp)
                {
                    return false;
                }
            }

            bool Set(string id) => IsSet(party, id);
            return notice.AllFlags.All(Set)
                && (notice.AnyFlags.Count == 0 || notice.AnyFlags.Any(Set))
                && !notice.NotFlags.Any(Set)
                && notice.CountFlags.Count(Set) >= notice.AtLeast
                && (string.IsNullOrEmpty(notice.DayFlag) || party.Clock.Day - party.Flags.GetInt(notice.DayFlag) < notice.FreshDays);
        }

        /// <summary>A bool flag that's true, or a count flag above zero (three miners saved).</summary>
        public static bool IsSet(PartyState party, string flagId) =>
            party.Registry.TryGet<FlagData>(flagId, out var flag) && flag.Type == FlagType.Int ? party.Flags.GetInt(flagId) > 0 : party.Flags.GetBool(flagId);

        /// <summary>The notices up on a board now, newest first.</summary>
        public static IReadOnlyList<NoticeData> Showing(PartyState party, string boardId)
        {
            var stage = StoryStage.Of(party);
            return party.Registry.OfType<NoticeData>()
                .Where(n => n.Board == boardId && IsUp(party, n, stage))
                // The party's deeds are the newest news; then the later stage, then the later pin.
                .OrderByDescending(n => n.Stage == null ? int.MaxValue : Array.IndexOf(NoticeData.Stages, n.Stage))
                .ThenByDescending(n => n.Order)
                .Take(MaxShown)
                .ToList();
        }

        /// <summary>The board's text: the notices up now, then the old papers that never come down.</summary>
        public static string Text(PartyState party, ReadableData board, string standing)
        {
            var notices = Showing(party, board.Id).Select(n => "\"" + n.Text + "\"" + (string.IsNullOrEmpty(n.Note) ? string.Empty : " (" + n.Note + ")"));
            return string.Join("\n\n", notices.Concat(string.IsNullOrEmpty(standing) ? Enumerable.Empty<string>() : new[] { standing }));
        }

        /// <summary>Whether any notice names this readable as its board.</summary>
        public static bool IsBoard(ContentRegistry registry, string readableId) => registry.OfType<NoticeData>().Any(n => n.Board == readableId);
    }
}
