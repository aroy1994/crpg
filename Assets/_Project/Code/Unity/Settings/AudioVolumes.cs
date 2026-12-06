using Crpg.Game.Settings;
using UnityEngine;
using UnityEngine.Audio;

namespace Crpg.Unity.Settings
{
    /// <summary>
    /// B-8: the five volume sliders. There is no audio yet: the master volume drives the listener, and when the game's
    /// mixer exists (Resources/Audio/GameMixer with exposed MasterVolume, MusicVolume, EffectsVolume, VoiceVolume and
    /// AmbientVolume parameters) each slider sets its group in decibels.
    /// </summary>
    public static class AudioVolumes
    {
        public const string MixerResource = "Audio/GameMixer";

        public static readonly string[] Parameters = { "MasterVolume", "MusicVolume", "EffectsVolume", "VoiceVolume", "AmbientVolume" };

        private static AudioMixer _mixer;
        private static bool _looked;

        public static AudioMixer Mixer
        {
            get
            {
                if (!_looked)
                {
                    _looked = true;
                    _mixer = Resources.Load<AudioMixer>(MixerResource);
                }

                return _mixer;
            }
        }

        public static void Apply(AudioOptionsData audio)
        {
            AudioListener.volume = audio.Master;
            var mixer = Mixer;
            if (mixer == null)
            {
                return;
            }

            var values = new[] { audio.Master, audio.Music, audio.Effects, audio.Voice, audio.Ambient };
            for (var i = 0; i < Parameters.Length; i++)
            {
                mixer.SetFloat(Parameters[i], ToDecibels(values[i]));
            }
        }

        /// <summary>Slider 0-1 to mixer decibels (silent at 0, 0 dB at full).</summary>
        public static float ToDecibels(float volume) => volume <= 0.0001f ? -80f : Mathf.Log10(volume) * 20f;
    }
}
