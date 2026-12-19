using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Characters.Looks
{
    /// <summary>
    /// HH-9/HH-13: everything a body builder needs to dress one look, worked out without UMA so it can be tested on its
    /// own: the UMA race, the wardrobe recipes (underclothes first, always), the DNA values and the shared colors. The
    /// UMA layer only copies this into an avatar definition.
    /// </summary>
    public sealed class LookRecipe
    {
        /// <summary>UMA's shared color names.</summary>
        public const string SkinColor = "Skin";
        public const string HairColor = "Hair";
        public const string EyesColor = "Eyes";
        public const string BrowsColor = "Brows";

        public string Race { get; private set; }

        /// <summary>The body type uses the second set of animation clips (the female override controller).</summary>
        public bool FemaleClips { get; private set; }

        /// <summary>Standing height in metres.</summary>
        public float Height { get; private set; }

        /// <summary>Wardrobe recipe names; the underclothes come first and are never left out (teen rating).</summary>
        public IReadOnlyList<string> Wardrobe { get; private set; }

        /// <summary>The underclothes' recipes alone, so a builder can check they made it onto the body.</summary>
        public IReadOnlyList<string> Underclothes { get; private set; }

        /// <summary>UMA DNA name to value 0..1.</summary>
        public IReadOnlyDictionary<string, float> Dna { get; private set; }

        /// <summary>UMA shared color name to "#rrggbb".</summary>
        public IReadOnlyDictionary<string, string> Colors { get; private set; }

        /// <summary>The full look this was made from (every field set).</summary>
        public AppearanceLookData Look { get; private set; }

        /// <summary>
        /// The recipe for a look, worn with the outfit for an armour category ("none" for no armour). Null when the
        /// look's ancestry has no profile (the caller keeps its stand-in figure).
        /// </summary>
        public static LookRecipe For(LookBook book, AppearanceLookData look, string armorCategory = LookBook.NoArmor)
        {
            var profile = book.ProfileFor(look?.Ancestry);
            if (profile == null || profile.BodyTypes.Count == 0)
            {
                return null;
            }

            var full = LookGenerator.Complete(book, look);
            var body = profile.BodyType(full.BodyType) ?? profile.BodyTypes[0];
            var underclothes = book.UnderclothesFor(body.Id)?.RecipesFor(body.Id).ToList() ?? new List<string>();
            var wardrobe = new List<string>(underclothes);
            var outfit = book.OutfitFor(armorCategory, body.Id);
            if (outfit != null)
            {
                wardrobe.AddRange(outfit.RecipesFor(body.Id));
            }

            AddPiece(book, wardrobe, full.Hair, body.Id);
            AddPiece(book, wardrobe, full.Beard, body.Id);
            AddPiece(book, wardrobe, full.Brows, body.Id);
            var age = book.Look(full.Age);
            var faceMark = full.Marks.Select(book.Look).FirstOrDefault(LookGenerator.IsFaceMark);
            if (faceMark != null)
            {
                // Scars and freckles are whole-face textures, so they take the age's face slot; age still shows in DNA and hair.
                AddPiece(book, wardrobe, faceMark.Id, body.Id);
            }
            else if (age != null)
            {
                wardrobe.AddRange(age.RecipesFor(body.Id));
            }

            foreach (var ink in full.Marks.Select(book.Look).Where(m => m != null && !LookGenerator.IsFaceMark(m) && book.Available(m)))
            {
                wardrobe.AddRange(ink.RecipesFor(body.Id));
            }

            var dna = new Dictionary<string, float>(StringComparer.Ordinal);
            foreach (var slider in book.Sliders)
            {
                var value = full.Sliders.TryGetValue(slider.Id, out var v) ? v : slider.Default;
                foreach (var target in slider.Dna)
                {
                    dna[target.Name] = target.Invert ? 1f - value : value;
                }
            }

            if (age?.DnaOffsets != null)
            {
                foreach (var offset in age.DnaOffsets)
                {
                    dna[offset.Key] = LookBook.Clamp((dna.TryGetValue(offset.Key, out var d) ? d : 0.5f) + offset.Value, 0f, 1f);
                }
            }

            var height = full.Sliders.TryGetValue(LookData.HeightSlider, out var h) ? h : 0.5f;
            var hair = Grey(full.HairColor, age?.HairGrey ?? 0f);
            var colors = new Dictionary<string, string>(StringComparer.Ordinal);
            Put(colors, SkinColor, full.Skin);
            Put(colors, HairColor, hair);
            Put(colors, BrowsColor, hair ?? full.Skin);
            Put(colors, EyesColor, full.EyeColor);
            return new LookRecipe
            {
                Race = body.UmaRace,
                FemaleClips = body.FemaleClips,
                Height = body.HeightMin + ((body.HeightMax - body.HeightMin) * height),
                Wardrobe = wardrobe.Distinct().ToList(),
                Underclothes = underclothes,
                Dna = dna,
                Colors = colors,
                Look = full,
            };
        }

        /// <summary>The standing height of a look in metres (the middle of the range for an unset slider).</summary>
        public static float HeightOf(LookBook book, AppearanceLookData look)
        {
            var profile = book.ProfileFor(look?.Ancestry);
            var body = profile?.BodyType(look.BodyType) ?? profile?.BodyTypes.FirstOrDefault();
            if (body == null)
            {
                return 1.8f;
            }

            var t = look.Sliders != null && look.Sliders.TryGetValue(LookData.HeightSlider, out var h) ? h : 0.5f;
            return body.HeightMin + ((body.HeightMax - body.HeightMin) * t);
        }

        private static void AddPiece(LookBook book, List<string> wardrobe, string id, string bodyType)
        {
            var piece = id == null || id == AppearanceLookData.None ? null : book.Look(id);
            if (piece != null && book.Available(piece))
            {
                wardrobe.AddRange(piece.RecipesFor(bodyType));
            }
        }

        private static void Put(Dictionary<string, string> colors, string name, string hex)
        {
            if (!string.IsNullOrEmpty(hex))
            {
                colors[name] = hex;
            }
        }

        /// <summary>Mixes a hair color toward grey for age.</summary>
        internal static string Grey(string hex, float amount)
        {
            if (hex == null || amount <= 0f || hex.Length != 7
                || !int.TryParse(hex.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
            {
                return hex;
            }

            int Mix(int channel) => (int)Math.Round(channel + ((0xa0 - channel) * amount));
            var r = Mix((value >> 16) & 0xff);
            var g = Mix((value >> 8) & 0xff);
            var b = Mix(value & 0xff);
            return "#" + r.ToString("x2", CultureInfo.InvariantCulture) + g.ToString("x2", CultureInfo.InvariantCulture) + b.ToString("x2", CultureInfo.InvariantCulture);
        }
    }
}
