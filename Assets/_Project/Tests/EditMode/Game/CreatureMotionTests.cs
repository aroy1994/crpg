using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Animation;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// BB-4: creatures without a humanoid rig are moved by code. How each one moves is worked out from its data, and
    /// the curves are plain maths, so both are checked here without Unity. (Nothing here depends on character level,
    /// so there are no level 1 and level 20 cases; size, from tiny to large, is the thing that scales.)
    /// </summary>
    public class CreatureMotionTests
    {
        private static CreatureData Creature(string id) => TestContent.Loaded.Registry.Get<CreatureData>(id);

        private static CreatureMotionProfile ProfileOf(CreatureData c) =>
            CreatureMotionPlanner.For(c.Traits, c.Size, c.OtherSpeeds.ContainsKey(CreatureMotionPlanner.FlySpeed), c.Motion);

        [TestCase("creature.giant-rat", CreatureGait.Scuttle, DeathStyle.Collapse)]
        [TestCase("creature.touched-rat", CreatureGait.Scuttle, DeathStyle.Collapse)]
        [TestCase("creature.giant-centipede", CreatureGait.Scuttle, DeathStyle.Collapse)]
        [TestCase("creature.hunting-spider", CreatureGait.Scuttle, DeathStyle.Collapse)]
        [TestCase("creature.touched-sluggard", CreatureGait.Scuttle, DeathStyle.Collapse)]
        [TestCase("creature.touched-horror", CreatureGait.Scuttle, DeathStyle.Collapse)]
        [TestCase("creature.giant-bat", CreatureGait.Flutter, DeathStyle.Collapse)]
        [TestCase("creature.touched-hollowling", CreatureGait.Flutter, DeathStyle.Collapse)]
        [TestCase("creature.vigil-warden", CreatureGait.Drift, DeathStyle.Fade)]
        [TestCase("creature.ward-wraith", CreatureGait.Drift, DeathStyle.Fade)]
        [TestCase("creature.vigil-phantom-knight", CreatureGait.Drift, DeathStyle.Fade)]
        [TestCase("creature.vigil-armor", CreatureGait.Rigid, DeathStyle.FallApart)]
        [TestCase("creature.vigil-stone-guardian", CreatureGait.Rigid, DeathStyle.FallApart)]
        [TestCase("creature.sump-ooze", CreatureGait.Ooze, DeathStyle.Melt)]
        [TestCase("creature.touched-wretch", CreatureGait.Lurch, DeathStyle.Slump)] // an upright coat on props: its data says so
        [TestCase("creature.hollow-banner-cutthroat", CreatureGait.Lurch, DeathStyle.Slump)]
        public void ACreaturesData_DecidesHowItMoves(string id, CreatureGait gait, DeathStyle death)
        {
            var profile = ProfileOf(Creature(id));
            Assert.AreEqual(gait, profile.Gait);
            Assert.AreEqual(death, profile.Death);
        }

        [Test]
        public void EveryCreatureInAnEncounter_MovesWhenItActs_AndShowsHitAndDeath()
        {
            var registry = TestContent.Loaded.Registry;
            var ids = registry.OfType<EncounterData>().SelectMany(e => e.Creatures.Select(c => c.CreatureId)).Distinct().ToList();
            Assert.Greater(ids.Count, 10, "the story's encounters are loaded");
            foreach (var id in ids)
            {
                var profile = ProfileOf(registry.Get<CreatureData>(id));
                var lunge = CreatureMotionMath.Lunge(profile, 0.35f);
                Assert.Greater(lunge.Forward, 0.1f, id + " goes at its target when it strikes");
                Assert.IsTrue(Moved(CreatureMotionMath.Flinch(profile, 0.2f)), id + " shows a hit");
                Assert.IsTrue(profile.Death == DeathStyle.Slump || Moved(CreatureMotionMath.Death(profile, 1f)), id + " shows its death");
                Assert.IsTrue(Moved(CreatureMotionMath.Cast(profile, 0.5f)), id + " rears to cast or spit");
            }
        }

        [Test]
        public void TheTouched_HoldStill_ThenStrikeTooFast()
        {
            var rat = ProfileOf(Creature("creature.giant-rat"));
            var touched = ProfileOf(Creature("creature.touched-rat"));
            Assert.IsFalse(rat.Still);
            Assert.IsTrue(touched.Still);
            Assert.Less(touched.IdleBob, rat.IdleBob * 0.5f, "it barely breathes");
            Assert.Less(touched.LungeSeconds, rat.LungeSeconds, "and strikes quicker than a rat should");
            Assert.Greater(touched.TwitchEvery, 0f);
            Assert.AreEqual(0f, rat.TwitchEvery);
        }

        [Test]
        public void MotionScalesWithSize()
        {
            var traits = new[] { "trait.animal" };
            var tiny = CreatureMotionPlanner.For(traits, "tiny", false);
            var medium = CreatureMotionPlanner.For(traits, "medium", false);
            var large = CreatureMotionPlanner.For(traits, "large", false);
            Assert.Less(tiny.Lunge, medium.Lunge);
            Assert.Less(medium.Lunge, large.Lunge);
            Assert.Greater(tiny.StepsPerMeter, large.StepsPerMeter, "short legs take more steps");
            Assert.AreEqual(1f, CreatureMotionPlanner.SizeScale(null), "an unknown size is treated as medium");
        }

        [Test]
        public void TheGaitComesFromTraits_UnlessTheStatBlockNamesOne()
        {
            Assert.AreEqual(CreatureGait.Lurch, CreatureMotionPlanner.GaitFor(null, false), "a party member (no stat block) is an upright thing");
            Assert.AreEqual(CreatureGait.Lurch, CreatureMotionPlanner.GaitFor(new[] { "trait.human", "trait.humanoid" }, false));
            Assert.AreEqual(CreatureGait.Flutter, CreatureMotionPlanner.GaitFor(new[] { "trait.animal" }, true));
            Assert.AreEqual(CreatureGait.Drift, CreatureMotionPlanner.GaitFor(new[] { "trait.animal", "trait.incorporeal" }, true), "a ghost of anything drifts");
            Assert.AreEqual(CreatureGait.Ooze, CreatureMotionPlanner.GaitFor(new[] { "trait.animal" }, false, "ooze"));
            Assert.AreEqual(CreatureGait.Scuttle, CreatureMotionPlanner.GaitFor(new[] { "trait.animal" }, false, "not-a-gait"), "a wrong name falls back to the traits");
        }

        [Test]
        public void TheDataSchemasMotionNames_AreTheGaits()
        {
            var gaits = Enum.GetNames(typeof(CreatureGait)).Select(n => n.ToLowerInvariant()).OrderBy(n => n).ToList();
            CollectionAssert.AreEqual(gaits, CreatureData.MotionKinds.OrderBy(n => n).ToList());
            foreach (var creature in TestContent.Loaded.Registry.OfType<CreatureData>().Where(c => c.Motion != null))
            {
                CollectionAssert.Contains(CreatureData.MotionKinds.ToList(), creature.Motion, creature.Id);
            }
        }

        [Test]
        public void AStrike_GoesOutAndComesBack()
        {
            Assert.AreEqual(0f, CreatureMotionMath.OutAndBack(0f), 1e-4f);
            Assert.AreEqual(1f, CreatureMotionMath.OutAndBack(0.35f), 1e-4f);
            Assert.AreEqual(0f, CreatureMotionMath.OutAndBack(1f), 1e-4f);
            Assert.AreEqual(0f, CreatureMotionMath.OutAndBack(7f), 1e-4f, "past the end it's over");
            var profile = CreatureMotionPlanner.ForGait(CreatureGait.Scuttle);
            Assert.AreEqual(profile.Lunge, CreatureMotionMath.Lunge(profile, 0.35f).Forward, 1e-4f, "the far end of the lunge is its full reach");
            Assert.Greater(CreatureMotionMath.Lunge(profile, 0.5f).Up, 0f, "a rat hops at the throat");
            Assert.Less(CreatureMotionMath.Lunge(CreatureMotionPlanner.ForGait(CreatureGait.Flutter), 0.5f).Up, 0f, "a bat swoops");
            Assert.IsFalse(Moved(CreatureMotionMath.Lunge(profile, 1f)), "and it ends where it began");
            Assert.IsFalse(Moved(CreatureMotionMath.Flinch(profile, 1f)));
            Assert.IsFalse(Moved(CreatureMotionMath.Cast(profile, 1f)));
        }

        [Test]
        public void AHit_ThrowsItBack_AndAGhostFlickers()
        {
            var rat = CreatureMotionPlanner.ForGait(CreatureGait.Scuttle);
            Assert.Less(CreatureMotionMath.Flinch(rat, 0.2f).Pitch, -3f, "its head goes back");
            Assert.AreEqual(1f, CreatureMotionMath.Flinch(rat, 0.2f).Alpha, 1e-4f, "a solid thing stays solid");
            var ghost = CreatureMotionPlanner.ForGait(CreatureGait.Drift);
            Assert.Less(CreatureMotionMath.Flinch(ghost, 0.2f).Alpha, 0.8f, "a ghost thins for a moment");
            var ooze = CreatureMotionPlanner.ForGait(CreatureGait.Ooze);
            Assert.Less(CreatureMotionMath.Flinch(ooze, 0.2f).ScaleY, 0.95f, "a slime squashes");
            var frame = CreatureMotionPlanner.ForGait(CreatureGait.Rigid);
            Assert.AreNotEqual(0f, CreatureMotionMath.Flinch(frame, 0.13f).Yaw, "a construct shudders");
        }

        [TestCase(CreatureGait.Scuttle)]
        [TestCase(CreatureGait.Flutter)]
        [TestCase(CreatureGait.Drift)]
        [TestCase(CreatureGait.Rigid)]
        [TestCase(CreatureGait.Ooze)]
        public void Death_OnlyGoesOneWay_AndStays(CreatureGait gait)
        {
            var profile = CreatureMotionPlanner.ForGait(gait);
            Assert.IsFalse(Moved(CreatureMotionMath.Death(profile, 0f)), "it starts from standing");
            var last = 1f;
            for (var t = 0f; t <= 1.001f; t += 0.1f)
            {
                var pose = CreatureMotionMath.Death(profile, t);
                var left = profile.Death == DeathStyle.Fade ? pose.Alpha : pose.ScaleY;
                Assert.LessOrEqual(left, last + 1e-4f, $"{gait} at {t}");
                last = left;
            }

            var end = CreatureMotionMath.Death(profile, 1f);
            var later = CreatureMotionMath.Death(profile, 5f);
            Assert.AreEqual(end.ScaleY, later.ScaleY, 1e-4f, "a body stays as it fell");
            Assert.AreEqual(end.Alpha, later.Alpha, 1e-4f);
            if (profile.Death == DeathStyle.Fade)
            {
                Assert.AreEqual(0f, end.Alpha, 1e-4f, "a ghost is gone");
            }
            else
            {
                Assert.Less(end.ScaleY, 0.4f, "it ends low to the ground");
                Assert.AreEqual(1f, end.Alpha, 1e-4f);
            }
        }

        [Test]
        public void ASlump_IsLeftToTheBody()
        {
            Assert.IsFalse(Moved(CreatureMotionMath.Death(CreatureMotionPlanner.ForGait(CreatureGait.Lurch), 1f)), "the combatant tips itself over");
        }

        [Test]
        public void Idle_StaysSmall_AndAFlierHangsInTheAir()
        {
            foreach (CreatureGait gait in Enum.GetValues(typeof(CreatureGait)))
            {
                var profile = CreatureMotionPlanner.ForGait(gait);
                for (var time = 0f; time < 12f; time += 0.07f)
                {
                    var pose = CreatureMotionMath.Idle(profile, time, 1.3f);
                    Assert.LessOrEqual(Math.Abs(pose.Up - profile.Hover), profile.IdleBob + 1e-4f, gait.ToString());
                    Assert.LessOrEqual(Math.Abs(pose.Roll), profile.IdleSway + 1e-4f, gait.ToString());
                    Assert.AreEqual(0f, pose.Forward, gait + " doesn't creep while it waits");
                    Assert.AreEqual(1f, pose.Alpha);
                }
            }

            Assert.Greater(CreatureMotionPlanner.ForGait(CreatureGait.Flutter).Hover, 0.3f);
            Assert.AreEqual(0f, CreatureMotionPlanner.ForGait(CreatureGait.Scuttle).Hover);
        }

        [Test]
        public void ATwitch_IsShort_AndRare()
        {
            var still = 0;
            const int samples = 900;
            for (var i = 0; i < samples; i++)
            {
                if (CreatureMotionMath.Twitch(i * 0.01f, 4.5f) == 0f)
                {
                    still++;
                }
            }

            Assert.Greater(still, samples * 0.9, "mostly it doesn't move at all");
            Assert.Less(still, samples, "but it does twitch");
            Assert.AreEqual(0f, CreatureMotionMath.Twitch(1f, 0f), "no twitching unless asked");
        }

        [Test]
        public void Steps_FollowTheGround_NotTheClock()
        {
            var profile = CreatureMotionPlanner.ForGait(CreatureGait.Scuttle);
            var stride = 1f / profile.StepsPerMeter;
            Assert.AreEqual(0f, CreatureMotionMath.Move(profile, stride, 1f).Up, 1e-3f, "a whole step later the body is level again");
            Assert.AreEqual(profile.MoveBob, CreatureMotionMath.Move(profile, stride * 0.25f, 1f).Up, 1e-3f, "and highest mid-step");
            Assert.IsFalse(Moved(CreatureMotionMath.Move(profile, stride * 0.25f, 0f)), "standing still, there's no step");
            var half = CreatureMotionMath.Move(profile, stride * 0.25f, 0.5f);
            Assert.AreEqual(profile.MoveBob * 0.5f, half.Up, 1e-3f, "it eases in and out of a run");
        }

        [Test]
        public void PosesAddUp()
        {
            var a = new MotionPose { Forward = 1f, Pitch = 10f, ScaleY = 0.5f, ScaleXZ = 1f, Alpha = 0.5f };
            var b = new MotionPose { Forward = 2f, Pitch = -4f, ScaleY = 0.5f, ScaleXZ = 2f, Alpha = 0.5f };
            var sum = a.Plus(b);
            Assert.AreEqual(3f, sum.Forward);
            Assert.AreEqual(6f, sum.Pitch);
            Assert.AreEqual(0.25f, sum.ScaleY);
            Assert.AreEqual(2f, sum.ScaleXZ);
            Assert.AreEqual(0.25f, sum.Alpha);
            Assert.IsFalse(Moved(a.Times(0f)), "none of a motion is standing still");
            Assert.AreEqual(0.75f, a.Times(0.5f).ScaleY, 1e-5f);
        }

        private static bool Moved(MotionPose pose)
        {
            var rest = MotionPose.Rest;
            return Math.Abs(pose.Forward) > 1e-3f || Math.Abs(pose.Up) > 1e-3f || Math.Abs(pose.Side) > 1e-3f
                || Math.Abs(pose.Pitch) > 1e-2f || Math.Abs(pose.Yaw) > 1e-2f || Math.Abs(pose.Roll) > 1e-2f
                || Math.Abs(pose.ScaleY - rest.ScaleY) > 1e-3f || Math.Abs(pose.ScaleXZ - rest.ScaleXZ) > 1e-3f || Math.Abs(pose.Alpha - rest.Alpha) > 1e-3f;
        }
    }
}
