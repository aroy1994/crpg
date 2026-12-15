using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// U-6: one sound the game can ask for by ID (a piece of music, an area's ambience, an effect). The clips are asset
    /// paths; the editor's audio library resolves them, and a cue with no clips (or none imported) plays nothing.
    /// Packs fill or replace cues by overriding the ID.
    /// </summary>
    public sealed class AudioCueData : ContentItem
    {
        public const string Music = "music";
        public const string Ambience = "ambience";
        public const string Effect = "effect";
        public const string Voice = "voice";

        /// <summary>BB-3: a loop that sits at a spot in the world (a forge, a fire, the river) and fades with distance.</summary>
        public const string Place = "place";

        public static readonly IReadOnlyCollection<string> Kinds = new[] { Music, Ambience, Effect, Voice, Place };

        /// <summary>music, ambience, effect, voice or place: picks the mixer group and how it plays.</summary>
        public string Kind { get; set; } = Effect;

        /// <summary>Asset paths of the clips; one is picked at random each time (a music cue plays them in turn).</summary>
        public List<string> Clips { get; set; } = new List<string>();

        /// <summary>0–1, on top of the player's volume for the group.</summary>
        public double Volume { get; set; } = 1;

        /// <summary>Random pitch spread for effects (0.1 = ±10%), so repeated hits don't sound the same.</summary>
        public double PitchVariation { get; set; }

        /// <summary>Seconds to fade in, and to fade out when something else takes over (music and ambience).</summary>
        public double Fade { get; set; } = 2;

        /// <summary>What it's for and what would fill it (shown in docs/audio/needs.md).</summary>
        public string Notes { get; set; }

        /// <summary>
        /// BB-3, voice cues only: the Yarn line this clip speaks. <see cref="YarnLine"/> is the line's own ID (its
        /// #line: tag) when it has one; without one the line is found by its speaker and its exact words.
        /// </summary>
        public string YarnLine { get; set; }

        /// <summary>Voice cues: who says the line, as Yarn names them ("Wren"); empty for narration.</summary>
        public string Speaker { get; set; }

        /// <summary>Voice cues: the line's words, exactly as in the Yarn file.</summary>
        public string Text { get; set; }

        public bool IsLooping => Kind == Music || Kind == Ambience || Kind == Place;

        public override IEnumerable<string> CheckFields()
        {
            if (!Kinds.Contains(Kind))
            {
                yield return $"kind \"{Kind}\" must be music, ambience, effect, voice or place";
            }

            if (Volume < 0 || Volume > 1)
            {
                yield return "volume must be between 0 and 1";
            }

            if (PitchVariation < 0 || PitchVariation > 0.5)
            {
                yield return "pitchVariation must be between 0 and 0.5";
            }

            if (Fade < 0)
            {
                yield return "fade can't be negative";
            }

            if (Kind == Voice && string.IsNullOrWhiteSpace(YarnLine) && string.IsNullOrWhiteSpace(Text))
            {
                yield return "a voice cue needs yarnLine (the line's ID) or text (the line's exact words)";
            }

            if (Clips.Any(string.IsNullOrWhiteSpace))
            {
                yield return "clips can't have empty entries";
            }
        }
    }
}
