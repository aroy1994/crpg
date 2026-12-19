using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
    /// QB-0: the quality bar's fixed camera spots (Data/Dev/camera-spots.json) and the scripted walk
    /// (Data/Dev/camera-run.json): 24 spots with unique ids, in scenes that are in the build list, each looking at a
    /// point inside its scene's map and inside the camera rig's pan bounds; and the developer key that steps through
    /// them does nothing with the developer switch off.
    /// </summary>
    public class CameraSpotTests
    {
        private static string SpotsPath => Path.Combine(Application.dataPath, CameraSpots.RelativePath);

        private static string RunPath => Path.Combine(Application.dataPath, CameraSpots.RunRelativePath);

        private static CameraSpotFile Spots => CameraSpots.Load(SpotsPath);

        private static IEnumerable<string> BuildScenes =>
            EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => Path.GetFileNameWithoutExtension(s.path));

        private static string ScenePath(string scene) =>
            EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).First(p => Path.GetFileNameWithoutExtension(p) == scene);

        private static MapBoundsData MapBounds(string scene) =>
            TestContent.Loaded.Registry.OfType<MapData>().FirstOrDefault(m => m.Scene == scene)?.Bounds;

        /// <summary>The camera rig's pan bounds as saved in the scene (x, z, width, depth): the rig clamps its point to them.</summary>
        private static Rect PanBounds(string scene)
        {
            var text = File.ReadAllText(Path.Combine(Application.dataPath, "..", ScenePath(scene)));
            var match = Regex.Match(text, @"panBounds:\s*\n\s*serializedVersion: \d+\s*\n\s*x: (?<x>[-\d.]+)\s*\n\s*y: (?<y>[-\d.]+)\s*\n\s*width: (?<w>[-\d.]+)\s*\n\s*height: (?<h>[-\d.]+)");
            Assert.IsTrue(match.Success, $"{scene} has a camera rig with pan bounds");
            float F(string group) => float.Parse(match.Groups[group].Value, System.Globalization.CultureInfo.InvariantCulture);
            return new Rect(F("x"), F("y"), F("w"), F("h"));
        }

        [Test]
        public void TheSpotsFile_Has24SpotsWithUniqueIds_AndNoProblems()
        {
            var file = Spots;
            Assert.AreEqual(24, file.Spots.Count, "QB-0 asks for 24 fixed spots");
            CollectionAssert.AllItemsAreUnique(file.Spots.Select(s => s.Id));
            CollectionAssert.AllItemsAreUnique(file.Spots.Select(s => s.Slug), "file names");
            CollectionAssert.IsEmpty(CameraSpots.Check(file).ToList());
            CollectionAssert.AreEquivalent(new[] { QualityBarTimes.Noon, QualityBarTimes.Dusk }, file.Times, "every spot is shot at noon and at dusk");
        }

        [Test]
        public void EverySpot_IsInASceneOnTheBuildList_WithASpawnInItsMap()
        {
            var file = Spots;
            var build = BuildScenes.ToList();
            foreach (var spot in file.Spots)
            {
                CollectionAssert.Contains(build, spot.Scene, spot.Id);
            }

            foreach (var scene in file.Scenes)
            {
                var map = TestContent.Loaded.Registry.OfType<MapData>().FirstOrDefault(m => m.Scene == scene.Scene);
                Assert.IsNotNull(map, $"{scene.Scene} has a map");
                Assert.IsTrue(map.Points.Any(p => p.Name == scene.Spawn), $"{scene.Scene}: spawn \"{scene.Spawn}\" is one of its map's points");
            }
        }

        [Test]
        public void EverySpot_LooksAtAPointInsideItsSceneAndThePanBounds_AtAZoomTheRigAllows()
        {
            var rig = Type.GetType("Crpg.Unity.Movement.IsometricCameraRig, Crpg.Unity");
            Assert.IsNotNull(rig, "the camera rig type");
            var min = (float)rig.GetField("WideMinDistance").GetRawConstantValue();
            var max = (float)rig.GetField("WideMaxDistance").GetRawConstantValue();
            foreach (var spot in Spots.Spots)
            {
                var bounds = MapBounds(spot.Scene);
                Assert.IsNotNull(bounds, $"{spot.Scene} has map bounds");
                Assert.That(spot.Focus.X, Is.InRange(bounds.XMin, bounds.XMax), $"{spot.Id}: x inside the map");
                Assert.That(spot.Focus.Z, Is.InRange(bounds.ZMin, bounds.ZMax), $"{spot.Id}: z inside the map");
                var pan = PanBounds(spot.Scene);
                Assert.IsTrue(pan.Contains(new Vector2(spot.Focus.X, spot.Focus.Z)), $"{spot.Id}: inside the camera's pan bounds {pan} (else the rig clamps it)");
                Assert.That(spot.Zoom, Is.InRange(min, max), $"{spot.Id}: zoom within the rig's range");
                if (spot.Party != null)
                {
                    Assert.That(spot.Party.X, Is.InRange(bounds.XMin, bounds.XMax), $"{spot.Id}: party inside the map");
                    Assert.That(spot.Party.Z, Is.InRange(bounds.ZMin, bounds.ZMax), $"{spot.Id}: party inside the map");
                }
            }
        }

        [Test]
        public void TheMillAndFootbridgeSpots_LookAtWhereTheyAreBuilt()
        {
            var spots = Spots.Spots.ToDictionary(s => s.Id);
            var mill = spots["qb.silverdell.mill"].Focus;
            var bridge = spots["qb.silverdell.footbridge"].Focus;
            Assert.That(Vector2.Distance(new Vector2(mill.X, mill.Z), GreyboxBuilder.DellMillWheelPosition), Is.LessThan(6f), "the mill spot frames the wheel");
            Assert.That(Vector2.Distance(new Vector2(bridge.X, bridge.Z), GreyboxBuilder.DellFootbridgePosition), Is.LessThan(6f), "the footbridge spot frames the bridge");
        }

        [Test]
        public void TheScriptedWalk_IsInBuildScenes_AndInsideEachMap()
        {
            var run = CameraRunFile.Load(RunPath);
            var build = BuildScenes.ToList();
            Assert.That(run.Legs.Count, Is.GreaterThanOrEqualTo(3), "the opening, Silverdell and the Upper Workings");
            Assert.AreEqual("Opening_Deepdelve", run.Legs.First().Scene, "the walk starts at the opening");
            foreach (var leg in run.Legs)
            {
                CollectionAssert.Contains(build, leg.Scene);
                Assert.IsTrue(QualityBarTimes.IsKnown(leg.Time), leg.Time);
                var map = TestContent.Loaded.Registry.OfType<MapData>().First(m => m.Scene == leg.Scene);
                Assert.IsTrue(map.Points.Any(p => p.Name == leg.Spawn), $"{leg.Scene}: spawn {leg.Spawn}");
                foreach (var point in leg.Waypoints)
                {
                    Assert.That(point.X, Is.InRange(map.Bounds.XMin, map.Bounds.XMax), $"{leg.Scene} ({point.X}, {point.Z})");
                    Assert.That(point.Z, Is.InRange(map.Bounds.ZMin, map.Bounds.ZMax), $"{leg.Scene} ({point.X}, {point.Z})");
                }
            }
        }

        [Test]
        public void Stepping_WrapsRoundTheScenesSpots_AndNeedsTheDeveloperSwitch()
        {
            var file = Spots;
            var chapel = CameraSpots.InScene(file, "Chapel_StWendel");
            Assert.AreEqual(2, chapel.Count);
            Assert.AreSame(chapel[0], CameraSpots.Step(file, "Chapel_StWendel", null, 1, true), "first press: the first spot");
            Assert.AreSame(chapel[1], CameraSpots.Step(file, "Chapel_StWendel", chapel[0].Id, 1, true));
            Assert.AreSame(chapel[0], CameraSpots.Step(file, "Chapel_StWendel", chapel[1].Id, 1, true), "wraps round");
            Assert.AreSame(chapel[1], CameraSpots.Step(file, "Chapel_StWendel", null, -1, true), "Shift: the last spot");
            Assert.IsNull(CameraSpots.Step(file, "Chapel_StWendel", null, 1, false), "switch off: nothing");
            Assert.IsNull(CameraSpots.Step(file, "MainMenu", null, 1, true), "no spots in that scene");
        }

        /// <summary>The F7 key's own entry point checks the one developer switch (a release build: off).</summary>
        [Test]
        public void TheDevKey_DoesNothingWithTheDeveloperSwitchOff()
        {
            var developer = Type.GetType("Crpg.Unity.Session.DeveloperMode, Crpg.Unity");
            var keys = Type.GetType("Crpg.Unity.Dev.CameraSpotKeys, Crpg.Unity");
            Assert.IsNotNull(developer, "DeveloperMode");
            Assert.IsNotNull(keys, "CameraSpotKeys");
            var overrideSwitch = developer.GetProperty("Override", BindingFlags.Public | BindingFlags.Static);
            var tryStep = keys.GetMethod("TryStep", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string), typeof(int) }, null);
            Assert.IsNotNull(tryStep, "CameraSpotKeys.TryStep(scene, direction)");
            try
            {
                overrideSwitch.SetValue(null, false);
                Assert.IsNull(tryStep.Invoke(null, new object[] { "Silverdell", 1 }), "release build: the key does nothing");

                overrideSwitch.SetValue(null, true);
                var spot = tryStep.Invoke(null, new object[] { "Silverdell", 1 }) as CameraSpot;
                Assert.IsNotNull(spot, "developer switch on: the key finds a spot");
                Assert.AreEqual("Silverdell", spot.Scene);
            }
            finally
            {
                overrideSwitch.SetValue(null, null);
            }
        }
    }
}
