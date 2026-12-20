using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Animation;
using Crpg.Game.Combat;
using Crpg.Unity.Art;
using Crpg.Unity.Content;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// BB-4: moves a creature that has no clips of its own: it breathes or hovers, scuttles or drifts as it travels,
    /// lunges when it Strikes, rears to cast, flinches when hurt, and collapses, fades, melts or falls apart when it
    /// dies. Which of those it does comes from the creature's data (<see cref="CreatureMotionPlanner"/>); all the
    /// curves are plain maths (<see cref="CreatureMotionMath"/>). This component only reads the clock and the fight's
    /// visual beats and hands the pose to its <see cref="CombatantView"/>. Every combatant gets one; it stands down
    /// for a figure that animates itself (a humanoid with the shared controller).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CreatureMotion : MonoBehaviour
    {
        private const float RecheckSeconds = 0.5f;
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        private readonly List<(Renderer Renderer, float Alpha)> _fading = new List<(Renderer, float)>();
        private CombatantView _view;
        private CombatController _controller;
        private NavMeshAgent _agent;
        private CreatureParts _parts;
        private MaterialPropertyBlock _block;
        private GameObject _knot;
        private readonly List<ParticleSystem> _auras = new List<ParticleSystem>();
        private bool _subscribed;
        private bool _decided;
        private bool _ownsFall;
        private bool _seenState;
        private int _frames;
        private int _hits;
        private float _nextCheck;
        private float _phase;
        private float _travelled;
        private float _moveWeight;
        private float _lungeAt = -1f;
        private float _sideAt = -1f;
        private float _castAt = -1f;
        private float _flinchAt = -1f;
        private float _flinchStrength = 1f;
        private float _downAt = -1f;
        private float _alphaShown = 1f;
        private Vector3 _lungeDirection = Vector3.forward;
        private Vector3 _sideDirection = Vector3.right;

        /// <summary>
        /// BB-4 audio hook: raised for each attack, cast, hit and death a code-driven creature shows, with the creature
        /// it happened to. The audio code can listen here for creature voices (a rat's squeal, a ghost's cold breath)
        /// without this class knowing any cue IDs. Weapon, spell and body-fall sounds already play elsewhere.
        /// </summary>
        public static event Action<CombatantView, CreatureMoment> MomentPlayed;

        /// <summary>How this creature moves; null until it's worked out (the frame after it appears).</summary>
        public CreatureMotionProfile Profile { get; private set; }

        /// <summary>True when this component is moving the body (false for a figure with its own clips).</summary>
        public bool Driving => _decided && Profile != null;

        /// <summary>The last pose handed to the body (tests read it).</summary>
        public MotionPose Pose { get; private set; } = MotionPose.Rest;

        public CreatureMoment? LastMoment { get; private set; }

        public int MomentsPlayed { get; private set; }

        public bool Lunging => _lungeAt >= 0f;

        public bool Flinching => _flinchAt >= 0f;

        /// <summary>0 while it lives; climbs to 1 as it goes down, and stays there.</summary>
        public float DeathProgress => _downAt < 0f || Profile == null ? 0f : Mathf.Clamp01((Time.time - _downAt) / Mathf.Max(0.05f, Profile.DeathSeconds));

        /// <summary>True when this creature's death is shown here (a fade, a collapse) instead of the body tipping over.</summary>
        public bool OwnsFall => _ownsFall;

        /// <summary>The named pieces being moved (legs, wings, bands); 0 for a single mesh.</summary>
        public int PartCount => _parts?.Count ?? 0;

        private void Awake()
        {
            _view = GetComponent<CombatantView>();
            _agent = GetComponent<NavMeshAgent>();
            _phase = Mathf.Abs((transform.position.x * 0.73f) + (transform.position.z * 1.31f)) % 6.2832f;
        }

        private void Start()
        {
            _controller = FindAnyObjectByType<CombatController>();
            Subscribe();
        }

        private void OnEnable() => Subscribe();

        private void OnDisable()
        {
            if (_subscribed && _controller != null)
            {
                _controller.FxShown -= OnFx;
            }

            _subscribed = false;
        }

        private void Subscribe()
        {
            if (_subscribed || _controller == null)
            {
                return;
            }

            _controller.FxShown += OnFx;
            _subscribed = true;
        }

        private void Update()
        {
            if (_view == null || _view.Body == null)
            {
                return;
            }

            // The frame after it appears, so a figure's own animator has had its Start; then now and again, because a
            // party member's figure can be put on later.
            if (++_frames < 2)
            {
                return;
            }

            if (!_decided || Time.time >= _nextCheck)
            {
                _nextCheck = Time.time + RecheckSeconds;
                Decide();
            }

            if (Profile == null)
            {
                return;
            }

            var pose = Step(Time.time, Time.deltaTime);
            Show(pose);
        }

        /// <summary>Works out whether this creature needs moving by code, and how.</summary>
        private void Decide()
        {
            var animated = GetComponentsInChildren<FigureAnimator>().Any(a => a.enabled && a.Animator != null && a.Animator.runtimeAnimatorController != null);
            if (animated)
            {
                if (Profile != null)
                {
                    StandDown();
                }

                _decided = true;
                return;
            }

            if (Profile != null)
            {
                return;
            }

            var data = Data();
            var flies = data != null && data.OtherSpeeds != null && data.OtherSpeeds.ContainsKey(CreatureMotionPlanner.FlySpeed);
            var traits = data?.Traits ?? new List<string>();
            Profile = CreatureMotionPlanner.For(traits, data?.Size, flies, data?.Motion);
            _decided = true;

            // Limbs only where the gait has them: an upright thing's model may have bones with the same names.
            _parts = Profile.Gait == CreatureGait.Lurch ? null : CreatureParts.Find(_view.Body);

            // A death shown here needs something to show it on: a look that works on any body (fading, melting), a
            // model to fold up, or loose pieces to drop. Anything else topples the old way (a stone pillar should).
            _ownsFall = Profile.Death == DeathStyle.Fade || Profile.Death == DeathStyle.Melt
                || (Profile.Death == DeathStyle.Collapse && _view.Dressed)
                || (Profile.Death == DeathStyle.FallApart && _parts != null && _parts.HasLooseParts);
            if (_ownsFall)
            {
                _view.FigureFalls = true;
            }

            foreach (var renderer in _view.Body.GetComponentsInChildren<Renderer>(true))
            {
                var material = renderer.sharedMaterial;
                if ((renderer is MeshRenderer || renderer is SkinnedMeshRenderer) && material != null && material.HasProperty(AlphaId))
                {
                    _fading.Add((renderer, material.GetFloat(AlphaId)));
                }
            }

            Auras(traits, CreatureMotionPlanner.SizeScale(data?.Size));
        }

        private CreatureData Data()
        {
            if (_view.Combatant?.StatBlock != null)
            {
                return _view.Combatant.StatBlock;
            }

            var id = _view.ContentId;
            return !string.IsNullOrEmpty(id) && ContentSource.Registry.TryGet<CreatureData>(id, out var data) ? data : null;
        }

        private void Auras(ICollection<string> traits, float scale)
        {
            // A summoned creature's figure starts as a copy of its summoner's: whatever that one wore isn't this one's.
            foreach (Transform child in transform)
            {
                if (child.name.StartsWith(CreatureAuras.Prefix, StringComparison.Ordinal))
                {
                    Destroy(child.gameObject);
                }
            }

            var height = _view.StandingBodyHeight * 2f;
            if (traits.Contains(CreatureMotionPlanner.TouchedTrait))
            {
                _auras.Add(CreatureAuras.Frost(transform, height, scale));
            }
            else if (Profile.Gait == CreatureGait.Drift)
            {
                _auras.Add(CreatureAuras.WardMotes(transform, height, scale));
            }

            _auras.RemoveAll(a => a == null);
            var knot = GetComponentInChildren<TouchedKnot>();
            _knot = knot != null ? knot.Build(transform) : null;
        }

        /// <summary>Gives the body back to whoever animates it now.</summary>
        private void StandDown()
        {
            Profile = null;
            _parts?.Restore();
            _parts = null;
            if (_ownsFall)
            {
                _ownsFall = false;
            }

            _view.MotionOffset = Vector3.zero;
            _view.MotionRotation = Quaternion.identity;
            _view.MotionScale = Vector3.one;
            SetAlpha(1f);
            Pose = MotionPose.Rest;
        }

        /// <summary>One frame of motion: the pose for now, and the limbs moved to match.</summary>
        private MotionPose Step(float now, float deltaTime)
        {
            var combatant = _view.Combatant;
            var down = combatant != null && CombatAnimationPlanner.IsDown(combatant);
            if (down && _downAt < 0f)
            {
                // A body already down when first seen (a loaded scene) lies there; one struck down goes a beat after the blow.
                _downAt = _seenState ? now + (CombatAnimationPlanner.ReactionDelaySeconds * 0.5f) : now - 100f;
                _lungeAt = _sideAt = _castAt = _flinchAt = -1f;
                if (_seenState)
                {
                    Moment(CreatureMoment.Death);
                }

                SetAuras(false);
            }
            else if (!down && _downAt >= 0f)
            {
                _downAt = -1f;
                _parts?.Restore();
                SetAuras(true);
            }

            _seenState |= combatant != null;
            if (_downAt >= 0f)
            {
                var amount = Mathf.Clamp01((now - _downAt) / Mathf.Max(0.05f, Profile.DeathSeconds));
                if (!_ownsFall)
                {
                    return MotionPose.Rest; // the combatant tips it over itself
                }

                var fallen = CreatureMotionMath.Death(Profile, amount);
                // A flier comes down out of the air as it folds.
                fallen.Up += Profile.Hover * (1f - CreatureMotionMath.Ease(amount * 2f));
                _parts?.Die(Profile.Death, CreatureMotionMath.Ease(amount));
                return fallen;
            }

            var speed = _agent != null && _agent.enabled ? _agent.velocity.magnitude : 0f;
            _travelled += speed * deltaTime;
            _moveWeight = Mathf.MoveTowards(_moveWeight, speed > 0.15f ? 1f : 0f, deltaTime * 6f);

            var idle = CreatureMotionMath.Idle(Profile, now, _phase);
            idle.Up -= Profile.Hover;
            var pose = idle.Times(1f - (_moveWeight * 0.7f)).Plus(CreatureMotionMath.Move(Profile, _travelled, _moveWeight));
            pose.Up += Profile.Hover;

            var attack = 0f;
            var push = Vector3.zero;
            if (Running(ref _lungeAt, now, Profile.LungeSeconds, out var lunge))
            {
                var reach = CreatureMotionMath.Lunge(Profile, lunge);
                attack = CreatureMotionMath.OutAndBack(lunge);
                push += _lungeDirection * reach.Forward;
                reach.Forward = 0f;
                pose = pose.Plus(reach);
            }

            if (Running(ref _sideAt, now, 0.3f, out var dodge))
            {
                push += _sideDirection * (0.18f * CreatureMotionMath.OutAndBack(dodge));
            }

            if (Running(ref _castAt, now, 0.6f, out var cast))
            {
                pose = pose.Plus(CreatureMotionMath.Cast(Profile, cast));
                attack = Mathf.Max(attack, Mathf.Sin(cast * Mathf.PI) * 0.6f);
            }

            if (Running(ref _flinchAt, now, Profile.FlinchSeconds, out var flinch))
            {
                pose = pose.Plus(CreatureMotionMath.Flinch(Profile, flinch).Times(_flinchStrength));
            }

            pose.Forward += push.z;
            pose.Side += push.x;
            _parts?.Animate(Profile, now, _phase, _travelled, _moveWeight, attack);
            return pose;
        }

        /// <summary>True while a one-off started at <paramref name="startedAt"/> is still playing; switches it off when it ends.</summary>
        private static bool Running(ref float startedAt, float now, float seconds, out float t)
        {
            t = 0f;
            if (startedAt < 0f)
            {
                return false;
            }

            t = (now - startedAt) / Mathf.Max(0.05f, seconds);
            if (t >= 1f)
            {
                startedAt = -1f;
                return false;
            }

            // A reaction waits for the blow: before its time it's pending, not playing.
            return t >= 0f;
        }

        private void Show(MotionPose pose)
        {
            Pose = pose;
            var offset = new Vector3(pose.Side, pose.Up, pose.Forward);
            // The body is squashed about its center: lower it by the same amount so its feet stay on the ground.
            offset.y -= _view.StandingBodyHeight * (1f - pose.ScaleY);
            var scale = new Vector3(pose.ScaleXZ, pose.ScaleY, pose.ScaleXZ);
            if (_fading.Count == 0 && pose.Alpha < 0.999f)
            {
                // Nothing here can turn transparent (a capsule, a painted model): it dwindles instead.
                scale *= Mathf.Max(0.02f, pose.Alpha);
            }

            _view.MotionOffset = offset;
            _view.MotionRotation = Quaternion.Euler(pose.Pitch, pose.Yaw, pose.Roll);
            _view.MotionScale = scale;
            SetAlpha(pose.Alpha);
        }

        private void SetAlpha(float alpha)
        {
            if (_fading.Count == 0 || Mathf.Approximately(alpha, _alphaShown))
            {
                return;
            }

            _alphaShown = alpha;
            _block ??= new MaterialPropertyBlock();
            foreach (var (renderer, own) in _fading)
            {
                if (renderer == null)
                {
                    continue;
                }

                renderer.GetPropertyBlock(_block);
                _block.SetFloat(AlphaId, own * alpha);
                renderer.SetPropertyBlock(_block);
            }
        }

        private void SetAuras(bool on)
        {
            foreach (var aura in _auras)
            {
                if (aura == null)
                {
                    continue;
                }

                if (on)
                {
                    aura.Play();
                }
                else
                {
                    aura.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }

            if (_knot != null)
            {
                foreach (var system in _knot.GetComponentsInChildren<ParticleSystem>())
                {
                    if (on)
                    {
                        system.Play();
                    }
                    else
                    {
                        system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    }
                }
            }
        }

        private void OnFx(CombatFx fx)
        {
            if (Profile == null || _view == null || _downAt >= 0f)
            {
                return;
            }

            var self = _view.Combatant;
            var cue = CombatAnimationPlanner.CueFor(fx, self, _hits);
            switch (cue)
            {
                case AnimationCue.None:
                    return;
                case AnimationCue.Cast:
                case AnimationCue.Bow:
                case AnimationCue.Throw:
                    // A spell, a spat web, a thrown shard: it rears rather than leaps.
                    _castAt = Time.time;
                    Moment(cue == AnimationCue.Cast ? CreatureMoment.Cast : CreatureMoment.Attack);
                    break;
                case AnimationCue.HitA:
                case AnimationCue.HitB:
                case AnimationCue.Stagger: // QB-10: a critical hit (heavy, so the flinch is the stronger one)
                    _hits++;
                    _flinchStrength = fx.IsHeavy ? 1.5f : 1f;
                    _flinchAt = Time.time + ReactionDelay(fx);
                    Moment(CreatureMoment.Hit);
                    break;
                case AnimationCue.Block:
                    _flinchStrength = 0.5f;
                    _flinchAt = Time.time;
                    break;
                case AnimationCue.Dodge:
                    _sideDirection = Local(Vector3.Cross(Vector3.up, Toward(fx.Source)));
                    _sideAt = Time.time + ReactionDelay(fx);
                    break;
                default:
                    _lungeDirection = Local(Toward(fx.Target));
                    _lungeAt = Time.time;
                    Moment(CreatureMoment.Attack);
                    break;
            }
        }

        /// <summary>A code-driven attacker's blow lands at the far end of its lunge; one with clips, a little later.</summary>
        private float ReactionDelay(CombatFx fx)
        {
            var attacker = _controller != null ? _controller.ViewOf(fx.Source) : null;
            var motion = attacker != null ? attacker.GetComponent<CreatureMotion>() : null;
            return motion != null && motion.Profile != null ? motion.Profile.LungeSeconds * 0.35f : 0.05f;
        }

        /// <summary>The flat direction from this creature to another, in the world; forward when there's no other.</summary>
        private Vector3 Toward(Combatant other)
        {
            var view = _controller != null ? _controller.ViewOf(other) : null;
            var direction = view != null ? view.transform.position - transform.position : transform.forward;
            direction.y = 0f;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
        }

        private Vector3 Local(Vector3 world) => transform.InverseTransformDirection(world);

        private void Moment(CreatureMoment moment)
        {
            LastMoment = moment;
            MomentsPlayed++;
            MomentPlayed?.Invoke(_view, moment);
        }
    }
}
