using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Settings
{
    /// <summary>One line of the controls list: what to press, and what it does.</summary>
    public sealed class ControlLine
    {
        public ControlLine(string group, string input, string does, string action = null)
        {
            Group = group;
            Input = input;
            Does = does;
            Action = action;
        }

        /// <summary>"Mouse", "Keys" (rebindable) or "Fixed keys".</summary>
        public string Group { get; }

        /// <summary>What to press ("Left-click a door", "C").</summary>
        public string Input { get; }

        /// <summary>What it does, in plain words.</summary>
        public string Does { get; }

        /// <summary>The input action's name for a rebindable key; null for the mouse and fixed keys.</summary>
        public string Action { get; }
    }

    /// <summary>
    /// PT-3 (playtest #8): the full controls list for the Options' Controls tab, the Journal's How to Play and the
    /// Encyclopedia's How to play page. The keys come from the game's real input bindings (passed in), so the list
    /// can't drift from what the keys do; the mouse and the fixed number keys aren't rebindable and are listed here.
    /// </summary>
    public static class ControlsGuide
    {
        public const string MouseGroup = "Mouse";
        public const string KeysGroup = "Keys";
        public const string FixedGroup = "Fixed keys";

        /// <summary>The mouse, in the order a new player needs it.</summary>
        public static readonly IReadOnlyList<ControlLine> Mouse = new[]
        {
            new ControlLine(MouseGroup, "Left-click the ground", "Walk there"),
            new ControlLine(MouseGroup, "Left-click a person or thing", "Talk to them, or use it (the pointer changes over anything you can use)"),
            new ControlLine(MouseGroup, "Left-click a door", "Go in. The label over a door says Enter and the place's name"),
            new ControlLine(MouseGroup, "Left-click a road's end or a way out", "Leave for the next place. Waymarkers stand where a road leaves the area"),
            new ControlLine(MouseGroup, "Shift + left-click a way out, or its Travel button", "Open the travel map and pick where to go"),
            new ControlLine(MouseGroup, "Drag with the left button", "Choose several party members"),
            new ControlLine(MouseGroup, "Right-click", "Send the chosen members there, or look closely at something of note"),
            new ControlLine(MouseGroup, "Middle button drag, or the screen edges", "Move the camera"),
            new ControlLine(MouseGroup, "Mouse wheel", "Zoom in and out"),
        };

        /// <summary>Keys that can't be changed.</summary>
        public static readonly IReadOnlyList<ControlLine> Fixed = new[]
        {
            new ControlLine(FixedGroup, "1 to 6, out of a fight", "Choose a party member"),
            new ControlLine(FixedGroup, "1 to 9, in a conversation", "Pick an answer"),
        };

        /// <summary>The whole list: the mouse, then every bound action with its keys, then the fixed keys.</summary>
        /// <param name="bindings">Each input action's name and its keys as shown ("W / Up Arrow"), in order.</param>
        public static IReadOnlyList<ControlLine> Build(IEnumerable<KeyValuePair<string, string>> bindings)
        {
            var lines = new List<ControlLine>(Mouse);
            foreach (var binding in bindings ?? Enumerable.Empty<KeyValuePair<string, string>>())
            {
                var keys = string.IsNullOrWhiteSpace(binding.Value) ? "(not set)" : binding.Value;
                lines.Add(new ControlLine(KeysGroup, keys, Describe(binding.Key), binding.Key));
            }

            lines.AddRange(Fixed);
            return lines;
        }

        /// <summary>The list as plain text, one "input: what it does" line each, grouped (for the Encyclopedia page).</summary>
        public static string AsText(IEnumerable<ControlLine> lines)
        {
            var parts = new List<string>();
            foreach (var group in lines.GroupBy(l => l.Group))
            {
                parts.Add(group.Key + "\n" + string.Join("\n", group.Select(l => "• " + l.Input + "  " + l.Does)));
            }

            return string.Join("\n\n", parts);
        }

        /// <summary>What a bound action does. An action this doesn't know keeps its own name, so it's never left out.</summary>
        public static string Describe(string action)
        {
            if (string.IsNullOrEmpty(action))
            {
                return string.Empty;
            }

            if (action.StartsWith(ActionSlotPrefix, System.StringComparison.Ordinal)
                && int.TryParse(action.Substring(ActionSlotPrefix.Length), out var slot))
            {
                return $"In a fight, use button {slot} on the action bar";
            }

            return Known.TryGetValue(action, out var does) ? does : action;
        }

        private const string ActionSlotPrefix = "Action ";

        private static readonly Dictionary<string, string> Known = new Dictionary<string, string>
        {
            ["Character Sheet"] = "Open or close the character sheet",
            ["Inventory"] = "Open or close the inventory",
            ["Journal"] = "Open or close the journal (quests, the Encyclopedia, hints, How to Play)",
            ["Map"] = "Open or close the map. Its Travel button opens the travel map",
            ["Menu"] = "Open the menu, or close what's open",
            ["End Turn"] = "End your turn in a fight",
            ["Quicksave"] = "Save to the quicksave slot",
            ["Quickload"] = "Load the quicksave",
            ["Camera Follow"] = "Make the camera follow the party",
            ["Pan Up"] = "Move the camera up",
            ["Pan Down"] = "Move the camera down",
            ["Pan Left"] = "Move the camera left",
            ["Pan Right"] = "Move the camera right",
            ["Spells"] = "Open the spell list in a fight",
            ["Interact"] = "Search the nearest body or container",
            ["Highlight"] = "Hold to show everything you can use, with its name",
            ["Sneak"] = "Sneak, or stop sneaking",
            ["More"] = "Open the Encyclopedia page for what's under the pointer",
        };
    }
}
