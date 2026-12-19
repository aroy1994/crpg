using System;
using System.Linq;
using NUnit.Framework;
using UMA;
using UnityEditor;
using UnityEditor.Compilation;

namespace Crpg.Tests.Uma
{
    /// <summary>
    /// Playtest 2026-12-19 #11: UMA's "Welcome to UMA" window stays shut when the editor opens, and it (with the rest of
    /// UMA's editor-only windows) can never end up in the built game. Needs UMA imported (Tools/Setup/install-uma.ps1).
    /// </summary>
    public class UmaWelcomeTests
    {
        /// <summary>The session key Crpg.Editor.Uma.UmaWelcomeOff sets (UMA's own "startup check done" key).</summary>
        private const string StartupCheckCompleteKey = "UMA.WelcomeToUMA.StartupCheckComplete";

        private static Type WelcomeWindow =>
            AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UMA.WelcomeToUMA", false)).FirstOrDefault(t => t != null);

        [Test]
        public void WelcomeWindow_DoesNotShowAtStartup()
        {
            Assume.That(WelcomeWindow, Is.Not.Null, "UMA is not set up on this computer");

            Assert.IsTrue(SessionState.GetBool(StartupCheckCompleteKey, false), "UMA's startup check is marked done before it runs");
            var settings = AssetDatabase.FindAssets("t:" + nameof(UMASettings))
                .Select(g => AssetDatabase.LoadAssetAtPath<UMASettings>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(s => s != null).ToList();
            Assert.Greater(settings.Count, 0, "UMA's settings asset is there");
            foreach (var each in settings)
            {
                Assert.IsFalse(each.showWelcomeToUMA, AssetDatabase.GetAssetPath(each) + ": show at startup is off");
            }
        }

        [Test]
        public void WelcomeWindow_IsEditorOnly_AndNotInThePlayerBuild()
        {
            var window = WelcomeWindow;
            Assume.That(window, Is.Not.Null, "UMA is not set up on this computer");

            var editorAssembly = window.Assembly.GetName().Name;
            var player = CompilationPipeline.GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies);
            Assert.IsFalse(player.Any(a => a.name == editorAssembly), editorAssembly + " is not compiled into the game");

            // No player assembly compiles any of UMA's welcome-window scripts. (A few UMA editor scripts do sit inside its
            // runtime assembly, but each is wrapped in #if UNITY_EDITOR, so they're empty in a build.)
            var stray = player.SelectMany(a => a.sourceFiles.Select(f => (a.name, f)))
                .Where(x => x.f.Replace('\\', '/').Contains("/UMA/") && System.IO.Path.GetFileName(x.f).IndexOf("Welcome", StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(x => x.name + ": " + x.f).ToList();
            Assert.IsEmpty(stray, "UMA welcome-window scripts in a player assembly:\n" + string.Join("\n", stray));
        }
    }
}
