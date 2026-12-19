using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-9: the loudness check across the game's sounds. Each processed clip's measured loudness (Tools/Audio's
    /// last-run.json, written by the processor) is taken with its cue's volume to give what the player hears, and three
    /// things are flagged:
    ///  - a cue whose clips differ by more than <see cref="MaxSpread"/> LU (random variants that jump in level);
    ///  - a cue outside its kind's band (an effect far louder than the rest, a bed too quiet to hear);
    ///  - dialogue not on top: the quietest voiced line must sit <see cref="VoiceAbove"/> LU over the loudest music,
    ///    ambience or place sound once those are ducked under talk.
    /// Known outliers are listed in Audio/loudness-exceptions.json with a reason (like the silent-cue list); the
    /// EditMode test fails on any other, and on a listed one that is no longer an outlier. Clips from the Asset Store
    /// packs aren't measured and are skipped. Run it from CRPG > Audio > Loudness Check.
    /// </summary>
    public static class AudioLoudnessCheck
    {
        public const double MaxSpread = 6;

        public const double VoiceAbove = 6;

        public const string ProcessedPrefix = "Assets/_Project/Audio/Processed/";

        /// <summary>What the player hears of each kind (LUFS after the cue's volume): low and high.</summary>
        public static readonly IReadOnlyDictionary<string, (double low, double high)> Bands = new Dictionary<string, (double, double)>
        {
            [AudioCueData.Effect] = (-40, -15),
            [AudioCueData.Place] = (-40, -24),
            [AudioCueData.Ambience] = (-34, -26),
            [AudioCueData.Music] = (-30, -20),
            [AudioCueData.Voice] = (-21, -16),
        };

        /// <summary>One flagged cue: its ID and what is wrong ("spread", "loud", "quiet" or "dialogue"), with the numbers.</summary>
        public sealed class Finding
        {
            public string CueId;
            public string Rule;
            public string Detail;

            public override string ToString() => $"{CueId}: {Rule} ({Detail})";
        }

        /// <summary>The report: what was measured, and what is flagged.</summary>
        public sealed class Report
        {
            public int CuesMeasured;
            public int ClipsMeasured;
            public int ClipsUnmeasured;
            public readonly List<Finding> Findings = new List<Finding>();
        }

        /// <summary>The loudness the player hears of a clip at a cue volume.</summary>
        public static double Heard(double lufs, double volume) => lufs + (20 * Math.Log10(Math.Max(1e-4, volume)));

        /// <summary>Runs the check over cues, with each processed clip's measured loudness (asset path to LUFS).</summary>
        public static Report Check(IEnumerable<AudioCueData> cues, IReadOnlyDictionary<string, double> measured, double dialogueDuck)
        {
            var report = new Report();
            var voiceQuietest = double.MaxValue;
            var bedLoudest = double.MinValue;
            string bedLoudestId = null;
            foreach (var cue in cues.OrderBy(c => c.Id, StringComparer.Ordinal))
            {
                var heard = new List<double>();
                foreach (var clip in cue.Clips)
                {
                    if (measured.TryGetValue(clip, out var lufs))
                    {
                        heard.Add(Heard(lufs, cue.Volume));
                    }
                    else
                    {
                        report.ClipsUnmeasured++;
                    }
                }

                if (heard.Count == 0)
                {
                    continue;
                }

                report.CuesMeasured++;
                report.ClipsMeasured += heard.Count;
                var low = heard.Min();
                var high = heard.Max();
                if (high - low > MaxSpread)
                {
                    report.Findings.Add(new Finding { CueId = cue.Id, Rule = "spread", Detail = $"{low:0.0} to {high:0.0} LUFS, {high - low:0.0} LU apart" });
                }

                if (Bands.TryGetValue(cue.Kind, out var band))
                {
                    if (high > band.high)
                    {
                        report.Findings.Add(new Finding { CueId = cue.Id, Rule = "loud", Detail = $"{high:0.0} LUFS heard, over {band.high} for {cue.Kind}" });
                    }

                    if (low < band.low)
                    {
                        report.Findings.Add(new Finding { CueId = cue.Id, Rule = "quiet", Detail = $"{low:0.0} LUFS heard, under {band.low} for {cue.Kind}" });
                    }
                }

                if (cue.Kind == AudioCueData.Voice)
                {
                    voiceQuietest = Math.Min(voiceQuietest, low);
                }
                else if (cue.Kind == AudioCueData.Music || cue.Kind == AudioCueData.Ambience || cue.Kind == AudioCueData.Place)
                {
                    if (high > bedLoudest)
                    {
                        bedLoudest = high;
                        bedLoudestId = cue.Id;
                    }
                }
            }

            if (voiceQuietest < double.MaxValue && bedLoudestId != null)
            {
                var underTalk = Heard(bedLoudest, 1) + (20 * Math.Log10(Math.Max(1e-4, dialogueDuck)));
                if (voiceQuietest - underTalk < VoiceAbove)
                {
                    report.Findings.Add(new Finding
                    {
                        CueId = bedLoudestId,
                        Rule = "dialogue",
                        Detail = $"under talk it plays at {underTalk:0.0} LUFS, only {voiceQuietest - underTalk:0.0} LU under the quietest voiced line",
                    });
                }
            }

            return report;
        }

        /// <summary>Each processed clip's measured loudness from a processor report (its "out" paths are under Processed).</summary>
        public static Dictionary<string, double> Measured(string lastRunJson)
        {
            var measured = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            foreach (var clip in (JArray)JObject.Parse(lastRunJson)["clips"])
            {
                var lufs = clip["lufs"];
                if (lufs != null && lufs.Type != JTokenType.Null)
                {
                    measured[ProcessedPrefix + (string)clip["out"]] = (double)lufs;
                }
            }

            return measured;
        }

        /// <summary>The known outliers (cue ID and rule to the reason) from Audio/loudness-exceptions.json.</summary>
        public static Dictionary<(string cue, string rule), string> Exceptions(string json)
        {
            return ((JArray)JObject.Parse(json)["accepted"])
                .ToDictionary(e => ((string)e["id"], (string)e["rule"]), e => (string)e["reason"]);
        }

        [MenuItem("CRPG/Audio/Loudness Check")]
        public static void RunFromMenu()
        {
            var root = Path.GetDirectoryName(Application.dataPath);
            var content = ContentLoader.LoadFolder(Path.Combine(Application.dataPath, "_Project", "Data"));
            var duck = content.Registry.OfType<SettingsData>().Select(s => s.Soundscape).FirstOrDefault(s => s != null)?.DialogueDuck ?? 0.5;
            var report = Check(content.Registry.OfType<AudioCueData>(), Measured(File.ReadAllText(Path.Combine(root, "Tools", "Audio", "last-run.json"))), duck);
            var accepted = Exceptions(File.ReadAllText(Path.Combine(Application.dataPath, "_Project", "Audio", "loudness-exceptions.json")));
            var lines = report.Findings.Select(f => (accepted.TryGetValue((f.CueId, f.Rule), out var why) ? "  accepted: " : "  FLAGGED:  ") + f + (why != null ? " - " + why : string.Empty));
            Debug.Log($"Loudness check: {report.CuesMeasured} cues, {report.ClipsMeasured} clips measured ({report.ClipsUnmeasured} from the packs not measured).\n" + string.Join("\n", lines));
        }
    }
}
