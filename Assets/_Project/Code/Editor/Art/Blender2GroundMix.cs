using System;

namespace Crpg.Editor
{
    /// <summary>How much of each ground layer one point of an outdoor ground shows, and the tint laid over them.</summary>
    public struct GroundMix
    {
        /// <summary>Layer 0 of the ground material.</summary>
        public float Grass;

        /// <summary>Layer 1: dry trodden earth (streets, lanes, yards).</summary>
        public float Mud;

        /// <summary>Layer 2: churned wet mud and puddles.</summary>
        public float WetMud;

        /// <summary>Layer 3: gravel and bare stony ground (drives, hillsides).</summary>
        public float Gravel;

        /// <summary>Linear multiplier (1 = the texture's own colour): keeps the builders' painted light and dark patches.</summary>
        public float TintRed, TintGreen, TintBlue;
    }

    /// <summary>
    /// CC-1.3: turns the colour a scene builder painted on its ground (GreyboxBuilder.PaintedGround's palette: greens for
    /// grass, browns for paths, grey-buff for gravel, near-black brown for puddles) into a mix of the library's ground
    /// textures. So every outdoor scene keeps its paths, yards and puddles exactly where they were painted, with no
    /// second description of the layout. Plain arithmetic: the tests feed it the builders' own palette.
    /// </summary>
    public static class Blender2GroundMix
    {
        /// <summary>The library slots of the four layers, in the ground material's order.</summary>
        public static readonly string[] Layers = { "grass", "mud_packed", "mud_wet", "gravel" };

        /// <summary>How far the painted colour pulls the texture toward itself (0 = texture only, 1 = the old flat colour's hue).</summary>
        public const float TintStrength = 0.5f;

        private const float TintMin = 0.55f;
        private const float TintMax = 1.45f;

        /// <summary>
        /// <paramref name="red"/>, <paramref name="green"/>, <paramref name="blue"/>: the painted colour (sRGB, 0..1).
        /// <paramref name="rock"/>: 0..1, how far up a hillside the point is (bare stone there whatever the paint says).
        /// <paramref name="means"/>: each layer's average colour (sRGB) from the library table, or null for no tint.
        /// </summary>
        public static GroundMix FromPaint(float red, float green, float blue, float rock = 0f, float[][] means = null)
        {
            var max = Math.Max(red, Math.Max(green, blue));
            var min = Math.Min(red, Math.Min(green, blue));
            var saturation = max <= 0f ? 0f : (max - min) / max;

            // Grass is the only ground whose green beats its red (measured against its brightness, so a dark puddle
            // isn't taken for turf) and it is never grey; dry, yellowed grass sits half-way to earth.
            var greenness = max <= 0f ? 0f : (green - red) / max;
            var grass = Smooth(-0.13f, -0.02f, greenness) * Smooth(0.15f, 0.3f, saturation);
            // Greys and buffs with little colour are stone: gravel drives, rock.
            var stone = (1f - grass) * Smooth(0.3f, 0.2f, saturation);
            // What is left is earth: wet where it was painted dark (puddles, ruts, the stream's bank).
            var earth = 1f - grass - stone;
            var wet = earth * Smooth(0.3f, 0.2f, max);

            var mix = new GroundMix { Grass = grass, Mud = earth - wet, WetMud = wet, Gravel = stone };
            rock = Clamp01(rock);
            mix.Grass *= 1f - rock;
            mix.Mud *= 1f - rock;
            mix.WetMud *= 1f - rock;
            mix.Gravel = mix.Gravel + ((1f - mix.Gravel) * rock);
            // Rounding can leave the four a hair off 1.
            var sum = mix.Grass + mix.Mud + mix.WetMud + mix.Gravel;
            mix.Grass /= sum;
            mix.Mud /= sum;
            mix.WetMud /= sum;
            mix.Gravel /= sum;

            mix.TintRed = mix.TintGreen = mix.TintBlue = 1f;
            if (means != null)
            {
                var weights = new[] { mix.Grass, mix.Mud, mix.WetMud, mix.Gravel };
                float r = 0f, g = 0f, b = 0f;
                for (var i = 0; i < weights.Length && i < means.Length; i++)
                {
                    r += weights[i] * means[i][0];
                    g += weights[i] * means[i][1];
                    b += weights[i] * means[i][2];
                }

                mix.TintRed = Tint(red, r);
                mix.TintGreen = Tint(green, g);
                mix.TintBlue = Tint(blue, b);
            }

            return mix;
        }

