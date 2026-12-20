using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Unity.Combat;
using Crpg.Unity.Fx;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// U-5: builds the combat effects library (<see cref="CombatFxLibrary"/>): our glow and hit-flash materials, plus
    /// copies of the Hovl "Magic Effects FREE" impacts and areas with their materials moved to URP. The copies live in
    /// Art/ThirdParty/HovlStudio/Fx and only point at the pack's textures, which each machine imports itself. Without
    /// the pack the library still builds, with no Hovl entries, and combat draws plain particles instead.
    /// </summary>
    public static class CombatFxBuilder
    {
        public const string LibraryPath = "Assets/_Project/Art/Resources/" + CombatFxLibrary.ResourceName + ".asset";
        public const string FxLibraryPath = "Assets/_Project/Art/Resources/" + FxLibrary.ResourceName + ".asset";
        private const string MaterialFolder = "Assets/_Project/Art/Generated/Materials/Fx";
        private const string FxFolder = "Assets/_Project/Art/ThirdParty/HovlStudio/Fx";
        private const string HovlPack = "Assets/Hovl Studio/Magic effects pack/Prefabs/";

        /// <summary>Damage type, then the Hovl impact and area prefabs (paths under the pack's Prefabs folder).</summary>
        private static readonly (string Type, string Impact, string Area)[] Looks =
        {
            ("fire", "Hits and explosions/Explosion.prefab", "AoE effects/Red energy explosion.prefab"),
            ("cold", "Hits and explosions/Snow hit.prefab", "AoE effects/Snow AOE.prefab"),
            ("electricity", "Hits and explosions/Electro hit.prefab", "AoE effects/Laser AOE.prefab"),
            ("vitality", "Hits and explosions/Holy hit.prefab", "Hits and explosions/Holy hit.prefab"),
            // BB-4 (W17): nothing pink or violet for void; it's smoke and shadow (the game adds the dark itself).
            ("void", "Smoke effects/Smoke puff.prefab", "AoE effects/Smoke AOE explosion.prefab"),
            ("mental", "Sparks/Sparks explode pink.prefab", "AoE effects/Plexus AoE.prefab"),
            ("force", "Sparks/Sparks explode blue.prefab", "AoE effects/AoE slash blue.prefab"),
            ("sonic", "Sparks/Sparks explode yellow.prefab", "AoE effects/Ground AOE explosion.prefab"), // BB-4: was "sound", which no spell deals
            ("acid", "Hits and explosions/Green hit.prefab", "AoE effects/AoE slash green.prefab"),
            ("poison", "Hits and explosions/Green hit.prefab", "Smoke effects/Smoke puff.prefab"), // BB-4: a haze, not acid's slash
            ("physical", "Sparks/Sparks explode white.prefab", "AoE effects/Ground AOE explosion.prefab"),
        };

        private const string ShieldSpark = "Sparks/Sparks explode yellow.prefab";

        [MenuItem("CRPG/Art/Build Combat Effects")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();

            var library = AssetDatabase.LoadAssetAtPath<CombatFxLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<CombatFxLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            library.glow = SaveMaterial("Fx_SoftGlow", "Crpg/Effects/SoftGlow", m => m.SetColor("_Color", Color.white));
            library.flash = SaveMaterial("Fx_HitFlash", "Crpg/Effects/HitFlash", m => m.SetFloat("_Intensity", 1f));
            library.behind = SaveMaterial("Fx_BehindSilhouette", "Crpg/Effects/BehindSilhouette", m => m.SetFloat("_Margin", 0.4f));
            library.shade = SaveMaterial("Fx_SoftShade", "Crpg/Effects/SoftShade", m => m.SetColor("_Color", Color.white));

            var havePack = AssetDatabase.IsValidFolder(HovlPack.TrimEnd('/'));
            if (!havePack)
            {
                Debug.LogWarning("Combat effects: the Hovl 'Magic Effects FREE' pack isn't imported; combat will use plain particles.");
            }
            else
            {
                Directory.CreateDirectory(FxFolder);
                AssetDatabase.Refresh();
            }

            var made = new Dictionary<string, GameObject>();
            library.entries = Looks.Select(l => new CombatFxLibrary.Entry
            {
                damageType = l.Type,
                impact = havePack ? Copy(l.Impact, made) : null,
                area = havePack ? Copy(l.Area, made) : null,
            }).ToArray();
            library.shieldSpark = havePack ? Copy(ShieldSpark, made) : null;

            // QB-6: the life and accent effects' materials (they share the soft dots).
            EnsureFxLibrary();

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log($"Combat effects: library built with {made.Count} Hovl effects.");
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

        /// <summary>
        /// QB-6: builds (or refreshes) the life and accent effects' library (<see cref="FxLibrary"/>): the combat library's
        /// soft dots plus hard-edged facets, frost flakes and leaves (Crpg/Effects/HardFleck). Safe to call from any
        /// rebuild step; returns the library.
        /// </summary>
        public static FxLibrary EnsureFxLibrary()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FxLibraryPath));
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();
            var library = AssetDatabase.LoadAssetAtPath<FxLibrary>(FxLibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<FxLibrary>();
                AssetDatabase.CreateAsset(library, FxLibraryPath);
            }

            // The soft dots are the combat library's own: used as they are, made only where they're missing.
            library.glow = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Fx_SoftGlow.mat") ?? SaveMaterial("Fx_SoftGlow", "Crpg/Effects/SoftGlow", m => m.SetColor("_Color", Color.white));
            library.soft = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Fx_SoftShade.mat") ?? SaveMaterial("Fx_SoftShade", "Crpg/Effects/SoftShade", m => m.SetColor("_Color", Color.white));
            library.facet = SaveMaterial("Fx_Facet", "Crpg/Effects/HardFleck", m => Fleck(m, 0f, 0.06f, true));
            library.flake = SaveMaterial("Fx_Flake", "Crpg/Effects/HardFleck", m => Fleck(m, 1f, 0.1f, true));
            library.growth = SaveMaterial("Fx_Growth", "Crpg/Effects/HardFleck", m => Fleck(m, 2f, 0.12f, true));
            library.leaf = SaveMaterial("Fx_Leaf", "Crpg/Effects/HardFleck", m => Fleck(m, 2f, 0.08f, false));
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            return library;
        }

        private static void Fleck(Material material, float shape, float edge, bool additive)
        {
            material.SetColor("_Color", Color.white);
            material.SetFloat("_Shape", shape);
            material.SetFloat("_Edge", edge);
            material.SetFloat("_Additive", additive ? 1f : 0f);
            material.SetFloat("_SrcBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.SrcAlpha));
            material.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        }

        private static Material SaveMaterial(string name, string shaderName, Action<Material> setup)
        {
            var shader = Shader.Find(shaderName) ?? throw new InvalidOperationException($"Missing shader {shaderName}.");
            var path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            setup(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// An unpacked copy of a Hovl prefab with URP materials, set to play when spawned and to destroy nothing itself
        /// (the game removes it). Saved over the old copy, so its GUID stays.
        /// </summary>
        private static GameObject Copy(string prefab, Dictionary<string, GameObject> made)
        {
            if (made.TryGetValue(prefab, out var done))
            {
                return done;
            }

            var source = AssetDatabase.LoadAssetAtPath<GameObject>(HovlPack + prefab);
            if (source == null)
            {
                Debug.LogWarning($"Combat effects: {HovlPack}{prefab} is missing; that look falls back to plain particles.");
                return made[prefab] = null;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                ArtLookTestBuilder.RemapMaterials(instance, "HovlStudio");
                foreach (var system in instance.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = system.main;
                    main.playOnAwake = true;
                    main.loop = false;
                    main.stopAction = ParticleSystemStopAction.None;
                }

                // Hovl's demo scripts and lights we don't want (our own light flash does that job).
                foreach (var behaviour in instance.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    UnityEngine.Object.DestroyImmediate(behaviour);
                }

                foreach (var lamp in instance.GetComponentsInChildren<Light>(true))
                {
                    UnityEngine.Object.DestroyImmediate(lamp);
                }

                var path = $"{FxFolder}/{Path.GetFileNameWithoutExtension(prefab)}.prefab";
                var saved = PrefabUtility.SaveAsPrefabAsset(instance, path);
                return made[prefab] = saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }
    }
}
