using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// HH-1 (G3): an animal companion type (Player Core): the young companion's stat block before its level is added.
    /// The engine works out AC, saves, Perception, attacks and HP from these and the master's level.
    /// </summary>
    public sealed class AnimalCompanionData : ContentItem
    {
        public const string IdPrefix = "animal-companion.";

        /// <summary>"small", "medium" or "large".</summary>
        public string Size { get; set; } = "small";

        /// <summary>The type's own HP (added to 6 + Con per level).</summary>
        public int HitPoints { get; set; }

        /// <summary>Attribute modifiers by name ("strength": 3...).</summary>
        public Dictionary<string, int> Attributes { get; set; } = new Dictionary<string, int>();

        public int Speed { get; set; } = 25;

        /// <summary>Other movement ("fly": 60, "swim": 25).</summary>
        public Dictionary<string, int> OtherSpeeds { get; set; } = new Dictionary<string, int>();

        public List<string> Senses { get; set; } = new List<string>();

        /// <summary>Unarmed attacks: name, damage die ("1d8"), damage type and traits (agile, finesse).</summary>
        public List<CompanionAttackData> Attacks { get; set; } = new List<CompanionAttackData>();

        /// <summary>The skill it's trained in besides Acrobatics and Athletics.</summary>
        public string Skill { get; set; }

        /// <summary>What its Support action gives the master (text until supports are built).</summary>
        public string SupportBenefit { get; set; }

        /// <summary>Its advanced maneuver's name (for a later mature or nimble companion).</summary>
        public string AdvancedManeuver { get; set; }

        /// <summary>Only some masters may pick it (the arboreal sapling: leaf order); empty for anyone.</summary>
        public List<string> RequiresFeature { get; set; } = new List<string>();

        /// <summary>
        /// MQ-13: the figure it wears in a fight, as "set/name" ("meshy-animals/wolf": the Meshy animal prefab of that
        /// name). Empty: it borrows a smaller copy of its master's figure, as a summoned creature does.
        /// </summary>
        public string Model { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            if (HitPoints <= 0)
            {
                yield return "hitPoints must be above 0";
            }

            if (Attacks.Count == 0)
            {
                yield return "needs at least one attack";
            }

            foreach (var name in new[] { "strength", "dexterity", "constitution", "intelligence", "wisdom", "charisma" })
            {
                if (!Attributes.ContainsKey(name))
                {
                    yield return "attributes needs " + name;
                }
            }

            foreach (var attack in Attacks.Where(a => string.IsNullOrEmpty(a.Damage) || string.IsNullOrEmpty(a.DamageType)))
            {
                yield return $"attack {attack.Name} needs damage and damageType";
            }
        }
    }

    public sealed class CompanionAttackData
    {
        public string Name { get; set; }

        /// <summary>The die only ("1d8"); the engine adds Strength.</summary>
        public string Damage { get; set; }

        public string DamageType { get; set; }

        public List<string> Traits { get; set; } = new List<string>();
    }
}
