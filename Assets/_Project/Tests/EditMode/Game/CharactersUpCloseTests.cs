using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Animation;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// QB-7 "Characters up close": the plain maths behind the conversation camera (a three-quarter push-in that hands the
    /// view back exactly), looks shared between eyes, head and chest within a neck's limits, turning on the spot instead
    /// of spinning, feet on slopes and steps, clip speed kept to the ground for every size of body, and the Lucky Strike's
    /// evening crowd: a place of their own for everyone, never two on one spot, and never more than the cap.
    /// </summary>
    public class CharactersUpCloseTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static AnimationLifeData Animation => Registry.OfType<SettingsData>().Select(s => s.WorldLife?.Animation).First(a => a != null);

        // ---- Looking at someone ----

        [Test]
        public void Looks_NeverPassTheNecksLimits_AnywhereRound()
        {
            foreach (var limits in new[] { LookLimits.Talk, LookLimits.Glance })
            {
                for (var yaw = -180f; yaw <= 180f; yaw += 5f)
                {
                    for (var pitch = -80f; pitch <= 80f; pitch += 10f)
                    {
                        var look = HeadLook.Split(yaw, pitch, limits);
                        Assert.That(Math.Abs(look.ChestYaw), Is.LessThanOrEqualTo(limits.MaxChestYaw + 1e-4f), $"chest at {yaw}");
                        Assert.That(Math.Abs(look.HeadYaw), Is.LessThanOrEqualTo(limits.MaxHeadYaw + 1e-4f), $"head at {yaw}");
                        Assert.That(Math.Abs(look.EyeYaw), Is.LessThanOrEqualTo(limits.MaxEyeYaw + 1e-4f), $"eyes at {yaw}");
                        Assert.That(look.HeadPitch, Is.InRange(-limits.MaxHeadUp - 1e-4f, limits.MaxHeadDown + 1e-4f), $"head pitch at {pitch}");
                        Assert.That(Math.Abs(look.EyePitch), Is.LessThanOrEqualTo(limits.MaxEyePitch + 1e-4f), $"eye pitch at {pitch}");
                    }
                }
            }
        }

        [Test]
        public void ALook_WithinReach_LandsOnTheTarget_AndTheEyesLeadASmallOne()
        {
            var limits = LookLimits.Talk;
            foreach (var yaw in new[] { -100f, -60f, -20f, 15f, 45f, 90f, 115f })
            {
                Assert.That(HeadLook.Split(yaw, 0f, limits).TotalYaw, Is.EqualTo(yaw).Within(0.01f), $"{yaw} is within reach");
            }

            var glance = HeadLook.Split(6f, 0f, limits);
            Assert.That(glance.HeadYaw, Is.Zero, "a small glance is the eyes alone");
            Assert.That(glance.EyeYaw, Is.EqualTo(6f).Within(0.01f));
            Assert.That(HeadLook.Split(40f, 0f, limits).EyeYaw, Is.GreaterThan(0f), "the eyes take part in every turn");
            Assert.That(HeadLook.Split(-40f, 0f, limits).ChestYaw, Is.LessThan(0f), "the shoulders follow a talk look, the same way");
        }

        [Test]
        public void SomeoneBehind_IsNotCranedRoundTo_InAGlance_ButATalkTurnsAsFarAsItGoes()
        {
            Assert.That(HeadLook.Split(170f, 0f, LookLimits.Glance).IsNone, Is.True);
            var talk = HeadLook.Split(170f, 0f, LookLimits.Talk);
            Assert.That(talk.TotalYaw, Is.EqualTo(HeadLook.Reach(LookLimits.Talk)).Within(0.01f), "turned as far as chest, head and eyes go");
            Assert.That(HeadLook.Split(30f, 0f, LookLimits.Glance).ChestYaw, Is.Zero, "a glance keeps the shoulders still");
            Assert.That(HeadLook.Split(0f, 20f, LookLimits.Talk).HeadPitch, Is.GreaterThan(0f), "looks down to a child or someone seated");
        }

        // ---- The conversation camera ----

        [Test]
        public void TheShot_AtBlendZero_IsExactlyThePlayersView()
        {
            var player = new CameraShot(45f, 50f, 20f, 0f);
            var talk = DialogueFraming.Shot(45f, 50f, 20f, 200f);
            var back = DialogueFraming.Blend(player, talk, 0f);
            Assert.AreEqual(player.Yaw, back.Yaw);
            Assert.AreEqual(player.Pitch, back.Pitch);
            Assert.AreEqual(player.Distance, back.Distance);
            Assert.AreEqual(player.LookHeight, back.LookHeight);
            var full = DialogueFraming.Blend(player, talk, 1f);
            Assert.That(full.Yaw, Is.EqualTo(talk.Yaw).Within(1e-3f));
            Assert.That(full.Distance, Is.EqualTo(talk.Distance).Within(1e-3f));
        }

        [Test]
        public void TheShot_PushesIn_ButNeverOutPastThePlayer_NorTooClose()
        {
            var settings = DialogueFramingSettings.Default;
            foreach (var zoom in new[] { 4f, 6f, 9f, 20f, 40f, 70f })
            {
                var shot = DialogueFraming.Shot(45f, 50f, zoom, 180f, settings);
                Assert.That(shot.Distance, Is.LessThanOrEqualTo(zoom + 1e-4f), $"never further out than {zoom}");
                Assert.That(shot.Distance, Is.GreaterThanOrEqualTo(Math.Min(zoom, settings.MinDistance) - 1e-4f), $"never closer than the floor at {zoom}");
                Assert.That(shot.Pitch, Is.EqualTo(50f - settings.PitchDrop).Within(1e-4f), "tips up a little to see faces");
                Assert.That(shot.LookHeight, Is.GreaterThan(1f), "looks at faces, not feet");
            }

            Assert.That(DialogueFraming.Shot(45f, 50f, 20f, 180f, settings).Distance, Is.LessThan(20f), "a slight push-in at the usual zoom");
        }

        [Test]
        public void TheSwing_FindsAThreeQuarterView_WithinItsLimit()
        {
            var settings = DialogueFramingSettings.Default;
            for (var facing = 0f; facing < 360f; facing += 7.5f)
            {
                var swing = DialogueFraming.Swing(45f, facing, settings);
                Assert.That(Math.Abs(swing), Is.LessThanOrEqualTo(settings.MaxSwing + 1e-4f), $"facing {facing}");
            }

            // The camera looks along 45: a speaker facing back toward it (225) is seen face on, so it swings to three-quarter.
            var faceOn = DialogueFraming.Swing(45f, 225f, settings);
            Assert.That(Math.Abs(faceOn), Is.EqualTo(Math.Min(settings.ThreeQuarter, settings.MaxSwing)).Within(1e-3f));
            // Already three-quarter (225 - 35 = 190 back along 10... the camera at 45 sees a speaker facing 260 at 35): no swing.
            Assert.That(DialogueFraming.Swing(45f, 260f, settings), Is.EqualTo(0f).Within(1e-3f));
            Assert.That(DialogueFraming.Swing(45f, null, settings), Is.Zero, "nobody seen speaking: no swing");
        }

        // ---- Turning on the spot ----

        [Test]
        public void APathBehind_IsTurnedToOnTheSpot_ThenWalked_NeverSpunInAFrame()
        {
            var settings = TurnSettings.Townsfolk;
            var facing = 0f;
            var frames = 0;
            var turnedOnSpot = false;
            while (Math.Abs(DialogueFraming.Delta(facing, 180f)) > 1f && frames < 600)
            {
                var step = TurnPlanner.Step(facing, 180f, 1f / 60f, settings);
                Assert.That(Math.Abs(DialogueFraming.Delta(facing, step.Yaw)), Is.LessThanOrEqualTo((Math.Max(settings.InPlaceRate, settings.WalkingRate) / 60f) + 1e-3f), "no spin in one frame");
                if (step.InPlace)
                {
                    turnedOnSpot = true;
                    Assert.That(step.SpeedScale, Is.Zero, "stands while turning on the spot");
                }

                facing = step.Yaw;
                frames++;
            }

            Assert.That(turnedOnSpot, Is.True);
            Assert.That(frames / 60f, Is.EqualTo(TurnPlanner.SecondsToTurn(180f, settings)).Within(0.1f));
            Assert.That(TurnPlanner.Step(90f, 92f, 1f / 60f, settings).SpeedScale, Is.GreaterThan(0.95f), "lined up: full pace");
            Assert.That(TurnPlanner.SecondsToTurn(180f, TurnSettings.Party), Is.LessThan(0.4f), "the party answers a click quickly");
        }

        // ---- Feet on the ground, and clip speed ----

        [Test]
        public void Feet_StandOnSlopesAndSteps_WithinLimits()
        {
            var settings = FootSettings.Default;
            var flat = FootPlacement.Solve(0f, 0f, 0f, settings);
            Assert.AreEqual(0f, flat.Hips);
            Assert.AreEqual(0f, flat.Left);
            Assert.AreEqual(0f, flat.Right);

            var step = FootPlacement.Solve(0f, 0.18f, 0f, settings);
            Assert.That(step.Hips, Is.Zero, "a foot up a step: the hips stay");
            Assert.That(step.Left, Is.EqualTo(0.18f).Within(1e-4f));

            var slope = FootPlacement.Solve(0f, 0.1f, -0.15f, settings);
            Assert.That(slope.Hips, Is.EqualTo(-0.15f).Within(1e-4f), "the hips sink for the lower foot");
            Assert.That(slope.Right + slope.Hips, Is.EqualTo(-0.15f).Within(1e-4f), "the lower foot reaches its ground");
            Assert.That(slope.Left + slope.Hips, Is.EqualTo(0.1f).Within(1e-4f), "the higher foot stands on its ground");

            var ledge = FootPlacement.Solve(0f, -2f, 0f, settings);
            Assert.That(ledge.Left, Is.Zero, "a drop out of reach is not the floor");
            var bench = FootPlacement.Solve(0f, 0.45f, 0f, settings);
            Assert.That(bench.Left, Is.Zero, "a bench beside the foot is not a step");

            var deep = FootPlacement.Solve(0f, -0.3f, -0.6f, settings);
            Assert.That(deep.Hips, Is.GreaterThanOrEqualTo(-settings.MaxDrop - 1e-4f));
            var sunk = FootPlacement.Solve(0f, 0.25f, 0.25f, settings);
            Assert.That(sunk.Hips, Is.EqualTo(settings.MaxLift).Within(1e-4f), "a body stood sunk in the ground is lifted only a little");
        }

        [Test]
        public void ClipSpeed_MatchesTheGround_ForEverySizeOfBody_AndATurnOnTheSpotSteps()
        {
            var profile = LocomotionProfile.Default;
            // A halfling (about 0.9 m: 0.5) to a tall human (1.1), at town paces.
            foreach (var scale in new[] { 0.5f, 0.75f, 1f, 1.1f })
            {
                foreach (var speed in new[] { 1.0f, 1.3f, 1.6f, 2.0f })
                {
                    var plan = LocomotionPlanner.Plan(speed * scale, scale, Gait.Walk, profile);
                    Assert.That(LocomotionPlanner.SlideSpeed(speed * scale, scale, plan, profile), Is.LessThan(0.01f), $"scale {scale} at {speed}");
                }
            }

            var turning = LocomotionPlanner.Plan(TurnSettings.Townsfolk.StepSpeed, 1f, Gait.Idle, profile);
            Assert.AreEqual(Gait.Walk, turning.Gait, "the legs step through a turn on the spot");
            Assert.That(turning.PlaybackSpeed, Is.LessThan(0.6f), "slowly");
        }

        // ---- A crowd at the tavern ----

        [Test]
        public void ACrowd_NeverSharesASpot_AndStopsAtTheCap()
        {
            var seats = new[] { new GatherPoint("use.a", 0, 0, true), new GatherPoint("use.b", 1, 0, true) };
            var floor = GatheringLayout.StandingPoints(5, 5, 3, 1.0, seats, 0.8, null);
            var crowd = new Gathering("test", seats.Concat(floor), 8);
            var given = new List<int>();
            for (var i = 0; i < 40; i++)
            {
                var point = crowd.Claim("who-" + i, wantsSeat: true, seed: i * 7919);
                if (i < 8)
                {
                    Assert.That(point, Is.GreaterThanOrEqualTo(0), $"comer {i} gets a place");
                    given.Add(point);
                }
                else
                {
                    Assert.That(point, Is.EqualTo(-1), $"comer {i}: full");
                }
            }

            Assert.That(given.Distinct().Count(), Is.EqualTo(given.Count), "never two on one spot");
            Assert.That(crowd.Count, Is.EqualTo(8));
            Assert.That(given.Take(2).All(p => crowd.Points[p].Seat), Is.True, "the seats go first to those who sit");
            Assert.That(crowd.Claim("who-3", true, 1), Is.EqualTo(given[3]), "the same comer keeps the same place");

            crowd.Release("who-0");
            Assert.That(crowd.Full, Is.False);
            Assert.That(crowd.Claim("late", false, 3), Is.GreaterThanOrEqualTo(0), "a place frees when someone leaves");
            Assert.That(crowd.Claim("forced", false, 5, force: true), Is.GreaterThanOrEqualTo(0), "a story scene gets in over the cap while a place is free");
        }

        [Test]
        public void TheFloor_KeepsPeopleApart_AndOffTheFurniture()
        {
            var seats = new[] { new GatherPoint("use.stool", 0.5, 0.5, true) };
            // A table across the middle of the room.
            Func<double, double, bool> table = (x, z) => Math.Abs(x) < 1.0 && Math.Abs(z - 1.5) < 0.5;
            var floor = GatheringLayout.StandingPoints(0, 0, 4, 1.0, seats, 0.8, table);
            Assert.That(floor.Count, Is.GreaterThan(10));
            Assert.That(GatheringLayout.MinGap(floor), Is.GreaterThanOrEqualTo(1.0 - 1e-6), "a pace apart");
            Assert.That(floor.Any(p => table(p.X, p.Z)), Is.False, "nobody stands in the table");
            Assert.That(floor.All(p => p.DistanceTo(seats[0]) >= 0.8), Is.True, "nobody stands on a seat");
            Assert.That(floor.All(p => Math.Sqrt((p.X * p.X) + (p.Z * p.Z)) <= 4 + 1e-6), Is.True, "within reach");
        }

        [Test]
        public void TheLuckyStrike_AtDusk_SeatsAndStandsItsCrowd_WithinItsCap()
        {
            Assert.That(Animation.Check(), Is.Empty);
            var data = Animation.Gathering(TownPeople.Tavern);
            Assert.That(data, Is.Not.Null, "the Lucky Strike is a gathering place");
            Assert.That(data.Cap, Is.InRange(8, 20), "a sensible cap for one common room");
            Assert.That(data.Overflow, Is.Not.Null.And.Not.EqualTo(data.Spot));
            Assert.That(Animation.Gathering(data.Overflow), Is.Not.Null, "the overflow has a cap of its own");

            // The real seats round the tavern's spot (17, 9 in Silverdell), as the game finds them.
            var centre = (x: 17.0, z: 9.0);
            var seats = Registry.OfType<UseSpotSetData>().Where(s => s.Scene == "Silverdell").SelectMany(s => s.Spots)
                .Where(s => data.SeatKinds.Contains(s.Kind) && s.User == UseSpotData.Anyone)
                .Select(s => new GatherPoint(s.Id, s.At[0], s.At[2], true))
                .Where(p => Math.Sqrt(Math.Pow(p.X - centre.x, 2) + Math.Pow(p.Z - centre.z, 2)) <= data.Reach)
                .ToList();
            Assert.That(seats.Count, Is.GreaterThanOrEqualTo(6), "benches and stools to sit on");

            var floor = GatheringLayout.StandingPoints(centre.x, centre.z, data.Reach, data.Spacing, seats, data.Spacing * 0.8, null);
            var room = new Gathering(data.Spot, seats.Concat(floor), data.Cap);
            var placed = Enumerable.Range(0, 40).Select(i => room.Claim("drinker-" + i, true, i * 104729)).Where(p => p >= 0).ToList();
            Assert.That(placed.Count, Is.EqualTo(data.Cap), "forty come; the room takes its cap and the rest go on");
            Assert.That(placed.Distinct().Count(), Is.EqualTo(placed.Count), "never two on one spot");
            Assert.That(placed.Count(p => room.Points[p].Seat), Is.EqualTo(Math.Min(seats.Count, data.Cap)), "every seat is taken before anyone stands");
            var standing = placed.Where(p => !room.Points[p].Seat).Select(p => room.Points[p]).ToList();
            Assert.That(GatheringLayout.MinGap(standing), Is.GreaterThanOrEqualTo(data.Spacing - 1e-6), "the standing keep a pace apart");
        }
    }
}
