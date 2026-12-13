using System;
using System.Linq;
using UnityEngine;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// U-5: the effects combat plays, built by the editor (CRPG > Art > Build Combat Effects) into a Resources folder so
    /// the game can find it. Impacts and areas come from the imported Hovl effects (URP copies) where the pack is in the
    /// project; anything missing falls back to plain particles in <see cref="CombatFeedback"/>.
    /// </summary>
    public sealed class CombatFxLibrary : ScriptableObject
    {
        public const string ResourceName = "CombatFxLibrary";

        [Serializable]
        public sealed class Entry
        {
            [Tooltip("A damage type (fire, cold, void, vitality, mental, force, electricity, sound, acid, poison, physical).")]
            public string damageType;

            public GameObject impact;

            public GameObject area;
        }

        public Entry[] entries = new Entry[0];

        [Tooltip("Sparks when a shield stops a blow.")]
        public GameObject shieldSpark;

        [Tooltip("Additive soft-dot material for particles, bolts and rings (tinted per damage type).")]
        public Material glow;

        [Tooltip("Laid over a figure for a moment when it's hit.")]
        public Material flash;

        [Tooltip("P-2: the soft outline a figure shows where a prop hides it.")]
        public Material behind;

        private static CombatFxLibrary _loaded;
        private static bool _tried;

        public static CombatFxLibrary Load()
        {
            if (!_tried)
            {
                _tried = true;
                _loaded = Resources.Load<CombatFxLibrary>(ResourceName);
            }

            return _loaded;
        }

        public Entry For(string damageType) => entries.FirstOrDefault(e => e.damageType == damageType)
            ?? entries.FirstOrDefault(e => e.damageType == CombatFxColors.Group(damageType));
    }

    /// <summary>U-5: the color each damage type shows in (bolts, bursts, impacts).</summary>
    public static class CombatFxColors
    {
        /// <summary>Slashing, piercing and bludgeoning share one look ("physical"); everything else is its own.</summary>
        public static string Group(string damageType) =>
            damageType == "slashing" || damageType == "piercing" || damageType == "bludgeoning" || string.IsNullOrEmpty(damageType) ? "physical" : damageType;

        public static Color For(string damageType, bool healing = false)
        {
            if (healing)
            {
                return new Color(1f, 0.86f, 0.5f);
            }

            switch (Group(damageType))
            {
                case "fire": return new Color(1f, 0.48f, 0.15f);
                case "cold": return new Color(0.6f, 0.85f, 1f);
                case "void": return new Color(0.42f, 0.2f, 0.62f);
                case "vitality": return new Color(1f, 0.9f, 0.55f);
                case "mental": return new Color(0.95f, 0.45f, 0.85f);
                case "force": return new Color(0.7f, 0.75f, 1f);
                case "electricity": return new Color(0.55f, 0.85f, 1f);
                case "sound": return new Color(1f, 0.95f, 0.75f);
                case "acid": return new Color(0.55f, 0.95f, 0.3f);
                case "poison": return new Color(0.6f, 0.8f, 0.25f);
                case "spirit": return new Color(0.5f, 0.95f, 0.9f);
                case "bleed": return new Color(0.75f, 0.12f, 0.12f);
                default: return new Color(0.95f, 0.92f, 0.85f);
            }
        }
    }
}
