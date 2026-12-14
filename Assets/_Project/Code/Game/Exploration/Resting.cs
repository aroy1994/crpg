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
                // Z-4: a place can say why in its own words (the chapel is an infirmary, not a danger).
                return string.IsNullOrWhiteSpace(area.RestRefusal) ? $"It isn't safe to rest in {area.Name}." : area.RestRefusal;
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

        private static readonly string[] NumberWords =
        {
            "Zero", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten", "Eleven", "Twelve",
        };

        /// <summary>Z-4 (R5-20): the line shown over the dark screen after a rest: "Eight hours pass."</summary>
        public static string PassedMessage(int minutes = PartyCare.RestMinutes)
        {
            var hours = minutes / 60;
            if (hours == 1)
            {
                return "An hour passes.";
            }

            return hours >= 0 && hours < NumberWords.Length ? $"{NumberWords[hours]} hours pass." : $"{hours} hours pass.";
        }

        /// <summary>The line for this rest, or null when no time passed (not allowed, interrupted, rested too recently).</summary>
        public static string PassedMessage(RestOutcome outcome) => outcome != null && outcome.Completed ? PassedMessage() : null;
    }

    /// <summary>
    /// Z-4 (R5-20): the timing of a rest on screen. The screen fades to black, the rest happens while nothing can be
    /// seen, the line ("Eight hours pass.") holds for a moment, and the screen fades back in. Plain logic: the HUD
    /// ticks it with real seconds and draws <see cref="Darkness"/> and <see cref="Message"/>.
    /// </summary>
    public sealed class RestFade
    {
        public const float FadeSeconds = 0.6f;
        public const float HoldSeconds = 1.5f;

        private enum Step
        {
            Idle,
            Out,
            Hold,
            In,
        }

        private Step _step = Step.Idle;
        private float _time;
        private float _hold;

        public bool IsRunning => _step != Step.Idle;

        /// <summary>0 clear to 1 black.</summary>
        public float Darkness =>
            _step == Step.Out ? Clamp(_time / FadeSeconds)
            : _step == Step.Hold ? 1f
            : _step == Step.In ? 1f - Clamp(_time / FadeSeconds)
            : 0f;

        /// <summary>The line over the black screen (empty while fading out, or when the rest didn't happen).</summary>
        public string Message { get; private set; } = string.Empty;

        /// <summary>Starts the fade out. Does nothing while a rest is already on screen.</summary>
        public bool Begin()
        {
            if (IsRunning)
            {
                return false;
            }

            _step = Step.Out;
            _time = 0f;
            Message = string.Empty;
            return true;
        }

        /// <summary>
        /// Moves time on. Returns true exactly once, when the screen has gone black: the caller rests the party then
        /// and reports the result with <see cref="Rested"/>.
        /// </summary>
        public bool Tick(float seconds)
        {
            if (_step == Step.Idle)
            {
                return false;
            }

            _time += seconds;
            switch (_step)
            {
                case Step.Out when _time >= FadeSeconds:
                    _step = Step.Hold;
                    _time = 0f;
                    _hold = 0f;
                    return true;
                case Step.Hold when _time >= _hold:
                    _step = Step.In;
                    _time = 0f;
                    break;
                case Step.In when _time >= FadeSeconds:
                    _step = Step.Idle;
                    Message = string.Empty;
                    break;
            }

            return false;
        }

        /// <summary>What to show over the black screen; null or empty (no rest happened) fades straight back in.</summary>
        public void Rested(string message)
        {
            Message = message ?? string.Empty;
            _hold = Message.Length > 0 ? HoldSeconds : 0f;
        }

        private static float Clamp(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
