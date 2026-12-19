using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Lore;
using Crpg.Game.Party;
using Crpg.Game.Settings;
using Crpg.Game.Story;
using Crpg.Game.Travel;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// PT-3 (playtest #8): travel and doors made findable. Door and way-out labels, the controls list built from the
    /// real bindings, the two first-time tips, and the Encyclopedia's How to play page.
    /// </summary>
    public class DiscoverabilityTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static string ProjectFolder => "Assets/_Project";

        [TearDown]
        public void RestoreDefaults() => GameplayOptions.Apply(new GameplayOptionsData());

        // ---- Labels ----

        [Test]
        public void ADoor_SaysEnterAndThePlace_AndTheInsideDoorSaysWayOut()
        {
            Assert.AreEqual("Enter: Gerta Stone's House", WayLabels.Door("Gerta Stone's House", false));
            Assert.AreEqual(WayLabels.WayOut, WayLabels.Door("Gerta Stone's House", true));
            Assert.AreEqual("Enter: the building", WayLabels.Door("  ", false), "never a bare \"Enter: \"");
        }

        [Test]
        public void ADoorwayToAnotherScene_SaysEnter_AndARoadSaysHowToTravel()
        {
            Assert.AreEqual("Enter: Old Dell", WayLabels.Exit("Door to Old Dell", "Exit Door to Old Dell", "Silverdell"), "the name says where");
            Assert.AreEqual("Enter: The Chapel", WayLabels.Exit("Chapel door", "Exit Chapel door", "The Chapel"), "the scene's place name");
            Assert.AreEqual("Enter: Chapel door", WayLabels.Exit("Chapel door", "Exit Chapel door", ""), "its own name when the place is unknown");

            var road = WayLabels.Exit("Ravensmoor road south to the Burnt Mill", "Exit Ravensmoor road", "The Burnt Mill");
            StringAssert.StartsWith("Ravensmoor road south to the Burnt Mill\n", road);
            StringAssert.Contains("Shift-click: Travel", road);
            StringAssert.Contains(WayLabels.ExitLine, WayLabels.Exit("Shaft down to the Deep Works", "Exit Shaft", ""), "a shaft is a way out, not a door");
            Assert.IsFalse(WayLabels.IsDoorway("Mine gate to the Upper Workings", "Exit Mine gate"), "a gate travels");
        }

        /// <summary>Every door and way out in every built scene has a label that says what it is (read from the scene files).</summary>
        [Test]
        public void EveryDoorAndWayOut_InTheBuiltScenes_HasAClearLabel()
        {
            var scenes = Directory.GetFiles(Path.Combine(ProjectFolder, "Scenes"), "*.unity", SearchOption.AllDirectories);
            var interactableGuid = Guid(Path.Combine(ProjectFolder, "Code", "Unity", "World", "Interactable.cs.meta"));
            var doors = 0;
            var exits = 0;
            var problems = new List<string>();
            foreach (var scene in scenes)
            {
                foreach (var (kind, name, target) in Ways(File.ReadAllText(scene), interactableGuid))
                {
                    var where = $"{Path.GetFileNameWithoutExtension(scene)}: \"{name}\"";
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        problems.Add(where + " has no name");
                        continue;
                    }

                    if (kind == DoorKind)
                    {
                        doors++;
                        var label = WayLabels.Door(name, name == WayLabels.WayOut);
                        if (name != WayLabels.WayOut && !label.StartsWith(WayLabels.EnterPrefix + name))
                        {
                            problems.Add($"{where} reads \"{label}\"");
                        }
                    }
                    else
                    {
                        exits++;
                        var place = LoadingTips.PlaceName(Registry, target);
                        var label = WayLabels.Exit(name, name, place);
                        if (WayLabels.IsDoorway(name, name) ? label.Length <= WayLabels.EnterPrefix.Length || !label.StartsWith(WayLabels.EnterPrefix) : !label.Contains(WayLabels.ExitLine))
                        {
                            problems.Add($"{where} reads \"{label}\"");
                        }

                        if (string.IsNullOrWhiteSpace(target))
                        {
                            problems.Add(where + " leads nowhere");
                        }
                    }
                }
            }

            Assert.Greater(doors, 4, "the town's doors were found in the scene files");
            Assert.Greater(exits, 4, "the ways between scenes were found in the scene files");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        // ---- Controls ----

        [Test]
        public void TheControlsList_HasEveryBinding_WithItsKeys_BetweenTheMouseAndTheFixedKeys()
        {
            var bindings = new[]
            {
                new KeyValuePair<string, string>("Character Sheet", "C"),
                new KeyValuePair<string, string>("Pan Up", "W / Up Arrow"),
                new KeyValuePair<string, string>("Action 3", "3"),
                new KeyValuePair<string, string>("Something New", ""),
            };
            var lines = ControlsGuide.Build(bindings);

            var keys = lines.Where(l => l.Group == ControlsGuide.KeysGroup).ToList();
            CollectionAssert.AreEqual(bindings.Select(b => b.Key), keys.Select(l => l.Action), "every binding, in order");
            Assert.AreEqual("W / Up Arrow", keys[1].Input, "the keys as bound");
            Assert.AreEqual("(not set)", keys[3].Input, "an unbound action still shows");
            Assert.AreEqual("Something New", keys[3].Does, "an action it doesn't know keeps its own name");
            StringAssert.Contains("button 3", keys[2].Does);

            Assert.AreEqual(ControlsGuide.MouseGroup, lines.First().Group);
            Assert.AreEqual(ControlsGuide.FixedGroup, lines.Last().Group);
            Assert.IsTrue(lines.Any(l => l.Group == ControlsGuide.MouseGroup && l.Input.Contains("door") && l.Does.Contains("Enter")), "how to go in");
            Assert.IsTrue(lines.Any(l => l.Group == ControlsGuide.MouseGroup && l.Input.Contains("Travel")), "how to travel");

            var text = ControlsGuide.AsText(lines);
            foreach (var line in lines)
            {
                StringAssert.Contains(line.Input, text);
            }
        }

        /// <summary>Every action the game binds (read from GameInput's source) has its own plain description.</summary>
        [Test]
        public void EveryBoundAction_InTheGame_IsDescribed()
        {
            var source = File.ReadAllText(Path.Combine(ProjectFolder, "Code", "Unity", "Settings", "GameInput.cs"));
            var actions = Regex.Matches(source, "Button\\(map, \"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).Where(a => !a.EndsWith(" ")).ToList(); // "Action " + i: the action bar, checked below
            Assert.Greater(actions.Count, 10, "the bindings were found");
            foreach (var action in actions)
            {
                Assert.AreNotEqual(action, ControlsGuide.Describe(action), $"\"{action}\" says what it does");
            }

            Assert.AreNotEqual("Action 7", ControlsGuide.Describe("Action 7"), "the action bar's keys");
        }

        // ---- Tips and the How to play page ----

        [Test]
        public void TheTravelAndDoorTips_AreData_AndSayHow()
        {
            var travel = Registry.OfType<HintData>().Single(h => h.Trigger == HintData.NearExit);
            var doors = Registry.OfType<HintData>().Single(h => h.Trigger == HintData.NearDoor);
            StringAssert.Contains("Travel", travel.Text);
            StringAssert.Contains("Shift-click", travel.Text);
            StringAssert.Contains("Enter", doors.Text);
            Assert.Greater(travel.Order, Registry.OfType<HintData>().Single(h => h.Trigger == HintData.Exploring).Order, "after the getting-around tip");
        }

        [Test]
        public void TheTips_ShowOnceEach()
        {
            var hints = new TutorialHints(Registry, new PlayerOptions());
            GameplayOptions.Hints = true;
            Assert.IsNotNull(hints.Fire(HintData.NearExit));
            Assert.IsNull(hints.Fire(HintData.NearExit), "once only");
            Assert.IsNotNull(hints.Fire(HintData.NearDoor));
        }

        [Test]
        public void TheHowToPlayPage_IsARulesPage_OpenFromTheStart()
        {
            var party = new PartyState(Registry);
            var page = Encyclopedia.Find(party, "ency.how-to-play");
            Assert.IsNotNull(page, "open to a new party");
            Assert.AreEqual("Rules", page.Category);
            StringAssert.Contains("Travel", page.Text);
            StringAssert.Contains("Enter", page.Text);
            StringAssert.Contains("Options", page.Text, "points to the keys that can be changed");
        }

        // ---- Reading the scene files ----

        private const int DoorKind = 8;
        private const int ExitKind = 4;

        private static string Guid(string metaPath) =>
            File.ReadAllLines(metaPath).First(l => l.StartsWith("guid:")).Substring(5).Trim();

        /// <summary>(kind, display name, target scene) of every door (8) and way out (4) in a scene file.</summary>
        private static IEnumerable<(int kind, string name, string target)> Ways(string yaml, string guid)
        {
            foreach (var block in yaml.Split(new[] { "\n--- " }, System.StringSplitOptions.None).Where(b => b.Contains("guid: " + guid)))
            {
                var kind = Field(block, "kind");
                if (!int.TryParse(kind, out var k) || (k != DoorKind && k != ExitKind))
                {
                    continue;
                }

                yield return (k, Unquote(Field(block, "displayName")), Field(block, "targetScene"));
            }
        }

        private static string Field(string block, string name)
        {
            var match = Regex.Match(block, "^  " + name + ": ?(.*)$", RegexOptions.Multiline);
            return match.Success ? match.Groups[1].Value.TrimEnd('\r').Trim() : string.Empty;
        }

        private static string Unquote(string value) =>
            value.Length >= 2 && value[0] == '\'' && value[value.Length - 1] == '\'' ? value.Substring(1, value.Length - 2).Replace("''", "'") : value;
    }
}
