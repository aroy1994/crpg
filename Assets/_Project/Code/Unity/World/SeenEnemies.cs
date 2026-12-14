using System.Collections.Generic;
using Crpg.Unity.Combat;
using Crpg.Unity.Movement;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// Z-1 (R5-5, D2): which enemies the party has seen. An enemy counts once someone in the party has stood within
    /// sight of it with nothing solid between (closer in darkness), or has fought it; after that it stays seen. Seen
    /// enemies get the behind-walls outline, and a red ring on the ground while the party stands in darkness, so a
    /// fight in the dark can still be read. Enemies nobody has seen yet get neither: the outline used to give away
    /// every ambush through the walls. This is only for what's drawn; the rules' flat checks are untouched.
    /// </summary>
    public static class SeenEnemies
    {
        /// <summary>How far the party sees an enemy in light (meters; 70 feet).</summary>
        public const float SightMeters = 14f;

        /// <summary>How far in darkness (meters; 30 feet).</summary>
        public const float DarkSightMeters = 6f;

        /// <summary>In a fight, everyone this close has been noticed, seen or not (meters).</summary>
        public const float FightMeters = 20f;

        public static readonly Color RingColor = new Color(1f, 0.3f, 0.25f, 2.2f);

        private static readonly HashSet<CombatantView> Seen = new HashSet<CombatantView>();
        private static readonly Dictionary<CombatantView, GameObject> Rings = new Dictionary<CombatantView, GameObject>();
        private static readonly RaycastHit[] Hits = new RaycastHit[16];
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public static bool IsSeen(CombatantView view) => view != null && Seen.Contains(view);

        /// <summary>For tests and scripted reveals.</summary>
        public static void MarkSeen(CombatantView view) => Seen.Add(view);

        public static void Forget()
        {
            Seen.Clear();
            Rings.Clear();
        }

        /// <summary>One look around for the whole party. Returns true if <paramref name="enemy"/> is (now) seen.</summary>
        public static bool Look(CombatantView enemy, IReadOnlyList<PartyMember> members, bool dark, bool fighting)
        {
            if (Seen.Contains(enemy))
            {
                return true;
            }

            if (!enemy.isActiveAndEnabled || members == null)
            {
                return false;
            }

            var reach = fighting ? FightMeters : dark ? DarkSightMeters : SightMeters;
            var target = enemy.transform.position + Vector3.up;
            foreach (var member in members)
            {
                if (member == null || !member.isActiveAndEnabled)
                {
                    continue;
                }

                var eye = member.transform.position + (Vector3.up * 1.5f);
                var distance = Vector3.Distance(eye, target);
                if (distance <= reach && (fighting || ClearLine(eye, target, distance)))
                {
                    Seen.Add(enemy);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Shows or hides the red ground ring under a seen, living enemy.</summary>
        public static void ShowRing(CombatantView enemy, bool on)
        {
            Rings.TryGetValue(enemy, out var ring);
            on = on && IsSeen(enemy) && enemy.isActiveAndEnabled && (enemy.Combatant == null || !enemy.Combatant.Creature.IsDead);
            if (ring == null)
            {
                if (!on || enemy.TurnRing == null)
                {
                    return;
                }

                // A copy of the turn ring, so it uses a material the build already has.
                ring = Object.Instantiate(enemy.TurnRing, enemy.TurnRing.transform.parent);
                ring.name = "Dark Ring";
                ring.transform.localScale = enemy.TurnRing.transform.localScale * 0.85f;
                var renderer = ring.GetComponent<Renderer>();
                if (renderer != null)
                {
                    // Unlit, or the ring would be as dark as the floor it lies on.
                    var unlit = BehindSilhouette.DarkRing(RingColor);
                    if (unlit != null)
                    {
                        renderer.sharedMaterial = unlit;
                    }
                    else
                    {
                        var block = new MaterialPropertyBlock();
                        block.SetColor(BaseColor, RingColor);
                        renderer.SetPropertyBlock(block);
                    }
                }

                Rings[enemy] = ring;
            }

            if (ring.activeSelf != on)
            {
                ring.SetActive(on);
            }
        }

        private static bool ClearLine(Vector3 from, Vector3 to, float distance)
        {
            var count = Physics.RaycastNonAlloc(from, (to - from).normalized, Hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                // People don't block the view of people.
                if (!WorldPick.IsActor(Hits[i].collider))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
