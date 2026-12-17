using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Maps
{
    /// <summary>
    /// DD-2: the maths of the world atlas. Every position is a world-map pixel (see <see cref="AtlasData"/>); each
    /// level's picture covers one rectangle of them, so a place is a fraction (u, v) of whichever picture shows it,
    /// (0, 0) at its top-left. The UI only draws what this says. Layers drawn in true miles (the Thornvale) also give
    /// miles from their west and north edges: the coordinates the travel and Holdings maps will use.
    /// </summary>
    public sealed class WorldAtlas
    {
        private readonly AtlasData _data;

        public WorldAtlas(AtlasData data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            if (_data.Layers == null || _data.Layers.Count == 0)
            {
                throw new ArgumentException("An atlas needs at least one layer.", nameof(data));
            }
        }

        public AtlasData Data => _data;

        public int LevelCount => _data.Layers.Count;

        public AtlasLayerData Layer(int level) => _data.Layers[Clamp(level)];

        /// <summary>The level whose layer has this id, or -1.</summary>
        public int LevelOf(string layerId) => _data.Layers.FindIndex(l => l.Id == layerId);

        /// <summary>Width over height of a level's picture on screen.</summary>
        public float Aspect(int level)
        {
            var layer = Layer(level);
            return layer.PixelWidth > 0 && layer.PixelHeight > 0
                ? (float)layer.PixelWidth / layer.PixelHeight
                : layer.Width / layer.Height;
        }

        /// <summary>A world-map position as a fraction of a level's picture.</summary>
        public (float u, float v) ToLayer(int level, float x, float y)
        {
            var layer = Layer(level);
            return ((x - layer.X) / layer.Width, (y - layer.Y) / layer.Height);
        }

        public (float x, float y) ToWorld(int level, float u, float v)
        {
            var layer = Layer(level);
            return (layer.X + (u * layer.Width), layer.Y + (v * layer.Height));
        }

        /// <summary>
        /// Where the next level's picture sits on this one, as fractions (left, top, right, bottom); null on the last.
        /// </summary>
        public (float left, float top, float right, float bottom)? ChildRect(int level)
        {
            if (level < 0 || level >= LevelCount - 1)
            {
                return null;
            }

            var child = Layer(level + 1);
            var (left, top) = ToLayer(level, child.X, child.Y);
            var (right, bottom) = ToLayer(level, child.X + child.Width, child.Y + child.Height);
            return (left, top, right, bottom);
        }

        /// <summary>The level a click at (u, v) on this level zooms to: the next one if the click is on it, else -1.</summary>
        public int ZoomTargetAt(int level, float u, float v)
        {
            var rect = ChildRect(level);
            if (rect == null)
            {
                return -1;
            }

            var (left, top, right, bottom) = rect.Value;
            return u >= left && u <= right && v >= top && v <= bottom ? level + 1 : -1;
        }

        /// <summary>The names to write on a level, each with where it goes; places outside the picture are left out.</summary>
        public IEnumerable<(AtlasPlaceData place, float u, float v)> PlacesAt(int level)
        {
            foreach (var place in _data.Places ?? Enumerable.Empty<AtlasPlaceData>())
            {
                if (level < place.MinLevel || level > place.MaxLevel)
                {
                    continue;
                }

                var (u, v) = ToLayer(level, place.X, place.Y);
                if (u >= 0f && u <= 1f && v >= 0f && v <= 1f)
                {
                    yield return (place, u, v);
                }
            }
        }

        /// <summary>The place the "You are here" marker stands on, or null.</summary>
        public AtlasPlaceData Here => (_data.Places ?? new List<AtlasPlaceData>()).FirstOrDefault(p => p.Id == _data.Here);

        /// <summary>Miles from a true-miles layer's west and north edges, as a world-map position.</summary>
        public static (float x, float y) FromMiles(AtlasLayerData layer, float eastMiles, float southMiles, int pixelWidth, int pixelHeight)
        {
            if (layer.Miles <= 0f)
            {
                throw new ArgumentException($"Layer '{layer.Id}' isn't drawn in miles.");
            }

            // The picture is square in miles: its height in miles follows from its pixel shape.
            var milesHigh = layer.Miles * pixelHeight / pixelWidth;
            return (layer.X + (eastMiles / layer.Miles * layer.Width), layer.Y + (southMiles / milesHigh * layer.Height));
        }

        public static (float x, float y) FromMiles(AtlasLayerData layer, float eastMiles, float southMiles) =>
            FromMiles(layer, eastMiles, southMiles, layer.PixelWidth, layer.PixelHeight);

        /// <summary>The other way: a world-map position as miles from a true-miles layer's west and north edges.</summary>
        public static (float east, float south) ToMiles(AtlasLayerData layer, float x, float y)
        {
            if (layer.Miles <= 0f)
            {
                throw new ArgumentException($"Layer '{layer.Id}' isn't drawn in miles.");
            }

            var milesHigh = layer.Miles * layer.PixelHeight / layer.PixelWidth;
            return ((x - layer.X) / layer.Width * layer.Miles, (y - layer.Y) / layer.Height * milesHigh);
        }

        private int Clamp(int level) => Math.Max(0, Math.Min(LevelCount - 1, level));
    }
}
