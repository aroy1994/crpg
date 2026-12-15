using UnityEngine;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// BB-4: marks a model as the Touched horror's kind of thing: a knot of frost, shadow and stolen ward-light hangs
    /// around it (<see cref="CreatureAuras.Knot"/>). The scene builder puts this on the model; the effect itself is
    /// made in code when the creature first appears, and stops when it dies.
    /// </summary>
    public sealed class TouchedKnot : MonoBehaviour
    {
        [SerializeField, Tooltip("Meters from the middle of the body to the edge of the frost.")]
        private float radius = 1.3f;

        private GameObject _built;

        public float Radius
        {
            get => radius;
            set => radius = Mathf.Max(0.2f, value);
        }

        /// <summary>The knot's effects, made once under <paramref name="creature"/> (its root, which doesn't tip or squash).</summary>
        public GameObject Build(Transform creature)
        {
            if (_built == null)
            {
                _built = CreatureAuras.Knot(creature, radius);
            }

            return _built;
        }
    }
}
