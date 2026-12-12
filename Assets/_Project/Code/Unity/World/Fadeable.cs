using System.Collections.Generic;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// T-1: marks a wall, roof, building or tall prop that may fade to see-through when it stands between the camera
    /// and the party (or the point under the cursor). Its renderers must use the <c>Crpg/World/Painted</c> shader,
    /// whose <c>_Fade</c> value <see cref="WallFader"/> sets per renderer.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Fadeable : MonoBehaviour
    {
        private static readonly List<Fadeable> _all = new List<Fadeable>();
        private static readonly int FadeId = Shader.PropertyToID("_Fade");

        private Renderer[] _renderers;
        private MaterialPropertyBlock _block;

        /// <summary>Every enabled fadeable in the loaded scenes.</summary>
        public static IReadOnlyList<Fadeable> All => _all;

        /// <summary>0 solid, 1 fully see-through (WallFader keeps it below 1 so a hint of the wall stays).</summary>
        public float Fade { get; private set; }

        /// <summary>The fade WallFader is moving towards this frame.</summary>
        public float TargetFade { get; set; }

        /// <summary>The world box of everything this fades, for the occlusion test.</summary>
        public Bounds Bounds { get; private set; }

        private void OnEnable()
        {
            _renderers = GetComponentsInChildren<Renderer>();
            RecalculateBounds();
            _all.Add(this);
        }

        private void OnDisable()
        {
            _all.Remove(this);
            Apply(0f);
        }

        /// <summary>Call after the object moves (kit pieces never do in play).</summary>
        public void RecalculateBounds()
        {
            if (_renderers == null || _renderers.Length == 0)
            {
                Bounds = new Bounds(transform.position, Vector3.zero);
                return;
            }

            var bounds = _renderers[0].bounds;
            for (var i = 1; i < _renderers.Length; i++)
            {
                bounds.Encapsulate(_renderers[i].bounds);
            }

            Bounds = bounds;
        }

        /// <summary>Moves the fade towards its target at <paramref name="step"/> per call.</summary>
        public void StepTowardsTarget(float step)
        {
            var next = Mathf.MoveTowards(Fade, TargetFade, step);
            if (!Mathf.Approximately(next, Fade))
            {
                Apply(next);
            }
        }

        private void Apply(float fade)
        {
            Fade = fade;
            _block ??= new MaterialPropertyBlock();
            foreach (var renderer in _renderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                renderer.GetPropertyBlock(_block);
                _block.SetFloat(FadeId, fade);
                renderer.SetPropertyBlock(_block);
            }
        }
    }
}
