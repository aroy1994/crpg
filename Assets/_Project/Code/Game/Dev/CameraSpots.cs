using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.World;
using Newtonsoft.Json;

namespace Crpg.Game.Dev
{
    /// <summary>
    /// QB-0: the quality bar's fixed camera spots (<c>Data/Dev/camera-spots.json</c>). Developer data, not game content:
    /// it lives outside the content-type folders, so no content pack (and no release build) carries it. The capture
    /// runner photographs every spot at each time of day; the developer-switch key (F7) steps the game camera through
    /// the spots of the scene that's open.
    /// </summary>
    public sealed class CameraSpotFile
    {
        public int SchemaVersion { get; set; } = 1;

        /// <summary>A line for people reading the file (what it's for, how to run it).</summary>
        public string Note { get; set; }

        /// <summary>The times of day every spot is shot at (<see cref="QualityBarTimes"/> names).</summary>
        public List<string> Times { get; set; } = new List<string>();

        /// <summary>Where the party arrives in each scene the spots use (a spawn point's name).</summary>
        public List<SpotScene> Scenes { get; set; } = new List<SpotScene>();

        public List<CameraSpot> Spots { get; set; } = new List<CameraSpot>();
    }

    public sealed class SpotScene
    {
        public string Scene { get; set; }

        public string Spawn { get; set; }
    }

    public sealed class CameraSpot
    {
        /// <summary>Permanent id, e.g. "qb.silverdell.green". Screenshots are named after it, so never rename one.</summary>
        public string Id { get; set; }

        public string Scene { get; set; }

        /// <summary>The words the developer toast and the contact sheet show.</summary>
        public string Label { get; set; }

        /// <summary>The ground point the game camera looks at (the rig's position; the rig keeps y at 0).</summary>
        public SpotPoint Focus { get; set; } = new SpotPoint();

        /// <summary>The game camera's zoom: its distance from the focus, in metres (IsometricCameraRig.Distance).</summary>
        public float Zoom { get; set; } = 20f;

        /// <summary>Optional: where to stand the party for the shot (null leaves them where they are).</summary>
        public SpotPoint Party { get; set; }

        /// <summary>Optional: weather for this spot; null means clear.</summary>
        public WeatherKind? Weather { get; set; }

        /// <summary>Why this view: what it should show (for the people scoring it).</summary>
        public string Why { get; set; }

        /// <summary>The id as it goes into a file name: "qb.silverdell.green" becomes "silverdell-green".</summary>
        [JsonIgnore]
        public string Slug => CameraSpots.Slug(Id);
    }

    public sealed class SpotPoint
    {
        public float X { get; set; }

        public float Y { get; set; }

        public float Z { get; set; }
    }

    /// <summary>Reading, checking and stepping through camera spots.</summary>
    public static class CameraSpots
    {
        /// <summary>The spots file, relative to the project's Assets folder.</summary>
        public const string RelativePath = "_Project/Data/Dev/camera-spots.json";

        /// <summary>The scripted walk's file, beside the spots.</summary>
        public const string RunRelativePath = "_Project/Data/Dev/camera-run.json";

        /// <summary>
        /// QB-13: the spots for every story area outside the slice (the rest of the Dell valley, the Grey Company camp,
        /// every interior room, the Burnt Mill, the Deep Works, the Breach), beside the slice's.
        /// </summary>
        public const string AreasRelativePath = "_Project/Data/Dev/camera-spots-areas.json";

        /// <summary>QB-13: the capture's spot sets. The slice's 24 stay the default, so the QB-0 to QB-12 shots still compare.</summary>
        public const string SetSlice = "slice";

        public const string SetAreas = "areas";

        public static bool IsSet(string set) => set == SetSlice || set == SetAreas;

        /// <summary>The spots file of a set, relative to the project's Assets folder.</summary>
        public static string RelativePathOf(string set) => set == SetAreas ? AreasRelativePath : RelativePath;

