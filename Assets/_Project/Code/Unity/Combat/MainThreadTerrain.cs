using Crpg.Game.Combat;
using Crpg.Game.Movement;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// The fight's map questions (NavMesh paths, raycasts) answered on the main thread, as Unity requires, even while an
    /// engine step runs on the <see cref="EngineStepper"/>'s worker.
    /// </summary>
    public sealed class MainThreadTerrain : ICombatTerrain
    {
        private readonly ICombatTerrain _inner;
        private readonly EngineStepper _stepper;

        public MainThreadTerrain(ICombatTerrain inner, EngineStepper stepper)
        {
            _inner = inner;
            _stepper = stepper;
        }

        public float PathLengthFeet(GroundPoint from, GroundPoint to) => _stepper.OnMainThreadNow(() => _inner.PathLengthFeet(from, to));

        public GroundPoint PointAlongPath(GroundPoint from, GroundPoint to, float maxFeet) => _stepper.OnMainThreadNow(() => _inner.PointAlongPath(from, to, maxFeet));

        public bool HasLineOfSight(GroundPoint from, GroundPoint to) => _stepper.OnMainThreadNow(() => _inner.HasLineOfSight(from, to));

        public bool ObstructsLine(GroundPoint from, GroundPoint to) => _stepper.OnMainThreadNow(() => _inner.ObstructsLine(from, to));

        public bool IsNearCoverFeature(GroundPoint point) => _stepper.OnMainThreadNow(() => _inner.IsNearCoverFeature(point));
    }
}
