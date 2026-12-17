using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Unity.Combat;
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
    /// AA-2: the Blender mine kit in the mine scenes (placed by GreyboxBuilder.BlenderMine.cs). Each scene holds its
    /// pieces, nothing solid stands on a thing the player must reach, and nothing of the mine stands past the Breach's
    /// line. Routes, encounters and lore texts are GreyboxSceneTests' job.
    /// </summary>
    public class MineKitSceneTests
    {
        // The names GreyboxBuilder gives the pieces (the editor assembly isn't visible from here).
        private const string KitPrefix = "Mine Kit: ";
        private const string ClutterPrefix = "Mine Clutter: ";

        /// <summary>East of this x, Mine_Breach is Elder Age stone (GreyboxBuilder.MineKitBreachLine).</summary>
        private const float BreachLine = 11.4f;

        /// <summary>Scene, spawn, and the fewest mine-kit pieces it should hold (each has about a dozen more).</summary>
        private static readonly object[] MineScenes =
        {
            new object[] { SceneNames.Opening, "opening.gallery", 30 },
            new object[] { SceneNames.MineUpperWorkings, "upper.from-town", 40 },
            new object[] { SceneNames.MineDeepWorks, "deep.from-upper", 35 },
        };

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
        public IEnumerator EachMineScene_HoldsItsKit_AndNothingSolidStandsOnWhatThePlayerNeeds([ValueSource(nameof(MineScenes))] object[] mine)
        {
            var scene = (string)mine[0];
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(scene, (string)mine[1]);

            var pieces = Named(KitPrefix);
            IgnoreWithoutTheModels(pieces.Count);
            Assert.GreaterOrEqual(pieces.Count, (int)mine[2], $"mine-kit pieces in {scene}");

            // Solid pieces: the ones with a real collider or a NavMesh obstacle (the rest is dressing you walk through).
            var solids = pieces.Concat(Named(ClutterPrefix)).Where(IsSolid).ToList();
            Assert.Greater(solids.Count, 0, $"some pieces in {scene} block (carts, crates, end stops)");
            var needed = new List<(string what, Vector3 at, float clear)>();
            needed.AddRange(Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include)
                .Select(i => ("the interactable " + i.name, i.transform.position, 0.5f)));
            needed.AddRange(Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Include)
                .Select(m => ("the encounter " + m.EncounterId, m.transform.position, 0.5f)));
            needed.AddRange(Object.FindObjectsByType<CombatantView>(FindObjectsInactive.Include)
                .Where(v => v.Side == CombatSide.Enemies).Select(v => ("the foe " + v.name, v.transform.position, 0.5f)));
            needed.AddRange(Object.FindObjectsByType<SpawnPoint>(FindObjectsInactive.Include)
                .Select(s => ("the spawn point " + s.Id, s.transform.position, 1f)));

            foreach (var solid in solids)
            {
                var box = BoundsOf(solid);
                foreach (var (what, at, clear) in needed)
                {
                    // Measured on the ground: a notice on a wall above a crate is still in reach.
                    var nearest = box.ClosestPoint(new Vector3(at.x, box.center.y, at.z));
                    var distance = Vector2.Distance(new Vector2(nearest.x, nearest.z), new Vector2(at.x, at.z));
                    Assert.GreaterOrEqual(distance, clear, $"{solid.name} at {solid.transform.position} ({string.Join(", ", solid.GetComponents<Component>().Select(c => c.GetType().Name))}; {SceneManager.GetActiveScene().name}) stands within {clear} m of {what} at {at}");
                }
            }
        }

        [UnityTest]
        public IEnumerator TheBreach_HasNothingOfTheMine_PastItsLine()
        {
            BreachStorySceneTests.IntoTheBreach();
            yield return MainQuestTownSceneTests.Go(SceneNames.MineBreach, "breach.from-deep");

            foreach (var piece in Named(KitPrefix).Concat(Named(ClutterPrefix)))
            {
                var east = piece.GetComponentsInChildren<Renderer>(true).Select(r => r.bounds.max.x).DefaultIfEmpty(piece.transform.position.x).Max();
                Assert.LessOrEqual(east, BreachLine, $"{piece.name} at {piece.transform.position} reaches past the breach line: only Elder Age pieces belong there");
            }
        }

        private static List<GameObject> Named(string prefix)
        {
            return Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                .Where(t => t.name.StartsWith(prefix, System.StringComparison.Ordinal)).Select(t => t.gameObject).ToList();
        }

        private static bool IsSolid(GameObject piece)
        {
            return piece.GetComponents<Collider>().Any(c => !c.isTrigger) || piece.GetComponent<NavMeshObstacle>() != null;
        }

        private static Bounds BoundsOf(GameObject piece)
        {
            var collider = piece.GetComponents<Collider>().FirstOrDefault(c => !c.isTrigger);
            if (collider != null)
            {
                return collider.bounds;
            }

            var bounds = new Bounds(piece.transform.position, Vector3.zero);
            foreach (var renderer in piece.GetComponentsInChildren<Renderer>())
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }

        /// <summary>
        /// The kit's model files stay on the laptop (see .gitignore). A scene built on a computer without them has the
        /// old props instead, and there is nothing to check.
        /// </summary>
        private static void IgnoreWithoutTheModels(int found)
        {
            var model = Path.Combine(Application.dataPath, "_Project/Art/Generated/Blender/mine-kit/Models/mine_timber_frame.fbx");
            if (found == 0 && !File.Exists(model))
            {
                Assert.Ignore("The Blender mine kit's model files aren't on this computer.");
            }
        }
    }
}
