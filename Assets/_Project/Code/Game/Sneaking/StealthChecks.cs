using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Actions;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Sneaking
{
    /// <summary>
    /// GG-0: turns what a watcher senses into a sign, by the Player Core rules. Someone in plain view who isn't
    /// sneaking is spotted. Someone sneaking (Sneak, or Avoid Notice out of a fight) rolls Stealth, in secret, against
    /// the watcher's Perception DC: success leaves them unnoticed (undetected), failure half-seen (hidden: the watcher
    /// comes to look) and critical failure spotted (observed). Someone the darkness hides from the watcher is found
    /// only if the watcher's Perception check beats their Stealth DC. Steps heard are heard. Each roll is kept for the
    /// pair until the sneaker takes another step (<paramref name="step"/>), so one stretch of movement rolls once.
    /// </summary>
    public sealed class StealthChecks
    {
        private readonly Dictionary<(object watcher, object figure, int step, bool dark), DegreeOfSuccess> _rolls = new Dictionary<(object, object, int, bool), DegreeOfSuccess>();

        /// <summary>
        /// The sign <paramref name="watcher"/> gets from <paramref name="figure"/>. <paramref name="perception"/> is the
        /// watcher's Perception (its DC is 10 + the modifier); <paramref name="stealth"/> the figure's Stealth.
        /// </summary>
        public Sign Judge(object watcher, object figure, in SenseInput input, StealthSettingsData settings, StatisticValue perception, StatisticValue stealth, int step, IDiceRoller roller)
        {
            var sensed = Senses.Sense(input, settings);
            var sneaking = input.Gait == Gait.Sneak;
            if (sensed == Sensed.Seen)
            {
                if (!sneaking || stealth == null || perception == null)
                {
                    return Sign.Spotted;
                }

                var degree = Roll((watcher, figure, step, false), () => Stealth.Resolve(roller.Roll(20), stealth, perception.Dc, 0));
                return degree.IsSuccess() ? Sign.None : degree == DegreeOfSuccess.CriticalFailure ? Sign.Spotted : Sign.Glimpsed;
            }

            if (HiddenByDarkness(input, settings) && perception != null && stealth != null)
            {
                // Someone sneaking rolls their Stealth as usual (Avoid Notice); in the dark the worst they can be is hidden.
                if (sneaking)
                {
                    var sneak = Roll((watcher, figure, step, false), () => Stealth.Resolve(roller.Roll(20), stealth, perception.Dc, 0));
                    return sneak.IsSuccess() ? (sensed == Sensed.Heard ? Sign.Heard : Sign.None) : Sign.Glimpsed;
                }

                var found = Roll((watcher, figure, step, true), () => Stealth.Resolve(roller.Roll(20), perception, stealth.Dc, 0));
                if (found.IsSuccess())
                {
                    return Sign.Spotted;
                }
            }

            // GG-2: a sneaker who makes the Stealth check is undetected, footsteps and all; one who fails is heard.
            if (sensed == Sensed.Heard && sneaking && stealth != null && perception != null)
            {
                var quiet = Roll((watcher, figure, step, false), () => Stealth.Resolve(roller.Roll(20), stealth, perception.Dc, 0));
                return quiet.IsSuccess() ? Sign.None : Sign.Heard;
            }

            return sensed == Sensed.Heard ? Sign.Heard : Sign.None;
        }

        /// <summary>
        /// GG-2: whether a sleeping watcher wakes to <paramref name="figure"/>. A sleeper only hears (its eyes are shut);
        /// within hearing it rolls Perception with the sleep penalty against the figure's Stealth DC if the figure is
        /// being quiet, or against the noise DC if not (Player Core, Unconscious). One roll per step.
        /// </summary>
        public bool Wakes(object watcher, object figure, in SenseInput input, StealthSettingsData settings, StatisticValue perception, StatisticValue stealth, int step, IDiceRoller roller)
        {
            if (perception == null || Movement.GroundPoint.Distance(input.Watcher, input.Figure) > Senses.HearingRange(input, settings))
            {
                return false;
            }

            // The sleep penalty (a status penalty to Perception) is folded into the DC: the same sums.
            var dc = EncounterRoutines.WakeDc(settings, input.Gait, stealth?.Dc ?? 10);
            // A new gait is a new sound (a sneaker who breaks into a run rolls again).
            var degree = Roll((watcher, figure, (step * 8) + (int)input.Gait, true), () => Stealth.Resolve(roller.Roll(20), perception, dc - settings.SleepPerceptionPenalty, 0));
            return degree.IsSuccess();
        }

        /// <summary>The figure is where the watcher would see it if there were light (in view, in range, in line of sight).</summary>
        public static bool HiddenByDarkness(in SenseInput input, StealthSettingsData settings)
        {
            if (!input.LineOfSight || !Senses.InView(input, settings) || Senses.SightRange(input, settings) > 0)
            {
                return false;
            }

            var lit = input;
            lit.FigureLight = Crpg.Game.Exploration.LightLevel.Bright;
            return Movement.GroundPoint.Distance(input.Watcher, input.Figure) <= Senses.SightRange(lit, settings);
        }

        /// <summary>A plain statistic with one modifier (townsfolk's Perception, which has no character behind it).</summary>
        public static StatisticValue Flat(string id, int modifier) =>
            new StatisticValue(id, new string[0], Crpg.Rules.Modifiers.ModifierBreakdown.Resolve(new[] { new Crpg.Rules.Modifiers.Modifier("townsfolk", modifier) }));

        /// <summary>Forgets every roll (a new area, or after a fight).</summary>
        public void Clear() => _rolls.Clear();

        /// <summary>Forgets the rolls against one watcher (it woke, or went back to its post).</summary>
        public void Forget(object watcher)
        {
            foreach (var key in _rolls.Keys.Where(k => k.watcher == watcher).ToList())
            {
                _rolls.Remove(key);
            }
        }

        private DegreeOfSuccess Roll((object, object, int, bool) key, System.Func<DegreeOfSuccess> roll)
        {
            if (!_rolls.TryGetValue(key, out var degree))
            {
                degree = roll();
                _rolls[key] = degree;
            }

            return degree;
        }
    }
}
