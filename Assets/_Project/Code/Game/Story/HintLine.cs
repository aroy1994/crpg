namespace Crpg.Game.Story
{
    /// <summary>
    /// Z-4 (R5-19): the scripted hint line ("Head west through the tunnel.") and the rules for taking it down again.
    /// A hint used to stay until another conversation replaced it, so it kept pointing at a goal that was already
    /// done, or at a place the party had left. Now it goes when its goal is done (the journal moved on), when the
    /// party walks into another area, and, for a hint about an enemy ("A giant rat. Click it…"), when the fight
    /// starts; an enemy hint also stays hidden until an enemy is actually in view. Plain logic: the Unity side
    /// (Stage) feeds it the area, the journal's changes and what the party can see.
    /// </summary>
    public sealed class HintLine
    {
        private string _areaId;
        private int _conversation;

        /// <summary>The hint as it was set; empty when there is none.</summary>
        public string Text { get; private set; } = string.Empty;

        /// <summary>True for a hint that talks about an enemy the player should be able to see.</summary>
        public bool NeedsEnemy { get; private set; }

        public bool IsEmpty => Text.Length == 0;

        /// <summary>
        /// Sets (or, with empty text, clears) the hint. <paramref name="areaId"/> is where the party stands (null if
        /// not known yet) and <paramref name="conversation"/> is the number of the conversation that set it (0 for
        /// none), so the journal entries that same conversation writes afterwards don't take it straight down.
        /// </summary>
        public void Set(string text, string areaId, int conversation, bool needsEnemy = false)
        {
            Text = text ?? string.Empty;
            _areaId = IsEmpty ? null : areaId;
            _conversation = IsEmpty ? 0 : conversation;
            NeedsEnemy = !IsEmpty && needsEnemy;
        }

        public void Clear() => Set(string.Empty, null, 0);

        /// <summary>Tell it where the party is now: a hint set somewhere else is finished with.</summary>
        public void AreaIs(string areaId)
        {
            if (IsEmpty || string.IsNullOrEmpty(areaId))
            {
                return;
            }

            if (_areaId == null)
            {
                // Set before the scene knew its area (a conversation on arrival): this is the hint's area.
                _areaId = areaId;
            }
            else if (_areaId != areaId)
            {
                Clear();
            }
        }

        /// <summary>
        /// The journal changed (a quest started, moved on, or an objective was ticked): the hint's goal is done.
        /// <paramref name="openConversation"/> is the number of the conversation running now, 0 for none; the hint
        /// stays if that same conversation set it, because its hint is about what comes next.
        /// </summary>
        public void GoalDone(int openConversation)
        {
            if (!IsEmpty && (openConversation == 0 || openConversation != _conversation))
            {
                Clear();
            }
        }

        /// <summary>A fight began: a hint about the enemy ("click it to start the fight") has done its work.</summary>
        public void FightStarted()
        {
            if (NeedsEnemy)
            {
                Clear();
            }
        }

        /// <summary>What the HUD shows: nothing for an enemy hint while no enemy is in view.</summary>
        public string Shown(bool enemyInView) => NeedsEnemy && !enemyInView ? string.Empty : Text;
    }
}
