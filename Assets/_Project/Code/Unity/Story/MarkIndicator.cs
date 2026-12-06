using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// Placeholder for the Mark on the main character (S-5): a small violet glow at the hand once the Mark reaches
    /// the Spreading stage, unless it's hidden. Real art replaces this later.
    /// </summary>
    public sealed class MarkIndicator : MonoBehaviour
    {
        /// <summary>The stage index (Spreading) from which the mark shows.</summary>
        public const int VisibleFromStage = 1;

        private static readonly Color Violet = new Color(0.55f, 0.3f, 0.75f);

        private GameObject _glow;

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
        }

        private GameObject CreateGlow()
        {
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glow.name = "Mark (placeholder)";
            Destroy(glow.GetComponent<Collider>());
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0.42f, 0.95f, 0f);
            glow.transform.localScale = Vector3.one * 0.16f;
            var material = glow.GetComponent<Renderer>().material;
            material.SetColor("_BaseColor", Violet);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Violet * 1.5f);
            return glow;
        }
    }
}
