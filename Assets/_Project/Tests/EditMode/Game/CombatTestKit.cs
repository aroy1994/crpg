using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Movement;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// A flat test map in feet. Walls block sight, paths and cover; low obstacles only give cover. Paths are straight
    /// lines (or impossible through a wall).
    /// </summary>
    public sealed class FakeTerrain : ICombatTerrain
    {
        public List<(GroundPoint a, GroundPoint b)> Walls { get; } = new List<(GroundPoint, GroundPoint)>();

        public List<(GroundPoint a, GroundPoint b)> LowObstacles { get; } = new List<(GroundPoint, GroundPoint)>();

        public List<GroundPoint> CoverFeatures { get; } = new List<GroundPoint>();

        public float PathLengthFeet(GroundPoint from, GroundPoint to)
        {
            return Walls.Any(w => Crosses(from, to, w.a, w.b)) ? float.PositiveInfinity : GroundPoint.Distance(from, to);
        }

        public GroundPoint PointAlongPath(GroundPoint from, GroundPoint to, float maxFeet)
        {
            var length = GroundPoint.Distance(from, to);
            if (length <= maxFeet || length < 1e-4f)
            {
                return to;
            }

            var t = maxFeet / length;
            return new GroundPoint(from.X + ((to.X - from.X) * t), from.Z + ((to.Z - from.Z) * t));
        }

        public bool HasLineOfSight(GroundPoint from, GroundPoint to) => !Walls.Any(w => Crosses(from, to, w.a, w.b));

        public bool ObstructsLine(GroundPoint from, GroundPoint to) => Walls.Concat(LowObstacles).Any(w => Crosses(from, to, w.a, w.b));

        public bool IsNearCoverFeature(GroundPoint point) => CoverFeatures.Any(f => GroundPoint.Distance(f, point) <= 5f);

        private static bool Crosses(GroundPoint p1, GroundPoint p2, GroundPoint q1, GroundPoint q2)
        {
            float Cross(GroundPoint o, GroundPoint a, GroundPoint b) => ((a.X - o.X) * (b.Z - o.Z)) - ((a.Z - o.Z) * (b.X - o.X));
            var d1 = Cross(q1, q2, p1);
            var d2 = Cross(q1, q2, p2);
            var d3 = Cross(p1, p2, q1);
            var d4 = Cross(p1, p2, q2);
            return ((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0)) && ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0));
        }
    }

    /// <summary>Builds test combatants from the real content data.</summary>
    public static class CombatTestKit
    {
        public const string Cutthroat = "creature.hollow-banner-cutthroat";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        public static Combatant Party(string buildId, float x, float z, int order = 0)
        {
            var built = CharacterFactory.Create(Registry.Get<BuildData>(buildId), Registry);
            var combatant = CombatantFactory.FromBuild(built, Registry, order);
            combatant.Position = new GroundPoint(x, z);
            return combatant;
        }

        public static Combatant Enemy(float x, float z, int order = 0)
        {
            var combatant = CombatantFactory.FromCreature(Registry.Get<CreatureData>(Cutthroat), $"{Cutthroat}#{order}", order);
            combatant.Position = new GroundPoint(x, z);
            return combatant;
        }

        /// <summary>Starts a fight where the first combatant listed acts first (it rolls a 20, everyone else a 1).</summary>
        public static Encounter StartWithFirstActing(ScriptedDiceRoller dice, FakeTerrain terrain, params Combatant[] combatants)
        {
            var encounter = new Encounter(combatants, terrain ?? new FakeTerrain(), dice);
            dice.Enqueue(new[] { 20 }.Concat(Enumerable.Repeat(1, combatants.Length - 1)).ToArray());
            encounter.Start("test");
            if (encounter.Active != combatants[0])
            {
                throw new InvalidOperationException($"Expected {combatants[0]} to act first, got {encounter.Active}.");
            }

            return encounter;
        }
    }
}
