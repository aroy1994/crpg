using Crpg.Game.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// The scene object for one combatant: which content it is (a build or a creature), its colour, and how it shows
    /// its state (standing, down, dead, fled). The rules object itself is created by <see cref="CombatController"/>.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class CombatantView : MonoBehaviour
    {
        [SerializeField, Tooltip("build.* for party members, creature.* for enemies.")]
        private string contentId;

        [SerializeField] private CombatSide side;
        [SerializeField] private Color color = Color.grey;
        [SerializeField] private Transform body;
        [SerializeField] private Renderer bodyRenderer;

        [SerializeField, Tooltip("Ring shown under the creature whose turn it is.")]
        private GameObject turnRing;

        private NavMeshAgent _agent;
        private MaterialPropertyBlock _block;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private bool _recordedStart;
        private bool _turnOn;

        // U-5: where the body is heading (it slumps and settles over a moment instead of snapping).
        private Quaternion _bodyRotation = Quaternion.identity;
        private Vector3 _bodyPosition = new Vector3(0f, StandingHeight, 0f);
        private Vector3 _standing = new Vector3(0f, StandingHeight, 0f);
        private bool _standingKnown;
        private float _deadSince = -1f;
        private Vector3 _nudge;

        // BB-4: where the body rests (its state, eased) is kept apart from what's drawn, so a creature's code-driven
        // motion (CreatureMotion) can be laid over it without the two fighting.
        private Vector3 _restPosition = new Vector3(0f, StandingHeight, 0f);
        private Quaternion _restRotation = Quaternion.identity;
        private Vector3 _baseScale = Vector3.one;
        private bool _motionScaled;

        /// <summary>BB-4: motion laid over the resting body: meters in this creature's own space.</summary>
        public Vector3 MotionOffset { get; set; }

        /// <summary>BB-4: motion laid over the resting body: a turn about the body's center.</summary>
        public Quaternion MotionRotation { get; set; } = Quaternion.identity;

        /// <summary>BB-4: motion laid over the resting body: squash and stretch (1 leaves it alone).</summary>
        public Vector3 MotionScale { get; set; } = Vector3.one;

        /// <summary>BB-4: the body's standing height above the feet (small creatures sit lower).</summary>
        public float StandingBodyHeight => Standing.y;

        /// <summary>
        /// Z-6: the figure on this combatant falls and lies down with its own death animation (set by its
        /// FigureAnimator), so the body isn't also tipped onto its side or sunk into the ground here.
        /// </summary>
        public bool FigureFalls { get; set; }

        /// <summary>Where a standing body's center sits above the feet, unless the scene placed it otherwise (small creatures).</summary>
        public const float StandingHeight = 0.75f;

        /// <summary>The body's standing spot: where the scene put it (small creatures sit lower).</summary>
        private Vector3 Standing
        {
            get
            {
                if (!_standingKnown && body != null)
                {
                    _standing = body.localPosition;
                    _bodyPosition = _standing;
                    _restPosition = _standing;
                    _restRotation = body.localRotation;
                    _standingKnown = true;
                }

                return _standing;
            }
        }

        /// <summary>U-5: seconds a falling body takes to reach the ground.</summary>
        public const float SlumpSeconds = 0.45f;

        /// <summary>U-5: how far the dead sink once they've fallen (meters), so the living stand out.</summary>
        public const float DeadSink = 0.22f;

        /// <summary>U-5: a short push away from a blow, eased back (meters, in world space).</summary>
        public void Nudge(Vector3 push) => _nudge += push;

        /// <summary>The body has reached where its state puts it (standing, down or dead and settled).</summary>
        public bool Settled => body == null || (Quaternion.Angle(_restRotation, _bodyRotation) < 1f && (_restPosition - TargetBodyPosition).sqrMagnitude < 0.0004f);

        private Vector3 TargetBodyPosition => _bodyPosition - (_deadSince >= 0f && !FigureFalls ? new Vector3(0f, DeadSink * Mathf.Clamp01((Time.time - _deadSince - SlumpSeconds) / 1.2f), 0f) : Vector3.zero);

        private void Update()
        {
            if (body == null)
            {
                return;
            }

            _ = Standing;

            var step = Time.deltaTime / SlumpSeconds;
            _restRotation = Quaternion.Slerp(_restRotation, _bodyRotation, 1f - Mathf.Exp(-6f * step * SlumpSeconds * 2f));
            _nudge = Vector3.Lerp(_nudge, Vector3.zero, 1f - Mathf.Exp(-12f * Time.deltaTime));
            var local = TargetBodyPosition + transform.InverseTransformVector(_nudge);
            _restPosition = Vector3.Lerp(_restPosition, local, 1f - Mathf.Exp(-14f * Time.deltaTime));
            Pose();
        }

        /// <summary>Puts the body where it rests, with any code-driven motion on top.</summary>
        private void Pose()
        {
            body.localRotation = _restRotation * MotionRotation;
            body.localPosition = _restPosition + MotionOffset;
            if (MotionScale != Vector3.one)
            {
                if (!_motionScaled)
                {
                    // Taken when motion starts, not at Awake: a party member's body is resized by its appearance.
                    _baseScale = body.localScale;
                    _motionScaled = true;
                }

                body.localScale = Vector3.Scale(_baseScale, MotionScale);
            }
            else if (_motionScaled)
            {
                body.localScale = _baseScale;
                _motionScaled = false;
            }
        }

        /// <summary>U-4: the capsule is hidden under a real figure, so tints show on the ring under it instead.</summary>
        public bool Dressed => bodyRenderer != null && !bodyRenderer.enabled;

        public string ContentId => contentId;

        /// <summary>For figures an encounter copies (4-8): which creature this copy is.</summary>
        public void SetContentId(string id) => contentId = id;

        public CombatSide Side => side;

        /// <summary>B-1: an encounter puts its figures on their sides (enemy, ally or neutral) when it's planned.</summary>
        public void SetSide(CombatSide value) => side = value;

        public Color Color => color;

        public Transform Body => body;

        public Renderer BodyRenderer => bodyRenderer;

        /// <summary>Z-1: the ring under the figure (the darkness ring is a copy of it).</summary>
        public GameObject TurnRing => turnRing;

        /// <summary>Changes the base tint (party members wear their clothing color).</summary>
        public void SetColor(Color value)
        {
            color = value;
            Tint(color);
        }

        public Combatant Combatant { get; set; }

        public NavMeshAgent Agent => _agent != null ? _agent : (_agent = GetComponent<NavMeshAgent>());

        public bool IsMoving => Agent.enabled && (Agent.pathPending || (Agent.hasPath && Agent.remainingDistance > Agent.stoppingDistance + 0.05f));

        private void Awake()
        {
            RecordStart();
            if (GetComponent<CreatureMotion>() == null)
            {
                // BB-4: every combatant can move by code; the component stands down for figures with their own clips.
                gameObject.AddComponent<CreatureMotion>();
            }
        }

        public void RecordStart()
        {
            if (_recordedStart)
            {
                return;
            }

            _startPosition = transform.position;
            _startRotation = transform.rotation;
            _recordedStart = true;
        }

        /// <summary>Tints the creature while a spell's area preview covers it; null puts its own look back.</summary>
        public void SetAreaHighlight(Color? tint)
        {
            if (Dressed && turnRing != null)
            {
                turnRing.SetActive(tint.HasValue || _turnOn);
                RingTint(tint);
                return;
            }

            if (tint.HasValue)
            {
                Tint(Color.Lerp(color, tint.Value, 0.65f));
            }
            else
            {
                ShowState();
            }
        }

        public void SetTurnHighlight(bool on)
        {
            _turnOn = on;
            if (turnRing != null)
            {
                turnRing.SetActive(on);
            }
        }

        public void Stop()
        {
            if (Agent.enabled && Agent.isOnNavMesh)
            {
                Agent.ResetPath();
            }
        }

        /// <summary>Lays the capsule down when unconscious or dead, greys it out when dead, hides it once fled.</summary>
        public void ShowState()
        {
            if (Combatant == null)
            {
                return;
            }

            var down = Combatant.Creature.IsDead || !Combatant.Creature.CanAct;
            var lying = down && !FigureFalls;
            _bodyRotation = lying ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            _bodyPosition = lying ? new Vector3(0f, Mathf.Min(0.5f, Standing.y), 0f) : Standing;
            if (Combatant.Creature.IsDead && _deadSince < 0f)
            {
                _deadSince = Time.time;
                Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.Fall, transform.position);
            }
            else if (!Combatant.Creature.IsDead)
            {
                _deadSince = -1f;
            }

            if (body != null && !isActiveAndEnabled)
            {
                _ = Standing;
                _restRotation = _bodyRotation;
                _restPosition = _bodyPosition;
                Pose();
            }

            Tint(Combatant.Creature.IsDead ? color * 0.35f : down ? color * 0.6f : color);
            foreach (var collider in GetComponentsInChildren<Collider>())
            {
                collider.enabled = !Combatant.Creature.IsDead;
            }

            if (Combatant.HasFled && !IsMoving)
            {
                gameObject.SetActive(false);
            }
        }

        /// <summary>Back to where the scene started: used by Restart.</summary>
        public void ResetToStart()
        {
            gameObject.SetActive(true);
            Agent.enabled = true;
            Agent.Warp(_startPosition);
            transform.rotation = _startRotation;
            _bodyRotation = Quaternion.identity;
            _bodyPosition = Standing;
            _deadSince = -1f;
            _nudge = Vector3.zero;
            if (body != null)
            {
                _restRotation = _bodyRotation;
                _restPosition = _bodyPosition;
                MotionOffset = Vector3.zero;
                MotionRotation = Quaternion.identity;
                MotionScale = Vector3.one;
                Pose();
            }

            Tint(color);
            foreach (var collider in GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = true;
            }

            SetTurnHighlight(false);
        }

        /// <summary>U-4: takes the figure off (back to the plain capsule), for a copy standing in for another creature.</summary>
        public void Undress()
        {
            if (!Dressed)
            {
                return;
            }

            var figure = body != null ? body.Find("Figure") : null;
            if (figure != null)
            {
                Destroy(figure.gameObject);
            }

            bodyRenderer.enabled = true;
        }

        private void RingTint(Color? tint)
        {
            var ring = turnRing.GetComponent<Renderer>();
            if (ring == null)
            {
                return;
            }

            if (!tint.HasValue)
            {
                ring.SetPropertyBlock(null);
                return;
            }

            _block ??= new MaterialPropertyBlock();
            ring.GetPropertyBlock(_block);
            _block.SetColor("_BaseColor", tint.Value);
            ring.SetPropertyBlock(_block);
        }

        private void Tint(Color tint)
        {
            if (bodyRenderer == null)
            {
                return;
            }

            _block ??= new MaterialPropertyBlock();
            bodyRenderer.GetPropertyBlock(_block);
            _block.SetColor("_BaseColor", tint);
            bodyRenderer.SetPropertyBlock(_block);
        }
    }
}
