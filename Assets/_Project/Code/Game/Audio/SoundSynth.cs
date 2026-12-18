using System;
using System.Collections.Generic;

namespace Crpg.Game.Audio
{
    /// <summary>
    /// PT-1: a few story sounds made from numbers instead of recordings, until real ones are recorded (owner playtest
    /// 0.1.9: the blast had no sound, the Mark's cold had none). Each is mono samples from -1 to 1, the same every time
    /// (a fixed seed), built from filtered noise and low tones:
    /// <list type="bullet">
    /// <item><see cref="Blast"/>: a deep boom with a long rumble under it and rock clattering down after it.</item>
    /// <item><see cref="Rockfall"/>: a tunnel coming down: a grinding rumble and a run of falling stones.</item>
    /// <item><see cref="ColdRush"/>: the Mark's cold coming in: an airy hiss that swells, with a low breath under it.</item>
    /// <item><see cref="ColdRelease"/>: the cold letting go: a short falling sigh.</item>
    /// </list>
    /// </summary>
    public static class SoundSynth
    {
        public const string Blast = "blast";
        public const string Rockfall = "rockfall";
        public const string ColdRush = "cold-rush";
        public const string ColdRelease = "cold-release";

        /// <summary>Samples a second (low, to keep the clips small; none of them has much high sound).</summary>
        public const int SampleRate = 22050;

        public static readonly IReadOnlyList<string> All = new[] { Blast, Rockfall, ColdRush, ColdRelease };

        /// <summary>The sound's samples, or null for a name it doesn't know.</summary>
        public static float[] Make(string name)
        {
            switch (name)
            {
                case Blast: return MakeBlast();
                case Rockfall: return MakeRockfall();
                case ColdRush: return MakeColdRush();
                case ColdRelease: return MakeColdRelease();
                default: return null;
            }
        }

        /// <summary>Seconds a sound lasts (0 for an unknown name).</summary>
        public static double Seconds(string name)
        {
            switch (name)
            {
                case Blast: return 5.0;
                case Rockfall: return 3.5;
                case ColdRush: return 3.0;
                case ColdRelease: return 1.6;
                default: return 0.0;
            }
        }

        private static float[] MakeBlast()
        {
            var n = Length(Blast);
            var samples = new float[n];
            var random = new Random(9101);
            var low = new OnePole();
            var lower = new OnePole();
            var phase = 0.0;
            for (var i = 0; i < n; i++)
            {
                var t = (double)i / SampleRate;
                var white = Noise(random);
                // The boom: a sharp hit that falls in pitch from about 70 Hz to 30, gone in a second and a half.
                var pitch = 30.0 + (40.0 * Math.Exp(-t * 3.0));
                phase += 2.0 * Math.PI * pitch / SampleRate;
                var boom = Math.Sin(phase) * Attack(t, 0.005) * Math.Exp(-t * 2.2);
                // The crack: bright noise for the first instant.
                var crack = white * Math.Exp(-t * 28.0) * 0.8;
                // The rumble: dark noise that swells a little after the hit and dies away slowly.
                var rumble = lower.Low(low.Low(white, 0.03), 0.03) * 9.0 * Attack(t, 0.08) * Math.Exp(-t * 0.75);
                samples[i] = (float)((boom * 0.9) + crack + rumble);
            }

            // Rock clattering down: stones starting a third of a second in, thinning out over three seconds.
            AddStones(samples, random, 0.35, 3.6, 70, 0.55);
            return Normalise(samples, 0.95f);
        }

        private static float[] MakeRockfall()
        {
            var n = Length(Rockfall);
            var samples = new float[n];
            var random = new Random(4417);
            var low = new OnePole();
            var lower = new OnePole();
            for (var i = 0; i < n; i++)
            {
                var t = (double)i / SampleRate;
                var grind = lower.Low(low.Low(Noise(random), 0.05), 0.05) * 8.0;
                // Builds over half a second as the roof gives, then settles.
                var envelope = Attack(t, 0.5) * Math.Exp(-Math.Max(0.0, t - 0.5) * 1.1);
                samples[i] = (float)(grind * envelope);
            }

            AddStones(samples, random, 0.1, 3.2, 90, 0.7);
            return Normalise(samples, 0.9f);
        }

