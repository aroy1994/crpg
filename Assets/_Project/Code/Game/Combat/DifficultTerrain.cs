using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Movement;

namespace Crpg.Game.Combat
{
    /// <summary>How much a patch of ground slows movement (Player Core: +5 feet per 5 feet, or +10 for greater).</summary>
    public enum TerrainDifficulty
    {
        None = 0,
        Difficult = 1,
        Greater = 2,
    }

    /// <summary>
    /// A-3: a patch of difficult terrain laid out by the level (rubble, deep mud, undergrowth): a circle, or a
    /// rectangle turned by <see cref="YawDegrees"/>, in feet on the ground.
    /// </summary>
    public sealed class TerrainArea
    {
        private TerrainArea(string name, TerrainDifficulty difficulty, IEnumerable<string> tags, bool hindersFliers)
        {
            Name = name;
            Difficulty = difficulty;
            Tags = (tags ?? Enumerable.Empty<string>()).ToList();
            HindersFliers = hindersFliers;
        }

        public string Name { get; }

        public TerrainDifficulty Difficulty { get; }

        public IReadOnlyList<string> Tags { get; }

        /// <summary>Most terrain is on the ground, so fliers and incorporeal creatures pass over it.</summary>
        public bool HindersFliers { get; }

        public GroundPoint Center { get; private set; }

        public float RadiusFeet { get; private set; }

        public float HalfWidthFeet { get; private set; }

        public float HalfDepthFeet { get; private set; }

        public float YawDegrees { get; private set; }

        public bool IsCircle => RadiusFeet > 0f;

        public static TerrainArea Circle(string name, TerrainDifficulty difficulty, GroundPoint center, float radiusFeet, IEnumerable<string> tags = null, bool hindersFliers = false) =>
            new TerrainArea(name, difficulty, tags, hindersFliers) { Center = center, RadiusFeet = radiusFeet };

        public static TerrainArea Rectangle(string name, TerrainDifficulty difficulty, GroundPoint center, float widthFeet, float depthFeet, float yawDegrees = 0f, IEnumerable<string> tags = null, bool hindersFliers = false) =>
            new TerrainArea(name, difficulty, tags, hindersFliers) { Center = center, HalfWidthFeet = widthFeet / 2f, HalfDepthFeet = depthFeet / 2f, YawDegrees = yawDegrees };

        public bool Contains(GroundPoint point)
        {
            var dx = point.X - Center.X;
            var dz = point.Z - Center.Z;
            if (IsCircle)
            {
                return (dx * dx) + (dz * dz) <= RadiusFeet * RadiusFeet;
            }

            // Into the rectangle's own frame: the inverse of a turn by YawDegrees about the up axis (Unity's y rotation).
            var radians = YawDegrees * (float)Math.PI / 180f;
            var x = (dx * (float)Math.Cos(radians)) - (dz * (float)Math.Sin(radians));
            var z = (dx * (float)Math.Sin(radians)) + (dz * (float)Math.Cos(radians));
            return Math.Abs(x) <= HalfWidthFeet && Math.Abs(z) <= HalfDepthFeet;
        }
    }

    /// <summary>
    /// A-3: difficult and greater difficult terrain in a fight, from the level's terrain areas and from spell zones
    /// (Grease, Web, Entangling Flora). Moving 5 feet into or within difficult terrain costs 5 extra feet, greater
    /// difficult terrain 10, and nobody can Step into either. Fliers and incorporeal creatures pass over terrain on the
    /// ground. An ability that ignores difficult terrain turns greater difficult terrain into ordinary difficult
    /// terrain, unless it says it ignores greater too (Player Core, "Ignore Difficult Terrain").
    /// </summary>
    public static class DifficultTerrain
    {
        /// <summary>One patch of terrain as the mover meets it.</summary>
        private readonly struct Patch
        {
            public Patch(Func<GroundPoint, bool> contains, TerrainDifficulty difficulty, IReadOnlyList<string> tags, bool hindersFliers)
            {
                Contains = contains;
                Difficulty = difficulty;
                Tags = tags;
                HindersFliers = hindersFliers;
            }

            public Func<GroundPoint, bool> Contains { get; }

            public TerrainDifficulty Difficulty { get; }

            public IReadOnlyList<string> Tags { get; }

            public bool HindersFliers { get; }
        }

        private static IEnumerable<Patch> Patches(Encounter encounter)
        {
            foreach (var area in encounter.TerrainAreas)
            {
                yield return new Patch(area.Contains, area.Difficulty, area.Tags, area.HindersFliers);
            }

            foreach (var zone in Spells.SpellZones.Active(encounter).Where(z => z.Data.Difficult || z.Data.GreaterDifficult))
            {
                var difficulty = zone.Data.GreaterDifficult ? TerrainDifficulty.Greater : TerrainDifficulty.Difficult;
                yield return new Patch(zone.Area.Contains, difficulty, zone.Data.TerrainTags, zone.Data.HindersFliers);
            }
        }

