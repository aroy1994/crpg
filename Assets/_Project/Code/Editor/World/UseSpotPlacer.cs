using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.World;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Editor.World
{
    /// <summary>
    /// FF-A: finds every bench, chair, stool, pew, bed, bedroll, fire, anvil, rail, well, workbench, grave and altar in
    /// the story scenes, works out where a body stands to use it (on the NavMesh, reachable from the scene's way in)
    /// and which way it faces, writes Data/UseSpots/usespots.&lt;scene&gt;.json, and places the spots in the scene. Ids
    /// already in the file are kept for the same furniture (a spot within a meter of where it was).
    /// </summary>
    public static class UseSpotPlacer
    {
        public const string RootName = "Use Spots";

        private const string DataFolder = "Assets/_Project/Data/UseSpots";

        private static readonly string[] Scenes =
        {
            "Silverdell", "Road_BurntMill", "Chapel_StWendel", "Opening_Deepdelve", "Mine_UpperWorkings", "Mine_DeepWorks", "Mine_Breach",
        };

        /// <summary>Furniture by name (lower case, numbers and "(Clone)" taken off).</summary>
        private static readonly (string kind, Regex name)[] Furniture =
        {
            (UseKinds.Pew, new Regex(@"^chapel_pew$")),
            (UseKinds.Bench, new Regex(@"^(bench|tavern-bench|guild_bench|bench-short-hearth|crypt-stone-bench|fallen log)$")),
            (UseKinds.Chair, new Regex(@"chair")),
            (UseKinds.Stool, new Regex(@"stool|^stump$")),
            (UseKinds.Bed, new Regex(@"^rustic-bed$")),
            (UseKinds.Bedroll, new Regex(@"^(bedroll|camp-bedroll-unrolled|hideout bedroll)$")),
            (UseKinds.Fire, new Regex(@"^(campfire|camp fire|campfire-ring|house_hearth|guild_hearth|blackwood-stone-hearth)$")),
            (UseKinds.Anvil, new Regex(@"^(blacksmith-anvil|anvil_on_stump|anvil)$")),
            (UseKinds.Rail, new Regex(@"^(hitching_rail|fence_rail_panel|bridge_foot_rail|road-fence-post-rail)$")),
            (UseKinds.Well, new Regex(@"^(well|stone-well|dark_well|trough)$")),
            (UseKinds.Workbench, new Regex(@"^(carpenter-workbench|work_bench_vise|work_table|alchemy-worktable)$")),
            (UseKinds.Grave, new Regex(@"^(fresh grave|grave|gravestone|old gravestone|grave marker|headstone)$")),
            (UseKinds.Altar, new Regex(@"^(chapel_altar|crypt-stone-altar)$")),
        };

        /// <summary>Roots whose children are never furniture (people, labels, markers, cover).</summary>
        private static readonly HashSet<string> SkipRoots = new HashSet<string> { RootName, "People", "Life", "Labels", "Routine Spots", "Spawn Points", "Areas", "Ground Cover" };

        [MenuItem("Crpg/World/Find And Place Use Spots")]
        public static void ScanAndPlaceAll()
        {
            var registry = ContentLoader.LoadFolder(ContentSource.DataRoot).Registry;
            var smith = registry.OfType<PersonData>().FirstOrDefault(p => p.Scene == "Silverdell" && p.Role != null && p.Role.ToLowerInvariant().Contains("smith"));
            Directory.CreateDirectory(DataFolder);
            var report = new StringBuilder("FF-A use spots\n");
            foreach (var sceneName in Scenes)
            {
                var path = $"Assets/_Project/Scenes/{sceneName}.unity";
                if (!File.Exists(path))
                {
                    report.AppendLine($"!! no scene {sceneName}");
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var old in scene.GetRootGameObjects().Where(g => g.name == RootName))
                {
                    Object.DestroyImmediate(old);
                }

                var slug = Slug(sceneName);
                var file = Path.Combine(DataFolder, $"usespots.{slug}.json");
                var before = File.Exists(file) ? JsonConvert.DeserializeObject<UseSpotSetData>(File.ReadAllText(file)) : null;
                var spots = Find(scene, slug, smith, before?.Spots ?? new List<UseSpotData>(), report);
                var set = new UseSpotSetData
                {
                    Id = $"usespots.{slug}",
                    SchemaVersion = 1,
                    Pack = "base",
                    Name = $"{sceneName} use spots",
                    Description = "FF-A: where a body can sit, lean, lie, warm up, work or kneel, found from the furniture by the editor (Crpg > World > Find And Place Use Spots).",
                    Scene = sceneName,
                    Spots = spots,
                };
                var settings = new JsonSerializerSettings
                {
                    ContractResolver = new Newtonsoft.Json.Serialization.DefaultContractResolver { NamingStrategy = new Newtonsoft.Json.Serialization.CamelCaseNamingStrategy() },
                    Formatting = Formatting.Indented,
                    NullValueHandling = NullValueHandling.Ignore,
                };
                File.WriteAllText(file, JsonConvert.SerializeObject(set, settings) + "\n");

                var root = new GameObject(RootName);
                foreach (var data in spots)
                {
                    var go = new GameObject("Use " + data.Id);
                    go.transform.SetParent(root.transform, false);
                    go.transform.position = new Vector3(data.At[0], data.At[1], data.At[2]);
                    go.transform.rotation = Quaternion.Euler(0f, data.Yaw, 0f);
                    var spot = go.AddComponent<UseSpot>();
                    spot.Id = data.Id;
                    spot.Kind = data.Kind;
                    spot.User = data.User;
                    // QB-10: the seat itself, so a sitter's hips are drawn over it (SeatFit).
                    spot.HasSeat = data.Seat != null && data.Seat.Count == 3;
                    spot.Seat = spot.HasSeat ? new Vector3(data.Seat[0], data.Seat[1], data.Seat[2]) : Vector3.zero;
                }

                report.AppendLine($"{sceneName}: {spots.Count} spots ({string.Join(", ", spots.GroupBy(s => s.Kind).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}"))})");
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            AssetDatabase.Refresh();
            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine("Logs", "usespots.txt"), report.ToString());
            Debug.Log(report.ToString());
        }

        public static void ScanAndPlaceFromCommandLine() => ScanAndPlaceAll();

        private static string Slug(string scene) => scene.ToLowerInvariant().Replace('_', '-');

        private static string Normal(string name)
        {
            var n = name.ToLowerInvariant().Replace("(clone)", string.Empty).Trim();
            n = Regex.Replace(n, @"\s*\(\d+\)$", string.Empty);
            // Blender models ("BM bench") and pack meshes ("SM_bench_LOD0") carry their furniture name inside.
            n = Regex.Replace(n, @"^(bm|sm)[ _]", string.Empty);
            n = Regex.Replace(n, @"_lod\d$", string.Empty);
            n = Regex.Replace(n, @"[_\- ]\d+$", string.Empty);
            return n.Trim();
        }

        private static List<UseSpotData> Find(UnityEngine.SceneManagement.Scene scene, string slug, PersonData smith, List<UseSpotData> before, StringBuilder report)
        {
            var smithId = smith?.Id;
            var found = new List<UseSpotData>();
            var misses = new Dictionary<string, int>();
            var from = WayIn(scene);
            var unreachable = 0;
            foreach (var root in scene.GetRootGameObjects().Where(r => !SkipRoots.Contains(r.name)))
            {
                Visit(root.transform);
            }

            // Steps and the washing place are places, not furniture: the routine spots mark them.
            foreach (var marker in scene.GetRootGameObjects().Where(r => r.name == "Routine Spots").SelectMany(r => r.GetComponentsInChildren<RoutineSpot>()))
            {
                if (marker.Id.Contains("steps"))
                {
                    for (var i = 0; i < 3; i++)
                    {
                        var at = marker.transform.position + (Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * Mathf.Min(1.2f, marker.Radius));
                        Add(UseKinds.Steps, at, Yaw(marker.transform.position - at, true), "steps by " + marker.Id, null);
                    }
                }
                else if (marker.Id.Contains("washing"))
                {
                    Add(UseKinds.WashingStone, marker.transform.position, Yaw(Vector3.forward, false), "washing place " + marker.Id, null);
                }
            }

            // The smith works where he stands at his post: his anvil is there (no anvil model in the smithy yet).
            var smithFigure = smith == null || slug != "silverdell" ? null
                : scene.GetRootGameObjects().Where(r => r.name == "People").SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(x => x.name == smith.FigureName);
            if (smithFigure != null && !found.Any(s => s.Kind == UseKinds.Anvil))
            {
                // His figure's middle stands a metre up: the ground under it.
                var post = NavMesh.SamplePosition(smithFigure.position, out var under, 2.5f, NavMesh.AllAreas) ? under.position : smithFigure.position;
                Add(UseKinds.Anvil, post, smithFigure.eulerAngles.y, "the smith's post", smithId);
            }

            report.AppendLine($"  {scene.name}: {unreachable} candidate stand points off the NavMesh or cut off");
            // For the owner's checks: furniture-like names that aren't use spots (yet).
            var near = new Regex(@"bench|chair|stool|anvil|rail|fence|well|table|log|stump|step|hearth|forge|bed|seat|pew|grave|trough|barrel");
            report.AppendLine("  unmatched: " + string.Join(", ", misses.Where(m => near.IsMatch(m.Key)).OrderByDescending(m => m.Value).Take(40).Select(m => $"{m.Key} {m.Value}")));
            return found;

            void Visit(Transform t)
            {
                if (!t.gameObject.activeInHierarchy)
                {
                    return;
                }

                var name = Normal(t.name);
                var match = Furniture.FirstOrDefault(f => f.name.IsMatch(name) && !name.StartsWith("shop_sign"));
                if (match.kind != null)
                {
                    Furnish(t, match.kind);
                    return;
                }

                misses[name] = misses.TryGetValue(name, out var n) ? n + 1 : 1;
                foreach (Transform child in t)
                {
                    Visit(child);
                }
            }

            void Furnish(Transform t, string kind)
            {
                var renderers = t.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToList();
                var bounds = renderers.Count > 0 ? renderers.Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; }) : new Bounds(t.position, Vector3.one * 0.5f);
                var centre = new Vector3(bounds.center.x, t.position.y, bounds.center.z);
                // The long side of a bench or pew seats two; everything else one.
                var along = bounds.size.x >= bounds.size.z ? Vector3.right : Vector3.forward;
                var across = Vector3.Cross(Vector3.up, along);
                var depth = Mathf.Min(bounds.size.x, bounds.size.z);
                var length = Mathf.Max(bounds.size.x, bounds.size.z);
                var seats = (kind == UseKinds.Bench || kind == UseKinds.Pew) && length > 1.6f ? new[] { -0.45f, 0.45f } : new[] { 0f };
                var seat = UseKinds.Seats.Contains(kind) || kind == UseKinds.Bed || kind == UseKinds.Bedroll;
                // QB-10: furniture a body sits on records where it sits, so the sitter lands on it and not beside it.
                var sitsOn = UseKinds.Seats.Contains(kind);
                foreach (var offset in seats)
                {
                    var middle = centre + (along * offset);
                    // Seats: stand just off the long side, facing away (ready to sit). Work and fires: stand off a
                    // side, facing in. Try the sides in turn until one is on the NavMesh and reachable.
                    var sides = new[] { across, -across, along, -along };
                    var placed = false;
                    foreach (var side in sides)
                    {
                        var gap = (side == along || side == -along ? length : depth) * 0.5f + (seat ? 0.3f : 0.5f);
                        var at = middle + (side * gap);
                        if (!Reachable(at, from, out var ground))
                        {
                            continue;
                        }

                        var seatAt = new Vector3(middle.x, t.position.y, middle.z);
                        Vector3? stand = null;
                        if (sitsOn && kind != UseKinds.Steps)
                        {
                            // Run C: the seat place is on the side sat from (a wide stump or log is sat on at its edge),
                            // and the stand point is a fixed short step in front of it. The NavMesh point found is only
                            // where the walk ends (it can be well off, beside a table or a wall); the last step there
                            // is a slide, so the hips always reach the seat.
                            var end = side == along || side == -along;
                            var edge = (end ? centre : middle) + (side * Crpg.Game.Animation.SeatPlacement.SeatDepthOffset(end ? length : depth));
                            seatAt = new Vector3(edge.x, t.position.y, edge.z);
                            var (sx, sz) = Crpg.Game.Animation.SeatPlacement.StandPoint(seatAt.x, seatAt.z, side.x, side.z);
                            if (!Crpg.Game.Animation.SeatPlacement.WalkEndsNear(sx, sz, ground.x, ground.z))
                            {
                                continue;
                            }

                            stand = new Vector3(sx, ground.y, sz);
                        }
                        else if (sitsOn && !Crpg.Game.Animation.SeatPlacement.SeatInReach(ground.x, ground.z, seatAt.x, seatAt.z))
                        {
                            // QB-10: the NavMesh may only be found a way off (round a table's end): a stand point too far
                            // from the seat would sit the body on the floor beside it, so that side isn't used.
                            continue;
                        }

                        var user = kind == UseKinds.Anvil && slug == "silverdell" && smithId != null ? smithId : UseSpotData.Anyone;
                        Add(kind, ground, Yaw(seat ? side : -side, false), t.name, user, sitsOn ? seatAt : (Vector3?)null, stand);
                        placed = true;
                        break;
                    }

                    if (!placed)
                    {
                        unreachable++;
                    }
                }
            }

            void Add(string kind, Vector3 at, float yaw, string what, string user, Vector3? seatAt = null, Vector3? stand = null)
            {
                if (!Reachable(at, from, out var ground))
                {
                    unreachable++;
                    return;
                }

                // A furniture seat's spot is its stand point in front of the seat; everything else stands where the walk ends.
                var place = stand ?? ground;

                // Two spots on one patch of ground would put two bodies in one place.
                if (found.Any(s => (new Vector3(s.At[0], s.At[1], s.At[2]) - place).sqrMagnitude < 0.6f * 0.6f))
                {
                    return;
                }

                // Keep a spot's ID (saves and schedules name it): the same kind near the old spot, or on the same seat.
                var same = before.FirstOrDefault(b => b.Kind == kind && b.At.Count == 3 && found.All(f => f.Id != b.Id)
                    && ((new Vector3(b.At[0], b.At[1], b.At[2]) - place).sqrMagnitude < 1f
                        || (new Vector3(b.At[0], b.At[1], b.At[2]) - ground).sqrMagnitude < 1f
                        || (seatAt is Vector3 s && b.Seat != null && b.Seat.Count == 3 && (new Vector3(b.Seat[0], b.Seat[1], b.Seat[2]) - s).sqrMagnitude < 0.5f * 0.5f)));
                var id = same?.Id ?? NextId(kind);
                found.Add(new UseSpotData
                {
                    Id = id,
                    Kind = kind,
                    At = new List<float> { Round(place.x), Round(place.y), Round(place.z) },
                    Yaw = Mathf.Round(yaw),
                    User = user ?? UseSpotData.Anyone,
                    From = what,
                    Seat = seatAt is Vector3 on ? new List<float> { Round(on.x), Round(on.y), Round(on.z) } : null,
                });
            }

            string NextId(string kind)
            {
                var used = new HashSet<string>(before.Select(b => b.Id).Concat(found.Select(f => f.Id)));
                for (var n = 1; ; n++)
                {
                    var id = $"use.{slug}.{kind}-{n}";
                    if (!used.Contains(id))
                    {
                        return id;
                    }
                }
            }
        }

        private static float Round(float v) => Mathf.Round(v * 100f) / 100f;

        private static float Yaw(Vector3 facing, bool _)
        {
            facing.y = 0f;
            return facing.sqrMagnitude < 0.0001f ? 0f : Quaternion.LookRotation(facing).eulerAngles.y;
        }

        /// <summary>The scene's way in (the first spawn point), where every spot must be walkable from.</summary>
        private static Vector3? WayIn(UnityEngine.SceneManagement.Scene scene)
        {
            var spawns = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "Spawn Points");
            if (spawns == null || spawns.transform.childCount == 0)
            {
                return null;
            }

            return NavMesh.SamplePosition(spawns.transform.GetChild(0).position, out var hit, 4f, NavMesh.AllAreas) ? hit.position : (Vector3?)null;
        }

        private static bool Reachable(Vector3 at, Vector3? from, out Vector3 ground)
        {
            ground = at;
            if (!NavMesh.SamplePosition(at, out var hit, 0.6f, NavMesh.AllAreas))
            {
                return false;
            }

            ground = hit.position;
            if (from == null)
            {
                return true;
            }

            var path = new NavMeshPath();
            return NavMesh.CalculatePath(from.Value, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }
    }
}
