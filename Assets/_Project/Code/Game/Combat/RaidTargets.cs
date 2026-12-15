using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Movement;

namespace Crpg.Game.Combat
{
    /// <summary>Something raiders came to carry off: a witness who doesn't fight, or a chest. It has a place, not a turn.</summary>
    public sealed class RaidTarget
    {
        public RaidTarget(string id, string name, GroundPoint position, bool isPerson = true)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? id;
            Position = position;
            IsPerson = isPerson;
        }

        public string Id { get; }

        public string Name { get; }

        public GroundPoint Position { get; }

        /// <summary>A person is dragged off; a thing is carried off (the log says which).</summary>
        public bool IsPerson { get; }

        public bool Taken => TakenBy != null;

        /// <summary>The raider who took it (and left the fight with it), or null.</summary>
        public Combatant TakenBy { get; internal set; }
    }

    /// <summary>
    /// BB-2: the witnesses and the evidence chest in a raid. They are not combatants: nobody rolls against them and
    /// nothing is killed (Teen rating: they are "taken"). The rule, checked when an enemy's turn ends:
    /// an enemy still on its feet, within <see cref="TakeFeet"/> of a target that has no standing party member or ally
    /// within <see cref="GuardFeet"/>, takes it and leaves the fight with it (it counts as beaten, like one who fled).
    /// So: keep someone beside each witness, or stop the raiders before they get there.
    /// </summary>
    public sealed class RaidTargets
    {
        private readonly List<RaidTarget> _targets;

        public RaidTargets(IEnumerable<RaidTarget> targets, float takeFeet, float guardFeet)
        {
            _targets = (targets ?? Enumerable.Empty<RaidTarget>()).ToList();
            TakeFeet = takeFeet;
            GuardFeet = guardFeet;
        }

        public IReadOnlyList<RaidTarget> All => _targets;

        public IEnumerable<RaidTarget> Taken => _targets.Where(t => t.Taken);

        public float TakeFeet { get; }

        public float GuardFeet { get; }

        /// <summary>Raised when a raider takes a target (on the engine's step; the scene reads <see cref="Taken"/> afterwards).</summary>
        public event Action<RaidTarget, Combatant> TargetTaken;

        /// <summary>Starts watching the fight: from now on the rule runs as each turn ends.</summary>
        public void Attach(Encounter encounter)
        {
            if (encounter == null)
            {
                throw new ArgumentNullException(nameof(encounter));
            }

            encounter.TurnEnded += actor => AfterTurn(encounter, actor);
        }

        /// <summary>True while someone who can fight for the party stands close enough to the target to keep it.</summary>
        public bool IsGuarded(RaidTarget target, Encounter encounter)
        {
            return encounter.Combatants.Any(c => c.Team == CombatSide.Party && c.CanFight
                && GroundPoint.Distance(c.Position, target.Position) <= GuardFeet + CombatGeometry.ToleranceFeet);
        }

        public bool InTakingReach(Combatant raider, RaidTarget target) =>
            GroundPoint.Distance(raider.Position, target.Position) <= TakeFeet + CombatGeometry.ToleranceFeet;

        /// <summary>What this raider could take right now: the nearest untaken, unguarded target within reach, or null.</summary>
        public RaidTarget WithinReachOf(Combatant raider, Encounter encounter)
        {
            return _targets
                .Where(t => !t.Taken && InTakingReach(raider, t) && !IsGuarded(t, encounter))
                .OrderBy(t => GroundPoint.Distance(raider.Position, t.Position))
                .FirstOrDefault();
        }

        /// <summary>The rule itself (public so tests can call it without playing a whole turn).</summary>
        public RaidTarget AfterTurn(Encounter encounter, Combatant actor)
        {
            if (actor == null || actor.Side != CombatSide.Enemies || !actor.CanFight || actor.EscapesDeath)
            {
                // The captain gives the orders; he doesn't carry anyone himself.
                return null;
            }

            var target = WithinReachOf(actor, encounter);
            if (target == null)
            {
                return null;
            }

            target.TakenBy = actor;
            actor.IsFleeing = true;
            actor.HasFled = true;
            encounter.Log.Add(target.IsPerson
                ? $"{actor.Name} drags {target.Name} off into the dark!"
                : $"{actor.Name} makes off with {target.Name}!");
            encounter.Log.Float(actor, "Taken!");
            TargetTaken?.Invoke(target, actor);
            return target;
        }
    }

    /// <summary>
    /// BB-2: how raiders think. A snatcher (by creature ID) with an unguarded target it can reach goes for it: it
    /// walks there and, once beside it, ends its turn to take it. Everything else (fighting, fleeing when badly hurt,
    /// getting up) and everyone else is the brain it wraps.
    /// </summary>
    public sealed class RaidBrain : IEnemyBrain
    {
        private readonly IEnemyBrain _inner;
        private readonly RaidTargets _targets;
        private readonly HashSet<string> _snatchers;

        public RaidBrain(IEnemyBrain inner, RaidTargets targets, IEnumerable<string> snatcherCreatureIds)
        {
            _inner = inner ?? new SimpleEnemyBrain();
            _targets = targets ?? throw new ArgumentNullException(nameof(targets));
            _snatchers = new HashSet<string>(snatcherCreatureIds ?? Enumerable.Empty<string>());
        }

        /// <summary>A snatcher this badly hurt thinks of itself first (the same line the plain brain runs at).</summary>
        public float GiveUpAtHitPointFraction { get; set; } = 0.25f;

        public AiDecision Decide(Encounter encounter, Combatant self)
        {
            if (!IsSnatching(encounter, self))
            {
                return _inner.Decide(encounter, self);
            }

            if (_targets.WithinReachOf(self, encounter) is RaidTarget inReach)
            {
                return AiDecision.EndTurn($"lays hold of {inReach.Name}");
            }

            var speed = self.Creature.MoveSpeed;
            var goal = _targets.All
                .Where(t => !t.Taken && !_targets.IsGuarded(t, encounter))
                .Select(t => (target: t, spot: Beside(self, t)))
                .Select(g => (g.target, g.spot, path: encounter.Terrain.PathLengthFeet(self.Position, g.spot)))
                .Where(g => !float.IsInfinity(g.path))
                .OrderBy(g => g.path)
                .FirstOrDefault();
            if (goal.target == null)
            {
                return _inner.Decide(encounter, self);
            }

            var step = encounter.Terrain.PointAlongPath(self.Position, goal.spot, speed);
            return SimpleEnemyBrain.Move(encounter, self, step, $"goes for {goal.target.Name}") ?? _inner.Decide(encounter, self);
        }

        private bool IsSnatching(Encounter encounter, Combatant self)
        {
            return self.Side == CombatSide.Enemies
                && self.StatBlock != null && _snatchers.Contains(self.StatBlock.Id)
                && self.CanFight && !self.IsFleeing && !self.EscapesDeath
                && self.Creature.Turn.ActionsRemaining > 0
                && self.HitPointFraction > GiveUpAtHitPointFraction
                && !self.Creature.Conditions.MustFlee && !self.Creature.Conditions.OnlyMentalActions
                && CombatActions.Stand.WhyNot(encounter, self, ActionTarget.None) != null
                && CombatActions.Escape.WhyNot(encounter, self, ActionTarget.None) != null;
        }

        /// <summary>The spot an arm's length from the target on the raider's side.</summary>
        private static GroundPoint Beside(Combatant self, RaidTarget target)
        {
            var dx = self.Position.X - target.Position.X;
            var dz = self.Position.Z - target.Position.Z;
            var length = (float)Math.Sqrt((dx * dx) + (dz * dz));
            const float gap = 5f;
            return length <= gap ? self.Position : new GroundPoint(target.Position.X + (dx / length * gap), target.Position.Z + (dz / length * gap));
        }
    }
}
