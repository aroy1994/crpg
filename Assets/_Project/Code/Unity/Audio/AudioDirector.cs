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

        /// <summary>BB-3: the same cue asked for again within this long is one sound, not two on top of each other.</summary>
        private const float SameCueGap = 0.06f;

        private static AudioDirector _instance;

        private readonly List<AudioSource> _effects = new List<AudioSource>();
        private readonly Dictionary<string, int> _nextClip = new Dictionary<string, int>();
        private readonly Dictionary<string, float> _lastPlayed = new Dictionary<string, float>();
        private PartySounds _partySounds;
        private AudioSource _voice;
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

        /// <summary>BB-3: picks each effect's clip and pitch. Tests swap in one with fixed numbers.</summary>
        public VariantPicker Picker { get; set; } = new VariantPicker();

        /// <summary>BB-3: the pitch the last effect played at (1 when its cue has no pitch variation).</summary>
        public float LastPitch { get; private set; } = 1f;

        /// <summary>BB-3: the voice cues asked for, newest last (the voice test's lines).</summary>
        public List<string> VoicesAsked { get; } = new List<string>();

        public AudioSource VoiceSource => _voice;

        public AudioSource ActiveMusicSource => _music?[_musicActive];

        /// <summary>Plays an effect cue, at a point in the world or flat (UI). Missing cues and clips are ignored.</summary>
        /// <param name="volumeScale">BB-3: on top of the cue's own volume (townsfolk's footsteps are quieter than the party's).</param>
        public static void Play(string cueId, Vector3? at = null, float volumeScale = 1f)
        {
            if (string.IsNullOrEmpty(cueId) || !Application.isPlaying)
            {
                return;
            }

            Instance.PlayEffect(cueId, at, volumeScale);
        }

        /// <summary>
        /// PT-1: plays a clip that has no cue (a generated story sound, <see cref="SynthSounds"/>) once, flat, through
        /// the Effects group. Its own source, so a long rumble isn't cut off by the effects that follow it.
        /// </summary>
        public static void PlayClip(AudioClip clip, float volume = 1f)
        {
            if (clip == null || !Application.isPlaying)
            {
                return;
            }

            var director = Instance;
            director._story ??= new[]
            {
                director.MakeSource("Story A", EffectsGroup, false), director.MakeSource("Story B", EffectsGroup, false), director.MakeSource("Story C", EffectsGroup, false),
            };
            var source = System.Array.Find(director._story, s => !s.isPlaying) ?? director._story[0];
            source.spatialBlend = 0f;
            source.pitch = 1f;
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume);
            source.Play();
        }

        private AudioSource[] _story;

        /// <summary>BB-3: speaks a voice cue through the mixer's Voice group, stopping the line before it.</summary>
        public static void PlayVoice(AudioCueData cue)
        {
            if (cue == null || !Application.isPlaying)
            {
                return;
            }

            Instance.Speak(cue);
        }

        /// <summary>BB-3: stops a voiced line (the player moved on).</summary>
        public static void StopVoice()
        {
            if (_instance != null && _instance._voice != null && _instance._voice.isPlaying)
            {
                _instance._voice.Stop();
            }
        }

        /// <summary>BB-3: the first clip of a cue that is imported, or null (a place sound loops it).</summary>
        public static AudioClip FirstClip(AudioCueData cue)
        {
            var library = AudioLibrary.Load();
            return cue == null || library == null ? null : cue.Clips.Select(library.Clip).FirstOrDefault(c => c != null);
        }

        public static AudioCueData CueOf(string id) => Cue(id);

        public static AudioMixerGroup MixerGroup(string name) => Group(name);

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

            _voice = MakeSource("Voice", VoiceGroup, false);
            _partySounds = new PartySounds(id => PlayEffect(id, null));
            gameObject.AddComponent<FootstepSounds>();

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
            var night = IsNight();
            SetMusic(MusicChooser.Choose(Situation(area)));
            SetAmbience(night && !string.IsNullOrEmpty(area?.AmbienceNight) ? area.AmbienceNight : area?.Ambience);
            Mood(night);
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
                EventMusic = area == null || GameSession.Party == null ? null : Crpg.Game.World.TownEvents.Music(GameSession.Party, area.Scene, area.Id),
                AreaMusicDusk = area?.MusicDusk,
                AreaMusicNight = area?.MusicNight,
                Night = IsNight(),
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

        // ---- FF-9: night, the crowd, and sitting under talk ----

        private AudioSource _crowd;
        private float _crowdTarget;
        private float _nightScale = 1f;

        /// <summary>FF-9: people near the party now (the crowd murmur follows it), for tests.</summary>
        public int PeopleNear { get; private set; }

        /// <summary>FF-9: the crowd murmur's volume now, for tests.</summary>
        public float CrowdVolume => _crowd != null ? _crowd.volume : 0f;

        /// <summary>FF-9: the share music, ambience and crowd play at now (lower while someone speaks), for tests.</summary>
        public float Duck { get; private set; } = 1f;

        private static SoundscapeSettingsData Soundscape =>
            ContentSource.Registry?.OfType<SettingsData>().Select(s => s.Soundscape).FirstOrDefault(s => s != null) ?? new SoundscapeSettingsData();

        private static bool IsNight()
        {
            var party = GameSession.Party;
            return party != null && Soundscape.IsNight((int)(party.Clock.Minutes % Crpg.Game.Party.PartyClock.MinutesPerDay / 60));
        }

        /// <summary>Night music is quieter; the crowd murmur swells with the people near.</summary>
        private void Mood(bool night)
        {
            var settings = Soundscape;
            _nightScale = night ? (float)settings.NightMusicVolume : 1f;
            var cue = Cue(settings.CrowdCue);
            if (_crowd == null)
            {
                _crowd = MakeSource("Crowd", AmbientGroup, true);
            }

            PeopleNear = CountPeopleNear((float)settings.CrowdRange);
            var share = (float)settings.CrowdShare(PeopleNear) * (float)settings.CrowdVolume * (night ? (float)settings.CrowdNightVolume : 1f);
            _crowdTarget = cue == null ? 0f : share * (float)cue.Volume;
            if (_crowdTarget > 0f && !_crowd.isPlaying)
            {
                _crowd.clip = NextClip(cue);
                if (_crowd.clip != null)
                {
                    _crowd.volume = 0f;
                    _crowd.Play();
                }
            }
        }

        /// <summary>Townsfolk (any human figure not in the party) within range of the leader.</summary>
        private static int CountPeopleNear(float range)
        {
            var leader = FindAnyObjectByType<Crpg.Unity.Movement.PartyController>()?.Members.FirstOrDefault();
            if (leader == null)
            {
                return 0;
            }

            var at = leader.transform.position;
            return FindObjectsByType<Animator>(FindObjectsSortMode.None)
                .Count(a => a.isActiveAndEnabled && a.isHuman && a.GetComponentInParent<Crpg.Unity.Movement.PartyMember>() == null
                    && (a.transform.position - at).sqrMagnitude <= range * range);
        }

        private readonly Dictionary<AudioSource, float> _targets = new Dictionary<AudioSource, float>();
        private readonly Dictionary<AudioSource, float> _speeds = new Dictionary<AudioSource, float>();

        private void Fade(float deltaTime)
        {
            // FF-9: while someone speaks in a conversation, everything under it steps back.
            Duck = Mathf.MoveTowards(Duck, DialogueController.IsAnyOpen && !DialogueController.Active.IsDream ? (float)Soundscape.DialogueDuck : 1f, deltaTime * 1.5f);
            if (_crowd != null)
            {
                _crowd.volume = Mathf.MoveTowards(_crowd.volume, _crowdTarget * Duck, 0.3f * deltaTime);
                if (_crowd.volume <= 0f && _crowdTarget <= 0f && _crowd.isPlaying)
                {
                    _crowd.Stop();
                }
            }

            foreach (var source in _targets.Keys.ToList())
            {
                var target = _targets[source] * Duck * (_music != null && System.Array.IndexOf(_music, source) >= 0 ? _nightScale : 1f);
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

        private void PlayEffect(string cueId, Vector3? at, float volumeScale = 1f)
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

            // BB-3: a burst of the same event (a quest update and its XP line, four people stepping at once) is one sound.
            if (_lastPlayed.TryGetValue(cueId, out var last) && Time.unscaledTime - last < SameCueGap && Time.unscaledTime >= last)
            {
                return;
            }

            _lastPlayed[cueId] = Time.unscaledTime;

            var source = _effects.FirstOrDefault(s => !s.isPlaying) ?? _effects.OrderBy(s => s.time).Last();
            source.outputAudioMixerGroup = Group(cue.Kind == AudioCueData.Voice ? VoiceGroup : EffectsGroup);
            source.transform.position = at ?? Vector3.zero;
            // World sounds are partly placed (louder near the camera); UI and door sounds are flat.
            source.spatialBlend = at.HasValue ? 0.5f : 0f;
            LastPitch = Picker.Pitch(cue.PitchVariation);
            source.pitch = LastPitch;
            source.clip = clip;
            source.volume = (float)cue.Volume * Mathf.Clamp01(volumeScale);
            source.Play();
        }

        private void Speak(AudioCueData cue)
        {
            VoicesAsked.Add(cue.Id);
            if (VoicesAsked.Count > 200)
            {
                VoicesAsked.RemoveRange(0, 100);
            }

            var clip = FirstClip(cue);
            if (clip == null)
            {
                return; // not imported: the line is read in silence, as every other line is
            }

            _voice.Stop();
            _voice.outputAudioMixerGroup = Group(VoiceGroup);
            _voice.spatialBlend = 0f;
            _voice.pitch = 1f;
            _voice.clip = clip;
            _voice.volume = (float)cue.Volume;
            _voice.Play();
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
            _partySounds?.Attach(party);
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
                // BB-3: a random variant, never the same one twice running.
                return clips[Picker.Pick(cue.Id, clips.Count)];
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
