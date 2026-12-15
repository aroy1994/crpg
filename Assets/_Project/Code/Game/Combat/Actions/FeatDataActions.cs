using System.Linq;
using Crpg.Data;
using Crpg.Game.Movement;
using Crpg.Rules.Actions;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>
    /// BB-7: a melee Strike added by a feat whose rules are in its data (<see cref="FeatStrikeData"/>): Combat Grab,
    /// Brutish Shove. The engine knows the parts (press, a free hand, grab, shove, off-guard); the feat says which.
    /// </summary>
    public sealed class FeatDataStrikeAction : StrikeAction
    {
        public const float HandReachFeet = 5f;

        private readonly FeatData _feat;

        public FeatDataStrikeAction(CombatWeapon weapon, FeatData feat)
            : base(weapon)
        {
            _feat = feat;
        }

        public override string Id => "action." + _feat.Id.Substring(_feat.Id.IndexOf('.') + 1) + ":" + Weapon.Id;

        public override string Name => _feat.Name;

        /// <summary>The weapons a feat's Strike can be made with: two-handed melee weapons, or the main melee weapon.</summary>
        public static bool Fits(FeatData feat, CombatWeapon weapon, Combatant combatant)
        {
            return !weapon.IsRanged && (feat.Strike.NeedsTwoHandedWeapon ? weapon.Hands == 2 : weapon == combatant.MeleeWeapon);
        }

        public override string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var rule = _feat.Strike;
            if (rule.Press && actor.Creature.Turn.AttacksThisTurn == 0)
            {
                return "Press: only after an attack this turn.";
            }

            if (rule.NeedsFreeHand)
            {
                if (!actor.HasFreeHand)
                {
                    return "Needs a free hand.";
                }

                if (target.Creature != null && !CombatGeometry.InReach(actor, target.Creature, HandReachFeet))
                {
                    return "The target must be within reach of your free hand.";
                }
            }

            return base.WhyNot(encounter, actor, target);
        }

        protected override void AfterStrike(Encounter encounter, Combatant actor, Combatant foe, StrikeResult result)
        {
            var rule = _feat.Strike;
            if (foe.IsRemoved)
            {
                return;
            }

            if (result.Degree == DegreeOfSuccess.Failure && rule.OffGuardOnFailure)
            {
                OffGuardThisTurn(encounter, actor, foe);
                encounter.Log.Add($"{foe.Name} is off-guard until the end of {actor.Name}'s turn ({Name}).");
                return;
            }

            if (!result.Degree.IsSuccess())
            {
                return;
            }

            if (rule.GrabOnHit)
            {
                if (foe.Creature.Defenses.IsImmuneToCondition(ConditionCatalog.Grabbed))
                {
                    encounter.Log.Add($"{foe.Name} can't be grabbed.");
                }
                else
                {
                    Grapples.Hold(encounter, actor, foe, ConditionCatalog.Grabbed);
                    encounter.Log.Add($"{actor.Name} grabs {foe.Name} ({Name}): grabbed until the end of {actor.Name}'s next turn or until it Escapes.");
                    encounter.Log.Float(foe, "Grabbed");
                }
            }

            // Shoving and unbalancing work only on a target the attacker's size or smaller.
            var smallEnough = CreatureSizes.StepsLarger(actor.Creature.Size, foe.Creature.Size) <= 0;
            if (rule.OffGuardOnHit && smallEnough)
            {
                OffGuardThisTurn(encounter, actor, foe);
            }

            if (rule.ShoveOnHit && smallEnough)
            {
                var from = foe.Position;
                var feet = ShoveAction.Push(encounter, actor, foe, result.Degree == DegreeOfSuccess.CriticalSuccess ? ShoveAction.CriticalPushFeet : ShoveAction.PushFeet);
                if (feet > 0f)
                {
                    Grapples.ReleaseAllHeldBy(encounter, foe);
                    var follow = new GroundPoint(actor.Position.X + (foe.Position.X - from.X), actor.Position.Z + (foe.Position.Z - from.Z));
                    actor.PendingStride = new FreeStride(Name, feet, follow);
                    encounter.Log.Add($"{foe.Name} is pushed back {feet} ft ({Name}).");
                    encounter.Log.Float(foe, $"Shoved {feet} ft");
                }
            }
        }

        private void OffGuardThisTurn(Encounter encounter, Combatant actor, Combatant foe)
        {
            encounter.AddEffect(foe, new CombatEffect(Name, CombatEffectKind.OffGuard, actor).UntilEndOfTurn(encounter, actor, next: false));
        }
    }

    /// <summary>
    /// BB-7: Aid (Player Core), in the form the fight can run without a GM. One action to set it up for an ally within
    /// 30 feet, and the reaction is committed at once: the helper rolls an attack with the weapon in hand against DC 15
    /// (no multiple attack penalty). Success: the ally's next attack roll before the helper's next turn gets +1
    /// circumstance; critical success +2 (+3 if the helper is a master with that weapon, +4 if legendary); critical
    /// failure −1. Bonuses aimed at "aid" (Cooperative Nature) add to the helper's roll.
    /// </summary>
    public sealed class AidAction : ICombatAction
    {
        public const int Dc = 15;
        public const float RangeFeet = 30f;

        /// <summary>The tag a bonus to Aid checks targets in data.</summary>
        public const string AidTag = "aid";

        public string Id => "action.aid";

        public string Name => "Aid";

        public ActionTargetKind TargetKind => ActionTargetKind.Ally;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var ally = target.Creature;
            if (ally == null || ally == actor || !actor.IsOnTeamOf(ally) || !ally.CanFight)
            {
                return "Pick an ally who can fight.";
            }

            if (actor.Creature.Turn.ReactionsRemaining == 0)
            {
                return "Aid uses your reaction, and it's spent.";
            }

            if (Weapon(actor) == null)
            {
                return "Nothing to attack with.";
            }

            return CombatGeometry.Distance(actor, ally) <= RangeFeet + CombatGeometry.SpaceFeet + CombatGeometry.ToleranceFeet ? null : "Too far away to help.";
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var ally = target.Creature;
            actor.Creature.TryUse(ActionCost.Reaction);
            var weapon = Weapon(actor);

            // Bonuses to Aid checks are written against the "aid" tag, which no statistic has; they're added here.
            var extra = actor.Creature.ConstantModifiers.Where(m => m.Targets.Contains(AidTag)).Select(m => new Modifier(m.Source, m.Value, m.Type));
            var check = CombatEffects.Roll(encounter, actor, actor.Creature.AttackRoll(weapon.Profile, extra), Dc, CombatEffects.AttackRoll);
            var rank = actor.Creature is Character character ? character.WeaponRank(weapon.Profile) : ProficiencyRank.Trained;
            var bonus = Bonus(check.Degree, rank);
            if (bonus != 0)
            {
                var modifier = new Modifier($"Aid ({actor.Name})", bonus, ModifierType.Circumstance, new[] { StatTags.Attack });
                encounter.AddEffect(ally, new CombatEffect(Name, CombatEffectKind.Modifier, actor) { Bonus = modifier, NextRollOnly = true, RollKinds = new[] { CombatEffects.AttackRoll } }
                    .UntilStartOfNextTurn(actor));
            }

            var effect = bonus == 0 ? "no help" : $"{ally.Name}'s next attack gets {bonus:+0;-0}";
            var summary = $"{actor.Name} Aids {ally.Name}: {CombatLog.DescribeDegree(check.Degree)}, {effect}.";
            encounter.Log.Add(summary, "Aid: " + CombatLog.DescribeCheck(check, "DC"));
            encounter.Log.Float(ally, bonus > 0 ? $"Aided {bonus:+0}" : bonus < 0 ? "Hindered" : "No help");
            return new ActionOutcome(summary);
        }

        /// <summary>What the ally gets, by the helper's result and proficiency rank with the check.</summary>
        public static int Bonus(DegreeOfSuccess degree, ProficiencyRank rank)
        {
            switch (degree)
            {
                case DegreeOfSuccess.CriticalSuccess:
                    return rank == ProficiencyRank.Legendary ? 4 : rank == ProficiencyRank.Master ? 3 : 2;
                case DegreeOfSuccess.Success:
                    return 1;
                case DegreeOfSuccess.CriticalFailure:
                    return -1;
                default:
                    return 0;
            }
        }

        private static CombatWeapon Weapon(Combatant actor) => actor.HeldWeapons.FirstOrDefault() ?? actor.Weapons.FirstOrDefault();
    }
}
