using Crpg.Data;
using Crpg.Game.Audio;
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
    /// QB-9: a place sound can also follow a line (a river: "near" is the nearest point of the water), keep soft hours
    /// (birdsong thins through dusk, crickets come up after dark), sound now and then rather than loop (a gust, a crow),
    /// play one of its cue's clips by number (two stretches of river, two recordings), and step back under dialogue.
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

        [SerializeField, Tooltip("QB-9: minutes it takes to fade in and out at its hours (0: on and off on the hour).")]
        private int fadeMinutes;

        [SerializeField, Tooltip("QB-9: world points it follows (a river's banks); empty for a single spot.")]
        private Vector3[] path = new Vector3[0];

        [SerializeField, Tooltip("QB-9: which of the cue's clips it plays (wraps round); different numbers, different recordings.")]
        private int clipIndex;

        [SerializeField, Tooltip("QB-9: seconds between one-shots, least and most; 0 to loop.")]
        private Vector2 every;

        private AudioSource _source;
        private AudioCueData _cue;
        private Transform _ears;
        private Camera _camera;
        private float _nextCheck;
        private float _target;
        private float _nextShot;
        private bool _looked;
        private bool _paused;
        private bool _cycle;
        private int _playing;

        public string CueId => cueId;

        public float FullWithin => fullWithin;

        public float GoneBeyond => goneBeyond;

        public int FromHour => fromHour;

        public int ToHour => toHour;

        public int FadeMinutes => fadeMinutes;

        /// <summary>QB-9: the points the sound follows (empty for a spot).</summary>
        public Vector3[] Path => path;

        /// <summary>QB-9: true for a sound played now and then rather than looped.</summary>
        public bool Intermittent => every.y > 0f;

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

        /// <summary>QB-9: the rest of the set-up from builder code (all optional).</summary>
        public void SetLayer(int fade = 0, Vector3[] along = null, int clip = 0, float everyMin = 0f, float everyMax = 0f)
        {
            fadeMinutes = Mathf.Max(0, fade);
            path = along ?? new Vector3[0];
            clipIndex = clip;
            every = everyMax > 0f ? new Vector2(Mathf.Max(0.5f, everyMin), Mathf.Max(everyMin, everyMax)) : Vector2.zero;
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

        /// <summary>QB-9: the nearest point of the sound to a listener (its spot, or the nearest point of its line).</summary>
        public Vector3 NearestTo(Vector3 ears)
        {
            if (path == null || path.Length == 0)
            {
                return transform.position;
            }

            var best = path[0];
            var nearest = float.MaxValue;
            foreach (var p in path)
            {
                var d = ((p.x - ears.x) * (p.x - ears.x)) + ((p.z - ears.z) * (p.z - ears.z));
                if (d < nearest)
                {
                    nearest = d;
                    best = p;
                }
            }

            return best;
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

            var wanted = _target * AudioDirector.DuckOf(MixGroup.Place);
            if (Intermittent)
            {
                // Now and then, while in earshot: each time a clip of the cue at random, at the loudness of here.
                if (wanted > 0f && Time.unscaledTime >= _nextShot && !_source.isPlaying)
                {
                    _nextShot = Time.unscaledTime + Random.Range(every.x, every.y);
                    _source.clip = AudioDirector.ClipAt(_cue, Random.Range(0, 64)) ?? _source.clip;
                    _source.volume = wanted;
                    _source.Play();
                }

                return;
            }

            _source.volume = Mathf.MoveTowards(_source.volume, wanted, Time.unscaledDeltaTime * 1.5f);
            if (wanted > 0f && !_source.isPlaying)
            {
                if (_paused)
                {
                    _paused = false;
                    _source.UnPause();
                }
                else
                {
                    // QB-9: a cue with several recordings plays them in turn, so a long stay doesn't hear one loop.
                    if (_cycle)
                    {
                        _source.clip = AudioDirector.ClipAt(_cue, ++_playing) ?? _source.clip;
                    }

                    _source.Play();
                }
            }
            else if (wanted <= 0f && _source.volume <= 0f && _source.isPlaying)
            {
                _source.Pause(); // out of earshot: no voice used
                _paused = true;
            }
        }

        private void Look()
        {
            if (!_looked)
            {
                _looked = true;
                _cue = AudioDirector.CueOf(cueId);
                var clip = AudioDirector.ClipAt(_cue, clipIndex);
                if (clip != null)
                {
                    _playing = clipIndex;
                    _cycle = !Intermittent && AudioDirector.ClipAt(_cue, clipIndex + 1) != clip;
                    _source = gameObject.AddComponent<AudioSource>();
                    _source.playOnAwake = false;
                    _source.loop = !Intermittent && !_cycle;
                    _source.clip = clip;
                    _source.volume = 0f;
                    _source.spatialBlend = 0f; // placed by our own falloff and pan (see the class note)
                    _source.dopplerLevel = 0f;
                    _source.outputAudioMixerGroup = AudioDirector.MixerGroup(AudioDirector.AmbientGroup);
                    // Two torches side by side must not play in step.
                    _source.time = Intermittent ? 0f : Random.value * Mathf.Max(0f, clip.length - 0.1f);
                    _nextShot = Time.unscaledTime + (Intermittent ? Random.Range(0f, every.y) : 0f);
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
            var offset = NearestTo(ears) - ears;
            offset.y = 0f;
            var near = Falloff(offset.magnitude, fullWithin, goneBeyond);
            var clock = GameSession.Party?.Clock.Minutes ?? 12 * 60;
            var hours = fadeMinutes > 0 ? SoundMix.HoursGain(clock, fromHour, toHour, fadeMinutes) : InHours(clock, fromHour, toHour) ? 1f : 0f;
            _target = (float)_cue.Volume * near * hours;
            if (_camera != null && goneBeyond > 0f)
            {
                _source.panStereo = Mathf.Clamp(Vector3.Dot(offset, _camera.transform.right) / goneBeyond, -0.7f, 0.7f);
            }
        }
    }
}
