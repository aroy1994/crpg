using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Unity.Combat;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Crpg.Editor
{
    /// <summary>
    /// M8a: greybox scenes for the first slice, Silverdell and the three levels of the Deepdelve mine. Layout only:
    /// primitives with floating labels, a baked NavMesh, area zones, exits and spawn points, NPC markers and
    /// encounter figures. Each scene starts as a copy of the test scene's working core (camera rig, party,
    /// combat, dialogue, exploration, story director and UI) with the test content taken out.
    /// Rebuilding overwrites the four scenes. Batch mode: -executeMethod Crpg.Editor.GreyboxBuilder.BuildAllFromCommandLine
    /// </summary>
    public static partial class GreyboxBuilder
    {
        private const string SceneFolder = "Assets/_Project/Scenes";
        private const string AssetFolder = SceneFolder + "/Greybox";
        private const string TemplateScene = SceneFolder + "/Test_Movement.unity";

        /// <summary>Test-scene roots that hold test content rather than the working core.</summary>
        private static readonly string[] TestContentRoots = { "Props", "Cellar Rats", "NPCs", "Cellar Things", "Enemies", "Environment", "Areas" };

        /// <summary>T-1: pieces whose top is at least this high (walls, buildings, roofs, pillars) fade when they hide the party.</summary>
        private const float FadeableHeight = 1.8f;

        /// <summary>T-1: the painted world shader (dithered fading) used by every greybox material.</summary>
        public const string WorldShader = "Crpg/World/Painted";

        private const float CellSize = 2f;
        private const float WallHeight = 3f;

        [MenuItem("CRPG/Build Greybox (Silverdell and the Mine)")]
        public static void BuildAll()
        {
            EnsureFolder(AssetFolder);
            EnsureFolder(AssetFolder + "/Materials");

            // The NPCs' placeholder Yarn nodes must be in the compiled Yarn project.
            AssetDatabase.ImportAsset("Assets/_Project/Dialogue/Crpg.yarnproject", ImportAssetOptions.ForceUpdate);

            // T-2: the scenes are dressed with the Blender kit, so its prefabs must be current.
            KitLibrary.Build();

            // Z-6: figures are given the shared humanoid controller as they're built, so it must exist first.
            HumanoidControllerBuilder.EnsureBuilt();
            BuildSilverdell();
            BuildOpening();
            BuildChapel();
            BuildUpperWorkings();
            BuildDeepWorks();
            BuildBreach();
            BuildBurntMill();
            BuildAllyTest();
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
        }

        public static void BuildAllFromCommandLine()
        {
            try
            {
                BuildAll();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static string ScenePath(string name) => $"{SceneFolder}/{name}.unity";

        /// <summary>
        /// A-2: puts a copy of <paramref name="source"/> at <paramref name="path"/>. When a scene is already there, only
        /// its file content is replaced and its .meta is left alone, so the scene keeps its GUID and everything that
        /// points at it (build settings, Addressables, scene references) still does. Deleting and re-copying, as the
        /// builder used to, gave each rebuilt scene a new GUID.
        /// </summary>
        public static void CopySceneKeepingGuid(string source, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                File.Copy(source, path, overwrite: true);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                return;
            }

            if (!AssetDatabase.CopyAsset(source, path))
            {
                throw new InvalidOperationException($"Couldn't copy {source} to {path}.");
            }
        }

        // ---- Scene setup ----

        /// <summary>Copies the template scene, opens it and takes the test content out.</summary>
        private static Scene StartScene(string name)
        {
            var path = ScenePath(name);
            CopySceneKeepingGuid(TemplateScene, path);

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects().Where(r => TestContentRoots.Contains(r.name)).ToList())
            {
                UnityEngine.Object.DestroyImmediate(root);
            }

            // B-1: the test scene's hint line ("walk through the doorway...") doesn't belong here.
            var hud = UnityEngine.Object.FindAnyObjectByType<Crpg.UI.Combat.CombatHud>();
            hud.SceneHint = string.Empty;
            EditorUtility.SetDirty(hud);

            // The combat controller keeps only the party's figures; enemy figures are added per scene.
            var combat = UnityEngine.Object.FindAnyObjectByType<CombatController>();
            var data = new SerializedObject(combat);
            var array = data.FindProperty("combatants");
            var party = Enumerable.Range(0, array.arraySize)
                .Select(i => array.GetArrayElementAtIndex(i).objectReferenceValue as CombatantView)
                .Where(v => v != null && v.Side == CombatSide.Party)
                .ToList();
            array.arraySize = party.Count;
            for (var i = 0; i < party.Count; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = party[i];
            }

            data.ApplyModifiedPropertiesWithoutUndo();

            // T-1: walls and buildings between the camera and the party fade (the fader sits on the camera).
            var camera = UnityEngine.Object.FindAnyObjectByType<IsometricCameraRig>().GetComponentInChildren<Camera>();
            if (camera.GetComponent<WallFader>() == null)
            {
                camera.gameObject.AddComponent<WallFader>();
            }

            return scene;
        }

        /// <summary>Bakes the NavMesh, frames the camera, puts the party at the default spawn and saves.</summary>
        private static void FinishScene(Scene scene, string name, GameObject environment, Rect bounds, SpawnPoint start)
        {
            var surface = environment.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            var navPath = $"{AssetFolder}/NavMesh-{name}.asset";
            AssetDatabase.DeleteAsset(navPath);
            AssetDatabase.CreateAsset(surface.navMeshData, navPath);

            PartyFigureLibrary(); // AA-1: the companions' own models, for when they walk in the party
            PlaceSounds(name); // BB-3: the forge, fires and torches, running water, the market, ward stones
            AreaLookSetup.Attach(name); // CC-2: the area looks (key light, fill, fog, grade) by area and time of day

            // T-3: every story scene runs the story director (story triggers, quest toasts, dreams after rests).
            if (UnityEngine.Object.FindAnyObjectByType<Crpg.Unity.Story.StoryDirector>() == null)
            {
                new GameObject("Story Director").AddComponent<Crpg.Unity.Story.StoryDirector>();
            }

            var rig = UnityEngine.Object.FindAnyObjectByType<IsometricCameraRig>();
            var rigData = new SerializedObject(rig);
            rigData.FindProperty("panBounds").rectValue = bounds;
            rigData.ApplyModifiedPropertiesWithoutUndo();
            rig.transform.position = start.transform.position;

            // The party starts at the default spawn (scenes opened directly, and tests).
            var party = UnityEngine.Object.FindAnyObjectByType<PartyController>();
            var members = new SerializedObject(party).FindProperty("members");
            for (var i = 0; i < members.arraySize; i++)
            {
                var member = (Component)members.GetArrayElementAtIndex(i).objectReferenceValue;
                var offset = (start.transform.right * (i % 2 == 0 ? -0.6f : 0.6f)) - (start.transform.forward * (0.9f * (i / 2)));
                member.transform.position = start.transform.position + offset;
                member.transform.rotation = start.transform.rotation;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Built {ScenePath(name)}");
        }

        private static void AddToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            foreach (var name in new[] { "Silverdell", "Mine_UpperWorkings", "Mine_DeepWorks", "Mine_Breach", SceneNames.Opening, SceneNames.Chapel, SceneNames.BurntMill })
            {
                var path = ScenePath(name);
                if (scenes.All(s => s.path != path))
                {
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void SetLighting(Color sunColor, float sunIntensity, Vector3 sunAngles, Color sky, Color equator, Color ground, Color? fog = null, float fogDensity = 0f)
        {
            var sun = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include).First(l => l.type == LightType.Directional);
            sun.color = sunColor;
            sun.intensity = sunIntensity;
            sun.transform.rotation = Quaternion.Euler(sunAngles);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            // T-2: recompute the ambient probe from these colors now; otherwise a batch-mode build keeps the template's.
            DynamicGI.UpdateEnvironment();
            RenderSettings.fog = fog.HasValue;
            if (fog.HasValue)
            {
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = fog.Value;
                RenderSettings.fogDensity = fogDensity;
            }

            var camera = UnityEngine.Object.FindAnyObjectByType<IsometricCameraRig>().GetComponentInChildren<Camera>();
            camera.backgroundColor = fog ?? new Color(0.03f, 0.03f, 0.05f);
            Backdrop(fog);
        }

        /// <summary>
        /// P-4 fix 23: a wide dark ground under every level, so its edges fade into dark earth and fog instead of
        /// showing the empty void. It has no collider, so it adds nothing to the NavMesh and can't be clicked.
        /// </summary>
        private static void Backdrop(Color? fog)
        {
            var tint = fog.HasValue ? Color.Lerp(fog.Value, Color.black, 0.7f) : new Color(0.02f, 0.02f, 0.03f);
            var plane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plane.name = "Backdrop";
            UnityEngine.Object.DestroyImmediate(plane.GetComponent<Collider>());
            plane.transform.SetPositionAndRotation(new Vector3(0f, -0.35f, 0f), Quaternion.Euler(90f, 0f, 0f));
            plane.transform.localScale = new Vector3(600f, 600f, 1f);
            var renderer = plane.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Mat("Backdrop " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, tint);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>
        /// Z-4: solid dark ground under part of a level (a mine under a lit yard), just above the backdrop and below
        /// the floors. No collider, so it adds nothing to the NavMesh and can't be clicked.
        /// </summary>
        private static GameObject DarkGround(GameObject parent, string name, Rect area)
        {
            var plane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plane.name = name;
            UnityEngine.Object.DestroyImmediate(plane.GetComponent<Collider>());
            plane.transform.SetParent(parent.transform, false);
            plane.transform.SetPositionAndRotation(new Vector3(area.center.x, -0.3f, area.center.y), Quaternion.Euler(90f, 0f, 0f));
            plane.transform.localScale = new Vector3(area.width, area.height, 1f);
            var renderer = plane.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Mat("Dark Ground", new Color(0.02f, 0.02f, 0.03f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return plane;
        }

        // ---- Building blocks ----

        private static GameObject Root(string name) => new GameObject(name);

        private static GameObject Box(GameObject parent, string name, Vector3 center, Vector3 size, Material material, float yaw = 0f)
        {
            var box = TestMovementSceneBuilder.Box(parent, name, center, size, material);
            box.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            MakeFadeableIfTall(box, center.y + (size.y / 2f));
            return box;
        }

        private static GameObject Cylinder(GameObject parent, string name, Vector3 center, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            TestMovementSceneBuilder.Place(go, parent, name, center, scale, material);
            MakeFadeableIfTall(go, center.y + scale.y);
            return go;
        }

        /// <summary>T-1: pieces reaching above head height (walls, buildings, roofs) fade when they hide the party.</summary>
        private static void MakeFadeableIfTall(GameObject go, float top)
        {
            if (top >= FadeableHeight && go.GetComponent<Fadeable>() == null)
            {
                go.AddComponent<Fadeable>();
            }
        }

        /// <summary>
        /// T-1: a patch of difficult terrain for fights (A-3), with a visible surface: rubble, mud or flood water.
        /// Sizes are world units; tags say what it's made of (Rock Runner ignores stone and rubble).
        /// </summary>
        private static DifficultTerrainZone Terrain(GameObject parent, string name, Vector3 center, Vector2 size, bool greater, Material surface, params string[] tags)
        {
            var zone = new GameObject("Terrain " + name).AddComponent<DifficultTerrainZone>();
            zone.transform.SetParent(parent.transform, false);
            zone.transform.position = center;
            zone.Size = size;
            zone.Greater = greater;
            zone.Tags.AddRange(tags);
            if (surface != null)
            {
                var patch = Strip(zone.gameObject, name + " Surface", new Rect(center.x - (size.x / 2f), center.z - (size.y / 2f), size.x, size.y), surface, greater ? 0.1f : 0.06f);
                patch.transform.SetParent(zone.transform, true);
            }

            return zone;
        }

        /// <summary>A flat floor piece whose top is at y = 0.</summary>
        private static GameObject Floor(GameObject parent, string name, Rect rect, Material material)
        {
            return Box(parent, name, new Vector3(rect.center.x, -0.25f, rect.center.y), new Vector3(rect.width, 0.5f, rect.height), material);
        }

        /// <summary>A decal-like strip (a road, water) just above the ground, with no collider.</summary>
        private static GameObject Strip(GameObject parent, string name, Rect rect, Material material, float height = 0.02f)
        {
            var strip = Box(parent, name, new Vector3(rect.center.x, height / 2f, rect.center.y), new Vector3(rect.width, height, rect.height), material);
            UnityEngine.Object.DestroyImmediate(strip.GetComponent<Collider>());
            return strip;
        }

        /// <summary>
        /// Rock walls around a set of floor rectangles: every grid cell outside the floors that touches one gets a
        /// rock block, so any layout of rooms and corridors is closed in. The blocks are marked not walkable.
        /// </summary>
        private static void WallsAround(GameObject parent, IList<Rect> floors, Material material, params string[] kitWalls)
        {
            var walls = new GameObject("Walls");
            walls.transform.SetParent(parent.transform, false);
            var modifier = walls.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1;

            var xMin = floors.Min(f => f.xMin) - CellSize;
            var xMax = floors.Max(f => f.xMax) + CellSize;
            var zMin = floors.Min(f => f.yMin) - CellSize;
            var zMax = floors.Max(f => f.yMax) + CellSize;
            bool Open(float x, float z) => floors.Any(f => f.Contains(new Vector2(x, z)));
            var count = 0;
            for (var x = xMin + (CellSize / 2f); x < xMax; x += CellSize)
            {
                for (var z = zMin + (CellSize / 2f); z < zMax; z += CellSize)
                {
                    if (Open(x, z))
                    {
                        continue;
                    }

                    var touches = false;
                    for (var dx = -1; dx <= 1 && !touches; dx++)
                    {
                        for (var dz = -1; dz <= 1 && !touches; dz++)
                        {
                            touches = Open(x + (dx * CellSize), z + (dz * CellSize));
                        }
                    }

                    if (touches)
                    {
                        // A little height variety reads as rough rock rather than a tiled wall.
                        var height = WallHeight + (Mathf.PerlinNoise(x * 0.37f, z * 0.37f) * 1.2f);
                        var rock = Box(walls, $"Rock {count++}", new Vector3(x, height / 2f, z), new Vector3(CellSize, height, CellSize), material);
                        if (kitWalls.Length > 0)
                        {
                            // T-2: the block keeps blocking; a kit rock chunk (or Elder masonry) is what you see.
                            var kitName = kitWalls[(int)(Hash(x, z) * kitWalls.Length) % kitWalls.Length];
                            var spread = kitName.StartsWith("elder") ? 1f : 0.8f;
                            var yaw = kitName.StartsWith("elder") ? 0f : Hash(z, x) * 360f;
                            var art = Dress(rock, kitName, new Vector3(x, 0f, z), yaw, new Vector3(spread, 1f, spread));
                            var tall = art.GetComponentInChildren<Renderer>().bounds.max.y;
                            art.transform.localScale = new Vector3(spread, (height + 0.6f) / tall, spread);
                        }
                    }
                }
            }
        }

        /// <summary>A world-space label floating above a place, turned to face the fixed isometric camera.</summary>
        private static void Label(GameObject parent, string text, Vector3 at, float size = 1f, Color? color = null)
        {
            var label = new GameObject("Label " + text);
            label.transform.SetParent(parent.transform, false);
            label.transform.position = at;
            var rig = new SerializedObject(UnityEngine.Object.FindAnyObjectByType<IsometricCameraRig>());
            label.transform.rotation = Quaternion.Euler(rig.FindProperty("pitch").floatValue, rig.FindProperty("yaw").floatValue, 0f);
            var mesh = label.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.font = font;
            mesh.text = text;
            mesh.fontSize = 64;
            mesh.characterSize = 0.06f * size;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color ?? new Color(0.95f, 0.9f, 0.75f);
            label.GetComponent<MeshRenderer>().sharedMaterial = font.material;

            // P-4 fix 21: build and test labels are for developers only.
            label.AddComponent<DevOnly>();
        }

        /// <summary>
        /// Z-1 (R5-4, D17): a developer label over a place, plus the name players see when they point at the place: a
        /// trigger box on the ground under the label (text in brackets is left off the player's name).
        /// </summary>
        private static void PlaceLabel(GameObject parent, string text, Vector3 at, float size = 1f, float footprint = 8f, bool lockedDoor = false)
        {
            Label(parent, text, at, size);
            var cut = text.IndexOf(" (", StringComparison.Ordinal);
            var name = cut > 0 ? text.Substring(0, cut) : text;
            var box = new GameObject("Place " + name);
            box.transform.SetParent(parent.transform, false);
            box.transform.position = new Vector3(at.x, 2.5f, at.z);
            box.AddComponent<BoxCollider>().size = new Vector3(footprint, 5f, footprint);
            var place = box.AddComponent<PlaceName>();
            place.Set(name);
            if (lockedDoor)
            {
                // Z-4 (R5-21): no interior yet: a click on the building says its door is locked.
                place.SetClosed(PlaceName.LockedDoor(name));
            }
        }

        /// <summary>Z-1 (R5-4): makes a signpost readable: pointing at it or clicking it shows <paramref name="text"/>.</summary>
        private static void Sign(GameObject post, string name, string text)
        {
            if (post == null)
            {
                return;
            }

            if (post.GetComponent<Collider>() == null)
            {
                var box = post.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 1.2f, 0f);
                box.size = new Vector3(1.2f, 2.4f, 1.2f);
            }

            post.AddComponent<Interactable>().MakeSign(name, text);
        }

        private static SpawnPoint Spawn(GameObject parent, string id, Vector3 at, float yaw)
        {
            var spawn = new GameObject("Spawn " + id).AddComponent<SpawnPoint>();
            spawn.transform.SetParent(parent.transform, false);
            spawn.transform.position = at;
            spawn.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            spawn.Id = id;
            return spawn;
        }

        /// <summary>A way to another scene: a clickable marker with a label.</summary>
        private static GameObject Exit(GameObject parent, string label, Vector3 at, Vector3 size, string scene, string spawn, Material material)
        {
            var exit = Box(parent, "Exit " + label, at, size, material);
            exit.GetComponent<Collider>().isTrigger = true;
            // Z-4 (R5-25): a way out never fades with the cut-away wall it stands in: a faded door couldn't be seen, and
            // a click went straight through it (the chapel's door, in the wall nearest the camera).
            var fadeable = exit.GetComponent<Fadeable>();
            if (fadeable != null)
            {
                UnityEngine.Object.DestroyImmediate(fadeable);
            }

            var interactable = exit.AddComponent<Interactable>();
            var data = new SerializedObject(interactable);
            data.FindProperty("kind").enumValueIndex = (int)InteractableKind.Exit;
            data.FindProperty("displayName").stringValue = label;
            data.FindProperty("targetScene").stringValue = scene;
            data.FindProperty("targetSpawn").stringValue = spawn;
            data.ApplyModifiedPropertiesWithoutUndo();
            Label(parent, label + " (click to go)", at + new Vector3(0f, size.y + 1.2f, 0f), 0.8f, new Color(0.6f, 0.95f, 0.7f));
            return exit;
        }

        /// <summary>A placeholder person to talk to: a capsule, a name label and a Talk interactable.</summary>
        private static GameObject Person(GameObject parent, string name, Vector3 at, string yarnNode, Color color)
        {
            var figure = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            TestMovementSceneBuilder.Place(figure, parent, name, at + new Vector3(0f, 1f, 0f), new Vector3(0.8f, 1f, 0.8f), Mat("Person " + name, color));
            TestMovementSceneBuilder.Interactable(figure, InteractableKind.Talk, name, new string[0], yarnNode);
            Label(figure, name, at + new Vector3(0f, 2.8f, 0f), 0.7f);
            DressPerson(figure, name, color);

            // P-4 fix 25: the party walks round a person standing still instead of ending up inside them.
            var obstacle = figure.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Capsule;
            obstacle.radius = 0.45f;
            obstacle.height = 2f;
            obstacle.center = Vector3.zero;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
            return figure;
        }

        /// <summary>A person placed now who appears only once a story flag says they've arrived.</summary>
        private static void LatePerson(GameObject parent, string name, Vector3 at, string yarnNode, Color color, string flagId)
        {
            var gate = new GameObject($"{name} (from {flagId})").AddComponent<FlagGate>();
            gate.transform.SetParent(parent.transform, false);
            gate.FlagId = flagId;
            gate.ShowWhen = true;
            Person(gate.gameObject, name, at, yarnNode, color);
        }

        /// <summary>An encounter: a marker with one figure per creature, set out around a point.</summary>
        private static EncounterMarker Encounter(string encounterId, Vector3 at, bool dormant, params string[] creatureIds)
        {
            var root = new GameObject(encounterId);
            root.transform.position = at;
            var marker = root.AddComponent<EncounterMarker>();
            marker.EncounterId = encounterId;
            marker.Dormant = dormant;
            var combat = UnityEngine.Object.FindAnyObjectByType<CombatController>();
            var data = new SerializedObject(combat);
            var array = data.FindProperty("combatants");
            for (var i = 0; i < creatureIds.Length; i++)
            {
                var angle = i * 2.1f;
                var spot = at + (new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (i == 0 ? 0f : 1.6f));
                var view = Figure(root, creatureIds[i], spot);
                array.arraySize++;
                array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = view;
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            if (!dormant)
            {
                Label(root, Crpg.Unity.Content.ContentSource.Registry.Get<Crpg.Data.EncounterData>(encounterId).Name, at + new Vector3(0f, 3.2f, 0f), 0.6f, new Color(1f, 0.55f, 0.45f));
            }

            return marker;
        }

        private static CombatantView Figure(GameObject parent, string creatureId, Vector3 at)
        {
            var creature = Crpg.Unity.Content.ContentSource.Registry.Get<Crpg.Data.CreatureData>(creatureId);
            var small = creature.Size == "tiny" || creature.Size == "small";
            var color = EnemyColor(creatureId);
            var figure = new GameObject(creature.Name);
            figure.transform.SetParent(parent.transform, false);
            figure.transform.position = at;
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            var height = small ? 0.4f : 0.9f;
            TestMovementSceneBuilder.Place(body, figure, "Body", Vector3.zero, new Vector3(small ? 0.6f : 0.8f, height, small ? 0.6f : 0.8f), Mat("Enemy " + creatureId, color));
            body.transform.localPosition = new Vector3(0f, height, 0f);
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            TestMovementSceneBuilder.Place(ring, figure, "Turn Ring", Vector3.zero, new Vector3(1f, 0.01f, 1f), Mat("Enemy Ring", new Color(0.95f, 0.3f, 0.25f)));
            ring.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            UnityEngine.Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.SetActive(false);
            var agent = figure.AddComponent<NavMeshAgent>();
            agent.radius = small ? 0.3f : 0.4f;
            agent.height = height * 2f;
            agent.speed = 3.5f;
            agent.angularSpeed = 720f;
            agent.acceleration = 20f;
            agent.stoppingDistance = 0.05f;
            DressCreature(figure, body, creatureId);
            return TestMovementSceneBuilder.AddView(figure, creatureId, CombatSide.Enemies, color, body, ring);
        }

        private static Color EnemyColor(string creatureId)
        {
            if (creatureId.Contains("hollow-banner") || creatureId.Contains("vettel"))
            {
                return new Color(0.45f, 0.18f, 0.16f);
            }

            if (creatureId.Contains("vigil"))
            {
                return new Color(0.55f, 0.75f, 0.85f);
            }

            if (creatureId.Contains("touched"))
            {
                return new Color(0.42f, 0.22f, 0.5f);
            }

            return new Color(0.36f, 0.31f, 0.26f);
        }

        /// <summary>A light source the party can see by: a point light plus a dim light zone around it.</summary>
        private static void Lamp(GameObject parent, string name, Vector3 at, Color color, float range, string zoneLight = "dim")
        {
            // T-2: a kit lantern post (its own light taken out: the lamp's light below is the one that counts). Glows
            // placed under the floor (a campfire, a ward stone) have no post.
            if (at.y >= 0f)
            {
                var post = Decor(parent, "lantern_post", name, at, 0f);
                foreach (var own in post.GetComponentsInChildren<Light>())
                {
                    UnityEngine.Object.DestroyImmediate(own.gameObject);
                }
            }
            var light = new GameObject(name + " Light").AddComponent<Light>();
            light.transform.SetParent(parent.transform, false);
            light.transform.position = at + new Vector3(0f, 1.6f, 0f);
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = 2.5f;
            light.shadows = LightShadows.Soft;
            light.gameObject.AddComponent<LightFlicker>();
            var zone = new GameObject(name + " Zone").AddComponent<LightZone>();
            zone.transform.SetParent(parent.transform, false);
            zone.transform.position = at;
            var data = new SerializedObject(zone);
            data.FindProperty("light").stringValue = zoneLight;
            data.FindProperty("size").vector3Value = new Vector3(range, 6f, range);
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// U-3: a light for the eye only (no light zone, no post): it makes a place readable without changing what the
        /// rules say the party can see.
        /// </summary>
        private static Light Glow(GameObject parent, string name, Vector3 at, Color color, float range, float intensity = 1.6f, bool shadows = false)
        {
            var light = new GameObject(name + " Glow").AddComponent<Light>();
            light.transform.SetParent(parent.transform, false);
            light.transform.position = at;
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return light;
        }

        private static void Area(GameObject parent, string areaId, Vector3 center, Vector3 size)
        {
            var zone = new GameObject("Area " + areaId).AddComponent<AreaZone>();
            zone.transform.SetParent(parent.transform, false);
            zone.transform.position = center;
            var data = new SerializedObject(zone);
            data.FindProperty("areaId").stringValue = areaId;
            data.FindProperty("size").vector3Value = size;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>T-2: a kit rubble heap where a tunnel fell in. It blocks, as the old greybox blocks did; more pieces, bigger heap.</summary>
        private static void Rubble(GameObject parent, string name, Vector3 at, int pieces)
        {
            Kit(parent, pieces <= 4 ? "rubble_medium" : "rubble_large", name, at, Hash(at.x, at.z) * 360f);
        }

        /// <summary>
        /// CC-1.3: a floor or wall surface. The Blender 2 library's material of the same name (Blender2Surfaces: real
        /// rock, silt, stone, laid in world metres) when it is on this computer, otherwise the flat greybox material.
        /// </summary>
        private static Material Surface(string name, Color color, float smoothness = 0.15f)
        {
            var library = Blender2Ground.Surface(name);
            return library != null ? library : Mat(name, color, smoothness);
        }

        private static Material Mat(string name, Color color, float smoothness = 0.15f, Color? emission = null)
        {
            var path = $"{AssetFolder}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find(WorldShader);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            // T-1: every greybox material uses the painted world shader (it fades by dithering). Primitive meshes
            // have no vertex colors, so those are off; only wet or polished surfaces get a sheen.
            material.shader = shader;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_VertexColors", 0f);
            material.DisableKeyword("_VERTEX_COLORS");
            material.SetFloat("_Smoothness", smoothness >= 0.5f ? smoothness : 0f);
            material.SetColor("_EmissionColor", emission ?? Color.black);

            EditorUtility.SetDirty(material);
            // CC-1: while the lit look is live, the material is turned into its lit form here (ArtLookConverter).
            Art.ArtLookConverter.Finish(material);
            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
