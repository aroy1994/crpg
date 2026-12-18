using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Reactions;
using Crpg.Rules.Checks;
using Crpg.Rules.Creatures;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// HH-4: the level-1 class moves of the Player Core 2 classes the data can't express: the monk's Flurry of Blows
    /// and Powerful Fist, the swashbuckler's panache, precise strike and Confident Finisher, the investigator's Devise
    /// a Stratagem and Strategic Strike, and the alchemist's Quick Alchemy vial bomb. Numbers from Player Core 2.
    /// </summary>
    public static class ClassMoves
    {
        public const string PowerfulFist = "feature.monk.powerful-fist";
        public const string FlurryOfBlows = "feature.monk.flurry-of-blows";
        public const string Panache = "feature.swashbuckler.panache";
        public const string PreciseStrike = "feature.swashbuckler.precise-strike";
        public const string ConfidentFinisher = "feature.swashbuckler.confident-finisher";
        public const string Braggart = "subclass.swashbuckler.braggart";
        public const string Gymnast = "subclass.swashbuckler.gymnast";
        public const string DeviseAStratagem = "feature.investigator.devise-a-stratagem";
        public const string StrategicStrike = "feature.investigator.strategic-strike";
        public const string QuickAlchemy = "feature.alchemist.quick-alchemy";
        public const string VersatileVials = "resource.versatile-vial";
        public const string Bomber = "subclass.alchemist.bomber";

        /// <summary>Set by a finisher: no more attack actions this turn (cleared with the turn's uses).</summary>
        public const string FinishedThisTurn = "finisher.used";

        /// <summary>The fist's die with Powerful Fist (1d6 instead of 1d4).</summary>
        public const int PowerfulFistSides = 6;

        /// <summary>Precise strike: 2 at 1st, +1 at 5th, 9th, 13th and 17th (finishers: that many d6).</summary>
        public static int PreciseStrikeAmount(int level) => 2 + (level >= 17 ? 4 : level >= 13 ? 3 : level >= 9 ? 2 : level >= 5 ? 1 : 0);

        /// <summary>Strategic Strike: 1d6 at 1st, one more die at 5th, 9th, 13th and 17th.</summary>
        public static int StrategicStrikeDice(int level) => 1 + (level >= 17 ? 4 : level >= 13 ? 3 : level >= 9 ? 2 : level >= 5 ? 1 : 0);

        // ---- Monk ----

        public static CombatWeapon WithPowerfulFist(CombatWeapon weapon)
        {
            return new CombatWeapon(weapon.Id, weapon.Profile.WithDamageDice(new DiceExpression(weapon.Profile.DamageDice.Count, PowerfulFistSides)), null, 0, 0, reachFeet: weapon.ReachFeet, hands: weapon.Hands);
        }

        // ---- Swashbuckler ----

        /// <summary>
        /// A bravado action was rolled: success gives panache; a failure (not a critical failure) gives it until the end
        /// of the swashbuckler's next turn.
        /// </summary>
        public static void OnBravado(Encounter encounter, Combatant actor, string style, DegreeOfSuccess degree)
        {
            if (!actor.Features.Contains(Panache) || !actor.SubclassIds.Contains(style))
            {
                return;
            }

            if (degree.IsSuccess())
            {
                actor.Panache = true;
                actor.PanacheEndsAfterRound = null;
            }
            else if (degree == DegreeOfSuccess.Failure && !actor.Panache)
            {
                actor.Panache = true;
                actor.PanacheEndsAfterRound = encounter.Round + 1;
            }
            else
            {
                return;
            }

            encounter.Log.Float(actor, "Panache!");
        }

        /// <summary>Called as a combatant's turn ends: panache from a failed bravado lapses after its next turn.</summary>
        public static void OnTurnEnded(Encounter encounter, Combatant actor)
        {
            if (actor.Panache && actor.PanacheEndsAfterRound is int last && encounter.Round >= last)
            {
                actor.Panache = false;
                actor.PanacheEndsAfterRound = null;
            }
        }

        public static bool PreciseWeapon(CombatWeapon weapon)
        {
            return !weapon.IsRanged && (weapon.IsAgile || weapon.Profile.IsFinesse || weapon.Profile.ProficiencyKey == ProficiencyKeys.UnarmedAttacks);
        }

        /// <summary>Precise strike's flat precision damage on an ordinary Strike while the swashbuckler has panache.</summary>
        public static int PreciseStrikeFlat(Combatant actor, CombatWeapon weapon, bool finisher)
        {
            return !finisher && actor.Panache && actor.Features.Contains(PreciseStrike) && PreciseWeapon(weapon) ? PreciseStrikeAmount(actor.Creature.Level) : 0;
        }

        // ---- Investigator ----

        public static bool HasStratagemAgainst(Encounter encounter, Combatant actor, Combatant foe)
        {
            return actor.StratagemTarget == foe && actor.StratagemRoll > 0 && actor.StratagemRound == encounter.Round;
        }

        /// <summary>Melee, unarmed and thrown Strikes need agile or finesse to use Intelligence; other ranged weapons always can.</summary>
        public static bool StratagemWeapon(CombatWeapon weapon)
        {
            var thrown = weapon.Profile.Traits.Any(t => t.StartsWith("trait.thrown", StringComparison.Ordinal));
            return (weapon.IsRanged && !thrown) || weapon.IsAgile || weapon.Profile.IsFinesse;
        }

        /// <summary>Intelligence in place of Strength or Dexterity, as the difference (only when it's better).</summary>
        public static Modifier IntelligenceInstead(Combatant actor, CombatWeapon weapon)
        {
            if (!(actor.Creature is Character character))
            {
                return null;
            }

            var str = character.Attributes[CoreAttribute.Strength];
            var dex = character.Attributes[CoreAttribute.Dexterity];
            var used = weapon.IsRanged ? dex : weapon.Profile.IsFinesse ? Math.Max(str, dex) : str;
            var delta = character.Attributes[CoreAttribute.Intelligence] - used;
            return delta > 0 ? new Modifier("Devise a Stratagem (Intelligence)", delta, ModifierType.Untyped) : null;
        }
    }

    /// <summary>Flurry of Blows (monk): 1 action, flourish; two unarmed Strikes, each with the multiple attack penalty as usual.</summary>
    public sealed class FlurryOfBlowsAction : ICombatAction
    {
        public string Id => "action.flurry-of-blows";

        public string Name => "Flurry of Blows";

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        private static CombatWeapon Fist(Combatant actor) => actor.Weapons.FirstOrDefault(w => w.Profile.ProficiencyKey == ProficiencyKeys.UnarmedAttacks && !w.IsRanged);

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (actor.UsedFlourish)
            {
                return "Only one flourish per turn.";
            }

            var fist = Fist(actor);
            return fist == null ? "No unarmed attack." : new StrikeAction(fist).WhyNot(encounter, actor, target);
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            actor.UsedFlourish = true;
            var fist = Fist(actor);
            encounter.Log.Float(actor, Name);
            ActionOutcome last = null;
            for (var i = 0; i < 2 && !target.Creature.IsRemoved && encounter.IsActive; i++)
            {
                last = new StrikeAction(fist).Execute(encounter, actor, target);
            }

            return last ?? new ActionOutcome(Name);
        }
    }

    /// <summary>
    /// Confident Finisher (swashbuckler): 1 action, finisher; needs panache. A Strike with precise strike's dice; on a
    /// failure (not a critical failure) the foe still takes half the precise strike dice. Panache is spent, and no
    /// attack action may follow this turn.
    /// </summary>
    public sealed class ConfidentFinisherAction : StrikeAction
    {
        public ConfidentFinisherAction(CombatWeapon weapon)
            : base(weapon)
        {
        }

        public override string Id => "action.confident-finisher:" + Weapon.Id;

        public override string Name => "Confident Finisher";

        public override string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (!actor.Panache)
            {
                return "Needs panache.";
            }

            return ClassMoves.PreciseWeapon(Weapon) ? base.WhyNot(encounter, actor, target) : "Needs an agile or finesse melee weapon, or an unarmed attack.";
        }

        public override bool IsFinisher => true;

        protected override void AfterStrike(Encounter encounter, Combatant actor, Combatant foe, StrikeResult result)
        {
            actor.Panache = false;
            actor.PanacheEndsAfterRound = null;
            actor.TurnUses.Add(ClassMoves.FinishedThisTurn);
            if (result.Degree == DegreeOfSuccess.Failure && !foe.IsRemoved && !foe.Creature.Defenses.IsImmuneToPrecision)
            {
                var roll = new DiceExpression(ClassMoves.PreciseStrikeAmount(actor.Creature.Level), 6).Roll(encounter.Roller);
                var half = roll.Total / 2;
                var damage = new DamageRollResult(new[] { new DamageAmount(Weapon.Profile.DamageType, half, half) }, new[] { roll }, ModifierBreakdown.Empty, false);
                var taken = foe.Creature.TakeDamage(damage);
                encounter.Log.Add($"{foe.Name} still takes {half} damage from the finisher.", CombatLog.DescribeDamage(damage, 0, taken));
            }
        }
    }

    /// <summary>
    /// Devise a Stratagem (investigator): 1 action, once a round. Roll a d20 now against a foe you can see; your first
    /// Strike against it this round uses that roll (fortune) and may add Intelligence.
    /// </summary>
    public sealed class DeviseAStratagemAction : ICombatAction
    {
        public string Id => "action.devise-a-stratagem";

        public string Name => "Devise a Stratagem";

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var foe = target.Creature;
            if (foe == null || !actor.IsFoeOf(foe) || foe.IsRemoved)
            {
                return "Pick an enemy.";
            }

            if (encounter.IsUnseenBy(actor, foe))
            {
                return "You need to see it.";
            }

            return actor.StratagemRound == encounter.Round ? "Once a round." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var roll = new DiceExpression(1, 20).Roll(encounter.Roller).Total;
            actor.StratagemTarget = target.Creature;
            actor.StratagemRoll = roll;
            actor.StratagemRound = encounter.Round;
            var summary = $"{actor.Name} devises a stratagem against {target.Creature.Name} (rolled {roll}).";
            encounter.Log.Add(summary);
            encounter.Log.Float(actor, Name);
            return new ActionOutcome(summary);
        }
    }

    /// <summary>
    /// Quick Alchemy (alchemist) for a quick vial, then the throw: 2 actions in all (Quick Alchemy 1, Strike 1). Spends a
    /// versatile vial; the vial is a lesser bomb (1d6 acid, 1 splash), and a bomber may make it cold, electricity or fire.
    /// </summary>
    public sealed class VialBombAction : BombStrikeAction
    {
        public VialBombAction(ConsumableData vial, Combatant thrower)
            : base(vial, thrower)
        {
        }

        public override string Id => "action.quick-vial:" + Item.Id;

        public override string Name => $"Quick Alchemy: {Item.Name}";

        public static ConsumableData Vial(string damageType)
        {
            var name = damageType == DamageTypes.Acid ? "acid vial" : damageType + " vial";
            return new ConsumableData
            {
                Id = "item.versatile-vial-" + damageType,
                Name = "Versatile " + name,
                Traits = new List<string> { "trait.alchemical", "trait.bomb", "trait.consumable", "trait.splash" },
                Bomb = new BombData { Damage = "1d6", DamageType = damageType, Splash = 1, RangeIncrementFeet = 20 },
            };
        }

        public override string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return ResourcePools.Left(actor, ClassMoves.VersatileVials) <= 0 ? "No versatile vials left." : BaseWhyNot(encounter, actor, target);
        }

        protected override void OnUse(Combatant actor)
        {
            ResourcePools.Spend(actor, ClassMoves.VersatileVials);
        }
    }
}
