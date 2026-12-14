using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Unity.Art;
using Crpg.Unity.Movement;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Rendering;
using UnityEditor.Rendering.Universal;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// A-1 art look test: builds the scene Art_LookTest from the four free Asset Store packs (a mine corner from the
    /// dungeon pack, a greybox street at dusk, the party from the Polytope modular parts with the Kevin Iglesias
    /// motions, one Hovl spell) plus two lighting presets saved as Volume profiles.
    /// The packs' own files are never edited: their built-in-pipeline materials are copied to URP materials under
    /// Assets/_Project/Art/ThirdParty/, and scene instances point at the copies. Not a gameplay scene.
    /// </summary>
    public static class ArtLookTestBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Art_LookTest.unity";
        private const string ArtRoot = "Assets/_Project/Art";
        private const string LookTestFolder = ArtRoot + "/LookTest";
        private const string ThirdPartyFolder = ArtRoot + "/ThirdParty";
        public const string DungeonProfilePath = ArtRoot + "/Lighting/Preset_Dungeon.asset";
        public const string TownProfilePath = ArtRoot + "/Lighting/Preset_TownDusk.asset";

        private const string DungeonPack = "Assets/StylizedHandPaintedDungeon(Free)/Prefabs/";
        private const string HovlPack = "Assets/Hovl Studio/Magic effects pack/Prefabs/";
        private const string KevinPack = "Assets/Kevin Iglesias/Human Animations/Animations/";
        private const string PolytopePack = "Assets/Polytope Studio/Lowpoly_Characters/";
        private const float Tile = 2f; // the dungeon pack's floor and wall pieces are 2 m
        private static readonly Vector3 TownOrigin = new Vector3(70f, 0f, 0f);

        private static readonly List<MaterialUpgrader> Upgraders = new List<MaterialUpgrader>
        {
            new StandardUpgrader("Standard"),
            new ParticleUpgrader("Particles/Standard Unlit"),
            new ParticleUpgrader("Particles/Standard Surface"),
        };

        private sealed class Kit
        {
            public string Name;
            public bool Female;
            public float Scale = 1f;
            public string[] Parts;
            public Dictionary<string, Color> Colors;
        }

        // Parts are the Polytope part names without the "PT_Male_Armor_"/"PT_Female_Armor_" prefix.
        private static readonly Kit[] Party =
        {
            new Kit
            {
                Name = "Hero", Parts = new[] { "head_01", "hair_01", "beard_01", "01_A_body", "01_A_legs", "01_A_boots", "01_A_gauntlets" },
                Colors = new Dictionary<string, Color>
                {
                    ["_CLOTH1COLOR"] = new Color(0.20f, 0.24f, 0.30f), ["_CLOTH2COLOR"] = new Color(0.42f, 0.13f, 0.10f),
                    ["_CLOTH3COLOR"] = new Color(0.55f, 0.45f, 0.30f), ["_METAL1COLOR"] = new Color(0.55f, 0.55f, 0.58f),
                    ["_HAIRCOLOR"] = new Color(0.22f, 0.14f, 0.08f),
                },
            },
            new Kit
            {
                Name = "Wren", Female = true, Parts = new[] { "head_01", "hair_30", "05_C_body", "05_C_legs", "05_C_boots", "05_C_gauntlets", "05_C_cape" },
                Colors = new Dictionary<string, Color>
                {
                    ["_CLOTH1COLOR"] = new Color(0.33f, 0.34f, 0.35f), ["_CLOTH2COLOR"] = new Color(0.26f, 0.27f, 0.28f),
                    ["_METAL1COLOR"] = new Color(0.62f, 0.62f, 0.64f), ["_METAL2COLOR"] = new Color(0.40f, 0.40f, 0.42f),
                    ["_HAIRCOLOR"] = new Color(0.42f, 0.18f, 0.09f),
                },
            },
            new Kit
            {
                Name = "Tobs", Scale = 0.6f, Parts = new[] { "head_10", "hair_20", "cloth_00_body", "cloth_00_legs", "cloth_00_boots", "cloth_00_gauntlets" },
                Colors = new Dictionary<string, Color>
                {
                    ["_CLOTH1COLOR"] = new Color(0.22f, 0.30f, 0.17f), ["_CLOTH2COLOR"] = new Color(0.48f, 0.38f, 0.15f),
                    ["_CLOTH3COLOR"] = new Color(0.40f, 0.30f, 0.20f), ["_LEATHER1COLOR"] = new Color(0.55f, 0.32f, 0.16f),
                    ["_HAIRCOLOR"] = new Color(0.32f, 0.19f, 0.08f),
                },
            },
            new Kit
            {
                Name = "Vance", Parts = new[] { "head_01", "hair_20", "beard_20", "cloth_00_body", "cloth_00_legs", "cloth_00_boots", "01_A_cape" },
                Colors = new Dictionary<string, Color>
                {
                    ["_CLOTH1COLOR"] = new Color(0.19f, 0.14f, 0.30f), ["_CLOTH2COLOR"] = new Color(0.11f, 0.09f, 0.17f),
                    ["_CLOTH3COLOR"] = new Color(0.62f, 0.47f, 0.20f), ["_METAL1COLOR"] = new Color(0.9f, 0.62f, 0.25f),
                    ["_HAIRCOLOR"] = new Color(0.07f, 0.06f, 0.06f),
                },
            },
        };

        [MenuItem("CRPG/Art/Build Art Look Test Scene")]
        public static void Build()
        {
            foreach (var folder in new[] { LookTestFolder, LookTestFolder + "/Textures", LookTestFolder + "/Materials", ArtRoot + "/Lighting", ArtRoot + "/Shaders",
                         ThirdPartyFolder + "/L2SDungeon", ThirdPartyFolder + "/HovlStudio", ThirdPartyFolder + "/Polytope", ThirdPartyFolder + "/KevinIglesias" })
            {
                EnsureFolder(folder);
            }

            var scene = OpenOrCreateScene();
            var environment = new GameObject("Environment");
            var dungeonLights = new GameObject("Preset Dungeon");
            var townLights = new GameObject("Preset Town Dusk");
            BuildDungeon(environment, dungeonLights);
            BuildTown(environment, townLights);

            var dummy = BuildDummy(environment, new Vector3(18f, 0f, 5f));
            BakeNavMesh(environment);

            var rig = BuildCameraRig();
            var portrait = BuildPortraitCamera();
            AddVolume(dungeonLights, DungeonProfile());
            AddVolume(townLights, TownProfile());
            AddSun(townLights);

            var walkers = new List<LookTestWalker>();
            var renderers = new List<Renderer>();
            var plain = new List<Material>();
            var painted = new List<Material>();
            var dungeonSpot = Spot("Party Spot Dungeon", new Vector3(12.6f, 0f, 1.6f), 50f);
            var townSpot = Spot("Party Spot Town", TownOrigin + new Vector3(-1f, 0f, -1f), 225f);
            for (var i = 0; i < Party.Length; i++)
            {
                var walker = BuildCharacter(Party[i], dungeonSpot.transform, i, out var materialPair);
                walkers.Add(walker);
                renderers.AddRange(walker.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.gameObject.activeSelf));
                plain.Add(materialPair.plain);
                painted.Add(materialPair.painted);
            }

            var effects = new GameObject("Spell Effects");
            var circle = Effect(effects, "Magic circles/Magic circle.prefab");
            var bolt = Bolt(effects);
            var hit = Effect(effects, "Hits and explosions/Electro hit.prefab");

            var director = new GameObject("Look Test Director").AddComponent<LookTestDirector>();
            var data = new SerializedObject(director);
            SetArray(data.FindProperty("party"), walkers.Cast<Object>().ToList());
            SetArray(data.FindProperty("characterRenderers"), renderers.Cast<Object>().ToList());
            SetArray(data.FindProperty("plainMaterials"), plain.Cast<Object>().ToList());
            SetArray(data.FindProperty("paintedMaterials"), painted.Cast<Object>().ToList());
            SetPreset(data.FindProperty("dungeon"), dungeonLights, dungeonSpot.transform,
                new Color(0.035f, 0.04f, 0.05f), new Color(0.03f, 0.028f, 0.025f), new Color(0.015f, 0.012f, 0.01f), Color.black);
            SetPreset(data.FindProperty("townDusk"), townLights, townSpot.transform,
                new Color(0.34f, 0.40f, 0.62f), new Color(0.34f, 0.30f, 0.30f), new Color(0.12f, 0.11f, 0.11f), new Color(0.26f, 0.27f, 0.38f));
            data.FindProperty("cameraRig").objectReferenceValue = rig;
            data.FindProperty("caster").objectReferenceValue = walkers[3];
            data.FindProperty("target").objectReferenceValue = dummy;
            data.FindProperty("circle").objectReferenceValue = circle;
            data.FindProperty("bolt").objectReferenceValue = bolt;
            data.FindProperty("hit").objectReferenceValue = hit;
            data.ApplyModifiedPropertiesWithoutUndo();
            townLights.SetActive(false);

            portrait.transform.SetParent(director.transform, true);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            Lightmapping.lightingSettings = LightingSettingsAsset();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"Built {ScenePath}");
        }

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

        // ---- Scene ----

        /// <summary>Reuses the scene file when it exists so its GUID (and anything pointing at it) stays the same.</summary>
        private static Scene OpenOrCreateScene()
        {
            if (File.Exists(ScenePath))
            {
                var existing = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                foreach (var root in existing.GetRootGameObjects())
                {
                    Object.DestroyImmediate(root);
                }

                return existing;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            return scene;
        }

        private static LightingSettings LightingSettingsAsset()
        {
            const string path = LookTestFolder + "/LookTestLighting.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (settings == null)
            {
                settings = new LightingSettings { bakedGI = false, realtimeGI = false, autoGenerate = false };
                AssetDatabase.CreateAsset(settings, path);
            }

            return settings;
        }

        private static GameObject Spot(string name, Vector3 at, float yaw)
        {
            var spot = new GameObject(name);
            spot.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            return spot;
        }

        // ---- The mine corner (dungeon pack) ----

        private static void BuildDungeon(GameObject environment, GameObject lights)
        {
            var root = new GameObject("Mine Corner");
            root.transform.SetParent(environment.transform);

            // Corridor: cells x 0-4, z 0-1. Chamber: cells x 5-9, z -1..3. One cell is one 2 m floor tile.
            var cells = new List<Vector2Int>();
            for (var x = 0; x <= 4; x++) for (var z = 0; z <= 1; z++) cells.Add(new Vector2Int(x, z));
            for (var x = 5; x <= 9; x++) for (var z = -1; z <= 3; z++) cells.Add(new Vector2Int(x, z));
            foreach (var cell in cells)
            {
                var floor = Piece(root, "Floor", new Vector3((cell.x * Tile) + 1f, 0f, (cell.y * Tile) + 1f), 0f);
                var box = floor.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, -0.05f, 0f);
                box.size = new Vector3(Tile, 0.1f, Tile);
            }

            // Walls only on the far sides (north and east): the near walls would hide the party from the fixed camera,
            // the usual cutaway for an isometric CRPG. Beyond the floor is darkness.
            for (var x = 0; x <= 4; x++) Wall(root, "Wall", new Vector3((x * Tile) + 1f, 0f, 4f), 0f);
            for (var x = 5; x <= 9; x++) Wall(root, "Wall", new Vector3((x * Tile) + 1f, 0f, 8f), 0f);
            for (var z = -1; z <= 3; z++)
            {
                var at = new Vector3(20f, 0f, (z * Tile) + 1f);
                if (z == 2)
                {
                    Wall(root, "Wall_Entrance", at, 90f);
                    Piece(root, "Door", at + new Vector3(0.05f, 0f, 0f), 90f);
                }
                else
                {
                    Wall(root, "Wall", at, 90f);
                }
            }

            foreach (var corner in new[] { new Vector3(0f, 0f, 4f), new Vector3(10f, 0f, 4f), new Vector3(10f, 0f, 8f), new Vector3(20f, 0f, 8f), new Vector3(20f, 0f, -2f), new Vector3(15f, 0f, 8f) })
            {
                var pillar = Piece(root, "Pillar", corner, 0f);
                pillar.AddComponent<BoxCollider>().size = new Vector3(0.6f, 3f, 0.6f);
                pillar.GetComponent<BoxCollider>().center = new Vector3(0f, 1.5f, 0f);
            }

            // Mine timbering in the corridor: it was a working before it was a ruin.
            var wood = PaintedMaterial("Timber", new Color(0.36f, 0.25f, 0.16f), 11);
            foreach (var x in new[] { 3f, 7f })
            {
                Block(root, "Timber Post", new Vector3(x, 1.25f, 3.6f), new Vector3(0.28f, 2.5f, 0.28f), wood);
                Block(root, "Timber Post", new Vector3(x, 1.25f, 0.25f), new Vector3(0.28f, 2.5f, 0.28f), wood);
                Block(root, "Timber Lintel", new Vector3(x, 2.6f, 1.95f), new Vector3(0.3f, 0.3f, 3.9f), wood, collider: false);
            }

            var stone = PaintedMaterial("Rubble", new Color(0.33f, 0.31f, 0.29f), 23);
            var random = new System.Random(7);
            foreach (var at in new[] { new Vector3(18.4f, 0f, -1.2f), new Vector3(11f, 0f, 7f), new Vector3(1.2f, 0f, 3.3f) })
            {
                for (var i = 0; i < 5; i++)
                {
                    var size = 0.25f + ((float)random.NextDouble() * 0.45f);
                    var offset = new Vector3(((float)random.NextDouble() - 0.5f) * 1.4f, size * 0.4f, ((float)random.NextDouble() - 0.5f) * 1.2f);
                    var rock = Block(root, "Rubble", at + offset, Vector3.one * size, stone);
                    rock.transform.rotation = Quaternion.Euler(random.Next(0, 40), random.Next(0, 360), random.Next(0, 40));
                }
            }

            // Wall lamps (the pack's Lamp_01) with warm torch light; these are the only light in the mine.
            foreach (var (at, yaw) in new[] { (new Vector3(5f, 2.1f, 3.8f), 180f), (new Vector3(13f, 2.1f, 7.8f), 180f), (new Vector3(17f, 2.1f, 7.8f), 180f), (new Vector3(19.8f, 2.1f, 1f), 270f) })
            {
                Piece(root, "Lamp_01", at, yaw);
                var inward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                var light = new GameObject("Torch Light").AddComponent<Light>();
                light.transform.SetParent(lights.transform);
                light.transform.position = at + (inward * 0.6f) + (Vector3.up * 0.15f);
                light.type = LightType.Point;
                light.color = new Color(1f, 0.6f, 0.3f);
                light.intensity = 3.2f;
                light.range = 9f;
                light.shadows = LightShadows.Soft;
            }

            // A cold glow from the chamber's far door: the cool side of "warm torch, cool shadow".
            var cold = new GameObject("Cold Light (door)").AddComponent<Light>();
            cold.transform.SetParent(lights.transform);
            cold.transform.position = new Vector3(18.8f, 1.6f, 5f);
            cold.type = LightType.Point;
            cold.color = new Color(0.45f, 0.6f, 0.85f);
            cold.intensity = 1.4f;
            cold.range = 6f;
        }

        private static GameObject Wall(GameObject parent, string prefab, Vector3 at, float yaw)
        {
            var wall = Piece(parent, prefab, at, yaw);
            var box = wall.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.5f, 0f);
            box.size = new Vector3(Tile, 3f, 0.4f);
            return wall;
        }

        /// <summary>An instance of a dungeon-pack prefab with its materials swapped to our URP copies.</summary>
        private static GameObject Piece(GameObject parent, string prefab, Vector3 at, float yaw)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonPack + prefab + ".prefab")
                ?? throw new InvalidOperationException($"Missing dungeon pack prefab {prefab}: import 'Stylized Hand Painted Dungeon (Free)'.");
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(source, parent.transform);
            piece.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            RemapMaterials(piece, "L2SDungeon");
            return piece;
        }

        // ---- The street stand-in (greybox) ----

        private static void BuildTown(GameObject environment, GameObject lights)
        {
            var root = new GameObject("Street (greybox)");
            root.transform.SetParent(environment.transform);
            root.transform.position = TownOrigin;
            var cobble = PaintedMaterial("Cobbles", new Color(0.46f, 0.45f, 0.43f), 3, cobbles: true, tiling: 15f);
            var dirt = PaintedMaterial("Road Dirt", new Color(0.42f, 0.36f, 0.28f), 5, tiling: 3f);
            var plaster = PaintedMaterial("Plaster", new Color(0.70f, 0.64f, 0.53f), 7);
            var plaster2 = PaintedMaterial("Plaster Ochre", new Color(0.66f, 0.55f, 0.38f), 8);
            var timber = PaintedMaterial("Timber", new Color(0.36f, 0.25f, 0.16f), 11);
            var roof = PaintedMaterial("Roof Slate", new Color(0.27f, 0.29f, 0.33f), 13, strokes: true);
            var thatch = PaintedMaterial("Roof Thatch", new Color(0.47f, 0.38f, 0.24f), 17, strokes: true);
            var canvas = PaintedMaterial("Canvas", new Color(0.50f, 0.22f, 0.16f), 19, strokes: true);
            var window = WindowMaterial();

            var ground = Block(root, "Ground", TownOrigin + new Vector3(0f, -0.25f, 0f), new Vector3(60f, 0.5f, 50f), cobble);
            ground.isStatic = true;
            Block(root, "Road", TownOrigin + new Vector3(0f, 0.01f, -1f), new Vector3(40f, 0.02f, 5f), dirt, collider: false);

            // Far side (north and east): the houses. Near side: only low things, so the camera sees the street.
            House(root, lights, TownOrigin + new Vector3(-8f, 0f, 6.5f), new Vector3(6f, 4f, 5f), plaster, timber, roof, window);
            House(root, lights, TownOrigin + new Vector3(-1.2f, 0f, 7f), new Vector3(6.5f, 5f, 5.5f), plaster2, timber, thatch, window);
            House(root, lights, TownOrigin + new Vector3(6f, 0f, 6.5f), new Vector3(5.5f, 4.2f, 5f), plaster, timber, roof, window);
            House(root, lights, TownOrigin + new Vector3(10.5f, 0f, -2f), new Vector3(5f, 4.4f, 7f), plaster2, timber, thatch, window, alongZ: true);

            // A market stall, a well, a lamp post and a cart on the near side of the street.
            var stall = TownOrigin + new Vector3(2.5f, 0f, 2.2f);
            foreach (var corner in new[] { new Vector3(-1.2f, 0f, -0.8f), new Vector3(1.2f, 0f, -0.8f), new Vector3(-1.2f, 0f, 0.8f), new Vector3(1.2f, 0f, 0.8f) })
            {
                Block(root, "Stall Post", stall + corner + (Vector3.up * 1.1f), new Vector3(0.12f, 2.2f, 0.12f), timber);
            }

            Block(root, "Stall Counter", stall + new Vector3(0f, 0.5f, -0.6f), new Vector3(2.4f, 1f, 0.6f), timber);
            var awning = Block(root, "Stall Awning", stall + new Vector3(0f, 2.3f, 0f), new Vector3(2.8f, 0.08f, 2.1f), canvas, collider: false);
            awning.transform.rotation = Quaternion.Euler(-12f, 0f, 0f);

            var stone = PaintedMaterial("Well Stone", new Color(0.45f, 0.43f, 0.40f), 29);
            var well = Cylinder(root, "Well", TownOrigin + new Vector3(-5f, 0.45f, -6f), new Vector3(1.6f, 0.45f, 1.6f), stone);
            well.isStatic = true;
            Block(root, "Well Beam", TownOrigin + new Vector3(-5f, 1.8f, -6f), new Vector3(1.9f, 0.12f, 0.12f), timber, collider: false);

            var lampAt = TownOrigin + new Vector3(-3.5f, 0f, 2.2f);
            Cylinder(root, "Lamp Post", lampAt + new Vector3(0f, 1.6f, 0f), new Vector3(0.14f, 1.6f, 0.14f), timber);
            Block(root, "Lantern", lampAt + new Vector3(0f, 3.25f, 0f), new Vector3(0.3f, 0.35f, 0.3f), window, collider: false);
            var lamp = new GameObject("Lamp Post Light").AddComponent<Light>();
            lamp.transform.SetParent(lights.transform);
            lamp.transform.position = lampAt + new Vector3(0f, 3.1f, 0f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.66f, 0.35f);
            lamp.intensity = 2.6f;
            lamp.range = 9f;
            lamp.shadows = LightShadows.Soft;

            var cart = TownOrigin + new Vector3(-9.5f, 0f, -5.5f);
            Block(root, "Cart Bed", cart + new Vector3(0f, 0.8f, 0f), new Vector3(2.2f, 0.25f, 1.3f), timber);
            Cylinder(root, "Cart Wheel", cart + new Vector3(-0.4f, 0.5f, 0.75f), new Vector3(1f, 0.05f, 1f), timber).transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Cylinder(root, "Cart Wheel", cart + new Vector3(-0.4f, 0.5f, -0.75f), new Vector3(1f, 0.05f, 1f), timber).transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private static void House(GameObject parent, GameObject lights, Vector3 at, Vector3 size, Material walls, Material timber, Material roofMaterial, Material window, bool alongZ = false)
        {
            var house = new GameObject("House");
            house.transform.SetParent(parent.transform);
            house.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, alongZ ? 90f : 0f, 0f));
            var body = Block(house, "Walls", at + (Vector3.up * size.y / 2f), size, walls);
            body.transform.SetParent(house.transform, true);
            body.transform.localPosition = Vector3.up * size.y / 2f;
            body.transform.localRotation = Quaternion.identity;

            // Timber framing: corner posts and a beam at the upper floor, the main "painted" detail of a greybox house.
            foreach (var x in new[] { -0.5f, 0f, 0.5f })
            {
                Local(house, Block(house, "Post", Vector3.zero, new Vector3(0.22f, size.y, 0.22f), timber, collider: false), new Vector3(x * size.x, size.y / 2f, -(size.z / 2f) - 0.02f));
            }

            Local(house, Block(house, "Beam", Vector3.zero, new Vector3(size.x + 0.1f, 0.22f, 0.22f), timber, collider: false), new Vector3(0f, size.y * 0.5f, -(size.z / 2f) - 0.03f));

            // Gable roof: two panels meeting at the ridge.
            var pitch = 38f;
            var half = size.z / 2f;
            var panelLength = (half / Mathf.Cos(pitch * Mathf.Deg2Rad)) + 0.4f;
            var rise = Mathf.Tan(pitch * Mathf.Deg2Rad) * half;
            foreach (var side in new[] { -1f, 1f })
            {
                var panel = Block(house, "Roof", Vector3.zero, new Vector3(size.x + 0.5f, 0.22f, panelLength), roofMaterial, collider: false);
                Local(house, panel, new Vector3(0f, size.y + (rise / 2f), side * half / 2f));
                panel.transform.localRotation = Quaternion.Euler(side * pitch, 0f, 0f);
            }

            var gable = Block(house, "Gable", Vector3.zero, new Vector3(size.x - 0.05f, rise * 0.7f, size.z * 0.5f), walls, collider: false);
            Local(house, gable, new Vector3(0f, size.y + (rise * 0.35f), 0f));

            // Door and two lit windows on the street side, with a little light spilling out.
            Local(house, Block(house, "Door", Vector3.zero, new Vector3(1.1f, 2.1f, 0.12f), timber, collider: false), new Vector3(-size.x * 0.25f, 1.05f, -half - 0.05f));
            foreach (var x in new[] { 0.12f, 0.33f })
            {
                Local(house, Block(house, "Window", Vector3.zero, new Vector3(0.8f, 0.9f, 0.08f), window, collider: false), new Vector3(x * size.x, 2.6f, -half - 0.05f));
            }

            var glow = new GameObject("Window Light").AddComponent<Light>();
            glow.transform.SetParent(lights.transform);
            glow.transform.position = house.transform.TransformPoint(new Vector3(0.22f * size.x, 2.4f, -half - 1.2f));
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.7f, 0.4f);
            glow.intensity = 1.2f;
            glow.range = 5f;
        }

        private static void Local(GameObject house, GameObject child, Vector3 local)
        {
            child.transform.SetParent(house.transform, false);
            child.transform.localPosition = local;
        }

        // ---- Target dummy ----

        private static Transform BuildDummy(GameObject environment, Vector3 at)
        {
            var straw = PaintedMaterial("Straw", new Color(0.66f, 0.55f, 0.30f), 31, strokes: true);
            var wood = PaintedMaterial("Timber", new Color(0.36f, 0.25f, 0.16f), 11);
            var dummy = new GameObject("Target Dummy");
            dummy.transform.SetParent(environment.transform);
            dummy.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 230f, 0f));
            Local(dummy, Cylinder(dummy, "Post", Vector3.zero, new Vector3(0.12f, 1.1f, 0.12f), wood), new Vector3(0f, 1.1f, 0f));
            var body = Cylinder(dummy, "Body", Vector3.zero, new Vector3(0.55f, 0.45f, 0.45f), straw);
            Local(dummy, body, new Vector3(0f, 1.2f, 0f));
            Local(dummy, Block(dummy, "Arms", Vector3.zero, new Vector3(1.3f, 0.12f, 0.12f), wood, collider: false), new Vector3(0f, 1.45f, 0f));
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.GetComponent<Renderer>().sharedMaterial = straw;
            Local(dummy, head, new Vector3(0f, 1.9f, 0f));
            head.transform.localScale = Vector3.one * 0.38f;
            return dummy.transform;
        }

        // ---- NavMesh ----

        private static void BakeNavMesh(GameObject environment)
        {
            var surface = environment.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            var path = LookTestFolder + "/NavMesh-Art_LookTest.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surface.navMeshData, path);
        }

        // ---- Party ----

        /// <summary>
        /// T-2: one ambient townsperson for the story scenes, built like the party here (Polytope parts, the
        /// material without the outline, Kevin Iglesias idle and walk). Null when either free pack is missing from the project.
        /// </summary>
        public static GameObject BuildTownsperson(string name, bool female, string[] parts, Dictionary<string, Color> colors, Vector3 at, float yaw, bool painted = false)
        {
            if (!AssetDatabase.IsValidFolder(PolytopePack.TrimEnd('/')) || !AssetDatabase.IsValidFolder(KevinPack.TrimEnd('/')))
            {
                return null;
            }

            var spot = new GameObject("Spot").transform;
            var walker = BuildCharacter(new Kit { Name = name, Female = female, Parts = parts, Colors = colors }, spot, 1, out var materials);
            Object.DestroyImmediate(spot.gameObject);
            foreach (var renderer in walker.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                // The plain variant: the painted one's outline turns to scribble at the game camera's distance. Close
                // up (V-2's portraits) the painted one is the look.
                renderer.sharedMaterials = Enumerable.Repeat(painted ? materials.painted : materials.plain, renderer.sharedMaterials.Length).ToArray();
            }

            walker.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            return walker.gameObject;
        }

        private static LookTestWalker BuildCharacter(Kit kit, Transform spot, int index, out (Material plain, Material painted) materials)
        {
            var prefabPath = PolytopePack + (kit.Female ? "Prefabs/Modular_Armors/PT_Lowpoly_Armors_Female_Moduar_Free.prefab" : "Prefabs/Modular_Armors/PT_Lowpoly_Armors_Male_Moduar_Free.prefab");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)
                ?? throw new InvalidOperationException($"Missing {prefabPath}: import 'Low Poly Modular Armors - Free'.");

            var root = new GameObject(kit.Name);
            var body = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one * kit.Scale;

            materials = CharacterMaterials(kit);
            var prefix = kit.Female ? "PT_Female_Armor_" : "PT_Male_Armor_";
            var shown = new List<string>();
            foreach (var renderer in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var part = renderer.name.StartsWith(prefix) ? renderer.name.Substring(prefix.Length) : renderer.name;
                var keep = kit.Parts.Contains(part);
                renderer.gameObject.SetActive(keep);
                renderer.sharedMaterials = Enumerable.Repeat(materials.plain, renderer.sharedMaterials.Length).ToArray();
                if (keep)
                {
                    shown.Add(part);
                }
            }

            var missing = kit.Parts.Except(shown).ToList();
            if (missing.Count > 0)
            {
                Debug.LogWarning($"{kit.Name}: parts not found in {prefabPath}: {string.Join(", ", missing)}");
            }

            var animator = body.GetComponentInChildren<Animator>();
            if (animator == null)
            {
                animator = body.AddComponent<Animator>();
                animator.avatar = AssetDatabase.LoadAllAssetsAtPath(PolytopePack + "Sources/Modular_Armors/Meshes/" + (kit.Female ? "PT_Lowpoly_Armors_Female_Moduar_Free.fbx" : "PT_Lowpoly_Armors_Male_Moduar_Free.fbx"))
                    .OfType<Avatar>().FirstOrDefault();
            }

            // Z-6: the shared humanoid controller (walk, run, fight, fall, kneel) once it's built; else idle-walk-talk.
            var shared = HumanoidControllerBuilder.SharedFor(kit.Female);
            animator.runtimeAnimatorController = shared != null ? shared : Controller(kit.Female);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.8f;
            agent.speed = 2.2f;
            agent.angularSpeed = 720f;
            agent.acceleration = 14f;
            agent.stoppingDistance = 0.1f;
            var walker = root.AddComponent<LookTestWalker>();
            if (index == 0)
            {
                // A soft fill that follows the party (a common CRPG trick) so the characters read in dark places.
                var fill = new GameObject("Party Fill Light").AddComponent<Light>();
                fill.transform.SetParent(root.transform, false);
                fill.transform.localPosition = new Vector3(0f, 3.2f, -1.5f);
                fill.type = LightType.Point;
                fill.color = new Color(0.85f, 0.82f, 0.78f);
                fill.intensity = 0.9f;
                fill.range = 7f;
            }

            var offset = (spot.right * (index % 2 == 0 ? -0.8f : 0.8f)) - (spot.forward * (1.1f * (index / 2)));
            root.transform.SetPositionAndRotation(spot.position + offset, spot.rotation);
            return walker;
        }

        /// <summary>Plain and painted URP materials for one character, with the pack material's textures and our colors.</summary>
        private static (Material plain, Material painted) CharacterMaterials(Kit kit)
        {
            var shader = Shader.Find("Crpg/Art/MaskTint") ?? throw new InvalidOperationException("Shader Crpg/Art/MaskTint didn't compile.");
            var packMaterial = AssetDatabase.LoadAssetAtPath<Material>(PolytopePack + "Sources/Modular_Armors/Materials/PT_Armors_Material.mat");
            Material Make(bool painted)
            {
                var material = new Material(shader);
                foreach (var name in new[] { "_Texture0", "_Texture1", "_Texture2", "_Texture3", "_Texture4", "_Texture5", "_Texture6", "_Texture7", "_Texture8" })
                {
                    material.SetTexture(name, packMaterial.GetTexture(name));
                }

                foreach (var property in Enumerable.Range(0, shader.GetPropertyCount()).Select(shader.GetPropertyName))
                {
                    if (packMaterial.HasProperty(property) && shader.GetPropertyType(shader.FindPropertyIndex(property)) == ShaderPropertyType.Color)
                    {
                        material.SetColor(property, packMaterial.GetColor(property));
                    }
                    else if (packMaterial.HasProperty(property) && shader.GetPropertyType(shader.FindPropertyIndex(property)) is ShaderPropertyType.Float or ShaderPropertyType.Range)
                    {
                        material.SetFloat(property, packMaterial.GetFloat(property));
                    }
                }

                foreach (var pair in kit.Colors)
                {
                    material.SetColor(pair.Key, pair.Value);
                }

                material.SetFloat("_Painted", painted ? 1f : 0f);
                if (painted)
                {
                    material.EnableKeyword("_PAINTED");
                }

                material.SetFloat("_OutlineWidth", painted ? 0.0035f : 0f);
                return Save(material, $"{ThirdPartyFolder}/Polytope/{kit.Name}_{(painted ? "Painted" : "Plain")}.mat");
            }

            return (Make(false), Make(true));
        }

        /// <summary>Idle, walk and talk from the Kevin Iglesias pack, driven by "Speed" and "Talk".</summary>
        private static RuntimeAnimatorController Controller(bool female)
        {
            var path = $"{ThirdPartyFolder}/KevinIglesias/LookTest_{(female ? "Female" : "Male")}.controller";
            // Rebuilt each time, in place, so the scene's reference (the GUID) survives.
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null)
            {
                foreach (var state in existing.layers[0].stateMachine.states.ToList())
                {
                    existing.layers[0].stateMachine.RemoveState(state.state);
                }

                foreach (var parameter in existing.parameters.ToList())
                {
                    existing.RemoveParameter(parameter);
                }
            }

            var who = female ? "Female" : "Male";
            var tag = female ? "HumanF" : "HumanM";
            var idle = Clip($"{KevinPack}{who}/Idles/{tag}@Idle01.fbx");
            var walk = Clip($"{KevinPack}{who}/Movement/Walk/{tag}@Walk01_Forward.fbx");
            var talk = Clip($"{KevinPack}{who}/Social/Conversation/{tag}@Talk01.fbx");

            var controller = existing ?? AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Talk", AnimatorControllerParameterType.Bool);
            var machine = controller.layers[0].stateMachine;
            var idleState = machine.AddState("Idle");
            idleState.motion = idle;
            var walkState = machine.AddState("Walk");
            walkState.motion = walk;
            var talkState = machine.AddState("Talk");
            talkState.motion = talk;
            machine.defaultState = idleState;

            Transition(idleState, walkState, AnimatorConditionMode.Greater, "Speed", 0.1f);
            Transition(talkState, walkState, AnimatorConditionMode.Greater, "Speed", 0.1f);
            Transition(walkState, idleState, AnimatorConditionMode.Less, "Speed", 0.1f);
            Transition(idleState, talkState, AnimatorConditionMode.If, "Talk", 0f);
            Transition(talkState, idleState, AnimatorConditionMode.IfNot, "Talk", 0f);

            // The talk clip doesn't loop on import (and the pack's import settings aren't ours to change): replay it.
            var again = talkState.AddTransition(talkState);
            again.hasExitTime = true;
            again.exitTime = 0.95f;
            again.duration = 0.1f;
            again.AddCondition(AnimatorConditionMode.If, 0f, "Talk");
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static void Transition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, string parameter, float threshold)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0.18f;
            transition.AddCondition(mode, threshold, parameter);
        }

        private static AnimationClip Clip(string fbx)
        {
            return AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"))
                ?? throw new InvalidOperationException($"No animation clip in {fbx}: import 'Human Basic Motions FREE'.");
        }

        // ---- Spell effects (Hovl) ----

        private static GameObject Effect(GameObject parent, string prefab)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(HovlPack + prefab)
                ?? throw new InvalidOperationException($"Missing {HovlPack}{prefab}: import 'Magic Effects FREE'.");
            var effect = (GameObject)PrefabUtility.InstantiatePrefab(source, parent.transform);
            RemapMaterials(effect, "HovlStudio");
            foreach (var system in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                main.playOnAwake = false;
            }

            effect.SetActive(false);
            return effect;
        }

        /// <summary>
        /// The pack has no projectile, so the bolt is ours: a small glowing orb with a short trail, carrying the
        /// pack's blue sparks scaled down.
        /// </summary>
        private static GameObject Bolt(GameObject parent)
        {
            var bolt = new GameObject("Arcane Bolt");
            bolt.transform.SetParent(parent.transform);
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Orb";
            Object.DestroyImmediate(orb.GetComponent<Collider>());
            orb.transform.SetParent(bolt.transform, false);
            orb.transform.localScale = Vector3.one * 0.22f;
            var glow = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            glow.SetColor("_BaseColor", new Color(0.55f, 0.75f, 1f) * 4f);
            orb.GetComponent<Renderer>().sharedMaterial = Save(glow, $"{LookTestFolder}/Materials/Bolt_Glow.mat");

            var trail = bolt.AddComponent<TrailRenderer>();
            trail.time = 0.3f;
            trail.widthMultiplier = 0.2f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(ThirdPartyFolder + "/HovlStudio/Point.mat") ?? glow;
            trail.startColor = new Color(0.6f, 0.8f, 1f, 1f);
            trail.endColor = new Color(0.3f, 0.5f, 1f, 0f);

            var sparks = Effect(bolt, "Sparks/Sparks blue.prefab");
            sparks.transform.localScale = Vector3.one * 0.3f;
            sparks.SetActive(true);

            var light = new GameObject("Bolt Light").AddComponent<Light>();
            light.transform.SetParent(bolt.transform, false);
            light.type = LightType.Point;
            light.color = new Color(0.5f, 0.7f, 1f);
            light.intensity = 2.5f;
            light.range = 4f;
            bolt.SetActive(false);
            return bolt;
        }

        // ---- Materials ----

        /// <summary>Points every renderer of a pack instance at URP copies of its materials (the pack stays untouched).</summary>
        internal static void RemapMaterials(GameObject instance, string pack)
        {
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => UrpCopy(m, pack)).ToArray();
                if (renderer is ParticleSystemRenderer particles && particles.trailMaterial != null)
                {
                    particles.trailMaterial = UrpCopy(particles.trailMaterial, pack);
                }
            }
        }

        private static readonly Dictionary<Material, Material> Copies = new Dictionary<Material, Material>();

        private static Material UrpCopy(Material source, string pack)
        {
            if (source == null)
            {
                return null;
            }

            if (Copies.TryGetValue(source, out var cached) && cached != null)
            {
                return cached;
            }

            if (!AssetDatabase.GetAssetPath(source).StartsWith("Assets/") || AssetDatabase.GetAssetPath(source).StartsWith(ArtRoot))
            {
                return source; // built-in or already ours
            }

            var copy = new Material(source);
            MaterialUpgrader.Upgrade(copy, Upgraders, MaterialUpgrader.UpgradeFlags.None);
            if (copy.shader.name == source.shader.name && !source.shader.name.StartsWith("Universal Render Pipeline"))
            {
                Debug.LogWarning($"No URP upgrader for {source.name} ({source.shader.name}); keeping a copy as is.");
            }

            var saved = Save(copy, $"{ThirdPartyFolder}/{pack}/{source.name}.mat");
            Copies[source] = saved;
            return saved;
        }

        /// <summary>Writes a material, overwriting the old one in place so its GUID (and scene references) stay.</summary>
        private static Material Save(Material material, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(material, path);
                return material;
            }

            existing.shader = material.shader;
            existing.CopyPropertiesFromMaterial(material);
            existing.shaderKeywords = material.shaderKeywords;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// <summary>
        /// A cheap "painted" greybox material: a generated texture with soft value noise and brush-like streaks over a
        /// base color, on URP Lit with low smoothness. Generated by us, so it's ours to commit.
        /// </summary>
        private static Material PaintedMaterial(string name, Color color, int seed, bool strokes = false, bool cobbles = false, float tiling = 1f)
        {
            var texturePath = $"{LookTestFolder}/Textures/Painted_{name.Replace(' ', '_')}.png";
            if (!File.Exists(texturePath))
            {
                File.WriteAllBytes(texturePath, PaintTexture(color, seed, strokes, cobbles).EncodeToPNG());
                AssetDatabase.ImportAsset(texturePath);
            }

            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.12f);
            material.SetFloat("_Metallic", 0f);
            return Save(material, $"{LookTestFolder}/Materials/Painted_{name.Replace(' ', '_')}.mat");
        }

        private static Texture2D PaintTexture(Color color, int seed, bool strokes, bool cobbles)
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var random = new System.Random(seed);
            float ox = random.Next(0, 1000), oy = random.Next(0, 1000);
            var pixels = new Color[size * size];
            Color.RGBToHSV(color, out var h, out var s, out var v);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    float u = (float)x / size, w = (float)y / size;
                    // Tileable-ish soft blotches plus a directional "stroke" pattern.
                    var blotch = (Mathf.PerlinNoise(ox + (u * 4f), oy + (w * 4f)) * 0.6f) + (Mathf.PerlinNoise(ox + (u * 11f), oy + (w * 11f)) * 0.4f);
                    var stroke = strokes ? Mathf.PerlinNoise(ox + (u * 3f), oy + (w * 38f)) : Mathf.PerlinNoise(ox + (u * 22f), oy + (w * 7f));
                    var value = v * (0.82f + (blotch * 0.3f) + ((stroke - 0.5f) * 0.12f));
                    var hue = h + ((blotch - 0.5f) * 0.03f);
                    if (cobbles)
                    {
                        // Rounded stones: darker grout between cells of a jittered grid.
                        var cx = (u * 8f) + (Mathf.PerlinNoise(w * 6f, ox) * 0.4f);
                        var cy = (w * 8f) + (Mathf.PerlinNoise(u * 6f, oy) * 0.4f);
                        var edge = Mathf.Min(Mathf.Min(cx % 1f, 1f - (cx % 1f)), Mathf.Min(cy % 1f, 1f - (cy % 1f)));
                        value *= Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 0.14f, edge));
                    }

                    pixels[(y * size) + x] = Color.HSVToRGB(Mathf.Repeat(hue, 1f), s * (0.9f + (blotch * 0.2f)), Mathf.Clamp01(value));
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private static Material WindowMaterial()
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", new Color(0.9f, 0.6f, 0.3f));
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.22f) * 2.2f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return Save(material, $"{LookTestFolder}/Materials/Window_Glow.mat");
        }

        // ---- Lighting presets ----

        private static void AddSun(GameObject townLights)
        {
            var sun = new GameObject("Sun (dusk)").AddComponent<Light>();
            sun.transform.SetParent(townLights.transform);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.68f, 0.46f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.transform.rotation = Quaternion.Euler(16f, 75f, 0f);
        }

        private static void AddVolume(GameObject parent, VolumeProfile profile)
        {
            var volume = new GameObject("Volume").AddComponent<Volume>();
            volume.transform.SetParent(parent.transform);
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        /// <summary>Dungeon: warm torch, cool shadow, strong vignette, desaturated toward greens and browns.</summary>
        private static VolumeProfile DungeonProfile()
        {
            return Profile(DungeonProfilePath, profile =>
            {
                Tonemap(profile);
                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(0.95f);
                bloom.intensity.Override(0.7f);
                bloom.scatter.Override(0.65f);
                var vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.42f);
                vignette.smoothness.Override(0.5f);
                var color = profile.Add<ColorAdjustments>(true);
                color.postExposure.Override(0.35f);
                color.contrast.Override(14f);
                color.saturation.Override(-22f);
                color.colorFilter.Override(new Color(0.97f, 0.97f, 0.88f));
                var split = profile.Add<SplitToning>(true);
                split.shadows.Override(new Color(0.38f, 0.50f, 0.52f));
                split.highlights.Override(new Color(0.80f, 0.60f, 0.40f));
                split.balance.Override(-15f);
            });
        }

        /// <summary>Town at dusk: low warm sun, cool sky fill, lighter vignette, the same muted palette.</summary>
        private static VolumeProfile TownProfile()
        {
            return Profile(TownProfilePath, profile =>
            {
                Tonemap(profile);
                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(1f);
                bloom.intensity.Override(0.55f);
                bloom.scatter.Override(0.6f);
                var vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.28f);
                vignette.smoothness.Override(0.45f);
                var color = profile.Add<ColorAdjustments>(true);
                color.postExposure.Override(0.3f); // U-3 (owner): dusk was too dark (was 0.1)
                color.contrast.Override(10f);
                color.saturation.Override(-15f);
                color.colorFilter.Override(new Color(1f, 0.94f, 0.85f));
                var split = profile.Add<SplitToning>(true);
                split.shadows.Override(new Color(0.40f, 0.46f, 0.60f));
                split.highlights.Override(new Color(0.85f, 0.62f, 0.42f));
                split.balance.Override(-5f);
            });
        }

        private static void Tonemap(VolumeProfile profile)
        {
            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.Neutral);
        }

        private static VolumeProfile Profile(string path, Action<VolumeProfile> fill)
        {
            // Rebuilt in place (same asset, same GUID) so scenes that use a preset keep pointing at it.
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            foreach (var component in profile.components.ToList())
            {
                Object.DestroyImmediate(component, true);
            }

            profile.components.Clear();

            fill(profile);
            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ---- Cameras ----

        private static IsometricCameraRig BuildCameraRig()
        {
            var rigObject = new GameObject("Camera Rig");
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetParent(rigObject.transform);
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.fieldOfView = 35f;
            camera.farClipPlane = 200f;
            SetUpPostProcessing(camera);
            cameraObject.AddComponent<AudioListener>();

            var rig = rigObject.AddComponent<IsometricCameraRig>();
            var data = new SerializedObject(rig);
            data.FindProperty("viewCamera").objectReferenceValue = camera;
            data.FindProperty("edgePanEnabled").boolValue = false;
            data.FindProperty("distance").floatValue = 16f;
            data.FindProperty("panBounds").rectValue = new Rect(-5f, -15f, 100f, 30f);
            data.ApplyModifiedPropertiesWithoutUndo();
            rig.LookAt(new Vector3(13f, 0f, 2.5f));
            return rig;
        }

        /// <summary>A close camera for the before/after painted-look shots (off unless a test turns it on).</summary>
        private static Camera BuildPortraitCamera()
        {
            var cameraObject = new GameObject("Portrait Camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.fieldOfView = 30f;
            SetUpPostProcessing(camera);
            cameraObject.SetActive(false);
            return camera;
        }

        private static void SetUpPostProcessing(Camera camera)
        {
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camera.allowHDR = true;
        }

        // ---- Helpers ----

        private static GameObject Block(GameObject parent, string name, Vector3 center, Vector3 size, Material material, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent.transform, true);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }

            return go;
        }

        private static GameObject Cylinder(GameObject parent, string name, Vector3 center, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent.transform, true);
            go.transform.position = center;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        private static void SetArray(SerializedProperty array, IList<Object> values)
        {
            array.arraySize = values.Count;
            for (var i = 0; i < values.Count; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static void SetPreset(SerializedProperty preset, GameObject root, Transform spot, Color sky, Color equator, Color ground, Color background)
        {
            preset.FindPropertyRelative("root").objectReferenceValue = root;
            preset.FindPropertyRelative("partySpot").objectReferenceValue = spot;
            preset.FindPropertyRelative("ambientSky").colorValue = sky;
            preset.FindPropertyRelative("ambientEquator").colorValue = equator;
            preset.FindPropertyRelative("ambientGround").colorValue = ground;
            preset.FindPropertyRelative("background").colorValue = background;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
