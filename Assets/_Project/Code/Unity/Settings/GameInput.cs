using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Crpg.Unity.Settings
{
    /// <summary>
    /// B-8: the keys players can rebind, as Input System actions built in code (one map, keyboard only). Number keys
    /// for party slots and dialogue choices stay fixed. Rebinds are kept in the player's options as override JSON.
    /// </summary>
    public static class GameInput
    {
        private static InputActionMap _map;

        public static InputActionMap Map => _map ?? (_map = Build());

        public static InputAction CharacterSheet => Map["Character Sheet"];
        public static InputAction Inventory => Map["Inventory"];
        public static InputAction Journal => Map["Journal"];

        /// <summary>BB-6: opens and closes the area map.</summary>
        public static InputAction AreaMap => Map["Map"];
        public static InputAction Menu => Map["Menu"];
        public static InputAction EndTurn => Map["End Turn"];
        public static InputAction QuickSave => Map["Quicksave"];
        public static InputAction QuickLoad => Map["Quickload"];
        public static InputAction CameraFollow => Map["Camera Follow"];
        public static InputAction PanUp => Map["Pan Up"];
        public static InputAction PanDown => Map["Pan Down"];
        public static InputAction PanLeft => Map["Pan Left"];
        public static InputAction PanRight => Map["Pan Right"];
        public static InputAction Spells => Map["Spells"];

        /// <summary>DD-3: searches the nearest body or container beside the party leader.</summary>
        public static InputAction Interact => Map["Interact"];

        /// <summary>DD-6: held, shows every usable thing on screen with its name.</summary>
        public static InputAction Highlight => Map["Highlight"];

        /// <summary>GG-1: toggles sneaking out of a fight.</summary>
        public static InputAction Sneak => Map["Sneak"];

        /// <summary>Owner, 2026-12-18: opens the Encyclopedia page for whatever is under the pointer ("More (F1)").</summary>
        public static InputAction More => Map["More"];

        /// <summary>B-9: combat shortcuts for the action bar's buttons in order (and the spell list's rows while it's open).</summary>
        public const int ActionSlotCount = 10;

        public static InputAction ActionSlot(int index) => Map["Action " + (index + 1)];

        /// <summary>The actions in the order the Controls options list them.</summary>
        public static IEnumerable<InputAction> Rebindable => Map.actions;

        private static InputActionMap Build()
        {
            var map = new InputActionMap("Game");
            Button(map, "Character Sheet", "<Keyboard>/c");
            Button(map, "Inventory", "<Keyboard>/i");
            Button(map, "Journal", "<Keyboard>/j");
            Button(map, "Map", "<Keyboard>/m");
            Button(map, "Menu", "<Keyboard>/escape");
            Button(map, "End Turn", "<Keyboard>/space", "<Keyboard>/enter");
            Button(map, "Quicksave", "<Keyboard>/f5");
            Button(map, "Quickload", "<Keyboard>/f9");
            Button(map, "Camera Follow", "<Keyboard>/f");
            Button(map, "Pan Up", "<Keyboard>/w", "<Keyboard>/upArrow");
            Button(map, "Pan Down", "<Keyboard>/s", "<Keyboard>/downArrow");
            Button(map, "Pan Left", "<Keyboard>/a", "<Keyboard>/leftArrow");
            Button(map, "Pan Right", "<Keyboard>/d", "<Keyboard>/rightArrow");
            Button(map, "Spells", "<Keyboard>/b");
            Button(map, "Interact", "<Keyboard>/e");
            Button(map, "Highlight", "<Keyboard>/leftAlt", "<Keyboard>/rightAlt");
            Button(map, "Sneak", "<Keyboard>/x");
            Button(map, "More", "<Keyboard>/f1");
            for (var i = 1; i <= ActionSlotCount; i++)
            {
                Button(map, "Action " + i, "<Keyboard>/" + (i % 10));
            }

            map.Enable();
            return map;
        }

        private static void Button(InputActionMap map, string name, params string[] paths)
        {
            var action = map.AddAction(name, InputActionType.Button);
            foreach (var path in paths)
            {
                action.AddBinding(path);
            }
        }

        public static bool Pressed(InputAction action) => action.WasPressedThisFrame();

        public static bool Held(InputAction action) => action.IsPressed();

        /// <summary>The overrides as JSON for the options file ("" when everything is default).</summary>
        public static string SaveOverrides() => Map.SaveBindingOverridesAsJson();

        public static void LoadOverrides(string json)
        {
            Map.RemoveAllBindingOverrides();
            if (!string.IsNullOrEmpty(json))
            {
                Map.LoadBindingOverridesFromJson(json);
            }
        }

        public static void ResetToDefaults() => Map.RemoveAllBindingOverrides();

        /// <summary>Waits for the next key and binds it to the action's first binding (Esc cancels).</summary>
        public static InputActionRebindingExtensions.RebindingOperation Rebind(InputAction action, System.Action done)
        {
            Map.Disable();
            InputActionRebindingExtensions.RebindingOperation operation = null;
            operation = action.PerformInteractiveRebinding(0)
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnComplete(_ => Finish())
                .OnCancel(_ => Finish());
            void Finish()
            {
                operation.Dispose();
                Map.Enable();
                done();
            }

            return operation.Start();
        }

        /// <summary>PT-3: every action's name and its keys as shown, in the Controls order (read from the live bindings).</summary>
        public static IEnumerable<KeyValuePair<string, string>> Bindings()
        {
            foreach (var action in Map.actions)
            {
                yield return new KeyValuePair<string, string>(action.name, Keys(action));
            }
        }

        /// <summary>PT-3: the full controls list (mouse, every bound key, the fixed keys) for Options, the Journal and the Encyclopedia.</summary>
        public static IReadOnlyList<Crpg.Game.Settings.ControlLine> ControlsList() => Crpg.Game.Settings.ControlsGuide.Build(Bindings());

        /// <summary>The keys bound to an action, for the Controls list ("W / Up Arrow").</summary>
        public static string Keys(InputAction action)
        {
            var names = new List<string>();
            for (var i = 0; i < action.bindings.Count; i++)
            {
                names.Add(action.GetBindingDisplayString(i));
            }

            return string.Join(" / ", names);
        }
    }
}
