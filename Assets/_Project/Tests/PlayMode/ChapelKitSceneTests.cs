using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// AA-2: the Chapel of St. Wendel is built from the Blender chapel kit (GreyboxBuilder.BlenderChapel.cs), and the
    /// kit's solid furniture leaves the people, the door, the spawn points and the texts clear. Routes and lore texts
    /// in general are GreyboxSceneTests' job; this adds only what the kit could break.
    /// </summary>
    public class ChapelKitSceneTests
    {
        /// <summary>The builder's names: the kit's root under Environment, and the mark on furniture a lore text lies on.</summary>
        private const string KitRoot = "Chapel Kit";
        private const string BookRest = "(book rest)";

        /// <summary>How far a solid piece must stay from a person, a door, a text or a spawn point (metres, on the floor plan).</summary>
        private const float Clear = 0.5f;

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
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheChapel_IsBuiltFromTheKit_AndItsFurnitureLeavesEverythingClear()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Chapel, "chapel.door");
            yield return new WaitForSeconds(0.5f);
            Physics.SyncTransforms();

            var root = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == KitRoot);
            Assert.IsNotNull(root, "the chapel has no kit: were the Blender models there when the scene was built?");
            var pieces = root.Cast<Transform>().ToList();
            Assert.GreaterOrEqual(pieces.Count(p => p.name.StartsWith("chapel_")), 60, "chapel kit pieces (walls, floor, furniture)");
            Assert.GreaterOrEqual(pieces.Count(p => p.name.StartsWith("chapel_wall_") || p.name.StartsWith("chapel_arcade_")), 15, "wall pieces");
            Assert.GreaterOrEqual(pieces.Count(p => p.name.StartsWith("chapel_floor_")), 36, "flagstones");
            Assert.GreaterOrEqual(pieces.Count(p => p.name.StartsWith("sun_")), 4, "Sun pieces on the altar and the offering table");
            Assert.GreaterOrEqual(pieces.Count, 95, "kit pieces in all");
            foreach (var name in new[] { "chapel_altar", "chapel_font", "chapel_lectern", "chapel_offering_table", "chapel_apse" })
            {
                Assert.AreEqual(1, pieces.Count(p => p.name.StartsWith(name)), name);
            }

            // The camera looks north-east: every wall piece on its side of the room (west and south) is a low one.
            foreach (var wall in pieces.Where(p => p.name.StartsWith("chapel_wall_")))
            {
                var bounds = BoundsOf(wall);
                if (bounds.center.x < -3.9f || (bounds.center.z < -9f && bounds.center.x < 3.9f))
                {
                    Assert.Less(bounds.max.y, 1.8f, $"{wall.name} stands between the camera and the room: it must be a low piece");
                }
            }

            // Solid pieces: anything of the kit's with a collider, or a carving obstacle.
            var solids = new List<(string Name, Bounds Bounds)>();
            foreach (var collider in root.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger))
            {
                solids.Add((collider.name, collider.bounds));
            }

            foreach (var obstacle in root.GetComponentsInChildren<NavMeshObstacle>())
            {
                solids.Add((obstacle.name, new Bounds(obstacle.transform.TransformPoint(obstacle.center), obstacle.size)));
            }

            Assert.GreaterOrEqual(solids.Count, 8, "the altar, the pews, the font, the tables and the candle stands block");

            var spots = new List<(string Name, Vector3 At, bool Text)>();
            foreach (var spawn in Object.FindObjectsByType<SpawnPoint>(FindObjectsInactive.Include))
            {
                spots.Add(("spawn " + spawn.Id, spawn.transform.position, false));
            }

            // Inquisitor Rook and his sermon are there from the start, waiting for their flag: they count too.
            foreach (var thing in Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include))
            {
                spots.Add((thing.DisplayName, thing.transform.position, thing.YarnNode != null && thing.YarnNode.StartsWith("Book_")));
            }

            Assert.GreaterOrEqual(spots.Count, 8, "two spawn points, the door, Father Tobin, Rook, the prayer and three texts");
            foreach (var (name, at, text) in spots)
            {
                foreach (var solid in solids)
                {
                    // A lore text may lie on the piece of furniture made for it.
                    if (text && solid.Name.Contains(BookRest))
                    {
                        continue;
                    }

                    Assert.GreaterOrEqual(FlatDistance(solid.Bounds, at), Clear, $"{solid.Name} is too close to {name}");
                }
            }

            // The altar end is walked to, not just near the NavMesh: the pew in the aisle leaves the way open.
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(0f, 0f, -7.6f), out var door, 0.6f, NavMesh.AllAreas), "inside the door");
            foreach (var to in new[] { new Vector3(0f, 0f, 6.4f), new Vector3(1.9f, 0f, 6.3f), new Vector3(-3f, 0f, 6.6f), new Vector3(2.6f, 0f, 5.4f) })
            {
                Assert.IsTrue(NavMesh.SamplePosition(to, out var there, 0.6f, NavMesh.AllAreas), $"walkable at {to}");
                var path = new NavMeshPath();
                Assert.IsTrue(NavMesh.CalculatePath(door.position, there.position, NavMesh.AllAreas, path), $"a path to {to}");
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"the way from the door to {to} is cut off");
            }
        }

        private static Bounds BoundsOf(Transform piece)
        {
            var renderers = piece.GetComponentsInChildren<Renderer>();
            var bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(piece.position, Vector3.zero);
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }

        /// <summary>Distance on the floor plan from a point to a box (0 inside it).</summary>
        private static float FlatDistance(Bounds box, Vector3 point)
        {
            var dx = Mathf.Max(box.min.x - point.x, 0f, point.x - box.max.x);
            var dz = Mathf.Max(box.min.z - point.z, 0f, point.z - box.max.z);
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }
    }
}
