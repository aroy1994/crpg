using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.UI.Creation;
using Crpg.UI.Menu;
using Crpg.Unity.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.Editor
{
    /// <summary>
    /// Builds the main menu and character creation scenes from code (CRPG ▸ Build Menu Scenes), creates the shared UI
    /// Toolkit panel settings, and puts the game's scenes first in the Build Settings list.
    /// </summary>
    public static class MenuScenesBuilder
    {
        public const string MainMenuPath = "Assets/_Project/Scenes/MainMenu.unity";
        public const string CreationPath = "Assets/_Project/Scenes/CharacterCreation.unity";
        public const string PanelSettingsPath = "Assets/_Project/UI/Settings/CrpgPanelSettings.asset";
        private const string ThemePath = "Assets/_Project/UI/Settings/CrpgRuntimeTheme.tss";
        private const string MaterialFolder = "Assets/_Project/Scenes/CharacterCreation";

        [MenuItem("CRPG/Build Menu Scenes")]
        public static void Build()
        {
            var panelSettings = EnsurePanelSettings();
            BuildMainMenu(panelSettings);
            BuildCreation(panelSettings);
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
        }

        /// <summary>For batch mode: Unity.exe -batchmode -executeMethod Crpg.Editor.MenuScenesBuilder.BuildFromCommandLine</summary>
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

        /// <summary>One panel settings asset for every screen: scales from 1920×1080 and uses the CRPG theme and styles.</summary>
        public static PanelSettings EnsurePanelSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            }

            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        private static void BuildMainMenu(PanelSettings panelSettings)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera(new Color(0.06f, 0.055f, 0.05f), new Vector3(0f, 1f, -10f), Quaternion.identity);
            var ui = new GameObject("Main Menu");
            AddDocument(ui, panelSettings);
            ui.AddComponent<MainMenuScreen>();
            AreaLookSetup.Attach(Crpg.Unity.Session.SceneNames.MainMenu); // CC-2: the title look (grade and backdrop light)
            EditorSceneManager.SaveScene(scene, MainMenuPath);
        }

        private static void BuildCreation(PanelSettings panelSettings)
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Scenes", "CharacterCreation");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.32f, 0.3f, 0.34f);
            RenderSettings.ambientEquatorColor = new Color(0.2f, 0.18f, 0.17f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.07f, 0.06f);

            // Warm key light from the front left, cool rim from behind: moody, painterly lighting on the figure.
            Light("Key Light", new Color(1f, 0.86f, 0.68f), 1.3f, Quaternion.Euler(30f, 35f, 0f), LightShadows.Soft);
            Light("Rim Light", new Color(0.55f, 0.65f, 0.9f), 0.7f, Quaternion.Euler(20f, 200f, 0f), LightShadows.None);

            // The figure stands in the gap between the options panel and the live sheet.
            Camera(new Color(0.09f, 0.08f, 0.07f), new Vector3(0f, 1.2f, -6.5f), Quaternion.Euler(3f, 0f, 0f));
            var figureRoot = new GameObject("Preview Figure");
            figureRoot.transform.position = new Vector3(1.0f, 0f, 0f);
            figureRoot.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(figureRoot.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            body.transform.localScale = new Vector3(1f, 0.75f, 1f);
            body.GetComponent<Renderer>().sharedMaterial = Mat("Figure", new Color(0.4f, 0.45f, 0.5f));
            var figure = figureRoot.AddComponent<AppearanceView>();
            figure.Body = body.transform;
            figure.BodyRenderer = body.GetComponent<Renderer>();

            // BB-5: the bodies a new character can pick, as real models (none on a computer without the model files:
            // the screen then offers the stand-in presets on the capsule above).
            var library = new GameObject("Party Figures").AddComponent<Crpg.Unity.Art.PartyFigures>();
            GreyboxBuilder.HeroBodyLibrary(library);

            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal";
            UnityEngine.Object.DestroyImmediate(pedestal.GetComponent<Collider>());
            pedestal.transform.position = new Vector3(1.0f, -0.05f, 0f);
            pedestal.transform.localScale = new Vector3(1.4f, 0.05f, 1.4f);
            pedestal.GetComponent<Renderer>().sharedMaterial = Mat("Pedestal", new Color(0.22f, 0.19f, 0.16f));

            var ui = new GameObject("Character Creation");
            AddDocument(ui, panelSettings);
            var screen = ui.AddComponent<CharacterCreationScreen>();
            var data = new SerializedObject(screen);
            data.FindProperty("previewFigure").objectReferenceValue = figure;
            data.ApplyModifiedPropertiesWithoutUndo();
            AreaLookSetup.Attach(Crpg.Unity.Session.SceneNames.CharacterCreation); // CC-2: the studio look on the preview figure
            EditorSceneManager.SaveScene(scene, CreationPath);
        }

        /// <summary>Main menu first (it's what a build opens), then creation and the test scene; other listed scenes stay after them.</summary>
        private static void UpdateBuildSettings()
        {
            var first = new[] { MainMenuPath, CreationPath, TestMovementSceneBuilder.ScenePath };
            var scenes = first.Select(p => new EditorBuildSettingsScene(p, true)).ToList();
            scenes.AddRange(EditorBuildSettings.scenes.Where(s => !first.Contains(s.path)));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>
        /// Adds a UI document using the shared panel settings. Set through the serialized field: assigning
        /// UIDocument.panelSettings from editor code isn't saved with the scene.
        /// </summary>
        public static UIDocument AddDocument(GameObject go, PanelSettings panelSettings)
        {
            var document = go.AddComponent<UIDocument>();
            var data = new SerializedObject(document);
            data.FindProperty("m_PanelSettings").objectReferenceValue = panelSettings;
            data.ApplyModifiedPropertiesWithoutUndo();
            return document;
        }

        private static void Camera(Color background, Vector3 position, Quaternion rotation)
        {
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.fieldOfView = 40f;
            camera.transform.SetPositionAndRotation(position, rotation);
        }

        private static void Light(string name, Color color, float intensity, Quaternion rotation, LightShadows shadows)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = shadows;
            light.transform.rotation = rotation;
        }

        private static Material Mat(string name, Color color)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
