using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Editor;
using Crpg.Game.Audio;
using NUnit.Framework;
using UnityEngine;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// QB-9, the sound pass: the ground under a foot picks the footstep set; each ancestry steps at its own pitch and
    /// gait; what a walker wears adds its layer; dialogue sits on top of the mix; the loudness check passes with only
    /// its listed exceptions; the graveyard and the still tailings ponds stay silent; tension and stingers come and go.
    /// </summary>
    public class SoundPassTests
    {
        private const string Silverdell = "Silverdell";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static SoundscapeSettingsData Soundscape => Registry.OfType<SettingsData>().Select(s => s.Soundscape).Single(s => s != null);

        private static FootstepSettingsData Steps => Soundscape.Footsteps;

        private static string OurAssets => Path.GetDirectoryName(TestContent.DataRoot.TrimEnd('/', '\\'));

        private static string ProjectRoot => Path.GetDirectoryName(Path.GetDirectoryName(OurAssets));

        // ---- Surface to footstep set ----

        [TestCase(Footsteps.Grass, AudioIds.FootstepGrass)]
        [TestCase(Footsteps.Gravel, AudioIds.FootstepGravel)]
        [TestCase(Footsteps.Water, AudioIds.FootstepWater)]
        [TestCase(Footsteps.Leaves, AudioIds.FootstepLeaves)]
        [TestCase(Footsteps.Mud, AudioIds.FootstepMud)]
        [TestCase(Footsteps.Wood, AudioIds.FootstepWood)]
        [TestCase(Footsteps.Stone, AudioIds.FootstepStone)]
        [TestCase(Footsteps.Dirt, AudioIds.FootstepDirt)]
        public void EverySurface_HasItsOwnFootstepSet(string surface, string cueId)
        {
            Assert.AreEqual(cueId, Footsteps.CueFor(surface));
            CollectionAssert.Contains((System.Collections.ICollection)AreaData.Surfaces, surface, "areas and rules may name it");
            var cue = Registry.Get<AudioCueData>(cueId);
            Assert.GreaterOrEqual(cue.Clips.Count, 4, cueId + " is heard over and over: it needs variants");
            Assert.AreEqual(0.05, cue.PitchVariation, 1e-9, cueId);
        }

        [Test]
        public void TheGround_IsReadInOrder_PatchThenPieceThenWaterThenRoofThenPaintThenArea()
        {
            var green = new GroundLayers { Grass = 0.8f, Mud = 0.2f };
            var outdoors = Registry.Get<AreaData>("area.silverdell-old-dell");
            var tavern = Registry.Get<AreaData>("area.lucky-strike");
            string Resolve(string patch, string piece, bool wading, AreaData area, GroundLayers? painted) =>
                GroundSounds.Resolve(new GroundClues { Patch = patch, ObjectSurface = piece, Wading = wading, Area = area, Painted = painted }, Steps);

            Assert.AreEqual(Footsteps.Straw, Resolve(Footsteps.Straw, Footsteps.Wood, true, outdoors, green), "a laid patch wins");
            Assert.AreEqual(Footsteps.Wood, Resolve(null, Footsteps.Wood, true, outdoors, green), "a bridge deck is wood over the water");
            Assert.AreEqual(Footsteps.Water, Resolve(null, null, true, outdoors, green), "wading");
            Assert.AreEqual(Footsteps.Wood, Resolve(null, null, false, tavern, green), "under a roof the floor is the area's own");
            Assert.AreEqual(Footsteps.Grass, Resolve(null, null, false, outdoors, green), "the green is grass");
            Assert.AreEqual(Footsteps.Dirt, Resolve(null, null, false, outdoors, null), "no paint: the area's ground");
            Assert.AreEqual(Footsteps.Dirt, GroundSounds.Resolve(null, Steps));
        }

        [Test]
        public void ThePaintedLayers_SoundLikeWhatTheyAre_AndTheDellwoodIsLeafLitter()
        {
            string Of(GroundLayers layers, string area = null) => GroundSounds.SurfaceOf(layers, Steps, area);
            Assert.AreEqual(Footsteps.Grass, Of(new GroundLayers { Grass = 0.6f, Mud = 0.4f }));
            Assert.AreEqual(Footsteps.Dirt, Of(new GroundLayers { Grass = 0.3f, Mud = 0.7f }), "trodden earth: the lanes");
            Assert.AreEqual(Footsteps.Mud, Of(new GroundLayers { WetMud = 0.6f, Mud = 0.4f }), "puddles and ruts");
            Assert.AreEqual(Footsteps.Gravel, Of(new GroundLayers { Gravel = 0.7f, Grass = 0.3f }), "the drives, the spoil");
            Assert.AreEqual(Footsteps.Leaves, Of(new GroundLayers { Grass = 1f }, "area.dellwood"), "grass under the Dellwood's trees is leaf litter");
            Assert.AreEqual(Footsteps.Leaves, Of(new GroundLayers { Leaf = 0.9f, Grass = 0.1f }), "QB-1's leaf layer, once painted");

            // A textured ground's vertex colour: red earth, green wet mud, blue gravel, the rest grass.
            var mix = GroundSounds.FromMixColour(0.1f, 0f, 0.7f);
            Assert.AreEqual(0.2f, mix.Grass, 1e-5f);
            Assert.AreEqual(Footsteps.Gravel, Of(mix));
        }

        [Test]
        public void TheUntexturedPaint_IsReadAsTheGroundMaterialReadsIt()
        {
            // The builders' palette: turf, the lanes, puddles, a gravel drive, dry grass.
            var palette = new[]
            {
                new Color(0.36f, 0.45f, 0.27f), new Color(0.42f, 0.35f, 0.26f), new Color(0.16f, 0.13f, 0.1f), new Color(0.55f, 0.53f, 0.5f),
                new Color(0.48f, 0.46f, 0.3f), new Color(0.38f, 0.4f, 0.24f),
            };
            foreach (var colour in palette)
            {
                var ours = GroundSounds.FromPaint(colour.r, colour.g, colour.b);
                var theirs = Blender2GroundMix.FromPaint(colour.r, colour.g, colour.b);
                Assert.AreEqual(Strongest(theirs.Grass, theirs.Mud, theirs.WetMud, theirs.Gravel), Strongest(ours.Grass, ours.Mud, ours.WetMud, ours.Gravel), colour.ToString());
            }
        }

        private static int Strongest(params float[] layers) => System.Array.IndexOf(layers, layers.Max());

        [Test]
        public void GroundRules_NameKnownSurfaces_AndTheBridgeDecksAreWood()
        {
            Assert.That(Steps.Check(), Is.Empty);
            Assert.AreEqual(Footsteps.Wood, GroundSounds.SurfaceOfName(new[] { "Dell footbridge Deck" }, Steps.GroundObjects));
            Assert.AreEqual(Footsteps.Cobble, GroundSounds.SurfaceOfName(new[] { "Cobbles-OldDell-Street" }, Steps.GroundObjects));
            Assert.IsNull(GroundSounds.SurfaceOfName(new[] { "Ground-Silverdell", "Valley Ground" }, Steps.GroundObjects), "the ground itself is read by its paint");
        }

        // ---- Size: halfling to dwarf ----

        [Test]
        public void Sizes_HalflingsStepHigherAndQuicker_DwarvesLowerHeavierAndBooted()
        {
            var halfling = Footsteps.SizeOf(Steps, "ancestry.halfling", 0.6f);
            var human = Footsteps.SizeOf(Steps, "ancestry.human", 1f);
            var dwarf = Footsteps.SizeOf(Steps, "ancestry.dwarf", 0.78f);
            var variation = Registry.Get<AudioCueData>(AudioIds.FootstepDirt).PitchVariation;

            var (halflingLow, halflingHigh) = Footsteps.PitchRange(halfling, variation);
            var (humanLow, humanHigh) = Footsteps.PitchRange(human, variation);
            var (dwarfLow, dwarfHigh) = Footsteps.PitchRange(dwarf, variation);
            Assert.Greater(halflingLow, humanLow, "a halfling's lowest step is above a human's lowest");
            Assert.Greater(halflingLow, dwarfHigh, "a halfling never sounds like a dwarf");
            Assert.Less(dwarfHigh, humanHigh);
            Assert.That(humanLow, Is.EqualTo(0.95f).Within(1e-4f));
            Assert.That(humanHigh, Is.EqualTo(1.05f).Within(1e-4f));

            Assert.Greater(dwarf.Volume, human.Volume, "a dwarf thumps");
            Assert.IsTrue(dwarf.Boots, "dwarves are always booted");
            Assert.IsFalse(halfling.Boots);

            // Cadence: a halfling's short legs step more often than a human's; a dwarf's stumping gait more often still for his height.
            int StepsOver(float scale)
            {
                var cadence = new FootstepCadence();
                var count = 0;
                for (var frame = 0; frame < 600; frame++)
                {
                    count += cadence.Advance(1.5f, scale, 1f / 60f);
                }

                return count;
            }

            Assert.Greater(StepsOver(0.6f * (float)halfling.Stride), StepsOver(1f));
            Assert.Greater(StepsOver(0.78f * (float)dwarf.Stride), StepsOver(0.78f));
        }

        [Test]
        public void Sizes_AnUnknownWalker_TakesTheNearestFigure()
        {
            Assert.AreEqual("ancestry.halfling", Footsteps.SizeOf(Steps, null, 0.62f).Ancestry, "a small townsperson");
            Assert.AreEqual("ancestry.human", Footsteps.SizeOf(Steps, "ancestry.no-profile", 1f).Ancestry);
            Assert.AreEqual(1, Footsteps.SizeOf(new FootstepSettingsData(), "ancestry.dwarf", 0.7f).Pitch, "no profiles: no change");
        }

        [TestCase(null, "armor.unarmored", Footsteps.Cloth)]
        [TestCase("leather armor", "armor.light", Footsteps.Leather)]
        [TestCase("hide armor", "armor.medium", Footsteps.Leather)]
        [TestCase("chain mail", "armor.medium", Footsteps.Armour)]
        [TestCase("full plate", "armor.heavy", Footsteps.Armour)]
        public void WhatTheWalkerWears_PicksItsLayer(string armour, string proficiency, string wear)
        {
            Assert.AreEqual(wear, Footsteps.WearOf(armour, proficiency));
            foreach (var cue in new[] { Footsteps.WearStepCue(wear), Footsteps.WearFoleyCue(wear), AudioIds.FootstepBoot })
            {
                Assert.IsNotEmpty(Registry.Get<AudioCueData>(cue).Clips, cue);
            }
        }

        // ---- Foley ----

        [Test]
        public void Doors_SoundLikeWhatTheyAre_AndGemsClick()
        {
            Assert.AreEqual(AudioIds.DoorCreak, Foley.DoorCue("Chapel Door", false, AudioIds.Door));
            Assert.AreEqual(AudioIds.DoorStone, Foley.DoorCue("Elder Vault Door", false, AudioIds.Door));
            Assert.AreEqual(AudioIds.DoorStone, Foley.DoorCue("Elder Vault Door", true, AudioIds.DoorClose));
            Assert.AreEqual(AudioIds.DoorClose, Foley.DoorCue("Home Door home.ashby", true, AudioIds.DoorClose));
            Assert.AreEqual(AudioIds.Door, Foley.DoorCue("Home Door home.ashby", false, AudioIds.Door));
            Assert.AreEqual(AudioIds.PickupGem, Foley.PickupCue(new[] { "item.mesmerizing-opal" }, 0));
            Assert.AreEqual(AudioIds.PickupGem, Foley.PickupCue(new[] { "item.silver-ore" }, 0));
            foreach (var id in new[] { AudioIds.DoorCreak, AudioIds.DoorStone, AudioIds.DoorClose, AudioIds.Sit, AudioIds.PickupGem, AudioIds.WeaponDraw, AudioIds.WeaponSheathe })
            {
                var cue = Registry.Get<AudioCueData>(id);
                Assert.IsNotEmpty(cue.Clips, id);
                Assert.That(cue.Volume, Is.LessThanOrEqualTo(0.8), id + " sits under dialogue");
            }
        }

        // ---- The mix: dialogue on top ----

        [Test]
        public void Dialogue_IsAlwaysOnTop()
        {
            var s = Soundscape;
            Assert.AreEqual(1f, SoundMix.Duck(MixGroup.Voice, true, true, s), "the voice is never ducked");
            foreach (var group in new[] { MixGroup.Music, MixGroup.Ambience, MixGroup.Place, MixGroup.Effects })
            {
                Assert.AreEqual(1f, SoundMix.Duck(group, false, false, s), group + " plays fully with nobody talking");
                Assert.Less(SoundMix.Duck(group, true, false, s), 1f, group + " steps back under talk");
                Assert.LessOrEqual(SoundMix.Duck(group, true, true, s), SoundMix.Duck(group, true, false, s), group + ": a voiced line pushes it further, never less");
            }

            Assert.Less(SoundMix.Duck(MixGroup.Music, true, true, s), SoundMix.Duck(MixGroup.Music, true, false, s), "a voiced line is louder still over the music");
            Assert.Greater(SoundMix.Duck(MixGroup.Effects, true, false, s), SoundMix.Duck(MixGroup.Music, true, false, s), "effects step back less than the beds");
            Assert.AreEqual(1f, SoundMix.Duck(MixGroup.Music, false, false, null), "no settings: no ducking");
        }

        // ---- The loudness check ----

        private static AudioLoudnessCheck.Report CheckTheGame() =>
            AudioLoudnessCheck.Check(Registry.OfType<AudioCueData>(), AudioLoudnessCheck.Measured(File.ReadAllText(Path.Combine(ProjectRoot, "Tools", "Audio", "last-run.json"))), Soundscape.DialogueDuck);

        [Test]
        public void Loudness_AcrossTheGame_HasNoOutliersButTheListedOnes()
        {
            var report = CheckTheGame();
            Assert.Greater(report.ClipsMeasured, 250, "every processed clip is measured");
            var accepted = AudioLoudnessCheck.Exceptions(File.ReadAllText(Path.Combine(OurAssets, "Audio", "loudness-exceptions.json")));
            foreach (var reason in accepted.Values)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(reason), "an accepted outlier needs a reason");
            }

            var flagged = report.Findings.Where(f => !accepted.ContainsKey((f.CueId, f.Rule))).Select(f => f.ToString()).ToList();
            Assert.IsEmpty(flagged, "Loudness outliers (fix the cue's volume or the clip, or list it with a reason in Audio/loudness-exceptions.json):\n" + string.Join("\n", flagged));
            var stale = accepted.Keys.Where(k => !report.Findings.Any(f => f.CueId == k.cue && f.Rule == k.rule)).ToList();
            Assert.IsEmpty(stale, "Listed as an outlier but no longer one (take it off the list): " + string.Join(", ", stale));
        }

        [Test]
        public void Loudness_TheCheckCatchesALoudCue_AJumpyCue_AndTalkThatIsDrownedOut()
        {
            var loud = new AudioCueData { Id = "audio.sfx.too-loud", Kind = AudioCueData.Effect, Volume = 1 };
            loud.Clips.Add("a.ogg");
            var jumpy = new AudioCueData { Id = "audio.sfx.jumpy", Kind = AudioCueData.Effect, Volume = 0.5 };
            jumpy.Clips.AddRange(new[] { "b.ogg", "c.ogg" });
            var music = new AudioCueData { Id = "audio.music.blaring", Kind = AudioCueData.Music, Volume = 1 };
            music.Clips.Add("d.ogg");
            var voice = new AudioCueData { Id = "audio.voice.line", Kind = AudioCueData.Voice, Volume = 1, Text = "x" };
            voice.Clips.Add("e.ogg");
            var measured = new Dictionary<string, double> { ["a.ogg"] = -8, ["b.ogg"] = -16, ["c.ogg"] = -26, ["d.ogg"] = -14, ["e.ogg"] = -18 };

            var findings = AudioLoudnessCheck.Check(new[] { loud, jumpy, music, voice }, measured, 0.5).Findings;
            Assert.That(findings.Any(f => f.CueId == loud.Id && f.Rule == "loud"));
            Assert.That(findings.Any(f => f.CueId == jumpy.Id && f.Rule == "spread"));
            Assert.That(findings.Any(f => f.CueId == music.Id && f.Rule == "dialogue"), "music at -14 ducked by half is -20: on top of a -18 line, not under it");
            Assert.AreEqual(-6.02, AudioLoudnessCheck.Heard(0, 0.5), 0.01);
        }

        [Test]
        public void EveryWiredClip_IsInPlainGitsFolder_AndMeasured()
        {
            var measured = AudioLoudnessCheck.Measured(File.ReadAllText(Path.Combine(ProjectRoot, "Tools", "Audio", "last-run.json")));
            var wired = Registry.OfType<AudioCueData>().SelectMany(c => c.Clips).Where(p => p.Contains("/Processed/cc0/")).Distinct().ToList();
            Assert.GreaterOrEqual(wired.Count, 100, "QB-9 wired the staged clips");
            var unmeasured = wired.Where(p => !measured.ContainsKey(p)).ToList();
            Assert.IsEmpty(unmeasured, "a wired clip with no measurement in Tools/Audio/last-run.json: " + string.Join(", ", unmeasured));
        }

        // ---- Silent where intended ----

        [Test]
        public void TheGraveyard_StaysSilent_EvenUnderTension()
        {
            var graveyard = Registry.Get<AreaData>("area.dell-graveyard");
            var situation = new MusicSituation
            {
                AreaMusic = graveyard.Music, AreaMusicDusk = graveyard.MusicDusk, AreaMusicNight = graveyard.MusicNight, ClockMinutes = 12 * 60,
                Tension = true, TensionMusic = AudioIds.MusicTension,
            };
            Assert.IsNull(MusicChooser.Choose(situation), "no music among the graves, not even when something is watching");

            // No layer of life (birds, crickets, crows, the market, the crowd) is placed where it reaches the graveyard.
            var lively = new[] { AudioIds.PlaceBirds, AudioIds.PlaceNightInsects, AudioIds.PlaceCrows, AudioIds.PlaceMarket, "audio.place.crowd" };
            var walls = GreyboxBuilder.GraveyardArea;
            foreach (var spot in GreyboxBuilder.SoundLayout(Silverdell).Where(s => lively.Contains(s.Cue)))
            {
                Assert.Greater(Distance(walls, spot.At), spot.Gone, spot.Name + " carries into the graveyard");
            }
        }

        [Test]
        public void TheTailingsPonds_AreStillAndSilent_WhileRunningWaterSounds()
        {
            Assert.IsNull(WaterSounds.CueFor("Tailings Pond"), "still water makes no sound");
            Assert.IsNull(WaterSounds.CueFor("Tailings Water"));
            Assert.AreEqual(AudioIds.PlaceRiver, WaterSounds.CueFor("Silverrun Water"));
            Assert.AreEqual(AudioIds.PlaceStream, WaterSounds.CueFor("Mill Race Water"));
            Assert.AreEqual(AudioIds.PlaceStream, WaterSounds.CueFor("Clearspring Water"));

            // "Utter stillness" (the Dell Valley doc): nothing the builder places carries onto the ponds, wind included.
            // (The Silverrun's own line runs past below them and is heard there, as a river would be.)
            foreach (var pond in GreyboxBuilder.TailingsPondAreas)
            {
                foreach (var spot in GreyboxBuilder.SoundLayout(Silverdell))
                {
                    Assert.Greater(Distance(pond, spot.At), spot.Gone, spot.Name + " is heard on a tailings pond");
                }
            }

            foreach (var cue in new[] { AudioIds.PlaceRiver, AudioIds.PlaceStream })
            {
                Assert.IsNotEmpty(Registry.Get<AudioCueData>(cue).Clips, cue);
            }
        }

        private static float Distance(Rect rect, Vector3 at)
        {
            var dx = Mathf.Max(rect.xMin - at.x, at.x - rect.xMax, 0f);
            var dz = Mathf.Max(rect.yMin - at.z, at.z - rect.yMax, 0f);
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }

        // ---- Layers by the hour ----

        [Test]
        public void Layers_FadeByTheHour_AcrossMidnightToo()
        {
            const int fade = 90;
            Assert.AreEqual(1f, SoundMix.HoursGain(12 * 60, 5, 20, fade), "birds at noon");
            Assert.AreEqual(0f, SoundMix.HoursGain(0, 5, 20, fade), "no birds at midnight");
            Assert.AreEqual(0.5f, SoundMix.HoursGain(20 * 60, 5, 20, fade), 1e-4f, "half-way through the dusk fade at eight");
            Assert.That(SoundMix.HoursGain((19 * 60) + 30, 5, 20, fade), Is.GreaterThan(0.5f).And.LessThan(1f));
            Assert.AreEqual(1f, SoundMix.HoursGain(1 * 60, 21, 5, fade), "crickets at one in the morning");
            Assert.AreEqual(0f, SoundMix.HoursGain(12 * 60, 21, 5, fade), "no crickets at noon");
            Assert.AreEqual(0.5f, SoundMix.HoursGain(21 * 60, 21, 5, fade), 1e-4f);
            Assert.AreEqual(1f, SoundMix.HoursGain(3 * 60, -1, -1, fade), "no hours: always");
            Assert.AreEqual(1f, SoundMix.HoursGain((3 * 24 * 60) + (12 * 60), 5, 20, fade), "any day");
            Assert.AreEqual(0f, SoundMix.HoursGain(4 * 60, 5, 20, 0), "no fade: off before the hour");
        }

        // ---- Music: explore, tension, combat ----

        [Test]
        public void Mood_TensionRisesWithAWatchingFoe_HoldsAWhile_AndAFightTakesOver()
        {
            var mood = new MusicMood(10, 30);
            CollectionAssert.IsEmpty(mood.Update(0, false, false));
            Assert.IsFalse(mood.Tension);

            CollectionAssert.AreEqual(new[] { AudioIds.MusicStingTension }, mood.Update(1, true, false), "a foe looks up: one sting");
            Assert.IsTrue(mood.Tension);
            CollectionAssert.IsEmpty(mood.Update(2, true, false), "still looking: no second sting");
            CollectionAssert.IsEmpty(mood.Update(8, false, false));
            Assert.IsTrue(mood.Tension, "it holds a while after they give up");
            mood.Update(13, false, false);
            Assert.IsFalse(mood.Tension, "and then lets go");

            var start = mood.Update(20, true, true);
            CollectionAssert.AreEqual(new[] { AudioIds.MusicStingCombat, AudioIds.WeaponDraw }, start, "a fight: the drums and steel drawn");
            Assert.IsFalse(mood.Tension, "the fight's music takes over");
            CollectionAssert.AreEqual(new[] { AudioIds.WeaponSheathe }, mood.Update(40, false, false));
            CollectionAssert.AreEqual(new[] { AudioIds.WeaponDraw }, mood.Update(45, false, true), "a fight again within the gap: no second fanfare");
        }

        [Test]
        public void Music_TensionSitsBetweenExploringAndFighting()
        {
            var situation = new MusicSituation { AreaMusic = AudioIds.MusicTownDay, ClockMinutes = 12 * 60, TensionMusic = AudioIds.MusicTension };
            Assert.AreEqual(AudioIds.MusicTownDay, MusicChooser.Choose(situation));
            situation.Tension = true;
            Assert.AreEqual(AudioIds.MusicTension, MusicChooser.Choose(situation));
            situation.InCombat = true;
            Assert.AreEqual(AudioIds.MusicCombat, MusicChooser.Choose(situation));

            foreach (var id in new[] { AudioIds.MusicTension, AudioIds.MusicStingCombat, AudioIds.MusicStingTension })
            {
                var cue = Registry.Get<AudioCueData>(id);
                Assert.AreEqual(AudioCueData.Music, cue.Kind, id);
                Assert.IsNotEmpty(cue.Clips, id);
            }

            Assert.Less(Soundscape.NightMusicVolume, 1, "quieter at night");
        }

        // ---- Every QB-9 cue plays ----

        [Test]
        public void EveryNewCue_HasClips_AndTheDeepWorksHasItsOwnBed()
        {
            var fields = typeof(AudioIds).GetFields().Where(f => f.IsLiteral && f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue());
            foreach (var id in fields.Where(id => id != AudioIds.PlaceChickens && !id.StartsWith("audio.sfx.spell-")))
            {
                if (Registry.TryGet<AudioCueData>(id, out var cue))
                {
                    Assert.IsNotEmpty(cue.Clips, id);
                }
            }

            foreach (var id in new[]
                     {
                         AudioIds.FootstepBoot, AudioIds.FootstepCloth, AudioIds.FootstepLeather, AudioIds.FootstepArmour, AudioIds.FoleyCloth, AudioIds.FoleyLeather,
                         AudioIds.FoleyArmour, AudioIds.PlaceStream, AudioIds.PlaceBirds, AudioIds.PlaceNightInsects, AudioIds.PlaceWindGust, AudioIds.PlaceTreeCreak,
                         AudioIds.PlaceCrows, AudioIds.PlaceMineWork,
                     })
            {
                Assert.IsTrue(Registry.TryGet<AudioCueData>(id, out _), id + " is a cue");
            }

            Assert.AreEqual("audio.ambience.mine-deep", Registry.Get<AreaData>("area.mine-deep-works").Ambience);
            Assert.That(Soundscape.Check(), Is.Empty);
        }
    }
}
