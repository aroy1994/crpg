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

        /// <summary>
        /// The click's target along <paramref name="ray"/>, or false when nothing was hit at all. Out of a fight the
        /// pointer looks past the party to something to use just behind them (<paramref name="usablePastParty"/>, H-15);
        /// in a fight a party member is a target (a heal), so it stays the pick.
        /// </summary>
        public static bool Raycast(Ray ray, out RaycastHit hit, float maxDistance = 500f, bool usablePastParty = false)
        {
            var count = Physics.RaycastNonAlloc(ray, Hits, maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            Array.Sort(Hits, 0, count, HitDistance.Instance);
            var fallback = -1;
            for (var i = 0; i < count; i++)
            {
                var collider = Hits[i].collider;
                if (IsActor(collider))
                {
                    // Z-1 (R5-6): the pointer is on an enemy's see-through outline behind one of the party: the click is
                    // for the enemy, which couldn't be clicked at all before.
                    hit = Hits[i];
                    if (collider.GetComponentInParent<Movement.PartyMember>() != null)
                    {
                        var found = false;
                        for (var k = i + 1; k < count; k++)
                        {
                            if (IsLivingEnemy(Hits[k].collider))
                            {
                                hit = Hits[k];
                                found = true;
                                break;
                            }
                        }

                        // H-15: the party stands in front of the altar it walked up to, between it and the camera, so
                        // the altar's click box was hidden behind the hero's own body. Something to use just behind
                        // one of the party (before the ground there) is what the pointer means.
                        for (var k = i + 1; usablePastParty && !found && k < count; k++)
                        {
                            if (IsUsableBehindParty(Hits[k].collider))
                            {
                                hit = Hits[k];
                                break;
                            }

                            if (EndsTheLook(Hits[k]))
                            {
                                break;
                            }
                        }
                    }

                    return true;
                }

                // Z-1 (R5-9): a tree faded out of the way lets the click through, as a faded rock overhang does.
                if (IsFadedAway(collider))
                {
                    continue;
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

        /// <summary>Z-1 (R5-4): the named place (a building, a camp) under the pointer, or null. Never blocks a click.</summary>
        public static PlaceName PlaceUnder(Ray ray, float maxDistance = 500f)
        {
            var count = Physics.RaycastNonAlloc(ray, Hits, maxDistance, 1 << PlaceName.Layer, QueryTriggerInteraction.Collide);
            PlaceName nearest = null;
            var best = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var place = Hits[i].collider.GetComponent<PlaceName>();
                if (place != null && Hits[i].distance < best)
                {
                    best = Hits[i].distance;
                    nearest = place;
                }
            }

            return nearest;
        }

        /// <summary>Things a click means directly: someone or something to use.</summary>
        public static bool IsActor(Collider collider) =>
            collider.GetComponentInParent<Interactable>() != null
            || collider.GetComponentInParent<Movement.PartyMember>() != null
            || collider.GetComponentInParent<Combat.CombatantView>() != null
            || collider.GetComponentInParent<Exploration.ExplorationTarget>() != null;

        /// <summary>How see-through scenery must be before clicks pass it (the fader stops at about 0.75).</summary>
        public const float FadedEnough = 0.3f;

        /// <summary>Scenery the wall fader has turned see-through right now.</summary>
        public static bool IsFadedAway(Collider collider)
        {
            var fadeable = collider.GetComponentInParent<Fadeable>();
            return fadeable != null && fadeable.Fade >= FadedEnough;
        }

        private static bool IsLivingEnemy(Collider collider)
        {
            var view = collider.GetComponentInParent<Combat.CombatantView>();
            return view != null && view.Side == Crpg.Game.Combat.CombatSide.Enemies && (view.Combatant == null || !view.Combatant.Creature.IsDead);
        }

        /// <summary>H-15: an interactable that isn't itself one of the party (a companion's own talk box).</summary>
        private static bool IsUsableBehindParty(Collider collider) =>
            collider.GetComponentInParent<Interactable>() != null && collider.GetComponentInParent<Movement.PartyMember>() == null;

        /// <summary>H-15: solid scenery near walkable ground (the floor, a wall's foot): nothing past it can be seen.</summary>
        private static bool EndsTheLook(RaycastHit hit) =>
            !hit.collider.isTrigger && !IsActor(hit.collider) && !IsFadedAway(hit.collider) && NearGround(hit.point);

        public static bool NearGround(Vector3 point) =>
            NavMesh.SamplePosition(point, out var ground, GroundReach, NavMesh.AllAreas) && Mathf.Abs(ground.position.y - point.y) < 0.6f;

        private sealed class HitDistance : System.Collections.Generic.IComparer<RaycastHit>
        {
            public static readonly HitDistance Instance = new HitDistance();

            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }
    }
}
