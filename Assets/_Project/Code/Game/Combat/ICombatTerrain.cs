using Crpg.Game.Movement;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// What the rules need to know about the map, in feet. Unity answers with the NavMesh and physics; tests use a
    /// simple fake. Keeping it behind an interface keeps the combat rules free of Unity.
    /// </summary>
    public interface ICombatTerrain
    {
        /// <summary>Walking distance along the ground, or float.PositiveInfinity if there's no path.</summary>
        float PathLengthFeet(GroundPoint from, GroundPoint to);

        /// <summary>The farthest point along the walking path toward <paramref name="to"/> within <paramref name="maxFeet"/>.</summary>
        GroundPoint PointAlongPath(GroundPoint from, GroundPoint to, float maxFeet);

        /// <summary>True if nothing solid (walls, tall obstacles) blocks sight between the two points.</summary>
        bool HasLineOfSight(GroundPoint from, GroundPoint to);

        /// <summary>True if terrain or objects (including low ones) cross the line between the two points: standard cover.</summary>
        bool ObstructsLine(GroundPoint from, GroundPoint to);

        /// <summary>True if a wall or obstacle is close enough to duck behind (for Take Cover).</summary>
        bool IsNearCoverFeature(GroundPoint point);
    }
}
