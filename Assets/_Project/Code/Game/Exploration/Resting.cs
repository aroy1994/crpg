using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Rules.Dice;

namespace Crpg.Game.Exploration
{
    /// <summary>What happened when the party tried to rest.</summary>
    public sealed class RestOutcome
    {
        public bool Completed { get; set; }

        /// <summary>Why the party couldn't rest at all (hostiles about, not allowed here), or null.</summary>
        public string WhyNot { get; set; }

        /// <summary>The encounter that interrupted the rest, or null.</summary>
        public string InterruptedBy { get; set; }

        public List<string> Lines { get; } = new List<string>();
    }

    /// <summary>
    /// Resting in an area (M7): allowed only out of danger and where the area allows it; in an area with an interrupt
    /// chance one roll decides whether an encounter interrupts it (the rest doesn't complete). A completed rest is
    /// <see cref="PartyCare.Rest"/>: 8 hours, HP and conditions by the Player Core rules, spells, items and hero points.
    /// No rations or supplies (PM default; the exploration settings have a switch for later).
    /// </summary>
    public static class Resting
    {
        /// <summary>Interrupt rolls use a d100: an interruption happens on a roll at or under chance × 100.</summary>
        public const int InterruptDie = 100;

        public static string WhyCantRest(AreaData area, bool hostilesAware, bool inCombat)
        {
            if (inCombat)
            {
                return "You can't rest during a fight.";
            }

            if (hostilesAware)
            {
                return "You can't rest with enemies nearby.";
            }

            if (area != null && !area.RestAllowed)
            {
                return $"It isn't safe to rest in {area.Name}.";
            }

            return null;
        }

        public static RestOutcome Rest(PartyState party, AreaData area, bool hostilesAware, bool inCombat, IDiceRoller roller)
        {
            var outcome = new RestOutcome { WhyNot = WhyCantRest(area, hostilesAware, inCombat) };
            if (outcome.WhyNot != null)
            {
                return outcome;
            }

            var chance = area?.RestInterruptChance ?? 0;
            if (chance > 0 && area.InterruptEncounters.Count > 0)
            {
                var roll = roller.Roll(InterruptDie);
                if (roll <= chance * InterruptDie)
                {
                    outcome.InterruptedBy = area.InterruptEncounters[(roller.Roll(area.InterruptEncounters.Count)) - 1];
                    outcome.Lines.Add("Something stirs in the dark: the rest is interrupted!");
                    return outcome;
                }
            }

            var lines = PartyCare.Rest(party);
            outcome.Lines.AddRange(lines);
            outcome.Completed = party.Clock.LastRestStarted.HasValue && !lines.Any(l => l.StartsWith(PartyCare.TooSoonPrefix));
            return outcome;
        }
    }
}
