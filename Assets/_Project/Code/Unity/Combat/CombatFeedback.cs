using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Animation;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Spells;
using Crpg.Unity.Movement;
using UnityEngine;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// U-5: makes combat feel physical without new animations. It plays what the rules report (<see cref="CombatFx"/>):
    /// a hit flashes the target and pushes it back a little, a miss whiffs past, a shield throws sparks, a critical hit
    /// shakes the camera, and spells fly as bolts or bloom as areas in their damage type's color. Hovl effects from the
    /// library are used where the pack is in the project; plain particles stand in for anything missing.
    /// </summary>
    [RequireComponent(typeof(CombatController))]
    public sealed class CombatFeedback : MonoBehaviour
    {
        /// <summary>Meters a normal hit pushes its target back (a critical hit pushes twice as far).</summary>
        public const float HitNudge = 0.14f;

        /// <summary>Meters per second a spell bolt flies.</summary>
        public const float BoltSpeed = 16f;

        /// <summary>How long a hit flash lasts, in seconds.</summary>
        public const float FlashSeconds = 0.18f;

        /// <summary>BB-4: a body standing lower than this (meters to its middle) is a small creature: effects aim at its middle.</summary>
        public const float SmallBodyHeight = 0.6f;

        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int ColorId = Shader.PropertyToID("_FlashColor");

        private readonly List<FlashState> _flashes = new List<FlashState>();
        private CombatController _controller;
        private CombatFxLibrary _library;
        private Material _glow;
        private Material _trail;
        private Material _flash;
        private Material _shade;
        private float _boltArrives;

        /// <summary>Every beat played so far (tests check combat showed what happened).</summary>
        public List<CombatFxKind> Played { get; } = new List<CombatFxKind>();

        /// <summary>How many effect objects (bolts, bursts, impacts, lights) are alive right now.</summary>
        public int LiveEffects => transform.Cast<Transform>().Count(t => t.name.StartsWith("Fx "));

        private void Awake()
        {
            _controller = GetComponent<CombatController>();
            _library = CombatFxLibrary.Load();
            _glow = _library != null && _library.glow != null ? _library.glow : MakeMaterial("Crpg/Effects/SoftGlow");
            _flash = _library != null && _library.flash != null ? _library.flash : MakeMaterial("Crpg/Effects/HitFlash");
            if (_glow != null)
            {
                _trail = new Material(_glow);
                _trail.SetFloat("_Trail", 1f);
            }

            _shade = CreatureAuras.Shade; // BB-4: shadow for void; null where the shader isn't in the build (void then shows pale)
        }

        private void OnEnable()
        {
            if (_controller != null)
            {
                _controller.FxShown += Play;
            }

            CreatureMotion.MomentPlayed += OnMoment;
        }

        private void OnDisable()
        {
            if (_controller != null)
            {
                _controller.FxShown -= Play;
            }

            CreatureMotion.MomentPlayed -= OnMoment;

            foreach (var flash in _flashes)
            {
                flash.Restore();
            }

            _flashes.Clear();
        }

        public void Play(CombatFx fx)
        {
            if (fx == null)
            {
                return;
            }

            Played.Add(fx.Kind);
            Sound(fx);
            switch (fx.Kind)
            {
                case CombatFxKind.Strike:
                    Strike(fx);
                    break;
                case CombatFxKind.ShieldBlock:
                    ShieldBlock(fx);
                    break;
                case CombatFxKind.SpellCast:
                    SpellCast(fx);
                    break;
                case CombatFxKind.SpellHit:
                    var wait = _boltArrives - Time.time;
                    if (wait > 0.01f)
                    {
                        StartCoroutine(After(wait, () => SpellHit(fx)));
                    }
                    else
                    {
                        SpellHit(fx);
                    }

                    break;
            }
        }

        private void Update()
        {
            for (var i = _flashes.Count - 1; i >= 0; i--)
            {
                if (!_flashes[i].Step(Time.deltaTime))
                {
                    _flashes.RemoveAt(i);
                }
            }
        }

        // ---- Strikes ----

        /// <summary>U-6: each beat's sound, at the creature it happens to. Empty cues are silent.</summary>
        private void Sound(CombatFx fx)
        {
            var at = _controller.ViewOf(fx.Target)?.transform.position ?? _controller.ViewOf(fx.Source)?.transform.position;
            switch (fx.Kind)
            {
                case CombatFxKind.Strike:
                    if (fx.Ranged)
                    {
                        Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.BowShot, _controller.ViewOf(fx.Source)?.transform.position);
                    }

                    Crpg.Unity.Audio.AudioDirector.Play(!fx.IsHit ? Crpg.Game.Audio.AudioIds.WeaponMiss : fx.IsCritical ? Crpg.Game.Audio.AudioIds.WeaponCriticalHit : Crpg.Game.Audio.AudioIds.WeaponHit, at);
                    if (fx.IsHit)
                    {
                        HitVoice(fx);
                    }

                    break;
                case CombatFxKind.ShieldBlock:
                    Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.ShieldBlock, at);
                    break;
                case CombatFxKind.SpellCast:
                    Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.SpellCast, _controller.ViewOf(fx.Source)?.transform.position);
                    break;
                case CombatFxKind.SpellHit:
                    Crpg.Unity.Audio.AudioDirector.Play(fx.Healing ? Crpg.Game.Audio.AudioIds.Heal : Crpg.Game.Audio.AudioIds.SpellImpact(fx.DamageType), at);
                    break;
            }
        }

        /// <summary>BB-3: whoever was hit makes their own sound (a squeal, a hiss, a grunt), if their data names one.</summary>
        private void HitVoice(CombatFx fx)
        {
            var view = _controller.ViewOf(fx.Target);
            if (view == null)
            {
                return;
            }

            var cue = Crpg.Game.Audio.CreatureSounds.WhenHit(Crpg.Unity.Content.ContentSource.Registry, view.ContentId, view.Side == CombatSide.Party);
            Crpg.Unity.Audio.AudioDirector.Play(cue, view.transform.position, 0.8f);
        }

        private void Strike(CombatFx fx)
        {
            var target = _controller.ViewOf(fx.Target);
            var source = _controller.ViewOf(fx.Source);
            if (target == null)
            {
                return;
            }

            var away = Away(source, target);
            var delay = 0f;
            if (fx.Ranged && source != null)
            {
                // An arrow or bolt: a fast pale streak, and the hit lands when it arrives.
                delay = Bolt(Chest(source), Chest(target), new Color(0.95f, 0.9f, 0.8f), 0.05f, BoltSpeed * 1.6f, false);
            }

            StartCoroutine(After(delay, () =>
            {
                if (fx.IsHit)
                {
                    var heavy = fx.IsCritical;
                    Flash(target, heavy ? 1.7f : 1f, Color.white);
                    target.Nudge(away * HitNudge * (heavy ? 2f : 1f));
                    Impact(Chest(target) - (away * 0.25f), fx.DamageType, false, heavy ? 1f : 0.6f);
                    if (heavy)
                    {
                        Shake(1f);
                    }
                }
                else
                {
                    Whiff(target, away);
                }
            }));
        }

        private void ShieldBlock(CombatFx fx)
        {
            var target = _controller.ViewOf(fx.Target);
            if (target == null)
            {
                return;
            }

            var away = Away(_controller.ViewOf(fx.Source), target);
            var at = Chest(target) - (away * 0.4f);
            var spark = _library != null ? _library.shieldSpark : null;
            if (!Spawn(spark, at, 0.5f))
            {
                Burst(at, new Color(1f, 0.8f, 0.45f), 26, 4.5f, 0.09f, 0.35f, -away, 55f, 1.2f);
            }

            FlashLight(at, new Color(1f, 0.8f, 0.5f), 2.5f, 0.15f);
            target.Nudge(away * HitNudge * 0.5f);
        }

        /// <summary>A miss: a pale arc sweeps past the target, who sways aside.</summary>
        private void Whiff(CombatantView target, Vector3 away)
        {
            var side = Vector3.Cross(Vector3.up, away).normalized;
            var start = Chest(target) - (away * 0.6f) + (side * 0.7f) + (Vector3.up * 0.25f);
            var end = Chest(target) - (away * 0.3f) - (side * 0.8f) - (Vector3.up * 0.15f);
            Bolt(start, end, new Color(0.7f, 0.72f, 0.78f) * 0.7f, 0.0f, 9f, false);
            target.Nudge(side * 0.12f);
        }

        // ---- Deaths ----

        /// <summary>How many death puffs have played (tests).</summary>
        public int DeathsShown { get; private set; }

        /// <summary>
        /// BB-4: what a code-driven creature leaves in the air as it goes: ward-light rising from a ghost that fades,
        /// violet frost falling from one of the Touched, sparks from a construct coming apart, a little dust from
        /// anything else. No wounds, nothing torn (Teen). Humanoids fall with their own clips and need nothing here.
        /// </summary>
        private void OnMoment(CombatantView view, CreatureMoment moment)
        {
            if (moment != CreatureMoment.Death || view == null || view.Combatant == null || _controller.ViewOf(view.Combatant) != view)
            {
                return;
            }

            var profile = view.GetComponent<CreatureMotion>()?.Profile;
            if (profile == null)
            {
                return;
            }

            DeathsShown++;
            var at = Chest(view);
            var touched = view.Combatant.StatBlock != null && view.Combatant.StatBlock.Traits.Contains(CreatureMotionPlanner.TouchedTrait);
            if (touched)
            {
                Burst(at, CreatureAuras.TouchedViolet, 26, 1.1f, 0.1f, 1f, Vector3.up, 70f, 0.25f, 0.3f);
            }
            else if (profile.Gait == CreatureGait.Drift)
            {
                Burst(at, CreatureAuras.WardLight, 30, 0.9f, 0.1f, 1.3f, Vector3.up, 30f, -0.15f, 0.35f);
                FlashLight(at, CreatureAuras.WardLight, 2f, 0.6f);
            }
            else if (profile.Gait == CreatureGait.Rigid)
            {
                Burst(at, new Color(1f, 0.85f, 0.6f), 22, 3.5f, 0.08f, 0.4f, null, 180f, 1.5f);
            }
            else if (profile.Gait != CreatureGait.Ooze)
            {
                Burst(view.transform.position + (Vector3.up * 0.15f), new Color(0.3f, 0.27f, 0.23f), 14, 0.9f, 0.3f, 0.6f, Vector3.up, 80f, 0f, 0.3f);
            }
        }

        // ---- Spells ----

        /// <summary>BB-4: the last spell effect chosen (tests check a spell showed the shape and element its data calls for).</summary>
        public SpellEffectPlan LastPlan { get; private set; }

        private void SpellCast(CombatFx fx)
        {
            var caster = _controller.ViewOf(fx.Source);
            var target = _controller.ViewOf(fx.Target);
            // BB-4: the shape and the element come from the spell's data (area, damage type, attack roll), not its ID.
            var plan = SpellEffectPlanner.Plan(fx);
            LastPlan = plan;
            var color = fx.Healing ? CombatFxColors.For(null, true) : CombatFxColors.Of(plan.Look);
            if (caster != null)
            {
                // The gathering light in the caster's hands.
                Dress(Burst(Chest(caster) + (Vector3.up * 0.2f), color, 18, 1.2f, 0.12f, 0.45f, null, 180f, -0.3f), plan.Look, false);
                FlashLight(Chest(caster), color, 2f, 0.3f);
            }

            if (fx.Area != null)
            {
                _boltArrives = Time.time + Area(fx, plan, color);
                return;
            }

            if (caster == null || target == null || target == caster)
            {
                return;
            }

            _boltArrives = Time.time + (plan.Shape == SpellEffectShape.Ray
                ? Ray(Chest(caster), Chest(target), plan, color, _controller.Feet.ToUnits(plan.WidthFeet))
                : SpellBolt(Chest(caster), Chest(target), plan, color));
        }

        /// <summary>Plays a spell's area; returns the seconds until it reaches the creatures in it.</summary>
        private float Area(CombatFx fx, SpellEffectPlan plan, Color color)
        {
            var area = fx.Area;
            var origin = _controller.Terrain.ToWorld(area.Origin) + (Vector3.up * 0.3f);
            var aim = _controller.Terrain.ToWorld(area.Aim) + (Vector3.up * 0.3f);
            var size = _controller.Feet.ToUnits(plan.SizeFeet);
            var direction = Flat(aim - origin);
            switch (plan.Shape)
            {
                case SpellEffectShape.Cone:
                    return Cone(origin, direction, size, plan, color);
                case SpellEffectShape.Ray:
                    // A line area: a beam as wide as the rules say, from the caster's hands to its end.
                    return Ray(origin + (Vector3.up * 0.7f), origin + (Vector3.up * 0.7f) + (direction * size), plan, color, _controller.Feet.ToUnits(plan.WidthFeet));
                default:
                    if (plan.AroundCaster)
                    {
                        Circle(origin, size, plan, color, null);
                        return 0.15f;
                    }

                    var center = aim;
                    var delay = 0f;
                    var caster = _controller.ViewOf(fx.Source);
                    if (caster != null && (center - Chest(caster)).sqrMagnitude > 4f)
                    {
                        delay = SpellBolt(Chest(caster), center + (Vector3.up * 0.6f), plan, color);
                    }

                    StartCoroutine(After(delay, () => Circle(center, size, plan, color, _library?.For(plan.Look.Element)?.area)));
                    return delay + 0.1f;
            }
        }

        /// <summary>A thrown bolt in its element: the orb and its trail, shedding the element's own litter as it flies.</summary>
        private float SpellBolt(Vector3 from, Vector3 to, SpellEffectPlan plan, Color color)
        {
            var seconds = Bolt(from, to, color, 0.11f, BoltSpeed, true, plan.Look);
            if (plan.Look.Motif == EffectMotif.Arcs)
            {
                Arc(from, to, color, 0.06f, seconds + 0.1f);
            }

            return seconds;
        }

        /// <summary>
        /// A beam, there at once and gone in a breath: a straight line of light (jagged for electricity, a thread of
        /// shadow for void) with the element's particles along it. Returns the seconds until it lands.
        /// </summary>
        private float Ray(Vector3 from, Vector3 to, SpellEffectPlan plan, Color color, float width)
        {
            var along = to - from;
            var length = along.magnitude;
            if (length < 0.05f)
            {
                return 0f;
            }

            if (plan.Look.Motif == EffectMotif.Arcs)
            {
                Arc(from, to, color, Mathf.Max(0.08f, width * 0.35f), 0.3f);
                Arc(from, to, color * 0.7f, Mathf.Max(0.05f, width * 0.2f), 0.22f);
            }
            else
            {
                Beam(from, to, plan.Look.Dark ? color * 0.45f : color * 1.3f, Mathf.Max(0.07f, width), 0.3f);
            }

            var fill = Burst(from + (along * 0.5f), color, Mathf.Clamp(Mathf.RoundToInt(length * (4f + (width * 8f)) * plan.Look.Count), 8, 160), 0.6f, 0.14f, 0.45f, null, 180f, 0f);
            var shape = fill.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Mathf.Max(0.1f, width * 0.8f), 0.12f, length);
            fill.transform.rotation = Quaternion.LookRotation(along);
            Dress(fill, plan.Look, true);
            if (plan.Look.Motif == EffectMotif.Rings)
            {
                // Sound travels as beats: three pulses down the line.
                for (var i = 1; i <= 3; i++)
                {
                    var at = from + (along * (i / 3f));
                    StartCoroutine(After(i * 0.05f, () => Burst(at, color, 14, 1.6f, 0.1f, 0.3f, null, 180f, 0f)));
                }
            }

            FlashLight(from + (along * 0.5f), color, plan.Look.Dark ? 1f : 3f, 0.3f, Mathf.Max(4f, length * 0.6f));
            return 0.08f;
        }

        /// <summary>A spray from the caster's hands, filling the cone's quarter circle out to its length.</summary>
        private float Cone(Vector3 origin, Vector3 direction, float size, SpellEffectPlan plan, Color color)
        {
            var look = plan.Look;
            var mouth = origin + (direction * 0.4f);
            // Particles must cross the cone in their lifetime to show its true size: speed = length / life.
            var fast = Burst(mouth, color * (look.Dark ? 1f : 1.6f), Mathf.RoundToInt(160 * look.Count), size * 2.2f, 0.35f, 0.5f, direction, plan.HalfAngleDegrees * 0.9f, 0f);
            var slow = Burst(mouth, color, Mathf.RoundToInt(60 * look.Count), size * 1.3f, 0.7f, 0.7f, direction, plan.HalfAngleDegrees * 0.7f, 0f);
            Dress(fast, look, false);
            Dress(slow, look, false);
            switch (look.Motif)
            {
                case EffectMotif.Arcs:
                    for (var i = -1; i <= 1; i++)
                    {
                        var to = origin + (Quaternion.AngleAxis(i * plan.HalfAngleDegrees * 0.7f, Vector3.up) * direction * size) + (Vector3.up * 0.6f);
                        Arc(origin + (Vector3.up * 0.7f), to, color, 0.07f, 0.3f);
                    }

                    break;
                case EffectMotif.Rings:
                    for (var i = 1; i <= 3; i++)
                    {
                        var reach = size * i / 3f;
                        StartCoroutine(After(i * 0.07f, () => Burst(mouth, color, 40, reach * 2.5f, 0.14f, 0.4f, direction, plan.HalfAngleDegrees, 0f)));
                    }

                    break;
            }

            FlashLight(origin + (direction * size * 0.5f), color, look.Dark ? 1.5f : 5f, 0.5f, size + 3f);
            return 0.25f;
        }

        /// <summary>
        /// A burst or an emanation: a ring that spreads to the area's true edge, the element's own filling inside it,
        /// and the pack's effect for that element in the middle where there is one.
        /// </summary>
        private void Circle(Vector3 center, float radius, SpellEffectPlan plan, Color color, GameObject prefab)
        {
            var look = plan.Look;
            if (!Spawn(prefab, center, Mathf.Max(0.6f, radius / 3f)) || plan.AroundCaster)
            {
                Ring(center, radius, color);
            }
            else
            {
                // The pack's effect has its own size: this thin ring marks where the spell really ends.
                Edge(center, radius, color);
            }

            var fill = Burst(center, color * 0.8f, Mathf.Clamp(Mathf.RoundToInt(radius * 22f * look.Count), 12, 140), 1.6f, 0.2f, 0.8f, Vector3.up, 25f, 0f);
            var shape = fill.shape;
            shape.radius = radius * 0.85f;
            Dress(fill, look, false);
            switch (look.Motif)
            {
                case EffectMotif.Arcs:
                    for (var i = 0; i < 5; i++)
                    {
                        var spoke = Quaternion.AngleAxis((i * 72f) + 20f, Vector3.up) * Vector3.forward * radius;
                        Arc(center + (Vector3.up * 0.8f), center + spoke + (Vector3.up * 0.1f), color, 0.06f, 0.3f);
                    }

                    break;
                case EffectMotif.Rings:
                    StartCoroutine(After(0.12f, () => Edge(center, radius * 0.66f, color)));
                    StartCoroutine(After(0.24f, () => Edge(center, radius * 0.33f, color)));
                    break;
                case EffectMotif.Shade:
                    // Void draws in: its smoke starts at the edge and closes on the middle.
                    var velocity = fill.velocityOverLifetime;
                    velocity.enabled = true;
                    velocity.radial = -radius * 0.8f;
                    break;
            }

            FlashLight(center + Vector3.up, color, look.Dark ? 1.5f : 5f, 0.45f, radius + 3f);
        }

        /// <summary>A thin line of light on the ground at exactly <paramref name="radius"/>.</summary>
        private void Edge(Vector3 center, float radius, Color color)
        {
            var edge = Burst(center, color, Mathf.Clamp((int)(radius * 30f), 30, 200), 0.05f, 0.14f, 0.5f, null, 0f, 0f);
            var shape = edge.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = 0f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            edge.Clear();
            edge.Play();
        }

        /// <summary>
        /// BB-4: gives a plain burst its element's character (see <see cref="EffectMotif"/>): how it falls or climbs,
        /// whether it turns, and whether it's light or shadow. With <paramref name="slow"/> it also takes the element's
        /// pace and life; leave that off where the speed was set to fill an area exactly. <paramref name="largest"/>
        /// caps how much bigger than the plain recipe its particles may get.
        /// </summary>
        private void Dress(ParticleSystem system, ElementLook look, bool slow, float largest = 10f)
        {
            if (system == null || look == null)
            {
                return;
            }

            var main = system.main;
            // A spray crossing an area only leans the element's way; litter falls or climbs fully.
            main.gravityModifier = look.Gravity * (slow ? 1f : 0.3f);
            var size = Mathf.Min(look.Size, largest);
            main.startSizeMultiplier *= size;
            if (slow)
            {
                // Litter along a bolt or a beam: it hangs or drifts as the element does. Sprays that must reach an
                // area's edge keep their own speed and life, or the cone would show the wrong size.
                main.startLifetimeMultiplier *= look.Life;
                main.startSpeedMultiplier *= look.Speed;
            }

            if (look.Swirl > 0f)
            {
                var velocity = system.velocityOverLifetime;
                velocity.enabled = true;
                velocity.orbitalZ = look.Swirl * 6.2832f;
            }

            if (look.Motif == EffectMotif.Shards)
            {
                // Flecks, not puffs: drawn stretched along the way they fly.
                var renderer = system.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.03f;
                renderer.lengthScale = 1.6f;
            }

            if (size > 1.2f && !look.Dark)
            {
                // Big soft puffs (a poison haze) are thin ones: the same light spread wider, so they never wall off the fight.
                var tint = main.startColor.color;
                tint.a /= size * size;
                main.startColor = tint;
            }

            if (look.Dark && _shade != null)
            {
                system.GetComponent<ParticleSystemRenderer>().sharedMaterial = _shade;
                main.startColor = new Color(0.05f, 0.05f, 0.07f, 0.4f);
                main.startSizeMultiplier *= 1.3f;
            }

            system.Clear();
            system.Play();
        }

        /// <summary>A straight beam that thins and fades.</summary>
        private void Beam(Vector3 from, Vector3 to, Color color, float width, float seconds)
        {
            var line = Line("Fx Ray", color, width);
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            StartCoroutine(FadeLine(line, width, seconds, null));
        }

        /// <summary>A jagged line that jumps about for a moment: lightning.</summary>
        private void Arc(Vector3 from, Vector3 to, Color color, float width, float seconds)
        {
            var line = Line("Fx Arc", color * 1.5f, width);
            var points = Mathf.Clamp(Mathf.RoundToInt(Vector3.Distance(from, to) * 2.5f), 4, 24);
            line.positionCount = points + 1;
            System.Action jag = () =>
            {
                var along = to - from;
                var wander = along.magnitude * 0.06f;
                for (var i = 0; i <= points; i++)
                {
                    var t = i / (float)points;
                    var off = i == 0 || i == points ? Vector3.zero : Random.insideUnitSphere * wander;
                    line.SetPosition(i, from + (along * t) + off);
                }
            };
            jag();
            StartCoroutine(FadeLine(line, width, seconds, jag));
        }

        private LineRenderer Line(string name, Color color, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, true);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = _trail;
            line.useWorldSpace = true;
            line.widthMultiplier = width;
            line.startColor = color;
            line.endColor = color;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private static IEnumerator FadeLine(LineRenderer line, float width, float seconds, System.Action jag)
        {
            var start = Time.time;
            var color = line.startColor;
            var nextJag = 0f;
            while (line != null && Time.time - start < seconds)
            {
                var left = 1f - ((Time.time - start) / seconds);
                line.widthMultiplier = width * (0.4f + (0.6f * left));
                var faded = new Color(color.r, color.g, color.b, color.a * left);
                line.startColor = faded;
                line.endColor = faded;
                if (jag != null && Time.time >= nextJag)
                {
                    jag();
                    nextJag = Time.time + 0.05f;
                }

                yield return null;
            }

            if (line != null)
            {
                Destroy(line.gameObject);
            }
        }

        private void SpellHit(CombatFx fx)
        {
            var target = _controller.ViewOf(fx.Target);
            if (target == null)
            {
                return;
            }

            var color = CombatFxColors.For(fx.DamageType, fx.Healing);
            if (fx.Healing)
            {
                // Warm light rising around the one healed.
                Burst(target.transform.position + (Vector3.up * 0.1f), color * 1.5f, 50, 1.6f, 0.26f, 1f, Vector3.up, 15f, -0.4f, 0.5f);
                Spawn(_library?.For("vitality")?.impact, Chest(target), 0.7f);
                FlashLight(Chest(target), color, 3.5f, 0.7f);
                return;
            }

            if (fx.Amount <= 0)
            {
                // Resisted or missed: a thin puff that doesn't take hold.
                Burst(Chest(target), color * 0.5f, 10, 1.2f, 0.1f, 0.35f, null, 180f, 0f);
                return;
            }

            var away = Away(_controller.ViewOf(fx.Source), target);
            Flash(target, fx.IsHeavy ? 1.6f : 1f, color);
            target.Nudge(away * HitNudge * (fx.IsHeavy ? 1.6f : 0.8f));
            Impact(Chest(target), fx.DamageType, true, fx.IsHeavy ? 1f : 0.7f);
            if (fx.IsHeavy)
            {
                Shake(0.8f);
            }
        }

        // ---- Pieces ----

        private void Impact(Vector3 at, string damageType, bool spell, float scale)
        {
            var color = CombatFxColors.For(damageType);
            var entry = _library?.For(damageType);
            var physical = CombatFxColors.Group(damageType) == "physical";
            if (!Spawn(entry?.impact, at, scale * (physical ? 0.8f : 0.9f)))
            {
                Burst(at, color, physical ? 20 : 30, physical ? 3.5f : 2.6f, physical ? 0.1f : 0.16f, 0.35f, null, 180f, physical ? 1f : 0f);
            }

            if (physical)
            {
                // Sparks thrown off the blow as well as the pack's flash, so a hit reads even on a dark body.
                Burst(at, new Color(1f, 0.85f, 0.6f), Mathf.RoundToInt(18 * scale), 4f, 0.08f, 0.3f, null, 180f, 1.5f);
            }

            if (spell || !physical)
            {
                FlashLight(at, color, 3f * scale, 0.25f);
            }
        }

        /// <summary>A glowing orb with a trail flying from one point to another; returns its flight time.</summary>
        private float Bolt(Vector3 from, Vector3 to, Color color, float size, float speed, bool light, ElementLook look = null)
        {
            var bolt = new GameObject("Fx Bolt");
            bolt.transform.SetParent(transform, true);
            bolt.transform.position = from;
            var trail = bolt.AddComponent<TrailRenderer>();
            trail.sharedMaterial = _trail;
            trail.time = 0.18f;
            trail.widthMultiplier = Mathf.Max(0.05f, size * 2.5f);
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.startColor = color * 1.6f;
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (size > 0f)
            {
                var head = Burst(from, color * 2f, 0, 0.3f, size * 4f, 0.15f, null, 0f, 0f);
                head.transform.SetParent(bolt.transform, true);
                var emission = head.emission;
                emission.rateOverDistance = 30f;
                emission.rateOverTime = 80f;
                var main = head.main;
                main.loop = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                if (look != null)
                {
                    // BB-4: what it sheds on the way is the element's: embers that climb, drops that fall, smoke that hangs.
                    Dress(head, look, true, 1.2f); // the bolt itself stays a bolt, whatever the element's puffs are like
                }
                else
                {
                    head.Play();
                }
            }

            if (light)
            {
                var glow = new GameObject("Bolt Light").AddComponent<Light>();
                glow.transform.SetParent(bolt.transform, false);
                glow.type = LightType.Point;
                glow.color = color;
                glow.intensity = 2.5f;
                glow.range = 4f;
                glow.shadows = LightShadows.None;
            }

            var seconds = Mathf.Clamp(Vector3.Distance(from, to) / speed, 0.08f, 0.6f);
            StartCoroutine(Fly(bolt.transform, from, to, seconds));
            return seconds;
        }

        private IEnumerator Fly(Transform bolt, Vector3 from, Vector3 to, float seconds)
        {
            var start = Time.time;
            var arc = Mathf.Min(0.6f, Vector3.Distance(from, to) * 0.04f);
            while (bolt != null && Time.time - start < seconds)
            {
                var t = (Time.time - start) / seconds;
                bolt.position = Vector3.Lerp(from, to, t) + (Vector3.up * arc * 4f * t * (1f - t));
                yield return null;
            }

            if (bolt == null)
            {
                yield break;
            }

            bolt.position = to;
            foreach (var system in bolt.GetComponentsInChildren<ParticleSystem>())
            {
                system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            foreach (var lamp in bolt.GetComponentsInChildren<Light>())
            {
                lamp.enabled = false;
            }

            Destroy(bolt.gameObject, 0.5f);
        }

        /// <summary>A ring of light spreading over the ground to the area's edge, with sparks thrown up inside it.</summary>
        private void Ring(Vector3 center, float radius, Color color)
        {
            var ring = Burst(center, color, Mathf.Clamp((int)(radius * 40f), 40, 260), radius * 2.2f, 0.28f, 0.45f, null, 0f, 0f);
            var shape = ring.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.2f;
            shape.radiusThickness = 0f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            ring.Clear();
            ring.Play();
            var inner = Burst(center, color * 0.8f, Mathf.Clamp((int)(radius * 20f), 20, 120), 2.2f, 0.18f, 0.8f, Vector3.up, 25f, -0.2f);
            var innerShape = inner.shape;
            innerShape.radius = radius * 0.8f;
        }

        private ParticleSystem Burst(Vector3 at, Color color, int count, float speed, float size, float life, Vector3? direction, float angle, float gravity, float radius = 0.1f)
        {
            var go = new GameObject("Fx Burst");
            go.transform.SetParent(transform, true);
            go.transform.position = at;
            go.transform.rotation = direction.HasValue && direction.Value.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(direction.Value) : Quaternion.identity;
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.25f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(64, count * 2);

            var emission = system.emission;
            emission.rateOverTime = 0f;
            if (count > 0)
            {
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            }

            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = direction.HasValue ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
            shape.angle = Mathf.Clamp(angle, 0f, 90f);
            shape.radius = radius;

            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var shrink = system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _glow;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            system.Play();
            Destroy(go, life + 1.5f);
            return system;
        }

        /// <summary>Plays a library effect (a Hovl prefab); false when there isn't one, so the caller draws its own.</summary>
        private bool Spawn(GameObject prefab, Vector3 at, float scale)
        {
            if (prefab == null)
            {
                return false;
            }

            var effect = Instantiate(prefab, at, Quaternion.identity, transform);
            effect.name = "Fx " + prefab.name;
            effect.transform.localScale = Vector3.one * scale;
            effect.SetActive(true);
            foreach (var system in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                system.Play(false);
            }

            Destroy(effect, 3f);
            return true;
        }

        private void FlashLight(Vector3 at, Color color, float intensity, float seconds, float range = 5f)
        {
            var lamp = new GameObject("Fx Light").AddComponent<Light>();
            lamp.transform.SetParent(transform, true);
            lamp.transform.position = at;
            lamp.type = LightType.Point;
            lamp.color = color;
            lamp.range = range;
            lamp.intensity = intensity;
            lamp.shadows = LightShadows.None;
            StartCoroutine(FadeLight(lamp, intensity, seconds));
        }

        private static IEnumerator FadeLight(Light lamp, float intensity, float seconds)
        {
            var start = Time.time;
            while (lamp != null && Time.time - start < seconds)
            {
                lamp.intensity = intensity * (1f - ((Time.time - start) / seconds));
                yield return null;
            }

            if (lamp != null)
            {
                Destroy(lamp.gameObject);
            }
        }

        private void Flash(CombatantView view, float strength, Color color)
        {
            if (_flash == null)
            {
                return;
            }

            _flashes.RemoveAll(f => f.View == view && f.Restore());
            var renderers = view.GetComponentsInChildren<Renderer>()
                .Where(r => r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer) && !r.name.Contains("Ring") && !r.name.Contains("Base"))
                .ToList();
            _flashes.Add(new FlashState(view, renderers, _flash, Color.Lerp(Color.white, color, 0.35f), strength));
        }

        private void Shake(float strength)
        {
            var rig = FindAnyObjectByType<IsometricCameraRig>();
            if (rig != null)
            {
                rig.Shake(strength);
            }
        }

        private static IEnumerator After(float seconds, System.Action action)
        {
            if (seconds > 0f)
            {
                yield return new WaitForSeconds(seconds);
            }

            action();
        }

        /// <summary>
        /// Where blows land and spells leave: chest height on a person, and (BB-4) no higher than a small creature's own
        /// back, so a rat is hit on the rat and not in the air above it.
        /// </summary>
        private static Vector3 Chest(CombatantView view)
        {
            var height = 1.1f * Mathf.Max(0.5f, view.transform.lossyScale.y);
            if (view.Body != null && view.StandingBodyHeight < SmallBodyHeight)
            {
                height = Mathf.Max(0.25f, view.StandingBodyHeight);
            }

            return view.transform.position + (Vector3.up * height);
        }

        private static Vector3 Away(CombatantView source, CombatantView target)
        {
            var away = source != null ? Flat(target.transform.position - source.transform.position) : Vector3.zero;
            return away.sqrMagnitude > 0.0001f ? away : -target.transform.forward;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.zero;
        }

        private static Material MakeMaterial(string shaderName)
        {
            var shader = Shader.Find(shaderName);
            return shader != null ? new Material(shader) : null;
        }

        /// <summary>A flash laid over a creature's renderers, fading out, then taken off again.</summary>
        private sealed class FlashState
        {
            private readonly List<(Renderer Renderer, Material[] Materials)> _originals = new List<(Renderer, Material[])>();
            private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
            private readonly Color _color;
            private readonly float _strength;
            private float _age;
            private bool _restored;

            public FlashState(CombatantView view, IEnumerable<Renderer> renderers, Material flash, Color color, float strength)
            {
                View = view;
                _color = color;
                _strength = strength;
                foreach (var renderer in renderers)
                {
                    var materials = renderer.sharedMaterials;
                    _originals.Add((renderer, materials));
                    renderer.sharedMaterials = materials.Concat(new[] { flash }).ToArray();
                }

                Apply(1f);
            }

            public CombatantView View { get; }

            /// <summary>Advances the fade; false once the flash is over and taken off.</summary>
            public bool Step(float deltaTime)
            {
                _age += deltaTime;
                if (_age >= FlashSeconds)
                {
                    Restore();
                    return false;
                }

                var left = 1f - (_age / FlashSeconds);
                Apply(left * left);
                return true;
            }

            public bool Restore()
            {
                if (_restored)
                {
                    return true;
                }

                _restored = true;
                foreach (var (renderer, materials) in _originals)
                {
                    if (renderer != null)
                    {
                        renderer.sharedMaterials = materials;
                    }
                }

                return true;
            }

            private void Apply(float amount)
            {
                foreach (var (renderer, _) in _originals)
                {
                    if (renderer == null)
                    {
                        continue;
                    }

                    renderer.GetPropertyBlock(_block);
                    _block.SetFloat(IntensityId, amount * _strength);
                    _block.SetColor(ColorId, _color);
                    renderer.SetPropertyBlock(_block);
                }
            }
        }
    }
}
