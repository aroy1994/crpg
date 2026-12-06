using System;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Exploration;
using Crpg.UI.Exploration;
using Crpg.Unity.Combat;
using Crpg.Unity.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Crpg.Editor
{
    /// <summary>
    /// M7: the test cellar east of the yard. It's dark, has a dim doorway, a spear-launcher trap on the floor, a secret
    /// door to a closet with a hidden cache (holding the key), a locked strongbox with a poisoned lock, and old bedding
    /// to rest on, where cellar rats may interrupt. Also adds the area zones, the exploration controller and the HUD.
    /// </summary>
    public static partial class TestMovementSceneBuilder
    {
        private const float CellarWest = 20f;
        private const float CellarEast = 34f;
        private const float CellarNorth = -2f;
        private const float CellarSouth = -18f;
        private const float DoorZ = -10f;

        /// <summary>Batch mode: -executeMethod Crpg.Editor.TestMovementSceneBuilder.AddCellarFromCommandLine</summary>
        [MenuItem("CRPG/Add Cellar To Test Movement Scene")]
        public static void AddCellar()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (GameObject.Find("Cellar") != null)
            {
                Debug.Log("The test scene already has the cellar.");
                return;
            }

            var environment = GameObject.Find("Environment") ?? throw new InvalidOperationException("No Environment object in the scene.");
            UnityEngine.Object.DestroyImmediate(environment.GetComponent<global::Unity.AI.Navigation.NavMeshSurface>());
            BuildCellarGeometry(environment);
            BakeNavMesh(environment);
            BuildCellarContent();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"Added the cellar to {ScenePath}");
        }

        public static void AddCellarFromCommandLine()
        {
            try
            {
                AddCellar();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Walls, floor and roof (part of the environment, so the NavMesh covers the floor).</summary>
        private static void BuildCellarGeometry(GameObject environment)
        {
            var wallMat = Mat("Cellar Wall", new Color(0.36f, 0.33f, 0.3f));
            var floorMat = Mat("Cellar Floor", new Color(0.27f, 0.25f, 0.23f));

            // A doorway in the yard's east wall: the wall becomes two pieces either side of it.
            var eastWall = environment.transform.Find("Wall East");
            const float gap = 2f;
            var northLength = 20f - (DoorZ + (gap / 2f));
            eastWall.position = new Vector3(20f, 1f, 20f - (northLength / 2f));
            eastWall.localScale = new Vector3(0.5f, 2f, northLength);
            var southLength = (DoorZ - (gap / 2f)) + 20f;
            Box(environment, "Wall East South", new Vector3(20f, 1f, -20f + (southLength / 2f)), new Vector3(0.5f, 2f, southLength), wallMat);

            var cellar = new GameObject("Cellar");
            cellar.transform.SetParent(environment.transform, false);
            var centre = new Vector3((CellarWest + CellarEast) / 2f, 0f, (CellarNorth + CellarSouth) / 2f);
            var width = CellarEast - CellarWest;
            var depth = CellarNorth - CellarSouth;
            Box(cellar, "Cellar Floor", new Vector3(centre.x, -0.05f, centre.z), new Vector3(width, 0.1f, depth), floorMat);
            Box(cellar, "Cellar Wall North", new Vector3(centre.x, 1f, CellarNorth), new Vector3(width + 0.5f, 2f, 0.5f), wallMat);
            Box(cellar, "Cellar Wall South", new Vector3(centre.x, 1f, CellarSouth), new Vector3(width + 0.5f, 2f, 0.5f), wallMat);
            Box(cellar, "Cellar Wall East", new Vector3(CellarEast, 1f, centre.z), new Vector3(0.5f, 2f, depth + 0.5f), wallMat);

            // The closet in the north-east corner, behind a wall with a secret door (the gap at z = -5).
            Box(cellar, "Closet Wall South", new Vector3(32.5f, 1f, -8f), new Vector3(3.5f, 2f, 0.5f), wallMat);
            Box(cellar, "Closet Wall West A", new Vector3(31f, 1f, -2.75f), new Vector3(0.5f, 2f, 1.5f), wallMat);
            Box(cellar, "Closet Wall West B", new Vector3(31f, 1f, -6.9f), new Vector3(0.5f, 2f, 2.2f), wallMat);

            // The roof keeps the sun out but isn't drawn, so the camera sees in; no collider, so clicks reach the floor.
            var roof = Box(cellar, "Cellar Roof", new Vector3(centre.x, 2.1f, centre.z), new Vector3(width + 0.5f, 0.2f, depth + 0.5f), wallMat);
            UnityEngine.Object.DestroyImmediate(roof.GetComponent<Collider>());
            roof.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        /// <summary>The cellar's things, the area zones, and the exploration controller and HUD.</summary>
        private static void BuildCellarContent()
        {
            var props = new GameObject("Cellar Things");
            var wallMat = Mat("Cellar Wall", new Color(0.36f, 0.33f, 0.3f));
            var trapMat = Mat("Found Trap", new Color(0.85f, 0.2f, 0.15f));
            var foundMat = Mat("Found Highlight", new Color(1f, 0.85f, 0.3f));
            var chestMat = Mat("Strongbox", new Color(0.3f, 0.22f, 0.14f));
            var beddingMat = Mat("Bedding", new Color(0.45f, 0.4f, 0.3f));

            // Areas: the yard covers everything; the cellar is dark and rats may come while resting.
            var areas = new GameObject("Areas");
            var yard = new GameObject("Area Test Grounds").AddComponent<AreaZone>();
            yard.transform.SetParent(areas.transform, false);
            yard.AreaId = "area.test-grounds";
            var cellarZone = new GameObject("Area Old Cellar").AddComponent<AreaZone>();
            cellarZone.transform.SetParent(areas.transform, false);
            cellarZone.transform.position = new Vector3((CellarWest + CellarEast) / 2f, 1f, (CellarNorth + CellarSouth) / 2f);
            cellarZone.Size = new Vector3(CellarEast - CellarWest, 4f, CellarNorth - CellarSouth);
            cellarZone.AreaId = "area.test-cellar";
            var doorway = new GameObject("Light Dim Doorway").AddComponent<LightZone>();
            doorway.transform.SetParent(areas.transform, false);
            doorway.transform.position = new Vector3(CellarWest + 1.5f, 1f, DoorZ);
            doorway.Size = new Vector3(3f, 4f, 4f);
            doorway.Light = Lights.Dim;

            // The spear launcher: a loose tile south of the way in.
            var spears = Spot(props, "Spear Launcher", new Vector3(25f, 0f, -13.5f), HiddenKind.Trap, 20, "trap.spear-launcher");
            spears.WhenFound = Marker(spears.gameObject, "Trap Plate", new Vector3(1f, 0.04f, 1f), trapMat);

            // The secret door into the closet, looking just like the wall until found.
            var door = Spot(props, "Secret Door", new Vector3(31f, 0f, -4.75f), HiddenKind.SecretDoor, 15, null);
            var slab = Box(door.gameObject, "Door Slab", new Vector3(31f, 1f, -4.65f), new Vector3(0.5f, 2f, 2.2f), wallMat);
            var obstacle = slab.AddComponent<NavMeshObstacle>();
            obstacle.carving = true;
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = Vector3.one;
            door.Door = slab;
            door.WhenFound = Marker(door.gameObject, "Found Ring", new Vector3(1.6f, 0.02f, 2.4f), foundMat, new Vector3(30.6f, 0f, -4.65f));

            // The hidden cache in the closet: a loose stone with the strongbox key and a few coins.
            var cache = Spot(props, "Loose Stone", new Vector3(32.8f, 0f, -4f), HiddenKind.Cache, 15, null);
            cache.ItemIds = new[] { "item.cellar-key" };
            cache.Copper = 40;
            cache.Magical = true;
            cache.WhenFound = Marker(cache.gameObject, "Stone Glint", new Vector3(0.6f, 0.15f, 0.6f), foundMat);

            // The strongbox: a simple lock with a poisoned needle.
            var box = Box(props, "Strongbox", new Vector3(30f, 0.4f, -16.3f), new Vector3(1.4f, 0.8f, 0.9f), chestMat);
            var container = box.AddComponent<LockedContainer>();
            container.DisplayName = "Strongbox";
            container.Grade = "simple";
            container.KeyItemId = "item.cellar-key";
            container.ItemIds = new[] { "item.minor-healing-potion", "item.thieves-toolkit" };
            container.Copper = 250;
            var needle = new GameObject("Poisoned Needle").AddComponent<HiddenSpot>();
            needle.transform.SetParent(box.transform, false);
            needle.DisplayName = "Poisoned Lock";
            needle.Kind = HiddenKind.Trap;
            needle.TrapId = "trap.poisoned-lock";
            needle.Dc = 17;
            needle.WhenFound = Marker(needle.gameObject, "Needle Glint", new Vector3(0.3f, 0.3f, 0.3f), trapMat, box.transform.position + new Vector3(0f, 0.45f, -0.46f));
            container.Trap = needle;

            // Somewhere to rest.
            Box(props, "Old Bedding", new Vector3(22.5f, 0.1f, -16.5f), new Vector3(2f, 0.2f, 1.2f), beddingMat).GetComponent<Collider>().enabled = false;

            BuildCellarRats();
            AddExploration();
        }

        private static HiddenSpot Spot(GameObject parent, string name, Vector3 position, HiddenKind kind, int dc, string trapId)
        {
            var spot = new GameObject(name).AddComponent<HiddenSpot>();
            spot.transform.SetParent(parent.transform, false);
            spot.transform.position = position;
            spot.DisplayName = name;
            spot.Kind = kind;
            spot.Dc = dc;
            spot.TrapId = trapId ?? string.Empty;
            return spot;
        }

        /// <summary>A flat marker shown once something is found; it carries the collider the player clicks.</summary>
        private static GameObject Marker(GameObject parent, string name, Vector3 size, Material material, Vector3? at = null)
        {
            var marker = Box(parent, name, at ?? parent.transform.position + new Vector3(0f, size.y / 2f, 0f), size, material);
            marker.GetComponent<Collider>().isTrigger = true;
            marker.SetActive(false);
            return marker;
        }

        /// <summary>A dormant encounter of cellar rats that only appears when a rest is interrupted.</summary>
        private static void BuildCellarRats()
        {
            var root = new GameObject("Cellar Rats");
            var marker = root.AddComponent<EncounterMarker>();
            marker.EncounterId = "encounter.test-cellar-rats";
            marker.Dormant = true;

            var color = new Color(0.35f, 0.3f, 0.27f);
            var rat = new GameObject("Giant Rat");
            rat.transform.SetParent(root.transform, false);
            rat.transform.position = new Vector3(27f, 0f, -15f);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Place(body, rat, "Body", Vector3.zero, new Vector3(0.6f, 0.35f, 0.6f), Mat("Rat", color));
            body.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Place(ring, rat, "Turn Ring", Vector3.zero, new Vector3(0.9f, 0.01f, 0.9f), Mat("Enemy Ring", new Color(0.95f, 0.3f, 0.25f)));
            ring.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            UnityEngine.Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.SetActive(false);
            var agent = rat.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f;
            agent.height = 0.7f;
            agent.speed = 3.5f;
            agent.angularSpeed = 720f;
            agent.acceleration = 20f;
            agent.stoppingDistance = 0.05f;
            var view = AddView(rat, "creature.giant-rat", CombatSide.Enemies, color, body, ring);

            var controller = UnityEngine.Object.FindAnyObjectByType<CombatController>();
            var data = new SerializedObject(controller);
            var array = data.FindProperty("combatants");
            array.arraySize++;
            array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = view;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddExploration()
        {
            var combat = UnityEngine.Object.FindAnyObjectByType<CombatController>();
            var exploration = combat.gameObject.AddComponent<ExplorationController>();
            SetReference(exploration, "combat", combat);
            var hud = combat.gameObject.AddComponent<ExplorationHud>();
            SetReference(hud, "controller", exploration);

            // The camera may pan over the cellar too.
            var rig = UnityEngine.Object.FindAnyObjectByType<Crpg.Unity.Movement.IsometricCameraRig>();
            var rigData = new SerializedObject(rig);
            rigData.FindProperty("panBounds").rectValue = new Rect(-20f, -20f, CellarEast + 20f, 40f);
            rigData.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
