using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor.Art
{
    /// <summary>
    /// CC-0 (Batch 11): the rollback. Before the art switch changes a material (or a URP asset under
    /// Assets/Settings), a copy of the file as it was goes to <c>Assets/_Project/Art/Legacy/</c>, and
    /// <c>legacy-map.json</c> records which asset each copy belongs to. "Restore Painted Look" writes each copy's
    /// contents back INTO the original file, so the original keeps its GUID and every scene and prefab that points
    /// at it keeps working.
    /// The first copy wins: backing an asset up a second time changes nothing, so the Legacy folder always holds the
    /// look from before the batch.
    /// </summary>
    public static class ArtLegacy
    {
        public const string MapPath = ArtLookRules.LegacyRoot + "/legacy-map.json";
        public const string StatePath = ArtLookRules.LegacyRoot + "/art-look.json";
        public const string RestoreLog = "Logs/art-restore.txt";

        private static ArtLookRules.LegacyMap _map;
        private static ArtLookRules.LookState _state;

        // ---- For the other helpers ----

        /// <summary>
        /// Copies an asset (a material, a URP asset, a renderer, a Volume profile) to the Legacy folder before you
        /// change it. Safe to call every time: only the first call for an asset makes a copy. Returns true when a copy
        /// was made now.
        /// </summary>
        public static bool BackUp(UnityEngine.Object asset)
        {
            var path = asset != null ? AssetDatabase.GetAssetPath(asset) : null;
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogWarning("ArtLegacy.BackUp: not an asset, nothing copied: " + (asset != null ? asset.name : "null"));
                return false;
            }

            // What is on disk must be what the asset is now, or the copy would be older than the asset.
            AssetDatabase.SaveAssetIfDirty(asset);
            var made = BackUpFile(path);
            if (made)
            {
                SaveMap();
                AssetDatabase.ImportAsset(ArtLookRules.LegacyPathFor(path));
            }

            return made;
        }

        // ---- Copies ----

        /// <summary>
        /// Copies the asset's file as it is on disk. No import and no save of the map: a batch calls
        /// <see cref="SaveMap"/> and AssetDatabase.Refresh once at its end. False when a copy already exists.
        /// </summary>
        public static bool BackUpFile(string assetPath, ArtLookRules.LegacyMap map = null)
        {
            var original = ArtLookRules.Normalize(assetPath);
            var guid = AssetDatabase.AssetPathToGUID(original);
            map ??= Map;
            var known = map.ForOriginal(original, guid);
            if (known != null && File.Exists(known.Legacy))
            {
                return false;
            }

            if (!File.Exists(original))
            {
                Debug.LogWarning("ArtLegacy: no file to copy at " + original);
                return false;
            }

            var legacy = ArtLookRules.LegacyPathFor(original);
            Directory.CreateDirectory(Path.GetDirectoryName(legacy));
            File.Copy(original, legacy, true);
            map.Set(legacy, original, guid);
            return true;
        }

        public static bool HasCopy(string assetPath)
        {
            var entry = Map.ForOriginal(assetPath, AssetDatabase.AssetPathToGUID(assetPath));
            return entry != null && File.Exists(entry.Legacy);
        }

        public static ArtLookRules.LegacyMap Map => _map ??= ArtLookRules.LegacyMap.FromJson(File.Exists(MapPath) ? File.ReadAllText(MapPath) : null);

        public static void SaveMap()
        {
            Directory.CreateDirectory(ArtLookRules.LegacyRoot);
            WriteIfChanged(MapPath, Map.ToJson() + "\n");
        }

        /// <summary>Forget what is cached (the self-test works on its own map and puts the real one back).</summary>
        public static void Reload()
        {
            _map = null;
            _state = null;
        }

        // ---- Which look is live ----

        public static ArtLookRules.LookState State => _state ??= ArtLookRules.LookState.FromJson(File.Exists(StatePath) ? File.ReadAllText(StatePath) : null);

        public static void SaveState()
        {
            Directory.CreateDirectory(ArtLookRules.LegacyRoot);
            WriteIfChanged(StatePath, State.ToJson() + "\n");
        }

        private static void WriteIfChanged(string path, string text)
        {
            if (!File.Exists(path) || File.ReadAllText(path) != text)
            {
                File.WriteAllText(path, text);
            }
        }

        // ---- Restore ----

        [MenuItem("CRPG/Art/Restore Painted Look")]
        public static void RestoreMenu()
        {
            if (!EditorUtility.DisplayDialog("Restore Painted Look",
                $"Put every material (and URP asset) that has a copy in {ArtLookRules.LegacyRoot} back as it was before the art switch?\n\n" +
                "The scene builders will build in the painted look until Convert To URP Lit is run again.", "Restore", "Cancel"))
            {
                return;
            }

            var report = RestoreAll();
            EditorUtility.DisplayDialog("Restore Painted Look", report.Summary + "\n\nDetails: " + RestoreLog, "OK");
        }

        /// <summary>Batch mode: -executeMethod Crpg.Editor.Art.ArtLegacy.RestoreFromCommandLine</summary>
        public static void RestoreFromCommandLine() => ArtLookConverter.RunAndExit(() =>
        {
            var report = RestoreAll();
            return report.Failed.Count == 0;
        });

        public sealed class RestoreReport
        {
            public readonly List<string> Restored = new List<string>();
            public readonly List<string> AlreadyTheSame = new List<string>();
            public readonly List<string> Failed = new List<string>();

            public string Summary => $"Restored {Restored.Count}, already as they were {AlreadyTheSame.Count}, failed {Failed.Count}.";
        }

        /// <summary>
        /// Writes every legacy copy back into its original and marks the painted look as live. Safe to run twice.
        /// </summary>
        public static RestoreReport RestoreAll()
        {
            AssetDatabase.SaveAssets();
            var report = new RestoreReport();
            RestoreEntries(Map, report);

            State.Look = ArtLookRules.LookState.Painted;
            SaveState();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var lines = new List<string>
            {
                "Restore Painted Look (" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ")",
                report.Summary,
                "The look is now: painted (the scene builders keep it until Convert To URP Lit is run again).",
                "Assets made new by the art switch have no legacy copy and are left as they are.",
                string.Empty,
            };
            lines.AddRange(report.Failed.Select(f => "FAILED " + f));
            lines.AddRange(report.Restored.Select(r => "restored " + r));
            Directory.CreateDirectory("Logs");
            File.WriteAllLines(RestoreLog, lines);
            Debug.Log("ART RESTORE: " + report.Summary + " Report: " + RestoreLog);
            return report;
        }

        /// <summary>Writes the copies of one map back (no refresh: the caller does that once).</summary>
        public static void RestoreEntries(ArtLookRules.LegacyMap map, RestoreReport report)
        {
            foreach (var entry in map.Entries.ToList())
            {
                RestoreEntry(entry, report);
            }
        }

        private static void RestoreEntry(ArtLookRules.LegacyEntry entry, RestoreReport report)
        {
            // The GUID finds the original even if it was moved or renamed since the copy was made.
            var byGuid = string.IsNullOrEmpty(entry.Guid) ? null : AssetDatabase.GUIDToAssetPath(entry.Guid);
            var original = !string.IsNullOrEmpty(byGuid) && File.Exists(byGuid) ? byGuid : entry.Original;
            if (!File.Exists(entry.Legacy))
            {
                report.Failed.Add($"{original}: its legacy copy {entry.Legacy} is missing");
                return;
            }

            if (!File.Exists(original))
            {
                report.Failed.Add($"{original}: the asset no longer exists (legacy copy {entry.Legacy} kept)");
                return;
            }

            if (SameBytes(entry.Legacy, original))
            {
                report.AlreadyTheSame.Add(original);
                return;
            }

            // Bytes into the same file: the .meta (and so the GUID) is untouched, and references inside the file are
            // by local ID, which a copy keeps.
            File.Copy(entry.Legacy, original, true);
            report.Restored.Add(original);
        }

        public static bool SameBytes(string a, string b)
        {
            var left = new FileInfo(a);
            var right = new FileInfo(b);
            return left.Exists && right.Exists && left.Length == right.Length && File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b));
        }
    }
}
