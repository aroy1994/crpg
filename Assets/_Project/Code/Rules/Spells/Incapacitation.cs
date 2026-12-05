using Crpg.Rules.Checks;

namespace Crpg.Rules.Spells
{
    /// <summary>
    /// The incapacitation trait (Player Core): a creature of more than twice the spell's rank gets one degree better
    /// on its check against the spell, and the caster's check against it is one degree worse. For effects that
    /// aren't spells, the comparison is the creature's level against the effect's level instead.
    /// </summary>
    public static class Incapacitation
    {
        public static bool ResistsSpell(int creatureLevel, int spellRank) => creatureLevel > 2 * spellRank;

        public static bool ResistsEffect(int creatureLevel, int effectLevel) => creatureLevel > effectLevel;

        /// <summary>The creature's own save result against an incapacitation spell.</summary>
        public static DegreeOfSuccess AdjustSave(DegreeOfSuccess save, int creatureLevel, int spellRank)
        {
            return ResistsSpell(creatureLevel, spellRank) ? DegreeOfSuccessRules.Improve(save) : save;
        }

        /// <summary>The caster's check (a spell attack, say) against a creature, for an incapacitation spell.</summary>
        public static DegreeOfSuccess AdjustCasterCheck(DegreeOfSuccess check, int creatureLevel, int spellRank)
        {
            return ResistsSpell(creatureLevel, spellRank) ? DegreeOfSuccessRules.Worsen(check) : check;
        }
    }
}
