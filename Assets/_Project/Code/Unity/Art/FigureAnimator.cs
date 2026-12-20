using System;
using System.Collections.Generic;
using Crpg.Game.Animation;
using Crpg.Game.Combat;
using Crpg.Unity.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// Z-6: plays a humanoid figure's animations from what its creature is doing. It sits on the figure (under a
    /// combatant, whose NavMeshAgent is on a parent) and only passes things along: the agent's speed goes to
    /// <see cref="LocomotionPlanner"/> (walk, run, and a playback speed that keeps the feet from sliding), and the
    /// fight's visual beats (<see cref="CombatController.FxShown"/>) go to <see cref="CombatAnimationPlanner"/>, which
    /// says what to play. Falling and getting up follow the creature's own state. Needs an Animator using the shared
    /// humanoid controller; with any other controller it sets only the parameters that controller has.
    /// </summary>
    public sealed class FigureAnimator : MonoBehaviour
    {
        [SerializeField, Tooltip("Ground speed (m/s) at which the walk clip's feet match the ground at scale 1.")]
        private float walkClipSpeed = 1.9f;

        [SerializeField, Tooltip("Ground speed (m/s) at which the run clip's feet match the ground at scale 1.")]
        private float runClipSpeed = 3.8f;

        [SerializeField, Tooltip("AA-1: the figure's own size against the 1.8 m figure the clips were measured on (a model made 1 m tall at scale 1 is 0.56), so short legs take quicker steps.")]
        private float strideScale = 1f;

        private readonly List<(float at, AnimationCue cue, CombatFx fx)> _pending = new List<(float, AnimationCue, CombatFx)>();
        private readonly HashSet<string> _parameters = new HashSet<string>();
        private NavMeshAgent _agent;
        private Animator _animator;
        private CombatantView _view;
        private CombatController _controller;
        private FigureLocomotion _locomotion;
        private bool _ready;
        private bool _subscribed;
        private bool _canFall;
        private bool _seenState;
        private bool _down;
        private float _downSince;
        private bool _shieldUp;
        private int _hits;
        private int _deathVariant;
        private StoryPose _pose;
        private bool _storyDown;
        private bool _storySnap;
        private int _storyVariant = -1;
        private bool _isParty;

        /// <summary>The last one-off movement asked for (tests read it; a trigger itself is used up within a frame).</summary>
        public AnimationCue LastCue { get; private set; }

        public int CuesFired { get; private set; }

        public event Action<AnimationCue> CueFired;

        /// <summary>True while the animator is told its creature is down (dead, or dying and unconscious).</summary>
        public bool ShowsDown { get; private set; }

        /// <summary>True when this figure falls with a death clip (so the combatant doesn't also tip it over).</summary>
        public bool CanFall => _canFall;

        public Animator Animator => _animator;

        public Gait Gait => _locomotion?.Gait ?? Gait.Idle;

        /// <summary>AA-1: see the field; set by whoever puts a true-size model (a Meshy character) under this driver.</summary>
        public float StrideScale
        {
            get => strideScale;
            set => strideScale = Mathf.Max(0.1f, value);
        }

        /// <summary>The conversation loop, while standing still (the same switch the townsfolk use).</summary>
        public bool Talking { get; set; }

        private void Awake()
        {
            _agent = GetComponentInParent<NavMeshAgent>();
            _animator = GetComponentInChildren<Animator>();
            _view = GetComponentInParent<CombatantView>();
            JoinPartyPose();
        }

        /// <summary>
        /// PT-2: while a story scene has the party lying down (waking in the dark), a body made for a member after
        /// that (a generated body is built a frame or two into the scene) starts lying too, instead of standing in
        /// the dark until the next story command.
        /// </summary>
        public static bool PartyLying { get; private set; }

        private static int _partyLyingVariant = -1;

        /// <summary>Called by the story stage whenever it lays the party down or gets it up.</summary>
        public static void SetPartyLying(bool lying, int variant)
        {
            PartyLying = lying;
            _partyLyingVariant = variant;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PartyLying = false;
            _partyLyingVariant = -1;
            // Leaving a scene forgets it: the next one starts with the party up (a wake arrival lays it down again as
            // that scene starts), so a save loaded after a lying scene never leaves its bodies on the floor.
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= OnSceneUnloaded;
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private static void OnSceneUnloaded(UnityEngine.SceneManagement.Scene scene) => PartyLying = false;

        private void JoinPartyPose()
        {
            if (PartyLying && !_storyDown && GetComponentInParent<Crpg.Unity.Movement.PartyMember>() != null)
            {
                SetStoryDown(true, true, _partyLyingVariant);
            }
        }

        private void Start()
        {
            JoinPartyPose(); // again, for a body put under a member after it woke
            if (_animator == null || _animator.runtimeAnimatorController == null)
            {
                // Not a figure this can drive (a capsule, a creature with its own rig): leave it alone.
                enabled = false;
                return;
            }

            foreach (var parameter in _animator.parameters)
            {
                _parameters.Add(parameter.name);
            }

            _animator.applyRootMotion = false; // the game moves characters; the clips play in place
            _locomotion = new FigureLocomotion(_animator, new LocomotionProfile { WalkClipSpeed = walkClipSpeed, RunClipSpeed = runClipSpeed });
            _canFall = _parameters.Contains(HumanoidAnimatorParameters.Dead) && _animator.HasState(0, Animator.StringToHash(HumanoidAnimatorParameters.DeathStates[0]));
            if (_view != null && _canFall)
            {
                _view.FigureFalls = true;
            }

            _controller = FindAnyObjectByType<CombatController>();
            _isParty = GetComponentInParent<Crpg.Unity.Movement.PartyMember>() != null;
            _ready = true;
            Subscribe();
            SetPose(_pose);
        }

        private void OnEnable()
        {
            Subscribe();
            if (_ready && ShowsDown)
            {
                // An Animator forgets its state while switched off: a body that was down is down at once, not falling again.
                ShowDown(true, snap: true);
            }
        }

        private void OnDisable()
        {
            if (_subscribed && _controller != null)
            {
                _controller.FxShown -= OnFx;
            }

            _subscribed = false;
            _pending.Clear();
        }

        private void OnDestroy()
        {
            if (_view != null)
            {
                _view.FigureFalls = false; // the capsule is on its own again (CombatantView.Undress)
            }
        }

        private void Subscribe()
        {
            if (_subscribed || !_ready || _controller == null)
            {
                return;
            }

            _controller.FxShown += OnFx;
            _subscribed = true;
        }

        private void Update()
        {
            if (!_ready)
            {
                return;
            }

            var speed = _agent != null && _agent.enabled ? _agent.velocity.magnitude : 0f;
            // QB-7: turning on the spot before setting off, the legs step round instead of the body spinning on idle feet.
            speed = Mathf.Max(speed, Crpg.Unity.Movement.TurnInPlace.StepFor(_agent));
            _locomotion.Apply(speed, transform.lossyScale.y * strideScale, Time.deltaTime);

            var combatant = _view != null ? _view.Combatant : null;
            FollowState(combatant);
            Set(HumanoidAnimatorParameters.Combat, HumanoidAnimatorParameters.CombatHash, combatant != null && !_down && _controller != null && _controller.InCombat && !combatant.IsRemoved);
            Set(HumanoidAnimatorParameters.Talk, HumanoidAnimatorParameters.TalkHash, Talking && !_down && speed < 0.1f);
            // FF-A: the party creeps with the sneak walk while sneaking (GG-1), never in a fight.
            Set(HumanoidAnimatorParameters.Sneak, HumanoidAnimatorParameters.SneakHash, _isParty && Crpg.Game.Sneaking.SneakMode.On && !_down && (_controller == null || !_controller.InCombat));

            for (var i = _pending.Count - 1; i >= 0; i--)
            {
                if (Time.time >= _pending[i].at)
                {
                    var (_, cue, fx) = _pending[i];
                    _pending.RemoveAt(i);
                    Fire(cue);
                    Recoil(cue, fx);
                }
            }
        }

        /// <summary>Falls when the creature goes down, gets up when it's back, lifts the shield when it's raised.</summary>
        private void FollowState(Combatant combatant)
        {
            var down = CombatAnimationPlanner.IsDown(combatant) || _storyDown;
            if (down != _down || !_seenState)
            {
                // A body already down when first seen (a loaded scene) lies there; one struck down falls a moment
                // after the blow starts, with the other reactions. PT-1: a story scene may lay it down at once.
                _downSince = _seenState && !(_storySnap && down) ? Time.time : float.NegativeInfinity;
                _storySnap = false;
                _down = down;
                if (down)
                {
                    _pending.Clear();
                }
            }

            var showDown = _down && Time.time - _downSince >= CombatAnimationPlanner.ReactionDelaySeconds;
            if (showDown != ShowsDown || !_seenState)
            {
                if (showDown && _storyDown && _storyVariant >= 0)
                {
                    _deathVariant = Mathf.Clamp(_storyVariant, 0, HumanoidAnimatorParameters.DeathStates.Length - 1);
                }
                else if (showDown && combatant != null)
                {
                    _deathVariant = CombatAnimationPlanner.DeathVariant(combatant.Id, HumanoidAnimatorParameters.DeathStates.Length);
                }

                ShowDown(showDown, snap: showDown && float.IsNegativeInfinity(_downSince));
            }

            var shieldUp = combatant != null && combatant.ShieldRaised && !_down;
            if (shieldUp && !_shieldUp && _seenState)
            {
                Fire(AnimationCue.Block);
            }

            _shieldUp = shieldUp;
            _seenState = true;
        }

        private void ShowDown(bool down, bool snap)
        {
            ShowsDown = down;
            if (!_parameters.Contains(HumanoidAnimatorParameters.Dead))
            {
                return;
            }

            if (down && _parameters.Contains(HumanoidAnimatorParameters.DeathVariant))
            {
                _animator.SetInteger(HumanoidAnimatorParameters.DeathVariantHash, _deathVariant);
            }

            _animator.SetBool(HumanoidAnimatorParameters.DeadHash, down);
            if (!down)
            {
                return;
            }

            // A swing or flinch asked for just before the fall must not play when the creature gets back up.
            foreach (var trigger in HumanoidAnimatorParameters.Triggers)
            {
                if (_parameters.Contains(trigger))
                {
                    _animator.ResetTrigger(trigger);
                }
            }

            if (snap && _canFall)
            {
                var state = Animator.StringToHash(HumanoidAnimatorParameters.DeathStates[Mathf.Clamp(_deathVariant, 0, HumanoidAnimatorParameters.DeathStates.Length - 1)]);
                if (_animator.HasState(0, state))
                {
                    _animator.Play(state, 0, 1f);
                }
            }
        }

        private void OnFx(CombatFx fx)
        {
            var combatant = _view != null ? _view.Combatant : null;
            var cue = CombatAnimationPlanner.CueFor(fx, combatant, _hits);
            if (cue == AnimationCue.None)
            {
                return;
            }

            if (cue == AnimationCue.HitA || cue == AnimationCue.HitB || cue == AnimationCue.Stagger)
            {
                _hits++;
            }

            if (CombatAnimationPlanner.IsReaction(cue) && fx.Kind != CombatFxKind.ShieldBlock)
            {
                _pending.Add((Time.time + CombatAnimationPlanner.ReactionDelaySeconds, cue, fx));
            }
            else
            {
                Fire(cue);
            }
        }

        /// <summary>
        /// QB-10: a hurt body also leans away from whoever hurt it, by how hard the blow was for it, and a critical hit
        /// knocks it back a step (<see cref="HitRecoil"/>).
        /// </summary>
        private void Recoil(AnimationCue cue, CombatFx fx)
        {
            if (!CombatAnimationPlanner.IsHurt(cue) || fx == null || _down || _animator == null)
            {
                return;
            }

            var creature = _view != null && _view.Combatant != null ? _view.Combatant.Creature : null;
            var weight = Crpg.Game.Animation.HitReaction.Weight(fx.Amount, creature != null ? creature.MaxHitPoints : 0, fx.IsHeavy);
            var attacker = _controller != null ? _controller.ViewOf(fx.Source) : null;
            var from = attacker != null ? attacker.transform.position : transform.position + transform.forward;
            HitRecoil.For(_animator)?.Hit(from, weight, cue == AnimationCue.Stagger);
        }

        /// <summary>Plays a one-off movement now (story scenes may call this too).</summary>
        public void Fire(AnimationCue cue)
        {
            var trigger = HumanoidAnimatorParameters.TriggerFor(cue);
            if (trigger == null || _down)
            {
                return;
            }

            LastCue = cue;
            CuesFired++;
            if (cue == AnimationCue.Stagger && _ready && !_parameters.Contains(trigger))
            {
                // A controller built before QB-10 has no stagger: the heavier flinch stands in.
                trigger = HumanoidAnimatorParameters.HitB;
            }

            if (_ready && _parameters.Contains(trigger))
            {
                _animator.SetTrigger(trigger);
            }

            CueFired?.Invoke(cue);
        }

        /// <summary>Story scenes: kneel, pray (on the knees) or stand back up.</summary>
        public void SetPose(StoryPose pose)
        {
            _pose = pose;
            if (!_ready)
            {
                return;
            }

            var (kneel, pray) = CombatAnimationPlanner.ForPose(pose);
            Set(HumanoidAnimatorParameters.Kneel, HumanoidAnimatorParameters.KneelHash, kneel);
            Set(HumanoidAnimatorParameters.Pray, HumanoidAnimatorParameters.PrayHash, pray);
        }

        public StoryPose Pose => _pose;

        /// <summary>
        /// PT-1: story scenes knock a figure down (thrown by the blast) or lay it down at once (waking on the floor),
        /// and stand it back up. It falls and rises with the same clips as in a fight.
        /// </summary>
        /// <param name="snap">Lying there already (the screen is black), instead of falling.</param>
        /// <param name="variant">Which fall: an index into <see cref="HumanoidAnimatorParameters.DeathStates"/>; -1 for the usual.</param>
        public void SetStoryDown(bool down, bool snap = false, int variant = -1)
        {
            _storyDown = down;
            _storySnap = down && snap;
            _storyVariant = variant;
        }

        /// <summary>True while a story scene has this figure down.</summary>
        public bool StoryDown => _storyDown;

        private void Set(string parameter, int hash, bool value)
        {
            if (_parameters.Contains(parameter))
            {
                _animator.SetBool(hash, value);
            }
        }
    }
}
