using System;

namespace Crpg.Game.Movement
{
    /// <summary>What a left-button press on the world turned into when it was let go.</summary>
    public enum WorldPressResult
    {
        None,
        Click,
        BoxSelect,
    }

    /// <summary>
    /// Playtest 2026-12-19 #10: one left-button press on the world, from press to release, kept apart from Unity so the
    /// rule can be tested. The world only owns a press that began on it: a press over a UI panel, or one made while a
    /// conversation or menu holds the world, never becomes a click or a selection box, even if the pointer is dragged
    /// out over the world or the panel closes before the button comes up.
    /// </summary>
    public sealed class WorldPress
    {
        private readonly float _dragThreshold;

        public WorldPress(float dragThreshold)
        {
            _dragThreshold = Math.Max(0f, dragThreshold);
        }

        /// <summary>True between a press the world owns and its release.</summary>
        public bool Held { get; private set; }

        /// <summary>True once a held press has moved past the threshold: it's drawing a selection box.</summary>
        public bool BoxSelecting { get; private set; }

        public float StartX { get; private set; }

        public float StartY { get; private set; }

        /// <summary>
        /// One frame of input. <paramref name="blocked"/>: a conversation, menu or scene change holds the world;
        /// <paramref name="overUi"/>: a UI panel has the pointer (only looked at on the press itself).
        /// </summary>
        public WorldPressResult Tick(bool blocked, bool overUi, bool pressed, bool released, float x, float y)
        {
            if (blocked)
            {
                // Whatever press was going is dropped, so a stale one can't wake up when the panel closes.
                Cancel();
                return WorldPressResult.None;
            }

            if (pressed)
            {
                if (overUi)
                {
                    Cancel();
                    return WorldPressResult.None;
                }

                Held = true;
                BoxSelecting = false;
                StartX = x;
                StartY = y;
            }

            if (Held && !BoxSelecting && Distance(x, y) > _dragThreshold)
            {
                BoxSelecting = true;
            }

            if (Held && released)
            {
                var result = BoxSelecting ? WorldPressResult.BoxSelect : WorldPressResult.Click;
                Cancel();
                return result;
            }

            return WorldPressResult.None;
        }

        public void Cancel()
        {
            Held = false;
            BoxSelecting = false;
        }

        private float Distance(float x, float y)
        {
            var dx = x - StartX;
            var dy = y - StartY;
            return (float)Math.Sqrt((dx * dx) + (dy * dy));
        }
    }
}
