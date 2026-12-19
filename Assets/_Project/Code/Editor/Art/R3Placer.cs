using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Unity.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// FF-18: puts the r3 pieces where Silverdell had stand-ins, keeping where each stood (Tools/Blender/r3/SUMMARY.md):
    ///  - the lychgate (two gate posts and a roof ridge before), its lamp moved to the lamp's panes;
    ///  - the street lamps (lantern-post-standing) as the r3 lantern post, the light in its lantern;
    ///  - the Old Dell field gate: MQ-12's wicket and its posts against the manor wall, the yard's picket fence
    ///    shortened to make room (<see cref="OldDellWicket"/>; the greybox rebuild does the same); any other old
    ///    bot field gate as the hinged five-bar gate (its origin is the hinge, which GateTouch uses);
    ///  - the open shutters beside each closed pair (TouchDirector shows one or the other);
    ///  - the job board and the memorial's painted board (boxes before).
    /// The lamps get a <see cref="LampGlass"/>, so their panes go dark with the light. The greybox builders use the same
    /// pieces (GreyboxBuilder.DellValley Graveyard, GreyboxBuilder.Activities), so a rebuild agrees. Safe to run again:
    /// what is already swapped is left alone. Report: Logs/r3-placed.txt.
    /// Batch mode: -executeMethod Crpg.Editor.R3Placer.PlaceFromCommandLine
    /// </summary>
    public static class R3Placer
    {
        public const string Scene = "Assets/_Project/Scenes/Silverdell.unity";

        /// <summary>Where a lamp's light hangs in each piece (its panes), in the piece's own space.</summary>
        public static readonly Vector3 LanternPanes = new Vector3(0f, 2.3f, 0f);
        public static readonly Vector3 LychgatePanes = new Vector3(1.25f, 1.7f, -1.25f);

        /// <summary>A street lamp's light: TouchDirector.IsStreetLamp knows it by the " Light" at the end.</summary>
        public const string StreetLampLight = "Street Lamp Light";

        [MenuItem("CRPG/Art/Place r3 Pieces in Silverdell")]
        public static void Place()
        {
            var report = new StringBuilder();
            report.AppendLine($"FF-18 r3 placed {DateTime.Now:yyyy-MM-dd HH:mm}");
            var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            Lychgate(all, report);
            StreetLamps(all, report);
            FieldGate(all, report);
            Shutters(all, report);
            JobBoard(all, report);
            Memorial(all, report);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine("Logs", "r3-placed.txt"), report.ToString());
            Debug.Log(report.ToString());
        }

        public static void PlaceFromCommandLine()
        {
            try
            {
                Place();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static void Lychgate(List<Transform> all, StringBuilder report)
        {
            var posts = all.Where(t => t != null && t.name == "Lychgate Post").ToList();
            var roof = all.FirstOrDefault(t => t != null && t.name == "Lychgate Roof");
            if (posts.Count != 2)
            {
                report.AppendLine(all.Any(t => t != null && t.name == "lychgate") ? "lychgate: already in" : $"!! lychgate: {posts.Count} posts found");
                return;
            }

            var parent = posts[0].parent;
            var centre = (posts[0].position + posts[1].position) * 0.5f;
            // The posts stand across the gap in the wall; the path runs through, square to the line between them.
            var across = posts[1].position - posts[0].position;
            var yaw = Mathf.Atan2(across.x, across.z) * Mathf.Rad2Deg + 90f;
            var gate = Put("lychgate", parent, new Vector3(centre.x, Mathf.Min(posts[0].position.y, posts[1].position.y), centre.z), yaw);
            foreach (var old in posts.Select(p => p.gameObject).Append(roof != null ? roof.gameObject : null).Where(g => g != null))
            {
                Object.DestroyImmediate(old);
            }

            var lamp = all.Where(t => t != null).Select(t => t.GetComponent<Light>()).FirstOrDefault(l => l != null && l.name == "St. Corvin's Lamp");
            if (lamp != null)
            {
                lamp.transform.position = gate.transform.TransformPoint(LychgatePanes);
            }

            Glass(gate, lamp, "lychgate", report);
            report.AppendLine($"lychgate at {centre.x:0.0},{centre.z:0.0} yaw {yaw:0} (posts {across.magnitude:0.00} m apart; the piece's 2.5){(lamp == null ? ", !! no lamp" : string.Empty)}");
        }

        private static void StreetLamps(List<Transform> all, StringBuilder report)
        {
            var lights = all.Where(t => t != null).Select(t => t.GetComponent<Light>()).Where(TouchDirector.IsStreetLamp).ToList();
            var count = 0;
            foreach (var old in all.Where(t => t != null && t.name == "lantern-post-standing").ToList())
            {
                var at = old.position;
                var lamp = lights.Where(l => l != null).OrderBy(l => Flat(l.transform.position - at)).FirstOrDefault(l => Flat(l.transform.position - at) < 1.5f);
                var post = Put("lantern_post", old.parent, at, old.eulerAngles.y);
                Object.DestroyImmediate(old.gameObject);
                if (lamp != null)
                {
                    lamp.transform.position = post.transform.TransformPoint(LanternPanes);
                }

                Glass(post, lamp, "lantern_post", report);
                report.AppendLine($"street lamp at {at.x:0.0},{at.z:0.0}{(lamp == null ? ": no light of its own, its panes glow in the lamp-lit hours" : $": {lamp.name} moved into the lantern")}");
                count++;
            }

            report.AppendLine($"street lamps swapped: {count}");

            // The r3 post's prefab carries the old kit's lamp light, off to one side at 1.4 m: put it in the lantern and
            // name it as a street lamp, so the party can put it out (FF-6's LampTouch) and the panes follow it.
            foreach (var post in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name == "lantern_post").ToList())
            {
                var light = post.GetComponentsInChildren<Light>(true).FirstOrDefault();
                if (light == null)
                {
                    continue;
                }

                light.name = StreetLampLight;
                light.transform.position = post.TransformPoint(LanternPanes);
                foreach (var glass in post.GetComponents<LampGlass>())
                {
                    Object.DestroyImmediate(glass);
                }

                Glass(post.gameObject, light, "lantern_post", report);
            }
        }

        // ---- MQ-12: the Old Dell wicket ----

        /// <summary>The fence run the wicket opens (GreyboxBuilder.BlenderTown names it so).</summary>
        public const string OldDellYardFence = "BM Fence Old Dell north yard";

        /// <summary>
        /// The wicket's hinge axis: the hanging post (0.14 m, its inner face 0.03 m behind the axis) stands against the
        /// manor wall's east face (x = -35.7), so the pair reaches to x = -34.01. The yard fence starts at x = -35 with
        /// 2 m panels, so its first post goes and its first panel is cut to 1 m (x -34 to -33).
        /// </summary>
        public static readonly Vector3 OldDellWicketHinge = new Vector3(-35.53f, 0f, 13f);

        /// <summary>Where the wicket's two posts stand along its line (their middles), and their size (r3 SUMMARY.md).</summary>
        private static readonly float[] WicketPostMiddles = { -0.10f, 1.45f };
        private static readonly Vector3 WicketPostSize = new Vector3(0.14f, 1.3f, 0.14f);

        /// <summary>The old bot gate swapped out (it stood across the wall's end at x -36.7 to -35.3).</summary>
        private static readonly Vector3 OldDellBotGate = new Vector3(-36f, 0f, 13f);

        /// <summary>True when the wicket's two pieces are imported (they're laptop-only).</summary>
        public static bool HasWicket => KitLibrary.Has(GateTouch.WicketName) && KitLibrary.Has(GateTouch.WicketPostsName);

        /// <summary>
        /// MQ-12: puts the wicket and its posts in the Old Dell yard fence's west end, takes out the old gate there, and
        /// trims the fence (its first post goes, its first panel is halved and moved up to the shutting post). Safe to
        /// run again: a fence that already has the wicket is left alone. Returns the leaf, or null.
        /// </summary>
        public static GameObject OldDellWicket(Transform fence, Transform scene, StringBuilder report)
        {
            if (fence == null || !HasWicket)
            {
                report?.AppendLine(fence == null ? "!! wicket: no Old Dell yard fence" : "!! wicket: field_gate_wicket not imported (CRPG > Art > Import r3 Pieces)");
                return null;
            }

            if (fence.parent != null && fence.parent.Find(GateTouch.WicketName) != null)
            {
                report?.AppendLine("wicket: already in");
                return null;
            }

            foreach (var old in scene.GetComponentsInChildren<Transform>(true)
                .Where(t => (t.name == "wood-fence-gate" || t.name == GateTouch.HingedName) && Flat(t.position - OldDellBotGate) < 2f).ToList())
            {
                Object.DestroyImmediate(old.gameObject);
            }

            // The fence runs along its own x from -3 (world -35) in 2 m panels: lose the first post, halve the first panel.
            var start = fence.InverseTransformPoint(new Vector3(-35f, 0f, 13f)).x;
            foreach (Transform piece in fence.Cast<Transform>().ToList())
            {
                var x = piece.localPosition.x;
                if (piece.name.EndsWith("fence_post") && Mathf.Abs(x - start) < 0.2f)
                {
                    Object.DestroyImmediate(piece.gameObject);
                }
                else if (piece.name.EndsWith("panel") && Mathf.Abs(x - (start + 1f)) < 0.2f)
                {
                    piece.localPosition = new Vector3(start + 1.5f, piece.localPosition.y, piece.localPosition.z);
                    piece.localScale = Vector3.Scale(piece.localScale, new Vector3(0.5f, 1f, 1f));
                }
            }

            if (fence.GetComponent<BoxCollider>() is BoxCollider box)
            {
                var end = box.center.x + (box.size.x / 2f);
                var from = start + 1f;
                box.center = new Vector3((from + end) / 2f, box.center.y, box.center.z);
                box.size = new Vector3(end - from, box.size.y, box.size.z);
            }

            var parent = fence.parent;
            var yaw = fence.eulerAngles.y;
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var posts = Put(GateTouch.WicketPostsName, parent, OldDellWicketHinge, yaw);
            posts.name = GateTouch.WicketPostsName;
            foreach (var middle in WicketPostMiddles)
            {
                var block = new GameObject("Wicket Post Collider").transform;
                block.SetParent(posts.transform, false);
                block.SetPositionAndRotation(OldDellWicketHinge + (turn * new Vector3(middle, WicketPostSize.y / 2f, 0f)), turn);
                block.gameObject.AddComponent<BoxCollider>().size = new Vector3(WicketPostSize.x / Mathf.Abs(posts.transform.lossyScale.x), WicketPostSize.y / Mathf.Abs(posts.transform.lossyScale.y), WicketPostSize.z / Mathf.Abs(posts.transform.lossyScale.z));
                block.gameObject.isStatic = true;
            }

            // The leaf swings, so it isn't static (static batching would freeze it); it blocks the way while shut.
            var leaf = Put(GateTouch.WicketName, parent, OldDellWicketHinge, yaw);
            leaf.name = GateTouch.WicketName;
            leaf.isStatic = false;
            var bounds = Bounds(leaf);
            var collider = leaf.AddComponent<BoxCollider>();
            collider.center = leaf.transform.InverseTransformPoint(bounds.center);
            var size = leaf.transform.InverseTransformVector(bounds.size);
            collider.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            report?.AppendLine($"wicket at {OldDellWicketHinge.x:0.00},{OldDellWicketHinge.z:0.00} (leaf {bounds.size.x:0.00} x {bounds.size.z:0.00}); yard fence's first post out, first panel halved");
            return leaf;
        }

        private static void FieldGate(List<Transform> all, StringBuilder report)
        {
            var yard = all.FirstOrDefault(t => t != null && t.name == OldDellYardFence);
            if (yard != null && HasWicket)
            {
                OldDellWicket(yard, yard.root, report);
                all.RemoveAll(t => t == null);
            }

            foreach (var old in all.Where(t => t != null && t.name == "wood-fence-gate").ToList())
            {
                var bounds = Bounds(old.gameObject);
                var alongX = bounds.size.x >= bounds.size.z;
                var length = alongX ? bounds.size.x : bounds.size.z;
                // Hang it from the same end GateTouch used for the old gate (the low end), running the same way.
                var hinge = alongX ? new Vector3(bounds.min.x, old.position.y, bounds.center.z) : new Vector3(bounds.center.x, old.position.y, bounds.min.z);
                var gate = Put(GateTouch.HingedName, old.parent, hinge, alongX ? 0f : -90f);
                var r3Length = Bounds(gate).size.magnitude > 0f ? (alongX ? Bounds(gate).size.x : Bounds(gate).size.z) : 3f;
                var scale = Mathf.Clamp(length / Mathf.Max(0.1f, r3Length), 0.35f, 1.2f);
                gate.transform.localScale = new Vector3(scale, 1f, 1f);
                Object.DestroyImmediate(old.gameObject);
                report.AppendLine($"field gate at {hinge.x:0.0},{hinge.z:0.0}: {length:0.00} m gap, the r3 gate scaled {scale:0.00} along its length");
            }
        }

        private static void Shutters(List<Transform> all, StringBuilder report)
        {
            foreach (var closed in all.Where(t => t != null && t.name.EndsWith("house_shutters") && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)).ToList())
            {
                if (closed.parent != null && closed.parent.Cast<Transform>().Any(c => c.name == "house_shutters_open"))
                {
                    continue;
                }

                var open = Put("house_shutters_open", closed.parent, closed.position, 0f);
                open.name = "house_shutters_open";
                open.transform.rotation = closed.rotation;
                open.transform.localScale = closed.localScale;
                foreach (var renderer in open.GetComponentsInChildren<Renderer>())
                {
                    renderer.enabled = false; // TouchDirector shows it whenever it isn't raining
                }

                report.AppendLine($"open shutters beside {closed.name} at {closed.position.x:0.0},{closed.position.z:0.0}");
            }
        }

        private static void JobBoard(List<Transform> all, StringBuilder report)
        {
            foreach (var box in all.Where(t => t != null && t.name == "Job Board").ToList())
            {
                var holder = box.parent;
                foreach (var old in holder.Cast<Transform>().Where(c => c.name == "Job Board" || c.name == "Job Notices" || c.name == "Job Board Post").ToList())
                {
                    Object.DestroyImmediate(old.gameObject);
                }

                var board = Put("job_board", holder, holder.position, holder.eulerAngles.y);
                board.name = "Job Board";
                Refit(holder);
                report.AppendLine($"job board at {holder.position.x:0.0},{holder.position.z:0.0}");
            }
        }

        private static void Memorial(List<Transform> all, StringBuilder report)
        {
            foreach (var box in all.Where(t => t != null && t.name == "Memorial Board").ToList())
            {
                var stage = box.parent;
                var holder = stage.parent;
                var post = stage.Cast<Transform>().FirstOrDefault(c => c.name == "Memorial Board Post");
                var at = post != null ? post.position : box.position;
                foreach (var old in stage.Cast<Transform>().Where(c => c.name == "Memorial Board" || c.name == "Memorial Board Post").ToList())
                {
                    Object.DestroyImmediate(old.gameObject);
                }

                // Its stakes go in among the cairn's stones.
                var board = Put("memorial_board", stage, new Vector3(at.x, holder.position.y - 0.15f, at.z), holder.eulerAngles.y);
                board.name = "Memorial Board";
                report.AppendLine($"memorial board at {at.x:0.0},{at.z:0.0}");
            }
        }

        private static void Glass(GameObject piece, Light lamp, string name, StringBuilder report)
        {
            var renderer = piece.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.sharedMaterials.Length > 1);
            var lit = AssetDatabase.LoadAssetAtPath<Material>(R3Importer.GlassLit(name));
            var dark = AssetDatabase.LoadAssetAtPath<Material>(R3Importer.GlassDark(name));
            if (renderer == null || lit == null || dark == null)
            {
                report.AppendLine($"!! {name}: no glass slot or materials");
                return;
            }

            // The lychgate's panes came in as two slots: both go lit and dark together (LampGlass per slot).
            for (var slot = 1; slot < renderer.sharedMaterials.Length; slot++)
            {
                piece.AddComponent<LampGlass>().Set(lamp, renderer, slot, lit, dark);
            }
        }

        private static GameObject Put(string kit, Transform parent, Vector3 at, float yaw)
        {
            var prefab = KitLibrary.Find(kit);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f) * prefab.transform.localRotation);
            go.isStatic = true;
            return go;
        }

        /// <summary>The click box over an activity spot, fitted to what now stands there.</summary>
        private static void Refit(Transform holder)
        {
            var box = holder.GetComponent<BoxCollider>();
            if (box == null)
            {
                return;
            }

            var bounds = new Bounds(holder.position + new Vector3(0f, 0.8f, 0f), new Vector3(1.2f, 1.6f, 1.2f));
            foreach (var renderer in holder.GetComponentsInChildren<Renderer>())
            {
                bounds.Encapsulate(renderer.bounds);
            }

            box.center = holder.InverseTransformPoint(bounds.center);
            var size = Quaternion.Inverse(holder.rotation) * bounds.size;
            box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
        }

        private static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return new Bounds(go.transform.position, Vector3.zero);
            }

            var bounds = renderers[0].bounds;
            foreach (var r in renderers)
            {
                bounds.Encapsulate(r.bounds);
            }

            return bounds;
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
