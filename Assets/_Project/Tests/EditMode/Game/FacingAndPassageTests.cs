using System;
using System.IO;
using System.Linq;
using Crpg.Game.Dialogue;
using Crpg.Game.Movement;
using Crpg.Game.Travel;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// PT-2 (owner playtest 0.1.10-s4): item 7, people turn smoothly to face whoever speaks; item 8, scene changes walk
    /// in through the way used; item 9, the opening's story agrees with itself (the runner goes in before the blast).
    /// </summary>
    public class FacingAndPassageTests
    {
        private const float Frame = 1f / 60f;

        // ---- Item 7: facing ----

        [Test]
        public void YawToward_MeasuresLikeUnity()
        {
            var origin = new GroundPoint(0f, 0f);
            Assert.AreEqual(0f, Facing.YawToward(origin, new GroundPoint(0f, 5f)).Value, 0.01f, "+Z is 0");
            Assert.AreEqual(90f, Facing.YawToward(origin, new GroundPoint(5f, 0f)).Value, 0.01f, "+X is 90");
            Assert.AreEqual(180f, Facing.YawToward(origin, new GroundPoint(0f, -5f)).Value, 0.01f);
            Assert.AreEqual(270f, Facing.YawToward(origin, new GroundPoint(-5f, 0f)).Value, 0.01f);
            Assert.IsNull(Facing.YawToward(origin, origin), "no direction to oneself");
        }

        [Test]
        public void Delta_TakesTheShortWayRound()
        {
            Assert.AreEqual(20f, Facing.Delta(350f, 10f), 0.01f);
            Assert.AreEqual(-20f, Facing.Delta(10f, 350f), 0.01f);
            Assert.AreEqual(180f, Math.Abs(Facing.Delta(0f, 180f)), 0.01f);
        }

        [TestCase(0f, 180f)]
        [TestCase(10f, 350f)]
        [TestCase(90f, 300f)]
        [TestCase(45f, 46f)]
        public void ATurn_IsSmooth_NeverASnap_AndSettles(float from, float to)
        {
            var yaws = Facing.Simulate(from, to, Frame);
            for (var i = 1; i < yaws.Count; i++)
            {
                Assert.LessOrEqual(Math.Abs(Facing.Delta(yaws[i - 1], yaws[i])), (Facing.MaxTurnSpeed * Frame) + 0.001f, $"frame {i}: no more than the fastest turn");
            }

            Assert.AreEqual(0f, Facing.Delta(yaws.Last(), to), 0.05f, "ends on the target");
            Assert.Less(yaws.Count * Frame, 1.2f, "even a half-turn is done in about a second");
            Assert.Greater(yaws.Count, Math.Abs(Facing.Delta(from, to)) > 10f ? 6 : 1, "it takes several frames: a turn, not a snap");
        }

        [Test]
        public void ATurn_NeverOvershoots()
        {
            var yaw = 0f;
            for (var i = 0; i < 200; i++)
            {
                var next = Facing.Step(yaw, 120f, Frame);
                Assert.LessOrEqual(Math.Abs(Facing.Delta(next, 120f)), Math.Abs(Facing.Delta(yaw, 120f)) + 0.001f);
                yaw = next;
            }

            Assert.AreEqual(120f, yaw, 0.01f);
        }

        [Test]
        public void WhoFacesWhom_TheSpeakerFacesTheHero_AndEveryoneElseFacesTheSpeaker()
        {
            // 0 the hero, 1 the one the hero talks with, 2 a companion, 3 a second person who joins in.
            var whenNpcSpeaks = Facing.WhoFacesWhom(4, 3, 0, 1);
            CollectionAssert.AreEqual(new[] { 3, 3, 3, 0 }, whenNpcSpeaks);

            var whenHeroSpeaks = Facing.WhoFacesWhom(4, 0, 0, 1);
            CollectionAssert.AreEqual(new[] { 1, 0, 0, 0 }, whenHeroSpeaks, "the hero answers the partner; the rest look at the hero");

            var narration = Facing.WhoFacesWhom(4, -1, 0, 1);
            CollectionAssert.AreEqual(new[] { 1, 0, -1, -1 }, narration, "narration: the pair keep facing each other");
        }

        /// <summary>The owner's test (PT-2): every speaking NPC ends up within about 20 degrees of facing the hero.</summary>
        [Test]
        public void EverySpeakingNpc_EndsUpFacingTheHero()
        {
            var random = new Random(7);
            var hero = new GroundPoint(0f, 0f);
            for (var trial = 0; trial < 50; trial++)
            {
                // People stood about anywhere near the hero, turned any which way.
                var count = 2 + random.Next(4);
                var places = new GroundPoint[count];
                var yaws = new float[count];
                places[0] = hero;
                for (var i = 0; i < count; i++)
                {
                    if (i > 0)
                    {
                        places[i] = new GroundPoint((float)((random.NextDouble() * 12.0) - 6.0), (float)((random.NextDouble() * 12.0) - 6.0));
                    }

                    yaws[i] = (float)(random.NextDouble() * 360.0);
                }

                for (var speaker = 1; speaker < count; speaker++)
                {
                    var targets = Facing.WhoFacesWhom(count, speaker, 0, 1);
                    // A line lasts a second and a half at least.
                    for (var frame = 0; frame < 90; frame++)
                    {
                        for (var i = 0; i < count; i++)
                        {
                            var toward = targets[i] >= 0 ? Facing.YawToward(places[i], places[targets[i]]) : null;
                            if (toward != null)
                            {
                                yaws[i] = Facing.Step(yaws[i], toward.Value, Frame);
                            }
                        }
                    }

                    Assert.IsTrue(Facing.IsFacing(places[speaker], yaws[speaker], hero), $"trial {trial}: speaker {speaker} faces the hero");
                    Assert.IsTrue(Facing.IsFacing(hero, yaws[0], places[speaker]), $"trial {trial}: the hero faces speaker {speaker}");
                }
            }
        }

        [Test]
        public void SpeakerNames_MatchTheShortFormsLinesUse()
        {
            Assert.AreEqual(0, SpeakerNames.Match("Father Tobin", "Father Tobin"));
            Assert.AreEqual(1, SpeakerNames.Match("Foreman Coombs", "Foreman Jory Coombs"));
            Assert.AreEqual(2, SpeakerNames.Match("Dace", "Dace Hollin"));
            Assert.AreEqual(-1, SpeakerNames.Match("Hester Coombs", "Foreman Jory Coombs"));
            Assert.AreEqual(-1, SpeakerNames.Match(null, "Father Tobin"));
        }

        // ---- Item 8: scene changes ----

        [TestCase("Door to Old Dell", PassageKind.Door)]
        [TestCase("Chapel door", PassageKind.Door)]
        [TestCase("Ladder up", PassageKind.Ladder)]
        [TestCase("upper.from-shaft", PassageKind.Ladder)]
        [TestCase("Mine gate", PassageKind.Gate)]
        [TestCase("Road to Ravensmoor", PassageKind.Road)]
        [TestCase("", PassageKind.Road)]
        public void APassage_KnowsItsKind_FromItsName(string name, PassageKind kind)
        {
            Assert.AreEqual(kind, Passages.FromName(name));
        }

        [Test]
        public void ASpawnPointsOwnKind_WinsOverItsName()
        {
            Assert.AreEqual(PassageKind.Wake, Passages.Resolve(PassageKind.Wake, "chapel.door"));
            Assert.AreEqual(PassageKind.Door, Passages.Resolve(PassageKind.Auto, "silverdell.chapel", "Spawn chapel door"));
            Assert.IsFalse(Passages.WalksIn(PassageKind.Wake), "waking, nobody walks in");
            Assert.IsTrue(Passages.WalksIn(PassageKind.Door));
        }

        [Test]
        public void TheWalkIn_StartsAFewStepsBack_OutsideTheWayIn()
        {
            // Facing east (90): the walk starts two meters west and ends on the spot.
            var start = Passages.WalkInStart(new GroundPoint(10f, 4f), 90f);
            Assert.AreEqual(10f - Passages.WalkInMeters, start.X, 0.01f);
            Assert.AreEqual(4f, start.Z, 0.01f);
            Assert.Greater(Passages.WalkInMeters, 1f, "a few steps, not a shuffle");
            Assert.Less(Passages.WalkInMeters, 2.5f, "still close to the spawn (arrival tests allow 2.5 m)");
        }

        // ---- Item 9: the opening's story ----

        private static string Read(string path) => File.ReadAllText(Path.Combine("Assets/_Project", path));

        private static string Node(string yarn, string title)
        {
            var start = yarn.IndexOf("title: " + title + "\n", StringComparison.Ordinal);
            if (start < 0)
            {
                start = yarn.IndexOf("title: " + title + "\r\n", StringComparison.Ordinal);
            }

            Assert.GreaterOrEqual(start, 0, title + " exists");
            var end = yarn.IndexOf("===", start, StringComparison.Ordinal);
            return yarn.Substring(start, end - start);
        }

        [Test]
        public void TheOpening_GoesIntoTheMineBeforeTheBlast_AndNeverShowsAFallenEntrance()
        {
            var yarn = Read("Dialogue/Opening/Opening.yarn");
            var arrival = Node(yarn, "Opening_Arrival");
            StringAssert.DoesNotContain("flag.m1-blast", arrival, "nothing blows up at the mouth");
            StringAssert.DoesNotContain("<<sfx blast>>", arrival);
            StringAssert.Contains("npc_walk coombs", arrival, "Coombs leads the way in");
            StringAssert.DoesNotContain("gate-collapse", yarn, "the entrance is never shown fallen in");

            var face = Node(yarn, "Opening_Face");
            var blast = face.IndexOf("flag.m1-blast", StringComparison.Ordinal);
            var thrown = face.IndexOf("party_thrown", StringComparison.Ordinal);
            var marked = face.IndexOf("mark marking", StringComparison.Ordinal);
            var black = face.IndexOf("fade_out", StringComparison.Ordinal);
            var sealedBehind = face.IndexOf("show adit-collapse", StringComparison.Ordinal);
            var moved = face.IndexOf("move_party opening.gallery", StringComparison.Ordinal);
            Assert.IsTrue(blast >= 0 && blast < thrown && thrown < marked && marked < black && black < sealedBehind && sealedBehind < moved,
                "the blast, the throw toward the deep gallery, the Mark, then black; the adit comes down behind, then the runner is inside");

            var waking = Node(yarn, "Opening_DeepGallery");
            Assert.Less(waking.IndexOf("fade_in", StringComparison.Ordinal), waking.IndexOf("party_get_up", StringComparison.Ordinal), "wakes from black, then gets up");
            StringAssert.Contains("way-back", waking, "the way back is shown sealed");

            var quest = Read("Data/Quests/quest.unwritten-door.json");
            StringAssert.DoesNotContain("blew up as I arrived", quest);
            StringAssert.Contains("down the adit", quest);
            StringAssert.Contains("in the adit", Read("Dialogue/Opening/Chapel.yarn"), "Father Tobin says where Coombs was found");
        }

        [Test]
        public void TheChapelWaking_OpensOnBlack_ThenTheHeroGetsUp()
        {
            var waking = Node(Read("Dialogue/Opening/Chapel.yarn"), "Chapel_Waking");
            var fade = waking.IndexOf("<<fade_in", StringComparison.Ordinal);
            var up = waking.IndexOf("<<party_get_up", StringComparison.Ordinal);
            Assert.IsTrue(fade > 0 && up > fade, "the light comes, then the hero gets up");
        }
    }
}
