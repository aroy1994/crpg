using System.Collections.Generic;
using System.Linq;
using Crpg.Unity.Combat;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// DD-5: who could see the party take something: townsfolk out and about (not asleep indoors), people standing at
    /// their posts (merchants, people to talk to) and guards, within the witness radius with a clear line between.
    /// </summary>
    public static class TheftWatch
    {
        /// <summary>The nearest witness who can see <paramref name="at"/>, or null when nobody can.</summary>
        public static Transform Witness(Vector3 at, float radius, Transform thief) => Candidates(at, radius, thief).FirstOrDefault();

        /// <summary>GG-3: everyone near enough with nothing between them and the spot, nearest first (the senses decide the rest).</summary>
        public static IEnumerable<Transform> Candidates(Vector3 at, float radius, Transform thief)
        {
            return Watchers()
                .Where(w => w != null && w.gameObject.activeInHierarchy && Vector3.Distance(w.position, at) <= radius)
                .OrderBy(w => Vector3.Distance(w.position, at))
                .Where(w => Clear(w, at, thief));
        }

        private static IEnumerable<Transform> Watchers()
        {
            var people = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(i => (i.Kind == InteractableKind.Talk || i.Kind == InteractableKind.Merchant) && i.GetComponentInChildren<Renderer>() != null && !i.name.StartsWith("Readable")
                    && (i.transform.parent == null || i.transform.parent.name != CompanionLivesDirector.RootName)) // FF-11: a companion sees it through approval, not as a witness
                .Select(i => i.transform);
            // Guards are people at their posts or on their rounds; creatures in the wild never count.
            return AmbientBarks.Speakers().Concat(people).Distinct();
        }

        private static bool Clear(Transform witness, Vector3 at, Transform thief)
        {
            var eye = witness.position + (Vector3.up * 1.6f);
            var target = at + (Vector3.up * 0.6f);
            foreach (var hit in Physics.RaycastAll(eye, (target - eye).normalized, Vector3.Distance(eye, target), ~0, QueryTriggerInteraction.Ignore))
            {
                var t = hit.collider.transform;
                if (t.IsChildOf(witness) || (thief != null && t.IsChildOf(thief.root)) || hit.collider.GetComponentInParent<Crpg.Unity.Exploration.Searchable>() != null
                    || hit.collider.GetComponentInParent<CombatantView>() != null)
                {
                    continue;
                }

                return false; // a wall, a house, a cart in the way
            }

            return true;
        }
    }
}
