using System;
using Crpg.Data;

namespace Crpg.Game.Party
{
    /// <summary>
    /// One player character's hero points (Player Core): 0 up to a maximum (3). Spend 1 to reroll a check and keep the
    /// second result, or all of them for Heroic Recovery. Creatures don't have them. Shared with the character's
    /// combatant during a fight, like the reaction toggles, so spending in combat changes the saved amount at once.
    /// </summary>
    public sealed class HeroPoints
    {
        public const string SettingsId = "settings.hero-points";

        private int _current;

        public HeroPoints(int max = 3)
        {
            Max = Math.Max(1, max);
        }

        public int Max { get; }

        public int Current
        {
            get => _current;
            set => _current = Math.Max(0, Math.Min(Max, value));
        }

        /// <summary>The "Ask to use hero points" toggle on the character sheet: off means never offer to spend them.</summary>
        public bool Ask { get; set; } = Settings.GameplayOptions.HeroPointPromptsByDefault;

        /// <summary>Can and wants to be asked about spending one now.</summary>
        public bool CanOffer => Ask && Current > 0;

        public event Action Changed;

        public void Gain(int amount)
        {
            Current += amount;
            Changed?.Invoke();
        }

        /// <summary>Raises the pool to at least this many (after a full rest).</summary>
        public void TopUpTo(int minimum)
        {
            if (Current < minimum)
            {
                Current = minimum;
                Changed?.Invoke();
            }
        }

        /// <summary>Spends one for a reroll. False if there are none.</summary>
        public bool SpendOne()
        {
            if (Current < 1)
            {
                return false;
            }

            Current--;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Spends them all (Heroic Recovery). Returns how many were spent; at least 1 is needed.</summary>
        public int SpendAll()
        {
            var spent = Current;
            Current = 0;
            Changed?.Invoke();
            return spent;
        }

        /// <summary>The settings, or the Player Core defaults if no settings file is loaded.</summary>
        public static HeroPointSettingsData SettingsFrom(ContentRegistry registry)
        {
            return registry != null && registry.TryGet<SettingsData>(SettingsId, out var settings) && settings.HeroPoints != null
                ? settings.HeroPoints
                : new HeroPointSettingsData();
        }
    }
}
