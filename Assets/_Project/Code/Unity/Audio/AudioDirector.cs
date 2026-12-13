using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Audio;
using Crpg.Game.Story;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using Crpg.Unity.Settings;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace Crpg.Unity.Audio
{
    /// <summary>
    /// U-6: plays the game's sound. Music follows the situation (<see cref="MusicChooser"/>: the area and time of day,
    /// fights, dreams), crossfading between two sources; each area's ambience loops underneath; effects play on demand
    /// (<see cref="Play(string, Vector3?)"/>). Everything goes through the mixer's groups (Music, Effects, Voice,
    /// Ambient under Master) when the mixer has them. A cue with no clip is silence, never an error.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public const string MusicGroup = "Music";
        public const string EffectsGroup = "Effects";
        public const string VoiceGroup = "Voice";
        public const string AmbientGroup = "Ambient";

        /// <summary>Seconds between looks at the situation (music doesn't need to react within a frame).</summary>
        private const float CheckEvery = 0.5f;

        private const int EffectVoices = 10;

        private static AudioDirector _instance;

        private readonly List<AudioSource> _effects = new List<AudioSource>();
        private readonly Dictionary<string, int> _nextClip = new Dictionary<string, int>();
        private AudioSource[] _music;
        private int _musicActive;
        private AudioSource _ambience;
        private float _nextCheck;
        private float _quietUntil;
        private Game.Party.PartyState _watchedParty;

        /// <summary>The director (made on first use; it lives across scenes).</summary>
        public static AudioDirector Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("Audio Director");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<AudioDirector>();
                }

                return _instance;
            }
        }

        /// <summary>The music cue playing (or meant to be, when it has no clip); null for none.</summary>
        public string CurrentMusic { get; private set; }

        public string CurrentAmbience { get; private set; }

        /// <summary>Music a scene asks for over everything else (the title screen, the end screen); null to let the situation pick.</summary>
        public string MusicOverride { get; set; }

        /// <summary>The effect cues asked for, newest last (tests check the hooks fire).</summary>
        public List<string> EffectsAsked { get; } = new List<string>();

        public AudioSource ActiveMusicSource => _music?[_musicActive];

        /// <summary>Plays an effect cue, at a point in the world or flat (UI). Missing cues and clips are ignored.</summary>
        public static void Play(string cueId, Vector3? at = null)
        {
            if (string.IsNullOrEmpty(cueId) || !Application.isPlaying)
            {
                return;
            }

            Instance.PlayEffect(cueId, at);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() => _ = Instance;

        private void Awake()
        {
            _music = new[] { MakeSource("Music A", MusicGroup, true), MakeSource("Music B", MusicGroup, true) };
            _ambience = MakeSource("Ambience", AmbientGroup, true);
            for (var i = 0; i < EffectVoices; i++)
            {
                _effects.Add(MakeSource("Effect " + i, EffectsGroup, false));
            }

            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            Watch(null);
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void OnSceneChanged(Scene from, Scene to)
        {
            // Walking through a door or down a shaft: one door sound, then a moment's grace so loading doesn't chatter.
            if (from.IsValid() && !string.IsNullOrEmpty(from.name) && to.name != SceneNames.MainMenu)
            {
                PlayEffect(AudioIds.Door, null);
            }

            _quietUntil = Time.unscaledTime + 1f;
            MusicOverride = null;
            _nextCheck = 0f;
        }

        private void Update()
        {
            Fade(Time.unscaledDeltaTime);
            if (Time.unscaledTime < _nextCheck)
            {
                return;
            }

            _nextCheck = Time.unscaledTime + CheckEvery;
            Watch(GameSession.Party);
            var area = CurrentArea();
            SetMusic(MusicChooser.Choose(Situation(area)));
            SetAmbience(area?.Ambience);
        }

        // ---- Music and ambience ----

        private MusicSituation Situation(AreaData area)
        {
            var combat = FindAnyObjectByType<CombatController>();
            string threat = null;
            if (combat != null && combat.InCombat && combat.FightingEncounterId != null
                && ContentSource.Registry.TryGet<EncounterData>(combat.FightingEncounterId, out var encounter))
            {
                threat = encounter.Threat;
            }

            return new MusicSituation
            {
                Override = MusicOverride ?? SceneMusic(),
                AreaMusic = area?.Music,
                AreaMusicDusk = area?.MusicDusk,
                ClockMinutes = GameSession.Party?.Clock.Minutes ?? 0,
                InCombat = combat != null && combat.InCombat,
                Threat = threat,
                InDream = DialogueController.IsAnyOpen && DialogueController.Active.IsDream,
            };
        }

        /// <summary>Scenes with no areas of their own (the menu, character creation) still have music.</summary>
        private static string SceneMusic()
        {
            var scene = SceneManager.GetActiveScene().name;
            return scene == SceneNames.MainMenu || scene == SceneNames.CharacterCreation ? AudioIds.MusicTitle : null;
        }

        private static AreaData CurrentArea()
        {
            var exploration = FindAnyObjectByType<ExplorationController>();
            var leader = FindAnyObjectByType<Crpg.Unity.Movement.PartyController>()?.Members.FirstOrDefault();
            if (exploration != null && leader != null && exploration.AreaAt(leader.transform.position) is AreaData here)
            {
                return here;
            }

            // Outside every zone: the first area in data that names this scene.
            var scene = SceneManager.GetActiveScene().name;
            return ContentSource.Registry?.OfType<AreaData>().FirstOrDefault(a => a.Scene == scene);
        }

        private void SetMusic(string cueId)
        {
            if (cueId == CurrentMusic)
            {
                return;
            }

            CurrentMusic = cueId;
            var cue = Cue(cueId);
            var clip = NextClip(cue);
            var old = _music[_musicActive];
            _musicActive = 1 - _musicActive;
            var next = _music[_musicActive];
            next.Stop();
            next.clip = clip;
            // One clip loops; several play in turn (Update moves to the next when one ends).
            next.loop = (cue?.Clips?.Count ?? 0) <= 1;
            next.volume = 0f;
            _targets[next] = clip != null ? (float)(cue?.Volume ?? 1) : 0f;
            _speeds[next] = Speed(cue);
            _targets[old] = 0f;
            _speeds[old] = Speed(cue);
            if (clip != null)
            {
                next.Play();
            }
        }

        private void SetAmbience(string cueId)
        {
            if (cueId == CurrentAmbience)
            {
                return;
            }

            CurrentAmbience = cueId;
            var cue = Cue(cueId);
            var clip = NextClip(cue);
            if (clip == null)
            {
                _targets[_ambience] = 0f;
                _speeds[_ambience] = Speed(cue);
                return;
            }

            _ambience.clip = clip;
            _ambience.volume = 0f;
            _ambience.Play();
            _targets[_ambience] = (float)cue.Volume;
            _speeds[_ambience] = Speed(cue);
        }

        private readonly Dictionary<AudioSource, float> _targets = new Dictionary<AudioSource, float>();
        private readonly Dictionary<AudioSource, float> _speeds = new Dictionary<AudioSource, float>();

        private void Fade(float deltaTime)
        {
            foreach (var source in _targets.Keys.ToList())
            {
                var target = _targets[source];
                source.volume = Mathf.MoveTowards(source.volume, target, _speeds[source] * deltaTime);
                if (target <= 0f && source.volume <= 0f && source.isPlaying)
                {
                    source.Stop();
                }
            }

            // A music cue with several clips plays them in turn.
            var playing = ActiveMusicSource;
            if (playing != null && playing.clip != null && !playing.isPlaying && _targets.TryGetValue(playing, out var wanted) && wanted > 0f)
            {
                playing.clip = NextClip(Cue(CurrentMusic)) ?? playing.clip;
                playing.Play();
            }
        }

        private static float Speed(AudioCueData cue) => 1f / Mathf.Max(0.05f, (float)(cue?.Fade ?? 2));

        // ---- Effects ----

        private void PlayEffect(string cueId, Vector3? at)
        {
            EffectsAsked.Add(cueId);
            if (EffectsAsked.Count > 200)
            {
                EffectsAsked.RemoveRange(0, 100);
            }

            var cue = Cue(cueId);
            var clip = NextClip(cue);
            if (clip == null || (Time.unscaledTime < _quietUntil && cueId != AudioIds.Door))
            {
                return;
            }

            var source = _effects.FirstOrDefault(s => !s.isPlaying) ?? _effects.OrderBy(s => s.time).Last();
            source.outputAudioMixerGroup = Group(cue.Kind == AudioCueData.Voice ? VoiceGroup : EffectsGroup);
            source.transform.position = at ?? Vector3.zero;
            // World sounds are partly placed (louder near the camera); UI and door sounds are flat.
            source.spatialBlend = at.HasValue ? 0.5f : 0f;
            source.pitch = 1f + (Random.Range(-1f, 1f) * (float)cue.PitchVariation);
            source.clip = clip;
            source.volume = (float)cue.Volume;
            source.Play();
        }

        // ---- Hooks on the party: coins and the Mark ----

        private void Watch(Game.Party.PartyState party)
        {
            if (party == _watchedParty)
            {
                return;
            }

            if (_watchedParty != null)
            {
                _watchedParty.Purse.Changed -= OnPurseChanged;
                _watchedParty.Standing.Changed -= OnStandingChanged;
            }

            _watchedParty = party;
            if (party != null)
            {
                party.Purse.Changed += OnPurseChanged;
                party.Standing.Changed += OnStandingChanged;
            }
        }

        private void OnPurseChanged() => PlayEffect(AudioIds.Coins, null);

        private void OnStandingChanged(StandingChange change)
        {
            if (change.Id == StandingIds.Mark && change.NewValue > change.OldValue)
            {
                PlayEffect(AudioIds.MarkWhisper, null);
            }
        }

        // ---- Pieces ----

        private static AudioCueData Cue(string id) =>
            id != null && ContentSource.Registry != null && ContentSource.Registry.TryGet<AudioCueData>(id, out var cue) ? cue : null;

        private AudioClip NextClip(AudioCueData cue)
        {
            var library = AudioLibrary.Load();
            if (cue == null || library == null || cue.Clips.Count == 0)
            {
                return null;
            }

            var clips = cue.Clips.Select(library.Clip).Where(c => c != null).ToList();
            if (clips.Count == 0)
            {
                return null;
            }

            if (!cue.IsLooping)
            {
                return clips[Random.Range(0, clips.Count)];
            }

            _nextClip.TryGetValue(cue.Id, out var index);
            _nextClip[cue.Id] = index + 1;
            return clips[index % clips.Count];
        }

        private AudioSource MakeSource(string name, string group, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.outputAudioMixerGroup = Group(group);
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 8f;
            source.maxDistance = 60f;
            return source;
        }

        private static AudioMixerGroup Group(string name)
        {
            var mixer = AudioVolumes.Mixer;
            return mixer != null ? mixer.FindMatchingGroups("Master/" + name).FirstOrDefault() ?? mixer.FindMatchingGroups(name).FirstOrDefault() : null;
        }
    }
}
