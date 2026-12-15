using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Unity.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Crpg.Editor.Art
{
    /// <summary>
    /// CC-1 (Batch 11): opens scenes one by one and notes which materials their renderers use, which of those are on
    /// a fading wall or roof (a <see cref="Fadeable"/>), and which are not assets at all (made in the scene by a
    /// builder). Everything is kept as paths and GUIDs: opening the next scene unloads the last one's objects.
    /// </summary>
    public static class ArtLookScenes
    {
        public const string SceneFolder = "Assets/_Project/Scenes";

        /// <summary>One renderer's use of one material in one scene.</summary>
        public sealed class Use
        {
            public string Scene;
            public string Object;
            /// <summary>The material's asset path; empty when the material lives inside the scene.</summary>
            public string MaterialPath;
            public string MaterialName;
            public string Shader;
            public bool Fading;
            /// <summary>The material glows: its _EMISSION keyword is on and its glow colour is not black.</summary>
            public bool Glows;
            public string GlowMapName;
            /// <summary>Texture slots that point at a file that is gone (not slots left empty on purpose).</summary>
            public string MissingTextures;
            /// <summary>The shader has a _Fade property (walls and roofs need it to turn see-through).</summary>
            public bool CanFade;
        }

        /// <summary>What the check needs to know of a material, read while it is loaded.</summary>
        public sealed class Facts
        {
            public bool Glows;
            public string GlowMapName = string.Empty;
            public string MissingTextures = string.Empty;
            public bool CanFade;
        }

        public static Facts FactsOf(Material material)
        {
            var facts = new Facts { CanFade = material.HasProperty("_Fade") };
            if (material.HasProperty("_EmissionColor") && material.IsKeywordEnabled("_EMISSION"))
            {
                facts.Glows = material.GetColor("_EmissionColor").maxColorComponent > 0.001f;
                var map = material.HasProperty("_EmissionMap") ? material.GetTexture("_EmissionMap") : null;
                facts.GlowMapName = map != null ? map.name : string.Empty;
            }

            // A slot whose texture file is gone still holds the reference: null object, non-zero ID.
            var missing = new List<string>();
            var textures = new SerializedObject(material).FindProperty("m_SavedProperties.m_TexEnvs");
            for (var i = 0; textures != null && i < textures.arraySize; i++)
            {
                var slot = textures.GetArrayElementAtIndex(i);
                var texture = slot.FindPropertyRelative("second.m_Texture");
                if (texture != null && texture.objectReferenceValue == null && !texture.objectReferenceEntityIdValue.Equals(default(EntityId)))
                {
                    var name = slot.FindPropertyRelative("first").stringValue;
                    if (material.HasProperty(name))
                    {
                        missing.Add(name);
                    }
                }
            }

            facts.MissingTextures = string.Join(", ", missing);
            return facts;
        }

        public sealed class Scan
        {
            public readonly List<string> Scenes = new List<string>();
            public readonly List<string> MissingScenes = new List<string>();
            public readonly List<Use> Uses = new List<Use>();
            /// <summary>Renderers with an empty material slot: "scene: object".</summary>
            public readonly List<string> EmptySlots = new List<string>();

            /// <summary>GUIDs of material assets used under a Fadeable in any scanned scene.</summary>
            public HashSet<string> FadingGuids() =>
                new HashSet<string>(Uses.Where(u => u.Fading && !string.IsNullOrEmpty(u.MaterialPath)).Select(u => AssetDatabase.AssetPathToGUID(u.MaterialPath)));

            public ILookup<string, string> ScenesByMaterialPath() =>
                Uses.Where(u => !string.IsNullOrEmpty(u.MaterialPath)).Select(u => (u.MaterialPath, u.Scene)).Distinct().ToLookup(p => p.MaterialPath, p => Path.GetFileNameWithoutExtension(p.Scene));
        }

        /// <summary>The scenes of the build list that are switched on.</summary>
        public static List<string> BuildScenes() =>
            EditorBuildSettings.scenes.Where(s => s.enabled && !string.IsNullOrEmpty(s.path)).Select(s => s.path).ToList();

        /// <summary>The build list plus every scene under Assets/_Project/Scenes (the developer review scenes too).</summary>
        public static List<string> AllProjectScenes()
        {
            var scenes = BuildScenes();
            foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { SceneFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!scenes.Contains(path))
                {
                    scenes.Add(path);
                }
            }

            return scenes;
        }

        /// <summary>
        /// Opens each scene and calls <paramref name="visit"/> on it (still open) after noting its materials. Leaves an
        /// empty scene open at the end, so nothing scanned can be saved by accident.
        /// </summary>
        public static Scan Run(IEnumerable<string> scenePaths, Action<string> visit = null)
        {
            var scan = new Scan();
            foreach (var path in scenePaths)
            {
                if (!File.Exists(path))
                {
                    scan.MissingScenes.Add(path);
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                scan.Scenes.Add(path);
                var fading = new HashSet<Renderer>();
                var facts = new Dictionary<Material, Facts>();
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var fadeable in root.GetComponentsInChildren<Fadeable>(true))
                    {
                        fading.UnionWith(fadeable.GetComponentsInChildren<Renderer>(true));
                    }
                }

                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                    {
                        Note(scan, path, renderer, fading.Contains(renderer), facts);
                    }
                }

                visit?.Invoke(path);
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            return scan;
        }

        private static void Note(Scan scan, string scenePath, Renderer renderer, bool fading, Dictionary<Material, Facts> known)
        {
            foreach (var material in renderer.sharedMaterials)
            {
                if (material == null)
                {
                    // A particle system that draws no trails has an empty second slot by design.
                    if (!(renderer is ParticleSystemRenderer))
                    {
                        scan.EmptySlots.Add($"{Path.GetFileNameWithoutExtension(scenePath)}: {PathOf(renderer.transform)}");
                    }

                    continue;
                }

                if (!known.TryGetValue(material, out var facts))
                {
                    known[material] = facts = FactsOf(material);
                }

                scan.Uses.Add(new Use
                {
                    Glows = facts.Glows,
                    GlowMapName = facts.GlowMapName,
                    MissingTextures = facts.MissingTextures,
                    CanFade = facts.CanFade,
                    Scene = scenePath,
                    Object = PathOf(renderer.transform),
                    MaterialPath = AssetDatabase.GetAssetPath(material) ?? string.Empty,
                    MaterialName = material.name,
                    Shader = material.shader != null ? material.shader.name : "(no shader)",
                    Fading = fading,
                });
            }
        }

        public static string PathOf(Transform transform)
        {
            var parts = new List<string>();
            for (var at = transform; at != null && parts.Count < 4; at = at.parent)
            {
                parts.Add(at.name);
            }

            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
