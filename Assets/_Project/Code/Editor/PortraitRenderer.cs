using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Art;
using Crpg.Unity.Characters;
using Crpg.Unity.Content;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// V-2: renders every <c>portrait.*</c> from the person's in-game figure (the same Polytope outfit and colors the
    /// scene builders use, with the painted shader) into Art/Portraits/Resources/Portraits, and lays them out on a
    /// contact sheet. Run it again after any figure changes.
    /// </summary>
    public static class PortraitRenderer
    {
        public const string Folder = "Assets/_Project/Art/Portraits/Resources/Portraits";

        [MenuItem("CRPG/Art/Render Portraits")]
        public static void RenderAll()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var previous = EditorSceneManager.GetActiveScene().path;
            var portraits = ContentLoader.LoadFolder(ContentSource.DataRoot).Registry.OfType<PortraitData>().OrderBy(p => p.Id).ToList();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.15f, 0.17f);
            Directory.CreateDirectory(Folder);
            var shots = new List<(PortraitData data, Texture2D shot)>();
            foreach (var portrait in portraits)
            {
                var shot = Render(portrait);
                if (shot == null)
                {
                    Debug.LogWarning($"{portrait.Id}: no figure (the Polytope and Kevin Iglesias packs aren't imported).");
                    continue;
                }

                var path = $"{Folder}/{portrait.Id}.png";
                File.WriteAllBytes(path, shot.EncodeToPNG());
                shots.Add((portrait, shot));
                Debug.Log($"Rendered {path}");
            }

            AssetDatabase.Refresh();
            foreach (var (data, _) in shots)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath($"{Folder}/{data.Id}.png");
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            if (shots.Count > 0)
            {
                // X-2: the redone sheet, as JPG (docs/storage.md).
                ContactSheet(shots, "docs/screenshots/X-2-1.jpg");
            }

            Debug.Log($"Rendered {shots.Count} portraits");
            if (!Application.isBatchMode && !string.IsNullOrEmpty(previous))
            {
                EditorSceneManager.OpenScene(previous);
            }
        }

        public static void RenderFromCommandLine()
        {
            try
            {
                RenderAll();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// AA-1: a person whose figure in the game is now a Meshy model is photographed as that model (when it's built on
        /// this computer), so the portrait still matches who the player sees. Null for everyone else.
        /// </summary>
        private static Texture2D RenderMeshy(PortraitData portrait)
        {
            var character = MeshyCast.ForPortrait(portrait.Id);
            var figure = character != null ? MeshyCast.Spawn(character.slug) : null;
            if (figure == null)
            {
                return null;
            }

            try
            {
                figure.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = figure.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                animator.Update(0.6f); // the idle pose, as for the Polytope figures below
                var head = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
                if (head == null)
                {
                    head = figure.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Head");
                }

                // The studio frames by size: 1 is a grown human, so a halfling fills the frame the same way.
                var scale = character.height / 1.75f;
                var at = head != null ? head.position + (Vector3.up * 0.08f * scale) : new Vector3(0f, character.height * 0.92f, 0f);
                ColorUtility.TryParseHtmlString(portrait.Background, out var background);
                return PortraitStudio.Shoot(at, scale, background, Math.Abs(portrait.Id.GetHashCode() % 97));
            }
            finally
            {
                Object.DestroyImmediate(figure);
            }
        }

        private static Texture2D Render(PortraitData portrait)
        {
            var meshy = RenderMeshy(portrait);
            if (meshy != null)
            {
                return meshy;
            }

            var look = portrait.Figure;
            var (female, parts, colors, _) = GreyboxBuilder.LookOf(look);
            var figure = ArtLookTestBuilder.BuildTownsperson("Portrait " + portrait.Id.Replace("portrait.", string.Empty), female, parts, colors, Vector3.zero, 0f, painted: true);
            if (figure == null)
            {
                return null;
            }

            try
            {
                Object.DestroyImmediate(figure.GetComponent<LookTestWalker>());
                Object.DestroyImmediate(figure.GetComponent<NavMeshAgent>());
                var scale = (float)look.Scale;
                var breadth = (float)look.Breadth;
                figure.transform.localScale = new Vector3(scale * breadth, scale, scale * breadth);

                // The idle pose (not the bind pose's spread arms): run the animator a moment in the editor.
                var animator = figure.GetComponentInChildren<Animator>();
                animator.Rebind();
                animator.Update(0.6f);
                var head = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
                var at = head != null ? head.position + (Vector3.up * 0.08f * scale) : new Vector3(0f, 1.62f * scale, 0f);
                ColorUtility.TryParseHtmlString(portrait.Background, out var background);
                return PortraitStudio.Shoot(at, scale, background, Math.Abs(portrait.Id.GetHashCode() % 97));
            }
            finally
            {
                Object.DestroyImmediate(figure);
            }
        }

        /// <summary>All the portraits in a grid, each with its name under it.</summary>
        private static void ContactSheet(List<(PortraitData data, Texture2D shot)> shots, string path)
        {
            const int columns = 4;
            const int cellW = 300;
            const int cellH = 400;
            const int label = 44;
            var rows = (shots.Count + columns - 1) / columns;
            var width = columns * cellW;
            var height = rows * (cellH + label);
            var root = new GameObject("Contact Sheet");
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            try
            {
                var camera = new GameObject("Camera").AddComponent<Camera>();
                camera.transform.SetParent(root.transform, false);
                camera.orthographic = true;
                camera.orthographicSize = height / 2f;
                camera.transform.position = new Vector3(width / 2f, -height / 2f, -10f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.08f, 0.07f, 0.07f);
                camera.targetTexture = target;
                camera.enabled = false;
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                for (var i = 0; i < shots.Count; i++)
                {
                    var x = (i % columns) * cellW;
                    var y = -(i / columns) * (cellH + label);
                    var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    quad.transform.SetParent(root.transform, false);
                    quad.transform.position = new Vector3(x + (cellW / 2f), y - (cellH / 2f), 0f);
                    quad.transform.localScale = new Vector3(cellW - 8, cellH - 8, 1f);
                    var material = new Material(shader);
                    material.SetTexture("_BaseMap", shots[i].shot);
                    quad.GetComponent<MeshRenderer>().sharedMaterial = material;

                    var text = new GameObject("Name").AddComponent<TextMesh>();
                    text.transform.SetParent(root.transform, false);
                    text.transform.position = new Vector3(x + (cellW / 2f), y - cellH - (label / 2f), 0f);
                    text.font = font;
                    text.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                    text.text = shots[i].data.Name;
                    text.fontSize = 48;
                    text.characterSize = 4.2f;
                    text.anchor = TextAnchor.MiddleCenter;
                    text.color = new Color(0.9f, 0.85f, 0.75f);
                }

                camera.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                var sheet = new Texture2D(width, height, TextureFormat.RGB24, false);
                sheet.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                sheet.Apply();
                RenderTexture.active = previous;
                var full = Path.Combine(Path.GetDirectoryName(Application.dataPath), path);
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.WriteAllBytes(full, path.EndsWith(".jpg") ? sheet.EncodeToJPG(85) : sheet.EncodeToPNG());
                Debug.Log($"Saved {path}");
            }
            finally
            {
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(root);
            }
        }
    }
}
