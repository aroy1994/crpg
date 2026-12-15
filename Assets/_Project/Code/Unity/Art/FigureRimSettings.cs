using UnityEngine;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// CC-1 (Batch 11): the readable-figures aid of the new look. Batch 9 found figures hard to pick out without
    /// the ink outline, most of all at night; instead of an outline, the character shader (Crpg/Art/FigureLit)
    /// adds a soft rim of light on a figure's edges. This asset holds its one global strength and shape, so the
    /// owner can tune every figure at once: Assets/_Project/Art/Resources/FigureRimSettings.asset.
    /// Changing a value in the Inspector shows at once, in and out of Play mode.
    /// </summary>
    [CreateAssetMenu(menuName = "CRPG/Art/Figure Rim Settings", fileName = ResourceName)]
    public sealed class FigureRimSettings : ScriptableObject
    {
        public const string ResourceName = "FigureRimSettings";

        public const float DefaultStrength = 0.3f;
        public const float DefaultPower = 3f;
        public const float DefaultNightFloor = 0.1f;

        [Tooltip("How bright the rim is. 0 turns it off. Gentle is 0.2 to 0.4; above 0.8 it starts to read as an outline.")]
        [Range(0f, 1.5f)] public float strength = DefaultStrength;

        [Tooltip("How thin the rim is: higher keeps it to the very edge.")]
        [Range(1f, 6f)] public float power = DefaultPower;

        [Tooltip("How much of the rim stays when the scene is dark, so a figure keeps a faint edge at night.")]
        [Range(0f, 0.5f)] public float nightFloor = DefaultNightFloor;

        [Tooltip("The rim's colour: a soft sky tone. Keep it near neutral; blue-white light belongs to the Elder Age.")]
        public Color color = new Color(0.86f, 0.84f, 0.8f, 1f);

        private static readonly int StrengthId = Shader.PropertyToID("_CrpgFigureRim");
        private static readonly int PowerId = Shader.PropertyToID("_CrpgFigureRimPower");
        private static readonly int FloorId = Shader.PropertyToID("_CrpgFigureRimFloor");
        private static readonly int ColorId = Shader.PropertyToID("_CrpgFigureRimColor");

        /// <summary>Sets the shader globals every figure material reads.</summary>
        public void Apply() => Set(strength, power, nightFloor, color);

        /// <summary>Loads the asset and applies it; with no asset the gentle defaults are used, so figures never lose the rim.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void ApplyFromResources()
        {
            var settings = Resources.Load<FigureRimSettings>(ResourceName);
            if (settings != null)
            {
                settings.Apply();
            }
            else
            {
                Set(DefaultStrength, DefaultPower, DefaultNightFloor, new Color(0.86f, 0.84f, 0.8f, 1f));
            }
        }

        private static void Set(float strength, float power, float nightFloor, Color color)
        {
            Shader.SetGlobalFloat(StrengthId, strength);
            Shader.SetGlobalFloat(PowerId, power);
            Shader.SetGlobalFloat(FloorId, nightFloor);
            Shader.SetGlobalColor(ColorId, color);
        }

        private void OnValidate() => Apply();
    }
}
