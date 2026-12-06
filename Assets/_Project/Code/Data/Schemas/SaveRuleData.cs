using System.Collections.Generic;

namespace Crpg.Data
{
    /// <summary>
    /// A-4: a rule about saves against effects with certain traits, from a feat or an elixir: a bonus (Antidote: +2 item
    /// to Fortitude against poisons), a success that counts as a critical success (Forlorn against emotion), a whole
    /// degree better (Unwavering Mien against sleep), or shorter mental effects.
    /// </summary>
    public sealed class SaveRuleData
    {
        /// <summary>The effect needs one of these traits (trait.emotion, trait.poison...).</summary>
        public List<string> Traits { get; set; } = new List<string>();

        /// <summary>
        /// Only these spells, when the traits alone can't say it (Haughty Obstinacy: mental spells that take control of
        /// your actions, such as Command). Empty for any effect with the traits.
        /// </summary>
        public List<string> Spells { get; set; } = new List<string>();

        /// <summary>Only this save (fortitude, reflex, will); null for any.</summary>
        public string Save { get; set; }

        public int Bonus { get; set; }

        /// <summary>item, status or circumstance.</summary>
        public string BonusType { get; set; } = "circumstance";

        /// <summary>A success is a critical success instead.</summary>
        public bool SuccessIsCritical { get; set; }

        /// <summary>Degrees better than rolled (Unwavering Mien against sleep: 1).</summary>
        public int DegreeStep { get; set; }

        /// <summary>A mental effect lasting 2 rounds or more lasts this many rounds less (Unwavering Mien: 1).</summary>
        public int MentalDurationReduction { get; set; }
    }
}
