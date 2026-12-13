namespace Crpg.Game.Story
{
    /// <summary>
    /// P-4 fix 28: decides whether a quest change gets its own on-screen line. One story beat often moves a quest
    /// twice (starts it and sets its first objective, or finishes one stage and opens the next), which used to show
    /// "Journal updated" twice in a row. A plain update is dropped when the last line was about the same quest, or was
    /// itself "Journal updated", within <see cref="QuietSeconds"/>.
    /// </summary>
    public sealed class JournalNotices
    {
        public const double QuietSeconds = 3.0;

        private string _lastQuestId;
        private bool _lastWasUpdate;
        private double _lastAt = double.NegativeInfinity;

        /// <summary>Call for each quest change; true if it should be shown. <paramref name="now"/> is in seconds.</summary>
        public bool ShouldShow(string questId, bool isPlainUpdate, double now)
        {
            var recent = now - _lastAt < QuietSeconds;
            var show = !isPlainUpdate || !recent || (questId != _lastQuestId && !_lastWasUpdate);
            if (show)
            {
                _lastQuestId = questId;
                _lastWasUpdate = isPlainUpdate;
                _lastAt = now;
            }

            return show;
        }
    }
}
