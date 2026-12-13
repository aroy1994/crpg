using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Unity.Content;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.MainQuestTownSceneTests;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// U-1: Talk on a companion in the party opens their current conversation: their quest when it's ready, its next
    /// step while it's open, then approval and idle lines. Banter is switched off so only Talk starts anything.
    /// </summary>
    public class CompanionTalkSceneTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            StoryDirector.BanterOn = true;
            Time.timeScale = 1f;
            GameSession.Clear();
            yield return null;
        }

        private static PartyState InTown(params string[] companionBuilds)
        {
            var party = BreachStorySceneTests.IntoTheBreach();
            foreach (var flag in new[] { "flag.m4-vane-visited", "flag.m4-vane-refused", "flag.m4-rook-noticed", "flag.m2-rook-questioned" })
            {
                party.Flags.Set(flag, true);
            }

            foreach (var build in companionBuilds)
            {
                party.Add(ContentSource.Registry.Get<BuildData>(build).Clone());
            }

            return party;
        }

        private static PartyMember Member(PartyState party, string companionId) => party.Members.First(m => m.Build.CompanionId == companionId);

        [UnityTest]
        public IEnumerator Talk_IdleLines_AndOnlyForCompanions()
        {
            var party = InTown("build.wren-ashby");
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            Assert.IsFalse(StoryDirector.Instance.TalkTo(party.MainCharacter), "the main character has no Talk");
            Assert.IsTrue(StoryDirector.Instance.TalkTo(Member(party, "companion.wren-ashby")));
            yield return Talk("Talk_Wren", Prefer("What do you make of Silverdell"));
            Assert.IsFalse(party.Flags.GetBool("flag.c1-started"), "no ledger yet: no quest");
        }

        [UnityTest]
        public IEnumerator Talk_StartsWrensQuest_WhenItsReady()
        {
            var party = InTown("build.wren-ashby");
            party.Flags.Set("flag.m5-evidence-found", true);
            party.Standing.Set("companion.wren-ashby", 35, "test: Loyal");
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            Assert.IsTrue(StoryDirector.Instance.TalkTo(Member(party, "companion.wren-ashby")));
            yield return Talk("Talk_Wren (C1)", Prefer("Then we'll find him together"));
            Assert.IsTrue(party.Flags.GetBool("flag.c1-started"));
            Assert.AreEqual("active", party.Quests.StateOf("quest.c1-burned-village"));

            // Talking again gives the next step, not the start again.
            Assert.IsTrue(StoryDirector.Instance.TalkTo(Member(party, "companion.wren-ashby")));
            yield return Talk("Talk_Wren (C1 open)", Prefer("Nothing"));
            Assert.AreEqual("active", party.Quests.StateOf("quest.c1-burned-village"));
        }

        [UnityTest]
        public IEnumerator Talk_StartsTobssQuest_AfterM5()
        {
            var party = InTown("build.tobs");
            party.Flags.Set("flag.m5-done", true);
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            Assert.IsTrue(StoryDirector.Instance.TalkTo(Member(party, "companion.tobias-underhill")));
            yield return Talk("Talk_Tobs (C2)", Prefer());
            Assert.IsTrue(party.Flags.GetBool("flag.c2-started"));
        }
    }
}
