using System;
using System.Collections.Generic;
using System.IO;
using Crpg.Game.Combat;
using Newtonsoft.Json;

namespace Crpg.Game.Settings
{
    /// <summary>
    /// B-8: the options menu's choices, kept in their own file outside the save files (they belong to the player and
    /// the machine, not to a playthrough). Versioned like saves; unknown or missing values fall back to defaults.
    /// </summary>
    public sealed class PlayerOptions
    {
        public const int CurrentVersion = 1;
        public const string FileName = "options.json";

        public int Version { get; set; } = CurrentVersion;

        public GraphicsOptionsData Graphics { get; set; } = new GraphicsOptionsData();

        public AudioOptionsData Audio { get; set; } = new AudioOptionsData();

        /// <summary>Key rebinds, as the Input System's binding-override JSON; empty for the defaults.</summary>
        public string BindingOverrides { get; set; } = string.Empty;

        public GameplayOptionsData Gameplay { get; set; } = new GameplayOptionsData();

        /// <summary>Tutorial hints already shown (by hint ID), so each fires once; the Journal lists them to reread.</summary>
        public List<string> SeenHints { get; set; } = new List<string>();

        public static PlayerOptions Load(string path)
        {
            if (!File.Exists(path))
            {
                return new PlayerOptions();
            }

            try
            {
                return Parse(File.ReadAllText(path));
            }
            catch (Exception e) when (e is JsonException || e is IOException)
            {
                return new PlayerOptions(); // a damaged file must never stop the game starting
            }
        }

        public static PlayerOptions Parse(string json)
        {
            var options = JsonConvert.DeserializeObject<PlayerOptions>(json, Json) ?? new PlayerOptions();
            options.Graphics = options.Graphics ?? new GraphicsOptionsData();
            options.Audio = options.Audio ?? new AudioOptionsData();
            options.Gameplay = options.Gameplay ?? new GameplayOptionsData();
            options.SeenHints = options.SeenHints ?? new List<string>();
            options.BindingOverrides = options.BindingOverrides ?? string.Empty;
            options.Audio.Clamp();
            options.Graphics.Clamp();
            options.Gameplay.Clamp();
            options.Version = CurrentVersion;
            return options;
        }

        public string ToJson() => JsonConvert.SerializeObject(this, Formatting.Indented, Json);

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Saves.SaveSlots.WriteAtomically(path, System.Text.Encoding.UTF8.GetBytes(ToJson()));
        }

        private static readonly JsonSerializerSettings Json = new JsonSerializerSettings
        {
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore,
        };
    }

    public sealed class GraphicsOptionsData
    {
        /// <summary>0 means the screen's own resolution.</summary>
        public int Width { get; set; }

        public int Height { get; set; }

        /// <summary>"fullscreen", "borderless" or "windowed".</summary>
        public string Mode { get; set; } = Borderless;

        public const string Fullscreen = "fullscreen";
        public const string Borderless = "borderless";
        public const string Windowed = "windowed";
        public static readonly IReadOnlyList<string> Modes = new[] { Fullscreen, Borderless, Windowed };

        /// <summary>Before V-5: an index into the project's quality presets. No longer used; kept so old files read.</summary>
        public int Quality { get; set; } = -1;

        /// <summary>V-5: "low", "medium" or "high" (see Crpg.Unity.Settings.GraphicsQuality).</summary>
        public string QualityLevel { get; set; } = "high";

        public bool VSync { get; set; } = true;

        /// <summary>Frames per second cap when vsync is off; 0 for none.</summary>
        public int FrameCap { get; set; }

        public static readonly IReadOnlyList<int> FrameCaps = new[] { 0, 30, 60, 120, 144 };

        /// <summary>U-3 (owner): an exposure offset in stops, added on top of each scene's own grade. 0 is the default.</summary>
        public float Brightness { get; set; }

        public const float MinBrightness = -1f;
        public const float MaxBrightness = 1.5f;

        /// <summary>X-5 (V-3): the size of the interface: 1 is 100%, from 80% to 150%.</summary>
        public float UiScale { get; set; } = 1f;

        public const float MinUiScale = 0.8f;
        public const float MaxUiScale = 1.5f;

        public void Clamp()
        {
            UiScale = float.IsNaN(UiScale) || UiScale <= 0f ? 1f : System.Math.Max(MinUiScale, System.Math.Min(MaxUiScale, UiScale));
            Brightness = System.Math.Max(MinBrightness, System.Math.Min(MaxBrightness, float.IsNaN(Brightness) ? 0f : Brightness));
            if (QualityLevel != "low" && QualityLevel != "medium" && QualityLevel != "high")
            {
                QualityLevel = "high";
            }
        }
    }

    public sealed class AudioOptionsData
    {
        public float Master { get; set; } = 1f;
        public float Music { get; set; } = 0.8f;
        public float Effects { get; set; } = 1f;
        public float Voice { get; set; } = 1f;
        public float Ambient { get; set; } = 0.8f;

        /// <summary>
        /// BB-3: "Voiced lines (experimental)": the few lines that have a test voice play it as they appear. Off by
        /// default, and off for an options file written before this existed.
        /// </summary>
        public bool VoicedLines { get; set; }

        public void Clamp()
        {
            Master = Clamp01(Master);
            Music = Clamp01(Music);
            Effects = Clamp01(Effects);
            Voice = Clamp01(Voice);
            Ambient = Clamp01(Ambient);
        }

        private static float Clamp01(float v) => float.IsNaN(v) ? 1f : Math.Max(0f, Math.Min(1f, v));
    }

    public sealed class GameplayOptionsData
    {
        /// <summary>The difficulty new games start at (a game in progress keeps its own, set from the in-game menu).</summary>
        public Difficulty Difficulty { get; set; } = Difficulty.Normal;

        public bool HeroPointPrompts { get; set; } = true;

        public bool HeroPointRerollOnSuccess { get; set; }

        /// <summary>Enemy turn pace: 1.5 slow, 1 normal, 0.5 fast, 0 instant.</summary>
        public float EnemyTurnPace { get; set; } = 1f;

        public static readonly IReadOnlyList<(string Name, float Pace)> Paces = new[] { ("Slow", 1.5f), ("Normal", 1f), ("Fast", 0.5f), ("Instant", 0f) };

        public bool ShowRollBreakdowns { get; set; } = true;

        public bool Autosave { get; set; } = true;

        public bool Hints { get; set; } = true;

        /// <summary>U-5: shake the camera on critical hits.</summary>
        public bool CameraShake { get; set; } = true;

        /// <summary>
        /// Z-2 (D8): a Stride in combat takes two clicks (the first shows where it goes, the second moves). On by
        /// default, and on for an options file written before this existed.
        /// </summary>
        public bool ConfirmMoves { get; set; } = true;

        /// <summary>
        /// BB-6: show the followed objective on the compass and at the screen edge. On by default, and on for an
        /// options file written before this existed.
        /// </summary>
        public bool ObjectiveMarkers { get; set; } = true;

        /// <summary>DD-8: weather (rain, fog) outdoors. On by default, and on for an options file written before this existed.</summary>
        public bool Weather { get; set; } = true;

        public void Clamp()
        {
            EnemyTurnPace = float.IsNaN(EnemyTurnPace) ? 1f : Math.Max(0f, Math.Min(3f, EnemyTurnPace));
        }
    }
}
