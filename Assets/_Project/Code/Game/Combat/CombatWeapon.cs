using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Creatures;

namespace Crpg.Game.Combat
{
    /// <summary>A weapon (or stat-block Strike) as combat needs it: the engine profile plus reach, range, reload and deadly.</summary>
    public sealed class CombatWeapon
    {
        public const string DeadlyTraitPrefix = "trait.deadly-d";
        public const string FatalTraitPrefix = "trait.fatal-d";
        public const string ReachTrait = "trait.reach";
        public const string ForcefulTrait = "trait.forceful";
        public const string BackstabberTrait = "trait.backstabber";
        public const string SweepTrait = "trait.sweep";
        public const string PropulsiveTrait = "trait.propulsive";
        public const int ReachTraitFeet = 10;
        public const int DefaultReachFeet = 5;

        public CombatWeapon(string id, WeaponProfile profile, int? rangeIncrementFeet, int reload = 0, int deadlyDieSides = 0, int reachFeet = DefaultReachFeet, int hands = 1)
        {
            Hands = hands;
            Id = id;
            Profile = profile;
            RangeIncrementFeet = rangeIncrementFeet;
            Reload = reload;
            DeadlyDieSides = deadlyDieSides;
            ReachFeet = reachFeet;
        }

        public string Id { get; }

        /// <summary>Hands needed to wield it (1 or 2).</summary>
        public int Hands { get; }

        public string Name => Profile.Name;

        public WeaponProfile Profile { get; }

        /// <summary>Null for melee weapons.</summary>
        public int? RangeIncrementFeet { get; }

        public bool IsRanged => RangeIncrementFeet.HasValue;

        public int ReachFeet { get; }

        /// <summary>Actions needed to reload after each shot (crossbow 1, bow 0).</summary>
        public int Reload { get; }

        /// <summary>Die size added on a critical hit (deadly d10 = 10); 0 if the weapon isn't deadly.</summary>
        public int DeadlyDieSides { get; }

        /// <summary>An affliction every hit carries (a creature's venomous bite), or null.</summary>
        public Rules.Afflictions.AfflictionDefinition Affliction { get; set; }

        /// <summary>An injury poison coating the weapon until its next Strike that isn't a plain miss, or null.</summary>
        public Rules.Afflictions.AfflictionDefinition Coating { get; set; }

        public bool IsAgile => Profile.IsAgile;

        /// <summary>No potency rune and no magical trait: incorporeal creatures resist it doubly.</summary>
        public bool IsNonMagical => Profile.ItemBonus == 0 && !Profile.Traits.Contains(MagicalTrait);

        public const string MagicalTrait = "trait.magical";

        /// <summary>Damage types it may deal instead of its own (Phantom Touch: spirit).</summary>
        public IReadOnlyList<string> AlternateDamageTypes { get; set; } = new List<string>();

        /// <summary>The stat-block Strike this weapon came from (riders: extra damage, on-hit effects), or null.</summary>
        public Crpg.Data.StrikeData Strike { get; set; }

        public bool IsFinesse => Profile.IsFinesse;

        /// <summary>Sneak attack works with agile or finesse melee weapons and with ranged weapons.</summary>
        public bool AllowsSneakAttack => IsRanged || IsAgile || IsFinesse;

        /// <summary>Weapons with reload start loaded; firing empties them.</summary>
        public bool Loaded { get; set; } = true;

        /// <summary>The ammunition item each shot uses (arrows, bolts...), or null.</summary>
        public string AmmunitionId { get; private set; }

        public int WeaponDieSides => Profile.DamageDice.Sides;

        /// <summary>HH-1: Player Core fatal dX: on a critical hit the damage dice become dX and one more dX is added (0: not fatal).</summary>
        public int FatalDieSides => SidesAfter(FatalTraitPrefix);

        public bool HasTrait(string trait) => Profile.Traits.Contains(trait);

        private int SidesAfter(string prefix)
        {
            var trait = Profile.Traits.FirstOrDefault(t => t.StartsWith(prefix, System.StringComparison.Ordinal));
            return trait != null && int.TryParse(trait.Substring(prefix.Length), out var sides) ? sides : 0;
        }

        public static CombatWeapon From(WeaponData data)
        {
            // HH-1 (G13): a reach weapon attacks foes up to 10 feet away (Player Core, reach trait).
            var reach = data.Traits != null && data.Traits.Contains(ReachTrait) && data.RangeFeet == null ? ReachTraitFeet : DefaultReachFeet;
            return new CombatWeapon(data.Id, data.ToWeaponProfile(), data.RangeFeet, data.Reload ?? 0, DeadlySides(data.Traits), reachFeet: reach, hands: data.Hands)
            {
                AmmunitionId = data.Ammunition,
            };
        }

        public static CombatWeapon From(StrikeData strike)
        {
            var range = strike.Ranged ? strike.RangeFeet ?? DefaultReachFeet : (int?)null;
            return new CombatWeapon("strike." + strike.Name, strike.ToWeaponProfile(), range, 0, DeadlySides(strike.Traits), reachFeet: strike.ReachFeet ?? DefaultReachFeet)
            {
                Affliction = Rules.Afflictions.AfflictionCatalog.Find(strike.Affliction),
                Strike = strike,
                AlternateDamageTypes = strike.AlternateDamageTypes,
            };
        }

        private static int DeadlySides(IEnumerable<string> traits)
        {
            var deadly = traits?.FirstOrDefault(t => t.StartsWith(DeadlyTraitPrefix));
            return deadly != null && int.TryParse(deadly.Substring(DeadlyTraitPrefix.Length), out var sides) ? sides : 0;
        }
    }
}
