using Crpg.Unity.Combat;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// T-3: a box that starts a Yarn node when the party's leader walks into it, once per game: the trigger sets its
    /// story flag as it fires, and doesn't fire while that flag is set. It can wait for another flag first, so a
    /// scripted path plays in order. Not during a fight or another conversation.
    /// </summary>
    public sealed class StoryTrigger : MonoBehaviour
    {
        [SerializeField, Tooltip("The Yarn node to play.")]
        private string node;

        [SerializeField, Tooltip("Size of the box in units.")]
        private Vector3 size = new Vector3(4f, 4f, 4f);

        [SerializeField, Tooltip("flag.* (bool): set when this fires; while it's set, the trigger stays quiet.")]
        private string onceFlag;

        [SerializeField, Tooltip("flag.* (bool), optional: the trigger waits until this is set.")]
        private string requiresFlag;

        private float _nextCheck;

        public string Node
        {
            get => node;
            set => node = value;
        }

        public Vector3 Size
        {
            get => size;
            set => size = value;
        }

        public string OnceFlag
        {
            get => onceFlag;
            set => onceFlag = value;
        }

        public string RequiresFlag
        {
            get => requiresFlag;
            set => requiresFlag = value;
        }

        public bool Contains(Vector3 point) => new Bounds(transform.position, size).Contains(point + new Vector3(0f, 0.5f, 0f));

        private void Update()
        {
            if (Time.time < _nextCheck)
            {
                return;
            }

            _nextCheck = Time.time + 0.2f;
            var party = GameSession.PartyForScene();
            var leader = FindAnyObjectByType<PartyController>()?.Leader;
            var director = StoryDirector.Instance;
            if (party == null || leader == null || director == null || DialogueController.IsAnyOpen || director.PendingCount > 0)
            {
                return;
            }

            if (party.Flags.GetBool(onceFlag) || (!string.IsNullOrEmpty(requiresFlag) && !party.Flags.GetBool(requiresFlag)))
            {
                return;
            }

            var combat = FindAnyObjectByType<CombatController>();
            if ((combat != null && combat.InCombat) || !Contains(leader.transform.position))
            {
                return;
            }

            party.Flags.Set(onceFlag, true);
            director.Queue(node);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.5f);
            Gizmos.DrawWireCube(transform.position, size);
        }
    }
}
