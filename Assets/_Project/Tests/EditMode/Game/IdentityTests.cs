using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-13: who you are matters. Options only a dwarf, a miner, a cleric (and so on) gets, tagged "[Dwarf]" from the
    /// content item's own name; at least three for every background, release ancestry and player class.
    /// </summary>
    public class IdentityTests
    {
        private static readonly string[] ReleaseAncestries = { "ancestry.dwarf", "ancestry.elf", "ancestry.halfling", "ancestry.human" };
        private static readonly string[] PlayerClasses = { "class.fighter", "class.rogue", "class.cleric", "class.sorcerer" };

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static string AllYarn => string.Join("\n", Directory.GetFiles("Assets/_Project/Dialogue", "*.yarn", SearchOption.AllDirectories).Select(File.ReadAllText));

        private static PartyState As(string id)
        {
            // The hero, made as usual, then given another identity (dialogue reads only the build's ids).
            var party = YarnRun.NewParty();
            var build = party.MainCharacter.Build;
            build.AncestryId = "ancestry.reedfolk";
            build.HeritageId = null;
            build.BackgroundId = "background.farmhand";
            build.ClassId = "class.wizard";
            build.SaintId = null;
            if (id.StartsWith("ancestry.")) build.AncestryId = id;
            if (id.StartsWith("background.")) build.BackgroundId = id;
            if (id.StartsWith("class.")) build.ClassId = id;
            if (id.StartsWith("saint.")) build.SaintId = id;
            return party;
        }

        [Test]
        public void TheTag_IsTheItemsOwnName()
        {
            Assert.AreEqual("[Dwarf]", Identity.Tag(Registry, "ancestry.dwarf"));
            Assert.AreEqual("[Miner]", Identity.Tag(Registry, "background.miner"));
            Assert.AreEqual("[Cleric]", Identity.Tag(Registry, "class.cleric"));
            Assert.AreEqual("[The Mark]", Identity.Tag(Registry, "mark.2"));
            Assert.IsTrue(Identity.Matches(As("ancestry.dwarf"), "ancestry.dwarf"));
            Assert.IsFalse(Identity.Matches(As("ancestry.elf"), "ancestry.dwarf"));
            Assert.IsFalse(Identity.Matches(As("ancestry.dwarf"), "mark.2"), "the Mark isn't showing yet");
        }

        [Test]
        public void EveryTopic_HasItsOption_AndIdentityOptionsAreTagged()
        {
            var yarn = File.ReadAllText("Assets/_Project/Dialogue/Town/AskAbout.yarn");
            foreach (var set in Registry.OfType<TopicSetData>())
            {
                foreach (var topic in set.Topics)
                {
                    var line = yarn.Split('\n').FirstOrDefault(l => l.Contains($"topic_open(\"{topic.Id}\")"));
                    Assert.IsNotNull(line, topic.Id + " can be asked in the game");
                    if (!string.IsNullOrEmpty(topic.Identity))
                    {
                        StringAssert.Contains("#pc:" + topic.Identity, line, topic.Id);
                    }
                }
            }

            // Every pc_is condition in an option carries the tag that names it.
            foreach (Match option in Regex.Matches(AllYarn, @"^\s*->.*pc_is\(""([^""]+)""\).*$", RegexOptions.Multiline))
            {
                StringAssert.Contains("#pc:" + option.Groups[1].Value, option.Value);
            }
        }

        // The ten first-release backgrounds have their own lines; the 30 added in HH-2 get theirs with later story work.
        private static readonly string[] ReleaseBackgrounds = { "background.acolyte", "background.farmhand", "background.guard", "background.hunter", "background.merchant", "background.miner", "background.minor-noble", "background.scholar", "background.street-urchin", "background.succession-war-veteran" };

        [Test]
        public void EveryBackground_Ancestry_AndClass_HasAtLeastThreeOptions()
        {
            var yarn = AllYarn;
            var ids = ReleaseBackgrounds.Concat(ReleaseAncestries).Concat(PlayerClasses).ToList();
            Assert.AreEqual(18, ids.Count, "ten backgrounds, four ancestries, four classes");
            foreach (var id in ids)
            {
                Assert.That(Regex.Matches(yarn, "#pc:" + Regex.Escape(id) + @"\b").Count, Is.GreaterThanOrEqualTo(3), id);
            }

            Assert.That(Regex.Matches(yarn, "#pc:saint.wendel").Count, Is.GreaterThanOrEqualTo(1), "a cleric of St. Wendel blesses the dead");
            Assert.That(Regex.Matches(yarn, "#pc:mark.").Count, Is.GreaterThanOrEqualTo(1), "the Mark's stage");
        }

        [Test]
        public void OneOfEach_WalksASample_AndGetsTheirOwnOption()
        {
            var ids = ReleaseBackgrounds.Concat(ReleaseAncestries).Concat(PlayerClasses).Append("saint.wendel");
            foreach (var id in ids)
            {
                var set = Registry.OfType<TopicSetData>().FirstOrDefault(s => s.Topics.Any(t => t.Identity == id));
                if (set == null)
                {
                    continue; // its options are all on the main quest (checked by count above)
                }

                var topic = set.Topics.First(t => t.Identity == id);
                var option = $"{Identity.Tag(Registry, id)} Ask about {topic.Subject}.";
                var run = new YarnRun(As(id), option, "Goodbye") { PreferOnce = true }.Play(set.Node);
                Assert.IsTrue(run.WasOffered(option), id + " is offered " + option);
                Assert.IsTrue(run.Said(topic.Lines[0].Substring(0, 20)), id + " hears the answer");

                var other = id == "ancestry.human" ? "ancestry.elf" : id.StartsWith("ancestry.") ? "ancestry.human" : id.StartsWith("saint.") ? "saint.corvin" : id.StartsWith("class.") ? "class.wizard" : "background.farmhand";
                if (other != id)
                {
                    var stranger = new YarnRun(As(other), "Goodbye").Play(set.Node);
                    Assert.IsFalse(stranger.WasOffered(option), other + " doesn't get " + option);
                }
            }
        }
    }
}
