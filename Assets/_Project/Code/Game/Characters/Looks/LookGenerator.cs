using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Characters.Looks
{
    /// <summary>
    /// HH-10/HH-11: makes, randomises, completes and fits looks, always inside the ancestry's profile: its body types,
    /// slider ranges, colors and pieces. A look's unset fields (an old save's, a hand-written build's) are filled the
    /// same way every time from its seed, so a default look by ancestry never changes between runs.
    /// </summary>
    public static class LookGenerator
    {
        /// <summary>The non-slider groups Randomise takes, after the slider groups.</summary>
        public const string ColorsGroup = "colors";
        public const string HairGroup = "hair";
        public const string MarksGroup = "marks";
        public const string AgeGroup = "age";

        public static readonly IReadOnlyList<string> RandomGroups =
            LookData.SliderGroups.Concat(new[] { ColorsGroup, HairGroup, MarksGroup, AgeGroup }).ToList();

        /// <summary>At most this many tattoos and paints at once (they layer); scars and freckles are one whole-face texture.</summary>
        public const int MaxInks = 2;

        public const string AdultAge = "look.age.adult";

        /// <summary>
        /// A look with only its ancestry, seed and (if given) body type set: everything else is the seed's default. An
        /// unset body type is also picked by the seed when the look is completed, unless a caller (the pronoun hint
        /// of <see cref="LookResolver"/>) picks it first.
        /// </summary>
        public static AppearanceLookData Default(LookBook book, string ancestryId, int seed, string bodyType = null)
        {
            var profile = book.ProfileFor(ancestryId);
            if (profile == null)
            {
                return null;
            }

            return new AppearanceLookData { Ancestry = ancestryId, BodyType = profile.BodyType(bodyType)?.Id, Seed = seed };
        }

        /// <summary>A copy with every field set: the seed's defaults for anything not chosen yet.</summary>
        public static AppearanceLookData Complete(LookBook book, AppearanceLookData look)
        {
            var profile = book.ProfileFor(look?.Ancestry);
            if (profile == null)
            {
                return look?.Clone();
            }

            var full = look.Clone();
            var seed = full.Seed;
            var body = profile.BodyType(full.BodyType) ?? profile.BodyTypes[Pick(seed, 0, profile.BodyTypes.Count)];
            full.BodyType = body.Id;
            full.Sliders = full.Sliders ?? new Dictionary<string, float>();
            foreach (var slider in book.Sliders)
            {
                var range = book.Range(profile, slider);
                full.Sliders[slider.Id] = full.Sliders.TryGetValue(slider.Id, out var v) ? LookBook.Clamp(v, range.Min, range.Max) : range.Default;
            }

            full.Skin = full.Skin ?? Swatch(profile.SkinTones, seed, 1);
            full.HairColor = full.HairColor ?? Swatch(profile.HairColors, seed, 2);
            full.EyeColor = full.EyeColor ?? Swatch(profile.EyeColors, seed, 3);
            full.Hair = full.Hair ?? PickPiece(book.Options(profile, LookData.Hair, body.Id), seed, 4, 1f);
            full.Beard = full.Beard ?? PickPiece(book.Options(profile, LookData.Beard, body.Id), seed, 5, 0.5f);
            full.Brows = full.Brows ?? PickPiece(book.Options(profile, LookData.Brows, body.Id), seed, 6, 1f);
            full.Marks = full.Marks ?? new List<string>();
            if (full.Age == null)
            {
                var ages = book.Options(profile, LookData.Age, body.Id);
                full.Age = ages.Any(a => a.Id == AdultAge) ? AdultAge : ages.FirstOrDefault()?.Id;
            }

            return full;
        }

        /// <summary>Randomises the whole look (keeping the body type) or one group of it, inside the ancestry's ranges.</summary>
        public static void Randomise(LookBook book, AppearanceLookData look, Random random, string group = null, bool bodyTypeToo = false)
        {
            var profile = book.ProfileFor(look.Ancestry);
            if (profile == null)
            {
                return;
            }

            if (bodyTypeToo)
            {
                look.BodyType = profile.BodyTypes[random.Next(profile.BodyTypes.Count)].Id;
            }

            var full = Complete(book, look);
            CopyInto(full, look);
            foreach (var slider in book.Sliders.Where(s => group == null || s.Group == group))
            {
                look.Sliders[slider.Id] = Around(book.Range(profile, slider), random);
            }

            if (group == null || group == ColorsGroup)
            {
                look.Skin = Swatch(profile.SkinTones, random.Next(), 0) ?? look.Skin;
                look.HairColor = Swatch(profile.HairColors, random.Next(), 0) ?? look.HairColor;
                look.EyeColor = Swatch(profile.EyeColors, random.Next(), 0) ?? look.EyeColor;
            }

            if (group == null || group == HairGroup)
            {
                look.Hair = PickPiece(book.Options(profile, LookData.Hair, look.BodyType), random.Next(), 0, 0.92f);
                look.Beard = PickPiece(book.Options(profile, LookData.Beard, look.BodyType), random.Next(), 0, 0.5f);
                look.Brows = PickPiece(book.Options(profile, LookData.Brows, look.BodyType), random.Next(), 0, 1f);
            }

            if (group == null || group == MarksGroup)
            {
                var marks = book.Options(profile, LookData.Mark, look.BodyType);
                look.Marks = new List<string>();
                var face = marks.Where(IsFaceMark).ToList();
                if (face.Count > 0 && random.NextDouble() < 0.25)
                {
                    look.Marks.Add(face[random.Next(face.Count)].Id);
                }

                var inks = marks.Where(m => !IsFaceMark(m)).ToList();
                if (inks.Count > 0 && random.NextDouble() < 0.2)
                {
                    look.Marks.Add(inks[random.Next(inks.Count)].Id);
                }
            }

            if (group == null || group == AgeGroup)
            {
                var ages = book.Options(profile, LookData.Age, look.BodyType);
                look.Age = ages.Count > 0 ? ages[random.Next(ages.Count)].Id : look.Age;
            }
        }

        /// <summary>
        /// Makes the look one the ancestry allows: a look made for another ancestry starts again from that ancestry's
        /// default (same seed and body type), sliders go back inside its ranges, colors to its nearest swatch, and
        /// pieces it doesn't offer (or the body type can't wear) are dropped. True if anything changed.
        /// </summary>
        public static bool Fit(LookBook book, AppearanceLookData look, string ancestryId)
        {
            var profile = book.ProfileFor(ancestryId);
            if (look == null || profile == null)
            {
                return false;
            }

            var before = look.Key();
            if (look.Ancestry != ancestryId)
            {
                var fresh = Default(book, ancestryId, look.Seed, look.BodyType);
                CopyInto(fresh, look);
                return true;
            }

            // An unset body type stays unset (the seed or the pronoun hint picks it later); the pieces are checked against
            // the one the seed would pick.
            look.BodyType = profile.BodyType(look.BodyType)?.Id;
            var body = profile.BodyType(look.BodyType) ?? profile.BodyTypes[Pick(look.Seed, 0, profile.BodyTypes.Count)];
            var known = new HashSet<string>(book.Sliders.Select(s => s.Id));
            look.Sliders = (look.Sliders ?? new Dictionary<string, float>()).Where(p => known.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value);
            foreach (var slider in book.Sliders)
            {
                if (look.Sliders.TryGetValue(slider.Id, out var v))
                {
                    var range = book.Range(profile, slider);
                    look.Sliders[slider.Id] = LookBook.Clamp(v, range.Min, range.Max);
                }
            }

            look.Skin = Nearest(profile.SkinTones, look.Skin);
            look.HairColor = Nearest(profile.HairColors, look.HairColor);
            look.EyeColor = Nearest(profile.EyeColors, look.EyeColor);
            look.Hair = Allowed(book.Options(profile, LookData.Hair, body.Id), look.Hair);
            look.Beard = Allowed(book.Options(profile, LookData.Beard, body.Id), look.Beard);
            look.Brows = Allowed(book.Options(profile, LookData.Brows, body.Id), look.Brows);
            var ages = book.Options(profile, LookData.Age, body.Id);
            look.Age = look.Age != null && ages.All(a => a.Id != look.Age) ? null : look.Age;
            look.Marks = FitMarks(book.Options(profile, LookData.Mark, body.Id), look.Marks);
            return look.Key() != before;
        }

        /// <summary>Everything wrong with a look for an ancestry, in words (empty when it is one the generator could make).</summary>
        public static IReadOnlyList<string> Problems(LookBook book, AppearanceLookData look, string ancestryId)
        {
            var problems = new List<string>();
            var profile = book.ProfileFor(ancestryId);
            if (profile == null)
            {
                problems.Add($"{ancestryId} has no appearance profile");
                return problems;
            }

            if (look == null)
            {
                problems.Add("no look");
                return problems;
            }

            if (look.Ancestry != ancestryId)
            {
                problems.Add($"made for {look.Ancestry}, not {ancestryId}");
            }

            var body = look.BodyType == null ? profile.BodyTypes[Pick(look.Seed, 0, profile.BodyTypes.Count)] : profile.BodyType(look.BodyType);
            if (body == null)
            {
                problems.Add($"body type {look.BodyType} is not one of {ancestryId}'s");
                return problems;
            }

            var full = Complete(book, look);
            foreach (var slider in book.Sliders)
            {
                var range = book.Range(profile, slider);
                if (look.Sliders != null && look.Sliders.TryGetValue(slider.Id, out var v) && (v < range.Min - 0.0001f || v > range.Max + 0.0001f))
                {
                    problems.Add($"{slider.Id} {v.ToString(CultureInfo.InvariantCulture)} is outside {range.Min.ToString(CultureInfo.InvariantCulture)}..{range.Max.ToString(CultureInfo.InvariantCulture)}");
                }
            }

            CheckSwatch(problems, "skin", profile.SkinTones, full.Skin);
            CheckSwatch(problems, "hair color", profile.HairColors, full.HairColor);
            CheckSwatch(problems, "eye color", profile.EyeColors, full.EyeColor);
            CheckPiece(problems, book.Options(profile, LookData.Hair, body.Id), full.Hair, "hair");
            CheckPiece(problems, book.Options(profile, LookData.Beard, body.Id), full.Beard, "beard");
            CheckPiece(problems, book.Options(profile, LookData.Brows, body.Id), full.Brows, "brows");
            var ages = book.Options(profile, LookData.Age, body.Id);
            if (full.Age != null && ages.All(a => a.Id != full.Age))
            {
                problems.Add($"age {full.Age} is not offered");
            }

            var marks = book.Options(profile, LookData.Mark, body.Id);
            foreach (var mark in full.Marks.Where(m => marks.All(o => o.Id != m)))
            {
                problems.Add($"mark {mark} is not offered");
            }

            if (full.Marks.Count(m => IsFaceMark(book.Look(m))) > 1)
            {
                problems.Add("more than one whole-face mark (scars and freckles are one texture)");
            }

            if (full.Marks.Count(m => !IsFaceMark(book.Look(m))) > MaxInks)
            {
                problems.Add($"more than {MaxInks} tattoos and paints");
            }

            return problems;
        }

        /// <summary>Scars and freckles replace the whole face texture, so only one at a time (and over the age's face).</summary>
        public static bool IsFaceMark(LookData mark) => mark != null && (mark.Group == "scar" || mark.Group == "freckles");

        /// <summary>A seed from text (a hero's name or build ID), the same on every run (FNV-1a).</summary>
        public static int SeedFrom(string text)
        {
            var hash = 2166136261u;
            foreach (var c in (text ?? string.Empty).Trim().ToLowerInvariant())
            {
                hash = (hash ^ c) * 16777619u;
            }

            return (int)(hash & 0x7fffffff);
        }

        /// <summary>Copies every field of one look into another (the generator edits the draft's look in place).</summary>
        public static void CopyFrom(AppearanceLookData from, AppearanceLookData to) => CopyInto(from, to);

        internal static void CopyInto(AppearanceLookData from, AppearanceLookData to)
        {
            to.Version = from.Version;
            to.Ancestry = from.Ancestry;
            to.BodyType = from.BodyType;
            to.Seed = from.Seed;
            to.Sliders = new Dictionary<string, float>(from.Sliders ?? new Dictionary<string, float>());
            to.Skin = from.Skin;
            to.HairColor = from.HairColor;
            to.EyeColor = from.EyeColor;
            to.Hair = from.Hair;
            to.Beard = from.Beard;
            to.Brows = from.Brows;
            to.Marks = from.Marks == null ? null : new List<string>(from.Marks);
            to.Age = from.Age;
        }

        private static List<string> FitMarks(IReadOnlyList<LookData> offered, List<string> marks)
        {
            if (marks == null)
            {
                return null;
            }

            var kept = new List<string>();
            var face = false;
            var inks = 0;
            foreach (var id in marks.Distinct())
            {
                var mark = offered.FirstOrDefault(o => o.Id == id);
                if (mark == null)
                {
                    continue;
                }

                if (IsFaceMark(mark))
                {
                    if (face)
                    {
                        continue;
                    }

                    face = true;
                }
                else if (++inks > MaxInks)
                {
                    continue;
                }

                kept.Add(id);
            }

            return kept;
        }

        private static string Allowed(IReadOnlyList<LookData> offered, string chosen)
        {
            if (chosen == null || chosen == AppearanceLookData.None)
            {
                return chosen;
            }

            return offered.Any(o => o.Id == chosen) ? chosen : null;
        }

        private static void CheckSwatch(List<string> problems, string what, List<SwatchData> palette, string color)
        {
            if (palette == null || palette.Count == 0 || color == null)
            {
                return;
            }

            if (!palette.Any(s => string.Equals(s.Color, color, StringComparison.OrdinalIgnoreCase)))
            {
                problems.Add($"{what} {color} is not one of the ancestry's colors");
            }
        }

        private static void CheckPiece(List<string> problems, IReadOnlyList<LookData> offered, string chosen, string what)
        {
            if (chosen != null && chosen != AppearanceLookData.None && offered.All(o => o.Id != chosen))
            {
                problems.Add($"{what} {chosen} is not offered");
            }
        }

        /// <summary>A value inside the range, most often near its default (two dice, not one), for grounded faces.</summary>
        private static float Around(LookRangeData range, Random random)
        {
            var t = (float)(random.NextDouble() + random.NextDouble() - 1.0);
            return t < 0f ? range.Default + (t * (range.Default - range.Min)) : range.Default + (t * (range.Max - range.Default));
        }

        private static string Swatch(List<SwatchData> palette, int seed, int salt) =>
            palette == null || palette.Count == 0 ? null : palette[Pick(seed, salt, palette.Count)].Color;

        /// <summary>One of the options, or none (bald, clean-shaven) with the rest of the chance.</summary>
        private static string PickPiece(IReadOnlyList<LookData> options, int seed, int salt, float chance)
        {
            if (options.Count == 0)
            {
                return AppearanceLookData.None;
            }

            var roll = Pick(seed, salt + 101, 1000) / 1000f;
            return roll >= chance ? AppearanceLookData.None : options[Pick(seed, salt, options.Count)].Id;
        }

        /// <summary>The nearest swatch to a color (it may have been picked from another palette), or null to use the default.</summary>
        private static string Nearest(List<SwatchData> palette, string color)
        {
            if (color == null || palette == null || palette.Count == 0)
            {
                return palette == null || palette.Count == 0 ? null : color;
            }

            if (palette.Any(s => string.Equals(s.Color, color, StringComparison.OrdinalIgnoreCase)))
            {
                return color;
            }

            var rgb = Rgb(color);
            if (rgb == null)
            {
                return null;
            }

            return palette.OrderBy(s => Distance(Rgb(s.Color), rgb)).First().Color;
        }

        private static int[] Rgb(string hex)
        {
            if (hex == null || hex.Length != 7 || hex[0] != '#'
                || !int.TryParse(hex.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
            {
                return null;
            }

            return new[] { (value >> 16) & 0xff, (value >> 8) & 0xff, value & 0xff };
        }

        private static int Distance(int[] a, int[] b) =>
            a == null || b == null ? int.MaxValue : ((a[0] - b[0]) * (a[0] - b[0])) + ((a[1] - b[1]) * (a[1] - b[1])) + ((a[2] - b[2]) * (a[2] - b[2]));

        /// <summary>A number 0..count-1 from a seed and a salt, the same on every run and every .NET.</summary>
        internal static int Pick(int seed, int salt, int count)
        {
            unchecked
            {
                var x = (uint)seed * 2654435761u;
                x ^= (uint)(salt + 1) * 2246822519u;
                x ^= x >> 15;
                x *= 2654435761u;
                x ^= x >> 13;
                return count <= 0 ? 0 : (int)(x % (uint)count);
            }
        }
    }
}
