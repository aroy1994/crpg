using System.Collections.Generic;
using Crpg.Game.Audio;
using UnityEngine;

namespace Crpg.Unity.Audio
{
    /// <summary>
    /// PT-1: the story sounds <see cref="SoundSynth"/> makes from numbers (the blast, a rockfall, the Mark's cold),
    /// turned into clips once and kept. They play through the mixer's Effects group, so the player's Effects and Master
    /// volumes apply to them like any recorded effect. Yarn plays them with <c>&lt;&lt;sfx blast&gt;&gt;</c>.
    /// </summary>
    public static class SynthSounds
    {
        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();

        /// <summary>The names asked for, newest last (tests check the story asks for them).</summary>
        public static List<string> Asked { get; } = new List<string>();

        /// <summary>The clip for a sound name, made the first time; null for a name it doesn't know.</summary>
        public static AudioClip Clip(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            if (Clips.TryGetValue(name, out var clip) && clip != null)
            {
                return clip;
            }

            var samples = SoundSynth.Make(name);
            if (samples == null)
            {
                return null;
            }

            clip = AudioClip.Create("Synth " + name, samples.Length, 1, SoundSynth.SampleRate, false);
            clip.SetData(samples, 0);
            Clips[name] = clip;
            return clip;
        }

        /// <summary>Plays a sound once, flat (not placed in the world). Unknown names warn and play nothing.</summary>
        public static void Play(string name, float volume = 1f)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            Asked.Add(name);
            if (Asked.Count > 100)
            {
                Asked.RemoveRange(0, 50);
            }

            var clip = Clip(name);
            if (clip == null)
            {
                Debug.LogWarning($"No sound called \"{name}\" (known: {string.Join(", ", SoundSynth.All)}).");
                return;
            }

            AudioDirector.PlayClip(clip, volume);
        }
    }
}
