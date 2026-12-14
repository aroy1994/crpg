#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using Crpg.Data;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>Z-5: the Journal's Library tab with texts found in every section.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator Z5_Library()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            GameSession.Clear();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            StoryDirector.BanterOn = false;
            Crpg.Unity.Settings.OptionsService.Current.Gameplay.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Hints = false;

            var party = MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);
            StopTalk();

            // Several texts found, some of each kind: lore books, older readables, and Elder script read and unread.
            var registry = Crpg.Unity.Content.ContentSource.Registry;
            party.Flags.Set(registry.Get<BookData>("book.elder-floor-ring").RenderedFlag, true);
            foreach (var id in new[]
            {
                "book.saints-primer", "book.silverdell-founding", "readable.coombs-log", "book.soldiers-memoir", "book.compact-handbook",
                "book.miners-note", "readable.vane-letter", "book.banner-grievance",
                "readable.wendel-plaque", "book.hedge-rhyme", "book.elder-floor-ring", "book.elder-tablet",
                "readable.notice-board", "book.wendel-day-notice", "book.grey-company-articles",
            })
            {
                party.Library.Read(id);
            }

            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            screens.OpenJournal(true);
            screens.Journal.ShowLibrary();
            screens.Journal.SelectText("book.saints-primer");
            screens.Journal.Refresh(party);
            Assert.IsTrue(screens.Journal.LibraryTab);
            Assert.AreEqual("book.saints-primer", screens.Journal.SelectedText);
            yield return new WaitForSeconds(0.5f);
            yield return ShadersReady();
            yield return CaptureJpg("Z-5-1");
            screens.OpenJournal(false);
        }
    }
}

#endif
