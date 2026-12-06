using System.Collections;
using System.Linq;
using Crpg.UI.Dialogue;
using NUnit.Framework;
using UnityEngine;

namespace Crpg.Tests.PlayMode
{
    /// <summary>Plays a conversation the way a player would: wait for a line or options, then continue or pick.</summary>
    public static class DialogueDriver
    {
        private static int _linesDone;
        private static int _optionsDone;

        /// <summary>Call when a conversation starts (counters carry on between conversations in one scene).</summary>
        public static void Reset(DialoguePanel panel)
        {
            _linesDone = panel.LineCount;
            _optionsDone = panel.OptionsCount;
        }

        public static IEnumerator WaitFor(System.Func<bool> condition, string what, float seconds = 10f)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition() && Time.realtimeSinceStartup - start < seconds)
            {
                yield return null;
            }

            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        /// <summary>Waits for the next line, checks who says it (and optionally part of the text), then continues.</summary>
        public static IEnumerator Line(DialoguePanel panel, string speaker, string contains = null)
        {
            yield return WaitFor(() => panel.IsWaitingOnLine && panel.LineCount > _linesDone, $"a line from {speaker}");
            Assert.AreEqual(speaker, panel.Speaker, "speaker of: " + panel.Text);
            if (contains != null)
            {
                StringAssert.Contains(contains, panel.Text);
            }

            _linesDone = panel.LineCount;
            panel.Continue();
            yield return null;
        }

        public static IEnumerator Options(DialoguePanel panel)
        {
            yield return WaitFor(() => panel.IsWaitingOnOptions && panel.OptionsCount > _optionsDone, "options");
        }

        public static ShownOption Find(DialoguePanel panel, string contains)
        {
            var option = panel.Options.FirstOrDefault(o => o.Text.Contains(contains));
            Assert.IsNotNull(option, $"no option with \"{contains}\" among: {string.Join(" | ", panel.Options.Select(o => o.Text))}");
            return option;
        }

        /// <summary>Picks the option whose text contains <paramref name="contains"/>.</summary>
        public static IEnumerator Choose(DialoguePanel panel, string contains)
        {
            yield return Options(panel);
            var option = Find(panel, contains);
            Assert.IsTrue(option.Enabled, option.Text + " should be pickable");
            _optionsDone = panel.OptionsCount;
            panel.Choose(panel.Options.ToList().IndexOf(option) + 1);
            yield return null;
        }
    }
}
