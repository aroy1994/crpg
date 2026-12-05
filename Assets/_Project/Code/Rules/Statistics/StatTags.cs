namespace Crpg.Rules.Statistics
{
    /// <summary>
    /// Tags that describe a statistic. Modifiers target tags rather than specific statistics, so a condition
    /// like clumsy can say "Dexterity-based" once and reach AC, Reflex, Stealth and ranged attacks.
    /// </summary>
    public static class StatTags
    {
        /// <summary>A rolled check (attack, save, skill, Perception).</summary>
        public const string Check = "check";

        /// <summary>A fixed 10 + modifier value others roll against (AC, class DC, spell DC).</summary>
        public const string Dc = "dc";

        public const string ArmorClass = "ac";
        public const string Perception = "perception";

        /// <summary>Added to Perception when it's rolled for initiative.</summary>
        public const string Initiative = "initiative";
        public const string Save = "save";
        public const string Fortitude = "fortitude";
        public const string Reflex = "reflex";
        public const string Will = "will";
        public const string Skill = "skill";
        public const string Lore = "lore";
        public const string Attack = "attack";
        public const string MeleeAttack = "melee-attack";
        public const string RangedAttack = "ranged-attack";
        public const string SpellAttack = "spell-attack";
        public const string SpellDc = "spell-dc";
        public const string ClassDc = "class-dc";

        /// <summary>Damage rolls; used so penalties like enfeebled can reach Strength-based damage.</summary>
        public const string Damage = "damage";

        public const string StrengthBased = "str-based";
        public const string DexterityBased = "dex-based";

        /// <summary>Attack rolls made with Dexterity (quicksilver mutagen), as opposed to every Dexterity-based statistic (which includes AC).</summary>
        public const string DexterityBasedAttack = "dex-based-attack";
        public const string ConstitutionBased = "con-based";
        public const string IntelligenceBased = "int-based";
        public const string WisdomBased = "wis-based";
        public const string CharismaBased = "cha-based";

        /// <summary>The tag for attack rolls using an attribute, e.g. "dex-based" gives "dex-based-attack".</summary>
        public static string AttackWith(string attributeTag) => attributeTag + "-attack";
    }
}
