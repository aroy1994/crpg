using System.Collections.Generic;

namespace Crpg.Rules.Statistics
{
    public enum ProficiencyRank
    {
        Untrained = 0,
        Trained = 1,
        Expert = 2,
        Master = 3,
        Legendary = 4,
    }

    public static class Proficiency
    {
        /// <summary>
        /// Untrained adds nothing (not even level); each trained rank adds level plus 2 per rank,
        /// so trained/expert/master/legendary are level + 2/4/6/8.
        /// </summary>
        public static int Bonus(ProficiencyRank rank, int level)
        {
            return rank == ProficiencyRank.Untrained ? 0 : level + (2 * (int)rank);
        }

        public static string Name(ProficiencyRank rank)
        {
            return rank.ToString().ToLowerInvariant();
        }
    }

    /// <summary>
    /// A character's rank in each proficiency, keyed by proficiency key (see <see cref="ProficiencyKeys"/>
    /// and statistic IDs). Anything not listed is untrained. Which ranks a character has comes from data.
    /// </summary>
    public sealed class ProficiencyTable
    {
        private readonly Dictionary<string, ProficiencyRank> _ranks = new Dictionary<string, ProficiencyRank>();

        public ProficiencyRank this[string key]
        {
            get => _ranks.TryGetValue(key, out var rank) ? rank : ProficiencyRank.Untrained;
            set => _ranks[key] = value;
        }

        /// <summary>Raises the rank to at least <paramref name="rank"/>; never lowers it.</summary>
        public void RaiseTo(string key, ProficiencyRank rank)
        {
            if (rank > this[key])
            {
                _ranks[key] = rank;
            }
        }

        public IReadOnlyDictionary<string, ProficiencyRank> All => _ranks;
    }

    /// <summary>Proficiency keys for things that aren't a single statistic: armor and weapon categories, spellcasting.</summary>
    public static class ProficiencyKeys
    {
        public const string Unarmored = "armor.unarmored";
        public const string LightArmor = "armor.light";
        public const string MediumArmor = "armor.medium";
        public const string HeavyArmor = "armor.heavy";

        public const string UnarmedAttacks = "weapon.unarmed";
        public const string SimpleWeapons = "weapon.simple";
        public const string MartialWeapons = "weapon.martial";
        public const string AdvancedWeapons = "weapon.advanced";

        /// <summary>The favored weapon of the character's saint (clerics). Ranks only for now; see the backlog.</summary>
        public const string DeityFavoredWeapon = "weapon.deity-favored";

        /// <summary>Simple and martial weapons (and unarmed attacks) in a weapon group the character chose (fighters).</summary>
        public const string ChosenGroupWeapons = "weapon.chosen-group";

        /// <summary>Advanced weapons in that chosen group.</summary>
        public const string ChosenGroupAdvancedWeapons = "weapon.chosen-group.advanced";

        /// <summary>Shared by spell attack and spell DC.</summary>
        public const string Spellcasting = "spellcasting";
    }
}
