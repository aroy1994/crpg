using System.Collections.Generic;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// QB-8: a line of lore for the loading screen, under the place name: one short line about the valley, its people or
    /// its past, in the narrator's voice. Like a tip, it can wait for a story flag so it never gives anything away early.
    /// </summary>
    public sealed class LoreLineData : ContentItem
    {
        /// <summary>The line, under 30 words, with no ": " (bark rule: a colon and space reads as a speaker's name).</summary>
        [JsonProperty(Required = Required.Always)]
        public string Text { get; set; }

        /// <summary>Optional: a bool story flag that must be set before this line can show.</summary>
        public string AfterFlag { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            if (Checks.IsBlank(Text))
            {
                yield return "text is required";
                yield break;
            }

            if (Text.Split(' ').Length > 30)
            {
                yield return "text should be under 30 words";
            }

            if (Text.Contains(": "))
            {
                yield return "text must not contain \": \" (it reads as a speaker's name)";
            }
        }
    }
}
