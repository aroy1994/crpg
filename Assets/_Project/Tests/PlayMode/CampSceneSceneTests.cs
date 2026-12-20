using System.Collections;
using System.Linq;
using Crpg.Game.World;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// FF-12: Rest opens the camp scene at three kinds of rest spot: the Grey Company's fire, the Lucky Strike's hearth,
    /// and out in the field (the mine), where the party lights its own fire. The party sits round it, the scene runs,
    /// a camp conversation plays, and the night's rest follows; "just sleep" skips the evening.
    /// </summary>
    public class CampSceneSceneTests
    {
        private const string Wren = "companion.wren-ashby";

        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            CampSceneDirector.Skip = false;
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            CampScene.End();
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Resting_IsACampScene_AtTheCompanyFire_TheInnHearth_AndInTheField()
        {
            var party = TownLifeSceneTests.TownAt(21);
            party.JoinParty(Wren);
            party.Flags.Set("flag.m2-wren-volunteered", true);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);

            // The Grey Company's fire: the whole evening, with Wren's first-night talk.
            yield return Camp(new Vector3(28f, 0f, -30f), "company", 1);
            Assert.IsTrue(party.Quests.BanterSeen.Contains("banter.camp-wren-first-night"), "tonight's camp talk was heard");

            // The Lucky Strike's hearth, a day later.
            party.Clock.Advance(24 * 60);
            yield return Camp(new Vector3(15.5f, 0f, 9.5f), "inn", 1);

            // Out in the field: the party lights its own fire; "just sleep" skips the evening.
            party.Clock.Advance(24 * 60);
            yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");
            yield return new WaitForSeconds(1f);
            yield return Camp(null, "outdoors", 2);
        }

        private static IEnumerator Camp(Vector3? at, string kind, int firstChoice)
        {
            var exploration = ExplorationController.Instance;
            if (at.HasValue)
            {
                foreach (var member in Object.FindAnyObjectByType<PartyController>().Members)
                {
                    NavMesh.SamplePosition(at.Value, out var hit, 3f, NavMesh.AllAreas);
                    member.Agent.Warp(hit.position);
                }
            }

            exploration.Tick();
            yield return null;
            Assert.IsNull(exploration.WhyCantRest, kind + ": a place to rest");

            var rested = false;
            System.Action onRest = () => rested = true;
            GameSession.Party.Rested += onRest;
            var hud = Object.FindAnyObjectByType<Crpg.UI.Exploration.ExplorationHud>();
            // The upper workings can interrupt a rest (a 15% roll): this is about the camp scene, so no wandering foe.
            var dice = exploration.Roller;
            exploration.Roller = new ExplorationSceneTests.FixedDice(100);
            hud.BeginRest();
            Assert.IsNotNull(CampScene.Current, kind + ": Rest opens the camp scene");
            Assert.AreEqual(kind, CampScene.Current.Kind);
            Assert.IsTrue(CampSceneDirector.Instance.Running);
            var fire = CampSceneDirector.Instance.RingAt;
            var party = Object.FindAnyObjectByType<PartyController>();
            Assert.IsTrue(party.Members.Where(m => m.isActiveAndEnabled).All(m => Vector3.Distance(m.transform.position, fire) < 3f),
                kind + ": the party sits round the fire " + fire + " (fire " + CampSceneDirector.Instance.FireAt + "): " + string.Join(", ", party.Members.Select(m => m.transform.position.ToString())));
            if (kind == "outdoors")
            {
                Assert.IsNotNull(GameObject.Find(CampSceneDirector.FireName), "the party lights its own fire");
            }

            var panel = Object.FindAnyObjectByType<Crpg.UI.Dialogue.DialoguePanel>();
            var first = true;
            for (var i = 0; i < 600 && DialogueController.IsAnyOpen; i++)
            {
                if (panel.IsWaitingOnOptions)
                {
                    panel.Choose(first ? firstChoice : 1); // numbered from 1
                    first = false;
                }
                else if (panel.IsWaitingOnLine)
                {
                    panel.Continue();
                }

                yield return null;
            }

            Assert.IsFalse(DialogueController.IsAnyOpen, kind + ": the scene ends");
            // The rest's fade runs in real time.
            for (var waited = 0f; waited < 10f && !rested; waited += Time.unscaledDeltaTime)
            {
                yield return null;
            }

            GameSession.Party.Rested -= onRest;
            exploration.Roller = dice;
            Assert.IsTrue(rested, kind + ": and the party sleeps");
            for (var waited = 0f; waited < 10f && CampScene.Current != null; waited += Time.unscaledDeltaTime)
            {
                yield return null;
            }

            // Until the screen is back (the fade holds a moment after the rest).
            yield return new WaitForSecondsRealtime(6f);
            Assert.IsNull(CampScene.Current, kind + ": the night is over");
        }
    }
}
