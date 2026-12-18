using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-10: the valley's found stories: ten of them, each with its node in Found.yarn that sets its flag, the books
    /// they hold, examine lines on the things to click, and the topics they unlock in the people's talk.
    /// </summary>
    public class FoundStoryTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static string Yarn => File.ReadAllText(Path.Combine(Path.GetDirectoryName(TestContent.DataRoot.TrimEnd('/', '\\')), "Dialogue", "Town", "Found.yarn"));

        [Test]
        public void TenFoundStories_EachOpensItsNode_AndSetsItsFlag()
        {
            Assert.That(TestContent.Loaded.Problems.Where(p => p.ToString().Contains("found")), Is.Empty);
            var stories = Registry.OfType<FoundStoryData>().ToList();
            Assert.That(stories.Count, Is.InRange(8, 12));
            var yarn = Yarn;
            foreach (var story in stories)
            {
                Assert.That(story.CheckFields(), Is.Empty, story.Id);
                Assert.That(Registry.TryGet<FlagData>(story.FoundFlag, out _), Is.True, story.Id + ": " + story.FoundFlag);
                var node = Regex.Match(yarn, "title: " + story.Node + @"\r?\n---([\s\S]*?)===");
                Assert.That(node.Success, Is.True, story.Node);
                Assert.That(node.Groups[1].Value, Does.Contain("<<set_flag " + story.FoundFlag + " true>>"), story.Node);
                Assert.That(story.Vignettes.SelectMany(v => v.Pieces), Is.Not.Empty, story.Id + " has something to see");
                foreach (var read in Regex.Matches(node.Groups[1].Value, @"<<read (\S+)>>").Cast<Match>())
                {
                    Assert.That(Registry.TryGet<BookData>(read.Groups[1].Value, out _), Is.True, read.Groups[1].Value);
                }
            }

            // A found story is a town state too: the town-state director shows and hides it.
            Assert.That(Registry.OfType<TownStateData>().Count(s => s is FoundStoryData), Is.EqualTo(stories.Count));
        }

        [Test]
        public void NoNarrationLine_ReadsAsASpeaker()
        {
            // Yarn takes text before a colon as a speaker's name: narration must not have one.
            foreach (var line in Yarn.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("title:") && !l.StartsWith("//") && !l.StartsWith("<<")))
            {
                Assert.That(line, Does.Not.Contain(":"), line);
            }
        }

        [Test]
        public void EveryClickableThing_HasAnExamineLine()
        {
            var lines = Registry.OfType<ExamineSetData>().Where(e => e.Scene == "Silverdell").SelectMany(e => e.Lines).ToList();
            foreach (var story in Registry.OfType<FoundStoryData>())
            {
                Assert.That(lines.Any(l => l.Target == story.ObjectName), Is.True, story.ObjectName);
            }
        }

        [Test]
        public void TheTies_AreTopics_UnlockedByTheFinding()
        {
            var talk = Registry.OfType<SettingsData>().Select(s => s.WorldLife?.Talk).First(t => t != null);
            var topics = Registry.OfType<TopicSetData>().SelectMany(s => s.Topics.Select(t => (set: s, topic: t))).ToList();
            foreach (var id in new[] { "topic.nicolas.the-cart", "topic.rafe.your-snares", "topic.ada.snares", "topic.hamm.copley-slate", "topic.tobin.copley-slate",
                "topic.bodvar.the-beech", "topic.hester.the-beech", "topic.quince.the-fox", "topic.will.the-stakes", "topic.thorne.the-stakes", "topic.kell.hoar-stone" })
            {
                var (_, topic) = topics.Single(t => t.topic.Id == id);
                Assert.That(topic.Unlock, Is.Not.Empty, id);
                foreach (var tag in topic.Unlock)
                {
                    Assert.That(talk.Unlock(tag), Is.Not.Null, id + ": " + tag);
                }
            }

            // Robbing Lark's den costs her trust for good.
            var people = Registry.OfType<SettingsData>().Select(s => s.WorldLife?.People).First(p => p != null);
            Assert.That(people.Memory("mem.lark.den-robbed").Warmth, Is.LessThan(-2));
        }
    }
}
