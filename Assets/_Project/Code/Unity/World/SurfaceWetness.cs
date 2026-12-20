using Crpg.Game.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Crpg.Unity.World
{
    /// <summary>
    /// QB-2: shares the weather's wetness with every world material (the global <c>_CrpgWetness</c> the ground, the
    /// painted world and the decals read through CrpgWetness.hlsl). <see cref="WeatherDirector"/> publishes it each frame;
    /// a new scene starts dry, so a scene without weather (the mine) never keeps the last scene's rain.
    /// </summary>
    public static class SurfaceWetness
    {
        private static readonly int WetnessId = Shader.PropertyToID("_CrpgWetness");

        /// <summary>The wetness the materials show now.</summary>
        public static float Current { get; private set; }

        public static void Publish(float weatherWetness, bool indoors)
        {
            Current = WetSurfaces.Shown(weatherWetness, indoors);
            Shader.SetGlobalFloat(WetnessId, Current);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StartDry()
        {
            Publish(0f, false);
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Publish(0f, false);
    }
}
