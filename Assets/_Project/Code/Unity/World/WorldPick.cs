using System;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.World
{
    /// <summary>
    /// P-1 (playtest fixes 1 and 5): what a click in the world means. A plain raycast stopped at the first collider, so a
    /// faded rock overhang or ceiling between the camera and the floor caught the click, the move target landed on top
    /// of the rock, and the click vanished. Here the ray keeps going past scenery that isn't near walkable ground, so
    /// the click reaches the floor the player can see through the fade. Creatures, party members and interactables are
    /// always taken where they're hit; empty trigger volumes never are.
    /// </summary>
    public static class WorldPick
    {
        /// <summary>How far from a hit point the NavMesh may be for the hit to count as "the ground there".</summary>
        public const float GroundReach = 0.9f;

        private static readonly RaycastHit[] Hits = new RaycastHit[32];

        /// <summary>The click's target along <paramref name="ray"/>, or false when nothing was hit at all.</summary>
        public static bool Raycast(Ray ray, out RaycastHit hit, float maxDistance = 500f)
        {
            var count = Physics.RaycastNonAlloc(ray, Hits, maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            Array.Sort(Hits, 0, count, HitDistance.Instance);
            var fallback = -1;
            for (var i = 0; i < count; i++)
            {
                var collider = Hits[i].collider;
                if (IsActor(collider))
                {
                    hit = Hits[i];
                    return true;
                }

                if (collider.isTrigger)
                {
                    continue;
                }

                if (fallback < 0)
                {
                    fallback = i;
                }

                if (NearGround(Hits[i].point))
                {
                    hit = Hits[i];
                    return true;
                }
            }

            // Nothing walkable on the ray: the first solid thing (the caller says "can't go there").
            hit = fallback >= 0 ? Hits[fallback] : default;
            return fallback >= 0;
        }

        /// <summary>Things a click means directly: someone or something to use.</summary>
        public static bool IsActor(Collider collider) =>
            collider.GetComponentInParent<Interactable>() != null
            || collider.GetComponentInParent<Movement.PartyMember>() != null
            || collider.GetComponentInParent<Combat.CombatantView>() != null
            || collider.GetComponentInParent<Exploration.ExplorationTarget>() != null;

        public static bool NearGround(Vector3 point) =>
            NavMesh.SamplePosition(point, out var ground, GroundReach, NavMesh.AllAreas) && Mathf.Abs(ground.position.y - point.y) < 0.6f;

        private sealed class HitDistance : System.Collections.Generic.IComparer<RaycastHit>
        {
            public static readonly HitDistance Instance = new HitDistance();

            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }
    }
}
