using System;
using System.IO;
using Crpg.Unity.Movement;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Crpg.Editor
{
    /// <summary>
    /// Builds the M1 movement test scene from code, so it can be rebuilt any time (CRPG ▸ Build Test Movement
    /// Scene) instead of being hand-edited. Placeholder primitives only. 1 unit = 5 ft, so the 1.5-unit doorway
    /// is 7.5 ft wide and a character's 1-unit footprint is a 5-ft space.
    /// </summary>
    public static class TestMovementSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";
        private const string AssetFolder = "Assets/_Project/Scenes/Test_Movement";
        private const string NavMeshPath = AssetFolder + "/NavMesh-Environment.asset";

        [MenuItem("CRPG/Build Test Movement Scene")]
        public static void Build()
        {
            EnsureFolder(AssetFolder);
            EnsureFolder(AssetFolder + "/Materials");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetUpLighting();
            var environment = BuildEnvironment();
            BakeNavMesh(environment);
            var marker = BuildMarker();
            var rig = BuildCameraRig(out var viewCamera);
            BuildParty(viewCamera, rig, marker);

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

            return root;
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

        private static void BuildParty(Camera viewCamera, IsometricCameraRig rig, GameObject marker)
        {
            var partyRoot = new GameObject("Party");
            var controller = partyRoot.AddComponent<PartyController>();
            var ringMat = Mat("Selection Ring", new Color(0.9f, 0.95f, 1f));
            var party = new (string name, Color color, Vector3 position)[]
            {
                ("Hero", new Color(0.2f, 0.45f, 0.9f), new Vector3(-4f, 0f, -10f)),
                ("Wren", new Color(0.85f, 0.25f, 0.2f), new Vector3(-5f, 0f, -11.5f)),
                ("Tobs", new Color(0.25f, 0.7f, 0.3f), new Vector3(-3f, 0f, -11.5f)),
                ("Vance", new Color(0.9f, 0.8f, 0.2f), new Vector3(-4f, 0f, -13f)),
            };

            var members = new PartyMember[party.Length];
            for (var slot = 0; slot < party.Length; slot++)
            {
                var (name, color, position) = party[slot];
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
                agent.radius = 0.5f;
                agent.height = 1.5f;
                agent.baseOffset = 0f;
                agent.speed = 3.5f;
                agent.angularSpeed = 720f;
                agent.acceleration = 20f;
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
        }

        private static GameObject Box(GameObject parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Place(box, parent, name, position, size, material);
            return box;
        }

        private static void Cylinder(GameObject parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            Place(GameObject.CreatePrimitive(PrimitiveType.Cylinder), parent, name, position, scale, material);
        }

        private static void Place(GameObject go, GameObject parent, string name, Vector3 position, Vector3 scale, Material material)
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

        private static void SetReference(UnityEngine.Object target, string property, UnityEngine.Object value)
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
