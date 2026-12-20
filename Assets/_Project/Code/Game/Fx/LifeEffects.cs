using System;
using System.Text.RegularExpressions;
using Crpg.Game.World;

namespace Crpg.Game.Fx
{
    /// <summary>QB-6: what kind of air a place has, for the effects that depend on it (breath, drips, motes).</summary>
    public enum EffectPlace
    {
        /// <summary>Under the sky: weather, wind and the day's cold reach it.</summary>
        Outdoors,

        /// <summary>A heated room (a tavern, a chapel with its braziers): no breath, no rain.</summary>
        Indoors,

        /// <summary>The upper mine: still, steady air, no weather, a lot of hanging dust.</summary>
        Mine,

        /// <summary>The deep works and the Breach: the Elder Age's still cold, so breath always shows.</summary>
        ElderCold,
    }

    /// <summary>QB-6: whether an open-flame or lamp light should waver, and how.</summary>
    public enum FlickerKind
    {
        None,

        /// <summary>A lantern, lamp or candle behind glass or on a wick: a small, even waver.</summary>
        Lamp,

        /// <summary>An open fire (hearth, brazier, campfire, forge, torch): breathing, crackle, the odd dip.</summary>
        Fire,
    }

    /// <summary>
    /// QB-6: the small effects that make the slice feel lived in, as numbers: when hearth smoke is thick, when the forge
    /// throws sparks, when breath shows, when eaves drip and how hard a hit kicks up dust. Unity asks these; nothing here
    /// draws.
    /// </summary>
    public static class LifeEffects
    {
        /// <summary>The smith works the forge in these hours; outside them it only glows.</summary>
        public const double ForgeFromHour = 7;
        public const double ForgeToHour = 18;

        /// <summary>Eaves keep dripping after rain while the ground is this wet.</summary>
        public const float DripAfterRainWetness = 0.25f;

        private static readonly Regex FireName = new Regex(@"fire|hearth|brazier|forge|torch|flame|bonfire|campfire|ember|kiln|oven", RegexOptions.IgnoreCase);
        private static readonly Regex LampName = new Regex(@"lamp|lantern|candle|sconce|chandelier|wick|lumin", RegexOptions.IgnoreCase);

        /// <summary>
        /// The place's air from its scene name: the deep works and the Breach are Elder cold; the upper workings and the
        /// Opening's tunnels are mine; chapels and interiors are indoors; everything else is outdoors.
        /// </summary>
        public static EffectPlace PlaceFor(string sceneName)
        {
            var name = sceneName ?? string.Empty;
            if (name.IndexOf("Breach", StringComparison.OrdinalIgnoreCase) >= 0 || (name.IndexOf("Deep", StringComparison.OrdinalIgnoreCase) >= 0 && name.IndexOf("Deepdelve", StringComparison.OrdinalIgnoreCase) < 0))
            {
                return EffectPlace.ElderCold;
            }

            if (name.IndexOf("Mine", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Workings", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return EffectPlace.Mine;
            }

            return name.IndexOf("Chapel", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Interior", StringComparison.OrdinalIgnoreCase) >= 0
                ? EffectPlace.Indoors
                : EffectPlace.Outdoors;
        }

        /// <summary>
        /// How strongly breath shows (0-1). Leaffall is cold before mid-morning and after dusk, colder in rain and frost;
        /// warm rooms and the mine's steady air show none; the Elder cold always shows it.
        /// </summary>
        public static float Breath(double hour, WeatherKind weather, float frost, EffectPlace place)
        {
            switch (place)
            {
                case EffectPlace.Indoors:
                case EffectPlace.Mine:
                    return 0f;
                case EffectPlace.ElderCold:
                    return 1f;
            }

            // 1 in the small hours, easing to nothing by 10 and back from 17 to full at 20.
            float cold;
            if (hour < 7)
            {
                cold = 1f;
            }
            else if (hour < 10)
            {
                cold = (float)((10 - hour) / 3);
            }
            else if (hour < 17)
            {
                cold = 0f;
            }
            else if (hour < 20)
            {
                cold = (float)((hour - 17) / 3);
            }
            else
            {
                cold = 1f;
            }

            if (weather == WeatherKind.Rain || weather == WeatherKind.Fog)
            {
                cold += 0.25f;
            }

            return Clamp01(cold + frost);
        }

        /// <summary>Hearth smoke (0-1 of a chimney's full draw): thick when breakfast and supper are cooking, thin at night.</summary>
        public static float HearthSmoke(double hour)
        {
            if ((hour >= 6 && hour < 9) || (hour >= 17 && hour < 21))
            {
                return 1f;
            }

            return hour >= 9 && hour < 17 ? 0.55f : 0.3f;
        }

        /// <summary>The forge throws sparks while the smith works; otherwise it only smoulders.</summary>
        public static bool ForgeWorking(double hour) => hour >= ForgeFromHour && hour < ForgeToHour;

        /// <summary>Eave drips (0-1): with the rain, and on after it while the ground is still wet.</summary>
        public static float Drips(float rain, float wetness)
        {
            var after = wetness > DripAfterRainWetness ? (wetness - DripAfterRainWetness) / (1f - DripAfterRainWetness) * 0.5f : 0f;
            return Clamp01(Math.Max(rain, after));
        }

        /// <summary>
        /// Dust motes hang in a light's beam only where the air is still and dusty (the mine, a room) and the light is a
        /// beam (a spot narrower than 100 degrees) strong enough to show them.
        /// </summary>
        public static bool MotesInBeam(EffectPlace place, bool spot, float spotAngle, float intensity) =>
            place != EffectPlace.Outdoors && spot && spotAngle > 0f && spotAngle < 100f && intensity > 0.2f;

        /// <summary>How a light named so should waver; a light that's already blue-white or violet (ward-light, the Mark) never flickers.</summary>
        public static FlickerKind FlickerFor(string name, float r, float g, float b)
        {
            if (string.IsNullOrEmpty(name) || b > r)
            {
                return FlickerKind.None;
            }

            if (FireName.IsMatch(name))
            {
                return FlickerKind.Fire;
            }

            return LampName.IsMatch(name) ? FlickerKind.Lamp : FlickerKind.None;
        }

        /// <summary>
        /// A blow that lands kicks up dust at the target's feet (no blood, Teen): a few motes on a hit, a cloud on a
        /// critical; none on a miss. A creature that floats or flies kicks up nothing.
        /// </summary>
        public static int HitDust(bool hit, bool heavy, bool grounded)
        {
            if (!hit || !grounded)
            {
                return 0;
            }

            return heavy ? 16 : 7;
        }

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
