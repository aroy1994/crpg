using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Exploration;
using Crpg.Game.Movement;
using Crpg.Game.Spells;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat
{
    /// <summary>FF-16: the weather a fight is in.</summary>
    public sealed class CombatWeather
    {
        public World.WeatherKind Kind { get; set; } = World.WeatherKind.Clear;

        public bool StrongWind { get; set; }

        /// <summary>Under a roof (the mine, an interior): no weather in the fight.</summary>
        public bool Sheltered { get; set; }

        public CombatWorldSettingsData Settings { get; set; } = new CombatWorldSettingsData();

        /// <summary>Fog and rain conceal creatures beyond a distance (GM Core, Climate): a DC 5 flat check, or 0.</summary>
        public int TargetingDc(Combatant observer, Combatant target)
        {
            if (Sheltered || observer == null || target == null)
            {
                return 0;
            }

            var feet = CombatGeometry.Distance(observer, target);
            var beyond = Kind == World.WeatherKind.Fog ? Settings.FogConcealedBeyondFeet
                : Kind == World.WeatherKind.Rain ? Settings.RainConcealedBeyondFeet
                : int.MaxValue;
            return feet > beyond + CombatGeometry.ToleranceFeet ? Lighting.ConcealedFlatCheckDc : 0;
        }

        /// <summary>Strong wind: a circumstance penalty to physical ranged attacks (GM Core, Wind), or null.</summary>
        public Modifier RangedPenalty(CombatWeapon weapon) =>
            !Sheltered && StrongWind && weapon != null && weapon.IsRanged && Settings.WindRangedPenalty > 0
                ? new Modifier("strong wind", -Settings.WindRangedPenalty, ModifierType.Circumstance)
                : null;

        /// <summary>Rain and strong wind put out handheld flames (a torch); a lantern is shielded.</summary>
        public bool DousesHandheldFlames => !Sheltered
            && ((Kind == World.WeatherKind.Rain && Settings.RainDousesTorches) || (StrongWind && Settings.WindSnuffsTorches));

        /// <summary>A few words for the fight's opening line, or null in clear, still weather.</summary>
        public string Describe()
        {
            if (Sheltered)
            {
                return null;
            }

            var parts = new List<string>();
            if (Kind == World.WeatherKind.Fog)
            {
                parts.Add($"fog: anyone farther than {Settings.FogConcealedBeyondFeet} ft is concealed");
            }

            if (Kind == World.WeatherKind.Rain)
            {
                parts.Add($"rain: anyone farther than {Settings.RainConcealedBeyondFeet} ft is concealed");
            }

            if (StrongWind)
            {
                parts.Add($"strong wind: -{Settings.WindRangedPenalty} to ranged weapon attacks");
            }

            return parts.Count == 0 ? null : string.Join("; ", parts);
        }
    }

    /// <summary>FF-16: a thing in the fight that can be used (a barrel, a cart, a hanging lamp, a stall, a brazier, a sluice).</summary>
    public sealed class CombatProp
    {
        public CombatProp(CombatPropData data, CombatPropKindData kind, GroundPoint position)
        {
            Data = data;
            Kind = kind;
            Position = position;
        }

        public CombatPropData Data { get; }

        public CombatPropKindData Kind { get; }

        public GroundPoint Position { get; }

        public string Name => string.IsNullOrEmpty(Data.Name) ? Kind.Id : Data.Name;

        /// <summary>Used up (rolled, cut down, toppled, kicked over, opened).</summary>
        public bool Used { get; set; }

        /// <summary>The action that uses it.</summary>
        public UsePropAction Action => _action ??= new UsePropAction(this);

        private UsePropAction _action;
    }

    /// <summary>
    /// FF-16: uses a thing in the fight. A push (barrel, cart) is an Athletics check against the foe's Fortitude DC, like
    /// Shove (attack trait, multiple attack penalty): a success hits for the thing's damage and pushes the foe, a
    /// critical success doubles the damage and pushes farther. An area (lamp, brazier, sluice) is an Interact (or an
    /// Athletics check against the thing's DC) that lays its effect around the thing: a basic save against the thing's
    /// DC, and a lingering zone (burning oil: hazardous, difficult terrain). A stall toppled becomes cover.
    /// </summary>
    public sealed class UsePropAction : ICombatAction, ITraitedAction
    {
        private readonly CombatProp _prop;

        public UsePropAction(CombatProp prop) => _prop = prop;

        public CombatProp Prop => _prop;

        public string Id => "action.prop:" + _prop.Data.Id;

        public string Name => _prop.Kind.Action;

        public ActionTargetKind TargetKind => _prop.Kind.Check == CombatPropKindData.AthleticsFortitude ? ActionTargetKind.Enemy : ActionTargetKind.None;

        public bool IsAttack => _prop.Kind.Check == CombatPropKindData.AthleticsFortitude;

        public bool IsManipulate => _prop.Kind.Check == CombatPropKindData.Interact;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => _prop.Kind.Actions;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (_prop.Used)
            {
                return $"The {_prop.Name} has already been used.";
            }

            if (GroundPoint.Distance(actor.Position, _prop.Position) > _prop.Kind.ReachFeet + CombatGeometry.ToleranceFeet + 2.5f)
            {
                return $"Too far from the {_prop.Name} (within {_prop.Kind.ReachFeet} ft).";
            }

            if (TargetKind == ActionTargetKind.Enemy)
            {
                var foe = target.Creature;
                if (foe == null || foe.IsRemoved || !actor.IsFoeOf(foe))
                {
                    return "Pick an enemy.";
                }

                if (GroundPoint.Distance(foe.Position, _prop.Position) > _prop.Kind.RangeFeet + CombatGeometry.ToleranceFeet)
                {
                    return $"{foe.Name} is out of the {_prop.Name}'s way (within {_prop.Kind.RangeFeet} ft of it).";
                }
            }

            return null;
        }

        /// <summary>What the action would do, for the hover preview and the AI.</summary>
        public string Preview(Encounter encounter, Combatant actor, Combatant foe)
        {
            var kind = _prop.Kind;
            if (kind.Check == CombatPropKindData.AthleticsFortitude && foe != null)
            {
                var athletics = Athletics(actor);
                var dc = foe.Creature.GetStatistic(StandardStatistics.Fortitude).Dc;
                return $"{Chance(athletics.Modifier, dc)}% to hit: Athletics +{athletics.Modifier} vs Fortitude DC {dc}; {kind.Damage} {kind.DamageType}, pushed {kind.PushFeet} ft (critical: double, {kind.CriticalPushFeet} ft{(kind.CriticalProne ? ", prone" : string.Empty)})";
            }

            var check = kind.Check == CombatPropKindData.AthleticsDc ? $"{Chance(Athletics(actor).Modifier, kind.Dc)}% (Athletics vs DC {kind.Dc}); " : string.Empty;
            if (kind.Cover)
            {
                return check + $"the {_prop.Name} becomes cover";
            }

            var caught = Caught(encounter, actor);
            var foes = caught.Count(c => actor.IsFoeOf(c));
            var friends = caught.Count - foes;
            var damage = kind.Effect?.Damage.FirstOrDefault();
            var what = damage != null ? $"{damage.Dice} {damage.Type} ({kind.Defense} DC {kind.Dc})" : kind.Trait ?? "the area";
            var zone = kind.Effect?.Zone != null ? $", then {kind.Rounds} rounds of {(kind.Effect.Zone.Difficult ? "difficult " : string.Empty)}{kind.Trait ?? "ground"}" : string.Empty;
            return check + $"{what} in {kind.BurstFeet} ft{zone}: catches {foes} {(foes == 1 ? "foe" : "foes")}" + (friends > 0 ? $" and {friends} of your own" : string.Empty);
        }

        /// <summary>Who stands in the burst now, when this actor uses it.</summary>
        public IReadOnlyList<Combatant> Caught(Encounter encounter, Combatant actor)
        {
            var centre = Centre(actor);
            return encounter.Combatants.Where(c => !c.IsRemoved && GroundPoint.Distance(c.Position, centre) <= _prop.Kind.BurstFeet + CombatGeometry.ToleranceFeet).ToList();
        }

        /// <summary>The burst's centre: the thing itself, or (a spill) that far beyond it from the actor.</summary>
        public GroundPoint Centre(Combatant actor)
        {
            var at = _prop.Position;
            var spill = _prop.Kind.SpillFeet;
            if (spill <= 0f || actor == null)
            {
                return at;
            }

            var dx = at.X - actor.Position.X;
            var dz = at.Z - actor.Position.Z;
            var length = (float)System.Math.Sqrt((dx * dx) + (dz * dz));
            return length < 0.01f ? at : new GroundPoint(at.X + (dx / length * spill), at.Z + (dz / length * spill));
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var kind = _prop.Kind;
            switch (kind.Check)
            {
                case CombatPropKindData.AthleticsFortitude:
                    return Push(encounter, actor, target.Creature);
                case CombatPropKindData.AthleticsDc:
                    var check = CombatEffects.Roll(encounter, actor, Athletics(actor), kind.Dc, CombatEffects.SkillRoll);
                    if (!check.Degree.IsSuccess())
                    {
                        var failed = $"{actor.Name} tries to {kind.Action.ToLowerInvariant()}: {CombatLog.DescribeDegree(check.Degree)}.";
                        encounter.Log.Add(failed, "Athletics: " + CombatLog.DescribeCheck(check, "DC"));
                        return new ActionOutcome(failed);
                    }

                    return Area(encounter, actor, "Athletics: " + CombatLog.DescribeCheck(check, "DC"));
                default:
                    return Area(encounter, actor, null);
            }
        }

        private ActionOutcome Push(Encounter encounter, Combatant actor, Combatant foe)
        {
            var kind = _prop.Kind;
            var extra = new List<Modifier>();
            var penalty = actor.Creature.Turn.NextAttackPenalty(false);
            if (penalty != null)
            {
                extra.Add(penalty);
            }

            var dc = foe.Creature.GetStatistic(StandardStatistics.Fortitude).Dc;
            var check = CombatEffects.Roll(encounter, actor, Athletics(actor, extra), dc, CombatEffects.SkillRoll);
            actor.Creature.Turn.RecordAttack();
            _prop.Used = true;
            var details = new List<string> { "Athletics: " + CombatLog.DescribeCheck(check, "Fortitude DC") };
            string text = null;
            GroundPoint? from = null;
            if (check.Degree.IsSuccess())
            {
                var critical = check.Degree == DegreeOfSuccess.CriticalSuccess;
                var rolled = DiceExpression.Parse(kind.Damage).Roll(encounter.Roller).Total * (critical ? 2 : 1);
                var taken = foe.Creature.TakeDamage(DamageRollResult.Flat(rolled, kind.DamageType));
                details.Add($"{kind.Damage} {kind.DamageType}{(critical ? ", doubled" : string.Empty)}: {taken.Amount} damage");
                from = foe.Position;
                var pushed = ShoveAction.Push(encounter, _prop.Position, foe, critical ? kind.CriticalPushFeet : kind.PushFeet);
                if (critical && kind.CriticalProne)
                {
                    foe.Creature.Conditions.Add(ConditionCatalog.Prone);
                }

                encounter.Log.Float(foe, $"{taken.Amount}" + (pushed > 0 ? $", pushed {pushed} ft" : string.Empty), critical ? FloatingTextKind.CriticalHit : FloatingTextKind.Hit);
                text = $"the {_prop.Name} slams into {foe.Name} for {taken.Amount} damage" + (pushed > 0 ? $" and drives them back {pushed} ft" : string.Empty) + (critical && kind.CriticalProne ? ", knocking them prone" : string.Empty);
            }
            else
            {
                text = $"the {_prop.Name} misses {foe.Name}";
            }

            var summary = $"{actor.Name} uses the {_prop.Name} ({kind.Action}): {CombatLog.DescribeDegree(check.Degree)}, {text}.";
            encounter.Log.Add(summary, details.ToArray());
            encounter.CheckForEnd();
            return new ActionOutcome(summary) { Pushed = from.HasValue ? foe : null, PushedFrom = from, PushedTo = from.HasValue ? foe.Position : (GroundPoint?)null };
        }

        private ActionOutcome Area(Encounter encounter, Combatant actor, string detail)
        {
            var kind = _prop.Kind;
            _prop.Used = true;
            var summary = $"{actor.Name} {Past(kind.Action)} the {_prop.Name}.";
            encounter.Log.Add(summary, detail == null ? new string[0] : new[] { detail });
            if (kind.Douses)
            {
                foreach (var fire in encounter.Zones.Where(z => !z.IsOver && z.Data.TerrainTags.Contains("fire")
                    && GroundPoint.Distance(z.Area.Origin, _prop.Position) <= kind.BurstFeet + z.Area.SizeFeet).ToList())
                {
                    fire.Caster.Effects.Remove(fire.Holder);
                    encounter.Log.Add($"The water puts out the {fire.Name}.");
                }
            }

            if (kind.Effect != null)
            {
                var spell = new SpellData
                {
                    Id = "prop." + kind.Id, Name = _prop.Name, Rank = 1, Traits = string.IsNullOrEmpty(kind.Trait) ? new List<string>() : new List<string> { "trait." + kind.Trait },
                    Defense = kind.Defense, CastActions = new List<int> { kind.Actions }, DurationSeconds = kind.Rounds * 6, Effect = kind.Effect,
                };
                var option = new SpellCastOption(SpellSourceKind.Ability, spell, 1) { Dc = kind.Dc };
                var caught = Caught(encounter, actor);
                if (kind.Effect.Damage.Count > 0 || kind.Effect.Conditions.Count > 0)
                {
                    SpellResolver.Affect(encounter, actor, option, caught, $"The {_prop.Name} catches {caught.Count} {(caught.Count == 1 ? "creature" : "creatures")}");
                }

                if (kind.Effect.Zone != null)
                {
                    SpellZones.Place(encounter, actor, option, new SpellArea(AreaShape.Burst, kind.BurstFeet, Centre(actor), Centre(actor)), kind.Rounds);
                }
            }

            encounter.CheckForEnd();
            return new ActionOutcome(summary);
        }

        private static string Past(string action)
        {
            var words = (action ?? "uses").Split(' ');
            var verb = words[0].ToLowerInvariant();
            var past = verb == "cut" || verb == "upset" ? verb : verb == "kick" ? "kicks over" : verb.EndsWith("e") ? verb + "s" : verb + "s";
            return past;
        }

        private static StatisticValue Athletics(Combatant actor, IEnumerable<Modifier> extra = null) =>
            actor.Creature.GetStatistic(AthleticsManeuver.AthleticsSkill, extra?.ToList() ?? new List<Modifier>());

        private static int Chance(int modifier, int dc)
        {
            var hits = 0;
            for (var die = 1; die <= Check.DieSides; die++)
            {
                hits += DegreeOfSuccessRules.Determine(die + modifier, dc, die).IsSuccess() ? 1 : 0;
            }

            return hits * 100 / Check.DieSides;
        }
    }

    /// <summary>FF-16: the props of a fight and the enemy's use of them.</summary>
    public static class CombatPropRules
    {
        /// <summary>The best prop use for an enemy now (catches at least one foe and none of its own), or null.</summary>
        public static (UsePropAction Action, Combatant Target)? ForAi(Encounter encounter, Combatant actor)
        {
            foreach (var prop in encounter.Props.Where(p => !p.Used && p.Kind.Ai))
            {
                var action = prop.Action;
                if (action.TargetKind == ActionTargetKind.Enemy)
                {
                    var foe = encounter.Combatants.Where(c => !c.IsRemoved && actor.IsFoeOf(c) && action.WhyNot(encounter, actor, ActionTarget.For(c)) == null)
                        .OrderBy(c => GroundPoint.Distance(c.Position, prop.Position)).FirstOrDefault();
                    if (foe != null && action.Cost(encounter, actor, ActionTarget.For(foe)) <= actor.Creature.Turn.ActionsRemaining)
                    {
                        return (action, foe);
                    }

                    continue;
                }

                if (action.WhyNot(encounter, actor, ActionTarget.None) != null || action.Cost(encounter, actor, ActionTarget.None) > actor.Creature.Turn.ActionsRemaining)
                {
                    continue;
                }

                var caught = action.Caught(encounter, actor);
                if (caught.Any(c => actor.IsFoeOf(c)) && !caught.Any(c => !actor.IsFoeOf(c)))
                {
                    return (action, null);
                }
            }

            return null;
        }
    }
}
