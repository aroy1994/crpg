namespace Crpg.Game.Text
{
    /// <summary>
    /// X-5 (W-3): names that begin with a small "the" ("the brood-mother") read right inside a sentence, but a line or a
    /// panel that starts with one starts with a capital, and a turn-order tile shows the name without its "the".
    /// </summary>
    public static class Sentences
    {
        /// <summary>The text with its first letter capitalized; leading rich-text tags ("&lt;b&gt;") are stepped over.</summary>
        public static string Start(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }

            var i = 0;
            while (i < text.Length && text[i] == '<')
            {
                var close = text.IndexOf('>', i);
                if (close < 0)
                {
                    break;
                }

                i = close + 1;
            }

            if (i >= text.Length || !char.IsLower(text[i]))
            {
                return text;
            }

            return text.Substring(0, i) + char.ToUpperInvariant(text[i]) + text.Substring(i + 1);
        }

        /// <summary>A name as a label on its own: without a leading "the ", and capitalized ("Brood-mother").</summary>
        public static string Label(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return name;
            }

            var bare = name.StartsWith("the ", System.StringComparison.OrdinalIgnoreCase) && name.Length > 4 ? name.Substring(4) : name;
            return Start(bare);
        }
    }
}
