using System.Collections;
using System.Linq;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// QB-10 "Animation polish", in Silverdell: playtest QB-1 had drinkers in the Lucky Strike at dusk sitting on nothing
    /// (in mid-air beside a table, a pace in front of a stool). Everyone seated now has their hips over a seat.
    /// </summary>
    public class AnimationPolishSceneTests
    {
        /// <summary>Hips this far (meters, flat) from the middle of the seat still sit on it (a stool's half-width and a bit).</summary>
        private const float OnTheSeat = 0.35f;

        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            NamedLife.RainOverride = false;
            RoutineWalker.RainOverride = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            NamedLife.RainOverride = null;
            RoutineWalker.RainOverride = null;
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheLuckyStrike_AtDusk_EveryoneSeatedIsOnASeat()
        {
            TownLifeSceneTests.TownAt(20);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);

            // Run B (rerun): the road spawn is 42 m from the Lucky Strike, past the 40 m within which townsfolk play their
            // spots' clips (further off they only stand idle, seat or no seat). The party walks up to the tavern's front.
            var party = Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>();
            var front = RoutineSpot.Find(Crpg.Game.World.TownPeople.Tavern).transform.position + new Vector3(0f, 0f, -5f);
            if (UnityEngine.AI.NavMesh.SamplePosition(front, out var near, 3f, UnityEngine.AI.NavMesh.AllAreas))
            {
                party.Leader.Agent.Warp(near.position);
            }

            yield return new WaitForSeconds(4f);

            // Run B: someone who walked in late (Father Tobin, on his own evening) was judged while still sitting down
            // (hips 0.38 m off the stool, part way through the sit-down). Only the seated are judged: wait (a while) for
            // everyone sitting to finish sitting down and have their hips drawn over the seat.
            System.Collections.Generic.List<NamedLife> Seated() => Object.FindObjectsByType<NamedLife>(FindObjectsSortMode.None)
                .Where(l => l.IsShown && !l.IsWalking && l.ShowsLife && l.Using != null && l.Using.IsFurnitureSeat && l.Playing != null && l.Playing.StartsWith("Life_Sit"))
                .ToList();
            static SeatFit FitOf(NamedLife life) => life.GetComponentInChildren<SeatFit>();
            var waited = 0f;
            while (waited < 10f && Seated().Any(l => FitOf(l) != null && !FitOf(l).Settled))
            {
                waited += Time.deltaTime;
                yield return null;
            }

            var seated = Seated();
            if (seated.Count == 0)
            {
                Assert.Ignore("Nobody seated (the sitting clips aren't imported on this machine: townsfolk keep their stand-ins).");
            }

            foreach (var life in seated)
            {
                var animator = life.GetComponentInChildren<Animator>();
                var hips = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
                if (hips == null)
                {
                    continue;
                }

                var seat = life.Using.SeatPoint;
                var gap = new Vector2(hips.position.x - seat.x, hips.position.z - seat.z).magnitude;
                var fit = FitOf(life);
                Assert.IsNotNull(fit, $"{life.name} is seated on {life.Using.Id} with nothing keeping the hips over it");
                Assert.IsTrue(fit.Settled, $"{life.name} never finished sitting on {life.Using.Id} in {waited:0.0} s (playing {life.Playing}, sit weight {fit.SitWeight:0.00})");
                Assert.That(gap, Is.LessThan(OnTheSeat), $"{life.name} sits {gap:0.00} m off {life.Using.Id} (playing {life.Playing}, sit weight {fit.SitWeight:0.00}, shift {fit.Offset.magnitude:0.00} m)");
                var stand = life.Using.transform.position;
                Assert.That(new Vector2(life.transform.position.x - stand.x, life.transform.position.z - stand.z).magnitude, Is.LessThan(0.05f), $"{life.name} settled onto {life.Using.Id}'s stand point");
            }
        }
    }
}
