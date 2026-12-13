using System.Collections.Generic;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// V-4: a one-line tip for the loading screen between scenes. A tip can wait for a story flag, so it never gives
    /// away something the player hasn't met yet.
    /// </summary>
    public sealed class TipData : ContentItem
    {
        /// <summary>The tip, one short line in plain words.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Text { get; set; }

        /// <summary>Optional: a bool story flag that must be set before this tip can show.</summary>
        public string AfterFlag { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            if (Checks.IsBlank(Text))
            {
                yield return "text is required";
            }
            else if (Text.Split(' ').Length > 30)
            {
                yield return "text should be under 30 words";
            }
        }
    }
}
