using System.Collections.Generic;

namespace Crpg.Game.Audio
{
    /// <summary>
    /// QB-9: the music's mood between exploring and fighting. Tension starts when a foe begins looking for the party
    /// and holds a little after the last one gives up; a fight ends it. The edges are marked: a stinger and a drawn
    /// weapon when a fight starts, a sheathed weapon when it ends, a stinger when tension first rises. The same stinger
    /// never repeats within the gap, so a fight that ends and starts again doesn't fanfare twice.
    /// </summary>
    public sealed class MusicMood
    {
        private readonly double _hold;
        private readonly double _gap;
        private readonly Dictionary<string, double> _lastSting = new Dictionary<string, double>();
        private bool _inCombat;
        private double _lastAlerted = double.NegativeInfinity;

        public MusicMood(double holdSeconds, double stingGapSeconds)
        {
            _hold = holdSeconds;
            _gap = stingGapSeconds;
        }

        /// <summary>Foes are looking for the party (and no fight has started): the tension music plays.</summary>
        public bool Tension { get; private set; }

        /// <summary>Call every look at the situation. Returns the cues to play once now (stingers and weapon sounds).</summary>
        /// <param name="now">Seconds, from any clock that only goes forward.</param>
        /// <param name="foesAlerted">A foe is suspicious, searching or alert.</param>
        public IReadOnlyList<string> Update(double now, bool foesAlerted, bool inCombat)
        {
            var cues = new List<string>();
            if (inCombat != _inCombat)
            {
                _inCombat = inCombat;
                if (inCombat)
                {
                    Sting(cues, AudioIds.MusicStingCombat, now);
                    cues.Add(AudioIds.WeaponDraw);
                }
                else
                {
                    cues.Add(AudioIds.WeaponSheathe);
                    _lastAlerted = double.NegativeInfinity; // the foes that were looking are the ones just fought
                }
            }

            if (inCombat)
            {
                Tension = false;
                return cues;
            }

            if (foesAlerted)
            {
                _lastAlerted = now;
                if (!Tension)
                {
                    Tension = true;
                    Sting(cues, AudioIds.MusicStingTension, now);
                }
            }
            else if (Tension && now - _lastAlerted > _hold)
            {
                Tension = false;
            }

            return cues;
        }

        private void Sting(List<string> cues, string cue, double now)
        {
            if (_lastSting.TryGetValue(cue, out var last) && now - last < _gap)
            {
                return;
            }

            _lastSting[cue] = now;
            cues.Add(cue);
        }
    }
}
