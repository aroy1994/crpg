using System;
using System.IO;
using UMA;
using UMA.CharacterSystem;
using UnityEditor;
using UnityEditor.Formats.Fbx.Exporter;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Crpg.Editor.Uma
{
    /// <summary>
    /// Saves UMA's two human base bodies as skinned FBX files, in their bind pose, so new body parts
    /// (muzzles, beaks, tails: Model queue MQ-16 and MQ-17) can be modelled in Blender against them and
    /// skinned to UMA's own bones. The files go outside the project; they are reference meshes, not game assets.
    /// </summary>
    public static class UmaBaseBodyExport
    {
        private static readonly string[] Races = { "Human Male 3.0", "Human Female 3.0" };

        public static void FromCommandLine()
        {
            var folder = Environment.GetEnvironmentVariable("CRPG_UMA_EXPORT_DIR");
            if (string.IsNullOrEmpty(folder))
            {
                folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "CRPG-blender-out", "r3", "uma", "in");
            }

            var ok = Export(folder);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("CRPG/UMA/Export Human Base Bodies as FBX")]
        public static void FromMenu()
        {
            var folder = EditorUtility.SaveFolderPanel("Export UMA base bodies", "", "");
            if (!string.IsNullOrEmpty(folder) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Export(folder);
            }
        }

        public static bool Export(string folder)
        {
            Directory.CreateDirectory(folder);
            // UMA puts its generator in a loaded scene, so the export starts an empty one of its own.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var indexer = UMAAssetIndexer.Instance;
            var generator = indexer != null ? indexer.Generator : null;
            if (generator == null)
            {
                Debug.LogError("UMA base body export: UMA has no generator (is UMA set up?)");
                return false;
            }

            var ok = true;
            foreach (var race in Races)
            {
                if (indexer.GetRace(race) == null)
                {
                    Debug.LogError($"UMA base body export: race \"{race}\" is not in UMA's library");
                    ok = false;
                    continue;
                }

                var go = new GameObject(race.Replace(" ", "").Replace(".", ""));
                go.SetActive(false);
                var avatar = go.AddComponent<DynamicCharacterAvatar>();
                avatar.editorTimeGeneration = false;
                avatar.activeRace.name = race;
                avatar.BuildCharacterEnabled = false;
                go.SetActive(true);
                avatar.activeRace.SetRaceData();
                avatar.BuildCharacter(true, true);
                generator.GenerateSingleUMA(avatar, true);
                generator.Clear();

                // Bind pose, not whatever pose the animator last wrote.
                var animator = go.GetComponentInChildren<Animator>();
                if (animator != null)
                {
                    animator.enabled = false;
                }

                foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    ResetToBindPose(smr);
                }

                var path = Path.Combine(folder, go.name + ".fbx");
                var exported = ModelExporter.ExportObject(path, go, new ExportModelOptions { ExportFormat = ExportFormat.Binary, ExportUnrendered = true });
                var renderers = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var verts = 0;
                var bones = 0;
                foreach (var r in renderers)
                {
                    verts += r.sharedMesh != null ? r.sharedMesh.vertexCount : 0;
                    bones = Math.Max(bones, r.bones.Length);
                }

                Debug.Log($"UMA base body export: {race} -> {exported ?? "FAILED"} ({renderers.Length} skinned renderers, {verts} vertices, {bones} bones)");
                ok &= exported != null && renderers.Length > 0;
                UnityEngine.Object.DestroyImmediate(go);
            }

            return ok;
        }

        private static void ResetToBindPose(SkinnedMeshRenderer smr)
        {
            var mesh = smr.sharedMesh;
            if (mesh == null || mesh.bindposes == null || mesh.bindposes.Length != smr.bones.Length)
            {
                return;
            }

            var rootToWorld = smr.transform.localToWorldMatrix;
            for (var i = 0; i < smr.bones.Length; i++)
            {
                var bone = smr.bones[i];
                if (bone == null)
                {
                    continue;
                }

                var world = rootToWorld * mesh.bindposes[i].inverse;
                bone.position = world.GetColumn(3);
                bone.rotation = world.rotation;
            }
        }
    }
}
