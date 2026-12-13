using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crpg.Unity.Audio
{
    /// <summary>
    /// U-6: the clips the audio cues name, built by the editor (CRPG > Audio > Build Audio Library) into a Resources
    /// folder. Cue data names clips by asset path; this turns a path into the clip. A path whose pack isn't imported
    /// has no clip, and that cue stays silent.
    /// </summary>
    public sealed class AudioLibrary : ScriptableObject
    {
        public const string ResourceName = "AudioLibrary";

        [Serializable]
        public sealed class Entry
        {
            public string path;
            public AudioClip clip;
        }

        public Entry[] entries = new Entry[0];

        private Dictionary<string, AudioClip> _byPath;
        private static AudioLibrary _loaded;
        private static bool _tried;

        public static AudioLibrary Load()
        {
            if (!_tried)
            {
                _tried = true;
                _loaded = Resources.Load<AudioLibrary>(ResourceName);
            }

            return _loaded;
        }

        public AudioClip Clip(string path)
        {
            if (_byPath == null)
            {
                _byPath = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
                foreach (var entry in entries)
                {
                    if (entry != null && !string.IsNullOrEmpty(entry.path) && entry.clip != null)
                    {
                        _byPath[entry.path] = entry.clip;
                    }
                }
            }

            return path != null && _byPath.TryGetValue(path, out var clip) ? clip : null;
        }
    }
}
