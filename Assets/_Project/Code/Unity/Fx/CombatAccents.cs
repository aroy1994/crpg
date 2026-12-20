using System.Collections;
using Crpg.Game.Animation;
using Crpg.Game.Combat;
using Crpg.Game.Fx;
using Crpg.Unity.Combat;
using UnityEngine;

namespace Crpg.Unity.Fx
{
    /// <summary>
    /// QB-6: what combat adds on top of <see cref="CombatFeedback"/> (which draws the element's bolts and impacts):
    /// dust kicked up at the feet of whoever is hit (no blood: Teen), each tradition's casting flourish at the caster's
    /// feet (divine gold halo, arcane facets, primal growth and earth, occult wisps), the Touched's violet frost where
    /// they strike or are struck, and the Mark flaring on its bearer. Everything goes through the pooled emitters, so
    /// it creates no objects and stays within the budget.
    /// </summary>
    [RequireComponent(typeof(CombatController))]
    public sealed class CombatAccents : MonoBehaviour
    {
        private static readonly Color DustColor = new Color(0.52f, 0.46f, 0.38f);
        private static readonly Color TouchedFrost = new Color(0.48f, 0.31f, 0.69f) * 1.3f;

        private CombatController _controller;

        /// <summary>For tests: the last tradition flourish drawn (null for none) and how many dust bursts have played.</summary>
        public TraditionLook LastFlourish { get; private set; }

        public int DustBursts { get; private set; }

        private void Awake() => _controller = GetComponent<CombatController>();

        private void OnEnable()
        {
            if (_controller != null)
            {
                _controller.FxShown += Play;
            }
        }

        private void OnDisable()
        {
            if (_controller != null)
            {
                _controller.FxShown -= Play;
            }
        }

        public void Play(CombatFx fx)
        {
            if (fx == null || _controller == null)
            {
                return;
            }

            switch (fx.Kind)
            {
                case CombatFxKind.Strike:
                    Strike(fx);
                    break;
                case CombatFxKind.SpellCast:
                    Cast(fx);
                    break;
                case CombatFxKind.SpellHit:
                    if (fx.Amount > 0 && !fx.Healing)
                    {
                        Struck(fx, 0.25f);
                    }

                    break;
            }
        }

        private void Strike(CombatFx fx)
        {
            if (!fx.IsHit)
            {
                return;
            }

            var source = _controller.ViewOf(fx.Source);
            var target = _controller.ViewOf(fx.Target);
            var delay = fx.Ranged && source != null && target != null
                ? Vector3.Distance(source.transform.position, target.transform.position) / (CombatFeedback.BoltSpeed * 1.6f)
                : 0f;
            Struck(fx, delay);
        }

        /// <summary>A blow landed on the target: dust at its feet, violet frost if either side is Touched, the Mark's flare.</summary>
        private void Struck(CombatFx fx, float delay)
        {
            var target = _controller.ViewOf(fx.Target);
            if (target == null)
            {
                return;
            }

            StartCoroutine(After(delay, () =>
            {
                if (target == null)
                {
                    return;
                }

                var feet = target.transform.position + (Vector3.up * 0.05f);
                var dust = LifeEffects.HitDust(true, fx.IsHeavy || fx.IsCritical, fx.Target == null || !fx.Target.IsIncorporeal);
                if (dust > 0 && FxEmitters.TryBurst(1.4f))
                {
                    DustBursts++;
                    FxEmitters.Ring(FxRecipe.Dust, feet, dust, 0.25f, 0.9f, 0.35f, 0.32f, 1.2f, DustColor * new Color(1f, 1f, 1f, 0.45f));
                }

                if ((IsTouched(fx.Target) || IsTouched(fx.Source)) && FxEmitters.TryBurst(1.6f))
                {
                    FxEmitters.Spray(FxRecipe.Flake, Chest(target), Vector3.up, 80f, 12, 0.9f, 0.06f, 1.4f, TouchedFrost);
                    FxEmitters.Ring(FxRecipe.Flake, feet, 10, 0.3f, 0.7f, 0.05f, 0.07f, 1.6f, TouchedFrost * new Color(1f, 1f, 1f, 0.6f));
                }

                target.GetComponentInChildren<MarkFrost>()?.Flare();
            }));
        }

