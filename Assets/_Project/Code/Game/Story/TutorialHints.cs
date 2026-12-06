using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Settings;

namespace Crpg.Game.Story
{
    /// <summary>
    /// B-8: shows each tutorial hint once. The game reports what happens (<see cref="Fire"/>); the first hint for that
    /// trigger not yet seen is marked seen (in the player's options, outside saves) and raised for the HUD to show.
    /// Nothing fires while hints are switched off, and they stay unseen for later.
    /// </summary>
    public sealed class TutorialHints
    {
        private readonly ContentRegistry _registry;
        private readonly PlayerOptions _options;

        public TutorialHints(ContentRegistry registry, PlayerOptions options)
        {
            _registry = registry;
            _options = options;
        }

        /// <summary>A hint to show now; the options should be saved after it.</summary>
        public event Action<HintData> Shown;

        public HintData Fire(string trigger)
        {
            if (!GameplayOptions.Hints)
            {
                return null;
            }

            var hint = _registry.OfType<HintData>().Where(h => h.Trigger == trigger && !_options.SeenHints.Contains(h.Id)).OrderBy(h => h.Order).FirstOrDefault();
            if (hint == null)
            {
                return null;
            }

            _options.SeenHints.Add(hint.Id);
            Shown?.Invoke(hint);
            return hint;
        }

        /// <summary>The hints shown so far, in Journal order.</summary>
        public IReadOnlyList<HintData> Seen()
        {
            return _options.SeenHints.Where(_registry.Contains).Select(_registry.Get<HintData>).OrderBy(h => h.Order).ThenBy(h => h.Name).ToList();
        }

        /// <summary>Lets every hint show again (Gameplay options: "Reset hints").</summary>
        public void Reset() => _options.SeenHints.Clear();
    }
}
