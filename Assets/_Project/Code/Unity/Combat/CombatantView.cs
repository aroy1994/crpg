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
            if (body != null)
            {
                body.localRotation = down ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
                body.localPosition = new Vector3(0f, down ? 0.5f : 0.75f, 0f);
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
            if (body != null)
            {
                body.localRotation = Quaternion.identity;
                body.localPosition = new Vector3(0f, 0.75f, 0f);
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
