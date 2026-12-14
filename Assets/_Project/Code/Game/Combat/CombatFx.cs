using Crpg.Game.Combat.Spells;
using Crpg.Rules.Checks;

namespace Crpg.Game.Combat
{
    /// <summary>U-5: what a moment of combat looked like, for the game to show (a flash, a spark, a bolt, a burst).</summary>
    public enum CombatFxKind
    {
        /// <summary>A Strike resolved: hit, critical hit or miss (see <see cref="CombatFx.Degree"/>).</summary>
        Strike,

        /// <summary>A shield stopped some of a blow.</summary>
        ShieldBlock,

        /// <summary>A spell left its caster: a bolt toward <see cref="CombatFx.Target"/>, or an area at <see cref="CombatFx.Area"/>.</summary>
        SpellCast,

        /// <summary>A spell reached one creature (an impact, a heal).</summary>
        SpellHit,
    }

    /// <summary>
    /// U-5: one visual beat of combat. The rules write these alongside the log; Unity reads them to play effects. Nothing
    /// in the rules depends on them.
    /// </summary>
    public sealed class CombatFx
    {
        public CombatFx(CombatFxKind kind, Combatant source, Combatant target)
        {
            Kind = kind;
            Source = source;
            Target = target;
        }

        public CombatFxKind Kind { get; }

        public Combatant Source { get; }

        public Combatant Target { get; }

        public DegreeOfSuccess? Degree { get; set; }

        /// <summary>The damage type that landed (or, for a cast, the spell's main one); null for none.</summary>
        public string DamageType { get; set; }

        public int Amount { get; set; }

        /// <summary>True for a heal (shown in vitality's warm light).</summary>
        public bool Healing { get; set; }

        public bool Ranged { get; set; }

        /// <summary>Z-6: the weapon a Strike was made with, so the figure can swing, thrust or shoot to match; null for spells.</summary>
        public CombatWeapon Weapon { get; set; }

        /// <summary>A spell attack roll (the degree is the caster's), not a save (the degree is the target's).</summary>
        public bool IsAttack { get; set; }

        /// <summary>A blow worth a jolt: a critical hit, or a critically failed save that still did damage.</summary>
        public bool IsHeavy => Amount > 0 && (Kind == CombatFxKind.Strike || IsAttack ? IsCritical : Degree == DegreeOfSuccess.CriticalFailure);

        public string SpellId { get; set; }

        /// <summary>The spell's area, for an area spell (its shape, size, where it starts and where it's aimed).</summary>
        public SpellArea Area { get; set; }

        public bool IsCritical => Degree == DegreeOfSuccess.CriticalSuccess;

        public bool IsHit => Degree.HasValue && Degree.Value.IsSuccess();
    }
}
