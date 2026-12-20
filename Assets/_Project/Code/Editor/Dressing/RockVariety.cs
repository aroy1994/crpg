using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Unity.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Crpg.Editor.Dressing
{
    /// <summary>
    /// QB-4 (Batch 16): QB-0 found the mines lined with the same rounded lump over and over (GreyboxBuilder.WallsAround
    /// puts one of three rock_wall chunks on every 2 m wall cell, all stretched alike). This pass gives each cell its own
    /// rock: about one in four becomes another shape (slate ridges, granite, a cliff face, the Nature set's broken
    /// rocks), and every one is turned, leaned a few degrees, stretched differently across and up, sometimes mirrored,
    /// and given one of four stone tints (cold grey, warm ochre, dark wet, as made). The cell's own box (the collider
    /// that blocks walking) is never touched: only the "(art)" piece beside it.
    /// Rerunning gives the same result: each cell's rock is worked out from the box alone and rebuilt from scratch, and
    /// its foot goes on the floor under its box.
    /// </summary>
    public static class RockVariety
    {
        /// <summary>Other rock shapes a cell may take: (kit or bot piece, how much of the cell it should fill across).</summary>
        public static readonly (string piece, float fill)[] Swaps =
        {
            ("rock-slate-ridge-01", 1.15f), ("rock-slate-ridge-02", 1.1f), ("rock-granite-01", 1.05f), ("rock-granite-02", 1.05f),
            ("cliff-outcrop-01", 1.2f), ("cliff-outcrop-02", 1.2f), ("rock_a", 1.0f), ("rock_b", 1.0f), ("rock_c", 1.0f),
        };

        /// <summary>Stone tints: as made, cold grey, warm ochre (iron in the rock), dark and wet.</summary>
        public static readonly Color[] Tints = { Color.white, new Color(0.86f, 0.9f, 0.96f), new Color(1.06f, 0.96f, 0.84f), new Color(0.72f, 0.72f, 0.74f) };

        /// <summary>What one wall cell's rock looks like. Pure: worked out from the cell's middle alone.</summary>
        public readonly struct Look
        {
            public Look(int swap, float yaw, float tiltX, float tiltZ, Vector2 across, float up, bool mirror, int tint)
            {
                Swap = swap;
                Yaw = yaw;
                TiltX = tiltX;
                TiltZ = tiltZ;
                Across = across;
                Up = up;
                Mirror = mirror;
                Tint = tint;
            }

            /// <summary>-1 keeps the cell's own rock_wall piece; otherwise an index into <see cref="Swaps"/>.</summary>
            public int Swap { get; }

            public float Yaw { get; }

            public float TiltX { get; }

            public float TiltZ { get; }

            /// <summary>Stretch across (x, z), as a share of the cell.</summary>
            public Vector2 Across { get; }

            /// <summary>Stretch up, as a share of the wall's height.</summary>
            public float Up { get; }

            public bool Mirror { get; }

            public int Tint { get; }
        }

        public static Look LookFor(Vector2 cell)
        {
            var random = new System.Random(unchecked((Mathf.RoundToInt(cell.x * 2f) * 73856093) ^ (Mathf.RoundToInt(cell.y * 2f) * 83492791)));
            float Next(float a, float b) => a + ((float)random.NextDouble() * (b - a));
            var swap = random.NextDouble() < 0.27 ? random.Next(Swaps.Length) : -1;
            return new Look(swap, Next(0f, 360f), Next(-7f, 7f), Next(-7f, 7f), new Vector2(Next(0.72f, 1.08f), Next(0.72f, 1.08f)), Next(0.82f, 1.18f), random.NextDouble() < 0.5, random.Next(Tints.Length));
        }

        public static void Apply(Scene scene, StringBuilder report)
        {
            var hosts = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .Where(t => t.name.StartsWith("Rock ") && !t.name.EndsWith(")") && t.parent != null && t.parent.name == "Walls")
                .ToList();
            var varied = 0;
            var swapped = 0;
            foreach (var host in hosts)
            {
                var art = host.parent.Find(host.name + " (art)");
                if (art == null)
                {
                    continue;
                }

                var source = PrefabUtility.GetCorrespondingObjectFromSource(art.gameObject);
                var model = source != null ? source.name : "";
                if (!model.StartsWith("rock_wall"))
                {
                    continue; // Elder masonry in the Breach is laid true on purpose.
                }

                var look = LookFor(new Vector2(host.position.x, host.position.z));
                // The floor under the cell: the bottom of its box (the ground shaping moves the box and its art alike).
                var baseY = host.position.y - (host.lossyScale.y / 2f);
                var height = host.localScale.y;
                var cell = Mathf.Max(host.localScale.x, host.localScale.z);
                var prefab = source;
                var fill = 0.8f;
                if (look.Swap >= 0)
                {
                    var other = Find(Swaps[look.Swap].piece);
                    if (other != null)
                    {
                        prefab = other;
                        fill = 0.8f * Swaps[look.Swap].fill;
                        swapped++;
                    }
                }

                var fades = art.GetComponent<Fadeable>() != null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, host.parent);
                go.name = host.name + " (art)";
                go.transform.SetSiblingIndex(art.GetSiblingIndex());
                Object.DestroyImmediate(art.gameObject);
                foreach (var collider in go.GetComponentsInChildren<Collider>())
                {
                    Object.DestroyImmediate(collider);
                }

                // Fit the piece to the cell from its own size as made, then vary it.
                var rest = prefab.transform.localRotation;
                go.transform.SetPositionAndRotation(new Vector3(host.position.x, baseY, host.position.z), Quaternion.Euler(look.TiltX, look.Yaw, look.TiltZ) * rest);
                go.transform.localScale = prefab.transform.localScale;
                var size = Size(go);
                var across = cell * fill;
                var sx = (across / Mathf.Max(0.1f, size.x)) * look.Across.x;
                var sz = (across / Mathf.Max(0.1f, size.z)) * look.Across.y;
                var sy = ((height + 0.6f) / Mathf.Max(0.1f, size.y)) * look.Up;
                var s = prefab.transform.localScale;
                go.transform.localScale = new Vector3(s.x * sx * (look.Mirror ? -1f : 1f), s.y * sy, s.z * sz);
                // Its foot on the floor (a tilted piece's lowest corner, not its pivot), sunk a little so no gap shows.
                var min = Bounds(go).min.y;
                go.transform.position += Vector3.up * (baseY - min - 0.15f);
                if (look.Tint > 0)
                {
                    TintRock(go, look.Tint);
                }

                // The rock still fades when it hides someone, as the piece it replaces did.
                if (fades && go.GetComponent<Fadeable>() == null)
                {
                    go.AddComponent<Fadeable>();
                }

                go.isStatic = true;
                varied++;
            }

            report.AppendLine($"  rock variety: {varied} wall rocks varied, {swapped} swapped for other shapes");
        }

        private static GameObject Find(string piece)
        {
            if (KitLibrary.Has(piece))
            {
                return KitLibrary.Find(piece);
            }

            var fbx = Directory.Exists(KitLibrary.GeneratedFolder + "/Bot/World")
                ? Directory.GetFiles(KitLibrary.GeneratedFolder + "/Bot/World", piece + ".fbx", SearchOption.AllDirectories).FirstOrDefault()
                : null;
            return fbx == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(fbx.Replace('\\', '/'));
        }

        /// <summary>The piece's size in its own axes (before this pass's turn), from its renderers.</summary>
        private static Vector3 Size(GameObject go)
        {
            var keep = go.transform.rotation;
            go.transform.rotation = Quaternion.identity * (PrefabUtility.GetCorrespondingObjectFromSource(go)?.transform.localRotation ?? Quaternion.identity);
            var size = Bounds(go).size;
            go.transform.rotation = keep;
            return size;
        }

        private static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            var bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in renderers.Skip(1))
            {
                bounds.Encapsulate(r.bounds);
            }

            return bounds;
        }

        private static readonly Dictionary<string, Material> Made = new Dictionary<string, Material>();

        private static void TintRock(GameObject go, int tint)
        {
            foreach (var renderer in go.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m == null ? null : Tinted(m, tint)).ToArray();
            }
        }

        private static Material Tinted(Material source, int tint)
        {
            var folder = DressingPlacer.Folder + "/Tints";
            Directory.CreateDirectory(folder);
            var path = $"{folder}/{source.name}_rock{tint}.mat";
            if (Made.TryGetValue(path, out var made) && made != null)
            {
                return made;
            }

            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null)
            {
                existing = new Material(source) { name = source.name + "_rock" + tint };
                foreach (var name in new[] { "_BaseColor", "_Color" })
                {
                    if (existing.HasProperty(name))
                    {
                        existing.SetColor(name, source.GetColor(name) * Tints[tint]);
                    }
                }

                AssetDatabase.CreateAsset(existing, path);
            }

            Made[path] = existing;
            return existing;
        }
    }
}
