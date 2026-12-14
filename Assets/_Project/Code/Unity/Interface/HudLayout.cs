using UnityEngine;

namespace Crpg.Unity.Interface
{
    /// <summary>
    /// The one screen-layout rule (O-1). Everything is laid out in 1920x1080 reference units and scaled to the real
    /// screen the same way the UI Toolkit panels are (ScaleWithScreenSize, match 0.5), so IMGUI readouts and UI Toolkit
    /// screens line up at any resolution. The HUD owns a band at the top (selection readout, turn order, toolbar) and
    /// one at the bottom (controls line); every screen and window sits in the safe area between them.
    /// </summary>
    public static class HudLayout
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;

        /// <summary>Reference units at the top kept for the HUD. Matches the .safe-area top in crpg.uss.</summary>
        public const float TopBand = 84f;

        /// <summary>Reference units at the bottom kept for the controls line and the combat hint above it. Matches the .safe-area bottom in crpg.uss.</summary>
        public const float BottomBand = 56f;

        /// <summary>Screen pixels per reference unit (the geometric mean of the width and height ratios, as match 0.5 does).</summary>
        public static float Scale => Mathf.Sqrt(Screen.width / ReferenceWidth * (Screen.height / ReferenceHeight));

        /// <summary>The screen's width in reference units.</summary>
        public static float Width => Screen.width / Scale;

        /// <summary>The screen's height in reference units.</summary>
        public static float Height => Screen.height / Scale;

        /// <summary>
        /// B-1: true while a full-screen presentation (a dream) owns the screen: the HUD, its readouts and the toasts
        /// stay hidden until it ends.
        /// </summary>
        public static bool HudHidden => Loading || Crpg.Unity.Dialogue.DialogueController.Active is { IsDream: true, IsRunning: true };

        /// <summary>V-4: the loading screen is up; the IMGUI panels would otherwise draw over it.</summary>
        public static bool Loading { get; set; }

        /// <summary>Z-1: the loading card is still on screen (it stays through its fade, after <see cref="Loading"/> clears).
        /// A picture of the screen taken now would be dark.</summary>
        public static bool LoadingCardShown { get; set; }

        /// <summary>Call at the top of OnGUI: IMGUI then draws in reference units (and Event.mousePosition is in them too).</summary>
        public static void BeginGui()
        {
            var scale = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        }

        /// <summary>A screen point (Input System or Camera: origin bottom-left, pixels) in IMGUI reference units (origin top-left).</summary>
        public static Vector2 ToGui(Vector2 screen) => new Vector2(screen.x, Screen.height - screen.y) / Scale;

        /// <summary>A screen-pixel rectangle (origin bottom-left) as an IMGUI reference rectangle.</summary>
        public static Rect ToGui(Rect screen)
        {
            var scale = Scale;
            return new Rect(screen.x / scale, (Screen.height - screen.yMax) / scale, screen.width / scale, screen.height / scale);
        }
    }
}
