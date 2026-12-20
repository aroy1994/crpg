using System;
using System.Collections.Generic;

namespace Crpg.Game.Fx
{
    /// <summary>QB-6: the shape a tradition's casting flourish takes (the element still decides the bolt and the hit).</summary>
    public enum TraditionMotif
    {
        /// <summary>Divine: a warm halo on the ground and soft motes rising like dust in a sunbeam.</summary>
        Halo,

        /// <summary>Arcane: a crisp ring of straight-edged facets that turns once and snaps out; hard flecks, no drift.</summary>
        Facets,

        /// <summary>Primal: green flecks curling up and clods of earth kicked from the ground.</summary>
        Growth,

        /// <summary>Occult: a few slow, dusky wisps that coil inward. Quiet: no flash of light.</summary>
        Wisps,
    }

    /// <summary>QB-6: one tradition's casting look. Colour is 0 to 1.</summary>
    public sealed class TraditionLook
    {
        public TraditionLook(string tradition, float r, float g, float b, TraditionMotif motif)
        {
            Tradition = tradition;
            R = r;
            G = g;
            B = b;
            Motif = motif;
        }

        public string Tradition { get; }

        public float R { get; }

        public float G { get; }

        public float B { get; }

        public TraditionMotif Motif { get; }

        /// <summary>A second colour for the motif's other half (primal's earth); the main colour when there is none.</summary>
        public float[] Second { get; set; }

        /// <summary>How many particles, against the plain recipe.</summary>
        public float Count { get; set; } = 1f;

        /// <summary>Positive falls, negative rises.</summary>
        public float Gravity { get; set; }    }

    /// <summary>
    /// QB-6: the four traditions' casting flourishes. Art Direction: divine light is warm and soft; occult (like the
    /// Mark) is violet and quiet; cold blue-white and violet frost belong to the Elder Age, the Vigil, the Touched and
    /// the Mark, so arcane is kept a crisper, whiter blue than ward-light and is told apart by its hard-edged shape, and
    /// occult's violet is a dusky plum, warmer and greyer than the Touched's frost.
    /// </summary>
    public static class TraditionLooks
    {
        public const string Arcane = "arcane";
        public const string Divine = "divine";
        public const string Occult = "occult";
        public const string Primal = "primal";

        /// <summary>Ward-light (#BFD8FF), which arcane must not be mistaken for.</summary>
        public static readonly float[] WardLight = { 0.75f, 0.85f, 1f };

        /// <summary>The Touched violet (#7A4FB0), which occult must not be mistaken for.</summary>
        public static readonly float[] TouchedViolet = { 0.48f, 0.31f, 0.69f };

        private static readonly Dictionary<string, TraditionLook> Looks = new Dictionary<string, TraditionLook>(StringComparer.OrdinalIgnoreCase)
        {
            [Divine] = new TraditionLook(Divine, 1f, 0.8f, 0.45f, TraditionMotif.Halo) { Gravity = -0.25f },
            [Arcane] = new TraditionLook(Arcane, 0.9f, 0.95f, 1f, TraditionMotif.Facets) { Count = 0.8f },
            [Primal] = new TraditionLook(Primal, 0.5f, 0.74f, 0.3f, TraditionMotif.Growth) { Second = new[] { 0.36f, 0.27f, 0.17f }, Gravity = 0.6f },
            [Occult] = new TraditionLook(Occult, 0.56f, 0.4f, 0.54f, TraditionMotif.Wisps) { Count = 0.5f, Gravity = 0.05f },
        };

        public static IReadOnlyCollection<string> All => Looks.Keys;

        /// <summary>The look for a tradition, or null when the caster has none (a creature's innate magic, a scroll).</summary>
        public static TraditionLook For(string tradition) => tradition != null && Looks.TryGetValue(tradition, out var look) ? look : null;

        /// <summary>Hue in degrees (0-360) and saturation (0-1) of a colour, for checking looks against each other.</summary>
        public static (float Hue, float Saturation) HueAndSaturation(float r, float g, float b)
        {
            var max = Math.Max(r, Math.Max(g, b));
            var min = Math.Min(r, Math.Min(g, b));
            var delta = max - min;
            if (delta <= 1e-5f)
            {
                return (0f, 0f);
            }

            float hue;
            if (max == r)
            {
                hue = 60f * (((g - b) / delta) % 6f);
            }
            else if (max == g)
            {
                hue = 60f * (((b - r) / delta) + 2f);
            }
            else
            {
                hue = 60f * (((r - g) / delta) + 4f);
            }

            return (hue < 0f ? hue + 360f : hue, max <= 0f ? 0f : delta / max);
        }
    }
}
