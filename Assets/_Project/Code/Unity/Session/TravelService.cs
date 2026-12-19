using System.Linq;
using Crpg.Data;
using Crpg.Game.Travel;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using UnityEngine;

namespace Crpg.Unity.Session
{
    /// <summary>
    /// EE-1: free travel between visited areas, from the travel map. It refuses while the party can't leave (a fight,
    /// a conversation or a scene playing), lets the time on the road pass, and sends the party to the destination's
    /// spawn point; arriving autosaves as walking through an exit does. The rules are in <see cref="TravelPlanner"/>.
    /// </summary>
    public static class TravelService
    {
        public const string FightReason = "You can't leave in the middle of a fight.";
        public const string TalkReason = "Finish the conversation first.";
        public const string SceneReason = "Not while this is happening.";
        public const string NoGameReason = "There's no game to travel in.";

        /// <summary>For testing: every area can be picked (the developer switch must be on too).</summary>
        public static bool UnlockAll { get; set; }

        /// <summary>True when the developer switch is on and every area is unlocked for testing.</summary>
        public static bool Unlocked => UnlockAll && DeveloperMode.IsOn;

        private static TravelPlanner _planner;
        private static ContentRegistry _plannerFor;

        public static TravelPlanner Planner
        {
            get
            {
                var registry = ContentSource.Registry;
                if (registry == null)
                {
                    return null;
                }

                if (_planner == null || _plannerFor != registry)
                {
                    _planner = new TravelPlanner(registry);
                    _plannerFor = registry;
                }

                return _planner;
            }
        }

        /// <summary>The area the party's leader stands in, or null.</summary>
        public static AreaData CurrentArea()
        {
            var exploration = Exploration.ExplorationController.Instance;
            var leader = Object.FindAnyObjectByType<Movement.PartyController>()?.Leader;
            return exploration != null && leader != null ? exploration.AreaAt(leader.transform.position) : null;
        }

        /// <summary>Why the party can't leave right now, or null when it can.</summary>
        public static string WhyNotLeave()
        {
            if (GameSession.Party == null)
            {
                return NoGameReason;
            }

            var combat = Object.FindAnyObjectByType<CombatController>();
            if (combat != null && combat.InCombat)
            {
                return FightReason;
            }

            if (Dialogue.DialogueController.IsAnyOpen)
            {
                return TalkReason;
            }

            if (Story.Stage.PendingTravel != null || Story.Stage.FadeAmount > 0.01f || SceneTransition.Busy)
            {
                return SceneReason;
            }

            return null;
        }

        /// <summary>Every destination as the party sees it now.</summary>
        public static System.Collections.Generic.IReadOnlyList<TravelOption> Options() =>
            Planner?.Options(GameSession.Party, CurrentArea()?.Id, Unlocked) ?? new TravelOption[0];

        /// <summary>The option for one area, or null.</summary>
        public static TravelOption Option(string areaId) => Options().FirstOrDefault(o => o.Area.Id == areaId);

        /// <summary>
        /// Goes there: refused (with the reason) if the party can't leave or the area can't be picked. The road's
        /// minutes pass on the party clock before the scene loads.
        /// </summary>
        public static string Go(string areaId)
        {
            var why = WhyNotLeave();
            if (why != null)
            {
                return why;
            }

            var option = Option(areaId);
            if (option == null)
            {
                return "There's no such place on the map.";
            }

            if (!option.CanGo)
            {
                return option.Reason;
            }

            GameSession.Party.Clock.Advance(option.Minutes);
            Debug.Log($"EE-1: travel to {option.Area.Id} ({option.Minutes} min)");
            // PT-2 (item 8): a fade to black, then the road (the clock has already moved on).
            SceneTransition.Cut(option.Area.Scene, option.Area.Travel.Spawn);
            return null;
        }

        /// <summary>"40 minutes", "1 hour 30 minutes": how long the road takes.</summary>
        public static string Duration(int minutes)
        {
            var hours = minutes / 60;
            var rest = minutes % 60;
            var h = hours == 0 ? string.Empty : hours == 1 ? "1 hour" : hours + " hours";
            var m = rest == 0 ? string.Empty : rest + " minutes";
            return hours == 0 ? m : rest == 0 ? h : h + " " + m;
        }
    }
}
