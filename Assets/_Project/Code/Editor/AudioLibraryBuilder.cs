using System;
using System.IO;
using System.Linq;
using Crpg.Unity.Audio;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// U-6: gathers every clip the audio cues name (Data/Audio/*.json) into the audio library, so the game can find them
    /// at run time. Paths whose pack isn't imported are kept with no clip (silent) and listed in the log.
    /// </summary>
    public static class AudioLibraryBuilder
    {
        public const string LibraryPath = "Assets/_Project/Audio/Resources/" + AudioLibrary.ResourceName + ".asset";
        private const string CueFolder = "Assets/_Project/Data/Audio";

        [MenuItem("CRPG/Audio/Build Audio Library")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));
            AssetDatabase.Refresh();
            var paths = Directory.GetFiles(CueFolder, "audio.*.json")
                .SelectMany(file => (JObject.Parse(File.ReadAllText(file))["clips"] as JArray)?.Select(c => (string)c) ?? Enumerable.Empty<string>())
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToList();

            var library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<AudioLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            library.entries = paths.Select(p => new AudioLibrary.Entry { path = p, clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p) }).ToArray();
            foreach (var missing in library.entries.Where(e => e.clip == null))
            {
                Debug.LogWarning($"Audio library: no clip at {missing.path} (its pack isn't imported); that cue stays silent.");
            }

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log($"Audio library: {library.entries.Count(e => e.clip != null)} of {library.entries.Length} clips found.");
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
    }
}
