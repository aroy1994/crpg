using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Game.Fx;
using Crpg.Unity.Combat;
using Crpg.Unity.Fx;
using Crpg.Unity.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-6 (effects): a pass over each story scene, run after the scenes, their lights and their dressing are built.
    /// It gives the scene its life director, puts the combat accents on the combat controller, puts every looping
    /// effect the builders made (chimney smoke, campfires, mine dust, leaves) under the budget, and adds the effects
    /// that read the finished scene: forge sparks and smoke over the forge, dust motes in the beams of the lamps and
    /// shafts that light the mine and the rooms, drips from the eaves, low mist drifting on the water (from the water's
    /// own mesh), leaves shaken from the broadleaf trees, and flicker on every fire and lamp light that lacks it.
    /// Built with the Particle System (no VFX Graph): see the QB-6 report.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        public const string EffectsRootName = "Effects (QB-6)";
        public const string EffectsReportPath = "Logs/effects-placed.txt";

        /// <summary>The story scenes the pass runs over.</summary>
        public static readonly string[] EffectScenes =
        {
            "Silverdell", "Opening_Deepdelve", "Chapel_StWendel", "Mine_UpperWorkings", "Mine_DeepWorks", "Mine_Breach", "Road_BurntMill",
        };

        /// <summary>At most this many mote beams, mist banks and leafy trees in one scene (the brightest, the spread-out).</summary>
        public const int MaxMoteBeams = 14;
        public const int MaxMistBanks = 30;
        public const int MaxLeafTrees = 36;

        private static readonly Color ForgeSpark = new Color(1f, 0.62f, 0.25f);
        private static readonly Color MistWhite = new Color(0.85f, 0.87f, 0.9f);
        private static FxLibrary _fxLibrary;

        /// <summary>Rebuild hook: runs the pass over every story scene, saving each, and writes Logs/effects-placed.txt.</summary>
        public static void PlaceEffectsAll()
        {
            var report = new StringBuilder();
            report.AppendLine($"QB-6 effects {DateTime.Now:yyyy-MM-dd HH:mm}");
            _fxLibrary = CombatFxBuilder.EnsureFxLibrary();
            foreach (var sceneName in EffectScenes)
            {
                var path = ScenePath(sceneName);
                if (!File.Exists(path))
                {
                    report.AppendLine($"!! no scene {sceneName}");
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                report.AppendLine($"{sceneName}: {PlaceEffects(sceneName)}");
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Directory.CreateDirectory("Logs");
            File.WriteAllText(EffectsReportPath, report.ToString());
            Debug.Log(report.ToString());
        }

        [MenuItem("CRPG/Art/Place Effects In Open Scene (QB-6)")]
        private static void PlaceEffectsInOpenScene() => Debug.Log(PlaceEffects(EditorSceneManager.GetActiveScene().name));

        /// <summary>The pass over the open scene. Idempotent: the old effects root goes first. Returns a one-line summary.</summary>
        public static string PlaceEffects(string sceneName)
        {
            _fxLibrary ??= AssetDatabase.LoadAssetAtPath<FxLibrary>(CombatFxBuilder.FxLibraryPath);
            foreach (var old in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t != null && t.parent == null && t.name == EffectsRootName).ToList())
            {
                Object.DestroyImmediate(old.gameObject);
            }

            Physics.SyncTransforms();
            var place = LifeEffects.PlaceFor(sceneName);
            var root = new GameObject(EffectsRootName);
            root.AddComponent<LifeFxDirector>();
            foreach (var combat in Object.FindObjectsByType<CombatController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (combat.GetComponent<CombatAccents>() == null)
                {
                    combat.gameObject.AddComponent<CombatAccents>();
                    EditorUtility.SetDirty(combat.gameObject);
                }
            }

            var budgeted = BudgetExisting(root);
            var forges = Forges(root);
            var motes = Motes(root, place);
            var drips = place == EffectPlace.Outdoors ? Eaves(root) : 0;
            var mist = place == EffectPlace.Outdoors ? WaterMist(root) : 0;
            var leaves = place == EffectPlace.Outdoors ? TreeLeaves(root) : 0;
            var flicker = Flicker();
            return $"{budgeted} existing emitters budgeted, {forges} forges, {motes} mote beams, {drips} eave drip lines, {mist} mist banks, {leaves} leafy trees, {flicker} lights given flicker";
        }

        // ---- The builders' own looping effects ----

        /// <summary>Every looping emitter already in the scene goes under the budget, gated by what it is.</summary>
        private static int BudgetExisting(GameObject root)
        {
            var count = 0;
            foreach (var system in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var main = system.main;
                if (!main.loop || !main.playOnAwake || system.GetComponent<AmbientFx>() != null || system.transform.IsChildOf(root.transform))
                {
                    continue;
                }

                // Children of a bigger effect (a campfire's flames, core and sparks) are budgeted with it as one.
                if (system.transform.parent != null && system.transform.parent.GetComponent<ParticleSystem>() != null)
                {
                    continue;
                }

                var name = system.name.ToLowerInvariant();
                var gate = name.Contains("chimney") ? AmbientGate.Hearth : name.Contains("lea") && name.Contains("ves") ? AmbientGate.Wind : AmbientGate.Always;
                var emission = system.emission;
                var rate = emission.rateOverTime.constantMax;
                var shape = system.shape;
                var reach = shape.enabled ? Mathf.Max(2f, Mathf.Max(shape.scale.x, shape.scale.z) * 0.5f, shape.radius * 2f) : 2f;
                if (name.Contains("smoke"))
                {
                    reach = Mathf.Max(reach, 5f); // a column rises well above its point
                }

                system.gameObject.AddComponent<AmbientFx>().Setup(gate, rate, main.maxParticles, reach);
                count++;
            }

            return count;
        }

        // ---- The forge ----

        /// <summary>Sparks thrown up while the smith works, a few embers always, and a thin smoke from the hearth.</summary>
        private static int Forges(GameObject root)
        {
            var count = 0;
            var seen = new List<Vector3>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var n = t.name.ToLowerInvariant();
                if (!(n.Contains("forge_hearth") || n.Contains("forge-hearth")) || t.IsChildOf(root.transform))
                {
                    continue;
                }

                var renderers = t.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0 || seen.Any(p => (p - t.position).sqrMagnitude < 4f))
                {
                    continue;
                }

                seen.Add(t.position);
                var bounds = renderers[0].bounds;
                foreach (var r in renderers)
                {
                    bounds.Encapsulate(r.bounds);
                }

                // The fire bed: on top of the hearth's lower block, a little in from its middle.
                var bed = new Vector3(bounds.center.x, bounds.min.y + (bounds.size.y * 0.45f), bounds.center.z);
                var group = new GameObject($"Forge {++count}");
                group.transform.SetParent(root.transform, false);
                group.transform.position = bed;

                var sparks = Loop(group, "Forge Sparks", bed, FxRecipe.Spark, ForgeSpark * 1.4f, 0.35f, 0.7f, 0.025f, 0.05f, 2.2f, 3.6f, 0.9f, 30f, 0.15f);
                sparks.gameObject.AddComponent<AmbientFx>().Setup(AmbientGate.ForgeWork, 14f, 60, 2f);
                var embers = Loop(group, "Forge Embers", bed + (Vector3.up * 0.1f), FxRecipe.Mote, ForgeSpark, 1.2f, 2.2f, 0.03f, 0.05f, 0.15f, 0.35f, -0.04f, 25f, 0.25f);
                embers.gameObject.AddComponent<AmbientFx>().Setup(AmbientGate.Always, 3f, 16, 2f);
                var smoke = Loop(group, "Forge Smoke", bed + (Vector3.up * 0.5f), FxRecipe.Smoke, new Color(0.32f, 0.3f, 0.29f, 0.28f), 4f, 6f, 0.5f, 0.9f, 0.3f, 0.5f, -0.02f, 10f, 0.2f);
                var forces = smoke.externalForces;
                forces.enabled = true;
                forces.multiplier = 0.5f;
                smoke.gameObject.AddComponent<AmbientFx>().Setup(AmbientGate.Always, 1.6f, 20, 5f);
            }

            return count;
        }

        // ---- Dust in light beams ----

        /// <summary>
        /// Dust motes hanging in the cone of each beam light (a spot) where the air is still: the mine, rooms, and any
        /// spot with a roof or rock over it. The brightest beams first, up to <see cref="MaxMoteBeams"/>.
        /// </summary>
        private static int Motes(GameObject root, EffectPlace place)
        {
            var beams = new List<Light>();
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var covered = place != EffectPlace.Outdoors || Physics.Raycast(light.transform.position + (Vector3.up * 0.2f), Vector3.up, 12f, ~0, QueryTriggerInteraction.Ignore);
                if (LifeEffects.MotesInBeam(covered ? EffectPlace.Indoors : EffectPlace.Outdoors, light.type == LightType.Spot, light.spotAngle, light.intensity))
                {
                    beams.Add(light);
                }
            }

            var count = 0;
            foreach (var light in beams.OrderByDescending(l => l.intensity * l.range).Take(MaxMoteBeams))
            {
                var length = Mathf.Min(light.range * 0.8f, 7f);
                var go = new GameObject($"Beam Motes {++count}");
                go.transform.SetParent(root.transform, false);
                go.transform.SetPositionAndRotation(light.transform.position, light.transform.rotation);
                var system = go.AddComponent<ParticleSystem>();
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = system.main;
                main.loop = true;
                main.playOnAwake = true;
                main.prewarm = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.03f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.035f);
                // Dust lit by the beam: the light's own colour, faint.
                var tint = Color.Lerp(light.color, new Color(1f, 0.92f, 0.8f), 0.4f);
                main.startColor = new Color(tint.r, tint.g, tint.b, 0.55f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 70;
                var emission = system.emission;
                emission.rateOverTime = 8f;
                var shape = system.shape;
                shape.shapeType = ParticleSystemShapeType.ConeVolume;
                shape.angle = Mathf.Clamp(light.spotAngle * 0.45f, 5f, 45f);
                shape.radius = 0.08f;
                shape.length = length;
                var noise = system.noise;
                noise.enabled = true;
                noise.strength = 0.06f;
                noise.frequency = 0.25f;
                noise.scrollSpeed = 0.05f;
                FadeInOut(system, 1f);
                Look(go, FxRecipe.Mote);
                go.AddComponent<AmbientFx>().Setup(AmbientGate.Motes, 8f, 70, length * 0.6f);
            }

            return count;
        }

        // ---- Eave drips ----

        /// <summary>
        /// Drips falling from the low edges of each kit roof (the pieces named "roof" under one building), along both
        /// long sides, while it rains and a while after. Buildings whose roof is part of one mesh are left dry.
        /// </summary>
        private static int Eaves(GameObject root)
        {
            var count = 0;
            // A roof piece is a renderer at or under something named "roof"; its building is that piece's parent.
            var groups = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(r => !(r is ParticleSystemRenderer) && !r.transform.IsChildOf(root.transform))
                .Select(r => (Renderer: r, Roof: RoofOf(r.transform)))
                .Where(p => p.Roof != null && p.Roof.parent != null)
                .GroupBy(p => p.Roof.parent, p => p.Renderer);
            foreach (var group in groups)
            {
                var frame = group.Key;
                var min = Vector3.positiveInfinity;
                var max = Vector3.negativeInfinity;
                foreach (var renderer in group)
                {
                    var b = renderer.bounds;
                    for (var i = 0; i < 8; i++)
                    {
                        var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                        var local = frame.InverseTransformPoint(corner);
                        min = Vector3.Min(min, local);
                        max = Vector3.Max(max, local);
                    }
                }

                var size = max - min;
                // Too small for eaves, or roofs of several buildings that happen to share a parent.
                if (size.x < 1f || size.z < 1f || size.x > 25f || size.z > 25f)
                {
                    continue;
                }

                // The eaves run along the long side, at the roof's lowest height.
                var alongZ = size.z >= size.x;
                for (var side = 0; side < 2; side++)
                {
                    var across = side == 0 ? (alongZ ? min.x : min.z) : (alongZ ? max.x : max.z);
                    var mid = alongZ ? new Vector3(across, min.y, (min.z + max.z) * 0.5f) : new Vector3((min.x + max.x) * 0.5f, min.y, across);
                    var length = alongZ ? size.z * Mathf.Abs(frame.lossyScale.z) : size.x * Mathf.Abs(frame.lossyScale.x);
                    var go = new GameObject($"Eave Drips {++count}");
                    go.transform.SetParent(root.transform, false);
                    go.transform.position = frame.TransformPoint(mid) - (Vector3.up * 0.05f);
                    go.transform.rotation = frame.rotation * (alongZ ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f));
                    var system = go.AddComponent<ParticleSystem>();
                    system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var main = system.main;
                    main.loop = true;
                    main.playOnAwake = true;
                    main.startLifetime = 0.9f;
                    main.startSpeed = 0f;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.03f);
                    main.startColor = new Color(0.78f, 0.82f, 0.88f, 0.6f);
                    main.gravityModifier = 1f;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    main.maxParticles = 40;
                    var emission = system.emission;
                    emission.rateOverTime = 0f; // the director sets it from the rain
                    var shape = system.shape;
                    shape.shapeType = ParticleSystemShapeType.Box;
                    shape.scale = new Vector3(0.05f, 0.02f, length * 0.95f);
                    var collision = system.collision;
                    collision.enabled = false;
                    FadeInOut(system, 1f);
                    Look(go, FxRecipe.Splash);
                    go.AddComponent<AmbientFx>().Setup(AmbientGate.Drips, Mathf.Clamp(length * 1.2f, 3f, 14f), 40, length * 0.5f);
                }
            }

            return count;
        }

        /// <summary>The outermost of a renderer and its two parents named "roof" (a kit piece and its mesh are often both).</summary>
        private static Transform RoofOf(Transform t)
        {
            Transform roof = null;
            for (var i = 0; i < 3 && t != null; i++, t = t.parent)
            {
                if (t.name.IndexOf("roof", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    roof = t;
                }
            }

            return roof;
        }

        // ---- Mist on the water ----

        /// <summary>
        /// Low banks of mist drifting on the water at dawn, placed from each water surface's own mesh (so they follow
        /// whatever shape the river is given), one bank per 8 m square of water, up to <see cref="MaxMistBanks"/>.
        /// </summary>
        private static int WaterMist(GameObject root)
        {
            var cells = new Dictionary<Vector2Int, (Vector3 Sum, int Count)>();
            foreach (var water in Object.FindObjectsByType<WaterSurface>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var mesh = water.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null)
                {
                    continue;
                }

                foreach (var v in mesh.vertices)
                {
                    var p = water.transform.TransformPoint(v);
                    var key = new Vector2Int(Mathf.FloorToInt(p.x / 8f), Mathf.FloorToInt(p.z / 8f));
                    cells.TryGetValue(key, out var cell);
                    cells[key] = (cell.Sum + p, cell.Count + 1);
                }
            }

            var count = 0;
            // Spread through the water's length rather than the first squares found.
            var ordered = cells.Values.Where(c => c.Count >= 2).Select(c => c.Sum / c.Count).OrderBy(p => p.x + (p.z * 0.37f)).ToList();
            var step = Mathf.Max(1, Mathf.CeilToInt(ordered.Count / (float)MaxMistBanks));
            for (var i = 0; i < ordered.Count; i += step)
            {
                var at = ordered[i] + (Vector3.up * 0.25f);
                var go = new GameObject($"Water Mist {++count}");
                go.transform.SetParent(root.transform, false);
                go.transform.position = at;
                var system = go.AddComponent<ParticleSystem>();
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = system.main;
                main.loop = true;
                main.playOnAwake = true;
                main.prewarm = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 14f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
                main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new Color(MistWhite.r, MistWhite.g, MistWhite.b, 0.13f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 14;
                var emission = system.emission;
                emission.rateOverTime = 0f;
                var shape = system.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(7f, 0.15f, 7f);
                var forces = system.externalForces;
                forces.enabled = true;
                forces.multiplier = 0.15f; // it creeps with the wind, slowly
                var rotation = system.rotationOverLifetime;
                rotation.enabled = true;
                rotation.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
                FadeInOut(system, 1f, 2.6f);
                Look(go, FxRecipe.Smoke);
                go.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                go.AddComponent<AmbientFx>().Setup(AmbientGate.Mist, 1.1f, 14, 6f);
            }

            return count;
        }

        // ---- Leaves from the trees ----

        /// <summary>
        /// A few leaves shaken from the broadleaf trees' crowns (Leaffall), more in a wind; pines, yews and dead trees
        /// keep theirs. One tree in each 10 m, so a wood drops leaves here and there, not in a sheet.
        /// </summary>
        private static int TreeLeaves(GameObject root)
        {
            var picked = new List<Vector3>();
            var count = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).OrderBy(t => t.position.x).ThenBy(t => t.position.z))
            {
                var n = t.name.ToLowerInvariant();
                if (!(n.StartsWith("tree") || n.Contains("tree-")) || n.Contains("pine") || n.Contains("yew") || n.Contains("dead") || n.Contains("stump") || t.IsChildOf(root.transform))
                {
                    continue;
                }

                var renderers = t.GetComponentsInChildren<MeshRenderer>();
                if (renderers.Length == 0 || picked.Any(p => (p - t.position).sqrMagnitude < 100f) || picked.Count >= MaxLeafTrees)
                {
                    continue;
                }

                var bounds = renderers[0].bounds;
                foreach (var r in renderers)
                {
                    bounds.Encapsulate(r.bounds);
                }

                if (bounds.size.y < 2.5f)
                {
                    continue; // a bush or a sapling
                }

                picked.Add(t.position);
                var crown = new Vector3(bounds.center.x, bounds.min.y + (bounds.size.y * 0.7f), bounds.center.z);
                var go = new GameObject($"Tree Leaves {++count}");
                go.transform.SetParent(root.transform, false);
                go.transform.position = crown;
                var system = go.AddComponent<ParticleSystem>();
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = system.main;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.12f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.78f, 0.52f, 0.16f), new Color(0.5f, 0.22f, 0.08f));
                main.gravityModifier = 0.025f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 10;
                var emission = system.emission;
                emission.rateOverTime = 0.3f;
                var shape = system.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(bounds.size.x * 0.6f, bounds.size.y * 0.2f, bounds.size.z * 0.6f);
                var noise = system.noise;
                noise.enabled = true;
                noise.strength = 0.5f;
                noise.frequency = 0.35f;
                var forces = system.externalForces;
                forces.enabled = true;
                forces.multiplier = 0.5f;
                var spin = system.rotationOverLifetime;
                spin.enabled = true;
                spin.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
                FadeInOut(system, 1f);
                Look(go, FxRecipe.Leaf);
                go.AddComponent<AmbientFx>().Setup(AmbientGate.Wind, 0.6f, 10, Mathf.Max(4f, bounds.size.y));
            }

            return count;
        }

        // ---- Flicker ----

        /// <summary>
        /// Every fire and lamp light without a flicker gets one (an open fire breathes and crackles, a lamp wavers).
        /// Only the waver: where the light is and how bright stays as the lighting pass set it.
        /// </summary>
        private static int Flicker()
        {
            var count = 0;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (light.type == LightType.Directional || light.GetComponent<LightFlicker>() != null)
                {
                    continue;
                }

                var name = light.name + " " + (light.transform.parent != null ? light.transform.parent.name : string.Empty);
                var kind = LifeEffects.FlickerFor(name, light.color.r, light.color.g, light.color.b);
                if (kind == FlickerKind.None)
                {
                    continue;
                }

                var flicker = light.gameObject.AddComponent<LightFlicker>();
                if (kind == FlickerKind.Fire)
                {
                    flicker.MakeFire(0.25f, 0.03f);
                }

                EditorUtility.SetDirty(light.gameObject);
                count++;
            }

            return count;
        }

        // ---- Pieces ----

        /// <summary>A looping emitter of small particles thrown upward in a cone (sparks, embers, smoke).</summary>
        private static ParticleSystem Loop(GameObject parent, string name, Vector3 at, FxRecipe look, Color color, float lifeMin, float lifeMax, float sizeMin, float sizeMax, float speedMin, float speedMax, float gravity, float angle, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = radius;
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = look == FxRecipe.Spark ? 0.3f : 0.15f;
            noise.frequency = 0.8f;
            FadeInOut(system, look == FxRecipe.Spark ? 0.3f : 1f, look == FxRecipe.Smoke ? 3f : 1f);
            Look(go, look);
            return system;
        }

        /// <summary>Fades a particle in and out over its life, shrinking (sparks) or swelling (smoke, mist).</summary>
        private static void FadeInOut(ParticleSystem system, float endSize, float swell = 1f)
        {
            var color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.8f, 0.65f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, endSize * swell));
        }

        /// <summary>The renderer for a kind of particle: the library's material, no shadows, sparks and drips stretched.</summary>
        private static void Look(GameObject go, FxRecipe recipe)
        {
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = FxLibrary.Pick(_fxLibrary, recipe);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (recipe == FxRecipe.Spark || recipe == FxRecipe.Splash)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.05f;
                renderer.lengthScale = 2f;
            }
        }
    }
}
