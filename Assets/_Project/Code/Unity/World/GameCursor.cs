using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// PT-1 (owner playtest of 0.1.9): usable things no longer glow; pointing at one changes the cursor instead (and its
    /// name shows beside it). The cursors are drawn here in code, so there's no art file to keep: the normal one is the
    /// system arrow, the "use" one a pale arrow with a small warm ring at its tip.
    /// </summary>
    public static class GameCursor
    {
        private const int Size = 32;
        private static Texture2D _use;
        private static Texture2D _steal;
        private static Texture2D _door;
        private static int _shown; // 0 normal, 1 use, 2 steal, 3 door

        /// <summary>True while the "use" (or steal) cursor is showing (tests read it).</summary>
        public static bool OverUsable => _shown != 0;

        /// <summary>PT-3: true while the door cursor is showing (tests read it).</summary>
        public static bool OverDoor => _shown == 3;

        /// <summary>
        /// Shows the "use" cursor (or the red-ringed one for something owned) while pointing at a usable thing. PT-3: a
        /// door to go through shows the door cursor instead (placeholder art, drawn here like the others).
        /// </summary>
        public static void Show(bool overUsable, bool owned = false, bool door = false)
        {
            var want = !overUsable ? 0 : owned ? 2 : door ? 3 : 1;
            if (want == _shown)
            {
                return;
            }

            _shown = want;
            if (want == 0)
            {
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
                return;
            }

            var texture = want == 3 ? (_door ??= DrawDoor())
                : want == 2 ? (_steal ??= Draw(new Color(0.85f, 0.25f, 0.2f))) : (_use ??= Draw(new Color(0.95f, 0.78f, 0.45f)));
            Cursor.SetCursor(texture, Vector2.zero, CursorMode.Auto);
        }

        /// <summary>
        /// PT-3: the door cursor: the same pale arrow, with a small arched plank door (warm wood, a dark edge, a ring
        /// handle) at its lower right in place of the ring. Placeholder art until the UI art pass (QB-8).
        /// </summary>
        private static Texture2D DrawDoor()
        {
            var texture = Draw(new Color(0f, 0f, 0f, 0f), false);
            texture.name = "Cursor (door)";
            var edge = new Color(0.08f, 0.07f, 0.06f);
            var wood = new Color(0.62f, 0.42f, 0.24f);
            var plank = new Color(0.5f, 0.33f, 0.19f);
            var iron = new Color(0.95f, 0.78f, 0.45f);

            // The door: 11 px wide, 15 px tall, its top a half-round arch; y counts down from the cursor's top.
            const int left = 17, right = 27, top = 14, bottom = 30;
            const int archY = top + 5;
            const float cx = (left + right) / 2f, radius = (right - left) / 2f;
            for (var y = top; y <= bottom; y++)
            {
                for (var x = left; x <= right; x++)
                {
                    var inArch = y >= archY || ((x - cx) * (x - cx)) + ((y - archY) * (y - archY)) <= radius * radius;
                    if (!inArch)
                    {
                        continue;
                    }

                    var rim = x == left || x == right || y == bottom || (y < archY && ((x - cx) * (x - cx)) + ((y - archY) * (y - archY)) > (radius - 1.2f) * (radius - 1.2f));
                    var color = rim ? edge : (x - left) % 4 == 0 ? plank : wood;
                    texture.SetPixel(x, Size - 1 - y, color);
                }
            }

            // The ring handle, right of the middle.
            texture.SetPixel(right - 3, Size - 1 - (archY + 5), iron);
            texture.SetPixel(right - 3, Size - 1 - (archY + 6), iron);
            texture.Apply();
            return texture;
        }

        private static Texture2D Draw(Color ring) => Draw(ring, true);

        private static Texture2D Draw(Color ring, bool withRing)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "Cursor (use)" };
            var clear = new Color(0f, 0f, 0f, 0f);
            var body = new Color(0.93f, 0.9f, 0.84f);
            var edge = new Color(0.08f, 0.07f, 0.06f);
            for (var y = 0; y < Size; y++)
            {
                for (var x = 0; x < Size; x++)
                {
                    texture.SetPixel(x, Size - 1 - y, clear);
                }
            }

            // The arrow: a classic pointer, 18 px tall, dark edge and pale fill (rows from the tip down).
            for (var row = 0; row < 18; row++)
            {
                var width = row < 13 ? row / 1.3f : 0f;
                for (var x = 0; x <= width; x++)
                {
                    var border = x == 0 || x >= width - 1 || row == 12;
                    texture.SetPixel(x, Size - 1 - row, border ? edge : body);
                }
            }

            // The stem below the arrow head.
            for (var row = 12; row < 19; row++)
            {
                for (var x = 4; x <= 6; x++)
                {
                    texture.SetPixel(x + (row - 12) / 2, Size - 1 - row, x == 4 || x == 6 ? edge : body);
                }
            }

            if (!withRing)
            {
                return texture;
            }

            // The ring: a small warm circle at the lower right of the arrow.
            var cx = 20f;
            var cy = 20f;
            for (var y = 0; y < Size; y++)
            {
                for (var x = 0; x < Size; x++)
                {
                    var d = Mathf.Sqrt(((x - cx) * (x - cx)) + ((y - cy) * (y - cy)));
                    if (d >= 4.2f && d <= 6.2f)
                    {
                        texture.SetPixel(x, Size - 1 - y, d > 5.6f || d < 4.6f ? edge : ring);
                    }
                }
            }

            texture.Apply();
            return texture;
        }
    }
}