        /// <summary>How hard a patch is for this mover, after flight, incorporeality and abilities that ignore terrain.</summary>
        private static TerrainDifficulty For(Combatant mover, Patch patch, bool striding)
        {
            if (!patch.HindersFliers && (mover.Creature.FlySpeed > 0 || mover.IsIncorporeal))
            {
                return TerrainDifficulty.None;
            }

            var difficulty = patch.Difficulty;
            var fromEffects = mover.Effects.Where(e => e.Kind == CombatEffectKind.TerrainIgnore && e.TerrainIgnore != null && e.Holds(mover)).Select(e => e.TerrainIgnore);
            foreach (var ignore in mover.TerrainIgnores.Concat(fromEffects))
            {
                if (ignore.StepIntoOnly || (ignore.StrideAndStepOnly && !striding) || (ignore.Tags.Count > 0 && !ignore.Tags.Any(t => patch.Tags.Contains(t))))
                {
                    continue;
                }

                var left = ignore.Greater ? TerrainDifficulty.None : difficulty == TerrainDifficulty.Greater ? TerrainDifficulty.Difficult : TerrainDifficulty.None;
                if (left < difficulty)
                {
                    difficulty = left;
                }
            }

            return difficulty;
        }

        /// <summary>The hardest terrain at a point for this mover (what a Step would move into).</summary>
        public static TerrainDifficulty At(Encounter encounter, Combatant mover, GroundPoint point, bool striding = true)
        {
            var worst = TerrainDifficulty.None;
            foreach (var patch in Patches(encounter).Where(p => p.Contains(point)))
            {
                var difficulty = For(mover, patch, striding);
                if (difficulty > worst)
                {
                    worst = difficulty;
                }
            }

            return worst;
        }

        /// <summary>
        /// The extra feet a move along the straight line from <paramref name="from"/> to <paramref name="to"/> costs:
        /// each foot inside difficult terrain counts twice, inside greater difficult terrain three times. Where
        /// patches overlap, the hardest counts.
        /// </summary>
        public static float ExtraFeet(Encounter encounter, Combatant mover, GroundPoint from, GroundPoint to, bool striding = true)
        {
            var patches = Patches(encounter).Select(p => (Patch: p, Difficulty: For(mover, p, striding))).Where(p => p.Difficulty != TerrainDifficulty.None).ToList();
            if (patches.Count == 0)
            {
                return 0f;
            }

            var length = GroundPoint.Distance(from, to);
            var steps = Math.Max(1, (int)Math.Ceiling(length));
            var extra = 0;
            for (var i = 0; i < steps; i++)
            {
                var t = (i + 0.5f) / steps;
                var point = new GroundPoint(from.X + ((to.X - from.X) * t), from.Z + ((to.Z - from.Z) * t));
                extra += patches.Where(p => p.Patch.Contains(point)).Select(p => (int)p.Difficulty).DefaultIfEmpty(0).Max();
            }

            return length * extra / steps;
        }

        /// <summary>Why a Step can't go there (difficult terrain at the destination), or null.</summary>
        public static string WhyNoStep(Encounter encounter, Combatant mover, GroundPoint to)
        {
            var terrain = At(encounter, mover, to);
            if (terrain == TerrainDifficulty.None)
            {
                return null;
            }

            // A-4, Feather Step: ordinary difficult terrain is fine to Step into.
            var featherStep = terrain == TerrainDifficulty.Difficult && mover.TerrainIgnores.Any(i => i.StepIntoOnly);
            return featherStep ? null : "You can't Step into difficult terrain.";
        }

        /// <summary>
        /// Gathers a party member's or creature's ways of ignoring terrain from its feats, heritage and worn items. Unknown
        /// IDs are skipped.
        /// </summary>
        public static IEnumerable<TerrainIgnoreData> IgnoresFrom(ContentRegistry registry, IEnumerable<string> contentIds)
        {
            if (registry == null)
            {
                yield break;
            }

            foreach (var id in contentIds.Where(i => i != null).Distinct())
            {
                if (!registry.TryGet<ContentItem>(id, out var item))
                {
                    continue;
                }

                var ignore = item is FeatData feat ? feat.IgnoresDifficultTerrain
                    : item is HeritageData heritage ? heritage.IgnoresDifficultTerrain
                    : item is ItemData gear ? gear.IgnoresDifficultTerrain
                    : item is CreatureData creature ? creature.IgnoresDifficultTerrain
                    : null;
                if (ignore != null)
                {
                    yield return ignore;
                }
            }
        }

        /// <summary>Strides and Steps count for abilities that only work then (Light Step).</summary>
        public static bool IsStrideOrStep(ICombatAction action) => action is StrideAction || action is StepAction;
    }
}
