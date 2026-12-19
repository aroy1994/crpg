using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Unity.Combat;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// AA-2 (town): Silverdell and the Burnt Mill are dressed with the Blender sets, and the dressing got in nobody's
    /// way. The pieces are there (their names start with "BM "); none that blocks stands on a person, a sign, a book,
    /// a door, a routine spot, a spawn point or a fight; everything the player or a townsperson goes to can still be
    /// walked to; and what is tall enough to hide the party fades. (The routes and texts themselves are
    /// GreyboxSceneTests' and LibrarySceneTests' business.)
    /// </summary>
    public class BlenderTownSceneTests
    {
        /// <summary>GreyboxBuilder.TownPrefix: the name every placed Blender piece and group starts with.</summary>
        private const string Prefix = "BM ";

        /// <summary>No blocking piece comes closer than this to a place someone stands or clicks.</summary>
        private const float Clear = 0.5f;

        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            // EE-3: these check the scene as built: everyone at their post.
            Crpg.Unity.World.NamedLife.Off = true;
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            Crpg.Unity.World.NamedLife.Off = false;
            GameSession.Clear();
            yield return null;
        }

        /// <summary>
        /// Arrives the way the other town tests do: a game past the opening, at midday. (Opening the scene file with no
        /// game running left the scene's stand-in party behind, and the fight-HUD tests after this one failed.)
        /// </summary>
        private static IEnumerator Open(string scene, string spawn)
        {
#if UNITY_EDITOR
            TownLifeSceneTests.TownAt(12);
            yield return MainQuestTownSceneTests.Go(scene, spawn);
            yield return null;
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Silverdell_HasTheBlenderPieces_AndTheyBlockNothing()
        {
            yield return Open(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            // Three houses (about 77 parts), eight fence runs (about 51) and some 190 props and small things.
            CheckScene(250);
        }

        [UnityTest]
        public IEnumerator BurntMill_HasTheBlenderPieces_AndTheyBlockNothing()
        {
            yield return Open(SceneNames.BurntMill, "burntmill.road");
            // The burnt shell (15 parts), two fence runs (12), the bridge, boat and shrine, and some 20 small things.
            CheckScene(45);
        }

        private static void CheckScene(int atLeast)
        {
            var pieces = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t => t.name.StartsWith(Prefix, System.StringComparison.Ordinal)).ToList();
            Assert.GreaterOrEqual(pieces.Count, atLeast, "Blender pieces in the scene (rebuild it on the laptop, where the models are)");
            foreach (var piece in pieces)
            {
                foreach (var renderer in piece.GetComponentsInChildren<Renderer>(true))
                {
                    Assert.IsTrue(renderer.sharedMaterials.All(m => m != null), $"{piece.name} has a missing material");
                }
            }

            var solid = pieces.SelectMany(p => p.GetComponents<Collider>()).Where(c => !c.isTrigger).ToList();
            Assert.Greater(solid.Count, 3, "some pieces block (fences, houses, carts)");

            // Where people stand, what the player clicks, where routines and fights are: fixed places only (townsfolk walk).
            var places = new List<(string what, Vector3 at)>();
            foreach (var interactable in Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include))
            {
                if (interactable.GetComponentInParent<RoutineWalker>() == null && interactable.GetComponentInParent<TownsfolkRound>() == null
                    && interactable.GetComponentInParent<PartyMember>() == null
                    // FF-6: a touchable thing is the furniture itself (a bench, a lamp, a gate), so it stands on its piece.
                    && interactable.Kind != InteractableKind.Touch)
                {
                    places.Add(($"{interactable.Kind} \"{interactable.DisplayName}\"", interactable.transform.position));
                }
            }

            places.AddRange(Object.FindObjectsByType<RoutineSpot>(FindObjectsInactive.Include).Select(s => ("routine spot " + s.Id, s.transform.position)));
            places.AddRange(Object.FindObjectsByType<SpawnPoint>(FindObjectsInactive.Include).Select(s => ("spawn point " + s.Id, s.transform.position)));
            places.AddRange(Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Include).Select(e => ("encounter " + e.EncounterId, e.transform.position)));
            Assert.Greater(places.Count, 3, "the scene has places to check");

            foreach (var (what, at) in places)
            {
                foreach (var collider in solid)
                {
                    // Level distance to the piece's box (a turned piece's world box is a little generous: that errs safe).
                    var bounds = collider.bounds;
                    var level = new Vector3(at.x, bounds.center.y, at.z);
                    Assert.GreaterOrEqual(Mathf.Sqrt(bounds.SqrDistance(level)), Clear, $"{collider.name} stands on {what} at {at}");
                }
            }

            var from = Object.FindAnyObjectByType<PartyController>().Leader.transform.position;
            foreach (var (what, at) in places)
            {
                // DD-10: a home's room is reached through its door (a fade), so inside one the walk starts in the room.
                var home = HomeInterior.At(at);
                var start = home != null ? new Vector3(home.Room.center.x, 0f, home.Room.center.z) : from;
                Assert.IsTrue(CanWalkTo(start, at), $"{what} at {at} can't be walked to from the scene's start (or its home's room)");
            }

            // Tall pieces that block can hide the party: they (or the house they're part of) must fade.
            foreach (var collider in solid.Where(c => c.bounds.size.y >= 1.8f)) // QB-1: height of the piece itself, now the ground rises
            {
                Assert.IsNotNull(collider.GetComponentInParent<Fadeable>(), $"{collider.name} is tall and doesn't fade");
            }
        }

        /// <summary>
        /// A complete path on the ground from <paramref name="from"/> to the place or to somewhere a few steps from it
        /// (people, signs and books stand against walls and in doorways; a home spot lies inside its shack).
        /// </summary>
        private static bool CanWalkTo(Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath();
            foreach (var reach in new[] { 0f, 1.2f, 2.4f, 3.6f })
            {
                for (var step = 0; step < (reach > 0f ? 8 : 1); step++)
                {
                    var offset = Quaternion.Euler(0f, step * 45f, 0f) * new Vector3(0f, 0f, reach);
                    // FF-0: the valley has hills, so the walk ends on the ground under the place (the lowest thing there,
                    // not a roof or a crown), not at sea level.
                    var near = new Vector3(to.x + offset.x, 0f, to.z + offset.z);
                    var hits = Physics.RaycastAll(near + (Vector3.up * 60f), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore);
                    var ground = hits.Length > 0 ? hits.Min(h => h.point.y) : 0f;
                    near.y = ground;
                    if (NavMesh.SamplePosition(near, out var hit, 1f, NavMesh.AllAreas) && hit.position.y < ground + 0.3f
                        && NavMesh.CalculatePath(from, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
