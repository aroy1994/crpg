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

        [Tooltip("BB-4: blended dark soft dot, for shadow (void spells, the dark around the Touched horror).")]
        public Material shade;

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
            ?? entries.FirstOrDefault(e => e.damageType == CombatFxColors.Group(damageType))
            ?? (CombatFxColors.Group(damageType) == "sonic" ? entries.FirstOrDefault(e => e.damageType == "sound") : null); // a library built before BB-4
    }

    /// <summary>U-5: the color each damage type shows in (bolts, bursts, impacts).</summary>
    public static class CombatFxColors
    {
        /// <summary>
        /// Slashing, piercing and bludgeoning share one look ("physical"); everything else is its own. BB-4: the names
        /// come from <see cref="Crpg.Game.Combat.SpellEffectPlanner"/>, so "sound" and "sonic" are one element.
        /// </summary>
        public static string Group(string damageType) => Crpg.Game.Combat.SpellEffectPlanner.Element(damageType);

        /// <summary>BB-4: an element's color as the planner gives it.</summary>
        public static Color Of(Crpg.Game.Combat.ElementLook look) => new Color(look.R, look.G, look.B);

        public static Color For(string damageType, bool healing = false)
        {
            if (healing)
            {
                return new Color(1f, 0.86f, 0.5f);
            }

            // BB-4: one table for every element's look (W17: no spell is violet; that's the Touched and the Mark).
            return Of(Crpg.Game.Combat.SpellEffectPlanner.LookFor(damageType));
        }
    }
}
