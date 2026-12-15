using Crpg.Data;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.Audio
{
    /// <summary>
    /// BB-3: a sound that belongs to a spot (the forge, a fire, the river, a ward stone). It loops a "place" cue and is
    /// loud near the spot and gone a little way off. "Near" is measured from what the camera is looking at, not from
    /// the camera: the game's camera hangs 20 m or more overhead, so Unity's own 3D falloff (which measures from the
    /// listener on the camera) would make everything on the ground equally far away. The sound also leans left or
    /// right with where the spot is on screen. The scene builders place these (GreyboxBuilder.Sounds.cs). A cue with
    /// no clip is silence, never an error.
    /// </summary>
    public sealed class PlaceSound : MonoBehaviour
    {
        private const float CheckEvery = 0.25f;

        [SerializeField, Tooltip("The place cue to loop (audio.place.*).")]
        private string cueId;

        [SerializeField, Tooltip("Within this many metres the sound is at full volume.")]
        private float fullWithin = 3f;

        [SerializeField, Tooltip("Beyond this many metres it can't be heard.")]
        private float goneBeyond = 16f;

        [SerializeField, Tooltip("First hour of the day it sounds (0-23); -1 for all day and night.")]
        private int fromHour = -1;

        [SerializeField, Tooltip("The hour it stops (a market packs up at dusk).")]
        private int toHour = -1;

        private AudioSource _source;
        private AudioCueData _cue;
        private Transform _ears;
        private Camera _camera;
        private float _nextCheck;
        private float _target;
        private bool _looked;

        public string CueId => cueId;

        public float FullWithin => fullWithin;

        public float GoneBeyond => goneBeyond;

        /// <summary>The volume it is heading for (0 when out of earshot, out of hours or without a clip); tests read it.</summary>
        public float TargetVolume => _target;

        public bool HasClip => _source != null && _source.clip != null;

        /// <summary>Set up from builder code.</summary>
        public void Set(string cue, float full, float gone, int from = -1, int to = -1)
        {
            cueId = cue;
            fullWithin = Mathf.Max(0f, full);
            goneBeyond = Mathf.Max(fullWithin + 0.1f, gone);
            fromHour = from;
            toHour = to;
        }

        /// <summary>0 to 1: how much of the sound reaches a listener this many metres away.</summary>
        public static float Falloff(float distance, float full, float gone)
        {
            if (distance <= full)
            {
                return 1f;
            }

            if (distance >= gone)
            {
                return 0f;
            }

            var t = 1f - ((distance - full) / (gone - full));
            return t * t; // quieter quickly at first, then a long faint tail: closer to how distance sounds than a straight line
        }

        /// <summary>True when the hour is one this sound plays in (always, without hours set; the range may cross midnight).</summary>
        public static bool InHours(long clockMinutes, int from, int to)
        {
            if (from < 0 || to < 0 || from == to)
            {
                return true;
            }

            var hour = (int)((clockMinutes / 60) % 24);
            return from < to ? hour >= from && hour < to : hour >= from || hour < to;
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextCheck)
            {
                _nextCheck = Time.unscaledTime + CheckEvery;
                Look();
            }

            if (_source == null)
            {
                return;
            }

            _source.volume = Mathf.MoveTowards(_source.volume, _target, Time.unscaledDeltaTime * 1.5f);
            if (_target > 0f && !_source.isPlaying)
            {
                _source.Play();
            }
            else if (_target <= 0f && _source.volume <= 0f && _source.isPlaying)
            {
                _source.Pause(); // out of earshot: no voice used
            }
        }

        private void Look()
        {
            if (!_looked)
            {
                _looked = true;
                _cue = AudioDirector.CueOf(cueId);
                var clip = AudioDirector.FirstClip(_cue);
                if (clip != null)
                {
                    _source = gameObject.AddComponent<AudioSource>();
                    _source.playOnAwake = false;
                    _source.loop = true;
                    _source.clip = clip;
                    _source.volume = 0f;
                    _source.spatialBlend = 0f; // placed by our own falloff and pan (see the class note)
                    _source.dopplerLevel = 0f;
                    _source.outputAudioMixerGroup = AudioDirector.MixerGroup(AudioDirector.AmbientGroup);
                    // Two torches side by side must not play in step.
                    _source.time = Random.value * Mathf.Max(0f, clip.length - 0.1f);
                }
            }

            if (_source == null)
            {
                _target = 0f;
                return;
            }

            if (_ears == null)
            {
                var rig = FindAnyObjectByType<IsometricCameraRig>();
                _ears = rig != null ? rig.transform : null;
                _camera = Camera.main;
            }

            var ears = _ears != null ? _ears.position : _camera != null ? _camera.transform.position : transform.position;
            var offset = transform.position - ears;
            offset.y = 0f;
            var near = Falloff(offset.magnitude, fullWithin, goneBeyond);
            var clock = GameSession.Party?.Clock.Minutes ?? 12 * 60;
            _target = InHours(clock, fromHour, toHour) ? (float)_cue.Volume * near : 0f;
            if (_camera != null && goneBeyond > 0f)
            {
                _source.panStereo = Mathf.Clamp(Vector3.Dot(offset, _camera.transform.right) / goneBeyond, -0.7f, 0.7f);
            }
        }
    }
}
