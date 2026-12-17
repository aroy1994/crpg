using System.Collections;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Saves;
using Crpg.Unity.Combat;
using Crpg.Unity.Exploration;
using Crpg.Unity.Interface;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// DD-3: a won fight leaves a body per enemy. Two bodies are searched one at a time, emptied with Take all, and after
    /// a save and a load the bodies are still lying there, searched and empty.
    /// </summary>
    public class BodySearchSceneTests
    {
        private const string Nest = "encounter.mine-vermin-nest";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            SaveFolderSetup.UseTestOptions();
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        private static Crpg.UI.Party.PartyScreens Screens => Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator AWonFight_LeavesBodies_SearchedOneByOne_AndTheyStayThroughASave()
        {
            BreachStorySceneTests.IntoTheBreach();
            yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");
            HeroPointQuiet.ForSceneParty();
            var combat = Object.FindAnyObjectByType<CombatController>();
            combat.Brain = new OpeningSceneTests.PassiveBrain();
            combat.AiStepDelay = 0.02f;
            var marker = Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).Single(m => m.EncounterId == Nest);
            OpeningSceneTests.Warp(marker.transform.position + new Vector3(-2f, 0f, 0.5f));
            yield return new WaitForSeconds(0.5f);
            if (!combat.InCombat)
            {
                combat.StartCombat("The party attacks.", marker);
            }

            yield return OpeningSceneTests.WaitFor(() => combat.InCombat, "the fight to start", 10f);
            var encounter = combat.Encounter;
            var foes = encounter.Combatants.Count(c => c.Side == CombatSide.Enemies);
            Assert.GreaterOrEqual(foes, 2, "the nest has at least two creatures");

            // Win at once: every enemy falls, and the party ends its turns until the fight is over.
            Time.timeScale = 4f;
            var start = Time.realtimeSinceStartup;
            while (combat.InCombat && Time.realtimeSinceStartup - start < 60f)
            {
                foreach (var foe in encounter.Combatants.Where(c => c.Side == CombatSide.Enemies && !c.Creature.IsDead))
                {
                    foe.Creature.TakeDamage(foe.Creature.MaxHitPoints * 3);
                }

                if (combat.IsPlayerTurn && !combat.IsBusy)
                {
                    combat.EndPlayerTurn();
                }

                yield return null;
            }

            Time.timeScale = 1f;
            Assert.AreEqual(EncounterState.Victory, encounter.State, "the fight was won");
            yield return new WaitForSeconds(1f);

            Assert.AreEqual(foes, GameSession.Bodies.Count, "one body per defeated enemy");
            var bodies = Object.FindObjectsByType<Searchable>(FindObjectsSortMode.None).Where(s => s.Body != null).ToList();
            Assert.AreEqual(foes, bodies.Count, "each body can be clicked");

            var screens = Screens;
            var searched = bodies.Where(b => !b.Pile.IsEmpty).Take(2).ToList();
            Assert.AreEqual(2, searched.Count, "two bodies carry something");
            foreach (var body in searched)
            {
                var carried = body.Pile.Items.Select(i => i.ItemId).ToList();
                screens.Search(body);
                yield return OpeningSceneTests.WaitFor(() => GameSession.Loot == body.Pile, "the search window for " + body.Title, 20f);
                Assert.AreEqual(body.Title, GameSession.LootTitle, "the window shows this body only");
                Assert.IsTrue(body.Searched);
                var leader = screens.SelectedMember;
                var stashBefore = GameSession.Party.Stash.Items.Count;
                body.Pile.TakeAll(leader.Inventory, GameSession.Party.Purse, GameSession.Party.Stash);
                Assert.IsTrue(body.Pile.IsEmpty, body.Title + " is empty");
                foreach (var id in carried)
                {
                    Assert.IsTrue(leader.Inventory.AllItems.Any(i => i.ItemId == id) || GameSession.Party.Stash.Items.Skip(stashBefore).Any(i => i.ItemId == id), id + " was taken");
                }

                screens.CloseAll();
                yield return null;
            }

            var ids = searched.Select(b => b.Body.Id).ToList();
            var service = SaveService.Instance;
            SaveResult manual = null;
            service.SaveManual("By the bodies", done: r => manual = r);
            yield return OpeningSceneTests.WaitFor(() => manual != null, "the manual save", 10f);
            Assert.IsTrue(manual.Saved, manual.Message);

            var slot = service.Slots.List().First(s => s.Label == "By the bodies");
            var old = Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>();
            service.Load(slot);
            yield return OpeningSceneTests.WaitFor(() => Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>() is var p && p != null && p != old && SceneManager.GetActiveScene().name == SceneNames.MineUpperWorkings, "the save to load");
            yield return new WaitForSeconds(1.5f);

            Assert.AreEqual(foes, GameSession.Bodies.Count, "the bodies are still there");
            var after = Object.FindObjectsByType<Searchable>(FindObjectsSortMode.None).Where(s => s.Body != null).ToList();
            Assert.AreEqual(foes, after.Count, "and can still be clicked");
            foreach (var id in ids)
            {
                var body = GameSession.Bodies.Find(id);
                Assert.IsNotNull(body, id);
                Assert.IsTrue(body.Searched, id + " is still searched");
                Assert.IsTrue(body.IsEmpty, id + " is still empty");
            }
        }
    }
}
