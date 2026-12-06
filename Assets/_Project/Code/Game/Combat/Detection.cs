using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Movement;

namespace Crpg.Game.Combat
{
    /// <summary>How well one creature knows where another is (Player Core, Detecting Creatures).</summary>
    public enum Awareness
    {
        /// <summary>Seen: no penalty to targeting.</summary>
        Observed,

        /// <summary>The observer knows roughly where it is but can't see it: the observer is off-guard to it, and targeting it needs a DC 11 flat check.</summary>
        Hidden,

        /// <summary>No idea where it is: it can only be targeted by guessing its spot (the guess and a DC 11 flat check, rolled in secret).</summary>
        Undetected,
    }

    /// <summary>
    /// Who has lost track of whom in a fight, from Hide, Sneak, Avoid Notice and Seek. Light concealment and darkness
    /// are worked out separately (the scene knows the light); this holds what Stealth and Perception decided. Pairs not
    /// listed are observed.
    /// </summary>
    public sealed class Detection
    {
        /// <summary>The flat check to target a hidden creature (and a guessed-at undetected one).</summary>
        public const int HiddenFlatCheckDc = 11;

        /// <summary>A guess at an undetected creature's spot is right if it's no farther than this from where it is.</summary>
        public const float GuessToleranceFeet = 5f;

        private readonly Dictionary<(Combatant observer, Combatant target), Entry> _entries = new Dictionary<(Combatant, Combatant), Entry>();

        private sealed class Entry
        {
            public Awareness Awareness;

            /// <summary>Where the observer last knew the target to be (its guess for an undetected target).</summary>
            public GroundPoint LastKnown;
        }

        /// <summary>How <paramref name="observer"/> perceives <paramref name="target"/> (from Stealth and Perception only).</summary>
        public Awareness Of(Combatant observer, Combatant target)
        {
            return observer != null && target != null && _entries.TryGetValue((observer, target), out var entry) ? entry.Awareness : Awareness.Observed;
        }

        /// <summary>The attacker is hidden from or undetected by the target, so the target is off-guard to it.</summary>
        public bool IsUnseenBy(Combatant attacker, Combatant target) => Of(target, attacker) != Awareness.Observed;

        /// <summary>Where the observer thinks the target is (its real spot if observed).</summary>
        public GroundPoint LastKnown(Combatant observer, Combatant target)
        {
            return _entries.TryGetValue((observer, target), out var entry) ? entry.LastKnown : target.Position;
        }

        public void Set(Combatant observer, Combatant target, Awareness awareness)
        {
            if (awareness == Awareness.Observed)
            {
                _entries.Remove((observer, target));
                return;
            }

            if (!_entries.TryGetValue((observer, target), out var entry))
            {
                entry = new Entry { LastKnown = target.Position };
                _entries[(observer, target)] = entry;
            }

            // Undetected keeps the old guess; hidden means the observer knows the spot it's in now.
            if (awareness == Awareness.Hidden)
            {
                entry.LastKnown = target.Position;
            }

            entry.Awareness = awareness;
        }

        /// <summary>The creature is seen by everyone again (it acted, or lost its cover).</summary>
        public void Reveal(Combatant target)
        {
            foreach (var key in _entries.Keys.Where(k => k.target == target).ToList())
            {
                _entries.Remove(key);
            }
        }

        /// <summary>Everyone the target is currently hidden from or undetected by.</summary>
        public IEnumerable<Combatant> ObserversUnaware(Combatant target)
        {
            return _entries.Where(e => e.Key.target == target).Select(e => e.Key.observer).ToList();
        }

        /// <summary>Everything the observer has lost track of.</summary>
        public IEnumerable<Combatant> UnseenBy(Combatant observer)
        {
            return _entries.Where(e => e.Key.observer == observer).Select(e => e.Key.target).ToList();
        }

        /// <summary>
        /// The flat check DC to target someone, or a reason the attempt fails outright: 11 for a hidden target; for an
        /// undetected one the attacker guesses at its last known spot, which misses if it has moved more than 5 feet.
        /// </summary>
        public int TargetingDc(Combatant observer, Combatant target, out bool wrongSpot)
        {
            wrongSpot = false;
            switch (Of(observer, target))
            {
                case Awareness.Hidden:
                    return HiddenFlatCheckDc;
                case Awareness.Undetected:
                    wrongSpot = GroundPoint.Distance(LastKnown(observer, target), target.Position) > GuessToleranceFeet + CombatGeometry.ToleranceFeet;
                    return HiddenFlatCheckDc;
                default:
                    return 0;
            }
        }

        public void Clear() => _entries.Clear();
    }
}
