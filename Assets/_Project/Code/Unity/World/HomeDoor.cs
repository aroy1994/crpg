using System.Collections;
using System.Linq;
using Crpg.Unity.Movement;
using Crpg.Unity.Story;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.World
{
    /// <summary>
    /// DD-10: the door of a home the party can enter. Clicking it walks the party to it; there the screen fades, the
    /// party steps through to the other side (the room built off to one side of the town, or back out to the street)
    /// and the camera follows, then the fade lifts. The same component on the inside door leads back out.
    /// </summary>
    [RequireComponent(typeof(Interactable))]
    public sealed class HomeDoor : MonoBehaviour
    {
        /// <summary>How near the leader must be to step through.</summary>
        public const float Reach = 2.2f;

        public const float FadeSeconds = 0.35f;

        [SerializeField, Tooltip("Where the party comes out on the other side.")] private Transform through;
        [SerializeField, Tooltip("The home's id (home.*), for tests and saves of where the party is.")] private string homeId;
        [SerializeField, Tooltip("True on the inside door (leads out).")] private bool leadsOut;

        private Coroutine _going;

        public Transform Through { get => through; set => through = value; }

        public string HomeId { get => homeId; set => homeId = value; }

        public bool LeadsOut { get => leadsOut; set => leadsOut = value; }

        /// <summary>Stepping through right now.</summary>
        public bool Busy => _going != null;

        /// <summary>The last door anyone stepped through (for tests).</summary>
        public static HomeDoor LastUsed { get; private set; }

        public void Use()
        {
            if (_going == null && through != null)
            {
                if (!leadsOut)
                {
                    TouchDirector.SwingDoorNear(transform.position);
                }

                _going = StartCoroutine(Go());
            }
        }

        private IEnumerator Go()
        {
            var party = FindAnyObjectByType<PartyController>();
            var leader = party?.Leader;
            if (leader == null)
            {
                _going = null;
                yield break;
            }

            // Walk up to the door first.
            if (Flat(leader.transform.position, transform.position) > Reach)
            {
                party.OrderMove(transform.position);
                var started = Time.time;
                while (Flat(leader.transform.position, transform.position) > Reach && Time.time - started < 12f)
                {
                    if (Time.time - started > 0.5f && !leader.IsMoving)
                    {
                        break;
                    }

                    yield return null;
                }

                if (Flat(leader.transform.position, transform.position) > Reach * 2f)
                {
                    _going = null;
                    yield break; // couldn't get there
                }
            }

            // QB-9: the door sounds like what it is (a stone door grinds, an old gate creaks), and closes behind them.
            var doorName = name + " " + homeId;
            Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.Foley.DoorCue(doorName, false, Crpg.Game.Audio.AudioIds.Door), transform.position);
            // PT-2 (item 8): the hero turns to the door and opens it (the Mixamo clip, when the controller has it).
            Crpg.Unity.Dialogue.ConversationFacing.TurnTo(leader.transform, transform);
            var animator = StoryClips.Of(leader);
            if (StoryClips.Has(animator, StoryClips.OpenDoor))
            {
                yield return StoryClips.Play(animator, StoryClips.OpenDoor, 0.6f);
            }

            yield return Stage.Fade(1f, FadeSeconds);
            StepThrough(party.Members.Select(m => m.Agent).ToList(), through.position);
            FindAnyObjectByType<IsometricCameraRig>()?.LookAt(through.position);
            LastUsed = this;
            yield return new WaitForSeconds(0.15f);
            Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.Foley.DoorCue(doorName, true, Crpg.Game.Audio.AudioIds.DoorClose), through.position, 0.8f);
            yield return Stage.Fade(0f, FadeSeconds);
            _going = null;
        }

        /// <summary>Puts the walkers on the far side, in a short file so nobody stands inside another.</summary>
        public static void StepThrough(System.Collections.Generic.IList<NavMeshAgent> agents, Vector3 at)
        {
            for (var i = 0; i < agents.Count; i++)
            {
                var spot = at + new Vector3((i % 2) * 0.7f, 0f, (i / 2) * 0.7f);
                if (agents[i] != null && NavMesh.SamplePosition(spot, out var hit, 2f, NavMesh.AllAreas))
                {
                    // FF-14: a member left off the NavMesh (disabled, or a warp that missed) is skipped, not an error.
                    if (agents[i].isActiveAndEnabled && agents[i].Warp(hit.position) && agents[i].isOnNavMesh)
                    {
                        agents[i].ResetPath();
                    }
                }
            }
        }

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}
