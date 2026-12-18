using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// FF-4: every activity spot in Silverdell is in the scene, clickable, and starts its own talk; the memorial
    /// shows the look for its stage.
    /// </summary>
    public class ActivitySceneTests
    {
        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator EverySpot_IsInSilverdell_AndClickable()
        {
            TownLifeSceneTests.TownAt(11);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var placed = Object.FindObjectsByType<ActivitySpot>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToDictionary(s => s.Id);
            var set = ContentSource.Registry.Get<ActivitySetData>("activities.silverdell");
            foreach (var spot in set.Spots)
            {
                Assert.That(placed.ContainsKey(spot.Id), Is.True, spot.Id);
                var interactable = placed[spot.Id].GetComponent<Interactable>();
                Assert.That(interactable, Is.Not.Null, spot.Id);
                Assert.That(interactable.Kind, Is.EqualTo(InteractableKind.Talk), spot.Id);
                Assert.That(placed[spot.Id].GetComponent<Collider>(), Is.Not.Null, spot.Id);
                var p = placed[spot.Id].transform.position;
                Assert.That(new Vector2(p.x - spot.X, p.z - spot.Z).magnitude, Is.LessThan(3.5f), spot.Id + " sits where the data says");
            }
        }

        [UnityTest]
        public IEnumerator TheMemorial_ShowsItsStage()
        {
            var party = TownLifeSceneTests.TownAt(11);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var memorial = Object.FindAnyObjectByType<MemorialStages>();
            Assert.That(memorial, Is.Not.Null);
            party.Flags.Set("flag.rook-arrived", false);
            party.Flags.Set("flag.night-before-started", false);
            party.Flags.Set("flag.m7-done", false);
            memorial.Refresh();
            Assert.That(memorial.Shown, Is.EqualTo(0));
            party.Flags.Set("flag.night-before-started", true);
            memorial.Refresh();
            Assert.That(memorial.Shown, Is.EqualTo(2));
        }
    }
}
