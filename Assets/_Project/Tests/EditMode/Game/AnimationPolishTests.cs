using System.Linq;
using Crpg.Data;
using Crpg.Game.Animation;
using Crpg.Game.Combat;
using Crpg.Game.Movement;
using Crpg.Rules.Checks;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// QB-10: animation polish. Blends that end with their clips; a stagger on critical hits; flinches that lean away
    /// from the blow by its weight; a seated body always over its seat; and a party that walks as a group (no stutter,
    /// no bumping, no walking past its place when the leader stops).
    /// </summary>
    public class AnimationPolishTests
    {
        // ---- Blend times ----

        [Test]
        public void OneShotBlendOut_EndsAsTheClipEnds()
        {
            // A 1.2 s swing played at 1.2x lasts 1 s: a 0.25 s blend out starts at three quarters.
            Assert.AreEqual(0.75f, BlendTimes.ExitTime(1.2f, 1.2f, 0.25f), 0.001f);
            var played = 2f / 1.5f;
            var exit = BlendTimes.ExitTime(2f, 1.5f, BlendTimes.OneShotOut);
            Assert.AreEqual(played, (played * exit) + BlendTimes.OneShotOut, 0.001f, "blend start plus blend length is the clip's end");
        }

        [Test]
        public void OneShotBlendOut_StaysWithinLimits()
        {
            Assert.AreEqual(BlendTimes.EarliestExit, BlendTimes.ExitTime(0.2f, 1f, 0.25f), "a very short clip still shows most of itself");
            Assert.AreEqual(BlendTimes.LatestExit, BlendTimes.ExitTime(30f, 1f, 0.25f), "a long one still blends, not cuts");
            Assert.AreEqual(BlendTimes.LatestExit, BlendTimes.ExitTime(0f, 1f, 0.25f), "no clip length: the old default");
        }

        [Test]
        public void Blends_ReactionsComeInFast_SettlingGoesOutSlow()
        {
            Assert.LessOrEqual(BlendTimes.HitIn, BlendTimes.AttackIn, "a flinch answers a blow already landing");
            Assert.LessOrEqual(BlendTimes.StaggerIn, BlendTimes.AttackIn);
            Assert.Greater(BlendTimes.OneShotOut, BlendTimes.AttackIn, "out slower than in");
            Assert.Greater(BlendTimes.StaggerOut, BlendTimes.OneShotOut, "a stagger recovers slower than a flinch");
            Assert.Less(BlendTimes.HeldToMoving, BlendTimes.HeldOut, "leaving a stance to walk is quicker, so the feet don't slide");
            foreach (var blend in new[] { BlendTimes.AttackIn, BlendTimes.HitIn, BlendTimes.StaggerIn, BlendTimes.DefendIn, BlendTimes.OneShotOut, BlendTimes.DeathIn, BlendTimes.Rise, BlendTimes.HeldIn, BlendTimes.HeldOut, BlendTimes.KneelIn, BlendTimes.SneakIn, BlendTimes.LifeOut })
            {
                Assert.Greater(blend, 0f, "never a cut (a pop)");
                Assert.LessOrEqual(blend, 0.6f, "never a slow-motion smear");
            }
        }

        // ---- Hits ----

        [Test]
        public void CriticalHit_Staggers_AndOrdinaryHitsStillFlinch()
        {
            var attacker = Enemy(0, 0);
            var target = Enemy(0, 5, 1);
            var crit = new CombatFx(CombatFxKind.Strike, attacker, target) { Degree = DegreeOfSuccess.CriticalSuccess, Amount = 9 };
            var hit = new CombatFx(CombatFxKind.Strike, attacker, target) { Degree = DegreeOfSuccess.Success, Amount = 4 };
            var critNothing = new CombatFx(CombatFxKind.Strike, attacker, target) { Degree = DegreeOfSuccess.CriticalSuccess, Amount = 0 };
            Assert.AreEqual(AnimationCue.Stagger, CombatAnimationPlanner.CueFor(crit, target, 0));
            Assert.AreEqual(AnimationCue.HitA, CombatAnimationPlanner.CueFor(hit, target, 0));
            Assert.AreEqual(AnimationCue.None, CombatAnimationPlanner.CueFor(critNothing, target, 0), "a critical that did nothing isn't felt");

            var savedBadly = new CombatFx(CombatFxKind.SpellHit, attacker, target) { Degree = DegreeOfSuccess.CriticalFailure, Amount = 6 };
            var saved = new CombatFx(CombatFxKind.SpellHit, attacker, target) { Degree = DegreeOfSuccess.Failure, Amount = 6 };
            Assert.AreEqual(AnimationCue.Stagger, CombatAnimationPlanner.CueFor(savedBadly, target, 0), "a critically failed save that hurt staggers too");
            Assert.AreEqual(AnimationCue.HitA, CombatAnimationPlanner.CueFor(saved, target, 0));

            Assert.IsTrue(CombatAnimationPlanner.IsReaction(AnimationCue.Stagger), "it waits for the blow, like a flinch");
            Assert.IsTrue(CombatAnimationPlanner.IsHurt(AnimationCue.Stagger));
            Assert.IsFalse(CombatAnimationPlanner.IsHurt(AnimationCue.Dodge));
            Assert.IsFalse(CombatAnimationPlanner.IsHurt(AnimationCue.Block));
        }

        [Test]
        public void HitWeight_IsTheBlowAgainstTheCreaturesHitPoints_Level1AndLevel20()
        {
            // 8 damage: a level 1 fighter (about 20 HP) is rocked; a level 20 one (about 300 HP) barely moves.
            var level1 = HitReaction.Weight(8, 20, false);
            var level20 = HitReaction.Weight(8, 300, false);
            Assert.AreEqual(1f, level1, 0.001f, "40% of their hit points is a full-weight blow");
            Assert.AreEqual(HitReactionSettings.Default.MinWeight, level20, 0.001f, "a scratch is still felt, a little");
            Assert.Greater(HitReaction.Weight(40, 300, false), level20, "a big blow at level 20 is felt more");
            Assert.AreEqual(1f, HitReaction.Weight(8, 300, true), "a critical hit is always full weight");
            Assert.AreEqual(0f, HitReaction.Weight(0, 20, true), "no damage, no reaction");
            Assert.AreEqual(1f, HitReaction.Weight(3, 0, false), "no hit points known: treated as a full blow");
        }

        [Test]
        public void Push_IsAwayFromTheAttacker_InTheBodysOwnFrame()
        {
            // A body at the origin facing north (+Z).
            var (r, f) = HitReaction.PushDirection(0f, 0f, 0f, 0f, 2f);
            Assert.AreEqual(0f, r, 0.001f);
            Assert.AreEqual(-1f, f, 0.001f, "hit from the front: pushed back");
            (r, f) = HitReaction.PushDirection(0f, 0f, 0f, 0f, -2f);
            Assert.AreEqual(1f, f, 0.001f, "from behind: pushed forward");
            (r, f) = HitReaction.PushDirection(0f, 0f, 0f, -3f, 0f);
            Assert.AreEqual(1f, r, 0.001f, "from its left: pushed to its right");
            Assert.AreEqual(0f, f, 0.001f);

            // Facing east (yaw 90): a blow from the east is from the front.
            (r, f) = HitReaction.PushDirection(90f, 0f, 0f, 2f, 0f);
            Assert.AreEqual(-1f, f, 0.001f);
            Assert.AreEqual(0f, r, 0.001f);

            Assert.AreEqual((0f, 0f), HitReaction.PushDirection(0f, 1f, 1f, 1f, 1f), "no direction to read");
        }

        [Test]
        public void Lean_RisesFast_AndFadesToNothing()
        {
            var s = HitReactionSettings.Default;
            Assert.AreEqual(0f, HitReaction.LeanDegrees(0f, 1f));
            Assert.AreEqual(s.MaxLeanDegrees, HitReaction.LeanDegrees(s.LeanRiseSeconds, 1f), 0.01f, "the peak");
            Assert.AreEqual(s.MaxLeanDegrees * 0.5f, HitReaction.LeanDegrees(s.LeanRiseSeconds, 0.5f), 0.01f, "half the weight, half the lean");
            Assert.Less(HitReaction.LeanDegrees(s.LeanRiseSeconds + (s.LeanFadeSeconds * 0.5f), 1f), s.MaxLeanDegrees);
            Assert.AreEqual(0f, HitReaction.LeanDegrees(HitReaction.Duration(false), 1f), 0.001f, "gone by the end");
        }

        [Test]
        public void Stagger_KnocksBack_Holds_AndComesBackToTheSameSpot()
        {
            var s = HitReactionSettings.Default;
            Assert.AreEqual(0f, HitReaction.StaggerOffset(0f));
            Assert.AreEqual(s.StaggerMeters, HitReaction.StaggerOffset(s.StaggerRiseSeconds + (s.StaggerHoldSeconds * 0.5f)), 0.001f);
            Assert.Less(HitReaction.StaggerOffset(s.StaggerRiseSeconds + s.StaggerHoldSeconds + (s.StaggerReturnSeconds * 0.5f)), s.StaggerMeters);
            Assert.AreEqual(0f, HitReaction.StaggerOffset(HitReaction.Duration(true)), 0.001f, "back where the fight has it");
            Assert.LessOrEqual(s.StaggerMeters, 0.3f, "a short step: it must not look like the creature moved in the fight");
            Assert.Greater(HitReaction.Duration(true), HitReaction.Duration(false));
        }

        // ---- Seats ----

        [Test]
        public void SeatedBody_SitsOnlyNearItsSeat()
        {
            Assert.IsTrue(SeatPlacement.CanSit(0f, 0f, 0.3f, 0.2f, 0f, -0.5f), "a walk ending within a pace sits");
            Assert.IsFalse(SeatPlacement.CanSit(0f, 0f, 1.5f, 0f, 0f, -0.5f), "a walk ending a long way off (a crowd, a blocked path) stands");
            Assert.IsFalse(SeatPlacement.CanSit(0f, 0f, 0f, 0f, 0f, -2f), "a seat two metres from its stand point is someone else's furniture");
            Assert.IsTrue(SeatPlacement.CanSit(0f, 0f, 0f, 0f), "no seat recorded: the stand point decides");
        }

        [Test]
        public void StandPoint_IsAShortStepInFrontOfTheSeatPlace_SoTheHipsAlwaysReachIt()
        {
            // Run C: Hettie on bench-5 stood 0.97 m from its seat and the hips stopped 0.37 m short.
            Assert.Less(SeatPlacement.StandOff + 0.1f, SeatPlacement.MaxHipShift, "the shift from the stand point is never capped");
            var (x, z) = SeatPlacement.StandPoint(14.5f, 8.1f, 0f, -1f);
            Assert.AreEqual(14.5f, x, 0.001f);
            Assert.AreEqual(8.1f - SeatPlacement.StandOff, z, 0.001f, "straight out from the seat, on the side sat from");
            Assert.IsTrue(SeatPlacement.SeatInReach(x, z, 14.5f, 8.1f));
        }

        [Test]
        public void SeatPlace_IsNearTheFrontEdge_OfAWideSeat()
        {
            Assert.AreEqual(0f, SeatPlacement.SeatDepthOffset(0.35f), 0.001f, "a narrow bench: its middle");
            Assert.AreEqual(0.3f, SeatPlacement.SeatDepthOffset(1f), 0.001f, "a broad stump: in from its edge");
            Assert.AreEqual(1.8f, SeatPlacement.SeatDepthOffset(4f), 0.001f, "the end of a long log");
        }

        [Test]
        public void WalkToASeat_EndsNearEnoughToSlideOntoIt()
        {
            Assert.Less(SeatPlacement.MaxWalkGap, SeatPlacement.MaxArrivalGap, "a walk that ends where the placer allowed always sits");
            Assert.IsTrue(SeatPlacement.WalkEndsNear(0f, 0f, 0.47f, 0.2f));
            Assert.IsFalse(SeatPlacement.WalkEndsNear(0f, 0f, 0.9f, 0f), "too far off: try another side of the seat");
        }

        [Test]
        public void HipShift_DrawsTheHipsOverTheSeat_ByHowSeatedTheBodyIs()
        {
            var (x, z) = SeatPlacement.HipShift(0f, 0f, 0f, -0.4f, 1f);
            Assert.AreEqual(0f, x, 0.001f);
            Assert.AreEqual(-0.4f, z, 0.001f, "seated: right over the seat");
            (x, z) = SeatPlacement.HipShift(0f, 0f, 0f, -0.4f, 0.5f);
            Assert.AreEqual(-0.2f, z, 0.001f, "half way down: half way over");
            (x, z) = SeatPlacement.HipShift(0f, 0f, 3f, 0f, 1f);
            Assert.AreEqual(SeatPlacement.MaxHipShift, x, 0.001f, "never more than a short shift");
            Assert.AreEqual((0f, 0f), SeatPlacement.HipShift(0f, 0f, 0f, -0.4f, 0f), "standing: no shift");
        }

        [Test]
        public void SitWeight_FollowsSittingDown_Seated_AndGettingUp()
        {
            Assert.AreEqual(0.3f, SeatPlacement.SitWeight(true, false, false, 0.3f), 0.001f);
            Assert.AreEqual(1f, SeatPlacement.SitWeight(false, true, false, 7.4f), "the seated loop is fully seated whatever its loop count");
            Assert.AreEqual(0.25f, SeatPlacement.SitWeight(false, false, true, 0.75f), 0.001f);
            Assert.AreEqual(0f, SeatPlacement.SitWeight(false, false, false, 0.5f), "standing or walking");
        }

        [Test]
        public void EverySeatOnFurniture_IsWithinReachOfItsStandPoint()
        {
            foreach (var set in TestContent.Loaded.Registry.OfType<UseSpotSetData>())
            {
                Assert.That(set.CheckFields(), Is.Empty, set.Id);
                foreach (var spot in set.Spots.Where(s => s.Seat != null))
                {
                    Assert.IsTrue(UseKinds.Seats.Contains(spot.Kind), $"{spot.Id}: only seats record a seat");
                    Assert.IsTrue(SeatPlacement.SeatInReach(spot.At[0], spot.At[2], spot.Seat[0], spot.Seat[2]), $"{spot.Id}: its seat is too far from where the body stands");
                }
            }
        }

        [Test]
        public void ASeatWithTwoNumbers_IsCaught()
        {
            var set = new UseSpotSetData
            {
                Id = "usespots.test", Scene = "Test",
                Spots = { new UseSpotData { Id = "use.test.stool-1", Kind = UseKinds.Stool, At = { 0f, 0f, 0f }, Seat = new System.Collections.Generic.List<float> { 1f, 2f } } },
            };
            Assert.That(set.CheckFields(), Has.Some.Contains("seat needs x, y and z"));
        }

        // ---- The party on the move ----

        [Test]
        public void Followers_AimAheadWhileTheLeaderWalks_AndAtTheirPlaceWhenItStops()
        {
            var place = new GroundPoint(2f, 3f);
            var aim = FollowPace.Aim(place, 0f, 3.5f);
            Assert.AreEqual(2f, aim.X, 0.001f);
            Assert.AreEqual(3f + (3.5f * FollowPace.LeadSeconds), aim.Z, 0.001f, "led ahead, so they never brake mid-walk");
            var stopped = FollowPace.Aim(place, 0.05f, 0f);
            Assert.AreEqual(place.X, stopped.X);
            Assert.AreEqual(place.Z, stopped.Z, "the leader has stopped: the exact place");
        }

        [Test]
        public void Followers_CatchUp_EaseOff_AndNeverBumpTheOneAhead()
        {
            const float spacing = 1.5f;
            Assert.AreEqual(1f, FollowPace.Pace(0f, spacing, true), 0.001f, "at their place: their own pace");
            Assert.AreEqual(FollowPace.MaxCatchUp, FollowPace.Pace(5f, spacing, true), 0.001f, "far behind: their fastest");
            Assert.Greater(FollowPace.Pace(1f, spacing, true), 1f, "a little behind: a little faster");
            Assert.Less(FollowPace.Pace(-0.5f, spacing, true), 1f, "drifted ahead of their place: slower");
            Assert.AreEqual(FollowPace.MinPace, FollowPace.Pace(3f, spacing, true, 0f), 0.001f, "right up against the one ahead: their slowest, even when behind");
            Assert.AreEqual(FollowPace.Pace(1f, spacing, true), FollowPace.Pace(1f, spacing, true, 3f), 0.001f, "plenty of room ahead: no change");
            Assert.AreEqual(1f, FollowPace.Pace(5f, spacing, false), "the leader has stopped: brake into the place at their own pace");
        }

        [Test]
        public void Formation_KeepsEveryoneASpacingApart()
        {
            const float spacing = 1.5f;
            var places = Formation.Place(new GroundPoint(0f, 0f), new GroundPoint(1f, 1f), 4, spacing);
            for (var i = 0; i < places.Count; i++)
            {
                for (var j = i + 1; j < places.Count; j++)
                {
                    Assert.GreaterOrEqual(GroundPoint.Distance(places[i], places[j]), spacing - 0.001f, $"{i} and {j} stand a spacing apart (no bumping)");
                }
            }
        }
    }
}
