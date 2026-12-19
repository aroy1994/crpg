using System;
using Crpg.Data;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// Playtest 2026-12-19 #1 ("grass shakes wildly every 10 seconds or so"; QB-1: "a gentle wind sway, keep it calm"):
    /// the wind the shaders sway by stays bounded and moves smoothly, frame by frame at 60 fps, through gusts, changes
    /// of weather, and long play (the old sway raced by the time since the scene opened at every gust).
    /// </summary>
    public class WindStateTests
    {
        private const double Frame = 1.0 / 60.0;

        private static NatureSettingsData Settings => Nature.Settings(TestContent.Loaded.Registry);

        [Test]
        public void TheGusts_AreSlowAndSoft_InTheData()
        {
            var s = Settings;
            Assert.That(s.GustSeconds, Is.GreaterThanOrEqualTo(15), "a gust takes its time");
            Assert.That(s.Gust, Is.InRange(0.0, 0.35), "a gust adds a little, never doubles the wind");
            Assert.That(s.WindEaseSeconds, Is.GreaterThan(1), "a change of weather eases in");
        }

        [Test]
        public void TheGustShape_IsBetween0And1_AndHasNoCorners()
        {
            var s = Settings;
            var before = Nature.Gust(0, s);
            for (var i = 1; i < 60 * 60 * 10; i++)
            {
                var now = Nature.Gust(i * Frame, s);
                Assert.That(now, Is.InRange(0.0, 1.0));
                Assert.That(Math.Abs(now - before), Is.LessThan(0.003), $"frame {i}");
                before = now;
            }
        }

        [Test]
        public void TenMinutesAt60Fps_ThroughEveryWeather_TheWindIsBoundedAndNeverJumps()
        {
            // Started an hour into play, so anything that grows with the time (as the old _Time * speed did) shows.
            Run(start: 3600);
        }

        [Test]
        public void TenHoursIntoPlay_TheWindStillNeverJumps()
        {
            Run(start: 10 * 3600);
        }

        [Test]
        public void TheWind_IsCalmInFairWeather_StrongOnlyInRain_AndNeverAboveAGale()
        {
            var s = Settings;
            for (var t = 0.0; t < 600; t += 0.5)
            {
                Assert.That(Nature.Wind(WeatherKind.Clear, t, s), Is.InRange(0.3, 0.5), "a breeze in fair weather");
                Assert.That(Nature.Wind(WeatherKind.Fog, t, s), Is.LessThan(0.2), "still in fog");
                Assert.That(Nature.Wind(WeatherKind.Rain, t, s), Is.InRange(0.7, Nature.MaxWind), "strong in rain, but bounded");
            }

            // A blade's tip: a few centimetres in a breeze, never more than about a hand's width.
            Assert.That(Nature.GroundCoverBend(0.35), Is.LessThan(0.1));
            Assert.That(Nature.GroundCoverBend(5), Is.LessThanOrEqualTo(0.16), "bounded whatever the strength");
            Assert.That(Nature.SwayRate(-3), Is.GreaterThanOrEqualTo(0.7));
            Assert.That(Nature.SwayRate(5), Is.LessThanOrEqualTo(1.4));
        }

        [Test]
        public void AChangeOfWeather_EasesTheWindIn_RatherThanJumping()
        {
            var s = Settings;
            var wind = new WindState();
            wind.Step(WeatherKind.Fog, 100, Frame, s);
            var still = wind.Strength;
            wind.Step(WeatherKind.Rain, 100 + Frame, Frame, s);
            Assert.That(wind.Strength - still, Is.LessThan(0.01), "the rain's wind doesn't arrive at once");
            for (var i = 2; i < 60 * 90; i++)
            {
                wind.Step(WeatherKind.Rain, 100 + (i * Frame), Frame, s);
            }

            Assert.That(wind.Strength, Is.GreaterThan(0.7), "after a minute and a half it blows as rain's wind does");
        }

        /// <summary>Ten minutes at 60 fps from <paramref name="start"/> seconds, the weather turning every two minutes.</summary>
        private static void Run(double start)
        {
            var s = Settings;
            var wind = new WindState();
            var weathers = new[] { WeatherKind.Clear, WeatherKind.Rain, WeatherKind.Fog, WeatherKind.Overcast, WeatherKind.Rain };
            var phases = new[] { 0.0, 1.3, 2.9, 4.4, 5.8 };
            double? lastStrength = null;
            double? lastClock = null;
            var lastSway = new double[phases.Length];
            var frames = 60 * 60 * 10;
            for (var i = 0; i < frames; i++)
            {
                var seconds = start + (i * Frame);
                var weather = weathers[(i / (60 * 120)) % weathers.Length];
                wind.Step(weather, seconds, Frame, s);
                Assert.That(wind.Strength, Is.InRange(0.0, Nature.MaxWind), $"strength at frame {i}");
                Assert.That(double.IsNaN(wind.Clock) || double.IsInfinity(wind.Clock), Is.False);
                if (lastStrength.HasValue)
                {
                    Assert.That(Math.Abs(wind.Strength - lastStrength.Value), Is.LessThan(0.002), $"strength jumped at frame {i} ({weather})");
                    var step = wind.Clock - lastClock.Value;
                    Assert.That(step, Is.InRange(0.7 * Frame, 1.4 * Frame), $"the sway clock moves on smoothly at frame {i}");
                }

                for (var p = 0; p < phases.Length; p++)
                {
                    var sway = Nature.GroundCoverSway(wind.Clock, wind.Strength, phases[p]);
                    Assert.That(Math.Abs(sway), Is.LessThanOrEqualTo(0.16 * 1.25), "a blade's tip stays within a hand's width");
                    if (lastStrength.HasValue)
                    {
                        // About 6 mm a frame at most even in rain: a sway, not a shake.
                        Assert.That(Math.Abs(sway - lastSway[p]), Is.LessThan(0.006), $"the grass jumped at frame {i} ({weather})");
                    }

                    lastSway[p] = sway;
                }

                lastStrength = wind.Strength;
                lastClock = wind.Clock;
            }
        }
    }
}
