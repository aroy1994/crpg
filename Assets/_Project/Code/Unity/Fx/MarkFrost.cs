using Crpg.Unity.Session;
using Crpg.Unity.Story;
using UnityEngine;

namespace Crpg.Unity.Fx
{
    /// <summary>
    /// QB-6: the Mark's frost. While the Mark shows on the hand (<see cref="MarkIndicator"/>), a few faint violet-grey
    /// flakes form at it and sink away, more as the Mark spreads; the Mark flares (a short breath of frost) when its
    /// bearer casts or is struck (<see cref="Flare"/>). Quiet on purpose: the Mark is felt more than seen (Art Direction).
    /// </summary>
    [RequireComponent(typeof(MarkIndicator))]
    public sealed class MarkFrost : MonoBehaviour
    {
        /// <summary>The Mark's frost: violet-grey, paler and greyer than the Touched's violet.</summary>
        public static readonly Color MarkGrey = new Color(0.66f, 0.6f, 0.76f);

        private const string GlowName = "Mark (placeholder)";

        private MarkIndicator _mark;
        private Transform _glow;
        private float _next;

        private void Awake() => _mark = GetComponent<MarkIndicator>();

        private void Update()
        {
            if (Time.time < _next || _mark == null || !_mark.Showing)
            {
                return;
            }

            var stage = GameSession.PartyForScene()?.Standing?.GetMarkStage() ?? 1;
            _next = Time.time + Mathf.Lerp(1.4f, 0.5f, Mathf.Clamp01((stage - 1) / 3f));
            var hand = Hand();
            if (hand == null)
            {
                return;
            }

            FxEmitters.Emit(FxRecipe.Flake, hand.position + (Random.insideUnitSphere * 0.05f), new Vector3(0f, -0.05f, 0f) + (Random.insideUnitSphere * 0.04f), Random.Range(0.025f, 0.04f), Random.Range(1.2f, 1.8f), MarkGrey * new Color(1f, 1f, 1f, 0.5f));
        }

        /// <summary>A short breath of frost off the hand (casting, or a blow taken).</summary>
        public void Flare()
        {
            var hand = Hand();
            if (hand == null || !_mark.Showing || !FxEmitters.TryBurst(1.5f))
            {
                return;
            }

            FxEmitters.Spray(FxRecipe.Flake, hand.position, Vector3.up, 70f, 10, 0.5f, 0.045f, 1.4f, MarkGrey * new Color(1f, 1f, 1f, 0.7f));
        }

        private Transform Hand()
        {
            if (_glow == null)
            {
                foreach (var child in GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == GlowName)
                    {
                        _glow = child;
                        break;
                    }
                }
            }

            return _glow;
        }
    }
}
