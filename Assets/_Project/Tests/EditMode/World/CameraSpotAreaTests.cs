using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Editor;
using Crpg.Game.Dev;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crpg.Tests.EditMode.World
{
    /// <summary>
    /// QB-13: the fixed camera spots for every story area outside the slice (Data/Dev/camera-spots-areas.json), shot
    /// with <c>-qbSet areas</c>: ids of their own, scenes on the build list, every spot looking at a point the camera rig
    /// will really go to (inside the map and the pan bounds, or inside one of the town's rooms), every built room shot,
    /// and the set's own contact-sheet names (the slice's stay as they were).
    /// </summary>
    public class CameraSpotAreaTests
    {
        private const string AreaIdPrefix = "qb.area.";

        /// <summary>The story areas outside the slice that have scenes of their own (the rest are in Silverdell).</summary>
        private static readonly string[] AreaScenes = { "Silverdell", "Road_BurntMill", "Mine_DeepWorks", "Mine_Breach" };

        private static CameraSpotFile Areas => CameraSpots.Load(Path.Combine(Application.dataPath, CameraSpots.AreasRelativePath));

        private static CameraSpotFile Slice => CameraSpots.Load(Path.Combine(Application.dataPath, CameraSpots.RelativePath));

        private static string ScenePath(string scene) =>
            EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).First(p => Path.GetFileNameWithoutExtension(p) == scene);

        private static string SceneText(string scene) => File.ReadAllText(Path.Combine(Application.dataPath, "..", ScenePath(scene)));

        private static Rect PanBounds(string scene)
        {
            var match = Regex.Match(SceneText(scene), @"panBounds:\s*\n\s*serializedVersion: \d+\s*\n\s*x: (?<x>[-\d.]+)\s*\n\s*y: (?<y>[-\d.]+)\s*\n\s*width: (?<w>[-\d.]+)\s*\n\s*height: (?<h>[-\d.]+)");
            Assert.IsTrue(match.Success, $"{scene} has a camera rig with pan bounds");
            float F(string group) => float.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
            return new Rect(F("x"), F("y"), F("w"), F("h"));
        }

        /// <summary>The rooms built off to the side of a scene (HomeInterior: id and floor rectangle), as saved in the scene.</summary>
        private static Dictionary<string, Rect> Rooms(string scene)
        {
            var rooms = new Dictionary<string, Rect>();
            var pattern = new Regex(@"homeId: (?<id>\S+)\s*\n\s*bounds:\s*\n\s*m_Center: \{x: (?<cx>[-\d.]+), y: [-\d.]+, z: (?<cz>[-\d.]+)\}\s*\n\s*m_Extent: \{x: (?<ex>[-\d.]+), y: [-\d.]+, z: (?<ez>[-\d.]+)\}");
            foreach (Match match in pattern.Matches(SceneText(scene)))
            {
                float F(string group) => float.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
                rooms[match.Groups["id"].Value] = new Rect(F("cx") - F("ex"), F("cz") - F("ez"), F("ex") * 2f, F("ez") * 2f);
            }

            return rooms;
        }

        [Test]
        public void TheAreaSpots_HaveTheirOwnIds_AndNoProblems()
        {
            var file = Areas;
            Assert.That(file.Spots.Count, Is.GreaterThanOrEqualTo(24), "2 to 4 spots an area, and one a room");
            CollectionAssert.IsEmpty(CameraSpots.Check(file).ToList());
            CollectionAssert.AreEquivalent(new[] { QualityBarTimes.Noon, QualityBarTimes.Dusk }, file.Times, "noon and dusk, as the slice");
            foreach (var spot in file.Spots)
            {
                StringAssert.StartsWith(AreaIdPrefix, spot.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(spot.Why), $"{spot.Id} says why");
            }

            var slice = Slice.Spots;
            CollectionAssert.IsEmpty(file.Spots.Select(s => s.Id).Intersect(slice.Select(s => s.Id)).ToList(), "no id in both sets");
            CollectionAssert.IsEmpty(file.Spots.Select(s => s.Slug).Intersect(slice.Select(s => s.Slug)).ToList(), "no file name in both sets");
        }

        [Test]
        public void EveryStoryAreaOutsideTheSlice_HasSpots_InScenesOnTheBuildList()
        {
            var file = Areas;
            var build = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => Path.GetFileNameWithoutExtension(s.path)).ToList();
            foreach (var scene in AreaScenes)
            {
                CollectionAssert.Contains(build, scene);
                Assert.That(CameraSpots.InScene(file, scene).Count, Is.GreaterThanOrEqualTo(2), $"{scene} has spots");
            }

            foreach (var place in new[] { "dellwood", "reeds-hollow", "dell", "camp", "interior", "burnt-mill", "deep-works", "breach" })
            {
                Assert.IsTrue(file.Spots.Any(s => s.Id.StartsWith(AreaIdPrefix + place + ".", StringComparison.Ordinal)), $"spots for {place}");
            }

            foreach (var scene in file.Scenes)
            {
                CollectionAssert.Contains(build, scene.Scene);
                var map = TestContent.Loaded.Registry.OfType<MapData>().FirstOrDefault(m => m.Scene == scene.Scene);
                Assert.IsNotNull(map, $"{scene.Scene} has a map");
                Assert.IsTrue(map.Points.Any(p => p.Name == scene.Spawn), $"{scene.Scene}: spawn \"{scene.Spawn}\" is one of its map's points");
            }
        }

        /// <summary>Out of doors the rig clamps its point to the map's pan bounds; in a room it keeps to that room.</summary>
        [Test]
        public void EverySpot_LooksWhereTheRigGoes_AtAZoomItAllows()
        {
            var rig = Type.GetType("Crpg.Unity.Movement.IsometricCameraRig, Crpg.Unity");
            Assert.IsNotNull(rig, "the camera rig type");
            var min = (float)rig.GetField("WideMinDistance").GetRawConstantValue();
            var max = (float)rig.GetField("WideMaxDistance").GetRawConstantValue();
            foreach (var group in Areas.Spots.GroupBy(s => s.Scene))
            {
                var pan = PanBounds(group.Key);
                var rooms = Rooms(group.Key).Values.ToList();
                var bounds = TestContent.Loaded.Registry.OfType<MapData>().First(m => m.Scene == group.Key).Bounds;
                foreach (var spot in group)
                {
                    var at = new Vector2(spot.Focus.X, spot.Focus.Z);
                    var room = rooms.FirstOrDefault(r => r.Contains(at));
                    if (room.width > 0f)
                    {
                        Assert.That(spot.Zoom, Is.InRange(min, 12f), $"{spot.Id}: a room is shot close");
                        Assert.IsTrue(spot.Party == null || room.Contains(new Vector2(spot.Party.X, spot.Party.Z)), $"{spot.Id}: party in the room");
                        continue;
                    }

                    Assert.That(spot.Focus.X, Is.InRange(bounds.XMin, bounds.XMax), $"{spot.Id}: x inside the map");
                    Assert.That(spot.Focus.Z, Is.InRange(bounds.ZMin, bounds.ZMax), $"{spot.Id}: z inside the map");
                    Assert.IsTrue(pan.Contains(at), $"{spot.Id}: inside the camera's pan bounds {pan} (else the rig clamps it)");
                    Assert.That(spot.Zoom, Is.InRange(min, max), $"{spot.Id}: zoom within the rig's range");
                    if (spot.Party != null)
                    {
                        Assert.IsTrue(pan.Contains(new Vector2(spot.Party.X, spot.Party.Z)), $"{spot.Id}: party inside the map");
                    }
                }
            }
        }

        /// <summary>"Every interior": each room built into Silverdell (shops, the hall, the guardhouse, the manor, the homes) is shot.</summary>
        [Test]
        public void EveryRoomBuiltInSilverdell_HasASpot()
        {
            var rooms = Rooms("Silverdell");
            Assert.That(rooms.Count, Is.GreaterThanOrEqualTo(16), "the FF-14 rooms and the DD-10 homes are built");
            var spots = CameraSpots.InScene(Areas, "Silverdell");
            foreach (var room in rooms)
            {
                Assert.IsTrue(spots.Any(s => room.Value.Contains(new Vector2(s.Focus.X, s.Focus.Z))), $"{room.Key} has a spot");
            }
        }

        [Test]
        public void TheSliceSheetsKeepTheirNames_AndTheAreasGetTheirOwn()
        {
            Assert.AreEqual("qb-13-noon-after-sheet.jpg", QualityBar.SheetFileName("13", CameraSpots.SetSlice, "noon", "after", 1));
            Assert.AreEqual("qb-13-areas-noon-after-sheet.jpg", QualityBar.SheetFileName("13", CameraSpots.SetAreas, "noon", "after", 1));
            Assert.AreEqual("qb-13-areas-dusk-after-sheet-2.jpg", QualityBar.SheetFileName("13", CameraSpots.SetAreas, "dusk", "after", 2));
            Assert.AreEqual(CameraSpots.RelativePath, CameraSpots.RelativePathOf(CameraSpots.SetSlice), "the default set is the slice");
            Assert.AreEqual(CameraSpots.AreasRelativePath, CameraSpots.RelativePathOf(CameraSpots.SetAreas));
            Assert.IsTrue(CameraSpots.IsSet("areas") && CameraSpots.IsSet("slice") && !CameraSpots.IsSet("valley"));
        }

        [Test]
        public void SheetPages_KeepTheSlicesOneSheet_AndSplitBigSetsEvenly()
        {
            CollectionAssert.AreEqual(new[] { 24 }, QualityBar.SheetPages(24), "the slice: one 6 x 4 sheet, as before");
            CollectionAssert.AreEqual(new[] { 36 }, QualityBar.SheetPages(36));
            CollectionAssert.AreEqual(new[] { 26, 25 }, QualityBar.SheetPages(51));
            CollectionAssert.AreEqual(new[] { 0 }, QualityBar.SheetPages(0));
            var pages = QualityBar.SheetPages(Areas.Spots.Count);
            Assert.AreEqual(Areas.Spots.Count, pages.Sum());
            Assert.That(pages.Max(), Is.LessThanOrEqualTo(QualityBar.MaxSpotsPerSheet));
        }

        /// <summary>The F7 key steps through both sets: merged, the slice's spots come first, then the areas'.</summary>
        [Test]
        public void Merge_PutsBothSetsTogether_InFileOrder()
        {
            var slice = Slice;
            var areas = Areas;
            var merged = CameraSpots.Merge(new[] { slice, null, areas });
            Assert.AreEqual(slice.Spots.Count + areas.Spots.Count, merged.Spots.Count);
            Assert.AreSame(slice.Spots[0], merged.Spots[0]);
            Assert.AreSame(areas.Spots[areas.Spots.Count - 1], merged.Spots[merged.Spots.Count - 1]);
            CollectionAssert.AllItemsAreUnique(merged.Scenes.Select(s => s.Scene), "a scene once (the first file's spawn)");
            CollectionAssert.IsEmpty(CameraSpots.Check(merged).ToList());
            var silverdell = CameraSpots.InScene(merged, "Silverdell");
            Assert.AreEqual(CameraSpots.InScene(slice, "Silverdell").Count + CameraSpots.InScene(areas, "Silverdell").Count, silverdell.Count);
        }
    }
}
