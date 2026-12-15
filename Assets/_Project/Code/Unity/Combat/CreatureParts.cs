using System;
using System.Collections.Generic;
using Crpg.Game.Animation;
using UnityEngine;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// BB-4: the loose pieces of an unrigged body (legs, wings, a tail, a crawler's segments, a construct's bands),
    /// turned by code. Pieces are found by name under the body, so a model only has to name its parts: "Leg…" (hangs
    /// down, swings fore and aft), "SideLeg…" (sticks out sideways, like a spider's), "Arm…", "Wing…", "Tail…",
    /// "Segment…", "Mandible…", "Band…", ending in L or R for the left or right side.
    /// </summary>
    public sealed class CreatureParts
    {
        private const float Tau = 6.2831853f;

        private enum Kind
        {
            SideLeg,
            Leg,
            Arm,
            Wing,
            Tail,
            Segment,
            Mandible,
            Band,
        }

        private static readonly (string Prefix, Kind Kind)[] Names =
        {
            ("SideLeg", Kind.SideLeg), ("Leg", Kind.Leg), ("Arm", Kind.Arm), ("Wing", Kind.Wing), ("Tail", Kind.Tail),
            ("Segment", Kind.Segment), ("Mandible", Kind.Mandible), ("Band", Kind.Band),
        };

        private sealed class Part
        {
            public Transform Transform;
            public Kind Kind;
            public int Index;
            public float Side;
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Scale;
        }

        private readonly List<Part> _parts = new List<Part>();

        public int Count => _parts.Count;

        /// <summary>True when the body has pieces that can drop apart (a construct's bands).</summary>
        public bool HasLooseParts { get; private set; }

        /// <summary>The named pieces under a body; null when it has none (a single mesh, a capsule).</summary>
        public static CreatureParts Find(Transform body)
        {
            if (body == null)
            {
                return null;
            }

            var found = new CreatureParts();
            var counts = new Dictionary<Kind, int>();
            foreach (var child in body.GetComponentsInChildren<Transform>(true))
            {
                if (child == body)
                {
                    continue;
                }

                foreach (var (prefix, kind) in Names)
                {
                    if (!child.name.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    counts.TryGetValue(kind, out var index);
                    counts[kind] = index + 1;
                    found._parts.Add(new Part
                    {
                        Transform = child,
                        Kind = kind,
                        Index = index,
                        Side = child.name.EndsWith("L", StringComparison.Ordinal) ? -1f : child.name.EndsWith("R", StringComparison.Ordinal) ? 1f : 0f,
                        Position = child.localPosition,
                        Rotation = child.localRotation,
                        Scale = child.localScale,
                    });
                    found.HasLooseParts |= kind == Kind.Band;
                    break;
                }
            }

            return found._parts.Count > 0 ? found : null;
        }

        /// <summary>
        /// A living body: legs step with the distance travelled, wings beat, a tail sways, segments ripple, mandibles
        /// open on a strike (<paramref name="attack"/> is 0 to 1), bands turn.
        /// </summary>
        public void Animate(CreatureMotionProfile profile, float time, float phase, float travelled, float moveWeight, float attack)
        {
            var step = travelled * profile.StepsPerMeter * Tau;
            var calm = profile.Still ? 0.2f : 1f;
            foreach (var part in _parts)
            {
                if (part.Transform == null)
                {
                    continue;
                }

                var turn = Quaternion.identity;
                switch (part.Kind)
                {
                    case Kind.Leg:
                        // Neighbouring legs step in turn; the two sides are half a step apart.
                        var gait = Mathf.Sin(step + (part.Index * 2.1f) + (part.Side > 0f ? Mathf.PI : 0f));
                        turn = Quaternion.Euler((gait * 30f * moveWeight) + (Mathf.Sin((time * 1.7f) + part.Index + phase) * 2f * calm) - (attack * 12f), 0f, 0f);
                        break;
                    case Kind.SideLeg:
                        // A leg that sticks out sideways sweeps fore and aft about the upright, lifting as it comes forward.
                        var sweep = step + (part.Index * 2.1f) + (part.Side > 0f ? Mathf.PI : 0f);
                        turn = Quaternion.Euler(0f, (Mathf.Sin(sweep) * 24f * moveWeight * -part.Side) + (Mathf.Sin((time * 1.7f) + part.Index + phase) * 2f * calm),
                            ((Mathf.Max(0f, Mathf.Cos(sweep)) * 14f * moveWeight) + (attack * 10f)) * part.Side);
                        break;
                    case Kind.Arm:
                        turn = Quaternion.Euler((Mathf.Sin(step + (part.Side > 0f ? Mathf.PI : 0f)) * 18f * moveWeight) - (attack * 65f), 0f, 0f);
                        break;
                    case Kind.Wing:
                        var beat = Mathf.Sin((time * Mathf.Lerp(3.2f, 5f, moveWeight) * Tau) + phase);
                        turn = Quaternion.Euler(0f, 0f, ((beat * 38f) + (attack * 25f)) * -part.Side);
                        break;
                    case Kind.Tail:
                        turn = Quaternion.Euler(0f, Mathf.Sin((time * 2.1f) + phase) * 14f * Mathf.Max(calm, moveWeight), 0f);
                        break;
                    case Kind.Segment:
                        var ripple = (Mathf.Sin(step - (part.Index * 0.9f)) * 11f * moveWeight) + (Mathf.Sin((time * 1.3f) - (part.Index * 0.7f) + phase) * 2.5f * calm);
                        turn = Quaternion.Euler(0f, ripple, 0f);
                        break;
                    case Kind.Mandible:
                        turn = Quaternion.Euler(0f, ((attack * 28f) + ((Mathf.Sin((time * 3f) + phase) + 1f) * 2f * calm)) * part.Side, 0f);
                        break;
                    case Kind.Band:
                        // Counter-turning bands; a strike throws them wide for a moment.
                        turn = Quaternion.Euler(0f, time * 40f * (part.Index % 2 == 0 ? 1f : -1f), 0f);
                        part.Transform.localScale = part.Scale * (1f + (attack * 0.35f));
                        break;
                }

                part.Transform.localRotation = part.Rotation * turn;
                part.Transform.localPosition = part.Position;
            }
        }

        /// <summary>A dying body, <paramref name="amount"/> 0 to 1: limbs go slack and splay; a construct's bands drop.</summary>
        public void Die(DeathStyle style, float amount)
        {
            foreach (var part in _parts)
            {
                if (part.Transform == null)
                {
                    continue;
                }

                var side = part.Side != 0f ? part.Side : (part.Index % 2 == 0 ? 1f : -1f);
                switch (part.Kind)
                {
                    case Kind.SideLeg:
                    case Kind.Leg:
                    case Kind.Arm:
                        part.Transform.localRotation = part.Rotation * Quaternion.Euler(0f, 0f, side * 55f * amount);
                        break;
                    case Kind.Wing:
                        part.Transform.localRotation = part.Rotation * Quaternion.Euler(0f, 0f, side * 30f * amount);
                        break;
                    case Kind.Band when style == DeathStyle.FallApart:
                        // Each band drops and tips a different way, so they land as a heap rather than a stack.
                        var fall = Mathf.Clamp01((amount * 1.3f) - (part.Index * 0.1f));
                        part.Transform.localPosition = Vector3.Lerp(part.Position, new Vector3(part.Position.x + (side * 0.25f), 0.3f + (part.Index * 0.15f), part.Position.z + (0.2f * (part.Index % 3 - 1))), fall * fall);
                        part.Transform.localRotation = part.Rotation * Quaternion.Euler(side * 35f * fall, 0f, 20f * fall * (part.Index % 2 == 0 ? 1f : -1f));
                        part.Transform.localScale = part.Scale;
                        break;
                    default:
                        part.Transform.localRotation = part.Rotation;
                        break;
                }
            }
        }

        /// <summary>Everything back where the model had it.</summary>
        public void Restore()
        {
            foreach (var part in _parts)
            {
                if (part.Transform == null)
                {
                    continue;
                }

                part.Transform.localPosition = part.Position;
                part.Transform.localRotation = part.Rotation;
                part.Transform.localScale = part.Scale;
            }
        }
    }
}
