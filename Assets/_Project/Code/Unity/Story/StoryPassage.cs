using System.Collections;
using System.Linq;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using UnityEngine;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// PT-2 (items 8 and 9): a way through to another part of the same scene (the Deepdelve's mine mouth into the
    /// adit). When the leader walks into the box the screen fades, the party comes out at the spawn point on the far
    /// side and walks in a few steps, and the fade lifts. Put it under a <see cref="FlagGate"/> to open it only once the
    /// story allows.
    /// </summary>
    public sealed class StoryPassage : MonoBehaviour
    {
        public const float FadeSeconds = 0.5f;

        [SerializeField, Tooltip("The spawn point (in this scene) the party comes out at.")]
        private string targetSpawn = "";

        [SerializeField, Tooltip("Size of the box the leader walks into.")]
        private Vector3 size = new Vector3(2f, 4f, 2f);

        private Coroutine _going;

        public string TargetSpawn
        {
            get => targetSpawn;
            set => targetSpawn = value;
        }

        public Vector3 Size
        {
            get => size;
            set => size = value;
        }

        /// <summary>True when a point is inside the box.</summary>
        public bool Contains(Vector3 point) => new Bounds(transform.position, size).Contains(point + new Vector3(0f, 0.5f, 0f));

        private void Update()
        {
            if (_going != null || Crpg.Unity.Dialogue.DialogueController.IsAnyOpen || SceneTransition.Busy || Stage.FadeAmount > 0.01f)
            {
                return;
            }

            var party = FindAnyObjectByType<PartyController>();
            var leader = party != null ? party.Leader : null;
            var combat = FindAnyObjectByType<Crpg.Unity.Combat.CombatController>();
            if (leader == null || (combat != null && combat.InCombat) || !Contains(leader.transform.position))
            {
                return;
            }

            _going = StartCoroutine(Go(party));
        }

        private IEnumerator Go(PartyController party)
        {
            yield return Stage.Fade(1f, FadeSeconds);
            var spawn = FindObjectsByType<SpawnPoint>(FindObjectsInactive.Exclude).FirstOrDefault(s => s.Id == targetSpawn);
            if (spawn != null)
            {
                party.PlaceAtSpawn(targetSpawn);
                SceneTransition.WalkInHere(party, spawn);
            }

            yield return new WaitForSeconds(0.2f);
            yield return Stage.Fade(0f, FadeSeconds + 0.3f);
            _going = null;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.5f);
            Gizmos.DrawWireCube(transform.position, size);
        }
    }
}
