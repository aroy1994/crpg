using Crpg.Game.Audio;
using Crpg.Game.Story;
using Crpg.Unity.Audio;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// PT-1 (owner playtest item 5): the Mark's cold, the effect behind dreams and the Mark's touch. While it is on, the
    /// scene dims and loses its colour (a global post-process volume of our own, weighted by how cold it is), the
    /// screen's edges frost over in the Mark's violet (drawn by the dialogue panel's overlay, which reads
    /// <see cref="Amount"/>), and a cold rush swells in; when it lifts, a release sighs out. Timing lives in
    /// <see cref="MarkChillCurve"/>. One per scene, made on first use.
    /// </summary>
    public sealed class MarkChill : MonoBehaviour
    {
        /// <summary>How much colour the scene loses at full cold (URP saturation, -100 is grey).</summary>
        private const float Saturation = -70f;

        /// <summary>How much darker it gets at full cold (stops of exposure).</summary>
        private const float Exposure = -0.9f;

        /// <summary>A faint cold violet over what's left of the colour (W17: the Mark is violet).</summary>
        private static readonly Color Tint = new Color(0.86f, 0.83f, 1f);

        private static MarkChill _instance;

        private readonly MarkChillCurve _curve = new MarkChillCurve();
        private Volume _volume;
        private VolumeProfile _profile;
        private AudioSource _rush;
        private float _rushVolume;

        /// <summary>How cold it is now as shown, 0 to 1 (eased). 0 when there is no chill in the scene.</summary>
        public static float Amount => _instance == null ? 0f : (float)_instance._curve.Eased;

        /// <summary>The slow shimmer, 0 to 1, for the frost to breathe with.</summary>
        public static float Shimmer => (float)MarkChillCurve.Shimmer(Time.unscaledTime);

        private static MarkChill Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new GameObject("Mark Chill").AddComponent<MarkChill>();
                }

                return _instance;
            }
        }

        /// <summary>A dream's cold: on while it lasts.</summary>
        public static void Hold(bool on)
        {
            if (!on && _instance == null)
            {
                return;
            }

            Instance._curve.Hold(on);
        }

        /// <summary>A touch of the Mark: the cold comes in to <paramref name="strength"/> and lifts after a few seconds.</summary>
        public static void Touch(float seconds, float strength) => Instance._curve.Pulse(seconds, strength);

        private void Awake() => _instance = this;

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }

            if (_profile != null)
            {
                Destroy(_profile);
            }
        }

        private void Update()
        {
            switch (_curve.Step(Time.unscaledDeltaTime))
            {
                case ChillChange.Began:
                    StartRush();
                    break;
                case ChillChange.Released:
                    SynthSounds.Play(SoundSynth.ColdRelease, 0.8f);
                    break;
            }

            var amount = (float)_curve.Eased;
            if (_volume != null || amount > 0f)
            {
                EnsureVolume();
                _volume.weight = amount;
                _volume.enabled = amount > 0f;
            }

            if (_rush != null && _rush.isPlaying)
            {
                // The rush rides the cold: full while it comes in or holds, and fades as it lifts.
                _rush.volume = _rushVolume * Mathf.Clamp01(amount * 1.4f);
            }
        }

        private void StartRush()
        {
            var clip = SynthSounds.Clip(SoundSynth.ColdRush);
            if (clip == null)
            {
                return;
            }

            if (_rush == null)
            {
                _rush = gameObject.AddComponent<AudioSource>();
                _rush.playOnAwake = false;
                _rush.loop = false;
                _rush.spatialBlend = 0f;
                _rush.outputAudioMixerGroup = AudioDirector.MixerGroup(AudioDirector.EffectsGroup);
            }

            SynthSounds.Asked.Add(SoundSynth.ColdRush);
            _rushVolume = 0.75f;
            _rush.clip = clip;
            _rush.volume = 0f;
            _rush.Play();
        }

        private void EnsureVolume()
        {
            if (_volume != null)
            {
                return;
            }

            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.name = "Mark Chill (runtime)";
            var colour = _profile.Add<ColorAdjustments>(true);
            colour.saturation.Override(Saturation);
            colour.postExposure.Override(Exposure);
            colour.colorFilter.Override(Tint);
            _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            // Over the scene's own grade, which it blends towards grey and dark by its weight.
            _volume.priority = 200f;
            _volume.sharedProfile = _profile;
            _volume.weight = 0f;
        }
    }
}
