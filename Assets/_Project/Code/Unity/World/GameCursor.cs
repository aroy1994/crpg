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
        private static int _shown; // 0 normal, 1 use, 2 steal

        /// <summary>True while the "use" (or steal) cursor is showing (tests read it).</summary>
        public static bool OverUsable => _shown != 0;

        /// <summary>Shows the "use" cursor (or the red-ringed one for something owned) while pointing at a usable thing.</summary>
        public static void Show(bool overUsable, bool owned = false)
        {
            var want = !overUsable ? 0 : owned ? 2 : 1;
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

            var texture = want == 2 ? (_steal ??= Draw(new Color(0.85f, 0.25f, 0.2f))) : (_use ??= Draw(new Color(0.95f, 0.78f, 0.45f)));
            Cursor.SetCursor(texture, Vector2.zero, CursorMode.Auto);
        }

        private static Texture2D Draw(Color ring)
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
