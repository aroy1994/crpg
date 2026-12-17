using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Audio;
using Crpg.Game.Party;
using Crpg.Game.Settings;
using Crpg.Game.Story;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// BB-3: no cue is silent without a reason; effects pick a variant and a pitch from numbers a test can fix;
    /// footsteps follow the ground; the party's events sound; the voice test obeys its switch.
    /// </summary>
    public class SoundTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>Assets/_Project, found from the content folder beside it.</summary>
        private static string OurAssets => Path.GetDirectoryName(TestContent.DataRoot.TrimEnd('/', '\\'));

        private static string ProjectRoot => Path.GetDirectoryName(Path.GetDirectoryName(OurAssets));

        private static IEnumerable<AudioCueData> Cues => Registry.OfType<AudioCueData>();

        // ---- No silent cue ----

        [Test]
        public void EveryCue_HasAClip_OrIsListedAsSilentWithAReason()
        {
            var listFile = Path.Combine(OurAssets, "Audio", "silent-cues.json");
            var silent = ((JArray)JObject.Parse(File.ReadAllText(listFile))["silent"])
                .ToDictionary(entry => (string)entry["id"], entry => (string)entry["reason"]);
            foreach (var entry in silent)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.Value), entry.Key + " is listed as silent without a reason");
                Assert.IsTrue(Registry.TryGet<AudioCueData>(entry.Key, out var listed), entry.Key + " is listed as silent but is not a cue");
                Assert.IsEmpty(listed.Clips, entry.Key + " has clips now: take it off the silent list");
            }

            var unexplained = Cues.Where(cue => cue.Clips.Count == 0 && !silent.ContainsKey(cue.Id)).Select(cue => cue.Id).ToList();
            Assert.IsEmpty(unexplained, "Silent cues with no reason given in Audio/silent-cues.json: " + string.Join(", ", unexplained));
        }

        [Test]
        public void EveryClipOfOurOwn_IsOnDisk()
        {
            // Clips in the Asset Store packs aren't in the repository (the packs are imported by hand), so only our
            // own processed files can be checked here.
            var missing = Cues.SelectMany(cue => cue.Clips.Select(clip => (cue.Id, clip)))
                .Where(pair => pair.clip.StartsWith("Assets/_Project/") && !File.Exists(Path.Combine(ProjectRoot, pair.clip)))
                .Select(pair => pair.Id + ": " + pair.clip).ToList();
            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        [Test]
        public void EveryProcessedClip_IsUsedByACue()
        {
            var used = new HashSet<string>(Cues.SelectMany(cue => cue.Clips));
            var folder = Path.Combine(OurAssets, "Audio", "Processed");
            var unused = Directory.GetFiles(folder, "*.ogg", SearchOption.AllDirectories)
                .Select(file => "Assets/_Project/Audio/Processed/" + file.Substring(folder.Length + 1).Replace('\\', '/'))
                .Where(path => !used.Contains(path)).ToList();
            Assert.IsEmpty(unused, "Committed sound files no cue plays: " + string.Join(", ", unused));
        }

        [Test]
        public void Effects_HaveVariants_AndASmallPitchChange()
        {
            // The combat and footstep effects are heard over and over: each needs more than one clip.
            foreach (var id in new[]
                     {
                         AudioIds.WeaponHit, AudioIds.WeaponCriticalHit, AudioIds.WeaponMiss, AudioIds.ShieldBlock, AudioIds.BowShot,
                         AudioIds.FootstepStone, AudioIds.FootstepWood, AudioIds.FootstepDirt, AudioIds.Coins, AudioIds.UiClick,
                     })
            {
                var cue = Registry.Get<AudioCueData>(id);
                Assert.GreaterOrEqual(cue.Clips.Count, 2, id);
                Assert.AreEqual(0.05, cue.PitchVariation, 1e-9, id);
            }

            foreach (var cue in Cues.Where(c => c.Kind == AudioCueData.Effect))
            {
                Assert.LessOrEqual(cue.PitchVariation, 0.05 + 1e-9, cue.Id + ": effects vary by 5 % at most");
            }
        }

        [Test]
        public void CreatureSounds_NameRealCues_AndPeopleGrunt()
        {
            foreach (var creature in Registry.OfType<CreatureData>().Where(c => !string.IsNullOrEmpty(c.Sound)))
            {
                Assert.IsTrue(Registry.TryGet<AudioCueData>(creature.Sound, out var cue), creature.Id + " names " + creature.Sound);
                Assert.AreEqual(AudioCueData.Effect, cue.Kind);
            }

            Assert.AreEqual(AudioIds.CreatureRat, CreatureSounds.WhenHit(Registry, "creature.giant-rat", false));
            Assert.AreEqual(AudioIds.CreatureCrawler, CreatureSounds.WhenHit(Registry, "creature.giant-centipede", false));
            Assert.AreEqual(AudioIds.CreatureOoze, CreatureSounds.WhenHit(Registry, "creature.sump-ooze", false));
            Assert.AreEqual(AudioIds.CreatureGhost, CreatureSounds.WhenHit(Registry, "creature.ward-wraith", false));
            Assert.AreEqual(AudioIds.CreatureTouched, CreatureSounds.WhenHit(Registry, "creature.touched-rat", false));
            Assert.AreEqual(AudioIds.CreatureHuman, CreatureSounds.WhenHit(Registry, "creature.hollow-banner-thug", false));
            Assert.AreEqual(AudioIds.CreatureHuman, CreatureSounds.WhenHit(Registry, "build.quickstart-fighter", true));
            Assert.IsNull(CreatureSounds.WhenHit(Registry, "creature.bewitched-broom", false), "a broom has no voice");
            Assert.IsNull(CreatureSounds.WhenHit(Registry, "creature.no-such-thing", false));
        }

        // ---- Variants and pitch ----

        [Test]
        public void VariantPicker_IsFixedByItsNumbers_AndNeverRepeats()
        {
            var rolls = new Queue<double>(new[] { 0.0, 0.0, 0.99, 0.5, 0.0 });
            var picker = new VariantPicker(() => rolls.Dequeue());
            Assert.AreEqual(0, picker.Pick("cue", 4), "0.0 of four: the first");
            Assert.AreEqual(1, picker.Pick("cue", 4), "0.0 again: the first of the other three");
            Assert.AreEqual(3, picker.Pick("cue", 4), "0.99: the last");
            Assert.AreEqual(1, picker.Pick("cue", 4), "0.5 of the three that aren't the last one");
            Assert.AreEqual(0, picker.Pick("another", 4), "each cue remembers its own last clip");

            Assert.AreEqual(-1, new VariantPicker(() => 0.5).Pick("cue", 0), "no clips: nothing to play");
            Assert.AreEqual(0, new VariantPicker(() => 0.5).Pick("cue", 1));

            var random = new System.Random(7);
            var free = new VariantPicker(random.NextDouble);
            var last = -1;
            for (var i = 0; i < 200; i++)
            {
                var pick = free.Pick("cue", 3);
                Assert.That(pick, Is.InRange(0, 2));
                Assert.AreNotEqual(last, pick, "the same clip twice running");
                last = pick;
            }
        }

        [Test]
        public void Pitch_StaysWithinFivePercent()
        {
            Assert.AreEqual(0.95f, new VariantPicker(() => 0.0).Pitch(0.05), 1e-4f);
            Assert.AreEqual(1f, new VariantPicker(() => 0.5).Pitch(0.05), 1e-4f);
            Assert.AreEqual(1.05f, new VariantPicker(() => 0.999999).Pitch(0.05), 1e-4f);
            Assert.AreEqual(1f, new VariantPicker(() => 0.9).Pitch(0), "no variation: no change");

            var random = new System.Random(3);
            var picker = new VariantPicker(random.NextDouble);
            for (var i = 0; i < 500; i++)
            {
                Assert.That(picker.Pitch(0.05), Is.InRange(0.95f, 1.05f));
            }
        }

        // ---- Footsteps ----

        [TestCase("area.mine-upper-workings", "audio.sfx.footstep-mine")]
        [TestCase("area.mine-breach", "audio.sfx.footstep-mine")]
        [TestCase("area.chapel-st-wendel", "audio.sfx.footstep-stone")]
        [TestCase("area.lucky-strike", "audio.sfx.footstep-wood")]
        [TestCase("area.silverdell-diggings", "audio.sfx.footstep-dirt")]
        [TestCase("area.burnt-mill", "audio.sfx.footstep-dirt")]
        public void Footsteps_FollowTheGround(string areaId, string expected)
        {
            var cue = Footsteps.CueFor(Registry.Get<AudioCueData>(expected) != null ? Registry.Get<AreaData>(areaId) : null);
            Assert.AreEqual(expected, cue);
            Assert.IsNotEmpty(Registry.Get<AudioCueData>(cue).Clips, cue + " would be silent");
        }

        [Test]
        public void TheThreeFootstepCues_AllFire_AcrossStoneWoodAndMud()
        {
            var played = new List<string>();
            foreach (var areaId in new[] { "area.chapel-st-wendel", "area.lucky-strike", "area.silverdell-old-dell" })
            {
                var area = Registry.Get<AreaData>(areaId);
                var cadence = new FootstepCadence();
                for (var frame = 0; frame < 120; frame++) // two seconds of walking at 60 frames a second
                {
                    for (var step = cadence.Advance(1.5f, 1f, 1f / 60f); step > 0; step--)
                    {
                        played.Add(Footsteps.CueFor(area));
                    }
                }
            }

            CollectionAssert.AreEquivalent(new[] { AudioIds.FootstepStone, AudioIds.FootstepWood, AudioIds.FootstepDirt }, played.Distinct().ToList());
            Assert.AreEqual(12, played.Count, "3 m at a 0.75 m stride is four footfalls in each place");
        }

        [Test]
        public void EveryArea_HasAKnownSurface_AndTheDefaultsHold()
        {
            foreach (var area in Registry.OfType<AreaData>())
            {
                CollectionAssert.Contains((System.Collections.ICollection)AreaData.Surfaces, Footsteps.SurfaceOf(area), area.Id);
            }

            Assert.AreEqual(Footsteps.Dirt, Footsteps.SurfaceOf(null), "nowhere in particular: earth");
            Assert.AreEqual(Footsteps.Dirt, Footsteps.SurfaceOf(new AreaData { Outdoors = true }));
            Assert.AreEqual(Footsteps.Stone, Footsteps.SurfaceOf(new AreaData { Outdoors = false }));
            Assert.AreEqual(AudioIds.FootstepDirt, Footsteps.CueFor("no-such-ground"));
        }

        [Test]
        public void Steps_AreQuieterForSmallFolk_AndLouderInArmour()
        {
            var plain = Footsteps.GearScale(Crpg.Rules.Creatures.CreatureSize.Medium, null);
            Assert.AreEqual(1f, plain);
            Assert.Less(Footsteps.GearScale(Crpg.Rules.Creatures.CreatureSize.Small, null), plain, "a halfling treads lightly");
            Assert.Greater(Footsteps.GearScale(Crpg.Rules.Creatures.CreatureSize.Medium, Crpg.Rules.Statistics.ProficiencyKeys.HeavyArmor), Footsteps.GearScale(Crpg.Rules.Creatures.CreatureSize.Medium, Crpg.Rules.Statistics.ProficiencyKeys.MediumArmor));
            Assert.Greater(Footsteps.GearScale(Crpg.Rules.Creatures.CreatureSize.Medium, Crpg.Rules.Statistics.ProficiencyKeys.MediumArmor), plain);
            Assert.AreEqual(AudioIds.FootstepMud, Footsteps.CueFor(Footsteps.Mud));
            Assert.AreEqual(AudioIds.FootstepStraw, Footsteps.CueFor(Footsteps.Straw));
            Assert.AreEqual(AudioIds.FootstepMine, Footsteps.CueFor(Footsteps.Mine));
        }

        [Test]
        public void Cadence_StandingIsSilent_RunningStridesLonger_SmallFiguresStepMoreOften()
        {
            int Steps(float speed, float scale)
            {
                var cadence = new FootstepCadence();
                var count = 0;
                for (var frame = 0; frame < 600; frame++)
                {
                    count += cadence.Advance(speed, scale, 1f / 60f);
                }

                return count;
            }

            Assert.AreEqual(0, Steps(0f, 1f));
            Assert.AreEqual(0, Steps(0.1f, 1f), "an agent creeping onto its spot isn't walking");
            Assert.AreEqual(20, Steps(1.5f, 1f), 1, "15 m at 0.75 m");
            Assert.AreEqual(35, Steps(4f, 1f), 1, "40 m at 1.15 m");
            Assert.Greater(Steps(1.5f, 0.6f), Steps(1.5f, 1f));
            Assert.Greater(Footsteps.PartyVolume, Footsteps.TownsfolkVolume, "townsfolk are quieter than the party");
        }

        // ---- The party's events ----

        [Test]
        public void PartyEvents_PlayTheirCues()
        {
            var played = new List<string>();
            var sounds = new PartySounds(played.Add);
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.quickstart-cleric").Clone());
            sounds.Attach(party);
            try
            {
                party.Quests.Start("quest.unwritten-door");
                CollectionAssert.Contains(played, AudioIds.QuestUpdated);

                played.Clear();
                var member = party.Members[0];
                member.HeroPoints.SpendOne();
                Assert.IsEmpty(played, "spending a hero point is not earning one");
                member.HeroPoints.Gain(1);
                CollectionAssert.AreEqual(new[] { AudioIds.HeroPoint }, played);

                played.Clear();
                member.AddExperience(1200);
                member.LevelUp(LevelingTests.AutoFill(member.PlanLevelUp()));
                CollectionAssert.Contains(played, AudioIds.LevelUp);

                played.Clear();
                party.Library.Read("book.saints-primer");
                CollectionAssert.AreEqual(new[] { AudioIds.LibraryAdd }, played);
                party.Library.Read("book.saints-primer");
                Assert.AreEqual(1, played.Count, "a second reading adds nothing");

                played.Clear();
                HintEvents.Raise(HintData.TrapFound);
                HintEvents.Raise(HintData.LockedDoor);
                CollectionAssert.AreEqual(new[] { AudioIds.TrapFound }, played);

                played.Clear();
                // Half an hour short of the next six in the morning, wherever the clock stands now.
                var sinceDawn = (party.Clock.Minutes - (PartySounds.DawnHour * 60)) % PartyClock.MinutesPerDay;
                var toDawn = PartyClock.MinutesPerDay - ((sinceDawn + PartyClock.MinutesPerDay) % PartyClock.MinutesPerDay);
                party.Clock.Advance((int)toDawn - 30);
                CollectionAssert.DoesNotContain(played, AudioIds.Morning);
                party.Clock.Advance(60);
                CollectionAssert.Contains(played, AudioIds.Morning);
            }
            finally
            {
                sounds.Detach();
            }

            played.Clear();
            HintEvents.Raise(HintData.TrapFound);
            party.Quests.Note("quest.unwritten-door", "Nobody is listening.");
            Assert.IsEmpty(played, "detached: silent");
        }

        [Test]
        public void Dawn_IsCrossedOnce_EachMorning()
        {
            const long day = PartyClock.MinutesPerDay;
            Assert.IsTrue(PartySounds.CrossedDawn((5 * 60) + 59, 6 * 60));
            Assert.IsFalse(PartySounds.CrossedDawn(6 * 60, (6 * 60) + 1), "already morning");
            Assert.IsFalse(PartySounds.CrossedDawn(7 * 60, 23 * 60));
            Assert.IsTrue(PartySounds.CrossedDawn((3 * day) + (22 * 60), (4 * day) + (6 * 60)), "a night's rest");
            Assert.IsFalse(PartySounds.CrossedDawn(100, 100));
            Assert.IsFalse(PartySounds.CrossedDawn(500, 100), "a loaded save winds the clock back");
        }

        // ---- The voice test ----

        private static readonly (string speaker, string text)[] VoicedLinesInTheTest =
        {
            (null, "The track to the Deepdelve climbs out of the valley in the last of the light."),
            ("Wren", "Forty-one names. He doesn't know one of them. I know all of them. That's what I'll keep."),
            ("Tobs", "A wall that sang, now you mention it. I thought it was the beer."),
            ("Vance", "I'm a scholar, Ashby. Touching things is the entire job."),
            ("Inquisitor Rook", "I've seen a great many burns. None of them were cold."),
        };

        [Test]
        public void VoicedLines_PlayOnlyWhenTheOptionIsOn()
        {
            var lines = VoiceLines.From(Registry);
            Assert.AreEqual(5, lines.Count, "the voice test is five lines and no more");
            foreach (var (speaker, text) in VoicedLinesInTheTest)
            {
                // The line ID is one Yarn made up (these lines have no #line: tag): the words find the cue.
                var cue = lines.Find(true, "line:Some_Node-7-abc123", speaker, text);
                Assert.IsNotNull(cue, text);
                Assert.AreEqual(AudioCueData.Voice, cue.Kind);
                Assert.AreEqual(1, cue.Clips.Count);
                Assert.IsNull(lines.Find(false, "line:Some_Node-7-abc123", speaker, text), "option off: " + text);
            }

            Assert.IsNull(lines.Find(true, "line:x", "Wren", "Forty-one names. I took that rubbing from the marker stone when I was nineteen."), "a line with no cue stays unvoiced");
            Assert.IsNull(lines.Find(true, "line:x", "Tobs", VoicedLinesInTheTest[3].text), "the right words from the wrong mouth");
            Assert.IsNull(lines.Find(true, null, null, null));
        }

        [Test]
        public void VoicedLines_CanBeKeyedByALineTag_AndRewrittenWordsStaySilent()
        {
            var cue = new AudioCueData { Id = "audio.voice.test", Kind = AudioCueData.Voice, YarnLine = "line:m2_rook_burns", Speaker = "Inquisitor Rook", Text = "None of them were cold." };
            cue.Clips.Add("x.ogg");
            var lines = new VoiceLines(new[] { cue });
            Assert.AreSame(cue, lines.Find(true, "line:m2_rook_burns", "Inquisitor Rook", "None of them were cold."));
            Assert.AreSame(cue, lines.Find(true, "m2_rook_burns", "Inquisitor Rook", "None of them were  cold"), "spacing and punctuation don't matter");
            Assert.IsNull(lines.Find(true, "line:m2_rook_burns", "Inquisitor Rook", "None of them were warm."), "the recording no longer matches the words");
            Assert.IsNull(lines.Find(false, "line:m2_rook_burns", "Inquisitor Rook", "None of them were cold."));
        }

        [Test]
        public void VoicedLines_EachMatchesExactlyOneLineInTheYarn_AndNamesNobodyItMustNot()
        {
            var dialogue = Path.Combine(OurAssets, "Dialogue");
            var yarn = Directory.GetFiles(dialogue, "*.yarn", SearchOption.AllDirectories).SelectMany(File.ReadAllLines).Select(line => line.Trim()).ToList();
            foreach (var cue in Cues.Where(c => c.Kind == AudioCueData.Voice))
            {
                var written = string.IsNullOrEmpty(cue.Speaker) ? cue.Text : cue.Speaker + ": " + cue.Text;
                Assert.AreEqual(1, yarn.Count(line => line == written), cue.Id + " should be one line of the Yarn, word for word: " + written);
                Assert.IsFalse(VoiceLines.BreaksNamingRule(cue.Text), cue.Id + " holds the player's name");
                StringAssert.DoesNotContain("{", cue.Text, cue.Id + ": a voiced line can't have anything filled in at run time");
            }

            // A cue that would say the player's name is never loaded, whatever the data says.
            var named = new AudioCueData { Id = "audio.voice.bad", Kind = AudioCueData.Voice, Speaker = "Wren", Text = "Well met, {$player_name}." };
            Assert.AreEqual(0, new VoiceLines(new[] { named }).Count);
        }

        [Test]
        public void TheVoiceOption_IsOffByDefault_AndIsSaved()
        {
            Assert.IsFalse(new PlayerOptions().Audio.VoicedLines);
            Assert.IsFalse(PlayerOptions.Parse("{\"audio\":{\"master\":0.5}}").Audio.VoicedLines, "an options file from before BB-3");

            var options = new PlayerOptions();
            options.Audio.VoicedLines = true;
            Assert.IsTrue(PlayerOptions.Parse(options.ToJson()).Audio.VoicedLines);
            options.Audio.VoicedLines = false;
            Assert.IsFalse(PlayerOptions.Parse(options.ToJson()).Audio.VoicedLines);
        }
    }
}
