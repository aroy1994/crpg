using UnityEngine;

namespace Crpg.Uma
{
    /// <summary>Marks a generated body's holder with the look it shows (tests and the debug tools read it).</summary>
    public sealed class UmaBodyMark : MonoBehaviour
    {
        public string Look { get; set; }
    }
}
