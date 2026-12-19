using System;
using Crpg.Data;

namespace Crpg.Game.World
{
    /// <summary>
    /// Playtest 2026-12-19 #1 ("grass shakes wildly every 10 seconds or so"): the scene's one wind, stepped each frame.
    /// The shaders used to sway by <c>_Time * speed</c> with the speed following each gust, so every time a gust rose
    /// or fell (about every 9 s) the sway's phase raced by the whole time since the scene opened times the change in
    /// speed: the longer the game ran, the wilder the shake. Here the sway runs on its own clock that only ever moves
    /// forward by the rate times the frame's time, so a change of speed changes how fast it goes, never where it is.
    /// The weather's wind eases to its new strength over <see cref="NatureSettingsData.WindEaseSeconds"/> rather than
    /// jumping when the weather turns. Plain C#, so it is tested without Unity.
    /// </summary>
    public sealed class WindState
    {
        private bool _started;
        private double _base;

        /// <summary>Wind strength now (0 still, about 1 a gale): the eased weather wind with the gusts on top.</summary>
        public double Strength { get; private set; }

        /// <summary>
        /// The sway clock (radians): what the shaders sway by in place of the time. It moves forward at
        /// <see cref="Nature.SwayRate"/> (1 a second at a breeze) and never jumps or wraps.
        /// </summary>
        public double Clock { get; private set; }

        /// <summary>Where the wind blows towards (compass degrees).</summary>
        public double Bearing { get; private set; }

        /// <summary>One frame: <paramref name="seconds"/> is the time now, <paramref name="deltaSeconds"/> the frame's length.</summary>
        public void Step(WeatherKind weather, double seconds, double deltaSeconds, NatureSettingsData s)
        {
            var target = Nature.BaseWind(weather, s);
            var dt = Math.Max(0, deltaSeconds);
            if (!_started)
            {
                // The scene opens with the weather's wind already blowing.
                _base = target;
                _started = true;
            }
            else
            {
                var ease = Math.Max(0.01, s.WindEaseSeconds);
                _base += (target - _base) * (1 - Math.Exp(-dt / ease));
            }

            Strength = Nature.WindWithGust(_base, seconds, s);
            Clock += Nature.SwayRate(Strength) * dt;
            Bearing = Nature.WindBearing(seconds, s);
        }
    }
}
