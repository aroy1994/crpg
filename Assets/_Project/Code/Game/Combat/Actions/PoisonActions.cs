using System.Linq;
using Crpg.Data;
using Crpg.Rules.Afflictions;
using Crpg.Rules.Checks;
using Crpg.Rules.Damage;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>
    /// Afflictions delivered by Strikes: a creature's venomous Strike ("plus giant centipede venom") exposes whoever it
    /// hits, and an injury poison coating a weapon exposes the target of its first Strike that hits and deals piercing or
    /// slashing damage (GM Core, Injury). A miss keeps the coating; a critical miss, or a hit without piercing or slashing
    /// damage, wastes it.
    /// </summary>
    public static class StrikeAfflictions
    {
        public static void AfterStrike(Encounter encounter, CombatWeapon weapon, Combatant foe, DegreeOfSuccess degree, DamageRollResult damage)
        {
            if (degree.IsSuccess() && weapon.Affliction != null && !foe.IsRemoved)
            {
                Expose(encounter, foe, weapon.Affliction);
            }

            var coating = weapon.Coating;
            if (coating == null || degree == DegreeOfSuccess.Failure)
            {
                return;
            }

            weapon.Coating = null;
            var cuts = damage != null && damage.Amounts.Any(a => a.Amount > 0 && (a.Type == DamageTypes.Piercing || a.Type == DamageTypes.Slashing));
            if (degree.IsSuccess() && cuts && !foe.IsRemoved)
            {
                Expose(encounter, foe, coating);
            }
            else
            {
                encounter.Log.Add($"The {coating.Name} on the {weapon.Name} is wasted.");
            }
        }

        /// <summary>Exposes a combatant to an affliction (its initial save), unless it's immune.</summary>
        public static void Expose(Encounter encounter, Combatant who, AfflictionDefinition affliction, int? dc = null)
        {
            if (IsImmune(who, affliction))
            {
                encounter.Log.Add($"{who.Name} is immune to {affliction.Name}.");
                return;
            }

            encounter.Log.Add(who.Creature.Afflictions.Expose(affliction, encounter.Roller, dc));
        }

        /// <summary>Immunity to the affliction's kind ("poison", "disease", "curse") or to the affliction itself.</summary>
        public static bool IsImmune(Combatant who, AfflictionDefinition affliction)
        {
            var immunities = who.Creature.Defenses.Immunities;
            return immunities.Contains(affliction.Kind.ToString().ToLowerInvariant()) || immunities.Contains(affliction.Id);
        }
    }

    /// <summary>Apply an injury poison to a held piercing or slashing weapon (2 actions, manipulate). Only one coating at a time.</summary>
    public sealed class ApplyPoisonAction : ICombatAction, ITraitedAction
    {
        public const string InjuryTraitId = "trait.injury";

        public ApplyPoisonAction(ConsumableData item)
        {
            Item = item;
        }

        public ConsumableData Item { get; }

        public string Id => "action.apply-poison:" + Item.Id;

        public string Name => "Apply " + Item.Name;

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public bool IsAttack => false;

        public bool IsManipulate => true;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 2;

        /// <summary>Injury poisons that name an affliction the engine knows.</summary>
        public static bool IsInjuryPoison(ConsumableData item)
        {
            return item.Affliction != null && item.Traits.Contains(InjuryTraitId) && AfflictionCatalog.Find(item.Affliction) != null;
        }

        /// <summary>The weapon a poison goes on: the first held weapon that deals piercing or slashing damage, melee first.</summary>
        public static CombatWeapon WeaponFor(Combatant actor)
        {
            return actor.Weapons.OrderBy(w => w.IsRanged)
                .FirstOrDefault(w => w.Profile.DamageType == DamageTypes.Piercing || w.Profile.DamageType == DamageTypes.Slashing);
        }

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (actor.Pack.Count(Item.Id) <= 0)
            {
                return $"No {Item.Name} left.";
            }

            var weapon = WeaponFor(actor);
            if (weapon == null)
            {
                return "Needs a piercing or slashing weapon.";
            }

            return weapon.Coating != null ? $"The {weapon.Name} is already poisoned." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var weapon = WeaponFor(actor);
            actor.Pack.Use(Item.Id);
            weapon.Coating = AfflictionCatalog.Find(Item.Affliction);
            var summary = $"{actor.Name} coats the {weapon.Name} with {Item.Name}.";
            encounter.Log.Add(summary);
            return new ActionOutcome(summary);
        }
    }
}