        private static float[] MakeColdRush()
        {
            var n = Length(ColdRush);
            var samples = new float[n];
            var random = new Random(271);
            var air = new OnePole();
            var airLow = new OnePole();
            var breath = new OnePole();
            var phase = 0.0;
            var duration = Seconds(ColdRush);
            for (var i = 0; i < n; i++)
            {
                var t = (double)i / SampleRate;
                var progress = t / duration;
                var white = Noise(random);
                // Airy hiss: noise with its lows taken out (high minus low), brightening as it swells.
                var cutoff = 0.08 + (0.25 * progress);
                var hiss = white - air.Low(white, cutoff);
                hiss = airLow.Low(hiss, 0.5);
                // A low breath under it: soft noise and a faint 55 Hz hum that wavers.
                phase += 2.0 * Math.PI * (55.0 + (3.0 * Math.Sin(t * 2.1))) / SampleRate;
                var under = (breath.Low(white, 0.02) * 4.0) + (Math.Sin(phase) * 0.25);
                // Swells in slowly and is cut short at the end only softly (the release takes over).
                var swell = Math.Pow(progress, 1.6) * (1.0 - Smooth((progress - 0.9) / 0.1));
                var flutter = 0.85 + (0.15 * Math.Sin(t * 2.0 * Math.PI * 0.7));
                samples[i] = (float)(((hiss * 0.9) + (under * 0.6)) * swell * flutter);
            }

            return Normalise(samples, 0.8f);
        }

        private static float[] MakeColdRelease()
        {
            var n = Length(ColdRelease);
            var samples = new float[n];
            var random = new Random(828);
            var air = new OnePole();
            var smooth = new OnePole();
            var duration = Seconds(ColdRelease);
            for (var i = 0; i < n; i++)
            {
                var t = (double)i / SampleRate;
                var progress = t / duration;
                var white = Noise(random);
                // A sigh: the hiss darkens as it falls away.
                var cutoff = 0.35 - (0.3 * progress);
                var hiss = smooth.Low(white - air.Low(white, 0.06), cutoff);
                var envelope = Attack(t, 0.08) * Math.Pow(1.0 - progress, 2.0);
                samples[i] = (float)(hiss * envelope);
            }

            return Normalise(samples, 0.7f);
        }

        /// <summary>Clicks of falling stone: short bursts of filtered noise, many at first and fewer later.</summary>
        private static void AddStones(float[] samples, Random random, double from, double to, int count, double loudness)
        {
            for (var s = 0; s < count; s++)
            {
                // Bunched towards the start: most stones fall first.
                var at = from + ((to - from) * Math.Pow(random.NextDouble(), 1.8));
                var start = (int)(at * SampleRate);
                var length = (int)((0.015 + (random.NextDouble() * 0.05)) * SampleRate);
                var size = 0.3 + (random.NextDouble() * 0.7);
                var fade = 1.0 - ((at - from) / (to - from) * 0.7);
                var filter = new OnePole();
                // Big stones sound darker.
                var cutoff = 0.5 - (size * 0.35);
                for (var j = 0; j < length && start + j < samples.Length; j++)
                {
                    var k = (double)j / length;
                    var click = filter.Low(Noise(random), cutoff) * Math.Exp(-k * 6.0) * size * fade * loudness * 2.0;
                    samples[start + j] += (float)click;
                }
            }
        }

        private static int Length(string name) => (int)(Seconds(name) * SampleRate);

        private static double Noise(Random random) => (random.NextDouble() * 2.0) - 1.0;

        private static double Attack(double t, double seconds) => t >= seconds ? 1.0 : t / seconds;

        private static double Smooth(double x)
        {
            x = x < 0.0 ? 0.0 : x > 1.0 ? 1.0 : x;
            return x * x * (3.0 - (2.0 * x));
        }

        /// <summary>Scales so the loudest sample is <paramref name="peak"/> (never louder than full scale).</summary>
        private static float[] Normalise(float[] samples, float peak)
        {
            var max = 0f;
            foreach (var s in samples)
            {
                max = Math.Max(max, Math.Abs(s));
            }

            if (max <= 0f)
            {
                return samples;
            }

            var scale = peak / max;
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] *= scale;
            }

            return samples;
        }

        /// <summary>The simplest low-pass filter: each sample moves part of the way towards the input.</summary>
        private sealed class OnePole
        {
            private double _value;

            /// <param name="amount">0 to 1: how far it moves each sample (small is darker).</param>
            public double Low(double input, double amount)
            {
                _value += (input - _value) * amount;
                return _value;
            }
        }
    }
}
