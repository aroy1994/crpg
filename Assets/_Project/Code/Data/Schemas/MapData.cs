using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// BB-6: the map of one scene (the M key): the piece of the world it covers, its picture, the named places on it,
    /// and where quest objectives are. The hand-written part is the scene, the style and the objective links; the
    /// rectangle, places, points and exits are written by the editor's map bake (CRPG > Bake Maps) from the scene
    /// itself, so positions are never typed twice. A scene with style "none" has no picture, but can still hold points
    /// for the objective marker.
    /// </summary>
    public sealed class MapData : ContentItem
    {
        /// <summary>A top-down picture of the scene, drawn as ink on parchment.</summary>
        public const string Render = "render";

        /// <summary>A plain floor plan drawn from where the party can walk (mine levels).</summary>
        public const string Plan = "plan";

        /// <summary>No picture: the map screen says so.</summary>
        public const string None = "none";

        public static readonly IReadOnlyCollection<string> Styles = new[] { Render, Plan, None };

        /// <summary>The Unity scene this is the map of (one map per scene).</summary>
        [JsonProperty(Required = Required.Always)]
        public string Scene { get; set; }

        public string Style { get; set; } = Render;

        /// <summary>The picture's name in a Resources/Maps folder; empty means the map's own ID.</summary>
        public string Image { get; set; }

        /// <summary>For style "none": the line the map screen shows instead (optional).</summary>
        public string NoMapText { get; set; }

        /// <summary>The part of the world the picture covers. Baked, unless <see cref="FixedBounds"/> is set.</summary>
        public MapBoundsData Bounds { get; set; } = new MapBoundsData();

        /// <summary>True: the bake keeps <see cref="Bounds"/> as written here instead of measuring the scene.</summary>
        public bool FixedBounds { get; set; }

        /// <summary>Named places, written on the map. Baked from the scene's hover names.</summary>
        public List<MapSpotData> Places { get; set; } = new List<MapSpotData>();

        /// <summary>People, encounters, story triggers and arrival points: not drawn, but objectives can point at them. Baked.</summary>
        public List<MapSpotData> Points { get; set; } = new List<MapSpotData>();

        /// <summary>Ways to other scenes. Baked.</summary>
        public List<MapExitData> Exits { get; set; } = new List<MapExitData>();

        /// <summary>Hand-written: which place, point or exit on this map each quest objective is at.</summary>
        public List<MapObjectiveData> Objectives { get; set; } = new List<MapObjectiveData>();

        [JsonIgnore]
        public bool HasPicture => Style != None;

        [JsonIgnore]
        public string ImageName => string.IsNullOrEmpty(Image) ? Id : Image;

        /// <summary>The place, point or exit with this ID, or null.</summary>
        public MapSpotData Spot(string id)
        {
            return Places.FirstOrDefault(p => p.Id == id)
                ?? Points.FirstOrDefault(p => p.Id == id)
                ?? Exits.FirstOrDefault(e => e.Id == id);
        }

        public override IEnumerable<string> CheckFields()
        {
            if (Checks.IsBlank(Scene))
            {
                yield return "a map needs a scene";
            }

            if (!Styles.Contains(Style))
            {
                yield return $"style \"{Style}\" must be render, plan or none";
            }

            if (Bounds.IsSet && (Bounds.XMax <= Bounds.XMin || Bounds.ZMax <= Bounds.ZMin))
            {
                yield return "bounds must have xMax above xMin and zMax above zMin";
            }

            var spots = Places.Concat(Points).Concat(Exits).ToList();
            if (spots.Any(s => Checks.IsBlank(s.Id)))
            {
                yield return "every place, point and exit needs an id";
            }

            foreach (var duplicate in spots.Where(s => !Checks.IsBlank(s.Id)).GroupBy(s => s.Id).Where(g => g.Count() > 1))
            {
                yield return $"spot \"{duplicate.Key}\" is listed twice";
            }

            foreach (var objective in Objectives)
            {
                if (Checks.IsBlank(objective.Quest) || Checks.IsBlank(objective.Objective) || Checks.IsBlank(objective.Target))
                {
                    yield return "every objective link needs a quest, an objective and a target";
                }
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var quest in Objectives.Select(o => o.Quest).Where(q => !Checks.IsBlank(q)).Distinct())
            {
                yield return new ContentReference("objectives.quest", quest, typeof(QuestData));
            }
        }
    }

    /// <summary>A rectangle on the ground, in world units: X runs east, Z runs north.</summary>
    public sealed class MapBoundsData
    {
        public float XMin { get; set; }

        public float ZMin { get; set; }

        public float XMax { get; set; }

        public float ZMax { get; set; }

        [JsonIgnore]
        public bool IsSet => XMin != 0f || ZMin != 0f || XMax != 0f || ZMax != 0f;

        [JsonIgnore]
        public float Width => XMax - XMin;

        [JsonIgnore]
        public float Depth => ZMax - ZMin;
    }

    /// <summary>A named spot on a map: its ID (unique in the map), the name shown and where it is.</summary>
    public class MapSpotData
    {
        public string Id { get; set; }

        public string Name { get; set; }

        public float X { get; set; }

        public float Z { get; set; }
    }

    /// <summary>A way out of the scene, and the scene it leads to.</summary>
    public sealed class MapExitData : MapSpotData
    {
        public string ToScene { get; set; }
    }

    /// <summary>One objective's place on a map. An objective can have several (any of them will do).</summary>
    public sealed class MapObjectiveData
    {
        /// <summary>quest.* ID.</summary>
        public string Quest { get; set; }

        /// <summary>The stage the objective belongs to; empty matches the objective ID in any stage.</summary>
        public string Stage { get; set; }

        /// <summary>The objective's ID within its stage.</summary>
        public string Objective { get; set; }

        /// <summary>The ID of a place, point or exit on this map.</summary>
        public string Target { get; set; }
    }
}
