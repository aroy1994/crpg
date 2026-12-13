using UnityEngine;

namespace Crpg.Unity.Session
{
    /// <summary>
    /// P-4 fix 21: marks something only developers see (a floating build label such as "A rat in the dark" or "Daylight
    /// above"). Its renderers stay off when the developer switch is off.
    /// </summary>
    public sealed class DevOnly : MonoBehaviour
    {
        /// <summary>Is this showing (a release build hides it)?</summary>
        public bool Showing { get; private set; } = true;

        private void Awake() => Apply();

        private void OnEnable() => Apply();

        private void Apply()
        {
            Showing = DeveloperMode.IsOn;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                renderer.enabled = Showing;
            }
        }
    }
}
