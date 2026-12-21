using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Crpg.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Crpg.Tests.EditMode.Art
{
    /// <summary>
    /// QB-5: the slice's lighting against its rules: lamps with a source and within the budget, probes within the
    /// budget, light vignettes and gentle bloom, bloom only on light sources, the opening's last light not night, and the
    /// night moon bright enough to read the ground (owner, 2026-12-12).
    /// </summary>
    public class SliceLightingTests
    {
        private static readonly string[] SliceScenes = SliceLightPlan.Scenes;

        [Test]
        public void Lamps_StayWithinTheBudget()
        {
            foreach (var scene in SliceScenes)
            {
                var lamps = SliceLightPlan.LampsFor(scene);
                Assert.LessOrEqual(lamps.Length, SliceLightPlan.MaxNewLamps, scene);
                Assert.LessOrEqual(lamps.Count(l => l.Shadows), SliceLightPlan.MaxShadowedLamps, scene + ": shadowed lamps");
                foreach (var lamp in lamps)
                {
                    Assert.That(lamp.Range, Is.InRange(3f, SliceLightPlan.MaxLampRange), lamp.Name);
                    Assert.That(lamp.Intensity, Is.InRange(1f, 3f), lamp.Name);
                    Assert.IsFalse(lamp.Shadows && lamp.Carrier == LampCarrier.Floor, lamp.Name + ": a floor lantern throws no shadows");
                }

                Assert.AreEqual(lamps.Length, lamps.Select(l => l.Name).Distinct().Count(), scene + ": names are unique");
            }
        }

        [Test]
        public void UpperWorkings_EveryRoomHasAPool_AndNoFlameNearThePowder()
        {
            var lamps = SliceLightPlan.UpperWorkings;
            // The rooms of GreyboxBuilder.BuildUpperWorkings (x, z, width, depth).
            var rooms = new[]
            {
                new Rect(0f, -6f, 14f, 12f), new Rect(14f, -2f, 20f, 4f), new Rect(34f, -10f, 16f, 20f), new Rect(40f, 10f, 4f, 14f),
                new Rect(34f, 24f, 18f, 12f), new Rect(40f, -24f, 4f, 14f), new Rect(36f, -34f, 12f, 10f), new Rect(50f, -2f, 16f, 4f),
                new Rect(66f, -8f, 14f, 16f),
            };
            foreach (var lamp in lamps)
            {
                Assert.IsTrue(rooms.Any(r => r.Contains(new Vector2(lamp.At.x, lamp.At.z))), lamp.Name + " stands inside the workings");
            }

            // The entrance and the saboteurs' working, the miners and the candle already had a lamp; every other room gets one.
            foreach (var room in rooms.Where((r, i) => i != 0 && i != 4 && i != 8))
            {
                Assert.IsTrue(lamps.Any(l => room.Contains(new Vector2(l.At.x, l.At.z))), $"the room at {room} has a lamp");
            }

            var powder = new Vector2(77f, -6f);
            Assert.IsTrue(lamps.All(l => Vector2.Distance(new Vector2(l.At.x, l.At.z), powder) > 6f), "no open flame near the powder kegs");
        }

        [Test]
        public void DeepWorks_TheFloodedGalleryHasLampPools()
        {
            // QB-13: the gallery and the flooded tunnel of GreyboxBuilder.BuildDeepWorks (x, z, width, depth).
            var gallery = new Rect(30f, -12f, 20f, 24f);
            var tunnel = new Rect(12f, -3f, 18f, 6f);
            var sump = new Vector2(44f, 0f);
            var lamps = SliceLightPlan.LampsFor("Mine_DeepWorks");
            CollectionAssert.Contains(SliceLightPlan.Scenes, "Mine_DeepWorks");
            Assert.GreaterOrEqual(lamps.Count(l => gallery.Contains(new Vector2(l.At.x, l.At.z))), 2, "the gallery has at least two pools");
            foreach (var lamp in lamps)
            {
                var at = new Vector2(lamp.At.x, lamp.At.z);
                Assert.IsTrue(gallery.Contains(at) || tunnel.Contains(at), lamp.Name + " stands in the flooded rooms");
                Assert.Greater(Vector2.Distance(at, sump), 5f, lamp.Name + " stands clear of the sump");
            }
        }

        [Test]
        public void Probes_StayWithinTheBudget()
        {
            foreach (var scene in SliceScenes)
            {
                var probes = SliceLightPlan.ProbesFor(scene);
                Assert.That(probes.Length, Is.InRange(1, SliceLightPlan.MaxProbes), scene);
                Assert.IsTrue(probes.All(p => p.Size.x > 0f && p.Size.y > 0f && p.Size.z > 0f), scene);
            }

            Assert.LessOrEqual(SliceLightPlan.ProbeResolution, 128, "small probes: they render at run time");
        }

        [TestCase("Entrance Lamp Light", 1.7f, true)]
        [TestCase("Saboteurs' Lantern Light", 1.6f, true)]
        [TestCase("Tunnel Lantern East Light", 0.42f, false)]
        [TestCase("Miners' Candle Light", 1.6f, false)]
        [TestCase("Rat Nest Glow Light", 1.6f, false)]
        public void Beams_HangBelowRaisedLampsOnly(string name, float height, bool beam)
        {
            Assert.AreEqual(beam, SliceLightPlan.BeamsBelow(name, height));
        }

        [Test]
        public void Beams_AreFaint()
        {
            Assert.LessOrEqual(SliceLightPlan.BeamWarm.a, 0.2f);
            Assert.LessOrEqual(SliceLightPlan.BeamWindow.a, 0.2f);
        }

        [Test]
        public void WetRock_IsMostButNotAll()
        {
            var wet = 0;
            var total = 0;
            for (var x = 0f; x < 80f; x += 2f)
            {
                for (var z = -30f; z < 30f; z += 2f)
                {
                    total++;
                    wet += SliceLightPlan.IsWet(new Vector3(x, 1f, z)) ? 1 : 0;
                }
            }

            Assert.That((float)wet / total, Is.InRange(SliceLightPlan.WetShare - 0.1f, SliceLightPlan.WetShare + 0.1f));
            Assert.AreEqual(SliceLightPlan.IsWet(new Vector3(12f, 0f, 3f)), SliceLightPlan.IsWet(new Vector3(12f, 0f, 3f)), "the same every build");
        }

        [Test]
        public void SliceLighting_LampShadowsOnHighOnly_ProbesFollowExceptOnLow()
        {
            var type = Type.GetType("Crpg.Unity.Art.SliceLighting, Crpg.Unity");
            Assert.IsNotNull(type);
            bool Call(string method, string level) => (bool)type.GetMethod(method).Invoke(null, new object[] { level });
            Assert.IsTrue(Call("LampShadowsAt", "high"));
            Assert.IsFalse(Call("LampShadowsAt", "medium"));
            Assert.IsFalse(Call("LampShadowsAt", "low"));
            Assert.IsTrue(Call("ProbesFollowAt", "medium"));
            Assert.IsFalse(Call("ProbesFollowAt", "low"));
        }

        [Test]
        public void SliceLighting_RendersProbesFirstTime_ThenOnlyOnAChange()
        {
            var method = Type.GetType("Crpg.Unity.Art.SliceLighting, Crpg.Unity").GetMethod("NeedsRender");
            bool Needs(float lastKey, Color lastFog, float key, Color fog) => (bool)method.Invoke(null, new object[] { lastKey, lastFog, key, fog });
            var grey = new Color(0.5f, 0.5f, 0.5f);
            Assert.IsTrue(Needs(float.NaN, grey, 1f, grey), "never rendered");
            Assert.IsFalse(Needs(1f, grey, 1.05f, grey), "a small flicker of the clock");
            Assert.IsTrue(Needs(1.45f, grey, 0.74f, grey), "noon to night");
            Assert.IsTrue(Needs(1f, grey, 1f, new Color(0.2f, 0.25f, 0.4f)), "the fog turned blue");
        }

        // ---- The area look numbers (AreaLookNumbers is internal to Crpg.Editor: read by name) ----

        private static readonly Type Numbers = typeof(AreaLookBuilder).Assembly.GetType("Crpg.Editor.AreaLookNumbers");

        private static object Static(string name) =>
            Numbers.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(null);

        private static T Field<T>(object item, string name) => (T)item.GetType().GetField(name).GetValue(item);

        [Test]
        public void Grades_LightVignette_GentleBloom_OnLightSourcesOnly()
        {
            var maxVignette = (float)Static("MaxVignette");
            var maxBloom = (float)Static("MaxBloom");
            var menus = (string[])Static("MenuGrades");
            foreach (var grade in ((IEnumerable)Static("Grades")).Cast<object>())
            {
                var name = Field<string>(grade, "Name");
                Assert.GreaterOrEqual(Field<float>(grade, "BloomThreshold"), 1f, name + ": bloom on light sources only");
                if (menus.Contains(name))
                {
                    continue;
                }

                Assert.LessOrEqual(Field<float>(grade, "Vignette"), maxVignette, name + ": a light vignette");
                Assert.LessOrEqual(Field<float>(grade, "BloomIntensity"), maxBloom, name + ": gentle bloom");
                if (name.EndsWith("_Day"))
                {
                    // A painted white wall in the noon sun comes to about 1.2: it must not bloom.
                    Assert.GreaterOrEqual(Field<float>(grade, "BloomThreshold"), 1.3f, name);
                }
            }
        }

        [Test]
        public void LayerGrades_AreMistOvercastAndRain()
        {
            var names = ((IEnumerable)Static("LayerGrades")).Cast<object>().Select(g => Field<string>(g, "Name")).ToArray();
            Assert.AreEqual(new[] { "Layer_Mist", "Layer_Overcast", "Layer_Rain" }, names);
            Assert.AreEqual(Crpg.Game.Exploration.Atmosphere.Layers.Length, names.Length, "one grade per air layer");
        }

        private static object Look(string id) => ((IEnumerable)Static("Looks")).Cast<object>().First(l => Field<string>(l, "Id") == id);

        [Test]
        public void TheOpening_ReadsAsTheLastOfTheDay_NotNight()
        {
            var gate = Field<object>(Look("gate"), "Day");
            // How strongly the low sun lights flat ground: before QB-5, 1.0 at 16 degrees (0.28: it read as night).
            var onGround = Field<float>(gate, "Intensity") * Mathf.Sin(Field<float>(gate, "Pitch") * Mathf.Deg2Rad);
            Assert.GreaterOrEqual(onGround, 0.5f);
            Assert.Greater(Field<Color>(gate, "Sky").grayscale, 0.5f, "a dusk sky, not a night one");
        }

        [Test]
        public void TheNightMoon_StaysBrightEnoughToReadTheGround()
        {
            foreach (var id in new[] { "old-dell", "diggings", "road" })
            {
                var night = Field<object>(Look(id), "Night");
                Assert.GreaterOrEqual(Field<float>(night, "Intensity"), 0.7f, id + ": the moon (owner, 2026-12-12)");
                Assert.Greater(Field<Color>(night, "Sky").grayscale, 0.38f, id + ": the moonlit fill");
            }
        }

        [Test]
        public void TheFog_LeavesThePartyClear_AtTheUsualZoom()
        {
            // The camera sits 20 m from the party at the start zoom: fog that starts nearer than 12 m would grey them.
            foreach (var look in ((IEnumerable)Static("Looks")).Cast<object>())
            {
                foreach (var time in new[] { "Day", "Dusk", "Night" })
                {
                    var row = Field<object>(look, time);
                    Assert.GreaterOrEqual(Field<float>(row, "FogStart"), 12f, $"{Field<string>(look, "Id")} {time}");
                    Assert.Greater(Field<float>(row, "FogEnd") - Field<float>(row, "FogStart"), 40f, $"{Field<string>(look, "Id")} {time}: no wall of fog");
                }
            }
        }

        [Test]
        public void TheMine_LampsCarryThePicture_InThinCoolAir()
        {
            // Round 2 (Run B shots): warm dust air washed the Upper Workings sepia edge to edge. The warmth is the lamps';
            // the air is dark and leans cool, and the fill is cooler than the lamps.
            var mine = Field<object>(Look("mine-upper"), "Day");
            var fog = Field<Color>(mine, "Fog");
            Assert.LessOrEqual(fog.r, fog.b, "the air is not warm");
            Assert.Less(fog.grayscale, 0.08f, "the far floor darkens rather than hazing");
            Assert.GreaterOrEqual(Field<float>(mine, "FogStart"), 18f, "the air starts beyond the party");
            var sky = Field<Color>(mine, "Sky");
            Assert.GreaterOrEqual(sky.b, sky.r, "rock away from the lamps reads cool");
            Assert.GreaterOrEqual(Field<float>(mine, "Warm"), 1.6f, "the lamps carry the picture");
        }
    }
}
