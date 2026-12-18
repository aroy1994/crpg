using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Exploration;
using Crpg.Game.Party;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Sneaking
{
    /// <summary>What came of a pickpocket or a break-in attempt.</summary>
    public sealed class CrimeResult
    {
        /// <summary>Someone saw or heard it (the owner, an onlooker, a woken household).</summary>
        public bool Caught { get; set; }

        /// <summary>It worked (the purse is taken; the door is open).</summary>
        public bool Done { get; set; }

        public int Copper { get; set; }

        /// <summary>What the log shows.</summary>
        public string Text { get; set; }
    }

    /// <summary>
    /// GG-3: crime in town by the Player Core rules. Picking a pocket is Steal: a Thievery check against the bearer's
    /// Perception DC (+5 for a purse kept close), which also has to beat the Perception DC of everyone else watching;
    /// it fails outright against someone on guard. Breaking into a home at night is Pick a Lock on its door; every
    /// attempt is a sound the sleeping household may wake to (Perception with the sleep penalty against the picker's
    /// Stealth DC, or the noise DC for a fumbled attempt). Still no jail (owner): a crime that is caught costs standing
    /// through the DD-5 theft rules, and the sergeant comes for repeat offenders.
    /// </summary>
    public static class Crime
    {
        public const string PickpocketKind = "pickpocket";
        public const string BreakInKind = "break-in";

        public static readonly string ThieveryId = StandardStatistics.SkillId("thievery");

        /// <summary>
        /// Picks <paramref name="victimId"/>'s pocket. <paramref name="victimPerception"/> is their Perception;
        /// <paramref name="onlookerDcs"/> the Perception DCs of others who can see the thief (in view, in range, by the
        /// GG-0 senses). <paramref name="onGuard"/>: the victim has noticed something (any state but unaware).
        /// </summary>
        public static CrimeResult Pickpocket(PartyState party, PartyMember thief, string victimId, StatisticValue victimPerception, IEnumerable<int> onlookerDcs, bool onGuard, StealthSettingsData settings, IDiceRoller roller)
        {
            var day = party.Clock.Day;
            if (party.Thefts.DidToday(PickpocketKind, victimId, day))
            {
                return new CrimeResult { Text = "Their purse is already lighter; there's nothing more to take today." };
            }

            party.Thefts.MarkDone(PickpocketKind, victimId, day);
            if (onGuard)
            {
                return new CrimeResult { Caught = true, Text = $"{thief.Name} reaches for the purse, but they're on their guard." };
            }

            var dc = victimPerception.Dc + settings.PickpocketPocketBonus;
            var check = thief.Character.GetStatistic(ThieveryId).Roll(roller, dc);
            var roll = $"Thievery {check.Total} vs DC {dc}";
            var seenBy = (onlookerDcs ?? Enumerable.Empty<int>()).Count(o => check.Total < o);
            if (!check.Degree.IsSuccess())
            {
                return new CrimeResult { Caught = true, Text = $"{thief.Name} fumbles for the purse and is caught ({roll})." };
            }

            var copper = settings.PurseCopperMin + roller.Roll(System.Math.Max(1, settings.PurseCopperMax - settings.PurseCopperMin + 1)) - 1;
            party.Purse.Add(copper);
            return new CrimeResult
            {
                Done = true,
                Caught = seenBy > 0,
                Copper = copper,
                Text = seenBy > 0 ? $"{thief.Name} lifts the purse ({roll}), but someone nearby saw it." : $"{thief.Name} lifts the purse unseen ({roll}).",
            };
        }

        /// <summary>The lock on each home's door tonight (progress is kept while the party stays, as with M7 locks).</summary>
        private static readonly Dictionary<string, LockState> Doors = new Dictionary<string, LockState>();

        /// <summary>Whether the party broke into this home tonight (its door stays open to them until morning).</summary>
        public static bool BrokenInto(PartyState party, string homeId) => party.Thefts.DidToday(BreakInKind, homeId, NightOf(party));

        /// <summary>A night counts as the day it began (after midnight is still the night before).</summary>
        public static long NightOf(PartyState party) => TimeOfDay.HourOfDay(party.Clock.Minutes) < 12 ? party.Clock.Day - 1 : party.Clock.Day;

        /// <summary>
        /// One Pick a Lock attempt on a barred home's door. <paramref name="householdPerception"/> is the household's
        /// Perception (they sleep: the sleep penalty applies).
        /// </summary>
        public static CrimeResult BreakIn(PartyState party, PartyMember picker, string homeId, StatisticValue householdPerception, StealthSettingsData stealth, ExplorationSettingsData exploration, IDiceRoller roller)
        {
            var key = homeId + "|" + NightOf(party);
            if (!Doors.TryGetValue(key, out var door))
            {
                door = new LockState(stealth.HomeLockGrade);
                Doors[key] = door;
            }

            var progress = door.Progress;
            var text = Locks.PickALock(picker, door, exploration, roller);
            var fumbled = door.Progress == progress && !door.IsOpen;
            var result = new CrimeResult { Text = text };

            // The household may wake to it: a quiet attempt against the picker's Stealth DC, a fumble against the noise DC.
            var stealthDc = picker.Character.GetStatistic(Stealth.StealthId).Dc;
            var dc = (fumbled ? stealth.WalkNoiseDc : stealthDc) - stealth.SleepPerceptionPenalty;
            var heard = householdPerception != null && Stealth.Resolve(roller.Roll(20), householdPerception, dc, 0).IsSuccess();
            if (heard)
            {
                result.Caught = true;
                result.Text += " Inside, someone stirs.";
                return result;
            }

            if (door.IsOpen)
            {
                result.Done = true;
                party.Thefts.MarkDone(BreakInKind, homeId, NightOf(party));
                Doors.Remove(key);
            }

            return result;
        }

        /// <summary>Tests and a new game: forget half-picked doors.</summary>
        public static void Forget() => Doors.Clear();
    }
}
