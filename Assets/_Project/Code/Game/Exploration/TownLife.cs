using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Story;

namespace Crpg.Game.Exploration
{
    /// <summary>The broad part of the day, for routines, lighting and lit windows.</summary>
    public enum DayPhase
    {
        Night,
        Dawn,
        Day,
        Dusk,
    }

    /// <summary>
    /// V-1: the time of day on the party clock (minute 0 is midnight on day 1). Dawn runs 05:00–07:00, day 07:00–18:00,
    /// dusk 18:00–21:00, night 21:00–05:00. <see cref="Daylight"/> blends smoothly for the lighting.
    /// </summary>
    public static class TimeOfDay
    {
        public const int DawnStarts = 5;
        public const int DayStarts = 7;
        public const int DuskStarts = 18;
        public const int NightStarts = 21;

        public static int MinuteOfDay(long clockMinutes) => (int)(((clockMinutes % PartyClock.MinutesPerDay) + PartyClock.MinutesPerDay) % PartyClock.MinutesPerDay);

        public static double HourOfDay(long clockMinutes) => MinuteOfDay(clockMinutes) / 60.0;

        public static DayPhase Phase(long clockMinutes)
        {
            var hour = HourOfDay(clockMinutes);
            return hour < DawnStarts || hour >= NightStarts ? DayPhase.Night
                : hour < DayStarts ? DayPhase.Dawn
                : hour < DuskStarts ? DayPhase.Day
                : DayPhase.Dusk;
        }

        /// <summary>1 in full day, 0 at night, ramping through dawn and dusk.</summary>
        public static double Daylight(long clockMinutes)
        {
            var hour = HourOfDay(clockMinutes);
            if (hour >= DayStarts && hour < DuskStarts)
            {
                return 1;
            }

            if (hour >= DawnStarts && hour < DayStarts)
            {
                return (hour - DawnStarts) / (DayStarts - DawnStarts);
            }

            if (hour >= DuskStarts && hour < NightStarts)
            {
                return 1 - ((hour - DuskStarts) / (NightStarts - DuskStarts));
            }

            return 0;
        }

        /// <summary>How far into dusk or dawn (0–1, peaking mid-way): the warm low-sun color.</summary>
        public static double Twilight(long clockMinutes)
        {
            var daylight = Daylight(clockMinutes);
            return daylight > 0 && daylight < 1 ? 1 - Math.Abs((daylight * 2) - 1) : 0;
        }

        /// <summary>Windows and street lamps: lit from dusk until dawn ends.</summary>
        public static bool LampsLit(long clockMinutes) => Phase(clockMinutes) != DayPhase.Day;

        /// <summary>Minutes to move the clock on to reach the next given hour (0–23); a whole day if it's that hour now.</summary>
        public static int MinutesUntilHour(long clockMinutes, int hour)
        {
            var target = hour * 60;
            var now = MinuteOfDay(clockMinutes);
            var wait = target - now;
            return wait <= 0 ? wait + PartyClock.MinutesPerDay : wait;
        }
    }

    /// <summary>V-1: which slot of a routine applies at a time of day (null: at home, out of sight).</summary>
    public static class Routines
    {
        public static RoutineSlotData SlotAt(RoutineData routine, long clockMinutes)
        {
            var hour = TimeOfDay.HourOfDay(clockMinutes);
            return routine?.Slots.FirstOrDefault(s => Covers(s, hour));
        }

        public static bool Covers(RoutineSlotData slot, double hour) =>
            slot.From < slot.To ? hour >= slot.From && hour < slot.To : hour >= slot.From || hour < slot.To;

        /// <summary>Out and about (not indoors) at this time.</summary>
        public static bool IsOut(RoutineData routine, long clockMinutes)
        {
            var slot = SlotAt(routine, clockMinutes);
            return slot != null && slot.Activity != RoutineData.Home;
        }
    }

    /// <summary>
    /// V-1: ambient barks. The current sets for an area follow the story flags; each visit to an area hears at most
    /// <see cref="PerVisit"/> lines, none twice in a row.
    /// </summary>
    public sealed class BarkPicker
    {
        public const int PerVisit = 2;

        private readonly HashSet<string> _saidThisVisit = new HashSet<string>();
        private string _area;
        private string _last;

        public int SaidThisVisit => _saidThisVisit.Count;

        /// <summary>The bark sets that apply in an area right now.</summary>
        public static IEnumerable<BarkData> Current(IEnumerable<BarkData> barks, string areaId, PartyState party) =>
            // FF-7: companions' own lines are never the townsfolk's; int flags count when above zero; a dated set fades.
            barks.Where(b => string.IsNullOrEmpty(b.Companion) && (string.IsNullOrEmpty(b.AreaId) || b.AreaId == areaId)
                && b.RequiresFlags.All(f => Crpg.Game.World.NoticeBoard.IsSet(party, f))
                && !b.RequiresNotFlags.Any(f => Crpg.Game.World.NoticeBoard.IsSet(party, f))
                && (string.IsNullOrEmpty(b.DayFlag) || (party.Flags.GetInt(b.DayFlag) > 0 && party.Clock.Day - party.Flags.GetInt(b.DayFlag) < b.FreshDays))
                && (!b.MarkHidden || (party.Standing.GetMarkStage() >= PlayerStanding.MarkVisibleFromStage && party.MarkCoveredByClothes)));

        /// <summary>Entering a new area starts a new visit.</summary>
        public void Enter(string areaId)
        {
            if (areaId == _area)
            {
                return;
            }

            _area = areaId;
            _saidThisVisit.Clear();
        }

        /// <summary>A line to overhear now, or null when this visit has heard enough or nothing applies.</summary>
        public string Next(IEnumerable<BarkData> barks, PartyState party, Func<int, int> random)
        {
            if (_saidThisVisit.Count >= PerVisit)
            {
                return null;
            }

            var lines = Current(barks, _area, party).SelectMany(b => b.Lines).Distinct()
                .Where(l => l != _last && !_saidThisVisit.Contains(l)).ToList();
            if (lines.Count == 0)
            {
                return null;
            }

            var line = lines[random(lines.Count)];
            _saidThisVisit.Add(line);
            _last = line;
            return line;
        }
    }
}

namespace Crpg.Game.Exploration
{
    /// <summary>
    /// DD-9: two townsfolk talking. The pairs that apply follow the flags and area like bark sets; each plays at most
    /// once per scene visit, so the party never hears the same exchange twice on one walk through town.
    /// </summary>
    public sealed class BarkPairPicker
    {
        private readonly HashSet<string> _played = new HashSet<string>();

        public static IEnumerable<BarkPairData> Current(IEnumerable<BarkPairData> pairs, string areaId, PartyState party) =>
            pairs.Where(p => (string.IsNullOrEmpty(p.AreaId) || p.AreaId == areaId)
                && p.RequiresFlags.All(f => party.Flags.GetBool(f))
                && !p.RequiresNotFlags.Any(f => party.Flags.GetBool(f)));

        /// <summary>A pair to overhear now, or null when none is left. Picking marks it played.</summary>
        public BarkPairData Next(IEnumerable<BarkPairData> pairs, string areaId, PartyState party, System.Func<int, int> random)
        {
            var left = Current(pairs, areaId, party).Where(p => !_played.Contains(p.Id)).ToList();
            if (left.Count == 0)
            {
                return null;
            }

            var pair = left[random(left.Count)];
            _played.Add(pair.Id);
            return pair;
        }
    }
}