        public const string IdPrefix = "qb.";

        public static CameraSpotFile Parse(string json) => JsonConvert.DeserializeObject<CameraSpotFile>(json, ContentLoader.Settings) ?? new CameraSpotFile();

        public static CameraSpotFile Load(string path) => Parse(File.ReadAllText(path));

        public static string Slug(string id)
        {
            var text = id ?? string.Empty;
            if (text.StartsWith(IdPrefix, StringComparison.Ordinal))
            {
                text = text.Substring(IdPrefix.Length);
            }

            return text.Replace('.', '-');
        }

        /// <summary>
        /// QB-13: several spot files as one (the F7 key steps through the slice's and the areas' spots together): the
        /// files' spots in order, each scene once (the first file's spawn wins), the times of any. Null files are skipped.
        /// </summary>
        public static CameraSpotFile Merge(IEnumerable<CameraSpotFile> files)
        {
            var merged = new CameraSpotFile();
            foreach (var file in files.Where(f => f != null))
            {
                merged.Note ??= file.Note;
                merged.Times.AddRange(file.Times.Where(t => !merged.Times.Contains(t)));
                merged.Scenes.AddRange(file.Scenes.Where(s => !merged.Scenes.Any(m => m.Scene == s.Scene)));
                merged.Spots.AddRange(file.Spots);
            }

            return merged;
        }

        /// <summary>The spots in one scene, in the file's order.</summary>
        public static IReadOnlyList<CameraSpot> InScene(CameraSpotFile file, string scene) =>
            file?.Spots.Where(s => string.Equals(s.Scene, scene, StringComparison.Ordinal)).ToList() ?? new List<CameraSpot>();

        /// <summary>
        /// The developer key's step: the next (+1) or previous (-1) spot in <paramref name="scene"/> after the one with
        /// id <paramref name="currentId"/> (wrapping round; the first or last when there's no current one). Null when
        /// the developer switch is off (a release build) or the scene has no spots.
        /// </summary>
        public static CameraSpot Step(CameraSpotFile file, string scene, string currentId, int direction, bool developerSwitchOn)
        {
            if (!developerSwitchOn)
            {
                return null;
            }

            var spots = InScene(file, scene);
            if (spots.Count == 0)
            {
                return null;
            }

            var step = direction < 0 ? -1 : 1;
            var at = -1;
            for (var i = 0; i < spots.Count; i++)
            {
                if (spots[i].Id == currentId)
                {
                    at = i;
                    break;
                }
            }

            if (at < 0)
            {
                return step > 0 ? spots[0] : spots[spots.Count - 1];
            }

            return spots[((at + step) % spots.Count + spots.Count) % spots.Count];
        }

        /// <summary>Everything wrong with a spots file that the data alone can show (scenes and bounds are the tests' job).</summary>
        public static IEnumerable<string> Check(CameraSpotFile file)
        {
            if (file.Spots.Count == 0)
            {
                yield return "no spots";
            }

            foreach (var time in file.Times.Where(t => !QualityBarTimes.IsKnown(t)))
            {
                yield return $"unknown time \"{time}\" (use {string.Join(", ", QualityBarTimes.Names)})";
            }

            foreach (var spot in file.Spots)
            {
                if (string.IsNullOrEmpty(spot.Id) || !spot.Id.StartsWith(IdPrefix, StringComparison.Ordinal))
                {
                    yield return $"spot \"{spot.Id}\": ids start with \"{IdPrefix}\"";
                }

                if (string.IsNullOrEmpty(spot.Scene))
                {
                    yield return $"spot \"{spot.Id}\" has no scene";
                }
                else if (!file.Scenes.Any(s => s.Scene == spot.Scene && !string.IsNullOrEmpty(s.Spawn)))
                {
                    yield return $"spot \"{spot.Id}\": scene {spot.Scene} has no spawn in \"scenes\"";
                }

                if (string.IsNullOrEmpty(spot.Label))
                {
                    yield return $"spot \"{spot.Id}\" has no label";
                }

                if (spot.Focus == null)
                {
                    yield return $"spot \"{spot.Id}\" has no focus";
                }
            }

            foreach (var group in file.Spots.GroupBy(s => s.Id).Where(g => g.Count() > 1))
            {
                yield return $"spot id \"{group.Key}\" is used {group.Count()} times";
            }

            foreach (var group in file.Spots.GroupBy(s => s.Slug).Where(g => g.Count() > 1))
            {
                yield return $"spots {string.Join(", ", group.Select(s => s.Id))} would share the file name \"{group.Key}\"";
            }
        }
    }

