using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Content;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// 4-10, CRPG → Content Packs: keeps one Addressables group per pack in step with the pack folders (for player
    /// builds), and switches the test DLC in or out of play mode and builds. See docs/content-packs.md.
    /// </summary>
    public static class ContentPackMenu
    {
        public const string TestDlcId = "pack.test-dlc";
        public const string IncludeInBuildsPref = "CRPG.IncludeTestDlcInBuilds";

        private const string PlayModeItem = "CRPG/Content Packs/Include Test DLC in Play Mode";
        private const string BuildItem = "CRPG/Content Packs/Include Test DLC in Builds";

        [MenuItem("CRPG/Content Packs/Update Addressables Groups")]
        public static void UpdateGroups()
        {
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            var projectRoot = Path.GetDirectoryName(Application.dataPath);
            foreach (var folder in ContentSource.PackFolders())
            {
                var source = PackSource.FromFolder(folder);
                var id = source.Manifest.Id;
                var group = settings.FindGroup(GroupName(id))
                    ?? settings.CreateGroup(GroupName(id), false, false, true, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
                var label = AddressablePacks.ContentLabel(id);
                settings.AddLabel(AddressablePacks.ManifestLabel);
                settings.AddLabel(label);

                var wanted = new HashSet<string>();
                Add(settings, group, AssetPath(projectRoot, Path.Combine(folder, PackManifest.FileName)), AddressablePacks.Address(id, PackManifest.FileName), AddressablePacks.ManifestLabel, wanted);
                foreach (var file in source.Files)
                {
                    Add(settings, group, AssetPath(projectRoot, Path.Combine(folder, file.RelativePath)), AddressablePacks.Address(id, file.RelativePath), label, wanted);
                }

                // Files deleted or moved out of the pack leave the group too.
                foreach (var stale in group.entries.Where(e => !wanted.Contains(e.guid)).ToList())
                {
                    group.RemoveAssetEntry(stale, false);
                }

                var schema = group.GetSchema<BundledAssetGroupSchema>();
                schema.IncludeInBuild = id != TestDlcId || EditorPrefs.GetBool(IncludeInBuildsPref, false);
                EditorUtility.SetDirty(group);
            }

            settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
            AssetDatabase.SaveAssets();
            Debug.Log("Content pack groups updated.");
        }

        /// <summary>Batch mode: -executeMethod Crpg.Editor.ContentPackMenu.UpdateGroupsFromCommandLine</summary>
        public static void UpdateGroupsFromCommandLine()
        {
            try
            {
                UpdateGroups();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Updates the groups, then builds the Addressables content a player build ships with.</summary>
        [MenuItem("CRPG/Content Packs/Build Addressables Content")]
        public static void BuildContent()
        {
            UpdateGroups();
            AddressableAssetSettings.BuildPlayerContent(out var result);
            if (!string.IsNullOrEmpty(result.Error))
            {
                throw new InvalidOperationException("Addressables build failed: " + result.Error);
            }

            Debug.Log($"Addressables content built in {result.Duration:0.0}s: {result.OutputPath}");
        }

        /// <summary>Batch mode: -executeMethod Crpg.Editor.ContentPackMenu.BuildContentFromCommandLine</summary>
        public static void BuildContentFromCommandLine()
        {
            try
            {
                BuildContent();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem(PlayModeItem)]
        public static void TogglePlayMode()
        {
            var excluded = new HashSet<string>(ContentSource.ExcludedPacks);
            if (!excluded.Remove(TestDlcId))
            {
                excluded.Add(TestDlcId);
            }

            EditorPrefs.SetString(ContentSource.ExcludedPacksPref, string.Join(",", excluded));
            ContentSource.Reload();
        }

        [MenuItem(PlayModeItem, true)]
        private static bool TogglePlayModeCheck()
        {
            Menu.SetChecked(PlayModeItem, !ContentSource.ExcludedPacks.Contains(TestDlcId));
            return !EditorApplication.isPlaying;
        }

        [MenuItem(BuildItem)]
        public static void ToggleBuild()
        {
            EditorPrefs.SetBool(IncludeInBuildsPref, !EditorPrefs.GetBool(IncludeInBuildsPref, false));
            UpdateGroups();
        }

        [MenuItem(BuildItem, true)]
        private static bool ToggleBuildCheck()
        {
            Menu.SetChecked(BuildItem, EditorPrefs.GetBool(IncludeInBuildsPref, false));
            return true;
        }

        private static string GroupName(string packId) => "Pack " + packId;

        private static string AssetPath(string projectRoot, string fullPath)
        {
            return Path.GetFullPath(fullPath).Substring(Path.GetFullPath(projectRoot).Length + 1).Replace('\\', '/');
        }

        private static void Add(AddressableAssetSettings settings, AddressableAssetGroup group, string assetPath, string address, string label, HashSet<string> wanted)
        {
            var guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(guid))
            {
                Debug.LogWarning($"Not an asset yet (reimport the project): {assetPath}");
                return;
            }

            var entry = settings.CreateOrMoveEntry(guid, group, false, false);
            entry.address = address;
            entry.labels.Clear();
            entry.SetLabel(label, true, true, false);
            wanted.Add(guid);
        }
    }
}