        /// <summary>The ratio of painted to textured colour, in linear light, pulled toward 1 and kept in a safe range.</summary>
        private static float Tint(float painted, float textured)
        {
            if (textured <= 0.001f)
            {
                return 1f;
            }

            var ratio = (float)Math.Pow(Linear(painted) / Linear(textured), TintStrength);
            return Math.Max(TintMin, Math.Min(TintMax, ratio));
        }

        private static float Linear(float srgb) => srgb <= 0.04045f ? srgb / 12.92f : (float)Math.Pow((srgb + 0.055f) / 1.055f, 2.4f);

        private static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));

        /// <summary>Smoothstep that also runs downhill (from > to).</summary>
        private static float Smooth(float from, float to, float value)
        {
            var t = Clamp01((value - from) / (to - from));
            return t * t * (3f - (2f * t));
        }
    }

    /// <summary>One floor or wall surface made from the library: a base slot, and optionally a second in noise patches.</summary>
    public sealed class Blender2Surface
    {
        /// <summary>The greybox material it stands in for ("Mine Floor"); also the new material's name.</summary>
        public string Name;

        /// <summary>Library slot of the surface.</summary>
        public string Base;

        /// <summary>Library slot laid over it in soft patches, or null.</summary>
        public string Patch;

        /// <summary>0..1: how much of the surface the patches cover.</summary>
        public float PatchAmount;

        /// <summary>Whether it is a strip laid over other ground with a ragged edge (cobbles).</summary>
        public bool RaggedEdge;
    }

    /// <summary>
    /// CC-1.3: which library slots make each greybox floor. The names on the left are the builders' own material names,
    /// so a floor keeps its old flat material wherever the library isn't on the computer.
    /// </summary>
    public static class Blender2Surfaces
    {
        public const string TownGround = "Town Ground";
        public const string Cobbles = "Old Dell Cobbles";

        public static readonly Blender2Surface[] All =
        {
            // Old Dell's street: cobbles with trodden earth showing through where stones have gone.
            new Blender2Surface { Name = Cobbles, Base = "cobbles", Patch = "mud_packed", PatchAmount = 0.16f, RaggedEdge = true },
            // The Upper Workings and the opening's gallery: dry rock under drifts of broken stone.
            new Blender2Surface { Name = "Mine Floor", Base = "mine_rock", Patch = "gravel", PatchAmount = 0.38f },
            new Blender2Surface { Name = "Mine Rock", Base = "mine_rock" },
            new Blender2Surface { Name = "Mine Scree", Base = "gravel", Patch = "mine_rock", PatchAmount = 0.25f },
            // The Deep Works are wet: dripping rock, silt in the low places.
            new Blender2Surface { Name = "Deep Floor", Base = "mine_rock_wet", Patch = "mud_wet", PatchAmount = 0.3f },
            new Blender2Surface { Name = "Deep Rock", Base = "mine_rock_wet" },
            new Blender2Surface { Name = "Mine Silt", Base = "mud_wet" },
            // The Breach: the miners' rough cut, then the Elder floor it broke into.
            new Blender2Surface { Name = "Breach Rubble Floor", Base = "mine_rock", Patch = "gravel", PatchAmount = 0.5f },
            new Blender2Surface { Name = "Breach Spill", Base = "gravel", Patch = "mine_rock", PatchAmount = 0.3f },
            new Blender2Surface { Name = "Elder Stone", Base = "elder_stone" },
            // DD-1: the Breach's walls were a flat dark block; the same Elder stone as the floor, laid on the walls.
            new Blender2Surface { Name = "Elder Wall", Base = "elder_stone" },
            // The chapel. The library has no flagstones yet: rough limestone stands in for the floor.
            new Blender2Surface { Name = "Chapel Flagstones", Base = "limestone_rough" },
            new Blender2Surface { Name = "Chapel Whitewash", Base = "plaster_whitewash" },
        };

        public static Blender2Surface Find(string name)
        {
            foreach (var surface in All)
            {
                if (surface.Name == name)
                {
                    return surface;
                }
            }

            return null;
        }
    }
}