    /// <summary>
    /// QB-0: the times of day the quality bar shoots at, and the party-clock minute each one means. The minutes match
    /// the area looks' own (AreaLookBlend.ClockMinutesFor): noon, half past seven in the evening, one at night.
    /// </summary>
    public static class QualityBarTimes
    {
        public const string Noon = "noon";
        public const string Dusk = "dusk";
        public const string Night = "night";

        public static readonly IReadOnlyList<string> Names = new[] { Noon, Dusk, Night };

        public static bool IsKnown(string name) => Names.Contains(name);

        /// <summary>Minute of the day (0 = midnight).</summary>
        public static int MinuteOfDay(string name) =>
            name == Noon ? 12 * 60
            : name == Dusk ? (19 * 60) + 30
            : name == Night ? 60
            : throw new ArgumentException($"Unknown time of day \"{name}\".");

        /// <summary>Minutes to move a clock on so it next reads <paramref name="name"/> (0 if it already does).</summary>
        public static long MinutesUntil(long clockMinutes, string name)
        {
            var now = Crpg.Game.Exploration.TimeOfDay.MinuteOfDay(clockMinutes);
            var wait = MinuteOfDay(name) - now;
            return wait < 0 ? wait + Crpg.Game.Party.PartyClock.MinutesPerDay : wait;
        }
    }

    /// <summary>QB-0: the scripted walk through the slice (<c>Data/Dev/camera-run.json</c>), recorded as a film.</summary>
    public sealed class CameraRunFile
    {
        public int SchemaVersion { get; set; } = 1;

        public string Note { get; set; }

        public int FrameRate { get; set; } = 30;

        /// <summary>A waypoint the party can't reach in this many seconds is given up (logged) and the walk goes on.</summary>
        public float LegTimeoutSeconds { get; set; } = 30f;

        public List<RunLeg> Legs { get; set; } = new List<RunLeg>();

        public static CameraRunFile Parse(string json) => JsonConvert.DeserializeObject<CameraRunFile>(json, ContentLoader.Settings) ?? new CameraRunFile();

        public static CameraRunFile Load(string path) => Parse(File.ReadAllText(path));
    }

    /// <summary>One scene of the walk: arrive at a spawn, then walk the waypoints in order.</summary>
    public sealed class RunLeg
    {
        public string Scene { get; set; }

        public string Spawn { get; set; }

        /// <summary>A <see cref="QualityBarTimes"/> name.</summary>
        public string Time { get; set; } = QualityBarTimes.Noon;

        /// <summary>The camera's zoom while walking (a waypoint may change it).</summary>
        public float Zoom { get; set; } = 18f;

        public WeatherKind? Weather { get; set; }

        public List<RunWaypoint> Waypoints { get; set; } = new List<RunWaypoint>();
    }

    public sealed class RunWaypoint
    {
        public float X { get; set; }

        public float Z { get; set; }

        /// <summary>Seconds to stand here once arrived (the camera keeps rolling).</summary>
        public float Hold { get; set; }

        /// <summary>Optional: the zoom to ease to on the way here.</summary>
        public float? Zoom { get; set; }

        /// <summary>For the log.</summary>
        public string Label { get; set; }
    }
}
