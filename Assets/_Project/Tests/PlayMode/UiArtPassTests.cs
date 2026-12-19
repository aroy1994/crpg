using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.UI.Common;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// QB-8 (UI art pass): every screen wears the shared painted frame, the stylesheet paints every frame kind and every
    /// icon the code asks for, tooltips have a header over the rules text, and every icon sits in the same frame. Plain
    /// tests (no scene); the ones that read source files and the stylesheet run in the editor only.
    /// </summary>
    public class UiArtPassTests
    {
        private static string ProjectPath(params string[] parts) => Path.Combine(new[] { Application.dataPath, "_Project" }.Concat(parts).ToArray());

        private static string Stylesheet => File.ReadAllText(ProjectPath("UI", "Styles", "crpg.uss"));

        private static void EditorOnly()
        {
            if (!Application.isEditor)
            {
                Assert.Ignore("Reads the project's files: editor only.");
            }
        }

        /// <summary>Where each of QB-8's screens is built (screen name in UiFrame.Screens to its code under Code/UI).</summary>
        private static readonly Dictionary<string, string> ScreenCode = new Dictionary<string, string>
        {
            { "main menu", "Menu/MainMenuScreen.cs" },
            { "character creation", "Creation/CreationView.cs" },
            { "character sheet", "Party/PartyScreens.cs" },
            { "inventory", "Party/PartyScreens.cs" },
            { "journal", "Party/PartyScreens.cs" },
            { "map", "Exploration/MapView.cs" },
            { "dialogue", "Dialogue/DialoguePanel.cs" },
            { "combat HUD", "Combat/CombatHudView.cs" },
            { "options", "Menu/OptionsView.cs" },
            { "loading screen", "Common/LoadingScreen.cs" },
            { "controls", "Menu/OptionsView.cs" },
            { "first-time tips", "Story/HintPanel.cs" },
            { "tooltips", "Common/UiFrame.cs" },
            { "saves", "Menu/SaveLoadView.cs" },
            { "game menu", "Menu/GameMenuView.cs" },
            { "books and letters", "Story/ReadablePanel.cs" },
            { "end", "Story/EndPanel.cs" },
            { "travel", "Exploration/TravelLayer.cs" },
            { "exploration HUD", "Exploration/ExplorationHud.cs" },
        };

        /// <summary>"crpg-frame--wood" is UiFrame.Wood in code.</summary>
        private static string KindName(string kind) =>
            kind == UiFrame.Wood ? "Wood" : kind == UiFrame.Parchment ? "Parchment" : kind == UiFrame.Dark ? "Dark" : "Tip";

        /// <summary>The body of the stylesheet's rule for exactly <paramref name="selector"/> (the last one, as the last wins).</summary>
        private static string RuleFor(string css, string selector)
        {
            var matches = Regex.Matches(css, @"(^|\n)" + Regex.Escape(selector) + @"\s*\{([^}]*)\}");
            return matches.Count == 0 ? null : matches[matches.Count - 1].Groups[2].Value;
        }

        [Test]
        public void EveryScreen_WearsTheSharedFrame()
        {
            EditorOnly();
            foreach (var (screen, kind) in UiFrame.Screens)
            {
                Assert.IsTrue(ScreenCode.ContainsKey(screen), $"{screen}: say in this test where the screen is built");
                var code = File.ReadAllText(ProjectPath("Code", "UI", ScreenCode[screen]));
                Assert.That(code, Does.Contain("UiFrame.Apply(").Or.Contain("UiFrame.Apply<"), $"{screen} ({ScreenCode[screen]}) applies a shared frame");
                Assert.That(code, Does.Contain("UiFrame." + KindName(kind)), $"{screen} wears the {KindName(kind)} frame");
            }

            // Every QB-8 screen is in the list.
            foreach (var screen in new[] { "main menu", "character creation", "character sheet", "inventory", "journal", "map", "dialogue", "combat HUD", "options", "loading screen", "controls", "first-time tips" })
            {
                Assert.IsTrue(UiFrame.Screens.Any(s => s.screen == screen), screen);
            }
        }

        [Test]
        public void ThePartyWindows_AndTheControlsScreen_UseTheSharedTitles()
        {
            EditorOnly();
            var party = File.ReadAllText(ProjectPath("Code", "UI", "Party", "PartyScreens.cs"));
            StringAssert.Contains("UiFrame.AsTitle(UiKit.Label(title, \"window-title\"))", party, "window titles");
            StringAssert.Contains("UiFrame.AsHeader(UiKit.Box(\"window-header\"))", party, "window headers");
            var options = File.ReadAllText(ProjectPath("Code", "UI", "Menu", "OptionsView.cs"));
            StringAssert.Contains("UiFrame.AsTitle(UiKit.Label(group.Key, \"controls-group\"))", options, "the controls list's group titles");
        }

        [Test]
        public void TheStylesheet_PaintsEveryFrameKind_WithAPictureThatExists()
        {
            EditorOnly();
            var css = Stylesheet;
            foreach (var kind in UiFrame.Kinds.Concat(new[] { UiFrame.Header, UiFrame.Rule, UiIcons.FrameClass }))
            {
                var rule = RuleFor(css, "." + kind);
                Assert.IsNotNull(rule, $".{kind} has a rule");
                var url = Regex.Match(rule, "background-image:\\s*url\\(\"\\.\\./Skin/Painted/([^\"]+)\"\\)");
                Assert.IsTrue(url.Success, $".{kind} uses a painted picture from Skin/Painted");
                Assert.IsTrue(File.Exists(ProjectPath("UI", "Skin", "Painted", url.Groups[1].Value)), $".{kind}: {url.Groups[1].Value} exists");
            }

            // The title class sets the title serif.
            StringAssert.Contains("Cinzel SDF.asset", css.Substring(css.IndexOf("==== QB-8", System.StringComparison.Ordinal)), "QB-8 sets the title font");
        }

        [Test]
        public void EveryPaintedPicture_TheStylesheetNames_Exists_WithItsMeta()
        {
            EditorOnly();
            var names = Regex.Matches(Stylesheet, "url\\(\"\\.\\./Skin/Painted/([^\"]+)\"\\)").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
            Assert.Greater(names.Count, 10);
            foreach (var name in names)
            {
                var path = ProjectPath("UI", "Skin", "Painted", name.Replace('/', Path.DirectorySeparatorChar));
                Assert.IsTrue(File.Exists(path), name);
                Assert.IsTrue(File.Exists(path + ".meta"), name + ".meta (made by Tools/UI/build-ui-art.mjs)");
            }
        }

        [Test]
        public void EveryUiIcon_TheCodeAsksFor_HasAPicture()
        {
            EditorOnly();
            var css = Stylesheet;
            var code = string.Join("\n", Directory.GetFiles(ProjectPath("Code", "UI"), "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
            var keys = Regex.Matches(code, "UiIcons\\.Beside\\([^,]+,\\s*\"([a-z-]+)\"\\)").Cast<Match>().Select(m => m.Groups[1].Value)
                .Concat(Regex.Matches(code, "\\? \"([a-z-]+)\" : tab == QuestStatus\\.Completed \\? \"([a-z-]+)\" : \"([a-z-]+)\"").Cast<Match>()
                    .SelectMany(m => new[] { m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value }))
                .Distinct().ToList();
            Assert.GreaterOrEqual(keys.Count, 10, "the journal tabs and the toolbar have icons");
            foreach (var key in keys)
            {
                StringAssert.Contains($".ui-icon--{key} {{ background-image: url(\"../Skin/Painted/Icons/ui-{key}.png\"); }}", css, key);
            }
        }

        [Test]
        public void Apply_GivesTheFrame_AndExactlyOneKind()
        {
            var panel = UiFrame.Apply(new VisualElement(), UiFrame.Wood);
            Assert.IsTrue(panel.ClassListContains(UiFrame.Frame));
            Assert.IsTrue(panel.ClassListContains(UiFrame.Wood));
            UiFrame.Apply(panel, UiFrame.Parchment);
            Assert.IsTrue(panel.ClassListContains(UiFrame.Parchment));
            Assert.IsFalse(panel.ClassListContains(UiFrame.Wood), "one kind at a time");
        }

        [Test]
        public void EveryIcon_SitsInTheSameFrame_WithItsPictureInside()
        {
            foreach (var (kind, key) in new[] { ("action-icon", "strike"), ("item-icon", "weapon"), ("condition-icon", "prone"), ("ui-icon", "journal") })
            {
                var icon = UiIcons.Icon(kind, key);
                Assert.IsTrue(icon.ClassListContains(kind), kind);
                Assert.IsTrue(icon.ClassListContains(UiIcons.FrameClass), kind + " is framed");
                var glyph = icon.Q(className: $"{kind}--{key}");
                Assert.IsNotNull(glyph, kind + ": the picture is inside the frame");
                Assert.IsTrue(glyph.ClassListContains(UiIcons.GlyphClass));
            }

            var button = new Button { text = "Library (3)" };
            var wrap = UiIcons.Beside(button, "library");
            Assert.AreSame(button, wrap.Q<Button>(), "the button keeps its own text and size");
            Assert.AreEqual("Library (3)", button.text);
            Assert.IsNotNull(wrap.Q(className: "ui-icon--library"));
        }

        [TestCase("<b>Longsword</b> (level 0)\nA straight blade.", "Longsword (level 0)", "A straight blade.")]
        [TestCase("<b>Athletics (Trained)</b>: +7\n  +4 Strength\n  +3 trained", "Athletics (Trained): +7", "  +4 Strength\n  +3 trained")]
        [TestCase("<b>Spells</b>", "Spells", null)]
        [TestCase("Just a description with no name.", null, "Just a description with no name.")]
        [TestCase("", null, null)]
        public void TipFormat_SplitsTheHeader_FromTheRulesText(string text, string header, string body)
        {
            Assert.AreEqual((header, body), TipFormat.Split(text));
        }

        [Test]
        public void TheHoverBox_HasAHeader_ARule_AndTheRulesText_InTheTipFrame()
        {
            var root = new VisualElement();
            var tip = new HoverTip(root);
            Assert.IsNull(tip.Text, "hidden at first");
            tip.ShowAt("<b>Off-Guard</b>\nYou take a −2 circumstance penalty to AC.", Vector2.zero);

            var box = tip.Box;
            Assert.IsTrue(box.ClassListContains(TipBox.BoxClass));
            Assert.IsTrue(box.ClassListContains(UiFrame.Tip), "the tip frame");
            var header = box.Q<Label>(className: TipBox.HeaderClass);
            var body = box.Q<Label>(className: TipBox.BodyClass);
            Assert.AreEqual("Off-Guard", header.text);
            Assert.IsTrue(header.ClassListContains(UiFrame.Title), "the header is set in the title serif");
            Assert.AreEqual(DisplayStyle.Flex, header.style.display.value);
            Assert.AreEqual(DisplayStyle.Flex, box.Q(className: TipBox.RuleClass).style.display.value);
            StringAssert.StartsWith("You take", body.text);
            StringAssert.Contains("Off-Guard", tip.Text, "the whole text is kept");

            // A text with no name shows the body alone: no empty header, no rule.
            tip.ShowAt("Plain words.", Vector2.zero);
            Assert.AreEqual(DisplayStyle.None, header.style.display.value);
            Assert.AreEqual(DisplayStyle.None, box.Q(className: TipBox.RuleClass).style.display.value);
            Assert.AreEqual("Plain words.", body.text);
        }
    }
}
