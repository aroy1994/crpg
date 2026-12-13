#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.IO;
using Crpg.Data;
using Crpg.Unity.Characters;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>V-2: portraits in use: Rook in dialogue with the companions on the party bar, a quest giver in the journal, and the player's appearance portraits.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator V2_PortraitsInUse()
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
            var party = TownLifeSceneTests.TownAt(11);
            foreach (var companion in new[] { "companion.wren-ashby", "companion.tobias-underhill", "companion.aurelian-vance" })
            {
                party.JoinParty(companion);
            }

            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);
            StopTalk();

            // Rook in dialogue, the companions on the party bar.
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            StoryDirector.Instance.Queue("Silverdell_Rook");
            var start = Time.realtimeSinceStartup;
            while (!(screens.Dialogue.IsWaitingOnLine && screens.Dialogue.Speaker == "Inquisitor Rook") && Time.realtimeSinceStartup - start < 10f)
            {
                yield return null;
            }

            Assert.AreEqual("Inquisitor Rook", screens.Dialogue.Speaker);
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("V-2-2");
            StopTalk();

            // A quest from Rook in the journal, with his face beside his name.
            party.Quests.Start("quest.s5-witch");
            yield return new WaitForSeconds(0.3f);
            screens.OpenJournal(true);
            screens.Journal.SelectQuest("quest.s5-witch");
            screens.OpenJournal(false);
            screens.OpenJournal(true);
            yield return new WaitForSeconds(1f);
            yield return CaptureWithUi("V-2-3");
            screens.OpenJournal(false);

            // The player's own appearance, painted over the three backgrounds.
            var hero = ContentSource.Registry.Get<BuildData>("build.quickstart-fighter").Clone();
            var strip = new Texture2D(PortraitStudio.ShotWidth * 3, PortraitStudio.ShotHeight, TextureFormat.RGB24, false);
            for (var i = 0; i < 3; i++)
            {
                hero.Portrait = Crpg.Game.Characters.CreationCatalog.AppearancePortraits[i].Id;
                strip.SetPixels(i * PortraitStudio.ShotWidth, 0, PortraitStudio.ShotWidth, PortraitStudio.ShotHeight, PortraitLibrary.For(hero).GetPixels());
            }

            strip.Apply();
            File.WriteAllBytes(Path.Combine(Folder, "V-2-4.png"), strip.EncodeToPNG());

            // A fight: the companions' faces on their turn-order tiles.
            yield return MainQuestTownSceneTests.Go(SceneNames.MineDeepWorks, "deep.from-upper");
            yield return FightAt("encounter.mine-flooded-gallery", new Vector3(-3f, 0f, 2f));
            yield return CaptureWithUi("V-2-5");
            StoryDirector.BanterOn = true;
        }
    }
}

#endif
