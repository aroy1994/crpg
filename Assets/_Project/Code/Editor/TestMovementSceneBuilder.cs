using System;
using System.IO;
using System.Collections.Generic;
using Crpg.Game.Combat;
using Crpg.UI.Combat;
using Crpg.UI.Party;
using Crpg.Unity.World;
using Crpg.Unity.Combat;
using Crpg.Unity.Movement;
using Crpg.Unity.Dialogue;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Yarn.Unity;

namespace Crpg.Editor
{
    /// <summary>
    /// Builds the M1 movement test scene from code, so it can be rebuilt any time (CRPG ▸ Build Test Movement
    /// Scene) instead of being hand-edited. Placeholder primitives only. 1 unit = 5 ft, so the 1.5-unit doorway
    /// is 7.5 ft wide and a character's 1-unit footprint is a 5-ft space.
    /// </summary>
    public static partial class TestMovementSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";
        private const string AssetFolder = "Assets/_Project/Scenes/Test_Movement";
        private const string NavMeshPath = AssetFolder + "/NavMesh-Environment.asset";
        private const string YarnProjectPath = "Assets/_Project/Dialogue/Crpg.yarnproject";

        [MenuItem("CRPG/Build Test Movement Scene")]
        public static void Build()
        {
            EnsureFolder(AssetFolder);
            EnsureFolder(AssetFolder + "/Materials");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetUpLighting();
            var environment = BuildEnvironment();
            BuildCellarGeometry(environment);
            BakeNavMesh(environment);
            var marker = BuildMarker();
            var rig = BuildCameraRig(out var viewCamera);
            var views = new List<CombatantView>();
            var partyController = BuildParty(viewCamera, rig, marker, views);
            BuildEnemies(views);
            MarkEncounter();
            BuildCombat(viewCamera, rig, partyController, views);
            BuildDialogue();
            BuildCellarContent();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"Built {ScenePath}");
        }

        /// <summary>For batch mode: Unity.exe -batchmode -executeMethod Crpg.Editor.TestMovementSceneBuilder.BuildFromCommandLine</summary>
        public static void BuildFromCommandLine()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// 4-5: adds the dialogue runner and the test gate sergeant to the existing scene (if they aren't there yet),
        /// without rebuilding the rest. Batch mode: -executeMethod Crpg.Editor.TestMovementSceneBuilder.AddDialogueFromCommandLine
        /// </summary>
        [MenuItem("CRPG/Add Dialogue To Test Movement Scene")]
        public static void AddDialogue()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (UnityEngine.Object.FindAnyObjectByType<DialogueController>() == null)
            {
                BuildDialogue();
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"Added dialogue to {ScenePath}");
            }
        }

        public static void AddDialogueFromCommandLine()
        {
            try
            {
                AddDialogue();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// 4-8: makes the north-room cutthroats the encounter.test-bandits encounter (if they aren't one yet), without
        /// rebuilding the rest. Batch mode: -executeMethod Crpg.Editor.TestMovementSceneBuilder.AddEncounterFromCommandLine
        /// </summary>
        [MenuItem("CRPG/Add Encounter To Test Movement Scene")]
        public static void AddEncounter()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (UnityEngine.Object.FindAnyObjectByType<EncounterMarker>() == null)
            {
                MarkEncounter();
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"Added the encounter marker to {ScenePath}");
            }
        }

        public static void AddEncounterFromCommandLine()
        {
            try
            {
                AddEncounter();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static void MarkEncounter()
        {
            var enemies = GameObject.Find("Enemies") ?? throw new InvalidOperationException("No Enemies object in the scene.");
            var marker = enemies.AddComponent<EncounterMarker>();
            var data = new SerializedObject(marker);
            data.FindProperty("encounterId").stringValue = "encounter.test-bandits";
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The Yarn dialogue runner (its variables kept in the party's save state) and a test NPC to talk to.</summary>
        private static void BuildDialogue()
        {
            var project = AssetDatabase.LoadAssetAtPath<YarnProject>(YarnProjectPath);
            if (project == null)
            {
                throw new InvalidOperationException($"No compiled Yarn project at {YarnProjectPath}.");
            }

            var root = new GameObject("Dialogue");
            var runner = root.AddComponent<DialogueRunner>();
            var storage = root.AddComponent<PartyVariableStorage>();
            root.AddComponent<DialogueController>();
            var data = new SerializedObject(runner);
            data.FindProperty("yarnProject").objectReferenceValue = project;
            data.FindProperty("variableStorage").objectReferenceValue = storage;
            data.ApplyModifiedPropertiesWithoutUndo();

            // A clearly-test NPC by the south room's east side, where the party can reach them from the start.
            var npcs = new GameObject("NPCs");
            var sergeant = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Place(sergeant, npcs, "Sergeant Marsh (test)", new Vector3(3.5f, 0.75f, -14f), new Vector3(0.8f, 0.75f, 0.8f), Mat("Gate Sergeant", new Color(0.36f, 0.42f, 0.5f)));
            Interactable(sergeant, InteractableKind.Talk, "Sergeant Marsh", new string[0], "GateSergeant");
            var obstacle = sergeant.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Capsule;
            obstacle.carving = true;
        }

        private static void SetUpLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.58f, 0.66f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.38f, 0.40f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.19f, 0.18f);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static GameObject BuildEnvironment()
        {
            var root = new GameObject("Environment");
            var groundMat = Mat("Ground", new Color(0.33f, 0.38f, 0.28f));
            var wallMat = Mat("Wall", new Color(0.52f, 0.5f, 0.47f));
            var propMat = Mat("Obstacle", new Color(0.45f, 0.33f, 0.24f));
            var raisedMat = Mat("Platform", new Color(0.4f, 0.42f, 0.48f));

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Place(ground, root, "Ground", Vector3.zero, new Vector3(4f, 1f, 4f), groundMat);

            // Outer walls around the 40 x 40 area.
            Box(root, "Wall North", new Vector3(0f, 1f, 20f), new Vector3(40.5f, 2f, 0.5f), wallMat);
            Box(root, "Wall South", new Vector3(0f, 1f, -20f), new Vector3(40.5f, 2f, 0.5f), wallMat);
            Box(root, "Wall East", new Vector3(20f, 1f, 0f), new Vector3(0.5f, 2f, 40f), wallMat);
            Box(root, "Wall West", new Vector3(-20f, 1f, 0f), new Vector3(0.5f, 2f, 40f), wallMat);

            // Dividing wall with a narrow doorway (1.5 units = 7.5 ft) centred at x = -4.
            Box(root, "Divider West", new Vector3(-12.375f, 1f, 4f), new Vector3(15.25f, 2f, 0.5f), wallMat);
            Box(root, "Divider East", new Vector3(8.375f, 1f, 4f), new Vector3(23.25f, 2f, 0.5f), wallMat);

            // Obstacles in the south room.
            Box(root, "Crates", new Vector3(-9f, 1f, -4f), new Vector3(3f, 2f, 2f), propMat);
            Box(root, "Long Table", new Vector3(3f, 0.5f, -8f), new Vector3(1.5f, 1f, 5f), propMat);
            Box(root, "Low Wall", new Vector3(9f, 0.5f, -13f), new Vector3(5f, 1f, 0.6f), propMat);
            Cylinder(root, "Pillar South", new Vector3(-2f, 1f, -14f), new Vector3(2f, 1f, 2f), wallMat);

            // North room: a ramp up to a raised platform, and some pillars.
            Box(root, "Platform", new Vector3(11f, 0.75f, 13f), new Vector3(6f, 1.5f, 6f), raisedMat);
            var rampAngle = Mathf.Atan2(1.5f, 6f) * Mathf.Rad2Deg;
            var ramp = Box(root, "Ramp", new Vector3(5f, 0.65f, 13f), new Vector3(6.25f, 0.2f, 3f), raisedMat);
            ramp.transform.rotation = Quaternion.Euler(0f, 0f, rampAngle);
            Cylinder(root, "Pillar North 1", new Vector3(-10f, 1f, 12f), new Vector3(1.5f, 1f, 1.5f), wallMat);
            Cylinder(root, "Pillar North 2", new Vector3(-5f, 1f, 15f), new Vector3(1.5f, 1f, 1.5f), wallMat);
            Box(root, "Statue Base", new Vector3(-12f, 0.5f, 8f), new Vector3(2f, 1f, 2f), propMat);

            // M3: the party stash chest and a merchant's stall, west of where the party starts.
            var chest = Box(root, "Stash Chest", new Vector3(-8.5f, 0.4f, -11f), new Vector3(1.4f, 0.8f, 0.9f), Mat("Chest", new Color(0.42f, 0.27f, 0.14f)));
            Interactable(chest, InteractableKind.Stash, "Party Stash", new string[0]);
            Box(root, "Merchant Counter", new Vector3(-13f, 0.5f, -12f), new Vector3(3f, 1f, 1f), propMat);
            var merchant = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Place(merchant, root, "Merchant", new Vector3(-13f, 0.75f, -13.3f), new Vector3(0.8f, 0.75f, 0.8f), Mat("Merchant", new Color(0.55f, 0.42f, 0.2f)));
            Interactable(merchant, InteractableKind.Merchant, "Hesketh's Wares", MerchantStock);

            return root;
        }

        /// <summary>What the test merchant sells: basic level 0–1 arms, armor and supplies, plus a raw material to test full-price selling.</summary>
        private static readonly string[] MerchantStock =
        {
            "item.dagger", "item.club", "item.staff", "item.mace", "item.spear", "item.shortsword", "item.rapier",
            "item.longsword", "item.warhammer", "item.battle-axe", "item.greatsword", "item.sling", "item.shortbow",
            "item.crossbow", "item.arrows", "item.bolts", "item.padded-armor", "item.leather-armor",
            "item.studded-leather-armor", "item.hide-armor", "item.chain-mail", "item.scale-mail", "item.wooden-shield",
            "item.steel-shield", "item.minor-healing-potion", "item.healers-toolkit", "item.rope", "item.torch",
            "item.bedroll", "item.silver-chunk",
        };

        internal static void Interactable(GameObject go, InteractableKind kind, string displayName, string[] stock, string yarnNode = "", string merchantId = "")
        {
            var interactable = go.AddComponent<Interactable>();
            var data = new SerializedObject(interactable);
            data.FindProperty("kind").enumValueIndex = (int)kind;
            data.FindProperty("displayName").stringValue = displayName;
            data.FindProperty("yarnNode").stringValue = yarnNode;
            data.FindProperty("merchantId").stringValue = merchantId;
            var array = data.FindProperty("stockItemIds");
            array.arraySize = stock.Length;
            for (var i = 0; i < stock.Length; i++)
            {
                array.GetArrayElementAtIndex(i).stringValue = stock[i];
            }

            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BakeNavMesh(GameObject environment)
        {
            var surface = environment.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            AssetDatabase.DeleteAsset(NavMeshPath);
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
        }

        private static GameObject BuildMarker()
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Place(marker, null, "Destination Marker", Vector3.zero, new Vector3(0.7f, 0.01f, 0.7f), Mat("Marker", new Color(1f, 0.85f, 0.2f)));
            UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.SetActive(false);
            return marker;
        }

        private static IsometricCameraRig BuildCameraRig(out Camera viewCamera)
        {
            var rigObject = new GameObject("Camera Rig");
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetParent(rigObject.transform, false);
            viewCamera = cameraObject.AddComponent<Camera>();
            viewCamera.clearFlags = CameraClearFlags.SolidColor;
            viewCamera.backgroundColor = new Color(0.12f, 0.13f, 0.16f);
            viewCamera.fieldOfView = 40f;
            viewCamera.farClipPlane = 200f;
            cameraObject.AddComponent<AudioListener>();

            var rig = rigObject.AddComponent<IsometricCameraRig>();
            SetReference(rig, "viewCamera", viewCamera);
            return rig;
        }

        private static PartyController BuildParty(Camera viewCamera, IsometricCameraRig rig, GameObject marker, List<CombatantView> views)
        {
            var partyRoot = new GameObject("Party");
            var controller = partyRoot.AddComponent<PartyController>();
            var ringMat = Mat("Selection Ring", new Color(0.9f, 0.95f, 1f));
            var party = new (string name, string buildId, Color color, Vector3 position)[]
            {
                ("Hero", "build.hero", new Color(0.2f, 0.45f, 0.9f), new Vector3(-4f, 0f, -10f)),
                ("Wren", "build.wren-ashby", new Color(0.85f, 0.25f, 0.2f), new Vector3(-5f, 0f, -11.5f)),
                ("Tobs", "build.tobs", new Color(0.25f, 0.7f, 0.3f), new Vector3(-3f, 0f, -11.5f)),
                ("Vance", "build.vance", new Color(0.9f, 0.8f, 0.2f), new Vector3(-4f, 0f, -13f)),
            };

            var members = new PartyMember[party.Length];
            for (var slot = 0; slot < party.Length; slot++)
            {
                var (name, buildId, color, position) = party[slot];
                var root = new GameObject(name);
                root.transform.SetParent(partyRoot.transform, false);
                root.transform.position = position;

                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Place(body, root, "Body", new Vector3(0f, 0.75f, 0f), new Vector3(1f, 0.75f, 1f), Mat("Member " + name, color));
                body.transform.localPosition = new Vector3(0f, 0.75f, 0f);

                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Place(ring, root, "Selection Ring", Vector3.zero, new Vector3(1.3f, 0.01f, 1.3f), ringMat);
                ring.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                UnityEngine.Object.DestroyImmediate(ring.GetComponent<Collider>());
                ring.SetActive(false);

                var agent = root.AddComponent<NavMeshAgent>();
                agent.radius = 0.4f; // a little under the 5-ft space so adjacent creatures can stand side by side
                agent.height = 1.5f;
                agent.baseOffset = 0f;
                agent.speed = 3.5f;
                agent.angularSpeed = 720f;
                // QB-10: 20 stopped a running member in a sixth of a second (a jolt the run-to-idle blend couldn't hide);
                // 14 brakes over about half a metre, so the party slows into its places.
                agent.acceleration = 14f;
                agent.stoppingDistance = 0.05f;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
                agent.avoidancePriority = 40 + slot;

                var member = root.AddComponent<PartyMember>();
                var serialized = new SerializedObject(member);
                serialized.FindProperty("slot").intValue = slot;
                serialized.FindProperty("displayName").stringValue = slot == 0 ? "Hero (main character)" : name;
                serialized.FindProperty("selectionRing").objectReferenceValue = ring;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                members[slot] = member;
                views.Add(AddView(root, buildId, CombatSide.Party, color, body, ring));
            }

            var controllerData = new SerializedObject(controller);
            var array = controllerData.FindProperty("members");
            array.arraySize = members.Length;
            for (var i = 0; i < members.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = members[i];
            }

            controllerData.FindProperty("viewCamera").objectReferenceValue = viewCamera;
            controllerData.FindProperty("cameraRig").objectReferenceValue = rig;
            controllerData.FindProperty("destinationMarker").objectReferenceValue = marker;
            controllerData.ApplyModifiedPropertiesWithoutUndo();

            rig.transform.position = new Vector3(-4f, 0f, -10f);
            return controller;
        }

        /// <summary>Four Hollow Banner Cutthroats spread around the north room, beyond the doorway.</summary>
        private static void BuildEnemies(List<CombatantView> views)
        {
            var root = new GameObject("Enemies");
            var color = new Color(0.34f, 0.28f, 0.4f);
            var bodyMat = Mat("Enemy", color);
            var ringMat = Mat("Enemy Ring", new Color(0.95f, 0.3f, 0.25f));
            var spots = new[] { new Vector3(-8f, 0f, 14f), new Vector3(-1f, 0f, 16f), new Vector3(4f, 0f, 8.5f), new Vector3(-14f, 0f, 13f) };
            for (var i = 0; i < spots.Length; i++)
            {
                var enemy = new GameObject($"Cutthroat {i + 1}");
                enemy.transform.SetParent(root.transform, false);
                enemy.transform.position = spots[i];
                enemy.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Place(body, enemy, "Body", new Vector3(0f, 0.75f, 0f), new Vector3(1f, 0.75f, 1f), bodyMat);
                body.transform.localPosition = new Vector3(0f, 0.75f, 0f);

                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Place(ring, enemy, "Turn Ring", Vector3.zero, new Vector3(1.3f, 0.01f, 1.3f), ringMat);
                ring.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                UnityEngine.Object.DestroyImmediate(ring.GetComponent<Collider>());
                ring.SetActive(false);

                var agent = enemy.AddComponent<NavMeshAgent>();
                agent.radius = 0.4f;
                agent.height = 1.5f;
                agent.speed = 3.5f;
                agent.angularSpeed = 720f;
                agent.acceleration = 20f;
                agent.stoppingDistance = 0.05f;
                agent.avoidancePriority = 30 + i;

                views.Add(AddView(enemy, "creature.hollow-banner-cutthroat", CombatSide.Enemies, color, body, ring));
            }
        }

        internal static CombatantView AddView(GameObject root, string contentId, CombatSide side, Color color, GameObject body, GameObject ring)
        {
            var view = root.AddComponent<CombatantView>();
            var data = new SerializedObject(view);
            data.FindProperty("contentId").stringValue = contentId;
            data.FindProperty("side").enumValueIndex = (int)side;
            data.FindProperty("color").colorValue = color;
            data.FindProperty("body").objectReferenceValue = body.transform;
            data.FindProperty("bodyRenderer").objectReferenceValue = body.GetComponent<Renderer>();
            data.FindProperty("turnRing").objectReferenceValue = ring;
            data.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        /// <summary>The combat controller with its path and range previews, and the combat HUD.</summary>
        private static void BuildCombat(Camera viewCamera, IsometricCameraRig rig, PartyController party, List<CombatantView> views)
        {
            var root = new GameObject("Combat");
            var controller = root.AddComponent<CombatController>();
            var pathLine = Line(root, "Path Preview", 0.12f, new Color(0.4f, 0.9f, 0.45f));
            var rangeRing = Line(root, "One-Action Range", 0.06f, new Color(0.55f, 0.8f, 1f, 0.8f));
            rangeRing.loop = false;

            var data = new SerializedObject(controller);
            data.FindProperty("partyController").objectReferenceValue = party;
            data.FindProperty("cameraRig").objectReferenceValue = rig;
            data.FindProperty("viewCamera").objectReferenceValue = viewCamera;
            data.FindProperty("pathLine").objectReferenceValue = pathLine;
            data.FindProperty("rangeRing").objectReferenceValue = rangeRing;
            var array = data.FindProperty("combatants");
            array.arraySize = views.Count;
            for (var i = 0; i < views.Count; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = views[i];
            }

            data.ApplyModifiedPropertiesWithoutUndo();

            var hud = root.AddComponent<CombatHud>();
            hud.SceneHint = CombatHud.TestSceneHint;
            SetReference(hud, "controller", controller);

            // M3: character sheet, inventory, stash, merchant and loot windows (UI Toolkit).
            var screensObject = new GameObject("Party Screens");
            MenuScenesBuilder.AddDocument(screensObject, MenuScenesBuilder.EnsurePanelSettings());
            var screens = screensObject.AddComponent<PartyScreens>();
            SetReference(screens, "combat", controller);
            SetReference(screens, "partyController", party);
            SetReference(screens, "viewCamera", viewCamera);
        }

        private static LineRenderer Line(GameObject parent, string name, float width, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.widthMultiplier = width;
            line.positionCount = 0;
            line.startColor = color;
            line.endColor = color;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = UnlitMat("Preview Line", Color.white);
            line.enabled = false;
            return line;
        }

        /// <summary>Unlit, vertex-coloured material for preview lines (falls back if the URP shader is missing).</summary>
        private static Material UnlitMat(string name, Color color)
        {
            var path = $"{AssetFolder}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static GameObject Box(GameObject parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Place(box, parent, name, position, size, material);
            return box;
        }

        internal static void Cylinder(GameObject parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            Place(GameObject.CreatePrimitive(PrimitiveType.Cylinder), parent, name, position, scale, material);
        }

        internal static void Place(GameObject go, GameObject parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            go.name = name;
            if (parent != null)
            {
                go.transform.SetParent(parent.transform, false);
            }

            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static Material Mat(string name, Color color)
        {
            var path = $"{AssetFolder}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static void SetReference(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
