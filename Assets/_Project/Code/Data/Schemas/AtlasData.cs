using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// DD-2: the read-only world atlas (the World tab of the map screen). A stack of painted layers, from the known
    /// world down to the Thornvale, each a rectangle on the world map, and the names the game writes on them (the
    /// paintings carry no lettering). Everything here is written by the editor's importer (Crpg > Maps > Re-import
    /// Atlas) from Graphic Design's position files, so a new map set is one re-import and no position is typed twice.
    /// Positions are in world-map pixels: the 4096 × 2048 picture of the whole world, x east, y south.
    /// </summary>
    public sealed class AtlasData : ContentItem
    {
        /// <summary>The layers, widest first: each level zooms into the next one's rectangle.</summary>
        public List<AtlasLayerData> Layers { get; set; } = new List<AtlasLayerData>();

        /// <summary>The names written on the maps.</summary>
        public List<AtlasPlaceData> Places { get; set; } = new List<AtlasPlaceData>();

        /// <summary>The place the "You are here" marker stands on (a place's Id).</summary>
        public string Here { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            if (Layers == null || Layers.Count == 0)
            {
                yield return "Layers: needs at least one layer.";
                yield break;
            }

            for (var i = 0; i < Layers.Count; i++)
            {
                var layer = Layers[i];
                if (string.IsNullOrWhiteSpace(layer.Id) || string.IsNullOrWhiteSpace(layer.Image))
                {
                    yield return $"Layers[{i}]: needs an id and an image.";
                }

                if (layer.Width <= 0f || layer.Height <= 0f)
                {
                    yield return $"Layers[{i}] ({layer.Id}): width and height must be above 0.";
                }

                if (i > 0 && !Layers[i - 1].Contains(layer.X + (layer.Width / 2f), layer.Y + (layer.Height / 2f)))
                {
                    yield return $"Layers[{i}] ({layer.Id}): must lie inside the layer before it ({Layers[i - 1].Id}).";
                }
            }

            foreach (var place in Places ?? new List<AtlasPlaceData>())
            {
                if (string.IsNullOrWhiteSpace(place.Id) || string.IsNullOrWhiteSpace(place.Name))
                {
                    yield return "Places: every place needs an id and a name.";
                }

                if (place.MinLevel < 0 || place.MinLevel >= Layers.Count || place.MaxLevel < place.MinLevel)
                {
                    yield return $"Places ({place.Id}): levels {place.MinLevel}-{place.MaxLevel} don't fit {Layers.Count} layers.";
                }
            }

            if (!string.IsNullOrWhiteSpace(Here) && (Places == null || Places.All(p => p.Id != Here)))
            {
                yield return $"Here: no place with id '{Here}'.";
            }
        }
    }

    /// <summary>One painted layer: its picture (in a Resources/Atlas folder) and the world-map rectangle it covers.</summary>
    public sealed class AtlasLayerData
    {
        public string Id { get; set; }

        /// <summary>The name shown above the layer ("The Thornvale").</summary>
        public string Name { get; set; }

        /// <summary>The picture's name in a Resources/Atlas folder, without extension.</summary>
        public string Image { get; set; }

        public float X { get; set; }

        public float Y { get; set; }

        public float Width { get; set; }

        public float Height { get; set; }

        /// <summary>The picture's own size in pixels (its shape on screen).</summary>
        public int PixelWidth { get; set; }

        public int PixelHeight { get; set; }

        /// <summary>
        /// For a layer drawn in true miles (the Thornvale): its width in miles. Places on it can then be given in miles
        /// from its west and north edges, the coordinates the travel and Holdings maps will share. 0 when unused.
        /// </summary>
        public float Miles { get; set; }

        public bool Contains(float x, float y) => x >= X && x <= X + Width && y >= Y && y <= Y + Height;
    }

    /// <summary>A name the game writes on the atlas, and the levels it shows at (0 is the widest).</summary>
    public sealed class AtlasPlaceData
    {
        public string Id { get; set; }

        public string Name { get; set; }

        /// <summary>town, city, hamlet, region, sea, landmark… (styles the label).</summary>
        public string Kind { get; set; }

        public float X { get; set; }

        public float Y { get; set; }

        public int MinLevel { get; set; }

        public int MaxLevel { get; set; }
    }
}
