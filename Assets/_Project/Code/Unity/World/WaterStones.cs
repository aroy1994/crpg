using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// QB-2: the stones standing in a stretch of water, for its shader (Crpg/Water draws a ring of foam round each and a
    /// tail of it downstream). Set by the scene builder; handed to the renderer when it wakes (material arrays aren't
    /// saved with a material, so they live here).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Renderer))]
    public sealed class WaterStones : MonoBehaviour
    {
        /// <summary>The shader takes this many at most.</summary>
        public const int Most = 16;

        private static readonly int StonesId = Shader.PropertyToID("_Stones");
        private static readonly int CountId = Shader.PropertyToID("_StoneCount");

        [SerializeField, Tooltip("x, z: where; z: the foam's radius (m); w: how strong (0..1).")]
        private Vector4[] stones = new Vector4[0];

        public Vector4[] Stones
        {
            get => stones;
            set
            {
                stones = value ?? new Vector4[0];
                Apply();
            }
        }

        private void OnEnable() => Apply();

        private void OnValidate() => Apply();

        private void Apply()
        {
            var renderer = GetComponent<Renderer>();
            if (renderer == null)
            {
                return;
            }

            var padded = new Vector4[Most];
            var count = Mathf.Min(Most, stones.Length);
            for (var i = 0; i < count; i++)
            {
                padded[i] = stones[i];
            }

            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetVectorArray(StonesId, padded);
            block.SetFloat(CountId, count);
            renderer.SetPropertyBlock(block);
        }
    }
}
