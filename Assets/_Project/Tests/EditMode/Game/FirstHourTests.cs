using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Dialogue;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>V-4: the first hour's hints, the loading-screen tips and the place names on the loading screen.</summary>
    public class FirstHourTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [Test]
        public void EveryFirstHourMoment_HasAHint()
        {
            var expected = new Dictionary<string, string>
            {
                { HintData.Exploring, "hint.move" },
                { HintData.CombatStarted, "hint.combat" },
                { HintData.PlayerTurn, "hint.action-bar" },
                { HintData.FightWon, "hint.rest" },
                { HintData.QuestStarted, "hint.quest" },
                { HintData.CompanionJoined, "hint.companion" },
                { HintData.MarkWhisper, "hint.mark-whisper" },
            };
            foreach (var pair in expected)
            {
                Assert.AreEqual(pair.Key, Registry.Get<HintData>(pair.Value).Trigger, pair.Value);
            }

            // Moving first, then the fight, then its action bar, in the Journal's list.
            Assert.Less(Registry.Get<HintData>("hint.move").Order, Registry.Get<HintData>("hint.combat").Order);
            Assert.Less(Registry.Get<HintData>("hint.combat").Order, Registry.Get<HintData>("hint.action-bar").Order);
        }

        [Test]
        public void HintMoments_AreReported()
        {
            var raised = new List<string>();
            void Listen(string trigger) => raised.Add(trigger);
            HintEvents.Raised += Listen;
            try
            {
                var party = new PartyState(Registry);
                HintEvents.CheckState(party, exploring: true);
                CollectionAssert.Contains(raised, HintData.Exploring);
                raised.Clear();
                HintEvents.CheckState(party);
                CollectionAssert.DoesNotContain(raised, HintData.Exploring, "not while talking or fighting");

                new DialogueApi(party).JoinParty("companion.wren-ashby");
                CollectionAssert.Contains(raised, HintData.CompanionJoined);
            }
            finally
            {
                HintEvents.Raised -= Listen;
            }
        }

        [Test]
        public void Tips_AreShort_AndWaitForRealFlags()
        {
            var tips = Registry.OfType<TipData>().ToList();
            Assert.GreaterOrEqual(tips.Count, 10);
            foreach (var tip in tips)
            {
                Assert.Less(tip.Text.Split(' ').Length, 30, tip.Id);
                Assert.IsFalse(tip.Text.Contains("Vigil") || tip.Text.Contains("ward stone"), tip.Id + " gives nothing away");
                if (!string.IsNullOrEmpty(tip.AfterFlag))
                {
                    Assert.IsTrue(Registry.Contains(tip.AfterFlag), $"{tip.Id}: {tip.AfterFlag} exists");
                    Assert.AreEqual(FlagType.Bool, Registry.Get<FlagData>(tip.AfterFlag).Type, tip.Id);
                }
            }
        }

        [Test]
        public void MarkTips_WaitUntilThePlayerIsMarked()
        {
            var party = new PartyState(Registry);
            var before = LoadingTips.Allowed(Registry, party.Flags).Select(t => t.Id).ToList();
            CollectionAssert.DoesNotContain(before, "tip.mark-gifts");
            CollectionAssert.Contains(before, "tip.three-actions");
            party.Flags.Set("flag.m1-marked", true);
            CollectionAssert.Contains(LoadingTips.Allowed(Registry, party.Flags).Select(t => t.Id).ToList(), "tip.mark-gifts");

            // Without a party (the main menu) only the tips with no flag are allowed.
            Assert.IsTrue(LoadingTips.Allowed(Registry, null).All(t => string.IsNullOrEmpty(t.AfterFlag)));
            Assert.AreEqual(LoadingTips.Allowed(Registry, null)[0], LoadingTips.Pick(Registry, null, n => 0));
        }

        [Test]
        public void LoadingScreen_NamesThePlace()
        {
            Assert.AreEqual("Silverdell", LoadingTips.PlaceName(Registry, "Silverdell"), "a town of several areas");
            Assert.AreEqual("The Burnt Mill", LoadingTips.PlaceName(Registry, "Road_BurntMill"));
            Assert.AreEqual("The Deepdelve Gate", LoadingTips.PlaceName(Registry, "Opening_Deepdelve"));
            Assert.AreEqual(string.Empty, LoadingTips.PlaceName(Registry, "MainMenu"));
        }
    }
}
