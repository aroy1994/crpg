using System.Collections.Generic;
using Crpg.Game.Fx;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>Batch 16: the bookkeeping behind pooled combat effects (reuse instead of make-and-destroy).</summary>
    public class EffectPoolTests
    {
        private sealed class Thing
        {
            public bool Gone;
        }

        [Test]
        public void AReturnedObjectIsReusedInsteadOfMakingANewOne()
        {
            var pool = new RecyclePool<Thing>(() => new Thing(), 4);
            var first = pool.Take();
            Assert.IsTrue(pool.Return(first));
            Assert.AreEqual(1, pool.Idle);

            Assert.AreSame(first, pool.Take(), "the waiting one comes back");
            Assert.AreEqual(1, pool.Created);
            Assert.AreEqual(1, pool.Reused);
            Assert.AreEqual(0, pool.Idle);
        }

        [Test]
        public void ALongFightMakesOnlyAsManyAsAreAliveAtOnce()
        {
            // A hundred rounds of three effects at a time: only three objects are ever made.
            var pool = new RecyclePool<Thing>(() => new Thing(), 8);
            var live = new List<Thing>();
            for (var round = 0; round < 100; round++)
            {
                for (var i = 0; i < 3; i++)
                {
                    live.Add(pool.Take());
                }

                foreach (var thing in live)
                {
                    pool.Return(thing);
                }

                live.Clear();
            }

            Assert.AreEqual(3, pool.Created);
            Assert.AreEqual(297, pool.Reused);
        }

        [Test]
        public void AFullPoolHandsTheExtraBackToBeThrownAway()
        {
            var pool = new RecyclePool<Thing>(() => new Thing(), 2);
            var things = new[] { pool.Take(), pool.Take(), pool.Take() };
            Assert.IsTrue(pool.Return(things[0]));
            Assert.IsTrue(pool.Return(things[1]));
            Assert.IsFalse(pool.Return(things[2]), "over the cap: the caller destroys it");
            Assert.AreEqual(2, pool.Idle);
        }

        [Test]
        public void ReturningTheSameObjectTwiceNeverHandsItOutTwice()
        {
            var pool = new RecyclePool<Thing>(() => new Thing(), 4);
            var thing = pool.Take();
            pool.Return(thing);
            pool.Return(thing);
            Assert.AreEqual(1, pool.Idle);
            Assert.AreNotSame(pool.Take(), pool.Take());
        }

        [Test]
        public void AnObjectDestroyedWhileWaitingIsDroppedNotReused()
        {
            var pool = new RecyclePool<Thing>(() => new Thing(), 4, t => !t.Gone);
            var thing = pool.Take();
            pool.Return(thing);
            thing.Gone = true;

            var next = pool.Take();
            Assert.AreNotSame(thing, next);
            Assert.AreEqual(2, pool.Created);
            Assert.AreEqual(0, pool.Reused);
            Assert.IsFalse(pool.Return(thing), "a destroyed object can't go back");
        }

        [Test]
        public void ObjectsComeDueAtTheirTimeAndNotBefore()
        {
            var schedule = new ReturnSchedule<Thing>();
            var early = new Thing();
            var late = new Thing();
            schedule.Add(early, 1f);
            schedule.Add(late, 3f);
            var due = new List<Thing>();

            Assert.AreEqual(0, schedule.Collect(0.5f, due));
            Assert.AreEqual(1, schedule.Collect(1f, due));
            Assert.AreSame(early, due[0]);
            Assert.AreEqual(1, schedule.Count);
            Assert.AreEqual(1, schedule.Collect(10f, due));
            Assert.AreSame(late, due[1]);
            Assert.AreEqual(0, schedule.Count);
        }

        [Test]
        public void RescheduledOrCancelledObjectsComeDueOnceOrNotAtAll()
        {
            var schedule = new ReturnSchedule<Thing>();
            var head = new Thing();
            var other = new Thing();
            schedule.Add(head, 1f);
            schedule.Add(head, 2f);
            schedule.Add(other, 1f);
            Assert.AreEqual(2, schedule.Count, "one time per object");

            // A bolt's sparks go back with the bolt: their own time is cancelled.
            Assert.IsTrue(schedule.Cancel(other));
            Assert.IsFalse(schedule.IsScheduled(other));

            var due = new List<Thing>();
            Assert.AreEqual(0, schedule.Collect(1.5f, due), "moved to 2s");
            Assert.AreEqual(1, schedule.Collect(2f, due));
            Assert.AreSame(head, due[0]);
        }
    }
}
