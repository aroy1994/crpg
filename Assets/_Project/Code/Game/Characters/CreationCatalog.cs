using System.Collections.Generic;

namespace Crpg.Game.Characters
{
    /// <summary>A labeled option with a permanent ID (saved in builds, so real art can replace it later).</summary>
    public sealed class PresetOption
    {
        public PresetOption(string id, string label)
        {
            Id = id;
            Label = label;
        }

        public string Id { get; }

        public string Label { get; }
    }

    /// <summary>
    /// Appearance presets and placeholder portraits for character creation (CG-2, CG-3). These are IDs and labels
    /// only; the placeholder capsule and generated portraits stand in until the art pass.
    /// </summary>
    public static class CreationCatalog
    {
        public const string CustomPortraitPrefix = "file:";

        public static readonly IReadOnlyList<PresetOption> Bodies = new[]
        {
            new PresetOption("body.slender", "Slender"),
            new PresetOption("body.average", "Average"),
            new PresetOption("body.broad", "Broad"),
        };

        public static readonly IReadOnlyList<PresetOption> Heads = new[]
        {
            new PresetOption("head.1", "Angular"),
            new PresetOption("head.2", "Round"),
            new PresetOption("head.3", "Long"),
            new PresetOption("head.4", "Square"),
            new PresetOption("head.5", "Weathered"),
            new PresetOption("head.6", "Youthful"),
        };

        public static readonly IReadOnlyList<PresetOption> Hair = new[]
        {
            new PresetOption("hair.none", "None"),
            new PresetOption("hair.short", "Short"),
            new PresetOption("hair.long", "Long"),
            new PresetOption("hair.braided", "Braided"),
            new PresetOption("hair.tied", "Tied back"),
            new PresetOption("hair.wild", "Wild"),
        };

        public static readonly IReadOnlyList<string> SkinColors = new[] { "#f1d1b5", "#d9a77c", "#b07850", "#8a5a3b", "#5e3b28", "#3d2618" };

        public static readonly IReadOnlyList<string> HairColors = new[] { "#1c1a18", "#4a3020", "#8a5a2b", "#c9a15a", "#a83a1e", "#d8d4cc" };

        public static readonly IReadOnlyList<string> EyeColors = new[] { "#3b2a1a", "#5a7a3a", "#3a5a8a", "#6a6a6a", "#a07a2a" };

        public static readonly IReadOnlyList<string> ClothingColors = new[] { "#4a5a6a", "#6a3a2a", "#3a5a3a", "#5a4a6a", "#8a7a5a", "#2a2a2a" };

        public static readonly IReadOnlyList<PresetOption> Portraits = BuildPortraits();

        /// <summary>
        /// HH-12: the voice sets creation offers. Stand-in IDs until HH-11 records the real voice sets; a build keeps the
        /// ID, so a recorded set can take the same ID later.
        /// </summary>
        public static readonly IReadOnlyList<PresetOption> Voices = new[]
        {
            new PresetOption("voice.calm", "Calm"),
            new PresetOption("voice.gruff", "Gruff"),
            new PresetOption("voice.bright", "Bright"),
            new PresetOption("voice.wry", "Wry"),
            new PresetOption("voice.stern", "Stern"),
            new PresetOption("voice.soft", "Soft"),
        };

        /// <summary>HH-12: pronouns offered as one-click picks; the player can also write their own.</summary>
        public static readonly IReadOnlyList<string> Pronouns = new[] { "she/her", "he/him", "they/them" };

        /// <summary>Ages creation accepts (Player Core: age has no rules effect; this only keeps typos out).</summary>
        public const int MinAge = 1;

        public const int MaxAge = 999;

        public static bool IsCustomPortrait(string portrait) => portrait != null && portrait.StartsWith(CustomPortraitPrefix, System.StringComparison.Ordinal);

        /// <summary>V-2: a portrait rendered from the character's own appearance, over one of these backgrounds.</summary>
        public const string AppearancePortraitPrefix = "appearance:";

        public static readonly IReadOnlyList<PresetOption> AppearancePortraits = new[]
        {
            new PresetOption(AppearancePortraitPrefix + "hearth", "Hearth"),
            new PresetOption(AppearancePortraitPrefix + "dusk", "Dusk"),
            new PresetOption(AppearancePortraitPrefix + "stone", "Stone"),
        };

        /// <summary>
        /// Owner, 2026-12-19 (QA 0.1.10): a new hero's portrait is a render of their own look (the first background);
        /// the painted ones and the player's own images stay on offer. A build that already names a portrait keeps it.
        /// </summary>
        public static string DefaultPortrait => AppearancePortraits[0].Id;

        /// <summary>The portrait shown for a build that names none (older builds): the first painted silhouette.</summary>
        public static string UnchosenPortrait => Portraits[0].Id;

        public static bool IsAppearancePortrait(string portrait) => portrait != null && portrait.StartsWith(AppearancePortraitPrefix, System.StringComparison.Ordinal);

        private static IReadOnlyList<PresetOption> BuildPortraits()
        {
            var labels = new[] { "Ember", "Moss", "Slate", "Rust", "Dusk", "Frost", "Amber", "Ash" };
            var list = new List<PresetOption>();
            for (var i = 0; i < labels.Length; i++)
            {
                list.Add(new PresetOption($"portrait.placeholder-{i + 1}", labels[i]));
            }

            return list;
        }
    }
}
