using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>X-2: every named speaker has a portrait (no letter tiles), and no two look the same.</summary>
    public class PortraitCastTests
    {
        private static readonly Regex SpeakerLine = new Regex(@"^\s*(?:->\s*)?([A-Z][A-Za-z .'-]{1,30}):\s");

        /// <summary>Speakers in the test-scene scripts (Dialogue/Test) aren't in the game.</summary>
        private static IEnumerable<string> GameSpeakers()
        {
            var root = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Dialogue");
            return Directory.GetFiles(root, "*.yarn", SearchOption.AllDirectories)
                .Where(f => !f.Replace('\\', '/').Contains("/Dialogue/Test/"))
                .SelectMany(File.ReadAllLines)
                .Select(l => SpeakerLine.Match(l))
                .Where(m => m.Success)
                .Select(m => m.Groups[1].Value.Trim())
                .Where(s => s != "title" && s != "tags" && s != "position")
                .Distinct();
        }

        [Test]
        public void EveryNamedSpeaker_HasAPortrait()
        {
            var portraits = TestContent.Loaded.Registry.OfType<PortraitData>().ToList();
            var companions = TestContent.Loaded.Registry.OfType<CompanionData>().Select(c => c.ShortName).Where(n => !string.IsNullOrEmpty(n));
            var covered = new HashSet<string>(portraits.SelectMany(p => p.Speakers.Append(p.Name)).Concat(companions));
            // The Mark's voice has its own look in the panel; the narrator has none.
            covered.Add("The Mark");
            var missing = GameSpeakers().Where(s => !covered.Contains(s)).ToList();
            CollectionAssert.IsEmpty(missing, "speakers with no portrait");
        }

        [Test]
        public void NoTwoNamedCharacters_LookTheSame()
        {
            var looks = TestContent.Loaded.Registry.OfType<PortraitData>()
                .GroupBy(p =>
                {
                    var f = p.Figure;
                    var face = string.Join(",", f.Parts.Where(part => part.StartsWith("head") || part.StartsWith("hair") || part.StartsWith("beard")).OrderBy(x => x));
                    return $"{f.Female}|{face}|{f.Hair}|{f.Cloth}|{f.Skin}";
                })
                .Where(g => g.Count() > 1)
                .Select(g => string.Join(" = ", g.Select(p => p.Name)))
                .ToList();
            CollectionAssert.IsEmpty(looks, "portraits with the same head, hair and colours");
        }
    }
}
