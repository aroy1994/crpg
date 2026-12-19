using System;
using System.Collections.Generic;
using Crpg.Data;

namespace Crpg.Game.Audio
{
    /// <summary>QB-9: how much of each painted ground layer lies under a point (the four add up to 1).</summary>
    public struct GroundLayers
    {
        public float Grass;

        /// <summary>Dry trodden earth: streets, lanes, yards.</summary>
        public float Mud;

        /// <summary>Churned wet mud and puddles.</summary>
        public float WetMud;

        /// <summary>Gravel, spoil and bare stony ground.</summary>
        public float Gravel;

        /// <summary>Fallen leaves (QB-1 is adding this layer to the ground; 0 until the painted ground carries it).</summary>
        public float Leaf;

        /// <summary>Bare rock (QB-1, as <see cref="Leaf"/>).</summary>
        public float Stone;
    }

    /// <summary>QB-9: what is known about the ground under one foot, gathered by the footstep player.</summary>
    public sealed class GroundClues
    {
        /// <summary>A patch of mud or straw laid on the ground (DD-11), or null.</summary>
        public string Patch { get; set; }

        /// <summary>The surface of a named scene piece underfoot (a bridge deck, a cobbled street), or null.</summary>
        public string ObjectSurface { get; set; }

        /// <summary>The foot is in a river's water.</summary>
        public bool Wading { get; set; }

        /// <summary>The area the walker is in, or null.</summary>
        public AreaData Area { get; set; }

        /// <summary>The painted ground's layers under the foot, when there is painted ground there.</summary>
        public GroundLayers? Painted { get; set; }
    }

    /// <summary>
    /// QB-9: the ground under a foot, from the clues the scene gives. In order: a laid patch; a named piece of the scene
    /// (a bridge is wood whatever is painted under it); river water; a roofed area's own floor; the painted ground's
    /// strongest layer (so the green is grass, the lanes earth, the drives gravel, puddles mud); the area's surface.
    /// Plain arithmetic, so the order and the paint reading are tested without a scene.
    /// </summary>
    public static class GroundSounds
    {
        /// <summary>The surface under a foot.</summary>
        public static string Resolve(GroundClues clues, FootstepSettingsData settings)
        {
            if (clues == null)
            {
                return Footsteps.Dirt;
            }

            if (!string.IsNullOrEmpty(clues.Patch))
            {
                return clues.Patch;
            }

            if (!string.IsNullOrEmpty(clues.ObjectSurface))
            {
                return clues.ObjectSurface;
            }

            if (clues.Wading)
            {
                return Footsteps.Water;
            }

            // Indoors the floor is the area's own (the tavern's boards), whatever ground was painted under the building.
            if (clues.Area != null && !clues.Area.Outdoors)
            {
                return Footsteps.SurfaceOf(clues.Area);
            }

            if (clues.Painted.HasValue)
            {
                return SurfaceOf(clues.Painted.Value, settings, clues.Area?.Id);
            }

            return Footsteps.SurfaceOf(clues.Area);
        }

        /// <summary>The surface of the painted ground's strongest layer, as the data names it (grass in the Dellwood is leaves).</summary>
        public static string SurfaceOf(GroundLayers layers, FootstepSettingsData settings, string areaId)
        {
            var best = "grass";
            var most = layers.Grass;
            foreach (var (name, amount) in new[] { ("mud", layers.Mud), ("wetMud", layers.WetMud), ("gravel", layers.Gravel), ("leaf", layers.Leaf), ("stone", layers.Stone) })
            {
                if (amount > most)
                {
                    best = name;
                    most = amount;
                }
            }

            if (best == "grass" && areaId != null && settings?.AreaGrass != null && settings.AreaGrass.TryGetValue(areaId, out var underTrees))
            {
                return underTrees;
            }

            return settings?.PaintedLayers != null && settings.PaintedLayers.TryGetValue(best, out var surface) ? surface : DefaultLayer(best);
        }

        private static string DefaultLayer(string layer)
        {
            switch (layer)
            {
                case "grass": return Footsteps.Grass;
                case "wetMud": return Footsteps.Mud;
                case "gravel": return Footsteps.Gravel;
                case "leaf": return Footsteps.Leaves;
                case "stone": return Footsteps.Stone;
                default: return Footsteps.Dirt;
            }
        }

        /// <summary>
        /// A textured painted ground's vertex colour: red is packed earth, green wet mud, blue gravel, and what is left
        /// is grass (the scene builders write it so, GreyboxBuilder.PaintedGround).
        /// </summary>
        public static GroundLayers FromMixColour(float red, float green, float blue)
        {
            return new GroundLayers { Mud = red, WetMud = green, Gravel = blue, Grass = Math.Max(0f, 1f - red - green - blue) };
        }

        /// <summary>
        /// An untextured painted ground's colour (sRGB, 0..1) read as layers: green beats red only on grass, greys with
        /// little colour are stone, the rest is earth, wet where it was painted dark. The same reading the ground
        /// material makes of the paint (Blender2GroundMix.FromPaint); a test keeps the two in step.
        /// </summary>
        public static GroundLayers FromPaint(float red, float green, float blue)
        {
            var max = Math.Max(red, Math.Max(green, blue));
            var min = Math.Min(red, Math.Min(green, blue));
            var saturation = max <= 0f ? 0f : (max - min) / max;
            var greenness = max <= 0f ? 0f : (green - red) / max;
            var grass = Smooth(-0.13f, -0.02f, greenness) * Smooth(0.15f, 0.3f, saturation);
            var stone = (1f - grass) * Smooth(0.3f, 0.2f, saturation);
            var earth = 1f - grass - stone;
            var wet = earth * Smooth(0.3f, 0.2f, max);
            return new GroundLayers { Grass = grass, Mud = earth - wet, WetMud = wet, Gravel = stone };
        }

        /// <summary>The surface named by the first rule whose match is part of any of these names (case ignored), or null.</summary>
        public static string SurfaceOfName(IEnumerable<string> names, IEnumerable<GroundObjectRule> rules)
        {
            if (names == null || rules == null)
            {
                return null;
            }

            foreach (var rule in rules)
            {
                if (string.IsNullOrEmpty(rule?.Match))
                {
                    continue;
                }

                foreach (var name in names)
                {
                    if (name != null && name.IndexOf(rule.Match, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return rule.Surface;
                    }
                }
            }

            return null;
        }

        /// <summary>Smoothstep that also runs downhill (from greater than to).</summary>
        private static float Smooth(float from, float to, float value)
        {
            var t = Math.Max(0f, Math.Min(1f, (value - from) / (to - from)));
            return t * t * (3f - (2f * t));
        }
    }
}
