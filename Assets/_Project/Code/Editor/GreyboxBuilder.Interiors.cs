using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// FF-14: builds the rooms in Data/Interiors (every shop, the Compact hall, the guardhouse, the chapel's vestry and
    /// stores, the manor, the Lucky Strike upstairs, more homes) into their scene, the way DD-10 built its homes: one
    /// room each off to the east of the town, low walls toward the camera, a hearth or brazier and a warm light, the
    /// things the data lists, a street door in and a way out. Rooms that open from another room (the manor's study and
    /// kitchen) get a door in that room instead, and a locked door is only a door. Then the NavMesh is baked again.
    /// Safe to run again (it replaces its own rooms). Report: Logs/interiors-placed.txt.
    /// Batch mode: -executeMethod Crpg.Editor.GreyboxBuilder.PlaceInteriorsFromCommandLine
    /// </summary>
    public static partial class GreyboxBuilder
    {
        public const string InteriorsRoot = "Interiors (FF-14)";
        public const string InteriorDoorsRoot = "Interior Doors (FF-14)";

        [MenuItem("Crpg/World/Place Interiors")]
        public static void PlaceInteriors()
        {
            var registry = Crpg.Data.ContentLoader.LoadFolder(ContentSource.DataRoot).Registry;
            var report = new StringBuilder();
            foreach (var set in registry.OfType<InteriorSetData>())
            {
                var path = AssetDatabase.FindAssets("t:Scene " + set.Scene).Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == set.Scene);
                if (path == null)
                {
                    report.AppendLine($"!! no scene {set.Scene}");
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var surface = UnityEngine.Object.FindAnyObjectByType<NavMeshSurface>();
                if (surface == null)
                {
                    report.AppendLine($"!! {set.Scene} has no NavMesh surface");
                    continue;
                }

                var env = surface.gameObject;
                foreach (var old in env.GetComponentsInChildren<Transform>(true).Where(t => t.name == InteriorsRoot).ToList())
                {
                    UnityEngine.Object.DestroyImmediate(old.gameObject);
                }

                foreach (var old in scene.GetRootGameObjects().Where(g => g.name == InteriorDoorsRoot))
                {
                    UnityEngine.Object.DestroyImmediate(old);
                }

                _townMissing = 0;
                var root = new GameObject(InteriorsRoot);
                root.transform.SetParent(env.transform, false);
                var doors = Root(InteriorDoorsRoot);
                var spots = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Routine Spots") ?? Root("Routine Spots");
                foreach (var old in spots.GetComponentsInChildren<RoutineSpot>(true).Where(s => s.Id.StartsWith("room.")).ToList())
                {
                    UnityEngine.Object.DestroyImmediate(old.gameObject);
                }

                foreach (var room in set.Rooms)
                {
                    report.AppendLine(Build(set, room, root, doors, spots));
                }

                surface.BuildNavMesh();
                var navPath = $"{AssetFolder}/NavMesh-{set.Scene}.asset";
                AssetDatabase.DeleteAsset(navPath);
                AssetDatabase.CreateAsset(surface.navMeshData, navPath);
                report.AppendLine($"{set.Scene}: {set.Rooms.Count} rooms, {_townMissing} pieces missing; NavMesh baked again");
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine("Logs", "interiors-placed.txt"), report.ToString());
            Debug.Log(report.ToString());
        }

        public static void PlaceInteriorsFromCommandLine()
        {
            try
            {
                PlaceInteriors();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static Vector3 RoomAt(InteriorRoomData room) => new Vector3(room.At[0], 0f, room.At[1]);

        private static string Build(InteriorSetData set, InteriorRoomData room, GameObject root, GameObject doors, GameObject spots)
        {
            var parent = string.IsNullOrEmpty(room.Parent) ? null : set.Room(room.Parent);
            var doorAt = parent == null
                ? new Vector3(room.Door[0], 0f, room.Door[1])
                : RoomAt(parent) + new Vector3(room.Door[0], 0f, room.Door[1]);
            doorAt.y = Physics.Raycast(doorAt + (Vector3.up * 50f), Vector3.down, out var hit, 100f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : 0f;
            if (!string.IsNullOrEmpty(room.Locked))
            {
                // Only a door: it says why it won't open (the panel checks Interiors.WhyShut).
                var locked = new GameObject(room.Name + " (locked)").transform;
                locked.SetParent(doors.transform, false);
                locked.position = doorAt;
                Door(doors, room.Name, doorAt + Vector3.up, locked, room.Id, false);
                return $"{room.Id}: a locked door";
            }

            var at = RoomAt(room);
            var home = new GameObject(room.Name);
            home.transform.SetParent(root.transform, false);
            home.transform.position = at;
            var floor = room.Floor == "earth" ? Mat("Home Earth Floor", new Color(0.3f, 0.25f, 0.19f))
                : room.Floor == "stone" ? Mat("Home Stone Floor", new Color(0.38f, 0.37f, 0.35f))
                : Mat("Home Floor", new Color(0.36f, 0.27f, 0.19f));
            Box(home, "Floor", at + new Vector3(0f, -0.1f, 0f), new Vector3(6.4f, 0.2f, 4.4f), floor);
            Walls(home, at, room.Walls == "wattle" ? "shack" : room.Walls == "brick" ? "brick" : "plain");
            switch (room.Heat)
            {
                case "hearth":
                    TownPiece(home, TownHouseKit, "house_hearth", at + new Vector3(0f, 0f, 1.6f), 180f);
                    break;
                case "brazier":
                    TownPiece(home, "clutter", "brazier_iron", at + new Vector3(0.4f, 0f, 0.9f), 20f);
                    break;
                case "forge":
                    TownPiece(home, "clutter", "forge_hearth", at + new Vector3(0f, 0f, 1.4f), 180f);
                    break;
            }

            var things = 0;
            foreach (var thing in room.Things)
            {
                var piece = TownPiece(home, Convert.ToString(thing[0], CultureInfo.InvariantCulture), Convert.ToString(thing[1], CultureInfo.InvariantCulture),
                    at + new Vector3(F(thing, 2), F(thing, 5), F(thing, 3)), F(thing, 4));
                things += piece != null ? 1 : 0;
            }

            if (room.Heat != "none")
            {
                var light = new GameObject("Hearth Light").AddComponent<Light>();
                light.transform.SetParent(home.transform, false);
                light.transform.position = at + new Vector3(0f, 1.4f, 1.3f);
                light.type = LightType.Point;
                light.color = room.Heat == "forge" ? new Color(1f, 0.5f, 0.25f) : new Color(1f, 0.62f, 0.32f);
                light.range = 7f;
                light.intensity = 2.2f;
                light.shadows = LightShadows.Soft;
            }
            else
            {
                // A room with no fire still has a lamp.
                var lamp = new GameObject("Room Lamp").AddComponent<Light>();
                lamp.transform.SetParent(home.transform, false);
                lamp.transform.position = at + new Vector3(-1.5f, 2.2f, 0.5f);
                lamp.type = LightType.Point;
                lamp.color = new Color(1f, 0.78f, 0.52f);
                lamp.range = 6f;
                lamp.intensity = 1.6f;
            }

            // Inside counts as the district outside the street door (smaller zones win, so this beats the outskirts).
            var street = parent == null ? new Vector3(room.Door[0], 0f, room.Door[1]) : new Vector3(parent.Door[0], 0f, parent.Door[1]);
            var area = room.Area ?? (parent?.Area) ?? (street.x < -12f ? "area.silverdell-old-dell" : "area.silverdell-diggings");
            Area(home, area, at + new Vector3(0f, 1f, 0f), new Vector3(7f, 6f, 5f));
            home.AddComponent<HomeInterior>().Set(room.Id, new Bounds(at + new Vector3(0f, 1.5f, 0f), new Vector3(7f, 4f, 5f)));
            var inside = new GameObject("Inside").transform;
            inside.SetParent(home.transform, false);
            inside.position = at + new Vector3(0f, 0f, -1.1f);
            if (room.Spot)
            {
                var spot = new GameObject("Spot " + room.Id + ".inside").AddComponent<RoutineSpot>();
                spot.transform.SetParent(spots.transform, false);
                spot.transform.position = at + new Vector3(-0.8f, 0f, 0.3f);
                spot.Id = room.Id + ".inside";
                spot.Radius = 1f;
            }

            // The way out leads back to where the party came in: the street, or the parent room.
            var outside = new GameObject(room.Name + " (outside)").transform;
            outside.SetParent(doors.transform, false);
            outside.position = parent == null ? doorAt : RoomAt(parent) + new Vector3(0f, 0f, -1.1f);
            Door(doors, room.Name, doorAt + Vector3.up, inside, room.Id, false);
            Door(doors, parent == null ? "Way out" : "Back to " + parent.Name, at + new Vector3(0f, 1f, -2.05f), outside, room.Id, true);
            return $"{room.Id}: {things}/{room.Things.Count} things";
        }

        private static float F(System.Collections.Generic.List<object> thing, int index) =>
            thing.Count > index ? Convert.ToSingle(thing[index], CultureInfo.InvariantCulture) : 0f;
    }
}
