using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// Placeholder for the Mark on the main character (S-5): a small violet glow at the hand once the Mark reaches
    /// the Spreading stage, unless it's hidden. Real art replaces this later.
    /// HH-11: on a figure with a humanoid skeleton (a generated body) the glow sits on the right hand and moves with
    /// it. The Mark is story, not appearance: the character generator and the mirror never offer to take it away.
    /// </summary>
    public sealed class MarkIndicator : MonoBehaviour
    {
        /// <summary>The stage index (Spreading) from which the mark shows.</summary>
        public const int VisibleFromStage = 1;

        private static readonly Color Violet = new Color(0.55f, 0.3f, 0.75f);

        private const float GlowSize = 0.16f;
        private const float HandGlowSize = 0.08f;

        private GameObject _glow;
        private Animator _animator;

        public bool Showing => _glow != null && _glow.activeSelf;

        private void Update()
        {
            var standing = GameSession.PartyForScene()?.Standing;
            var show = standing != null && !standing.IsMarkHidden && standing.GetMarkStage() >= VisibleFromStage;
            if (show && _glow == null)
            {
                _glow = CreateGlow();
            }

            if (_glow != null && _glow.activeSelf != show)
            {
                _glow.SetActive(show);
            }

            if (_glow != null && show)
            {
                FollowHand();
            }
        }

        /// <summary>Puts the glow on the figure's right hand once the figure has one (it is rebuilt when the body changes).</summary>
        private void FollowHand()
        {
            if (_animator == null || !_animator.isActiveAndEnabled)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            var hand = _animator != null && _animator.isHuman ? _animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            var parent = hand != null ? hand : transform;
            if (_glow.transform.parent == parent)
            {
                return;
            }

            _glow.transform.SetParent(parent, false);
            if (hand != null)
            {
                _glow.transform.localPosition = Vector3.zero;
                var lossy = hand.lossyScale;
                var s = lossy.x != 0f ? HandGlowSize / lossy.x : HandGlowSize;
                _glow.transform.localScale = Vector3.one * s;
            }
            else
            {
                _glow.transform.localPosition = new Vector3(0.42f, 0.95f, 0f);
                _glow.transform.localScale = Vector3.one * GlowSize;
            }
        }

        private GameObject CreateGlow()
        {
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glow.name = "Mark (placeholder)";
            Destroy(glow.GetComponent<Collider>());
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0.42f, 0.95f, 0f);
            glow.transform.localScale = Vector3.one * GlowSize;
            var material = glow.GetComponent<Renderer>().material;
            material.SetColor("_BaseColor", Violet);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Violet * 1.5f);
            return glow;
        }
    }
}
