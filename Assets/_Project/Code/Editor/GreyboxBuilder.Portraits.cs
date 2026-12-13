using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Content;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// V-2: a person with portrait data (<c>portrait.*</c>) looks the same in the town as in their portrait: the scene
    /// builders and the portrait renderer both dress them from that data.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        private static List<PortraitData> _portraits;

        /// <summary>The portrait whose name or speaker names match a scene person's name; null if none.</summary>
        public static PortraitData PortraitFor(string name)
        {
            _portraits ??= ContentLoader.LoadFolder(ContentSource.DataRoot).Registry.OfType<PortraitData>().ToList();
            return _portraits.FirstOrDefault(p => p.Name == name || p.Speakers.Contains(name));
        }

        /// <summary>
        /// The Polytope parts and mask colors for a portrait figure. The pack's masks (found by rendering): a plain
        /// shirt is CLOTH3, the armour's sleeves CLOTH2, collars and piping CLOTH1, the travelling tunic's body LEATHER1
        /// and its sleeves LEATHER2 (LEATHER1 is also belts and straps, so it only takes the cloth color on the tunic).
        /// </summary>
        public static (bool female, string[] parts, Dictionary<string, Color> colors, float scale) LookOf(PortraitFigureData look)
        {
            var colors = new Dictionary<string, Color>
            {
                ["_LEATHER1COLOR"] = new Color(0.35f, 0.24f, 0.15f),
                ["_LEATHER3COLOR"] = new Color(0.17f, 0.1f, 0.06f),
            };
            void Set(string hex, params string[] keys)
            {
                if (ColorUtility.TryParseHtmlString(hex ?? string.Empty, out var c))
                {
                    foreach (var key in keys)
                    {
                        colors[key] = c;
                    }
                }
            }

            Set(look.Cloth, "_CLOTH2COLOR", "_CLOTH3COLOR", "_LEATHER2COLOR");
            Set(look.Trim, "_CLOTH1COLOR");
            Set(look.Metal, "_METAL1COLOR");
            Set(look.Hair, "_HAIRCOLOR");
            Set(look.Skin, "_SKINCOLOR");
            if (colors.TryGetValue("_METAL1COLOR", out var metal))
            {
                colors["_METAL2COLOR"] = metal * 0.85f;
                colors["_METAL3COLOR"] = metal * 0.7f;
            }

            var parts = look.Parts != null && look.Parts.Count > 0 ? look.Parts.ToArray() : OutfitParts(look.Outfit);
            if (parts.Contains("05_C_body") && colors.TryGetValue("_LEATHER2COLOR", out var tunic))
            {
                colors["_LEATHER1COLOR"] = tunic * 0.8f;
            }

            return (look.Female, parts, colors, (float)look.Scale);
        }
    }
}
