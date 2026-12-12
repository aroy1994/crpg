using System;
using Crpg.Data;

namespace Crpg.Game.Story
{
    /// <summary>
    /// T-4: asks the UI to show a readable (a letter, a notice board). Game code and Yarn call <see cref="Open"/>; the
    /// reading panel listens to <see cref="Opened"/> and calls <see cref="Close"/> when the player puts it down.
    /// </summary>
    public static class Readables
    {
        public static event Action<ReadableData> Opened;

        /// <summary>The readable on screen, or null.</summary>
        public static ReadableData Showing { get; private set; }

        /// <summary>Is anything listening (a reading panel exists)? Yarn only waits for the player when it is.</summary>
        public static bool HasViewer => Opened != null;

        public static void Open(ReadableData readable)
        {
            if (readable == null)
            {
                return;
            }

            Showing = readable;
            Opened?.Invoke(readable);
        }

        public static void Close() => Showing = null;
    }
}
