using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Audio;
using NUnit.Framework;
using UnityEngine;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// QB-13, the detail sweep (non-text): hover boxes that really show in the game, a hover state on everything
    /// pressable, the same click for every pressable thing, the map's window sounds, the end screen's music, a voice
    /// for every human foe, and the town horses on their Meshy model.
    /// </summary>
    public class QbDetailSweepTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static string Project => Path.Combine(Application.dataPath, "_Project");

        private static string Code(string relative) => File.ReadAllText(Path.Combine(Project, "Code", relative));

        [Test]
        public void GameUi_NeverSetsTheEditorOnlyTooltip()
        {
            foreach (var file in Directory.GetFiles(Path.Combine(Project, "Code", "UI"), "*.cs", SearchOption.AllDirectories))
            {
                Assert.IsFalse(Regex.IsMatch(File.ReadAllText(file), @"\.tooltip\s*="),
                    $"{Path.GetFileName(file)} sets VisualElement.tooltip, which only shows in the Editor: use HoverTip or UiKit.Tip");
            }
        }

        [Test]
        public void EveryPressableKind_HasAHoverStateThatChangesHowItLooks()
        {
            var uss = File.ReadAllText(Path.Combine(Project, "UI", "Styles", "crpg.uss"));
            var looks = new Regex(@"(^|[\s;{])(color|border-color|background-color|background-image|-unity-background-image-tint-color)\s*:");
            foreach (var selector in new[] { ".crpg-button:hover", ".crpg-button--quiet:hover", ".option:hover", ".quick-card:hover", ".portrait:hover", ".member-tab:hover", ".swatch:hover", ".map-pin:hover", ".map-legend-row:hover" })
            {
                var bodies = RuleBodies(uss, selector).ToList();
                Assert.IsNotEmpty(bodies, selector + " has no rule");

                // The quiet buttons' old rule only took the skin's picture away: some rule must add a look of its own.
                Assert.IsTrue(bodies.Any(b => looks.Matches(b).Cast<Match>().Any(m => !(m.Groups[2].Value == "background-image" && b.Contains("none")))),
                    selector + " changes nothing anyone can see");
            }
        }

        [Test]
        public void EverythingPressable_ClicksAndTicks_ThroughActOnPress()
        {
            var kit = Code(Path.Combine("UI", "Common", "UiKit.cs"));
            var start = kit.IndexOf("public static void ActOnPress(", System.StringComparison.Ordinal);
            var body = kit.Substring(start, kit.IndexOf("TrickleDown.TrickleDown", start, System.StringComparison.Ordinal) - start);
            StringAssert.Contains("AudioIds.UiClick", body);
            StringAssert.Contains("AudioIds.UiHover", body);
            StringAssert.DoesNotContain("new Button(onClick)", kit, "a swatch acts on the press and clicks like the rest");
        }

        [Test]
        public void TheMap_OpensAndShutsWithTheWindowSounds_AndTheEndScreenAsksForItsMusic()
        {
            var map = Code(Path.Combine("UI", "Exploration", "MapView.cs"));
            StringAssert.Contains("AudioIds.UiOpen", map);
            StringAssert.Contains("AudioIds.UiClose", map);
            StringAssert.Contains("AudioIds.MusicVictory", Code(Path.Combine("UI", "Story", "EndPanel.cs")));
            Assert.IsTrue(Registry.TryGet<AudioCueData>(AudioIds.MusicVictory, out var victory) && victory.Clips.Count > 0, "the end screen's music has a clip");
        }

        [Test]
        public void EveryHumanFoe_GruntsWhenHit_AndTheSpiderAndBatAreHeard()
        {
            foreach (var creature in Registry.OfType<CreatureData>().Where(c => c.Traits.Contains("trait.human")))
            {
                Assert.AreEqual(AudioIds.CreatureHuman, creature.Sound, creature.Id);
            }

            Assert.AreEqual(AudioIds.CreatureCrawler, Registry.Get<CreatureData>("creature.hunting-spider").Sound);
            Assert.AreEqual(AudioIds.CreatureRat, Registry.Get<CreatureData>("creature.giant-bat").Sound);
        }

        [Test]
        public void TheTownHorses_WearTheRiggedMeshyHorse()
        {
            var horses = Registry.OfType<AnimalSetData>().SelectMany(s => s.Groups).Where(g => g.Kind == "horse").ToList();
            Assert.IsNotEmpty(horses);
            Assert.IsTrue(horses.All(g => g.Model == "meshy-animals/horse"), "a horse with no model is skipped outside developer mode");
            Assert.IsTrue(horses.All(g => g.Tethered), "tied up: at the stable and the camp's lines");
        }

        /// <summary>
        /// CLAUDE.md, the one developer switch: every floating label in the story scenes (area names, encounter names,
        /// path notes) carries DevOnly, so a release build hides it. ReleaseModeTests checks the opening while it runs;
        /// this reads all the story scenes as they were built.
        /// </summary>
        [Test]
        public void EveryWorldLabelInTheStoryScenes_IsDeveloperOnly()
        {
            var devOnly = Regex.Match(File.ReadAllText(Path.Combine(Project, "Code", "Unity", "Session", "DevOnly.cs.meta")), @"guid: ([0-9a-f]{32})").Groups[1].Value;
            foreach (var scene in new[] { "Opening_Deepdelve", "Silverdell", "Chapel_StWendel", "Mine_UpperWorkings", "Mine_DeepWorks", "Mine_Breach", "Road_BurntMill" })
            {
                var path = Path.Combine(Project, "Scenes", scene + ".unity");
                Assert.IsTrue(File.Exists(path), path);
                var names = new Dictionary<string, string>();
                var objectOfTransform = new Dictionary<string, string>();
                var fatherOf = new Dictionary<string, string>();
                var marked = new HashSet<string>();
                var labels = new List<string>();
                foreach (var doc in Regex.Split(File.ReadAllText(path), @"\r?\n(?=--- !u!)"))
                {
                    var head = Regex.Match(doc, @"^--- !u!(\d+) &(-?\d+)");
                    if (!head.Success)
                    {
                        continue;
                    }

                    var type = head.Groups[1].Value;
                    var owner = Regex.Match(doc, @"m_GameObject: \{fileID: (-?\d+)").Groups[1].Value;
                    switch (type)
                    {
                        case "1":
                            names[head.Groups[2].Value] = Regex.Match(doc, @"m_Name: (.*)").Groups[1].Value.Trim();
                            break;
                        case "4":
                            objectOfTransform[head.Groups[2].Value] = owner;
                            fatherOf[owner] = Regex.Match(doc, @"m_Father: \{fileID: (-?\d+)").Groups[1].Value;
                            break;
                        case "114":
                            if (doc.Contains(devOnly))
                            {
                                marked.Add(owner);
                            }

                            break;
                        case "102":
                            labels.Add(owner);
                            break;
                    }
                }

                bool Hidden(string gameObject)
                {
                    for (var i = 0; i < 64 && !string.IsNullOrEmpty(gameObject); i++)
                    {
                        if (marked.Contains(gameObject))
                        {
                            return true;
                        }

                        gameObject = fatherOf.TryGetValue(gameObject, out var father) && objectOfTransform.TryGetValue(father, out var up) ? up : null;
                    }

                    return false;
                }

                var showing = labels.Where(l => !Hidden(l)).Select(l => names.TryGetValue(l, out var n) ? n : l).ToList();
                CollectionAssert.IsEmpty(showing, scene + ": world labels a release build would show");
            }
        }

        /// <summary>The bodies of the rules whose selector list names <paramref name="selector"/> exactly.</summary>
        private static IEnumerable<string> RuleBodies(string uss, string selector)
        {
            var text = Regex.Replace(uss, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
            foreach (Match rule in Regex.Matches(text, @"([^{}]+)\{([^{}]*)\}"))
            {
                if (rule.Groups[1].Value.Split(',').Any(s => s.Trim() == selector))
                {
                    yield return rule.Groups[2].Value;
                }
            }
        }
    }
}