        private void Cast(CombatFx fx)
        {
            var caster = _controller.ViewOf(fx.Source);
            if (caster == null)
            {
                return;
            }

            caster.GetComponentInChildren<MarkFrost>()?.Flare();
            var feet = caster.transform.position + (Vector3.up * 0.04f);
            if (IsTouched(fx.Source))
            {
                // The Touched's magic is the Elder cold, whatever it is: a ring of violet frost, no tradition.
                LastFlourish = null;
                if (FxEmitters.TryBurst(1.6f))
                {
                    FxEmitters.Ring(FxRecipe.Flake, feet, 18, 0.5f, 0.8f, 0.1f, 0.08f, 1.6f, TouchedFrost);
                }

                return;
            }

            var look = TraditionLooks.For(fx.Source?.Caster?.Tradition);
            LastFlourish = look;
            if (look == null || !FxEmitters.TryBurst(1.5f))
            {
                return;
            }

            var color = new Color(look.R, look.G, look.B);
            var n = Mathf.Max(4, Mathf.RoundToInt(20 * look.Count));
            switch (look.Motif)
            {
                case TraditionMotif.Halo:
                    // A warm ring of light on the ground and motes rising inside it, soft as dust in a sunbeam.
                    FxEmitters.Ring(FxRecipe.Mote, feet, n, 0.75f, 0.15f, 0.05f, 0.14f, 1.1f, color * 0.9f);
                    FxEmitters.Ring(FxRecipe.Mote, feet + (Vector3.up * 0.2f), n / 2, 0.35f, 0.05f, 0.9f, 0.09f, 1.3f, color);
                    break;
                case TraditionMotif.Facets:
                    Facets(feet, n, color);
                    break;
                case TraditionMotif.Growth:
                    FxEmitters.Ring(FxRecipe.Growth, feet + (Vector3.up * 0.1f), n, 0.5f, 0.25f, 1.1f, 0.09f, 1.2f, color);
                    var earth = look.Second != null ? new Color(look.Second[0], look.Second[1], look.Second[2], 0.9f) : color;
                    FxEmitters.Ring(FxRecipe.Clod, feet, n / 2, 0.45f, 0.8f, 2.2f, 0.07f, 0.9f, earth);
                    break;
                case TraditionMotif.Wisps:
                    // A few slow wisps drawn in towards the caster's hands: quiet, no flash.
                    var hands = Chest(caster);
                    for (var i = 0; i < n; i++)
                    {
                        var from = hands + (Random.onUnitSphere * 0.9f);
                        FxEmitters.Emit(FxRecipe.Wisp, from, (hands - from) * 0.8f, Random.Range(0.18f, 0.3f), Random.Range(1f, 1.4f), color * new Color(1f, 1f, 1f, 0.35f));
                    }

                    break;
            }
        }

        /// <summary>Arcane: a hexagon of hard facets laid flat around the caster, each edge a row of them, and a few flecks snapping upward.</summary>
        private static void Facets(Vector3 feet, int count, Color color)
        {
            const int sides = 6;
            const float radius = 0.8f;
            var perEdge = Mathf.Max(2, count / sides);
            var turn = Random.Range(0f, 60f);
            for (var s = 0; s < sides; s++)
            {
                var a = Quaternion.Euler(0f, turn + (s * 60f), 0f) * Vector3.forward * radius;
                var b = Quaternion.Euler(0f, turn + ((s + 1) * 60f), 0f) * Vector3.forward * radius;
                var edgeAngle = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
                for (var k = 0; k < perEdge; k++)
                {
                    var at = feet + Vector3.Lerp(a, b, (k + 0.5f) / perEdge);
                    FxEmitters.Emit(FxRecipe.Facet, at, Vector3.zero, 0.16f, 0.9f, color, edgeAngle);
                }
            }

            for (var i = 0; i < count / 3; i++)
            {
                var at = feet + (Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * radius * Random.Range(0.3f, 1f));
                FxEmitters.Emit(FxRecipe.Spark, at, Vector3.up * Random.Range(1.5f, 2.6f), 0.03f, 0.45f, color);
            }
        }

        private static bool IsTouched(Combatant combatant) =>
            combatant?.StatBlock != null && combatant.StatBlock.Traits.Contains(CreatureMotionPlanner.TouchedTrait);

        private static Vector3 Chest(Component view)
        {
            var collider = view.GetComponent<Collider>();
            return collider != null ? collider.bounds.center : view.transform.position + (Vector3.up * 1f);
        }

        private static IEnumerator After(float seconds, System.Action action)
        {
            if (seconds > 0.01f)
            {
                yield return new WaitForSeconds(seconds);
            }

            action();
        }
    }
}
