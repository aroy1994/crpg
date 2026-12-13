using System.Collections.Generic;
using Crpg.Rules.Checks;

namespace Crpg.Game.Dialogue
{
    /// <summary>
    /// What conversations remember, saved in the save's "dialogue" section: Yarn's variables (including the visit
    /// counts Yarn keeps for each node) and every dialogue check attempted, which makes failures final (D-2).
    /// </summary>
    public sealed class DialogueState
    {
        /// <summary>Yarn variables by name ("$asked_about_toll"): true/false, numbers or text.</summary>
        public Dictionary<string, object> Variables { get; set; } = new Dictionary<string, object>();

        /// <summary>Check attempts by the option's line ID.</summary>
        public Dictionary<string, CheckAttempt> Checks { get; set; } = new Dictionary<string, CheckAttempt>();

        /// <summary>Recent check rolls in words, newest last (for the debug log and later recaps).</summary>
        public List<string> Log { get; set; } = new List<string>();
    }

    /// <summary>One dialogue check that was rolled.</summary>
    public sealed class CheckAttempt
    {
        public string LineId { get; set; }

        /// <summary>Skill statistic ID ("skill.diplomacy").</summary>
        public string Skill { get; set; }

        public int Dc { get; set; }

        /// <summary>Build ID of who rolled.</summary>
        public string RolledBy { get; set; }

        /// <summary>Their skill modifier when they rolled (a retry needs a higher one).</summary>
        public int Modifier { get; set; }

        public int NaturalRoll { get; set; }

        public int Total { get; set; }

        public DegreeOfSuccess Degree { get; set; }

        public bool Succeeded => Degree >= DegreeOfSuccess.Success;

        /// <summary>This result is a hero point reroll (only one is allowed per check: it's a fortune effect).</summary>
        public bool HeroPointReroll { get; set; }

        /// <summary>4c-2: this result is the Mark's Second Chance (also a fortune effect, so no hero point after it).</summary>
        public bool SecondChance { get; set; }
    }
}
