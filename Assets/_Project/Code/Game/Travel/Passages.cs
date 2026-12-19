using System;
using Crpg.Game.Movement;

namespace Crpg.Game.Travel
{
    /// <summary>PT-2 (item 8): how the party goes through a way between scenes, which decides what the hero does there.</summary>
    public enum PassageKind
    {
        /// <summary>Work it out from the way's name (the default on spawn points and exits).</summary>
        Auto = 0,

        /// <summary>A road, a track or an open edge of the map: the party just walks.</summary>
        Road = 1,

        /// <summary>A door: the hero opens it, then walks through.</summary>
        Door = 2,

        /// <summary>A gate or a hatch that swings outward: pushed open, then walked through.</summary>
        Gate = 3,

        /// <summary>A ladder or a shaft: the hero climbs.</summary>
        Ladder = 4,

        /// <summary>Arriving asleep or knocked out (the chapel after the mine): the scene opens on black and the hero gets up.</summary>
        Wake = 5,
    }

    /// <summary>PT-2: the plain rules of a scene change: what kind of way it is, and how the walk in is laid out.</summary>
    public static class Passages
    {
        /// <summary>How far back from the spawn point (meters) the party starts, so it walks in instead of popping in standing.</summary>
        public const float WalkInMeters = 2f;

        /// <summary>The fade to black on leaving (seconds).</summary>
        public const float FadeOutSeconds = 0.6f;

        /// <summary>The fade back on arriving, when there's no loading card to do it (seconds).</summary>
        public const float FadeInSeconds = 0.8f;

        /// <summary>How long the place's name stays up once the scene shows (seconds, fades included).</summary>
        public const float TitleSeconds = 3.2f;

        /// <summary>The camera starts this much farther out on arrival and eases in.</summary>
        public const float CameraStartScale = 1.3f;

        public const float CameraEaseSeconds = 2.2f;

        /// <summary>The longest the hero walks to a door before going through anyway (seconds).</summary>
        public const float WalkToExitSeconds = 3.5f;

        /// <summary>
        /// The kind of a way from its id or name ("Door to Old Dell", "silverdell.chapel-door", "Ladder up",
        /// "mine.upper-shaft"); <paramref name="kind"/> wins unless it's <see cref="PassageKind.Auto"/>.
        /// </summary>
        public static PassageKind Resolve(PassageKind kind, params string[] names)
        {
            if (kind != PassageKind.Auto)
            {
                return kind;
            }

            foreach (var name in names)
            {
                var found = FromName(name);
                if (found != PassageKind.Road)
                {
                    return found;
                }
            }

            return PassageKind.Road;
        }

        /// <summary>The kind a single name suggests; <see cref="PassageKind.Road"/> when it says nothing.</summary>
        public static PassageKind FromName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return PassageKind.Road;
            }

            var text = name.ToLowerInvariant();
            if (Has(text, "ladder") || Has(text, "shaft") || Has(text, "climb"))
            {
                return PassageKind.Ladder;
            }

            if (Has(text, "door") || Has(text, "hatch") || Has(text, "cellar"))
            {
                return PassageKind.Door;
            }

            if (Has(text, "gate") || Has(text, "wicket"))
            {
                return PassageKind.Gate;
            }

            // Waking is never guessed from a name: the spawn point says so itself.
            return PassageKind.Road;
        }

        /// <summary>True when the party walks in a few steps on arriving this way (not when waking, or climbing up into view).</summary>
        public static bool WalksIn(PassageKind kind) => kind != PassageKind.Wake;

        /// <summary>
        /// Where a party member starts the walk in: <see cref="WalkInMeters"/> back along the spawn point's facing from
        /// the place they end up.
        /// </summary>
        public static GroundPoint WalkInStart(GroundPoint end, float spawnYaw, float meters = WalkInMeters)
        {
            var radians = spawnYaw * Math.PI / 180.0;
            return new GroundPoint(end.X - (float)(Math.Sin(radians) * meters), end.Z - (float)(Math.Cos(radians) * meters));
        }

        private static bool Has(string text, string word) => text.IndexOf(word, StringComparison.Ordinal) >= 0;
    }
}
