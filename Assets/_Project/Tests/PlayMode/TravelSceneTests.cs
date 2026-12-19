using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Travel;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// EE-1: free travel. Every exit in every story scene leads to a spawn point on the other side and has a way back,
    /// and walking through each one lands the party there; the travel map reaches every destination from Silverdell
    /// and back, at each area's own spawn, with the time on the road passing; leaving is refused in a conversation.
    /// </summary>
    public class TravelSceneTests
    {
        private static readonly string[] Scenes =
        {
            SceneNames.Silverdell, SceneNames.Chapel, SceneNames.BurntMill, SceneNames.MineUpperWorkings, SceneNames.MineDeepWorks, SceneNames.MineBreach,
        };

        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            DeveloperMode.Override = true;
            TravelService.UnlockAll = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            DeveloperMode.Override = null;
            TravelService.UnlockAll = false;
            GameSession.Clear();
            yield return null;
        }

        private static IEnumerator Open(string scene)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Project/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            HeroPointQuiet.ForSceneParty();
            yield return null;
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
        }

        /// <summary>Waits for the scene to load and the party to be placed.</summary>
        private static IEnumerator Arrive(string scene)
        {
            var start = Time.realtimeSinceStartup;
            // PT-2: the travel map fades to black before the scene changes (a trip within one scene would otherwise
            // look arrived before it left).
            while (Crpg.Unity.Session.SceneTransition.Busy && Time.realtimeSinceStartup - start < 10f)
            {
                yield return null;
            }

            while ((SceneManager.GetActiveScene().name != scene || Object.FindAnyObjectByType<PartyController>()?.Leader == null) && Time.realtimeSinceStartup - start < 30f)
            {
                yield return null;
            }

            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
            yield return null;
            yield return null;
        }

        private static Vector3 LeaderAt => Object.FindAnyObjectByType<PartyController>().Leader.transform.position;

        private static SpawnPoint Spawn(string id) =>
            Object.FindObjectsByType<SpawnPoint>(FindObjectsInactive.Include).FirstOrDefault(s => s.Id == id);

        private static List<Interactable> Exits() =>
            Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include).Where(i => i.Kind == InteractableKind.Exit).ToList();

        [UnityTest]
        public IEnumerator EveryExit_LeadsToASpawnOnTheOtherSide_AndHasAWayBack()
        {
            // First the map of exits: (from, to, spawn) for every story scene.
            var exits = new List<(string from, string to, string spawn)>();
            var spawns = new Dictionary<string, HashSet<string>>();
            foreach (var scene in Scenes)
            {
                yield return Open(scene);
                exits.AddRange(Exits().Select(e => (scene, e.TargetScene, e.TargetSpawn)));
                spawns[scene] = new HashSet<string>(Object.FindObjectsByType<SpawnPoint>(FindObjectsInactive.Include).Select(s => s.Id));
            }

            Assert.GreaterOrEqual(exits.Count, 9, "every story scene's exits were found");
            foreach (var (from, to, spawn) in exits)
            {
                Assert.IsTrue(spawns.ContainsKey(to), $"{from} → {to}: the destination is a story scene");
                Assert.IsTrue(spawns[to].Contains(spawn), $"{from} → {to}: spawn '{spawn}' is there");
                Assert.IsTrue(exits.Any(e => e.from == to && e.to == from), $"{from} → {to} has a way back");
            }

            // Then walk through each one.
            foreach (var (from, to, spawn) in exits)
            {
                yield return Open(from);
                var exit = Exits().First(e => e.TargetScene == to && e.TargetSpawn == spawn);
                GameSession.Travel(exit.TargetScene, exit.TargetSpawn);
                yield return Arrive(to);
                var point = Spawn(spawn);
                Assert.IsNotNull(point, $"{to} has {spawn}");
                Assert.Less(Vector3.Distance(LeaderAt, point.transform.position), 6f, $"{from} → {to}: the party arrived at {spawn}");
            }
        }

        [UnityTest]
        public IEnumerator TheTravelMap_ReachesEveryDestinationFromSilverdell_AndBack()
        {
            yield return Open(SceneNames.Silverdell);
            var party = GameSession.Party;
            Assert.IsNotNull(party);
            TravelService.UnlockAll = true;

            var home = "area.silverdell-old-dell";
            var homeArea = ContentSourceArea(home);
            GameSession.Travel(homeArea.Scene, homeArea.Travel.Spawn);
            yield return Arrive(homeArea.Scene);
            Assert.AreEqual(home, TravelService.CurrentArea()?.Id, "the Old Dell spawn is in the Old Dell");

            var destinations = TravelService.Options().Where(o => o.Area.Id != home && o.State != TravelState.Closed).Select(o => o.Area.Id).ToList();
            Assert.GreaterOrEqual(destinations.Count, 6);
            foreach (var id in destinations)
            {
                yield return EndAnyConversation();
                var option = TravelService.Option(id);
                Assert.IsTrue(option.CanGo, id);
                var clock = GameSession.Party.Clock;
                var before = clock.Minutes;
                Assert.IsNull(TravelService.Go(id), id);
                Assert.AreEqual(before + option.Minutes, clock.Minutes, id + ": the road's time passed");
                yield return Arrive(option.Area.Scene);
                Assert.AreEqual(id, TravelService.CurrentArea()?.Id, id + ": the party stands in it");

                // A scene arriving can start a conversation (Father Tobin in the chapel): leaving waits for it, so end it.
                yield return EndAnyConversation();

                // And home again.
                Assert.IsNull(TravelService.Go(home), "back from " + id);
                yield return Arrive(homeArea.Scene);
                Assert.AreEqual(home, TravelService.CurrentArea()?.Id, "back in the Old Dell from " + id);
            }

            // The prologue stays closed even for testing.
            var prologue = TravelService.Option("area.deepdelve-approach");
            Assert.AreEqual(TravelState.Closed, prologue.State);
            Assert.IsNotNull(TravelService.Go(prologue.Area.Id));
        }

        [UnityTest]
        public IEnumerator WalkingIntoAnArea_MarksItVisited_AndOnlyVisitedAreasArePicked()
        {
            yield return Open(SceneNames.Silverdell);
            var party = GameSession.Party;
            party.VisitedAreas.Clear();
            var chapel = ContentSourceArea("area.chapel-st-wendel");
            Assert.AreEqual(TravelState.NotVisited, TravelService.Option(chapel.Id).State);

            GameSession.Travel(chapel.Scene, chapel.Travel.Spawn);
            yield return Arrive(chapel.Scene);
            var start = Time.realtimeSinceStartup;
            while (!party.VisitedAreas.Contains(chapel.Id) && Time.realtimeSinceStartup - start < 5f)
            {
                yield return null;
            }

            CollectionAssert.Contains(party.VisitedAreas, chapel.Id);
            Assert.AreEqual(TravelState.Here, TravelService.Option(chapel.Id).State);
        }

        [UnityTest]
        public IEnumerator LeavingIsRefused_InAConversation()
        {
            yield return Open(SceneNames.Silverdell);
            TravelService.UnlockAll = true;
            var person = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).First(i => i.Kind == InteractableKind.Talk && !string.IsNullOrEmpty(i.YarnNode));
            var dialogue = Object.FindAnyObjectByType<DialogueController>();
            dialogue.StartConversation(person.YarnNode, person.DisplayName);
            yield return null;
            Assert.IsTrue(DialogueController.IsAnyOpen);
            Assert.AreEqual(TravelService.TalkReason, TravelService.WhyNotLeave());
            Assert.AreEqual(TravelService.TalkReason, TravelService.Go("area.burnt-mill"));
            Assert.AreEqual(SceneNames.Silverdell, SceneManager.GetActiveScene().name);
            dialogue.Runner.Stop();
            yield return null;
        }

        private static IEnumerator EndAnyConversation()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            for (var i = 0; i < 5 && DialogueController.IsAnyOpen; i++)
            {
                DialogueController.Active.Runner.Stop();
                yield return null;
                yield return null;
            }

            Assert.IsFalse(DialogueController.IsAnyOpen);
        }

        private static AreaData ContentSourceArea(string id) => Crpg.Unity.Content.ContentSource.Registry.Get<AreaData>(id);
    }
}
