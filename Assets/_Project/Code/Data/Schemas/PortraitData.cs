using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// V-2: a person's portrait. The editor renders it from their in-game figure (head and shoulders, three-quarter
    /// view, painted shader, a key light, a soft painted background in their faction's color) into
    /// Art/Portraits/Resources/Portraits/&lt;id&gt;.png; the game shows it wherever that person speaks or appears.
    /// </summary>
    public sealed class PortraitData : ContentItem
    {
        /// <summary>The names this person speaks under in dialogue ("Inquisitor Rook", "Rook").</summary>
        public List<string> Speakers { get; set; } = new List<string>();

        /// <summary>The individual (standing) this portrait belongs to, if any.</summary>
        public string IndividualId { get; set; }

        /// <summary>The companion this portrait belongs to, if any.</summary>
        public string CompanionId { get; set; }

        /// <summary>The painted background's color, "#RRGGBB" (the faction's color from heraldry-and-symbols.md).</summary>
        public string Background { get; set; }

        public PortraitFigureData Figure { get; set; } = new PortraitFigureData();

        public override IEnumerable<string> CheckFields()
        {
            if (Speakers.Count == 0 || Speakers.Any(string.IsNullOrWhiteSpace))
            {
                yield return "a portrait needs the speaker names it shows for, none blank";
            }

            if (!IsHex(Background))
            {
                yield return $"background \"{Background}\" is not a #RRGGBB color";
            }

            if (Figure == null)
            {
                yield return "a portrait needs a figure";
                yield break;
            }

            if (!PortraitFigureData.Outfits.Contains(Figure.Outfit) && (Figure.Parts == null || Figure.Parts.Count == 0))
            {
                yield return $"outfit \"{Figure.Outfit}\" is unknown and no parts are listed";
            }

            foreach (var (field, value) in new[] { ("cloth", Figure.Cloth), ("trim", Figure.Trim), ("metal", Figure.Metal), ("hair", Figure.Hair), ("skin", Figure.Skin) })
            {
                if (!string.IsNullOrEmpty(value) && !IsHex(value))
                {
                    yield return $"{field} \"{value}\" is not a #RRGGBB color";
                }
            }

            if (Figure.Scale <= 0.3 || Figure.Scale > 1.5)
            {
                yield return "figure scale should be between 0.3 and 1.5";
            }

            if (Figure.Breadth < 0.7 || Figure.Breadth > 1.6)
            {
                yield return "figure breadth should be between 0.7 and 1.6";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            if (!string.IsNullOrEmpty(IndividualId))
            {
                yield return new ContentReference("individualId", IndividualId, typeof(IndividualData));
            }

            if (!string.IsNullOrEmpty(CompanionId))
            {
                yield return new ContentReference("companionId", CompanionId, typeof(CompanionData));
            }
        }

        public static bool IsHex(string value) =>
            value != null && value.Length == 7 && value[0] == '#' && value.Skip(1).All(c => "0123456789abcdefABCDEF".IndexOf(c) >= 0);
    }

    /// <summary>The figure a portrait is rendered from: a Polytope outfit (or parts) and its colors.</summary>
    public sealed class PortraitFigureData
    {
        public static readonly IReadOnlyCollection<string> Outfits = new[] { "plain", "clean-shaven", "armored", "woman-travelling" };

        public bool Female { get; set; }

        /// <summary>One of <see cref="Outfits"/>, the same outfits the town builder uses.</summary>
        public string Outfit { get; set; }

        /// <summary>Exact Polytope parts, in place of the outfit (Wren's cape, Vance's robe).</summary>
        public List<string> Parts { get; set; } = new List<string>();

        public string Cloth { get; set; }

        public string Trim { get; set; }

        public string Metal { get; set; }

        public string Hair { get; set; }

        public string Skin { get; set; }

        /// <summary>0.75 a dwarf, about 0.6 a halfling.</summary>
        public double Scale { get; set; } = 1;

        /// <summary>X-2: width and depth against height (1 = as tall as wide as a human; about 1.25 a dwarf: shorter and broader).</summary>
        public double Breadth { get; set; } = 1;
    }
}
