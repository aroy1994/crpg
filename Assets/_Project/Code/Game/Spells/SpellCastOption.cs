using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Spells
{
    public enum SpellSourceKind
    {
        /// <summary>At will, auto-heightened.</summary>
        Cantrip,

        /// <summary>A prepared caster's slot (spent when cast).</summary>
        PreparedSlot,

        /// <summary>One of a spontaneous caster's slots of the cast rank.</summary>
        SpontaneousSlot,

        /// <summary>Costs 1 Focus Point, auto-heightened.</summary>
        Focus,

        /// <summary>A scroll's spell at the scroll's rank; the scroll is used up.</summary>
        Scroll,

        /// <summary>A wand's spell at the wand's rank, once a day.</summary>
        Wand,

        /// <summary>A staff the caster prepared today: charges equal to the spell's rank (cantrips are free).</summary>
        Staff,

        /// <summary>A stat-block creature's spell: so many uses a day, or at will.</summary>
        Creature,

        /// <summary>A stat-block creature's active ability, resolved like a spell with its own DC.</summary>
        Ability,
    }

    /// <summary>One way to cast a spell: which spell, at what rank, and what it spends.</summary>
    public sealed class SpellCastOption
    {
        public SpellCastOption(SpellSourceKind kind, SpellData spell, int rank)
        {
            Kind = kind;
            Spell = spell;
            Rank = rank;
        }

        public SpellSourceKind Kind { get; }

        public SpellData Spell { get; }

        /// <summary>The rank it is cast at (heightened when above the spell's own rank).</summary>
        public int Rank { get; }

        /// <summary>The save result to use instead of rolling (Channel Smite: an automatic failure).</summary>
        public Rules.Checks.DegreeOfSuccess? ForcedDegree { get; set; }

        /// <summary>A fixed DC for this casting (a creature ability's own DC) instead of the caster's spell DC.</summary>
        public int? Dc { get; set; }

        /// <summary>The creature spell or ability it spends (stat-block creatures), or null.</summary>
        public object Source { get; set; }

        /// <summary>Prepared slots: which slot.</summary>
        public int SlotIndex { get; set; } = -1;

        /// <summary>The kind of extra slot ("divine font", "curriculum"), if any.</summary>
        public string Label { get; set; }

        /// <summary>False when the slot is spent or the focus pool is empty (shown greyed out).</summary>
        public bool Usable { get; set; } = true;

        public bool IsHeightened => !Spell.IsCantrip && !Spell.IsFocus && Rank > Spell.Rank;

        /// <summary>The scroll, wand or staff it comes from (null for the caster's own spells).</summary>
        public Inventory.InventoryItem Item { get; set; }

        /// <summary>Spellshapes applied to this casting (Reach Spell, Widen Spell, a wand of widening), by <see cref="SpellshapeIds"/>.</summary>
        public List<string> Spellshapes { get; } = new List<string>();

        /// <summary>The same casting at another rank (a prepared slot can hold a lower-rank spell, cast at the slot's rank).</summary>
        public SpellCastOption WithRank(int rank)
        {
            if (rank == Rank)
            {
                return this;
            }

            var copy = new SpellCastOption(Kind, Spell, rank) { SlotIndex = SlotIndex, Label = Label, Usable = Usable, Item = Item, Charges = Charges, Dc = Dc, Source = Source };
            copy.Spellshapes.AddRange(Spellshapes);
            return copy;
        }

        /// <summary>The same casting with one more spellshape (each one costs an extra action).</summary>
        public SpellCastOption WithSpellshape(string shape)
        {
            var copy = new SpellCastOption(Kind, Spell, Rank) { SlotIndex = SlotIndex, Label = Label, Usable = Usable, Item = Item, Charges = Charges, Dc = Dc, Source = Source };
            copy.Spellshapes.AddRange(Spellshapes);
            copy.Spellshapes.Add(shape);
            return copy;
        }

        /// <summary>Staff charges this casting spends.</summary>
        public int Charges { get; set; }
    }

    /// <summary>A Spell Blending trade: two slots of a rank for one up to 2 ranks higher, or one slot for two cantrips (ToRank 0).</summary>
    public sealed class SpellBlend
    {
        public int FromRank { get; set; }

        public int ToRank { get; set; }
    }

    /// <summary>What a prepared caster puts in their slots (by slot order), remembered as the next day's default.</summary>
    public sealed class SpellPreparation
    {
        public List<string> Cantrips { get; set; } = new List<string>();

        public List<string> Slots { get; set; } = new List<string>();

        public List<SpellBlend> Blends { get; set; } = new List<SpellBlend>();

        public SpellPreparation Clone() => new SpellPreparation
        {
            Cantrips = Cantrips.ToList(),
            Slots = Slots.ToList(),
            Blends = Blends.Select(b => new SpellBlend { FromRank = b.FromRank, ToRank = b.ToRank }).ToList(),
        };
    }

    /// <summary>What a spellcaster has prepared and spent today, as saves store it.</summary>
    public sealed class SpellcasterState
    {
        public SpellPreparation Preparation { get; set; }

        /// <summary>A preparation chosen after casting, waiting for the next rest.</summary>
        public SpellPreparation Planned { get; set; }

        /// <summary>Indexes of expended prepared slots.</summary>
        public List<int> Expended { get; set; } = new List<int>();

        /// <summary>Spontaneous slots used, by rank.</summary>
        public Dictionary<int, int> Used { get; set; } = new Dictionary<int, int>();

        public int FocusSpent { get; set; }
    }

    /// <summary>Spell IDs the rules name directly (a divine font holds only these).</summary>
    public static class SpellIds
    {
        public const string Heal = "spell.heal";
        public const string Harm = "spell.harm";
    }

    /// <summary>Arcane theses whose rules the engine applies.</summary>
    public static class WizardTheses
    {
        public const string SpellBlending = "subclass.wizard.spell-blending";
        public const string SpellSubstitution = "subclass.wizard.spell-substitution";
        public const string StaffNexus = "subclass.wizard.staff-nexus";
        public const string ExperimentalSpellshaping = "subclass.wizard.experimental-spellshaping";
    }
}
