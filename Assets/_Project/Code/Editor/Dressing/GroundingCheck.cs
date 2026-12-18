using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Unity.Combat;
using Crpg.Unity.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Crpg.Editor.Dressing
{
    /// <summary>
    /// DD-7: finds props that float above the ground or sink into it. A prop floats when nothing (ground, a collider, or
    /// another prop it's stacked on) is within a few centimetres under most of its footprint; it is buried when the
    /// ground under it rises past half its height. Hanging things (lamps, signs, banners) and characters are skipped.
    /// Writes Logs/grounding.txt; set dressing and world objects must come out clean.
    /// </summary>
    public static class GroundingCheck
    {
        public static readonly string[] StoryScenes =
        {
            "Opening_Deepdelve", "Silverdell", "Chapel_StWendel", "Road_BurntMill", "Mine_UpperWorkings", "Mine_DeepWorks", "Mine_Breach",
        };

        /// <summary>Roots whose props must all be grounded (the rest of a scene is reported only).</summary>
        public static readonly string[] StrictRoots = { DressingPlacer.RootName, WorldObjects.WorldObjectPlacer.RootName };

        private static readonly string[] Hanging =
        {
            "hang", "lamp", "lantern", "light", "sign", "banner", "flag", "roof", "beam", "window", "door", "shutter", "chimney", "ceiling",
            "washing", "laundry", "herbs", "rope", "chain", "torch", "web", "candle", "wall", "frame", "shelf", "rail", "fx", "smoke", "fire",
        };

        public const float Gap = 0.06f;

        [MenuItem("Crpg/World/Check Grounding (all story scenes)")]
        public static void CheckAll()
        {
            var report = new StringBuilder();
            var strict = 0;
            foreach (var name in StoryScenes)
            {
                var path = AssetDatabase.FindAssets("t:Scene " + name).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == name);
                if (path == null)
                {
                    continue;
                }

                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var found = Check();
                strict += found.Count(f => f.strict);
                report.AppendLine($"{name}: {found.Count(f => f.strict)} in set dressing or world objects, {found.Count(f => !f.strict)} elsewhere");
                foreach (var f in found)
                {
                    report.AppendLine($"  {(f.strict ? "!!" : "  ")} {f.what}");
                }
            }

            report.Insert(0, $"Grounding check: {strict} problems in set dressing and world objects\n");
            File.WriteAllText(System.IO.Path.Combine("Logs", "grounding.txt"), report.ToString());
        }

        public static void CheckFromCommandLine()
        {
            CheckAll();
            var first = File.ReadAllLines(System.IO.Path.Combine("Logs", "grounding.txt"))[0];
            EditorApplication.Exit(first.Contains(" 0 problems") ? 0 : 3);
        }

        /// <summary>Floating or buried props in the open scene: (description, in a strict root).</summary>
        public static List<(string what, bool strict)> Check()
        {
            Physics.SyncTransforms();
            var props = Props().ToList();
            var all = props.Select(p => p.bounds).ToList();
            var found = new List<(string, bool)>();
            foreach (var (go, bounds, strict) in props)
            {
                var problem = Problem(go, bounds, all);
                if (problem != null)
                {
                    found.Add(($"{NameOf(go.transform)}: {problem} at {bounds.center.x:0.0},{bounds.min.y:0.00},{bounds.center.z:0.0}", strict));
                }
            }

            return found;
        }

        private static IEnumerable<(GameObject go, Bounds bounds, bool strict)> Props()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                var strict = StrictRoots.Contains(root.name);
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    var go = Top(renderer.transform, root.transform);
                    if (go == null || !renderer.enabled)
                    {
                        continue;
                    }

                    var bounds = renderer.bounds;
                    var name = NameOf(renderer.transform).ToLowerInvariant();
                    if (name.Contains("wear ") || bounds.size.y < 0.02f || Mathf.Max(bounds.size.x, bounds.size.z) > 4f || bounds.size.y > 4f
                        || (!strict && Hanging.Any(name.Contains)) || name.Contains("/washing_"))
                    {
                        continue;
                    }

                    if (strict && Hanging.Any(h => go.name.ToLowerInvariant().Contains(h)) && go.name.ToLowerInvariant().Contains("hang"))
                    {
                        continue;
                    }

                    yield return (renderer.gameObject, bounds, strict);
                }
            }
        }

        /// <summary>The prop a renderer belongs to, or null for characters and their gear.</summary>
        private static GameObject Top(Transform t, Transform root)
        {
            if (t.GetComponentInParent<Animator>() != null || t.GetComponentInParent<CombatantView>() != null || t.GetComponentInParent<RoutineWalker>() != null
                || t.GetComponentInParent<TownsfolkRound>() != null)
            {
                return null;
            }

            return t.gameObject;
        }

        private static string Problem(GameObject go, Bounds b, List<Bounds> all)
        {
            var inset = new Vector3(b.extents.x * 0.5f, 0f, b.extents.z * 0.5f);
            var points = new[]
            {
                b.center, b.center + new Vector3(inset.x, 0f, inset.z), b.center + new Vector3(-inset.x, 0f, inset.z),
                b.center + new Vector3(inset.x, 0f, -inset.z), b.center + new Vector3(-inset.x, 0f, -inset.z),
            };
            var supported = 0;
            var groundAtCentre = float.NegativeInfinity;
            foreach (var p in points)
            {
                var below = Below(go, new Vector3(p.x, b.min.y, p.z), all, b, out var groundY);
                if (p == b.center)
                {
                    groundAtCentre = groundY;
                }

                if (below <= Gap)
                {
                    supported++;
                }
            }

            if (supported == 0)
            {
                return "floats";
            }

            if (groundAtCentre > b.min.y + (b.size.y * 0.6f))
            {
                return "buried";
            }

            return null;
        }

        /// <summary>How far below <paramref name="foot"/> the nearest support is (a collider surface or another prop's top).</summary>
        private static float Below(GameObject self, Vector3 foot, List<Bounds> all, Bounds mine, out float groundY)
        {
            var best = float.PositiveInfinity;
            groundY = float.NegativeInfinity;
            foreach (var hit in Physics.RaycastAll(foot + (Vector3.up * 2f), Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(self.transform) || hit.collider.GetComponentInParent<Interactable>() != null)
                {
                    continue;
                }

                groundY = Mathf.Max(groundY, hit.point.y);
                // FF-17: a post or stone set into the ground (the ground above its foot, but below most of it) stands.
                if (hit.point.y > foot.y + Gap && hit.point.y < foot.y + (mine.size.y * 0.6f))
                {
                    best = 0f;
                }

                if (hit.point.y <= foot.y + Gap)
                {
                    best = Mathf.Min(best, foot.y - hit.point.y);
                }
            }

            foreach (var other in all)
            {
                if (other == mine)
                {
                    continue;
                }

                var top = other.max.y;
                if (foot.x >= other.min.x && foot.x <= other.max.x && foot.z >= other.min.z && foot.z <= other.max.z && top <= foot.y + Gap)
                {
                    best = Mathf.Min(best, Mathf.Max(0f, foot.y - top));
                }
            }

            return best;
        }

        /// <summary>FF-17: roots of the newer areas whose floating props the fixer may settle.</summary>
        // Not the FF-14 rooms: their small things stand on tables the check can't see (no collider), and would drop to the floor.
        public static readonly string[] FixRoots = { "Valley", "Combat Props (FF-16)" };

        /// <summary>Only small gaps are settled; a bigger one is usually a thing on a support the check can't see.</summary>
        public const float MaxSettle = 0.3f;

        [MenuItem("Crpg/World/Settle Floating Props (new areas)")]
        public static void FixAll()
        {
            var report = new StringBuilder();
            foreach (var name in StoryScenes)
            {
                var path = AssetDatabase.FindAssets("t:Scene " + name).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == name);
                if (path == null)
                {
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var moved = Settle(report);
                if (moved > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }

                report.Insert(0, $"{name}: {moved} settled\n");
            }

            File.WriteAllText(System.IO.Path.Combine("Logs", "grounding-fixed.txt"), report.ToString());
        }

        public static void FixFromCommandLine()
        {
            try
            {
                FixAll();
                CheckAll();
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Drops each floating prop under the fix roots onto what is under it (a table top, a step, the ground).</summary>
        private static int Settle(StringBuilder report)
        {
            Physics.SyncTransforms();
            var props = Props().ToList();
            var all = props.Select(p => p.bounds).ToList();
            var moved = new HashSet<Transform>();
            foreach (var (go, bounds, _) in props)
            {
                var path = NameOf(go.transform);
                if (!FixRoots.Any(r => path.StartsWith(r + "/") || path.Contains("/" + r + "/")) || Problem(go, bounds, all) != "floats")
                {
                    continue;
                }

                var mover = go.GetComponentInParent<LODGroup>()?.transform ?? (go.transform.parent != null && go.transform.parent.name == "Model" ? go.transform.parent.parent : go.transform);
                if (mover == null || moved.Contains(mover))
                {
                    continue;
                }

                var support = Support(go, bounds, all);
                if (float.IsNegativeInfinity(support) || bounds.min.y - support > MaxSettle)
                {
                    continue;
                }

                var drop = support - bounds.min.y - 0.01f;
                mover.position += Vector3.up * drop;
                moved.Add(mover);
                report.AppendLine($"  {path}: {drop:+0.00;-0.00} m");
                Physics.SyncTransforms();
            }

            return moved.Count;
        }

        /// <summary>The highest support under the middle of a prop's footprint, below its foot.</summary>
        private static float Support(GameObject self, Bounds b, List<Bounds> all)
        {
            var best = float.NegativeInfinity;
            foreach (var hit in Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 0.05f, b.center.z), Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.transform.IsChildOf(self.transform) && hit.collider.GetComponentInParent<Interactable>() == null)
                {
                    best = Mathf.Max(best, hit.point.y);
                }
            }

            foreach (var other in all.Where(o => o != b && b.center.x >= o.min.x && b.center.x <= o.max.x && b.center.z >= o.min.z && b.center.z <= o.max.z && o.max.y <= b.min.y + 0.05f))
            {
                best = Mathf.Max(best, other.max.y);
            }

            return best;
        }

        private static string NameOf(Transform t) => t.parent == null ? t.name : NameOf(t.parent) + "/" + t.name;
    }
}
