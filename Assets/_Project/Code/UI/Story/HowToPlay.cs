using System.Collections.Generic;
using Crpg.Unity.Settings;

namespace Crpg.UI.Story
{
    /// <summary>
    /// V-4: the Journal's How to Play page, in plain words. It names the player's own key bindings, which is why it is
    /// built in code rather than kept as a data file.
    /// </summary>
    public static class HowToPlay
    {
        /// <summary>The first of an action's keys ("W / Up" is W), so the four pan keys read as one word.</summary>
        private static string First(string keys) => keys.Split(new[] { " / " }, System.StringSplitOptions.None)[0];

        /// <summary>PT-3: the Encyclopedia's How to play page (data); its full controls list is added from the bindings.</summary>
        public const string EncyclopediaPageId = "ency.how-to-play";

        /// <summary>PT-3 (playtest #8): every control, from the live bindings, as text (the mouse, the keys, the fixed keys).</summary>
        public static string ControlsText() => Crpg.Game.Settings.ControlsGuide.AsText(GameInput.ControlsList());

        public static IReadOnlyList<(string title, string text)> Sections()
        {
            return new List<(string, string)>
            {
                ("Getting around",
                    "Click the ground to walk there, and click people or things to talk to them or use them. " +
                    "Drag a box to choose several party members, or press 1 to 4 to pick one. Right-click sends the chosen ones. " +
                    $"Move the camera with {First(GameInput.Keys(GameInput.PanUp))}{First(GameInput.Keys(GameInput.PanLeft))}{First(GameInput.Keys(GameInput.PanDown))}{First(GameInput.Keys(GameInput.PanRight))}, the arrow keys or the screen edges, and zoom with the mouse wheel. " +
                    $"{GameInput.Keys(GameInput.CameraFollow)} makes the camera follow the party."),
                ("Screens",
                    $"Character sheet {GameInput.Keys(GameInput.CharacterSheet)}, inventory {GameInput.Keys(GameInput.Inventory)}, journal {GameInput.Keys(GameInput.Journal)}, map {GameInput.Keys(GameInput.AreaMap)}, menu {GameInput.Keys(GameInput.Menu)}. " +
                    $"Quicksave with {GameInput.Keys(GameInput.QuickSave)} and quickload with {GameInput.Keys(GameInput.QuickLoad)}. The game also saves by itself when you arrive somewhere new, after fights and after resting."),
                ("Going in and travelling",
                    "To go into a building, click its door. Doors brighten under the pointer, and the label says Enter with the place's name. " +
                    "To leave an area, click a road's end, a gate or a way down. To travel further, press the Travel button beside a way out, " +
                    $"Shift-click the way out, or open the map ({GameInput.Keys(GameInput.AreaMap)}) and press Travel."),
                ("A turn in a fight",
                    "Everyone acts in turn order, shown at the top. On your turn you have three actions and one reaction. " +
                    "Each button on the action bar shows its cost in diamonds: a Stride or a Strike is one, many spells are two. " +
                    "Your second attack in a turn takes a −5 penalty and the third −10 (−4 and −8 with agile weapons), so a third swing rarely lands. " +
                    $"Raising a shield, stepping away or helping a friend is often better. End your turn with {GameInput.Keys(GameInput.EndTurn)}."),
                ("Checks and how well they go",
                    "Most things you try are a roll of a twenty-sided die plus your bonus, against a number called the DC. " +
                    "Meet or beat it and you succeed. Beat it by 10 or more for a critical success, and miss by 10 or more for a critical failure. " +
                    "A natural 20 makes the result one step better, and a natural 1 one step worse. Click a roll in the combat log to see every bonus."),
                ("Resting and getting hurt",
                    "At 0 Hit Points a character falls unconscious and starts dying. Heal them quickly, or they may not get up again. " +
                    "Resting for 8 hours where it is safe brings back Hit Points, spells and daily abilities."),
                ("The Mark and suspicion",
                    "Something marked you in the deep. It speaks in violet, and only you hear it. " +
                    "It will offer help, and each gift makes it stronger. As it grows it may begin to show, and people who see it start to wonder about you. " +
                    "The Inquisition watches for exactly this. Gloves and high collars can keep it hidden for a while. What you take from it, and who learns of it, is up to you."),
                ("Controls", ControlsText()), // PT-3: every control, from the bindings
            };
        }
    }
}
