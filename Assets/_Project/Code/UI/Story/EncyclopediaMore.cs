using Crpg.Game.Lore;
using Crpg.Unity.Settings;

namespace Crpg.UI.Story
{
    /// <summary>
    /// The "More" key (owner, 2026-12-18; F1 by default, rebindable in Controls). Hover boxes can't hold links that
    /// can be clicked, so whatever is under the pointer (a hover box's creature, item, condition, spell or feat, a
    /// linked term, or a person or creature in the world) names its Encyclopedia page here, and the key opens it.
    /// A hover box whose thing has an open page says so ("More (F1)").
    /// </summary>
    public static class EncyclopediaMore
    {
        private static string _ui;
        private static string _world;

        /// <summary>The page the key would open now: a hover box's first, else the thing pointed at in the world.</summary>
        public static string Current => _ui ?? _world;

        /// <summary>The hint line, with the key as bound now ("More (F1)").</summary>
        public static string Hint => Encyclopedia.MoreHint(GameInput.Keys(GameInput.More));

        /// <summary>The open page about a content item (or a page ID), or null.</summary>
        public static string PageFor(string id) => Encyclopedia.PageAbout(EncyclopediaLinks.Party?.Invoke(), id);

        /// <summary>The open page titled with a name shown in the world (a person, a creature), or null.</summary>
        public static string PageNamed(string name) => Encyclopedia.PageTitled(EncyclopediaLinks.Party?.Invoke(), name);

        /// <summary>A hover text with the hint line added when there's a page.</summary>
        public static string WithHint(string text, string pageId) =>
            string.IsNullOrEmpty(pageId) || string.IsNullOrWhiteSpace(text) ? text : $"{text}\n<size=13><color=#b8a77a>{Hint}</color></size>";

        /// <summary>A hover box opened over something with this page (null: nothing).</summary>
        public static void PointAt(string pageId) => _ui = pageId;

        /// <summary>The pointer left the hover box for this page.</summary>
        public static void Leave(string pageId)
        {
            if (_ui == pageId)
            {
                _ui = null;
            }
        }

        /// <summary>Every hover box is gone (a screen closed).</summary>
        public static void LeaveAll() => _ui = null;

        /// <summary>The page of the thing under the pointer in the world, set every frame (null: none).</summary>
        public static void PointInWorld(string pageId) => _world = pageId;

        /// <summary>Opens the current page, if any. True when one opened.</summary>
        public static bool TryOpen()
        {
            var page = Current;
            if (page == null || EncyclopediaLinks.Open == null)
            {
                return false;
            }

            _ui = null;
            EncyclopediaLinks.HideTip();
            EncyclopediaLinks.Open(page, false);
            return true;
        }
    }
}
