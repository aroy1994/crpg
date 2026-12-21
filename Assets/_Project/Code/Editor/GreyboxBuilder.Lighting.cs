using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Unity.Art;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>QB-5: what carries a lamp the builder adds: a lantern post (the mine kit's) or a lantern set on the floor.</summary>
    public enum LampCarrier
    {
        Post,
        Floor,
    }

    /// <summary>QB-5: one lamp added for the picture: where, how far it reaches and how strong, and who carries it.</summary>
    public sealed class SliceLamp
    {
        public string Name;
        public Vector3 At;
        public float Range;
        public float Intensity;
        public LampCarrier Carrier;

        /// <summary>The post's arm direction (0 west, 90 north, 180 east, 270 south), as MineKitLantern.</summary>
        public float Yaw;

        /// <summary>True: it throws shadows (on High only, SliceLighting).</summary>
        public bool Shadows;

        public SliceLamp(string name, float x, float z, float range, float intensity, LampCarrier carrier, float yaw = 0f, bool shadows = false)
        {
            Name = name;
            At = new Vector3(x, 0f, z);
            Range = range;
            Intensity = intensity;
            Carrier = carrier;
            Yaw = yaw;
            Shadows = shadows;
        }
    }

    /// <summary>QB-5: one box reflection probe.</summary>
    public sealed class SliceProbe
    {
        public string Name;
        public Vector3 Center;
        public Vector3 Size;

        public SliceProbe(string name, Vector3 center, Vector3 size)
        {
            Name = name;
            Center = center;
            Size = size;
        }
    }

    /// <summary>
    /// QB-5: the numbers of the slice's placed lighting (GreyboxBuilder.Lighting), in one place so tests can check
    /// them against the budget: every lamp has a source you can see (a lantern on a post or on the floor), none of them
    /// changes the rules' light zones, and each scene stays within a handful of new lights and shadowed lamps.
    /// </summary>
    public static class SliceLightPlan
    {
        public const string RootName = "QB5 Lighting";
        public const string Folder = "Assets/_Project/Art/Generated/Lighting";
        public const string WetFolder = Folder + "/Wet";
        public const string BeamTexturePath = Folder + "/T_LightBeam.png";
        public const string ReportPath = "Logs/qb5-lighting.txt";

        // QB-13: the Deep Works too (its flooded gallery was black: only the lamps carry a mine picture).
        public static readonly string[] Scenes = { SceneNames.Opening, SceneNames.Silverdell, SceneNames.Chapel, SceneNames.MineUpperWorkings, SceneNames.MineDeepWorks };

        /// <summary>The mine's lamp colour (GreyboxBuilder.LampWarm).</summary>
        public static readonly Color LampWarm = new Color(1f, 0.66f, 0.36f);

        /// <summary>Window light spilling out of a lit house at dusk: the colour of the lit window glass's glow.</summary>
        public static readonly Color WindowWarm = new Color(1f, 0.64f, 0.34f);

        // ---- Budget (Art Direction section 9: the sun's shadows plus a few local lights per view; 60 fps on Medium) ----

        /// <summary>The most lamps the builder adds to one scene.</summary>
        public const int MaxNewLamps = 12;

        /// <summary>The most added lamps in one scene that throw shadows (and those only on High).</summary>
        public const int MaxShadowedLamps = 5;

        /// <summary>The most window spills on one building (each is an unshadowed point light).</summary>
        public const int MaxSpillsPerBuilding = 2;

        /// <summary>The most reflection probes one scene has.</summary>
        public const int MaxProbes = 6;

        public const int ProbeResolution = 64;

        /// <summary>A lamp the party could walk into reaches no further than this (a pool, not a floodlight).</summary>
        public const float MaxLampRange = 9f;

        public const float SpillRange = 4.5f;
        public const float SpillIntensity = 1.1f;

        /// <summary>Rock within this distance of a warm lamp shows a wet sheen (most of it: a few stay dry).</summary>
        public const float WetReach = 6f;

        /// <summary>The share of rock within reach that is wet (by a hash of its position, so it is the same every build).</summary>
        public const float WetShare = 0.6f;

        public const float WetSmoothness = 0.55f;

        /// <summary>How dark wet rock is beside dry (its base colour is multiplied by this).</summary>
        public const float WetDarken = 0.82f;

        /// <summary>The light-cone's colour and strength (additive, so this is the most it brightens what is behind it).</summary>
        public static readonly Color BeamWarm = new Color(1f, 0.72f, 0.42f, 0.16f);

        public static readonly Color BeamWindow = new Color(1f, 0.9f, 0.72f, 0.14f);

        /// <summary>
        /// The Upper Workings (Art Direction section 5: lanterns and torches only, warm pools of light). Before QB-5 it
        /// had three lamps for nine rooms and its floors were mostly black. Each room and tunnel now has a pool: posts
        /// in the rooms (their shadows on High), lanterns left on the floor in the narrow tunnels (no shadows: a lamp
        /// that low would throw the party's shadows up the walls). No lantern stands near the saboteurs' powder.
        /// </summary>
        public static readonly SliceLamp[] UpperWorkings =
        {
            new SliceLamp("Gallery Lamp West", 11.5f, -4.6f, 7f, 2.2f, LampCarrier.Post, 90f, true),
            new SliceLamp("Tunnel Lantern East", 21f, 1.2f, 6f, 1.8f, LampCarrier.Floor),
            new SliceLamp("Dropped Lantern", 41.5f, 1f, 6f, 1.8f, LampCarrier.Floor),
            new SliceLamp("Collapse Lamp North", 45.5f, 8.4f, 7f, 2.2f, LampCarrier.Post, 270f, true),
            new SliceLamp("North Tunnel Lantern", 42.8f, 16f, 5.5f, 1.7f, LampCarrier.Floor),
            new SliceLamp("Miners' Lamp West", 36.4f, 25.6f, 7f, 2.2f, LampCarrier.Post, 180f, true),
            new SliceLamp("South Tunnel Lantern", 41.2f, -16f, 5.5f, 1.7f, LampCarrier.Floor),
            new SliceLamp("Tobs's Lamp", 37f, -25.6f, 7f, 2.2f, LampCarrier.Post, 180f, true),
            new SliceLamp("Saboteurs' Tunnel Lantern", 57f, 1.2f, 6f, 1.8f, LampCarrier.Floor),
            new SliceLamp("Saboteurs' Lamp South", 67.6f, -6.6f, 7f, 2.2f, LampCarrier.Post, 90f, true),
        };

        /// <summary>The opening's mine: one lantern dropped in the deep gallery when the roof came down (it had only the guttering lamp).</summary>
        public static readonly SliceLamp[] Opening =
        {
            new SliceLamp("Dropped Lantern", 70.5f, -5.8f, 6f, 1.6f, LampCarrier.Floor),
        };

        /// <summary>
        /// QB-13: the Deep Works' flooded gallery (x 30-50, z -12..12) had no lamp at all, so its water and walls sank
        /// into the dark between the landing and the hideout. Posts against the gallery walls, where the miners would have
        /// stood them clear of the water's middle (none by the sump), and one in the flooded tunnel; the water picks up
        /// their pools. No cold glow: only Elder Age things get cold light. The rules' light zones are unchanged.
        /// </summary>
        public static readonly SliceLamp[] DeepWorks =
        {
            new SliceLamp("Flood Tunnel Lamp", 20f, 1.9f, 6.5f, 1.9f, LampCarrier.Post, 270f),
            new SliceLamp("Gallery Lamp South", 35f, -10.6f, 8.5f, 2.4f, LampCarrier.Post, 90f, true),
            new SliceLamp("Gallery Lamp North", 41f, 10.6f, 8.5f, 2.4f, LampCarrier.Post, 270f, true),
            new SliceLamp("Gallery Lamp East", 48.9f, 5f, 7f, 2f, LampCarrier.Post, 0f),
        };

        public static SliceLamp[] LampsFor(string scene) =>
            scene == SceneNames.MineUpperWorkings ? UpperWorkings : scene == SceneNames.Opening ? Opening : scene == SceneNames.MineDeepWorks ? DeepWorks : new SliceLamp[0];

        /// <summary>The probes, per scene: rooms and yards, sized to their walls so box projection lines reflections up.</summary>
        public static SliceProbe[] ProbesFor(string scene)
        {
            switch (scene)
            {
                case SceneNames.MineUpperWorkings:
                    return new[]
                    {
                        new SliceProbe("Entrance", new Vector3(8f, 1.6f, 0f), new Vector3(18f, 4f, 14f)),
                        new SliceProbe("Collapsed Tunnels", new Vector3(38f, 1.6f, 0f), new Vector3(30f, 4f, 22f)),
                        new SliceProbe("Trapped Miners", new Vector3(43f, 1.6f, 29f), new Vector3(20f, 4f, 16f)),
                        new SliceProbe("Tobs", new Vector3(42f, 1.6f, -26f), new Vector3(14f, 4f, 22f)),
                        new SliceProbe("Saboteurs", new Vector3(68f, 1.6f, 0f), new Vector3(28f, 4f, 18f)),
                    };
                case SceneNames.MineDeepWorks:
                    // QB-13: the gallery's water reflects its own lamps, not the sky probe.
                    return new[] { new SliceProbe("Flooded Gallery", new Vector3(39f, 1.6f, 0f), new Vector3(20f, 4f, 24f)) };
                case SceneNames.Opening:
                    return new[]
                    {
                        new SliceProbe("Yard", new Vector3(-27f, 3f, 0f), new Vector3(36f, 8f, 30f)),
                        new SliceProbe("Adit And Face", new Vector3(45f, 1.6f, 38f), new Vector3(36f, 4f, 14f)),
                        new SliceProbe("Old Workings", new Vector3(46f, 1.6f, 0f), new Vector3(60f, 4f, 18f)),
                    };
                case SceneNames.Silverdell:
                    return new[]
                    {
                        new SliceProbe("Old Dell", new Vector3(-35f, 4f, 5f), new Vector3(70f, 12f, 70f)),
                        new SliceProbe("Diggings", new Vector3(30f, 4f, 0f), new Vector3(60f, 12f, 60f)),
                        new SliceProbe("Lucky Strike Taproom", new Vector3(17.5f, 1.6f, 9.5f), new Vector3(10f, 3.5f, 9f)),
                    };
                case SceneNames.Chapel:
                    return new[] { new SliceProbe("Nave", new Vector3(0f, 2.5f, 0f), new Vector3(9f, 6f, 20f)) };
                default:
                    return new SliceProbe[0];
            }
        }

        /// <summary>The chapel's one high window (Art Direction: candlelight and one high window): its shaft, from the east lancet to the nave floor.</summary>
        public static readonly Vector3 ChapelWindow = new Vector3(3.9f, 4f, -1f);

        public static readonly Vector3 ChapelShaftFloor = new Vector3(0.8f, 0f, 1f);

        /// <summary>True for a lamp or lantern light that hangs at a height (its dusty beam reads below it).</summary>
        public static bool BeamsBelow(string lightName, float heightAboveGround) =>
            heightAboveGround >= 1.1f && (lightName.Contains("Lamp") || lightName.Contains("Lantern")) && !lightName.Contains("Glow");

        /// <summary>Wet or dry, by a hash of the rock's position (the same every build).</summary>
        public static bool IsWet(Vector3 at) => (Mathf.Abs(Mathf.Sin((at.x * 7.13f) + (at.z * 3.71f)) * 9173.31f) % 1f) < WetShare;
    }

    /// <summary>
    /// QB-5: lighting and atmosphere placed in the slice's four scenes after everything else stands
    /// (<see cref="LightSlice"/>, one root per scene, rebuilt from nothing each run):
    /// - lamps with a source you can see where the mine was dark (<see cref="SliceLightPlan.UpperWorkings"/>), for the
    ///   picture only: they add no light zone, so what the rules see is unchanged;
    /// - a dusty light-cone under every hanging mine lamp (one camera-facing quad each, additive), and the shaft of the
    ///   chapel's high window;
    /// - wet rock: the mine's wall rock near a lamp takes a wet copy of its material (smoother, darker), so it catches
    ///   the lamp in a sheen;
    /// - window light: each lit house throws a warm spill on the ground outside from its window facing the camera,
    ///   on and off with the window (it is the window's child);
    /// - reflection probes per room and yard, rendered on demand by <see cref="SliceLighting"/>, which also takes the
    ///   added lamps' shadows away below High.
    /// Report: Logs/qb5-lighting.txt.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        [MenuItem("CRPG/Art/QB-5 Light the Slice")]
        public static void LightSlice()
        {
            var report = new StringBuilder();
            report.AppendLine($"QB-5 slice lighting {DateTime.Now:yyyy-MM-dd HH:mm}");
            AreaLookBuilder.EnsureFolder(SliceLightPlan.Folder);
            AreaLookBuilder.EnsureFolder(SliceLightPlan.WetFolder);
            var beamTexture = EnsureBeamTexture();
            var warmBeam = BeamMaterial("M_LightBeam_Warm", beamTexture, SliceLightPlan.BeamWarm);
            var windowBeam = BeamMaterial("M_LightBeam_Window", beamTexture, SliceLightPlan.BeamWindow);
            foreach (var sceneName in SliceLightPlan.Scenes)
            {
                var path = $"Assets/_Project/Scenes/{sceneName}.unity";
                if (!File.Exists(path))
                {
                    report.AppendLine($"!! no scene {sceneName}");
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var old in scene.GetRootGameObjects().Where(g => g.name == SliceLightPlan.RootName))
                {
                    Object.DestroyImmediate(old);
                }

                Physics.SyncTransforms();
                var root = new GameObject(SliceLightPlan.RootName);
                var shadowed = new List<Light>();
                var line = new List<string>();
                var mine = sceneName == SceneNames.MineUpperWorkings || sceneName == SceneNames.Opening;
                var lamps = PlaceLamps(root, SliceLightPlan.LampsFor(sceneName), shadowed);
                if (lamps > 0)
                {
                    line.Add($"{lamps} lamps ({shadowed.Count} with shadows on High)");
                }

                if (mine)
                {
                    line.Add($"{LampBeams(scene, root, warmBeam, sceneName)} lamp beams");
                    line.Add($"{WetRock(scene, sceneName)} wet rocks");
                }

                if (sceneName == SceneNames.Silverdell)
                {
                    line.Add($"{WindowSpills(scene)} window spills");
                }

                if (sceneName == SceneNames.Chapel)
                {
                    shadowed.Add(ChapelShaft(root, windowBeam));
                    line.Add("the high window's shaft");
                }

                var probes = PlaceProbes(root, SliceLightPlan.ProbesFor(sceneName));
                line.Add($"{probes.Length} reflection probes");
                var lighting = root.AddComponent<SliceLighting>();
                lighting.Probes = probes;
                lighting.HighOnlyShadows = shadowed.ToArray();
                report.AppendLine($"{sceneName}: {string.Join(", ", line)}.");
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Logs");
            File.WriteAllText(SliceLightPlan.ReportPath, report.ToString());
            Debug.Log(report.ToString());
        }

        // ---- Lamps ----

        private static int PlaceLamps(GameObject root, SliceLamp[] plan, List<Light> shadowed)
        {
            var count = 0;
            foreach (var lamp in plan)
            {
                // Other tasks dress the same rooms (QB-4's wrecked cart stood where the dropped lantern was planned):
                // step the lamp clear of anything solid, and never stand it on top of a prop.
                var spot = ClearSpot(lamp.At);
                var ground = GroundHeight(spot, FloorTop);
                var at = new Vector3(spot.x, ground, spot.z);
                Vector3 glass;
                GameObject carrier;
                if (lamp.Carrier == LampCarrier.Post)
                {
                    carrier = MineKitReady ? MineKitPiece(root, "mine_lantern_post", lamp.Name, at, lamp.Yaw) : null;
                    if (carrier != null)
                    {
                        // As MineKitLantern: the lantern hangs 0.62 m out along the arm, 1.69 m up.
                        var toArm = MineKitBounds(carrier).center - at;
                        toArm.y = 0f;
                        glass = at + (toArm.sqrMagnitude > 0.0001f ? toArm.normalized * 0.62f : Vector3.zero) + new Vector3(0f, 1.69f, 0f);
                    }
                    else if (KitLibrary.Has("lantern_post"))
                    {
                        carrier = TryDecor(root, "lantern_post", lamp.Name, at, 0f);
                        if (carrier == null)
                        {
                            continue;
                        }

                        glass = at + new Vector3(0f, 1.6f, 0f);
                    }
                    else
                    {
                        Debug.LogWarning($"QB-5: no lantern post on this computer for '{lamp.Name}': left out (every lamp needs a source you can see).");
                        continue;
                    }
                }
                else
                {
                    // lantern_iron is a Blender 2 prop that exists only where its files are; the kit's lantern stands in.
                    var kit = KitLibrary.Has("lantern_iron") ? "lantern_iron" : KitLibrary.Has("lantern_hanging") ? "lantern_hanging" : null;
                    if (kit == null)
                    {
                        Debug.LogWarning($"QB-5: no standing lantern on this computer for '{lamp.Name}': left out.");
                        continue;
                    }

                    carrier = TryDecor(root, kit, lamp.Name, at, Hash(at.x, at.z) * 360f)
                        ?? (kit != "lantern_hanging" && KitLibrary.Has("lantern_hanging") ? TryDecor(root, "lantern_hanging", lamp.Name, at, 0f) : null);
                    if (carrier == null)
                    {
                        continue;
                    }

                    // The flame sits in the middle of whichever lantern stands there (the two kits differ in height).
                    var shape = carrier.GetComponentsInChildren<Renderer>();
                    glass = shape.Length > 0
                        ? new Vector3(at.x, shape.Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; }).center.y, at.z)
                        : at + new Vector3(0f, 0.42f, 0f);
                    if (glass.y - at.y > 0.8f || glass.y <= at.y)
                    {
                        glass = at + new Vector3(0f, 0.42f, 0f);
                    }
                }

                foreach (var own in carrier.GetComponentsInChildren<Light>())
                {
                    Object.DestroyImmediate(own.gameObject);
                }

                foreach (var renderer in carrier.GetComponentsInChildren<Renderer>())
                {
                    // The light sits inside the lantern: its cage would throw a great shadow over the floor.
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }

                var light = new GameObject(lamp.Name + " Light").AddComponent<Light>();
                light.transform.SetParent(root.transform, false);
                light.transform.position = glass;
                light.type = LightType.Point;
                light.color = SliceLightPlan.LampWarm;
                light.range = lamp.Range;
                light.intensity = lamp.Intensity;
                light.shadows = lamp.Shadows ? LightShadows.Soft : LightShadows.None;
                // Helper X tunes the flicker; every lamp has one, as Lamp() gives them.
                light.gameObject.AddComponent<LightFlicker>();
                if (lamp.Shadows)
                {
                    shadowed.Add(light);
                }

                count++;
            }

            return count;
        }

        /// <summary>A kit piece as decoration, or null (with a warning) when its prefab isn't built on this computer.</summary>
        private static GameObject TryDecor(GameObject parent, string kitName, string name, Vector3 at, float yaw)
        {
            try
            {
                return Decor(parent, kitName, name, at, yaw);
            }
            catch (InvalidOperationException e)
            {
                Debug.LogWarning($"QB-5: '{name}' left out: {e.Message}");
                return null;
            }
        }

        /// <summary>The walkable ground under a point (the shaped floors of QB-1), or 0 when nothing is there.</summary>
        /// <summary>The highest a mine or yard floor rises (QB-1's shaped ground): a hit above it is a prop, not the floor.</summary>
        private const float FloorTop = 0.6f;

        /// <summary>The planned spot, or the nearest of a few steps around it with nothing solid within 0.5 m (from the knee up).</summary>
        private static Vector3 ClearSpot(Vector3 planned)
        {
            var steps = new[]
            {
                Vector2.zero, new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f),
                new Vector2(1.4f, 1.4f), new Vector2(-1.4f, 1.4f), new Vector2(1.4f, -1.4f), new Vector2(-1.4f, -1.4f),
                new Vector2(2f, 0f), new Vector2(-2f, 0f), new Vector2(0f, 2f), new Vector2(0f, -2f),
            };
            foreach (var step in steps)
            {
                var at = new Vector3(planned.x + step.x, 0f, planned.z + step.y);
                var solid = Physics.OverlapCapsule(at + new Vector3(0f, 0.7f, 0f), at + new Vector3(0f, 1.8f, 0f), 0.5f, ~0, QueryTriggerInteraction.Ignore);
                if (solid.Length == 0)
                {
                    return at;
                }
            }

            Debug.LogWarning($"QB-5: no clear floor near {planned}: the lamp stands where planned.");
            return planned;
        }

        private static float GroundHeight(Vector3 at) => GroundHeight(at, float.MaxValue);

        /// <summary>The walkable ground under a point; hits higher than <paramref name="highest"/> (props) are passed through.</summary>
        private static float GroundHeight(Vector3 at, float highest)
        {
            var hits = Physics.RaycastAll(new Vector3(at.x, at.y + 2f, at.z), Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits.OrderBy(h => h.distance))
            {
                if (hit.normal.y > 0.6f && hit.point.y <= highest && !hit.collider.name.ToLowerInvariant().Contains("lantern"))
                {
                    return hit.point.y;
                }
            }

            return at.y;
        }

        // ---- Beams: dust in the light ----

        /// <summary>A beam under every warm lamp that hangs at a height in the mine (the opening's: only inside, past the ladder room).</summary>
        private static int LampBeams(UnityEngine.SceneManagement.Scene scene, GameObject root, Material material, string sceneName)
        {
            var count = 0;
            var lights = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true))
                .Where(l => l.type == LightType.Point && AreaLookDirector.IsWarm(l.color)).ToList();
            foreach (var light in lights)
            {
                var top = light.transform.position;
                if (sceneName == SceneNames.Opening && top.x < 14f)
                {
                    continue;
                }

                var ground = GroundHeight(new Vector3(top.x, top.y - 0.3f, top.z));
                if (!SliceLightPlan.BeamsBelow(light.name, top.y - ground))
                {
                    continue;
                }

                Beam(root, light.name.Replace(" Light", string.Empty) + " Beam", top + new Vector3(0f, -0.15f, 0f), new Vector3(top.x, ground, top.z),
                    Mathf.Clamp(light.range * 0.32f, 1.6f, 2.8f), material);
                count++;
            }

            return count;
        }

        /// <summary>
        /// One camera-facing quad from <paramref name="from"/> (the light) down to <paramref name="to"/> (where it lands).
        /// The camera never turns (IsometricCameraRig), so a quad turned to it once always faces it.
        /// </summary>
        private static GameObject Beam(GameObject parent, string name, Vector3 from, Vector3 to, float width, Material material)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = name;
            quad.transform.SetParent(parent.transform, false);
            var up = from - to;
            var length = up.magnitude;
            up = length > 0.001f ? up / length : Vector3.up;
            var view = CameraForward();
            // The quad's face points along the camera's view, flattened against the beam's own line.
            var facing = Vector3.ProjectOnPlane(view, up);
            if (facing.sqrMagnitude < 0.0001f)
            {
                facing = Vector3.ProjectOnPlane(Vector3.forward, up);
            }

            quad.transform.SetPositionAndRotation((from + to) * 0.5f, Quaternion.LookRotation(facing.normalized, up));
            quad.transform.localScale = new Vector3(width, length, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return quad;
        }

        private static Vector3 CameraForward()
        {
            var yaw = 45f;
            var pitch = 50f;
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            if (rig != null)
            {
                var data = new SerializedObject(rig);
                yaw = data.FindProperty("yaw")?.floatValue ?? yaw;
                pitch = data.FindProperty("pitch")?.floatValue ?? pitch;
            }

            return Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
        }

        /// <summary>
        /// The beam's picture: a soft cone, narrow at the top and wide at the floor, brightest just under the lamp and
        /// fading to nothing where it lands (so it never draws a line on the ground). Generated, white; the material tints it.
        /// </summary>
        private static Texture2D EnsureBeamTexture()
        {
            const int width = 64;
            const int height = 128;
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                var v = (y + 0.5f) / height;
                var half = Mathf.Lerp(0.5f, 0.07f, v);
                var along = Mathf.Pow(v, 0.9f) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.9f, 1f, v));
                for (var x = 0; x < width; x++)
                {
                    var u = (x + 0.5f) / width;
                    var across = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(half * 0.45f, half, Mathf.Abs(u - 0.5f)));
                    var a = (byte)Mathf.RoundToInt(Mathf.Clamp01(across * along) * 255f);
                    pixels[(y * width) + x] = new Color32(255, 255, 255, a);
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(SliceLightPlan.BeamTexturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(SliceLightPlan.BeamTexturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SliceLightPlan.BeamTexturePath);
            if (importer != null)
            {
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(SliceLightPlan.BeamTexturePath);
        }

        /// <summary>Additive and unlit (URP's particle shader), so a beam only ever adds light and costs one draw.</summary>
        private static Material BeamMaterial(string name, Texture2D texture, Color tint)
        {
            var path = $"{SliceLightPlan.Folder}/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---- Wet rock ----

        /// <summary>The mine's wall rock near a warm lamp takes a wet copy of its material (one copy per material).</summary>
        private static int WetRock(UnityEngine.SceneManagement.Scene scene, string sceneName)
        {
            var lamps = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true))
                .Where(l => l.type == LightType.Point && AreaLookDirector.IsWarm(l.color))
                .Select(l => l.transform.position).ToList();
            var walls = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name == "Walls").ToList();
            var count = 0;
            var copies = new Dictionary<Material, Material>();
            foreach (var renderer in walls.SelectMany(w => w.GetComponentsInChildren<Renderer>(true)))
            {
                if (!renderer.enabled || !(renderer is MeshRenderer))
                {
                    continue;
                }

                var at = renderer.bounds.center;
                if (sceneName == SceneNames.Opening && at.x < 14f)
                {
                    continue;
                }

                var near = lamps.Any(l => new Vector2(l.x - at.x, l.z - at.z).magnitude <= SliceLightPlan.WetReach);
                if (!near || !SliceLightPlan.IsWet(at))
                {
                    continue;
                }

                var materials = renderer.sharedMaterials;
                var changed = false;
                for (var i = 0; i < materials.Length; i++)
                {
                    var wet = WetCopy(materials[i], copies);
                    if (wet != null && wet != materials[i])
                    {
                        materials[i] = wet;
                        changed = true;
                    }
                }

                if (changed)
                {
                    renderer.sharedMaterials = materials;
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// A wet copy of a rock material: the painted-lit shader's smoothness comes from its mask map (times the
        /// Smoothness number, already at 1), so the copy reads smoothness from the number instead, and is a little darker.
        /// Materials without a smoothness (the flat greybox ones) are left dry.
        /// </summary>
        private static Material WetCopy(Material source, Dictionary<Material, Material> copies)
        {
            // Already wet (a second run over a saved scene), or nothing to make shine.
            if (source == null || source.name.EndsWith("_Wet") || !source.HasProperty("_Smoothness"))
            {
                return null;
            }

            if (copies.TryGetValue(source, out var known))
            {
                return known;
            }

            var path = $"{SliceLightPlan.WetFolder}/{source.name}_Wet.mat";
            var wet = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (wet == null)
            {
                wet = new Material(source);
                AssetDatabase.CreateAsset(wet, path);
            }
            else
            {
                wet.CopyPropertiesFromMaterial(source);
                wet.shader = source.shader;
            }

            wet.name = source.name + "_Wet";
            if (wet.HasProperty("_UseMaskMap"))
            {
                wet.SetFloat("_UseMaskMap", 0f);
            }

            wet.DisableKeyword("_METALLICSPECGLOSSMAP");
            wet.SetFloat("_Smoothness", SliceLightPlan.WetSmoothness);
            if (wet.HasProperty("_Metallic"))
            {
                wet.SetFloat("_Metallic", 0f);
            }

            foreach (var colour in new[] { "_BaseColor", "_Color" })
            {
                if (wet.HasProperty(colour))
                {
                    var c = wet.GetColor(colour);
                    wet.SetColor(colour, new Color(c.r * SliceLightPlan.WetDarken, c.g * SliceLightPlan.WetDarken, c.b * SliceLightPlan.WetDarken, c.a));
                }
            }

            EditorUtility.SetDirty(wet);
            copies[source] = wet;
            return wet;
        }

        // ---- Window light ----

        /// <summary>
        /// Each lit house's window facing the camera throws a warm spill on the ground outside (two for the Lucky
        /// Strike, the inn). The light is the window's child, so it lights and goes dark with it (TimeOfDayLighting,
        /// by each household's hours).
        /// </summary>
        private static int WindowSpills(UnityEngine.SceneManagement.Scene scene)
        {
            var timeOfDay = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TimeOfDayLighting>(true)).FirstOrDefault();
            if (timeOfDay == null)
            {
                return 0;
            }

            var view = CameraForward();
            var toCamera = new Vector3(-view.x, 0f, -view.z).normalized;
            var count = 0;
            // The spills live on the windows, outside this task's root: a second run takes the first run's away.
            foreach (var old in timeOfDay.LampsLit.Where(g => g != null).SelectMany(g => g.GetComponentsInChildren<Light>(true)).Where(l => l.name.EndsWith(" Spill")).ToList())
            {
                Object.DestroyImmediate(old.gameObject);
            }

            var panes = timeOfDay.LampsLit.Where(g => g != null && g.name.EndsWith(" Window")).GroupBy(g => g.name);
            foreach (var house in panes)
            {
                var wanted = house.Key.Contains("Lucky Strike") ? SliceLightPlan.MaxSpillsPerBuilding : 1;
                foreach (var pane in house.OrderByDescending(p => Vector3.Dot(Outward(p.transform), toCamera)).Take(wanted))
                {
                    var outward = Outward(pane.transform);
                    var spill = new GameObject(house.Key.Replace(" Window", string.Empty) + " Spill").AddComponent<Light>();
                    spill.transform.SetParent(pane.transform, false);
                    spill.transform.position = pane.transform.position + (outward * 0.9f) + new Vector3(0f, -0.3f, 0f);
                    spill.type = LightType.Point;
                    spill.color = SliceLightPlan.WindowWarm;
                    spill.range = SliceLightPlan.SpillRange;
                    spill.intensity = SliceLightPlan.SpillIntensity;
                    spill.shadows = LightShadows.None;
                    count++;
                }
            }

            return count;
        }

        /// <summary>The way a window pane faces out of its house (GreyboxBuilder.Windows turns the quad to look inward).</summary>
        private static Vector3 Outward(Transform pane)
        {
            var outward = -pane.forward;
            outward.y = 0f;
            return outward.sqrMagnitude > 0.0001f ? outward.normalized : Vector3.forward;
        }

        // ---- The chapel's window ----

        private static Light ChapelShaft(GameObject root, Material material)
        {
            var from = SliceLightPlan.ChapelWindow;
            var to = SliceLightPlan.ChapelShaftFloor;
            var light = new GameObject("High Window Shaft").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            light.type = LightType.Spot;
            light.spotAngle = 34f;
            light.innerSpotAngle = 18f;
            light.range = 9f;
            light.intensity = 3f;
            light.color = new Color(1f, 0.92f, 0.78f);
            light.shadows = LightShadows.Soft;
            Beam(root, "High Window Shaft Beam", from, to, 1.8f, material);
            return light;
        }

        // ---- Reflection probes ----

        private static ReflectionProbe[] PlaceProbes(GameObject root, SliceProbe[] plan)
        {
            var made = new List<ReflectionProbe>();
            foreach (var spot in plan.Take(SliceLightPlan.MaxProbes))
            {
                var probe = new GameObject("Probe " + spot.Name).AddComponent<ReflectionProbe>();
                probe.transform.SetParent(root.transform, false);
                probe.transform.position = spot.Center;
                probe.mode = ReflectionProbeMode.Realtime;
                probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                probe.resolution = SliceLightPlan.ProbeResolution;
                probe.size = spot.Size;
                probe.boxProjection = true;
                probe.hdr = true;
                probe.shadowDistance = 0f;
                probe.farClipPlane = Mathf.Max(spot.Size.x, spot.Size.z) + 10f;
                probe.importance = spot.Size.x * spot.Size.z < 400f ? 2 : 1;
                made.Add(probe);
            }

            return made.ToArray();
        }
    }
}
