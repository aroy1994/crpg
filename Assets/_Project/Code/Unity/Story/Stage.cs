using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Story;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// T-3: staging for scripted scenes, driven from Yarn (see Assets/_Project/Dialogue/README.md, "Staging"): camera
    /// moves, a camera shake, a full-screen flash or fade, showing and hiding staged objects, particle bursts, moving
    /// the party, travelling to another scene once the conversation ends, and the hint line. One per scene, made on
    /// first use. Scene-specific objects are found through <see cref="StageMarker"/>s.
    /// </summary>
    public sealed class Stage : MonoBehaviour
    {
        private static Stage _instance;

        private readonly Dictionary<string, StageMarker> _markers = new Dictionary<string, StageMarker>();
        private float _fade;
        private Color _flashColor;
        private float _flash;
        private float _flashSpeed;
        private float _shakeUntil;
        private float _shakeStrength;
        private Vector3 _shakeOffset;
        private Camera _shaken;
        private (string scene, string spawn)? _travel;

        /// <summary>
        /// The hint line the HUD shows while it isn't empty (a tutorial step: "Left-click the ground to walk.").
        /// Z-4: it clears itself when its goal is done or the party changes area (see <see cref="HintLine"/>).
        /// </summary>
        public static string Hint => Line.Shown(_enemyInView);

        /// <summary>The hint and its clearing rules (tests look at it).</summary>
        public static HintLine Line { get; } = new HintLine();

        private static bool _enemyInView;
        private Crpg.Game.Party.PartyState _watchedParty;
        private Crpg.Unity.Combat.CombatController _combat;
        private float _nextEnemyLook;

        /// <summary>How dark the fade is now, 0 (clear) to 1 (black). Tests look at it.</summary>
        public static float FadeAmount => _instance == null ? 0f : _instance._fade;

        /// <summary>Where the last <c>travel</c> is headed (tests look at it), until it happens.</summary>
        public static string PendingTravel => _instance?._travel?.scene;

        private float? _playerDistance;

        public static Stage Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new GameObject("Stage").AddComponent<Stage>();
                }

                return _instance;
            }
        }

        private void Awake()
        {
            _instance = this;
            Line.Clear();
            RenderPipelineManager.beginCameraRendering += BeginCamera;
            RenderPipelineManager.endCameraRendering += EndCamera;
        }

        private void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= BeginCamera;
            RenderPipelineManager.endCameraRendering -= EndCamera;
            Watch(null);
            if (_instance == this)
            {
                _instance = null;
                Line.Clear();
            }
        }

        // ---- Commands (registered in DialogueBindings) ----

        public static void SetHint(string text) => SetHint(text, false);

        /// <summary>Z-4: a hint about an enemy; it shows only while one is in view and goes when the fight starts.</summary>
        public static void SetEnemyHint(string text) => SetHint(text, true);

        private static void SetHint(string text, bool needsEnemy)
        {
            // The stage must exist: its Update is what takes the hint down again.
            _ = Instance;
            var explore = Crpg.Unity.Exploration.ExplorationController.Instance;
            var area = explore != null && explore.CurrentArea != null ? explore.CurrentArea.Id : null;
            Line.Set(text, area, DialogueController.IsAnyOpen ? DialogueController.ConversationNumber : 0, needsEnemy);
            _enemyInView = false;
            Instance._nextEnemyLook = 0f;
        }

        /// <summary>The journal moved: whatever the hint pointed at is done (unless this conversation just set it).</summary>
        private static void OnQuestChanged(QuestEvent change) =>
            Line.GoalDone(DialogueController.IsAnyOpen ? DialogueController.ConversationNumber : 0);

        private void Watch(Crpg.Game.Party.PartyState party)
        {
            if (_watchedParty != null)
            {
                _watchedParty.Quests.Changed -= OnQuestChanged;
            }

            _watchedParty = party;
            if (_watchedParty != null)
            {
                _watchedParty.Quests.Changed += OnQuestChanged;
            }
        }

        /// <summary>Z-4 (R5-19): feeds the hint line what it needs to know to take itself down.</summary>
        private void WatchHint()
        {
            if (GameSession.Party != _watchedParty)
            {
                Watch(GameSession.Party);
            }

            if (Line.IsEmpty)
            {
                return;
            }

            var explore = Crpg.Unity.Exploration.ExplorationController.Instance;
            if (explore != null && explore.CurrentArea != null)
            {
                Line.AreaIs(explore.CurrentArea.Id);
            }

            if (!Line.NeedsEnemy)
            {
                return;
            }

            if (_combat == null)
            {
                _combat = FindAnyObjectByType<Crpg.Unity.Combat.CombatController>();
            }

            if (_combat != null && _combat.InCombat)
            {
                Line.FightStarted();
                return;
            }

            // A look a few times a second is plenty for a line of text.
            if (Time.unscaledTime < _nextEnemyLook)
            {
                return;
            }

            _nextEnemyLook = Time.unscaledTime + 0.25f;
            _enemyInView = false;
            foreach (var view in FindObjectsByType<Crpg.Unity.Combat.CombatantView>(FindObjectsInactive.Exclude))
            {
                if (view.Side == Crpg.Game.Combat.CombatSide.Enemies && view.Combatant != null && !view.Combatant.Creature.IsDead
                    && Crpg.Unity.World.SeenEnemies.IsSeen(view))
                {
                    _enemyInView = true;
                    break;
                }
            }
        }

        public static IEnumerator CameraTo(string markerId, float seconds, float distance)
        {
            // The player's own zoom, from before the first scripted move: going back to the party restores it.
            var rig = FindAnyObjectByType<IsometricCameraRig>();
            if (rig != null && Instance._playerDistance == null)
            {
                Instance._playerDistance = rig.Distance;
            }

            return Move(markerId, seconds, distance);
        }

        private static IEnumerator Move(string markerId, float seconds, float distance)
        {
            var rig = FindAnyObjectByType<IsometricCameraRig>();
            var marker = Instance.Marker(markerId);
            if (rig == null || marker == null)
            {
                yield break;
            }

            var from = rig.transform.position;
            var fromDistance = rig.Distance;

            var to = marker.transform.position;
            var toDistance = distance > 0f ? distance : fromDistance;
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                var k = Mathf.SmoothStep(0f, 1f, t / seconds);
                rig.LookAt(Vector3.Lerp(from, to, k));
                rig.Distance = Mathf.Lerp(fromDistance, toDistance, k);
                yield return null;
            }

            rig.LookAt(to);
            rig.Distance = toDistance;
        }

        /// <summary>Back to the party: the camera looks at the leader again.</summary>
        public static IEnumerator CameraToParty(float seconds)
        {
            var party = FindAnyObjectByType<PartyController>();
            if (party?.Leader == null)
            {
                yield break;
            }

            var marker = Instance.TemporaryMarker(party.Leader.transform.position);
            var restore = Instance._playerDistance ?? -1f;
            Instance._playerDistance = null;
            yield return Move(marker.Id, seconds, restore);
            Destroy(marker.gameObject);
        }

        public static void Shake(float seconds, float strength)
        {
            Instance._shakeUntil = Time.time + seconds;
            Instance._shakeStrength = strength;
        }

        public static void Flash(string color, float seconds)
        {
            Instance._flashColor = color switch
            {
                "violet" => new Color(0.6f, 0.35f, 1f),
                "orange" => new Color(1f, 0.6f, 0.25f),
                _ => Color.white,
            };
            Instance._flash = 1f;
            Instance._flashSpeed = 1f / Mathf.Max(0.05f, seconds);
            if (color == "violet")
            {
                // PT-1: the Mark's violet is its cold too: frost at the edges, the scene greying, a cold rush.
                MarkChill.Touch(seconds + 2.5f, 0.75f);
            }
        }

        /// <summary>
        /// PT-1: plays a story sound once, flat. Blast, rockfall, cold-rush and cold-release are generated (see
        /// <see cref="Crpg.Game.Audio.SoundSynth"/>). QB-13: any other name is a recorded cue: the short name of a
        /// story cue (bell is audio.sfx.story-bell) or a whole cue id (see <see cref="Crpg.Game.Audio.StorySounds"/>).
        /// </summary>
        public static void Sound(string name)
        {
            var cueId = Crpg.Game.Audio.StorySounds.CueFor(name);
            if (cueId == null)
            {
                Crpg.Unity.Audio.SynthSounds.Play(name);
                return;
            }

            if (!Application.isPlaying)
            {
                return;
            }

            // The same list the generated sounds use, so a test can see what the story asked for.
            Crpg.Unity.Audio.SynthSounds.Asked.Add(name);
            Crpg.Unity.Audio.AudioDirector.Play(cueId);
        }

        /// <summary>PT-1: the party is knocked off its feet (the blast): each figure falls backwards.</summary>
        public static void PartyFall() => PartyDown(true, false);

        /// <summary>
        /// PT-2 (item 9): the blast throws the party toward a marker (the opening: down toward the deep gallery): each
        /// figure is flung a little way that way and falls forward.
        /// </summary>
        public static void PartyThrown(string markerId)
        {
            var marker = Instance.Marker(markerId);
            var party = FindAnyObjectByType<PartyController>();
            if (party == null)
            {
                return;
            }

            Crpg.Unity.Art.FigureAnimator.SetPartyLying(true, 0);
            foreach (var member in party.Members)
            {
                if (member == null)
                {
                    continue;
                }

                if (marker != null)
                {
                    Instance.StartCoroutine(Fling(member, marker.transform.position));
                }

                foreach (var figure in member.GetComponentsInChildren<Crpg.Unity.Art.FigureAnimator>(true))
                {
                    // Face down, the way they were thrown (the first death clip falls forward).
                    figure.SetStoryDown(true, false, 0);
                }
            }
        }

        /// <summary>
        /// QA 0.1.10 H-7: the blast catches a staged person too (Coombs at the face): thrown away from a marker (the
        /// blast) and down on their back, and left lying (<see cref="StoryCasualty"/>).
        /// </summary>
        public static void NpcThrown(string markerId, string fromMarkerId)
        {
            var body = Instance.Marker(markerId);
            var from = Instance.Marker(fromMarkerId);
            if (body == null)
            {
                return;
            }

            var casualty = body.GetComponent<StoryCasualty>();
            if (casualty == null)
            {
                // A scene built before H-7: the same fall, without the lying-there-on-load part.
                casualty = body.gameObject.AddComponent<StoryCasualty>();
            }

            casualty.Throw(from != null ? from.transform.position : body.transform.position + body.transform.forward);
        }

        /// <summary>How far the blast throws someone (meters) and how long it takes (seconds).</summary>
        public const float ThrowMeters = 1.8f;

        public const float ThrowSeconds = 0.45f;

        private static IEnumerator Fling(PartyMember member, Vector3 toward)
        {
            var flat = toward - member.transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.01f)
            {
                yield break;
            }

            var direction = flat.normalized;
            // The white flash covers the turn: they're thrown facing the way they go.
            member.transform.rotation = Quaternion.LookRotation(direction);
            var agent = member.Agent;
            if (agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.ResetPath();
            }

            for (var t = 0f; t < ThrowSeconds && member != null; t += Time.deltaTime)
            {
                // Fast at first, then skidding to a stop.
                var speed = (ThrowMeters / ThrowSeconds) * 2f * (1f - (t / ThrowSeconds));
                if (agent.isActiveAndEnabled && agent.isOnNavMesh)
                {
                    agent.Move(direction * speed * Time.deltaTime);
                }

                yield return null;
            }
        }

        /// <summary>
        /// PT-2 (item 8): the hero plays one of the passage clips (door, gate, climb-start, climb-top, get-up,
        /// stand-up); the conversation waits for it. Nothing happens when the controller doesn't have the clip yet.
        /// </summary>
        public static IEnumerator HeroClip(string name)
        {
            var state = name switch
            {
                "door" => StoryClips.OpenDoor,
                "gate" => StoryClips.OpenGate,
                "climb-start" => StoryClips.ClimbStart,
                "climb-top" => StoryClips.ClimbTop,
                "get-up" => StoryClips.GettingUp,
                "stand-up" => StoryClips.StandingUp,
                _ => null,
            };
            var leader = FindAnyObjectByType<PartyController>()?.Leader;
            if (state == null || leader == null)
            {
                yield break;
            }

            yield return StoryClips.Play(StoryClips.Of(leader), state, 0.8f);
        }

        /// <summary>PT-2 (item 9): someone in a story scene walks a path (the children of a path marker), and is gone at the end if <paramref name="hide"/>.</summary>
        public static void NpcWalk(string markerId, string pathId, bool hide)
        {
            var body = Instance.Marker(markerId);
            var path = Instance.Marker(pathId);
            if (body != null && path != null)
            {
                StoryWalker.Walk(body.gameObject, path.transform, hide);
            }
        }

        /// <summary>PT-1: the party lies where it is, at once (the screen is black: waking on the floor).</summary>
        public static void PartyLie() => PartyDown(true, true);

        /// <summary>
        /// Lays this party down at once. A scene that has just started passes its own party: the last scene's party can
        /// still be about for a frame while it unloads, and a search could find that one instead.
        /// </summary>
        public static void PartyLie(PartyController party) => PartyDown(true, true, party);

        /// <summary>Counts get-ups, so a scene keeping its party lying in the dark stops once one has begun.</summary>
        public static int GetUps { get; private set; }

        /// <summary>PT-1: the party gets back up; the conversation waits while they do.</summary>
        public static IEnumerator PartyGetUp(float seconds)
        {
            GetUps++;
            PartyDown(false, false);
            // PT-2 (item 8): the Mixamo "Getting Up" clip when the controller has it (else the fight stand-up plays).
            yield return null;
            var party = FindAnyObjectByType<PartyController>();
            if (party != null)
            {
                foreach (var member in party.Members)
                {
                    var animator = StoryClips.Of(member);
                    if (StoryClips.Has(animator, StoryClips.GettingUp))
                    {
                        Instance.StartCoroutine(StoryClips.Play(animator, StoryClips.GettingUp));
                    }
                }
            }

            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                yield return null;
            }
        }

        /// <summary>PT-2: sets the fade at once (a wake-up scene opens on black).</summary>
        public static void SetFade(float amount) => Instance._fade = Mathf.Clamp01(amount);

        private static void PartyDown(bool down, bool snap, PartyController party = null)
        {
            Crpg.Unity.Art.FigureAnimator.SetPartyLying(down, 1);
            party = party != null ? party : FindAnyObjectByType<PartyController>();
            if (party == null)
            {
                return;
            }

            foreach (var member in party.Members)
            {
                if (member == null)
                {
                    continue;
                }

                // PT-2: every body the member has, shown or not: the party's figures may swap to another body (the
                // character's own model) just after a scene starts, and that one must be lying down too.
                foreach (var figure in member.GetComponentsInChildren<Crpg.Unity.Art.FigureAnimator>(true))
                {
                    // The fall backwards (the second death clip) reads as thrown by the blast.
                    figure.SetStoryDown(down, snap, 1);
                }
            }
        }

        public static IEnumerator Fade(float to, float seconds)
        {
            var stage = Instance;
            var from = stage._fade;
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                stage._fade = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }

            stage._fade = to;
        }

        public static void Show(string markerId, bool shown)
        {
            var marker = Instance.Marker(markerId);
            if (marker != null)
            {
                marker.gameObject.SetActive(shown);
            }
        }

        /// <summary>Plays every particle system on the marker (shown first, if it was hidden).</summary>
        public static void Burst(string markerId)
        {
            var marker = Instance.Marker(markerId);
            if (marker == null)
            {
                return;
            }

            marker.gameObject.SetActive(true);
            foreach (var system in marker.GetComponentsInChildren<ParticleSystem>(true))
            {
                system.Clear(true);
                system.Play(true);
            }
        }

        /// <summary>Moves the party to a spawn point in this scene (around it, facing its way) and the camera with them.</summary>
        public static void MoveParty(string spawnId)
        {
            var party = FindAnyObjectByType<PartyController>();
            if (party != null)
            {
                party.PlaceAtSpawn(spawnId);
            }
        }

        /// <summary>Travels once the conversation is over (the scene that's running it shouldn't vanish mid-line).</summary>
        public static void Travel(string scene, string spawnId) => Instance._travel = (scene, spawnId);

        // ---- Running ----

        private void Update()
        {
            WatchHint();
            if (_flash > 0f)
            {
                _flash = Mathf.Max(0f, _flash - (_flashSpeed * Time.deltaTime));
            }

            if (_travel != null && !DialogueController.IsAnyOpen)
            {
                var (scene, spawn) = _travel.Value;
                _travel = null;
                // PT-2 (item 8): through the scene transition (a fade, unless the script already faded to black).
                SceneTransition.Cut(scene, spawn);
            }
        }

        private void BeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (Time.time >= _shakeUntil || camera.cameraType != CameraType.Game)
            {
                return;
            }

            // Strongest at the start, settling out.
            var left = (_shakeUntil - Time.time) * _shakeStrength;
            _shakeOffset = new Vector3(Mathf.PerlinNoise(Time.time * 25f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 25f) - 0.5f, 0f) * Mathf.Min(left, _shakeStrength) * 0.6f;
            _shaken = camera;
            camera.transform.position += camera.transform.rotation * _shakeOffset;
        }

        private void EndCamera(ScriptableRenderContext context, Camera camera)
        {
            if (_shaken == camera)
            {
                camera.transform.position -= camera.transform.rotation * _shakeOffset;
                _shaken = null;
            }
        }

        private void OnGUI()
        {
            if (_flash > 0f)
            {
                GUI.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, _flash * 0.85f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            }

            // PT-2: the loading card shows over a fade (a wake-up scene is black under it until the card goes).
            if (_fade > 0f && !Crpg.Unity.Interface.HudLayout.Loading)
            {
                GUI.color = new Color(0f, 0f, 0f, _fade);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            }

            GUI.color = Color.white;
        }

        private StageMarker Marker(string id)
        {
            if (!_markers.TryGetValue(id, out var marker) || marker == null)
            {
                _markers.Clear();
                foreach (var each in FindObjectsByType<StageMarker>(FindObjectsInactive.Include).Where(m => m.gameObject.scene.IsValid()))
                {
                    _markers[each.Id] = each;
                }

                _markers.TryGetValue(id, out marker);
            }

            if (marker == null)
            {
                Debug.LogWarning($"No stage marker \"{id}\" in this scene.");
            }

            return marker;
        }

        private StageMarker TemporaryMarker(Vector3 at)
        {
            var marker = new GameObject("Stage Temp").AddComponent<StageMarker>();
            marker.Id = "__temp";
            marker.transform.position = at;
            _markers[marker.Id] = marker;
            return marker;
        }
    }
}
