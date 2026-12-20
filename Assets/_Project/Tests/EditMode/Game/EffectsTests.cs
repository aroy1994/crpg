using System;
using System.Linq;
using Crpg.Editor;
using Crpg.Game.Fx;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>QB-6: the effects' rules: the budget by graphics level, the traditions' looks, and the life effects' timing.</summary>
    public class EffectsTests
    {
        // ---- Budget ----

        [Test]
        public void LowerLevelsSpendLess()
        {
            var low = EffectBudget.For(EffectBudget.Low);
            var medium = EffectBudget.For(EffectBudget.Medium);
            var high = EffectBudget.For(EffectBudget.High);
            Assert.Less(low.RateScale, medium.RateScale);
            Assert.Less(medium.RateScale, high.RateScale);
            Assert.Less(low.LiveBursts, medium.LiveBursts);
            Assert.Less(medium.LiveBursts, high.LiveBursts);
            Assert.Less(low.CullMetres, medium.CullMetres);
            Assert.LessOrEqual(low.BreathFigures, medium.BreathFigures);
            Assert.IsFalse(low.SmallTouches, "Low drops motes and drips first");
            Assert.IsTrue(medium.SmallTouches);
        }

        [Test]
        public void AnUnknownLevelIsMedium()
        {
            Assert.AreEqual(EffectBudget.Medium, EffectBudget.For("ultra").Level);
            Assert.AreEqual(EffectBudget.Medium, EffectBudget.For(null).Level);
            Assert.AreEqual(EffectBudget.High, EffectBudget.For("HIGH").Level);
        }

        [Test]
        public void BurstsStopAtTheCap()
        {
            var medium = EffectBudget.For(EffectBudget.Medium);
            Assert.IsTrue(medium.CanBurst(0));
            Assert.IsTrue(medium.CanBurst(medium.LiveBursts - 1));
            Assert.IsFalse(medium.CanBurst(medium.LiveBursts));
        }

        [Test]
        public void EmittersPauseOffScreenOrFarAway()
        {
            var medium = EffectBudget.For(EffectBudget.Medium);
            Assert.IsTrue(medium.ShouldPlay(true, 5f));
            Assert.IsFalse(medium.ShouldPlay(false, 5f), "off screen");
            Assert.IsFalse(medium.ShouldPlay(true, medium.CullMetres + 1f), "too far from the camera's focus");
        }

        [Test]
        public void ParticleCapsScaleButNeverVanish()
        {
            Assert.AreEqual(60, EffectBudget.For(EffectBudget.High).MaxParticles(60));
            Assert.AreEqual(21, EffectBudget.For(EffectBudget.Low).MaxParticles(60));
            Assert.AreEqual(1, EffectBudget.For(EffectBudget.Low).MaxParticles(1));
        }

        // ---- Traditions ----

        [Test]
        public void EveryTraditionHasALook()
        {
            foreach (var tradition in Crpg.Data.Known.Traditions)
            {
                Assert.IsNotNull(TraditionLooks.For(tradition), tradition);
            }

            Assert.IsNull(TraditionLooks.For(null), "innate magic without a tradition shows only its element");
            Assert.IsNull(TraditionLooks.For("tradition.none"));
        }

        [Test]
        public void TraditionsKeepToArtDirection()
        {
            Assert.AreEqual(TraditionMotif.Halo, TraditionLooks.For(TraditionLooks.Divine).Motif);
            Assert.AreEqual(TraditionMotif.Facets, TraditionLooks.For(TraditionLooks.Arcane).Motif);
            Assert.AreEqual(TraditionMotif.Growth, TraditionLooks.For(TraditionLooks.Primal).Motif);
            Assert.AreEqual(TraditionMotif.Wisps, TraditionLooks.For(TraditionLooks.Occult).Motif);

            // Divine is warm gold.
            var divine = TraditionLooks.For(TraditionLooks.Divine);
            var (divineHue, _) = TraditionLooks.HueAndSaturation(divine.R, divine.G, divine.B);
            Assert.That(divineHue, Is.InRange(25f, 55f), "gold");

            // Primal is green, with earth.
            var primal = TraditionLooks.For(TraditionLooks.Primal);
            Assert.Greater(primal.G, primal.R);
            Assert.Greater(primal.G, primal.B);
            Assert.IsNotNull(primal.Second, "earth");
        }

        [Test]
        public void ArcaneIsWhiterThanWardLight()
        {
            var arcane = TraditionLooks.For(TraditionLooks.Arcane);
            var (_, arcaneSaturation) = TraditionLooks.HueAndSaturation(arcane.R, arcane.G, arcane.B);
            var ward = TraditionLooks.WardLight;
            var (_, wardSaturation) = TraditionLooks.HueAndSaturation(ward[0], ward[1], ward[2]);
            Assert.Less(arcaneSaturation, wardSaturation * 0.6f, "arcane is a crisp white-blue, not the Elder ward-light");
        }

        [Test]
        public void OccultIsADuskyVioletNotTheTouchedFrost()
        {
            var occult = TraditionLooks.For(TraditionLooks.Occult);
            var (occultHue, occultSaturation) = TraditionLooks.HueAndSaturation(occult.R, occult.G, occult.B);
            var touched = TraditionLooks.TouchedViolet;
            var (touchedHue, touchedSaturation) = TraditionLooks.HueAndSaturation(touched[0], touched[1], touched[2]);
            Assert.That(occultHue, Is.InRange(270f, 330f), "violet");
            Assert.Greater(Math.Abs(occultHue - touchedHue), 25f, "warmer than the Touched's violet");
            Assert.Less(occultSaturation, touchedSaturation * 0.7f, "greyer than the Touched's violet");
            Assert.Less(occult.Count, 1f, "quiet");
        }

        [Test]
        public void NoTraditionIsBloodRed()
        {
            foreach (var tradition in TraditionLooks.All)
            {
                var look = TraditionLooks.For(tradition);
                var (hue, saturation) = TraditionLooks.HueAndSaturation(look.R, look.G, look.B);
                Assert.IsFalse((hue < 15f || hue > 345f) && saturation > 0.5f, tradition);
            }
        }

        [Test]
        public void HueOfPureColours()
        {
            Assert.AreEqual(0f, TraditionLooks.HueAndSaturation(1f, 0f, 0f).Hue, 0.01f);
            Assert.AreEqual(120f, TraditionLooks.HueAndSaturation(0f, 1f, 0f).Hue, 0.01f);
            Assert.AreEqual(240f, TraditionLooks.HueAndSaturation(0f, 0f, 1f).Hue, 0.01f);
            Assert.AreEqual(0f, TraditionLooks.HueAndSaturation(0.5f, 0.5f, 0.5f).Saturation, 0.001f);
        }

        // ---- Life ----

        [Test]
        public void PlacesFromSceneNames()
        {
            Assert.AreEqual(EffectPlace.Outdoors, LifeEffects.PlaceFor("Silverdell"));
            Assert.AreEqual(EffectPlace.Outdoors, LifeEffects.PlaceFor("Opening_Deepdelve"));
            Assert.AreEqual(EffectPlace.Outdoors, LifeEffects.PlaceFor("Road_BurntMill"));
            Assert.AreEqual(EffectPlace.Indoors, LifeEffects.PlaceFor("Chapel_StWendel"));
            Assert.AreEqual(EffectPlace.Mine, LifeEffects.PlaceFor("Mine_UpperWorkings"));
            Assert.AreEqual(EffectPlace.ElderCold, LifeEffects.PlaceFor("Mine_DeepWorks"));
            Assert.AreEqual(EffectPlace.ElderCold, LifeEffects.PlaceFor("Mine_Breach"));
        }

        [Test]
        public void BreathShowsInTheColdHoursOnly()
        {
            Assert.AreEqual(1f, LifeEffects.Breath(5, WeatherKind.Clear, 0f, EffectPlace.Outdoors), "dawn");
            Assert.AreEqual(0f, LifeEffects.Breath(13, WeatherKind.Clear, 0f, EffectPlace.Outdoors), "noon");
            Assert.That(LifeEffects.Breath(8.5, WeatherKind.Clear, 0f, EffectPlace.Outdoors), Is.InRange(0.1f, 0.9f), "fading in the morning");
            Assert.AreEqual(1f, LifeEffects.Breath(22, WeatherKind.Clear, 0f, EffectPlace.Outdoors), "night");
            Assert.Greater(LifeEffects.Breath(18, WeatherKind.Rain, 0f, EffectPlace.Outdoors), LifeEffects.Breath(18, WeatherKind.Clear, 0f, EffectPlace.Outdoors), "rain is colder");
            Assert.Greater(LifeEffects.Breath(12, WeatherKind.Clear, 0.4f, EffectPlace.Outdoors), 0f, "a frosty day");
            Assert.AreEqual(0f, LifeEffects.Breath(5, WeatherKind.Clear, 1f, EffectPlace.Indoors), "warm rooms");
            Assert.AreEqual(0f, LifeEffects.Breath(5, WeatherKind.Clear, 0f, EffectPlace.Mine), "the mine's steady air");
            Assert.AreEqual(1f, LifeEffects.Breath(13, WeatherKind.Clear, 0f, EffectPlace.ElderCold), "the Elder cold");
        }

        [Test]
        public void ChimneysSmokeHardestAtMealtimes()
        {
            Assert.AreEqual(1f, LifeEffects.HearthSmoke(7.5));
            Assert.AreEqual(1f, LifeEffects.HearthSmoke(18));
            Assert.Less(LifeEffects.HearthSmoke(13), 1f);
            Assert.Less(LifeEffects.HearthSmoke(2), LifeEffects.HearthSmoke(13));
            Assert.Greater(LifeEffects.HearthSmoke(2), 0f, "a banked fire still smokes");
        }

        [Test]
        public void TheForgeSparksWhileTheSmithWorks()
        {
            Assert.IsTrue(LifeEffects.ForgeWorking(10));
            Assert.IsFalse(LifeEffects.ForgeWorking(5));
            Assert.IsFalse(LifeEffects.ForgeWorking(20));
        }

        [Test]
        public void EavesDripWithTheRainAndAfter()
        {
            Assert.AreEqual(0f, LifeEffects.Drips(0f, 0f));
            Assert.AreEqual(1f, LifeEffects.Drips(1f, 1f));
            Assert.Greater(LifeEffects.Drips(0f, 0.8f), 0f, "still dripping after the rain stops");
            Assert.AreEqual(0f, LifeEffects.Drips(0f, LifeEffects.DripAfterRainWetness), "dry enough");
        }

        [Test]
        public void MotesHangOnlyInStillAirBeams()
        {
            Assert.IsTrue(LifeEffects.MotesInBeam(EffectPlace.Mine, true, 50f, 2f));
            Assert.IsFalse(LifeEffects.MotesInBeam(EffectPlace.Outdoors, true, 50f, 2f), "open air");
            Assert.IsFalse(LifeEffects.MotesInBeam(EffectPlace.Mine, false, 0f, 2f), "a point light has no beam");
            Assert.IsFalse(LifeEffects.MotesInBeam(EffectPlace.Mine, true, 150f, 2f), "a flood, not a beam");
            Assert.IsFalse(LifeEffects.MotesInBeam(EffectPlace.Indoors, true, 40f, 0.05f), "too dim to show dust");
        }

        [Test]
        public void FireAndLampLightsFlickerButWardLightDoesNot()
        {
            Assert.AreEqual(FlickerKind.Fire, LifeEffects.FlickerFor("Forge Light", 1f, 0.5f, 0.25f));
            Assert.AreEqual(FlickerKind.Fire, LifeEffects.FlickerFor("Wall Torch 3", 1f, 0.6f, 0.3f));
            Assert.AreEqual(FlickerKind.Lamp, LifeEffects.FlickerFor("Lantern Light", 1f, 0.7f, 0.4f));
            Assert.AreEqual(FlickerKind.Lamp, LifeEffects.FlickerFor("Candle", 1f, 0.75f, 0.5f));
            Assert.AreEqual(FlickerKind.None, LifeEffects.FlickerFor("Ward Lamp", 0.75f, 0.85f, 1f), "blue-white ward-light holds steady");
            Assert.AreEqual(FlickerKind.None, LifeEffects.FlickerFor("Fill Light", 1f, 0.9f, 0.8f));
        }

        [Test]
        public void HitsKickUpDustNeverBlood()
        {
            Assert.AreEqual(0, LifeEffects.HitDust(false, false, true), "a miss");
            Assert.Greater(LifeEffects.HitDust(true, false, true), 0);
            Assert.Greater(LifeEffects.HitDust(true, true, true), LifeEffects.HitDust(true, false, true), "a critical throws more");
            Assert.AreEqual(0, LifeEffects.HitDust(true, true, false), "a ghost has no feet in the dust");
        }

        // ---- The pass ----

        [Test]
        public void TheEffectsPassCoversTheSlice()
        {
            foreach (var scene in new[] { "Opening_Deepdelve", "Silverdell", "Chapel_StWendel", "Mine_UpperWorkings" })
            {
                Assert.Contains(scene, GreyboxBuilder.EffectScenes.ToList());
            }
        }
    }
}
