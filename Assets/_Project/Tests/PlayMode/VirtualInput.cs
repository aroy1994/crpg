using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// P-1: real input for tests, through the Input System, the way a player's (or a remote desktop's) mouse and
    /// keyboard arrive. A test mouse and keyboard are added once and made current, so the game reads them.
    /// </summary>
    internal static class VirtualInput
    {
        private static Mouse _mouse;

        /// <summary>Real input needs frames on a screen: without graphics (batch-mode editor runs) the test is skipped; run it in the built player.</summary>
        public static void RequireScreen()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("Real clicks need a screen: run this in the built player (-testPlatform StandaloneWindows64).");
            }
        }
        private static Keyboard _keyboard;

        public static Mouse Mouse
        {
            get
            {
                if (_mouse == null || !_mouse.added)
                {
                    _mouse = InputSystem.AddDevice<Mouse>("P1 Test Mouse");
                }

                _mouse.MakeCurrent();
                return _mouse;
            }
        }

        public static Keyboard Keyboard
        {
            get
            {
                if (_keyboard == null || !_keyboard.added)
                {
                    _keyboard = InputSystem.AddDevice<Keyboard>("P1 Test Keyboard");
                }

                _keyboard.MakeCurrent();
                return _keyboard;
            }
        }

        /// <summary>Moves the pointer to a screen point (pixels, origin bottom left), then presses and releases the left button.</summary>
        public static IEnumerator Click(Vector2 screen, int heldFrames = 2)
        {
            var mouse = Mouse;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, true));
            if (heldFrames == 0)
            {
                // Down and up in the same input update.
                InputSystem.QueueStateEvent(mouse, new MouseState { position = screen }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, false));
            }

            for (var i = 0; i < heldFrames; i++)
            {
                yield return null;
            }

            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, false));
            yield return null;
            yield return null;
        }

        /// <summary>
        /// Z-1 (R5-1): a press that arrives with no pointer movement before it, as a touch screen or a remote desktop
        /// sends it: the pointer jumps to the point and the button goes down in the same input event, so nothing was
        /// hovered or focused first. Park the pointer somewhere else before calling this.
        /// </summary>
        public static IEnumerator PressWithoutMoving(Vector2 screen, int heldFrames = 2)
        {
            var mouse = Mouse;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, true));
            for (var i = 0; i < heldFrames; i++)
            {
                yield return null;
            }

            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, false));
            yield return null;
            yield return null;
        }

        /// <summary>Moves the pointer without clicking (for hover).</summary>
        public static IEnumerator Point(Vector2 screen)
        {
            InputSystem.QueueStateEvent(Mouse, new MouseState { position = screen });
            yield return null;
            yield return null;
        }

        public static IEnumerator Press(Key key)
        {
            var keyboard = Keyboard;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        /// <summary>The screen point (pixels, origin bottom left) at the centre of a UI element.</summary>
        public static Vector2 ScreenPointOf(VisualElement element)
        {
            var panelSize = element.panel.visualTree.layout.size;
            var centre = element.worldBound.center;
            return new Vector2(centre.x / panelSize.x * Screen.width, Screen.height - (centre.y / panelSize.y * Screen.height));
        }

        /// <summary>The screen point of a world position.</summary>
        public static Vector2 ScreenPointOf(Vector3 world) => Camera.main.WorldToScreenPoint(world);

        /// <summary>Clicks a UI button, after saying in the log what the panel would pick at that point (for a failure's reason).</summary>
        public static IEnumerator ClickButton(VisualElement button, string what, int heldFrames = 2)
        {
            Assert.IsNotNull(button, what + " is on screen");
            Assert.IsNotNull(button.panel, what + " is in a panel");
            var picked = button.panel.Pick(button.worldBound.center);
            Debug.Log($"P1 {what}: bounds {button.worldBound}, panel {button.panel.visualTree.layout.size}, screen {Screen.width}x{Screen.height} -> {ScreenPointOf(button)}; the panel picks {Describe(picked)} at its centre");
            yield return Click(ScreenPointOf(button), heldFrames);
        }

        /// <summary>The first button whose text is <paramref name="text"/> under <paramref name="root"/>.</summary>
        public static Button FindButton(VisualElement root, string text) =>
            root?.Query<Button>().ToList().FirstOrDefault(b => b.text == text && b.resolvedStyle.display != DisplayStyle.None);

        public static string Describe(VisualElement element)
        {
            if (element == null)
            {
                return "nothing";
            }

            var path = string.Empty;
            for (var e = element; e != null && path.Length < 300; e = e.parent)
            {
                var name = e.GetType().Name + (string.IsNullOrEmpty(e.name) ? string.Empty : "#" + e.name) + string.Concat(e.GetClasses().Select(c => "." + c));
                path = path.Length == 0 ? name : name + " < " + path;
            }

            return path;
        }
    }
}
