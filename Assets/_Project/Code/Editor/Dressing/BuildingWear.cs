using System.Collections.Generic;
using System.Linq;
using System.Text;
using Crpg.Unity.World;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor.Dressing
{
    /// <summary>
    /// QB-4 (Batch 16): weather and lives on the buildings' walls (batch-16.md: "mud splashes on walls, moss on north
    /// faces, soot over doors and chimneys, mended patches"), by rule rather than by hand, so every building in a town
    /// gets them and a moved building keeps them:
    ///  - mud thrown up from the street along the foot of every wall the camera sees, in two or three runs, never one
    ///    even band;
    ///  - moss low on the north faces (the shaded, wet side), and creeping round onto the north end of the west face,
    ///    where the camera sees it;
    ///  - one mended patch per building, on the face the camera sees most of;
    ///  - soot over the doors (cooking and lamp smoke rolls out of a low doorway) and down the chimney stacks;
    ///  - black mourning cloth over the doors of the houses that lost someone in the blast (dell-valley.md).
    /// The plan is pure (<see cref="Plan"/>, tested); placing finds each wall's real face with temporary mesh colliders
    /// (a kit building's box collider sits inside its walls, so a quad placed on the box would hide in the wall).
    /// </summary>
    public static class BuildingWear
    {
        public const string RootName = "Building Wear";

        /// <summary>Towards the camera (the iso rig looks north-east, yaw 45): faces that turn this way are seen.</summary>
        public static readonly Vector3 TowardCamera = new Vector3(-1f, 0f, -1f).normalized;

        /// <summary>Scenes whose buildings get the pass (the mines have no buildings; interiors are separate scenes).</summary>
        public static readonly IReadOnlyCollection<string> Scenes = new[] { "Silverdell", "Opening_Deepdelve" };

        /// <summary>
        /// The homes that lost someone in the blast and have a door in the town (dell-valley.md, "The bereaved"): the
        /// Coombs house (Jory), Old Hamm's cottage (his nephew Hobb), Gerta Stone's (Brannoc).
        /// </summary>
        public static readonly IReadOnlyCollection<string> BereavedDoors = new[] { "Door The Coombs Home", "Door Old Hamm's Cottage", "Door Gerta Stone's House" };

        /// <summary>A building as the planner sees it: its footprint's middle, size (local x, z), turn and a name.</summary>
        public readonly struct Box
        {
            public Box(string name, Vector2 centre, Vector2 size, float yaw)
            {
                Name = name;
                Centre = centre;
                Size = size;
                Yaw = yaw;
            }

            public string Name { get; }

            public Vector2 Centre { get; }

            public Vector2 Size { get; }

            public float Yaw { get; }
        }

        /// <summary>
        /// One planned mark on a wall: its kind (a wear kind), the face's outward normal, where its middle is along the
        /// face (metres from the face's middle; the face's own right is normal x up), its width and height, and how far
        /// above the ground its bottom edge is.
        /// </summary>
        public readonly struct Stroke
        {
            public Stroke(string kind, Vector3 normal, Vector3 faceMiddle, float along, float width, float height, float bottom, float faceWidth)
            {
                Kind = kind;
                Normal = normal;
                FaceMiddle = faceMiddle;
                Along = along;
                Width = width;
                Height = height;
                Bottom = bottom;
                FaceWidth = faceWidth;
            }

            public string Kind { get; }

            public Vector3 Normal { get; }

            public Vector3 FaceMiddle { get; }

            public float Along { get; }

            public float Width { get; }

            public float Height { get; }

            public float Bottom { get; }

            public float FaceWidth { get; }

            /// <summary>The face's direction to the right, looking at it from outside.</summary>
            public Vector3 Right => Vector3.Cross(Normal, Vector3.up).normalized;

            /// <summary>The point on the box's face at the stroke's middle, on the ground plane.</summary>
            public Vector3 Foot => FaceMiddle + (Right * Along);
        }

        /// <summary>The marks for one building. Same building, same marks.</summary>
        public static List<Stroke> Plan(Box box)
        {
            var strokes = new List<Stroke>();
            var random = new System.Random(Seed(box));
            float Next(float a, float b) => a + ((float)random.NextDouble() * (b - a));
            var turn = Quaternion.Euler(0f, box.Yaw, 0f);
            var faces = new[]
            {
                (turn * Vector3.right, box.Size.y, box.Size.x / 2f),
                (turn * Vector3.left, box.Size.y, box.Size.x / 2f),
                (turn * Vector3.forward, box.Size.x, box.Size.y / 2f),
                (turn * Vector3.back, box.Size.x, box.Size.y / 2f),
            };
            var centre = new Vector3(box.Centre.x, 0f, box.Centre.y);
            var bestSeen = -1f;
            var bestFace = -1;
            for (var f = 0; f < faces.Length; f++)
            {
                var (normal, width, depth) = faces[f];
                var middle = centre + (normal * depth);
                var seen = Vector3.Dot(normal, TowardCamera);
                if (seen > 0.15f)
                {
                    // Mud thrown up from the street: two or three runs of different lengths with gaps between.
                    var room = width - 0.8f;
                    var runs = Mathf.Clamp(Mathf.RoundToInt(width / 3.2f), 1, 3);
                    var cell = room / runs;
                    for (var r = 0; r < runs; r++)
                    {
                        var w = Mathf.Min(cell - 0.25f, Next(1.1f, 2.4f));
                        if (w < 0.6f)
                        {
                            continue;
                        }

                        var slack = cell - w;
                        var along = (-room / 2f) + (cell * r) + (w / 2f) + Next(0f, slack);
                        strokes.Add(new Stroke("splash", normal, middle, along, w, Next(0.5f, 0.8f), -0.06f, width));
                    }

                    if (seen * width > bestSeen)
                    {
                        bestSeen = seen * width;
                        bestFace = f;
                    }
                }

                if (normal.z > 0.7f)
                {
                    // The north face: moss along most of its foot.
                    var w = Mathf.Min(width - 0.8f, width * Next(0.5f, 0.75f));
                    strokes.Add(new Stroke("moss", normal, middle, Next(-0.2f, 0.2f) * (width - 0.8f - w), w, Next(0.5f, 0.9f), -0.05f, width));
                }

                if (normal.x < -0.7f)
                {
                    // The west face: the moss comes round its north corner (toward +z).
                    var right = Vector3.Cross(normal, Vector3.up).normalized;
                    var northEnd = Mathf.Sign(Vector3.Dot(right, Vector3.forward));
                    var w = Mathf.Min(1.2f, (width / 2f) - 0.5f);
                    if (w > 0.5f)
                    {
                        strokes.Add(new Stroke("moss", normal, middle, northEnd * ((width / 2f) - 0.4f - (w / 2f)), w, Next(0.6f, 1.0f), -0.05f, width));
                    }
                }
            }

            if (bestFace >= 0)
            {
                // One mended patch, at chest to head height, somewhere along the face seen most.
                var (normal, width, depth) = faces[bestFace];
                var w = Next(0.6f, 1.0f);
                var along = Next(-0.35f, 0.35f) * (width - 1.2f - w);
                strokes.Add(new Stroke("patch", normal, centre + (normal * depth), along, w, Next(0.45f, 0.75f), Next(0.9f, 1.6f), width));
            }

            return strokes;
        }

        private static int Seed(Box box)
        {
            unchecked
            {
                return (Mathf.RoundToInt(box.Centre.x * 10f) * 73856093) ^ (Mathf.RoundToInt(box.Centre.y * 10f) * 19349663);
            }
        }

        // ---- Placing ----

        /// <summary>Builds the scene's building wear under the dressing root. Rerunning replaces it (the root is rebuilt).</summary>
        public static void Place(Transform dressingRoot, string scene, StringBuilder report)
        {
            if (!Scenes.Contains(scene))
            {
                return;
            }

            var root = new GameObject(RootName).transform;
            root.SetParent(dressingRoot, false);
            var boxes = FindBuildings(dressingRoot);
            var temporary = new List<MeshCollider>();
            try
            {
                temporary = AddWallColliders(boxes.Select(b => b.bounds).ToList(), dressingRoot);
                Physics.SyncTransforms();
                var placed = 0;
                var missed = 0;
                foreach (var (box, _) in boxes)
                {
                    foreach (var stroke in Plan(box))
                    {
                        if (PlaceStroke(root, stroke, temporary, dressingRoot))
                        {
                            placed++;
                        }
                        else
                        {
                            missed++;
                        }
                    }
                }

                var doors = DoorsAndChimneys(root, temporary, dressingRoot, report);
                report.AppendLine($"  building wear: {boxes.Count} buildings, {placed} marks ({missed} found no wall), {doors}");
            }
            finally
            {
                foreach (var collider in temporary)
                {
                    Object.DestroyImmediate(collider);
                }
            }
        }

        /// <summary>
        /// The buildings: solid box colliders big enough to be a house (at least 3.2 m each way and 2.2 m tall), not
        /// the dressing, people, trees, rocks, tents, stalls or walls.
        /// </summary>
        private static List<(Box box, Bounds bounds)> FindBuildings(Transform skip)
        {
            var found = new List<(Box, Bounds)>();
            foreach (var collider in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.InstanceID))
            {
                var t = collider.transform;
                if (collider.isTrigger || t.IsChildOf(skip) || collider.GetComponentInParent<Interactable>() != null || !IsBuildingName(t.name))
                {
                    continue;
                }

                var scale = t.lossyScale;
                var size = new Vector3(Mathf.Abs(collider.size.x * scale.x), Mathf.Abs(collider.size.y * scale.y), Mathf.Abs(collider.size.z * scale.z));
                if (size.x < 3.2f || size.z < 3.2f || size.y < 2.2f || size.x > 40f || size.z > 40f)
                {
                    continue;
                }

                var centre = t.TransformPoint(collider.center);
                var bounds = collider.bounds;
                foreach (var renderer in RenderersNear(bounds))
                {
                    bounds.Encapsulate(renderer.bounds);
                }

                found.Add((new Box(t.name, new Vector2(centre.x, centre.z), new Vector2(size.x, size.z), t.eulerAngles.y), bounds));
            }

            return found;
        }

        /// <summary>The mourning cloth's name over a door; it says it hangs, for the grounding check.</summary>
        public static string HangingName(string house) => "Mourning Cloth hanging over " + house;

        /// <summary>Names that are never buildings, whatever their size.</summary>
        public static bool IsBuildingName(string name)
        {
            var never = new[] { "Tree", "Rock", "Boulder", "Cliff", "Tent", "Stall", "Wagon", "Cart", "Fence", "Wall", "Hedge", "Ground", "Barricade", "Pile", "Heap", "Spoil", "Floor", "Pad", "Water", "Bridge", "Stage", "Area", "Trigger", "Headframe", "Gate" };
            return !never.Any(n => name.IndexOf(n, System.StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static IEnumerable<Renderer> RenderersNear(Bounds bounds)
        {
            var grown = bounds;
            grown.Expand(new Vector3(1.2f, 0f, 1.2f));
            return Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.InstanceID)
                .Where(r => r.enabled && r.bounds.size.y > 1.5f && grown.Contains(new Vector3(r.bounds.center.x, grown.center.y, r.bounds.center.z)) && !IsGreenery(r.transform));
        }

        /// <summary>Trees and bushes stand by walls; a mark must never land on one.</summary>
        private static bool IsGreenery(Transform t)
        {
            for (; t != null; t = t.parent)
            {
                var name = t.name;
                if (new[] { "Tree", "Bush", "Holly", "Hedge", "bracken", "Ivy", "Willow", "Ground Cover" }.Any(n => name.IndexOf(n, System.StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The ground under a point, as DressingPlacer.Ground, but never one of this pass's own wall colliders (a roof's eave).</summary>
        private static float Ground(Vector3 at, Transform skip, List<MeshCollider> walls)
        {
            var rise = Mathf.Max(0f, GreyboxBuilder.ShapeLarge(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, at.x, at.z));
            var hits = Physics.RaycastAll(new Vector3(at.x, at.y + 3f + rise, at.z), Vector3.down, 12f + rise, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => !h.collider.transform.IsChildOf(skip) && h.collider.GetComponentInParent<Interactable>() == null && !(h.collider is MeshCollider m && walls.Contains(m)))
                .OrderBy(h => h.distance).ToList();
            return hits.Count > 0 ? hits[0].point.y : 0f;
        }

        /// <summary>Mesh colliders, for the duration of the pass, on every big renderer (walls, roofs, chimneys) at a building.</summary>
        private static List<MeshCollider> AddWallColliders(List<Bounds> buildings, Transform skip)
        {
            var added = new List<MeshCollider>();
            var seen = new HashSet<MeshRenderer>();
            foreach (var bounds in buildings)
            {
                foreach (var renderer in RenderersNear(bounds).OfType<MeshRenderer>())
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (!seen.Add(renderer) || renderer.transform.IsChildOf(skip) || filter == null || filter.sharedMesh == null)
                    {
                        continue;
                    }

                    var collider = renderer.gameObject.AddComponent<MeshCollider>();
                    collider.sharedMesh = filter.sharedMesh;
                    added.Add(collider);
                }
            }

            return added;
        }

        private static bool Cast(Vector3 from, Vector3 direction, float distance, List<MeshCollider> walls, out RaycastHit best)
        {
            best = default;
            var found = false;
            var ray = new Ray(from, direction);
            foreach (var wall in walls)
            {
                if (wall.Raycast(ray, out var hit, distance) && (!found || hit.distance < best.distance))
                {
                    best = hit;
                    found = true;
                }
            }

            return found;
        }

        private static bool PlaceStroke(Transform root, Stroke stroke, List<MeshCollider> walls, Transform skip)
        {
            var foot = stroke.Foot;
            var ground = Ground(foot + (stroke.Normal * 0.4f), skip, walls);
            var middleY = ground + stroke.Bottom + (stroke.Height / 2f);
            // From 2.5 m outside the box's face, straight in: the first wall met is the one the camera sees.
            if (!Cast(new Vector3(foot.x, middleY, foot.z) + (stroke.Normal * 2.5f), -stroke.Normal, 5f, walls, out var hit)
                || Vector3.Dot(hit.normal, stroke.Normal) < 0.5f)
            {
                return false;
            }

            var quad = DressingPlacer.WallQuad(root, stroke.Kind, hit.point + (hit.normal * 0.015f), hit.normal, new Vector2(stroke.Width, stroke.Height));
            quad.name = "Wear " + stroke.Kind;
            return true;
        }

        /// <summary>Soot over each outside door and down each chimney stack; mourning cloth over the bereaved doors.</summary>
        private static string DoorsAndChimneys(Transform root, List<MeshCollider> walls, Transform skip, StringBuilder report)
        {
            var soot = 0;
            var cloths = 0;
            var cloth = AssetDatabase.LoadAssetAtPath<GameObject>(DressingPlacer.ModelPath("b2-props/mourning_cloth"));
            var doors = Object.FindObjectsByType<Transform>(FindObjectsSortMode.InstanceID)
                .Where(t => t.name.StartsWith("Door ") && t.parent != null && (t.parent.name == "Home Doors" || t.parent.name.StartsWith("Interior Doors")) && Mathf.Abs(t.position.x) < 150f)
                .ToList();
            foreach (var door in doors)
            {
                var ground = Ground(door.position, skip, walls);
                if (!NearestWall(new Vector3(door.position.x, ground + 1.2f, door.position.z), walls, out var hit))
                {
                    continue;
                }

                var normal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
                var seen = Vector3.Dot(normal, TowardCamera) > 0.15f;
                if (seen && Cast(new Vector3(hit.point.x, ground + 2.9f, hit.point.z) + (normal * 1.5f), -normal, 3f, walls, out var above))
                {
                    var quad = DressingPlacer.WallQuad(root, "streak", above.point + (above.normal * 0.015f) + (Vector3.down * 0.15f), above.normal, new Vector2(1.2f, 1.4f));
                    quad.name = "Wear soot over " + door.name.Substring(5);
                    soot++;
                }

                if (cloth != null && BereavedDoors.Contains(door.name))
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(cloth, root);
                    // It hangs from the lintel, so its foot is well off the ground: "hanging" in its name (and its parts'
                    // names) is how the grounding check (GroundingCheck.Hanging) knows not to call it floating.
                    go.name = HangingName(door.name.Substring(5));
                    foreach (var part in go.GetComponentsInChildren<Renderer>(true).Where(r => r.gameObject != go))
                    {
                        part.gameObject.name += " (hanging)";
                    }

                    // Its pivot is the top of the lintel's middle, the cloth hanging in front (+z) of it.
                    go.transform.SetPositionAndRotation(new Vector3(hit.point.x, ground + 2.2f, hit.point.z) + (normal * 0.02f),
                        Quaternion.LookRotation(normal, Vector3.up) * cloth.transform.localRotation);
                    go.isStatic = true;
                    cloths++;
                }
            }

            foreach (var smoke in Object.FindObjectsByType<Transform>(FindObjectsSortMode.InstanceID).Where(t => t.name.StartsWith("Chimney Smoke")))
            {
                // The stack's side the camera sees, a little below the smoke's point.
                var from = smoke.position + (TowardCamera * 2.5f) + (Vector3.down * 0.7f);
                if (Cast(from, -TowardCamera, 4f, walls, out var hit) && Vector3.Dot(hit.normal, TowardCamera) > 0f)
                {
                    var quad = DressingPlacer.WallQuad(root, "streak", hit.point + (hit.normal * 0.015f) + (Vector3.down * 0.45f), hit.normal, new Vector2(0.6f, 1.0f));
                    quad.name = "Wear soot on " + smoke.name;
                    soot++;
                }
            }

            if (cloth == null)
            {
                report.AppendLine("  building wear: no b2-props/mourning_cloth model on this computer (copy r3's MQ-9 and run the Blender 2 import)");
            }

            return $"{soot} soot marks, {cloths} mourning cloths";
        }

        private static bool NearestWall(Vector3 at, List<MeshCollider> walls, out RaycastHit best)
        {
            best = default;
            var found = false;
            for (var a = 0; a < 360; a += 20)
            {
                var direction = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                if (Cast(at, direction, 3f, walls, out var hit) && Mathf.Abs(hit.normal.y) < 0.3f && (!found || hit.distance < best.distance))
                {
                    best = hit;
                    found = true;
                }
            }

            return found;
        }
    }
}
