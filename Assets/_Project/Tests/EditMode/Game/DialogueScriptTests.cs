using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Dialogue;
using Crpg.Game.Party;
using NUnit.Framework;
using Yarn.Compiler;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// 4-5: every Yarn script compiles with our declared commands and functions, and every content ID a script
    /// mentions (flags, factions, people, companions, standing axes), every Mark amount, approval word and check tag
    /// is real. This is the typo check promised in 4-7: a misspelt flag fails here, not in play.
    /// </summary>
    public class DialogueScriptTests
    {
        private const string Folder = "Assets/_Project/Dialogue";
        private const string ProjectFile = Folder + "/Crpg.yarnproject";

        private static readonly Regex IdPattern = new Regex(@"\b(?:flag|faction|individual|companion|standing)\.[a-z0-9][a-z0-9.-]*[a-z0-9]\b");
        private static readonly Regex MarkCommand = new Regex(@"<<\s*mark\s+(\S+?)\s*>>");
        private static readonly Regex ApprovalWord = new Regex(@"approval_at_least\(\s*""[^""]+""\s*,\s*""([^""]+)""\s*\)");
        private static readonly Regex Tags = new Regex(@"(?:^|\s)#(\S+)");

        private static IEnumerable<string> Scripts => Directory.GetFiles(Folder, "*.yarn", SearchOption.AllDirectories);

        [Test]
        public void TheProject_CompilesWithoutErrorsOrWarnings()
        {
            var project = Project.LoadFromFile(Path.GetFullPath(ProjectFile));
            Assert.IsNotEmpty(project.SourceFiles, "the project finds the scripts");
            var result = Compiler.Compile(CompilationJob.CreateFromProject(project));
            var problems = result.Diagnostics.Where(d => d.Severity != Diagnostic.DiagnosticSeverity.Info).Select(d => d.ToString()).ToList();
            Assert.IsEmpty(problems, string.Join("\n", problems));
            Assert.IsTrue(result.Program.Nodes.ContainsKey("GateSergeant"), "nodes: " + string.Join(", ", result.Program.Nodes.Keys));
        }

        [Test]
        public void EveryContentIdInTheScripts_Exists()
        {
            var party = new PartyState(TestContent.Loaded.Registry);
            var problems = new List<string>();
            foreach (var path in Scripts)
            {
                foreach (var (line, number) in Lines(path))
                {
                    foreach (Match match in IdPattern.Matches(line))
                    {
                        var id = match.Value;
                        if (id.StartsWith("flag.", StringComparison.Ordinal))
                        {
                            if (!party.Flags.IsDeclared(id))
                            {
                                problems.Add($"{Path.GetFileName(path)}:{number}: no flag {id}");
                            }

                            continue;
                        }

                        try
                        {
                            party.Standing.KindOf(id);
                        }
                        catch (ArgumentException)
                        {
                            problems.Add($"{Path.GetFileName(path)}:{number}: no faction, person, companion or axis {id}");
                        }
                    }

                    foreach (Match match in MarkCommand.Matches(line))
                    {
                        try
                        {
                            party.Standing.MarkAmount(match.Groups[1].Value);
                        }
                        catch (ArgumentException)
                        {
                            problems.Add($"{Path.GetFileName(path)}:{number}: no Mark amount {match.Groups[1].Value}");
                        }
                    }

                    foreach (Match match in ApprovalWord.Matches(line))
                    {
                        if (!party.Standing.Settings.Words.Any(w => w.Approval == match.Groups[1].Value))
                        {
                            problems.Add($"{Path.GetFileName(path)}:{number}: no approval word {match.Groups[1].Value}");
                        }
                    }
                }
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        private static readonly Regex ItemId = new Regex(@"\bitem\.[a-z0-9][a-z0-9.-]*[a-z0-9]\b");
        private static readonly Regex QuestCommand = new Regex(@"<<\s*quest_(start|stage|objective|complete|fail)\s+(\S+)(?:\s+(\S+))?\s*>>");
        private static readonly Regex ReadableId = new Regex(@"\breadable\.[a-z0-9][a-z0-9.-]*[a-z0-9]\b");

        private static readonly Regex TravelCommand = new Regex(@"<<\s*travel\s+(\S+)\s+(\S+)\s*>>");

        /// <summary>T-3: items, quests (with their stages and objectives) and travel scenes named in the scripts exist.</summary>
        [Test]
        public void EveryItemQuestAndScene_InTheScripts_Exists()
        {
            var registry = TestContent.Loaded.Registry;
            var problems = new List<string>();
            foreach (var path in Scripts)
            {
                foreach (var (line, number) in Lines(path))
                {
                    var at = $"{Path.GetFileName(path)}:{number}";
                    foreach (Match match in ItemId.Matches(line))
                    {
                        if (!registry.TryGet<Crpg.Data.ItemData>(match.Value, out _))
                        {
                            problems.Add($"{at}: no item {match.Value}");
                        }
                    }

                    foreach (Match match in QuestCommand.Matches(line))
                    {
                        if (!registry.TryGet<Crpg.Data.QuestData>(match.Groups[2].Value, out var quest))
                        {
                            problems.Add($"{at}: no quest {match.Groups[2].Value}");
                            continue;
                        }

                        var part = match.Groups[3].Value;
                        if (match.Groups[1].Value == "stage" && quest.Stage(part) == null)
                        {
                            problems.Add($"{at}: {quest.Id} has no stage {part}");
                        }
                        else if (match.Groups[1].Value == "objective" && !quest.Stages.Any(st => st.Objectives.Any(o => o.Id == part)))
                        {
                            problems.Add($"{at}: {quest.Id} has no objective {part}");
                        }
                    }

                    foreach (Match match in ReadableId.Matches(line))
                    {
                        if (!registry.TryGet<Crpg.Data.ReadableData>(match.Value, out _))
                        {
                            problems.Add($"{at}: no readable {match.Value}");
                        }
                    }

                    foreach (Match match in TravelCommand.Matches(line))
                    {
                        if (!File.Exists($"Assets/_Project/Scenes/{match.Groups[1].Value}.unity"))
                        {
                            problems.Add($"{at}: no scene {match.Groups[1].Value}");
                        }
                    }
                }
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>
        /// T-4 (owner's name rule): the Prisoner's true name never appears in anything the player can read in the first
        /// release. Comments in the scripts and IDs or notes in data are fine; spoken lines, options, item and readable
        /// text, journal entries, feat and dream text are not.
        /// </summary>
        [Test]
        public void ThePrisonersName_NeverReachesThePlayer()
        {
            const string name = "Vaelthas";
            var problems = new List<string>();
            foreach (var path in Scripts)
            {
                foreach (var (line, number) in Lines(path))
                {
                    var spoken = line.Split(new[] { "//" }, System.StringSplitOptions.None)[0];
                    if (spoken.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        problems.Add($"{Path.GetFileName(path)}:{number}");
                    }
                }
            }

            foreach (var item in TestContent.Loaded.Registry.All.Where(i => !(i is Crpg.Data.FlagData)))
            {
                var shown = item.Name + " " + item.Description + " " + (item as Crpg.Data.ReadableData)?.Text + " "
                    + string.Join(" ", (item as Crpg.Data.QuestData)?.Stages.Select(st => st.Journal + " " + string.Join(" ", st.Objectives.Select(o => o.Text))) ?? new string[0]);
                if (shown.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    problems.Add(item.Id);
                }
            }

            Assert.IsEmpty(problems, "the Prisoner's name shows in: " + string.Join(", ", problems));
        }

        /// <summary>
        /// T-4: an option wrapped in its own &lt;&lt;if&gt;&gt; block becomes a separate choice from the options after it (Yarn
        /// ends an option group at the block), so the player would see two rounds of choices. Use an inline condition:
        /// "-> Pay him. &lt;&lt;if copper() &gt;= 500&gt;&gt;".
        /// </summary>
        [Test]
        public void NoOptionIsWrappedInAnIfBlock_NextToOtherOptions()
        {
            var problems = new List<string>();
            foreach (var path in Scripts)
            {
                var lines = File.ReadAllLines(path);
                int Indent(string line) => line.Length - line.TrimStart().Length;
                int NextLine(int from)
                {
                    for (var i = from; i < lines.Length; i++)
                    {
                        if (lines[i].Trim().Length > 0 && !lines[i].Trim().StartsWith("//", StringComparison.Ordinal))
                        {
                            return i;
                        }
                    }

                    return -1;
                }

                for (var i = 0; i < lines.Length; i++)
                {
                    var text = lines[i].Trim();
                    var first = NextLine(i + 1);
                    if (!text.StartsWith("<<if", StringComparison.Ordinal) || first < 0 || !lines[first].Trim().StartsWith("->", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    // Find the matching <<endif>>, then look at what follows at the same depth.
                    var depth = 0;
                    var end = -1;
                    for (var j = i; j < lines.Length && end < 0; j++)
                    {
                        var t = lines[j].Trim();
                        depth += t.StartsWith("<<if", StringComparison.Ordinal) ? 1 : 0;
                        depth -= t.StartsWith("<<endif", StringComparison.Ordinal) ? 1 : 0;
                        end = depth == 0 ? j : -1;
                    }

                    var after = end < 0 ? -1 : NextLine(end + 1);
                    if (after >= 0 && Indent(lines[after]) == Indent(lines[i]) && lines[after].Trim().StartsWith("->", StringComparison.Ordinal))
                    {
                        problems.Add($"{Path.GetFileName(path)}:{i + 1}: an option inside <<if>> next to other options; use an inline condition");
                    }
                }
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void EveryCheckTag_IsWellFormed_WithItsOwnLineId()
        {
            var problems = new List<string>();
            var lineIds = new HashSet<string>();
            var checks = 0;
            foreach (var path in Scripts)
            {
                foreach (var (line, number) in Lines(path))
                {
                    var tags = Tags.Matches(line).Cast<Match>().Select(m => m.Groups[1].Value).ToList();
                    var lineId = tags.FirstOrDefault(t => t.StartsWith("line:", StringComparison.Ordinal));
                    if (lineId != null && !lineIds.Add(lineId))
                    {
                        problems.Add($"{Path.GetFileName(path)}:{number}: #{lineId} is used twice");
                    }

                    try
                    {
                        if (DialogueCheck.FromTags(tags, lineId) != null)
                        {
                            checks++;
                        }
                    }
                    catch (FormatException e)
                    {
                        problems.Add($"{Path.GetFileName(path)}:{number}: {e.Message}");
                    }
                }
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
            Assert.Greater(checks, 0, "the test conversation has checks");
        }

        /// <summary>
        /// T-6: Yarn reads everything before a line's first colon as the speaker's name, so a narration line like "The wall
        /// is carved: rings within rings" would show "The wall is carved" as the speaker. Speaker names are short and capitalized.
        /// </summary>
        [Test]
        public void NarrationNeverHasAColonThatYarnWouldReadAsASpeaker()
        {
            var problems = new List<string>();
            foreach (var path in Scripts)
            {
                var inBody = false;
                foreach (var (line, number) in Lines(path))
                {
                    var text = line.Trim();
                    if (text == "---" || text == "===")
                    {
                        inBody = text == "---";
                        continue;
                    }

                    if (!inBody || text.Length == 0 || text.StartsWith("<<") || text.StartsWith("#"))
                    {
                        continue;
                    }

                    if (text.StartsWith("->"))
                    {
                        text = text.Substring(2).TrimStart();
                    }

                    var colon = text.IndexOf(": ", StringComparison.Ordinal);
                    var markup = text.IndexOfAny(new[] { '<', '{', '[' });
                    var words = colon > 0 ? text.Substring(0, colon).Split(' ') : new string[0];
                    if (colon > 0 && (markup < 0 || markup > colon) && (words.Length > 4 || words.Any(w => w.Length > 0 && char.IsLower(w[0]))))
                    {
                        problems.Add($"{Path.GetFileName(path)}:{number}: \"{text.Substring(0, colon)}\" would show as the speaker");
                    }
                }
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>
        /// U-7 text check: before M6, townsfolk don't know the words "Vigil" or "ward stone" (only Father Tobin,
        /// the companions, Vance and the Mark may say them, and anyone in the M6 and M7 scenes).
        /// </summary>
        [Test]
        public void Townsfolk_NeverSayVigilOrWardStone_BeforeM6()
        {
            var allowed = new[] { "Father Tobin", "Wren", "Tobs", "Vance", "The Mark" };
            var problems = new List<string>();
            foreach (var path in Scripts)
            {
                var node = string.Empty;
                foreach (var (line, number) in Lines(path))
                {
                    var text = line.Trim();
                    if (text.StartsWith("title:"))
                    {
                        node = text.Substring(6).Trim();
                        continue;
                    }

                    var colon = text.IndexOf(": ", StringComparison.Ordinal);
                    if (colon <= 0 || text.StartsWith("->") || text.StartsWith("<<") || node.StartsWith("M6_") || node.StartsWith("M7_") || node.StartsWith("Tobin_"))
                    {
                        continue;
                    }

                    var speaker = text.Substring(0, colon);
                    var said = text.Substring(colon + 2);
                    if (!allowed.Contains(speaker) && Regex.IsMatch(said, @"\bVigil\b|ward stone", RegexOptions.IgnoreCase))
                    {
                        problems.Add($"{Path.GetFileName(path)}:{number} ({node}): {speaker}");
                    }
                }
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>U-7 text check: "Pyre" was an old name: no display name or dialogue line uses it.</summary>
        [Test]
        public void NoDisplayNameOrLine_SaysPyre()
        {
            var problems = Scripts.SelectMany(p => Lines(p).Where(l => Regex.IsMatch(l.line, @"\bPyre\b")).Select(l => $"{Path.GetFileName(p)}:{l.number}")).ToList();
            foreach (var item in TestContent.Loaded.Registry.All)
            {
                if ((item.Name ?? string.Empty).Contains("Pyre"))
                {
                    problems.Add(item.Id);
                }
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        private static IEnumerable<(string line, int number)> Lines(string path)
        {
            var lines = File.ReadAllLines(path);
            for (var i = 0; i < lines.Length; i++)
            {
                var text = lines[i];
                var comment = text.IndexOf("//", StringComparison.Ordinal);
                yield return (comment >= 0 ? text.Substring(0, comment) : text, i + 1);
            }
        }
    }
}
