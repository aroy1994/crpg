using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Crpg.Unity.Interface
{
    /// <summary>
    /// Whether the mouse is over a UI panel, so clicks on panels don't also move the party or pick combat targets.
    /// Each UI (the IMGUI combat HUD, the UI Toolkit screens) registers its own check.
    /// </summary>
    public static class UiPointer
    {
        private static readonly List<Func<Vector2, bool>> Checks = new List<Func<Vector2, bool>>();

        public static void Register(Func<Vector2, bool> check)
        {
            if (check != null && !Checks.Contains(check))
            {
                Checks.Add(check);
            }
        }

        public static void Unregister(Func<Vector2, bool> check) => Checks.Remove(check);

        /// <summary>True if any UI claims the screen point (Input System coordinates: origin bottom-left).</summary>
        public static bool IsOver(Vector2 screen) => PressTakenByUi || Checks.ToList().Any(c => c(screen));

        private static int _pressTakenFrame = -10;

        /// <summary>
        /// Z-1: a UI button has just acted on a press. Buttons act on the press itself and may close their own panel at
        /// once, so for this frame and the next the press still belongs to the UI, even though nothing is under the
        /// pointer any more: the world must not also take it as an order.
        /// </summary>
        public static void PressTaken() => _pressTakenFrame = Time.frameCount;

        public static bool PressTakenByUi => Time.frameCount - _pressTakenFrame <= 1;

        /// <summary>True while a full-screen menu (the Esc menu) is open: the game ignores clicks and keys.</summary>
        public static Func<bool> IsMenuOpen { get; set; } = () => false;

        /// <summary>True while typing in a text field: keyboard shortcuts should leave the keys alone.</summary>
        public static Func<bool> IsTyping { get; set; } = () => false;
    }
}
