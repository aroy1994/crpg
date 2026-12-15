using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Story
{
    /// <summary>
    /// BB-8: counts how often the player takes or turns down what the Mark offers. Nothing reads the two counters yet;
    /// they are seeds for later releases. An offer is a dialogue choice labelled "[The Mark]" or "[Accept the Mark's
    /// gift]" (the labels every Mark choice already carries), a Second Chance, or a Cold Surge.
    /// </summary>
    public static class MarkOffers
    {
        public const string AcceptedFlag = "flag.mark-offers-accepted";
        public const string RefusedFlag = "flag.mark-offers-refused";

        private static readonly string[] Labels = { "[The Mark]", "[Accept the Mark's gift]" };

        /// <summary>Is this choice's text one of the Mark's offers?</summary>
        public static bool IsOffer(string optionText) =>
            optionText != null && Labels.Any(label => optionText.TrimStart().StartsWith(label, StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// What picking <paramref name="picked"/> from these choices means: true = an offer taken, false = an offer
        /// on the table turned down, null = no offer was among the choices.
        /// </summary>
        public static bool? Answer(IEnumerable<string> choices, string picked)
        {
            if (IsOffer(picked))
            {
                return true;
            }

            return choices != null && choices.Any(IsOffer) ? false : (bool?)null;
        }

        /// <summary>Adds one to the counter for an offer taken or turned down.</summary>
        public static void Record(StoryFlags flags, bool accepted)
        {
            if (flags == null)
            {
                return;
            }

            var id = accepted ? AcceptedFlag : RefusedFlag;
            // A game with only a test pack loaded may not declare the counters; counting must never stop a conversation.
            if (flags.IsDeclared(id))
            {
                flags.Set(id, flags.GetInt(id) + 1);
            }
        }
    }
}
