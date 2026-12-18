using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.Exploration
{
    public enum LightLevel
    {
        Darkness = 0,
        Dim = 1,
        Bright = 2,
    }

    public enum Vision
    {
        Normal,
        LowLight,
        Darkvision,
    }

    /// <summary>How well an observer perceives a creature (Player Core): observed, concealed (DC 5) or hidden (DC 11).</summary>
    public enum Visibility
    {
        Observed,
        Concealed,
        Hidden,
    }

    /// <summary>A light source somewhere: bright light out to one radius, dim light out to another (feet).</summary>
    public readonly struct LightSource
    {
        public LightSource(double distanceFeet, int brightFeet, int dimFeet)
        {
            DistanceFeet = distanceFeet;
            BrightFeet = brightFeet;
            DimFeet = dimFeet;
        }

        public double DistanceFeet { get; }

        public int BrightFeet { get; }

        /// <summary>The outer edge of the dim light, measured from the source (a torch: 40 = 20 bright + 20 dim).</summary>
        public int DimFeet { get; }
    }

    /// <summary>Light, vision and what they do to seeing things (Player Core, M7).</summary>
    public static class Lighting
    {
        public const int ConcealedFlatCheckDc = 5;
        public const int HiddenFlatCheckDc = 11;

        public static LightLevel Parse(string light)
        {
            switch (light)
            {
                case Lights.Darkness: return LightLevel.Darkness;
                case Lights.Dim: return LightLevel.Dim;
                default: return LightLevel.Bright;
            }
        }

        /// <summary>The light at a point: the place's own light, raised by any light source that reaches it.</summary>
        public static LightLevel At(LightLevel ambient, IEnumerable<LightSource> sources)
        {
            var level = ambient;
            foreach (var source in sources)
            {
                var lit = source.DistanceFeet <= source.BrightFeet ? LightLevel.Bright
                    : source.DistanceFeet <= source.DimFeet ? LightLevel.Dim
                    : LightLevel.Darkness;
                if (lit > level)
                {
                    level = lit;
                }
            }

            return level;
        }

        /// <summary>
        /// How an observer with this vision perceives a creature standing in this light. Dim light conceals unless the
        /// observer has low-light vision or darkvision; darkness hides the creature from anyone without darkvision.
        /// </summary>
        public static Visibility Perceive(Vision observer, LightLevel targetLight)
        {
            switch (targetLight)
            {
                case LightLevel.Dim:
                    return observer == Vision.Normal ? Visibility.Concealed : Visibility.Observed;
                case LightLevel.Darkness:
                    return observer == Vision.Darkvision ? Visibility.Observed : Visibility.Hidden;
                default:
                    return Visibility.Observed;
            }
        }

        /// <summary>The flat check to target a creature perceived this way, or 0.</summary>
        public static int FlatCheckDc(Visibility visibility)
        {
            switch (visibility)
            {
                case Visibility.Concealed: return ConcealedFlatCheckDc;
                case Visibility.Hidden: return HiddenFlatCheckDc;
                default: return 0;
            }
        }

        /// <summary>True when someone with this vision can see well enough at this light to find hidden things there.</summary>
        public static bool CanSearch(Vision observer, LightLevel light) => Perceive(observer, light) != Visibility.Hidden;

        /// <summary>Vision from ancestry data, improved by the heritage's (e.g. a heritage that grants darkvision).</summary>
        public static Vision VisionOf(BuildData build, ContentRegistry registry)
        {
            var vision = Vision.Normal;
            if (build.AncestryId != null && registry.TryGet<AncestryData>(build.AncestryId, out var ancestry))
            {
                vision = Parse(ancestry.Vision, vision);
                if (build.HeritageId != null && registry.TryGet<HeritageData>(build.HeritageId, out var heritage) && heritage.Vision != null)
                {
                    var better = Parse(heritage.Vision, vision);
                    vision = better > vision ? better : vision;
                }
            }

            // HH-2: feats that sharpen sight (Orc Sight, Cat's Eyes-style feats).
            var featIds = (build.Feats ?? new List<string>()).Concat(build.LevelUps?.SelectMany(l => l.Feats ?? new List<string>()) ?? Enumerable.Empty<string>());
            foreach (var id in featIds)
            {
                if (id == null || !registry.TryGet<FeatData>(id, out var feat))
                {
                    continue;
                }

                if (feat.VisionUpgrade && vision == Vision.LowLight)
                {
                    vision = Vision.Darkvision;
                }
                else if (feat.Vision != null)
                {
                    var better = Parse(feat.Vision, vision);
                    vision = better > vision ? better : vision;
                }
            }

            return vision;
        }

        public static Vision VisionOf(PartyMember member, ContentRegistry registry)
        {
            // A-4: a darkvision elixir works while it lasts.
            var vision = VisionOf(member.Build, registry);
            var elixir = Parse(member.Buffs?.Vision, vision);
            return elixir > vision ? elixir : vision;
        }

        /// <summary>
        /// Z-4 (D5): the light an area has of its own at this time. An outdoor area that is bright by day is dim by
        /// night (Player Core: a moonlit night is dim light), so the area box says what the screen shows. Lamps and
        /// fires (light zones) and carried lights still raise it. <paramref name="nightIsDim"/> is the exploration
        /// settings' switch; off, night changes nothing in the rules (as before Z-4).
        /// </summary>
        public static LightLevel Ambient(AreaData area, long clockMinutes, bool nightIsDim = true)
        {
            var light = Parse(area?.Light ?? Lights.Bright);
            return nightIsDim && IsNightOutdoors(area, clockMinutes) && light == LightLevel.Bright ? LightLevel.Dim : light;
        }

        /// <summary>True in an outdoor area between nightfall and dawn.</summary>
        public static bool IsNightOutdoors(AreaData area, long clockMinutes) =>
            area != null && area.Outdoors && TimeOfDay.Phase(clockMinutes) == DayPhase.Night;

        /// <summary>The readout with the reason for an outdoor night's light: "Dim light (night) · no light carried".</summary>
        public static string Describe(LightLevel place, IEnumerable<(string who, string what)> carried, bool night)
        {
            var line = Describe(place, carried);
            return night ? line.Replace(Name(place) + " ·", Name(place) + " (night) ·") : line;
        }

        public static string Name(LightLevel light) => light == LightLevel.Bright ? "Bright light" : light == LightLevel.Dim ? "Dim light" : "Darkness";

        /// <summary>
        /// B-1: the area readout. The place's own light comes first, then who carries what ("Darkness · Wren carries a
        /// torch"), so a torch in the dark mine doesn't read as if the mine were bright.
        /// </summary>
        public static string Describe(LightLevel place, IEnumerable<(string who, string what)> carried)
        {
            var bearers = carried.Select(c => $"{c.who} carries {Article(c.what)}").ToList();
            return bearers.Count == 0 ? $"{Name(place)} · no light carried" : $"{Name(place)} · {string.Join(", ", bearers)}";
        }

        private static string Article(string item)
        {
            var lower = item.ToLowerInvariant();
            return ("aeiou".IndexOf(lower[0]) >= 0 ? "an " : "a ") + lower;
        }

        public const string LightSpellId = "spell.light";

        /// <summary>
        /// The orb from the light cantrip (Player Core: bright light 20 feet, dim light 20 feet more). It lasts until the
        /// next daily preparations, so it's a standing on/off choice per caster (A-2: the sheet's toggle) rather than a
        /// cast each time.
        /// </summary>
        public static readonly ItemData LightOrb = new GearData { Name = "light orb", ItemType = ItemType.Gear, LightBrightFeet = 20, LightDimFeet = 40 };

        /// <summary>
        /// The light a member carries: a light in a hand (a lit torch in the off hand), else the light cantrip's orb if
        /// they know it and have it on, or null.
        /// </summary>
        public static ItemData HeldLight(PartyMember member)
        {
            var equipment = member.Inventory.Equipment;
            var held = new[] { equipment.OffHand?.Item, equipment.MainHand?.Item }.FirstOrDefault(i => i != null && i.LightBrightFeet > 0);
            return held ?? (member.LightOrbOn && KnowsLightCantrip(member) ? LightOrb : null);
        }

        /// <summary>Whether the member can cast the light cantrip today (and so gets the sheet's toggle).</summary>
        public static bool KnowsLightCantrip(PartyMember member) => member.Spells != null && member.Spells.Cantrips().Contains(LightSpellId);

        private static Vision Parse(string vision, Vision fallback)
        {
            switch (vision)
            {
                case "low-light": return Vision.LowLight;
                case "darkvision": return Vision.Darkvision;
                case "normal": return Vision.Normal;
                default: return fallback;
            }
        }
    }
}
