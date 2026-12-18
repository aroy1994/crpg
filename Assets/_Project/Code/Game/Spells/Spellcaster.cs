using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Rules.Spells;

namespace Crpg.Game.Spells
{
    /// <summary>
    /// One character's spellcasting for the day, built from their class data and build: slots (prepared or
    /// spontaneous), cantrips, repertoire or spellbook, focus spells and the focus pool. Casting spends from here;
    /// daily preparations refresh it.
    /// </summary>
    public sealed class Spellcaster
    {
        private readonly ContentRegistry _registry;
        private readonly BuildData _build;
        private readonly List<SubclassData> _subclasses;
        private readonly SubclassVariantData _variant;
        private readonly SpellSlotRowData _row;
        private readonly List<string> _focusSpells;
        private readonly List<string> _extraCantripOnly = new List<string>();
        private readonly int _extraCantrips;
        private readonly List<string> _expansionCantrips = new List<string>();

        public Spellcaster(BuiltCharacter built, ContentRegistry registry)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _build = built?.Build ?? throw new ArgumentNullException(nameof(built));
            Level = _build.Level;
            Class = registry.Get<ClassData>(_build.ClassId);
            Casting = Class.Spellcasting;
            _subclasses = _build.SubclassIds.Select(registry.Get<SubclassData>).ToList();
            _variant = _subclasses.SelectMany(s => s.Variants).FirstOrDefault(v => v.Name == _build.SubclassVariant);
            Saint = _build.SaintId != null ? registry.Get<SaintData>(_build.SaintId) : null;
            Tradition = Casting == null ? null : Casting.Tradition ?? _variant?.Tradition ?? _subclasses.Select(s => s.Tradition).FirstOrDefault(t => t != null);

            _focusSpells = FocusSpellsFor(built).Distinct().ToList();
            var expansions = built.Feats.Select(id => registry.TryGet<FeatData>(id, out var f) ? f : null).Where(f => f != null && f.ExtraCantrips > 0).ToList();
            _extraCantrips = expansions.Sum(f => f.ExtraCantrips);
            _expansionCantrips = built.FeatChoices.Where(c => expansions.Any(f => f.Id == c.Feat)).SelectMany(c => c.Values).ToList();
            // HH-3: focus cantrips (compositions, hex cantrips) cost no Focus Points and add none to the pool.
            Focus = new FocusPool(Math.Min(FocusPool.Cap, _focusSpells.Count(id => !IsFocusCantrip(id))));
            if (Casting == null)
            {
                return;
            }

            _row = Casting.Slots.Single(r => r.Level == Level);
            HighestRank = Enumerable.Range(1, _row.Ranks.Count).LastOrDefault(r => _row.Ranks[r - 1] > 0);
            if (IsSpontaneous)
            {
                Slots = new SpontaneousSlots(_row.Ranks);
                Repertoire = BuildRepertoire();
            }
            else
            {
                Prepared = new PreparedSlots(BuildPreparedSlots(null, out _));
                Spellbook = Casting.Spellbook ? BuildSpellbook() : null;
                PreparedCantrips = Enumerable.Repeat<string>(null, CantripCount).ToList();
            }
        }

        public ClassData Class { get; }

        /// <summary>The class's casting rules, or null for a class that only has focus spells (or none).</summary>
        public SpellcastingData Casting { get; }

        public SaintData Saint { get; }

        public int Level { get; }

        public string Tradition { get; }

        public bool IsCaster => Casting != null;

        public bool IsSpontaneous => Casting?.Type == CastingType.Spontaneous;

        public bool IsPrepared => Casting?.Type == CastingType.Prepared;

        /// <summary>The highest rank of slot this character has (0 for none).</summary>
        public int HighestRank { get; }

        /// <summary>Cantrips and focus spells are cast at this rank.</summary>
        public int CantripRank => SpellRanks.AutoHeightened(Level);

        public FocusPool Focus { get; }

        public IReadOnlyList<string> FocusSpells => _focusSpells;

        // ---------- prepared casters ----------

        public PreparedSlots Prepared { get; private set; }

        /// <summary>The cantrips prepared today, one entry per cantrip slot (null = empty).</summary>
        public List<string> PreparedCantrips { get; private set; }

        /// <summary>A wizard's spellbook (null for casters without one).</summary>
        public IReadOnlyCollection<string> Spellbook { get; }

        /// <summary>The preparation last applied, kept as the next day's default.</summary>
        public SpellPreparation LastPreparation { get; private set; }

        /// <summary>A preparation chosen for the next daily preparations (null: the same as today's).</summary>
        public SpellPreparation Planned { get; private set; }

        /// <summary>What the next rest prepares.</summary>
        public SpellPreparation NextPreparation => Planned ?? LastPreparation ?? DefaultPreparation();

        /// <summary>
        /// Nothing prepared today has been spent yet. Changing preparations then just redoes this morning's
        /// preparations; after that, a new choice waits for the next rest.
        /// </summary>
        public bool UntouchedToday => (Prepared == null || Prepared.Slots.All(s => !s.Expended)) && Focus.Current == Focus.Max;

        /// <summary>
        /// The Prepare Spells screen's choice: applied at once while nothing has been spent today, otherwise kept for
        /// the next rest. Returns what couldn't be prepared, in words.
        /// </summary>
        public IReadOnlyList<string> ChoosePreparation(SpellPreparation preparation)
        {
            if (UntouchedToday)
            {
                return PrepareDaily(preparation);
            }

            Planned = preparation.Clone();
            return Array.Empty<string>();
        }

        /// <summary>The slots a preparation with these Spell Blending trades would have (for the Prepare Spells screen).</summary>
        public IReadOnlyList<PreparedSlot> SlotsWith(IEnumerable<SpellBlend> blends, out IReadOnlyList<string> problems)
        {
            // Building slots also records the curriculum cantrip slot, so put today's record back afterwards.
            var extra = _extraCantripOnly.ToList();
            var slots = BuildPreparedSlots(blends?.ToList() ?? new List<SpellBlend>(), out var found).ToList();
            _extraCantripOnly.Clear();
            _extraCantripOnly.AddRange(extra);
            problems = found;
            return slots;
        }

        public int CantripCount => (_row?.Cantrips ?? 0) + (IsPrepared ? _extraCantripOnly.Count + _extraCantrips : 0) + (LastPreparation?.Blends.Count(b => b.ToRank == 0) * 2 ?? 0);

        // ---------- spontaneous casters ----------

        public SpontaneousSlots Slots { get; }

        public Repertoire Repertoire { get; }

        // ---------- what can be cast ----------

        public SpellData Spell(string id) => _registry.Get<SpellData>(id);

        /// <summary>Everything the character carries (set by the party member), for scrolls, wands and staves.</summary>
        public Func<IEnumerable<InventoryItem>> Items { get; set; }

        /// <summary>Takes one used-up scroll out of the inventory (set by the party member).</summary>
        public Action<InventoryItem> UseUp { get; set; }

        /// <summary>
        /// In a fight, used-up scrolls are only counted here and leave the inventory when it ends (changing the
        /// inventory mid-fight would rebuild the character under its combatant).
        /// </summary>
        public bool InFight { get; set; }

        private readonly Dictionary<InventoryItem, int> _scrollsSpentInFight = new Dictionary<InventoryItem, int>();

        public IReadOnlyDictionary<InventoryItem, int> ScrollsSpentInFight => _scrollsSpentInFight;

        public int ScrollsSpent(InventoryItem item) => _scrollsSpentInFight.TryGetValue(item, out var n) ? n : 0;

        /// <summary>Ends the fight's bookkeeping and returns the scrolls it used up.</summary>
        public IReadOnlyList<KeyValuePair<InventoryItem, int>> EndFight()
        {
            var spent = _scrollsSpentInFight.ToList();
            _scrollsSpentInFight.Clear();
            InFight = false;
            return spent;
        }

        /// <summary>The staff this caster prepared at the last daily preparations (only they can use its charges).</summary>
        public InventoryItem PreparedStaff { get; set; }

        /// <summary>The spell is on this caster's tradition's list (what scrolls, wands and staves need).</summary>
        public bool OnSpellList(SpellData spell) => Tradition != null && spell.Traditions.Contains(Tradition);

        /// <summary>Every way to cast something right now, cantrips first, then by rank, then items.</summary>
        public IEnumerable<SpellCastOption> CastOptions() => OwnOptions().Concat(ItemCasting.Options(this));

        /// <summary>
        /// T-6: a cleric who has broken their saint's anathema loses divine font and cleric spellcasting until they
        /// atone (Player Core, Cleric: anathema). Null or false for everyone else.
        /// </summary>
        public Func<bool> CutOffFromSaint { get; set; }

        private IEnumerable<SpellCastOption> OwnOptions()
        {
            if (CutOffFromSaint?.Invoke() == true)
            {
                yield break;
            }

            foreach (var id in Cantrips())
            {
                yield return new SpellCastOption(SpellSourceKind.Cantrip, Spell(id), CantripRank);
            }

            foreach (var id in _focusSpells)
            {
                yield return IsFocusCantrip(id)
                    ? new SpellCastOption(SpellSourceKind.Cantrip, Spell(id), CantripRank)
                    : new SpellCastOption(SpellSourceKind.Focus, Spell(id), CantripRank) { Usable = Focus.CanSpend };
            }

            if (IsPrepared)
            {
                for (var i = 0; i < Prepared.Slots.Count; i++)
                {
                    var slot = Prepared.Slots[i];
                    if (slot.SpellId != null)
                    {
                        yield return new SpellCastOption(SpellSourceKind.PreparedSlot, Spell(slot.SpellId), slot.Rank) { SlotIndex = i, Usable = !slot.Expended, Label = slot.Label };
                    }
                }
            }
            else if (IsSpontaneous)
            {
                foreach (var spell in Repertoire.Spells.Select(Spell).Where(s => !s.IsCantrip).OrderBy(s => s.Rank).ThenBy(s => s.Name))
                {
                    for (var rank = spell.Rank; rank <= HighestRank; rank++)
                    {
                        if (Repertoire.CanCastAt(spell.Id, rank))
                        {
                            yield return new SpellCastOption(SpellSourceKind.SpontaneousSlot, spell, rank) { Usable = Slots.Remaining(rank) > 0 };
                        }
                    }
                }
            }
        }

        /// <summary>The cantrips this character can cast today.</summary>
        public IEnumerable<string> Cantrips()
        {
            if (IsSpontaneous)
            {
                return Repertoire.Spells.Where(id => Spell(id).IsCantrip);
            }

            return PreparedCantrips?.Where(c => c != null).Distinct() ?? Enumerable.Empty<string>();
        }

        /// <summary>Spends what the option costs (a slot or a Focus Point) and returns the rank the spell is cast at.</summary>
        public int Spend(SpellCastOption option)
        {
            if (!option.Usable)
            {
                throw new InvalidOperationException($"{option.Spell.Name} can't be cast right now.");
            }

            switch (option.Kind)
            {
                case SpellSourceKind.Focus:
                    Focus.Spend();
                    return option.Rank;
                case SpellSourceKind.PreparedSlot:
                    return Prepared.Expend(option.SlotIndex);
                case SpellSourceKind.SpontaneousSlot:
                    Slots.Spend(option.Rank);
                    return option.Rank;
                case SpellSourceKind.Scroll:
                    if (InFight)
                    {
                        _scrollsSpentInFight[option.Item] = ScrollsSpent(option.Item) + 1;
                    }
                    else
                    {
                        UseUp?.Invoke(option.Item);
                    }

                    return option.Rank;
                case SpellSourceKind.Wand:
                    option.Item.UsedToday = true;
                    return option.Rank;
                case SpellSourceKind.Staff:
                    option.Item.Charges -= option.Charges;
                    return option.Rank;
                default:
                    return option.Rank;
            }
        }

        /// <summary>Gives back what a cancelled cast spent.</summary>
        public void Refund(SpellCastOption option)
        {
            switch (option.Kind)
            {
                case SpellSourceKind.Focus:
                    Focus.Refocus();
                    break;
                case SpellSourceKind.PreparedSlot:
                    Prepared.Restore(option.SlotIndex);
                    break;
                case SpellSourceKind.SpontaneousSlot:
                    Slots.Restore(option.Rank);
                    break;
                case SpellSourceKind.Wand:
                    option.Item.UsedToday = false;
                    break;
                case SpellSourceKind.Staff:
                    option.Item.Charges += option.Charges;
                    break;
            }
        }

        // ---------- preparing ----------

        /// <summary>Spells a prepared caster may put in a slot of this rank (their own rank or lower), by name.</summary>
        public IEnumerable<SpellData> PreparableFor(PreparedSlot slot)
        {
            var only = slot.OnlySpells;
            return Preparable(cantrips: false).Where(s => s.Rank <= slot.Rank && (only == null || only.Contains(s.Id)));
        }

        /// <summary>Cantrips the caster may prepare in cantrip slot <paramref name="index"/>.</summary>
        public IEnumerable<SpellData> PreparableCantrips(int index)
        {
            var baseCount = CantripCount - _extraCantripOnly.Count;
            var only = index >= baseCount && index - baseCount < _extraCantripOnly.Count ? CurriculumSpells(0) : null;
            return Preparable(cantrips: true).Where(s => only == null || only.Contains(s.Id));
        }

        /// <summary>
        /// Z-3 (R5-17): the spells the Prepare Spells screen offers for a slot: what may go there, without the spells
        /// the engine can't cast yet. <see cref="PreparableFor"/> stays the rule for what is allowed, so a preparation
        /// from an older save still loads.
        /// </summary>
        public IEnumerable<SpellData> OfferedFor(PreparedSlot slot) => Characters.EngineSupport.Offered(PreparableFor(slot));

        /// <summary>Z-3 (R5-17): the cantrips the Prepare Spells screen offers for a cantrip slot (see <see cref="OfferedFor"/>).</summary>
        public IEnumerable<SpellData> OfferedCantrips(int index) => Characters.EngineSupport.Offered(PreparableCantrips(index));

        /// <summary>
        /// Daily preparations: slots and the focus pool refill, and the given spells go into the slots (with any
        /// Spell Blending trades). Returns what couldn't be prepared, in words; the rest is still applied.
        /// </summary>
        public IReadOnlyList<string> PrepareDaily(SpellPreparation preparation)
        {
            Planned = null;
            Focus.Refill();
            Slots?.Refresh();
            if (!IsPrepared)
            {
                return Array.Empty<string>();
            }

            var problems = new List<string>();
            var prep = preparation?.Clone() ?? new SpellPreparation();
            if (prep.Blends.Count > 0 && !HasThesis(WizardTheses.SpellBlending))
            {
                problems.Add("Only a wizard with the Spell Blending thesis can trade spell slots.");
                prep.Blends.Clear();
            }

            Prepared = new PreparedSlots(BuildPreparedSlots(prep.Blends, out var blendProblems));
            problems.AddRange(blendProblems);
            LastPreparation = prep;
            PreparedCantrips = Enumerable.Repeat<string>(null, CantripCount).ToList();
            for (var i = 0; i < PreparedCantrips.Count && i < prep.Cantrips.Count; i++)
            {
                var id = prep.Cantrips[i];
                if (id == null)
                {
                    continue;
                }

                if (PreparableCantrips(i).Any(s => s.Id == id))
                {
                    PreparedCantrips[i] = id;
                }
                else
                {
                    problems.Add($"{Name(id)} can't be prepared as a cantrip here.");
                }
            }

            for (var i = 0; i < Prepared.Slots.Count && i < prep.Slots.Count; i++)
            {
                var id = prep.Slots[i];
                if (id == null)
                {
                    continue;
                }

                var slot = Prepared.Slots[i];
                if (!PreparableFor(slot).Any(s => s.Id == id))
                {
                    problems.Add($"{Name(id)} can't be prepared in a rank {slot.Rank} {slot.Label ?? "slot"}.");
                    continue;
                }

                Prepared.Prepare(i, id, Spell(id).Rank);
            }

            return problems;
        }

        /// <summary>The Spell Substitution thesis: swap the spell in an unspent slot for another from the spellbook (10 minutes).</summary>
        public string Substitute(int slotIndex, string spellId)
        {
            if (!HasThesis(WizardTheses.SpellSubstitution))
            {
                return "Only a wizard with the Spell Substitution thesis can swap a prepared spell.";
            }

            var slot = Prepared.Slots[slotIndex];
            if (slot.Expended)
            {
                return "That slot has already been cast today.";
            }

            if (!PreparableFor(slot).Any(s => s.Id == spellId))
            {
                return $"{Name(spellId)} can't go in that slot.";
            }

            Prepared.Prepare(slotIndex, spellId, Spell(spellId).Rank);
            if (LastPreparation != null)
            {
                while (LastPreparation.Slots.Count <= slotIndex)
                {
                    LastPreparation.Slots.Add(null);
                }

                LastPreparation.Slots[slotIndex] = spellId;
            }

            return null;
        }

        public const int SubstitutionMinutes = 10;

        /// <summary>
        /// Takes over the day from the caster this one replaces (the character was rebuilt): same preparation, and
        /// the same slots and Focus Points already spent. A brand-new caster gets a default preparation.
        /// </summary>
        /// <summary>Today's spell state, for saves.</summary>
        public SpellcasterState Capture()
        {
            var state = new SpellcasterState
            {
                Preparation = LastPreparation?.Clone(),
                Planned = Planned?.Clone(),
                FocusSpent = Focus.Max - Focus.Current,
            };
            if (IsPrepared && Prepared != null)
            {
                for (var i = 0; i < Prepared.Slots.Count; i++)
                {
                    if (Prepared.Slots[i].Expended)
                    {
                        state.Expended.Add(i);
                    }
                }
            }
            else if (IsSpontaneous)
            {
                for (var rank = 1; rank <= SpellRanks.Max; rank++)
                {
                    if (Slots.Used(rank) > 0)
                    {
                        state.Used[rank] = Slots.Used(rank);
                    }
                }
            }

            return state;
        }

        /// <summary>Puts back a saved spell state: the same preparation, then what was spent. Spell IDs no longer loaded are dropped by preparing.</summary>
        public void Restore(SpellcasterState state)
        {
            PrepareDaily(state?.Preparation ?? DefaultPreparation());
            if (state == null)
            {
                return;
            }

            Planned = state.Planned?.Clone();
            Focus.Restore(Focus.Max - state.FocusSpent);
            if (IsPrepared && Prepared != null)
            {
                foreach (var index in state.Expended.Where(i => i >= 0 && i < Prepared.Slots.Count && Prepared.Slots[i].IsReady))
                {
                    Prepared.Expend(index);
                }
            }
            else if (IsSpontaneous)
            {
                foreach (var pair in state.Used)
                {
                    Slots.SetUsed(pair.Key, pair.Value);
                }
            }
        }

        public void CarryOver(Spellcaster old)
        {
            PrepareDaily(old?.LastPreparation ?? DefaultPreparation());
            if (old == null)
            {
                return;
            }

            Planned = old.Planned?.Clone();
            PreparedStaff = old.PreparedStaff;

            Focus.Restore(Focus.Max - (old.Focus.Max - old.Focus.Current));
            if (IsPrepared && old.IsPrepared)
            {
                for (var i = 0; i < Prepared.Slots.Count && i < old.Prepared.Slots.Count; i++)
                {
                    var was = old.Prepared.Slots[i];
                    if (was.Expended && Prepared.Slots[i].IsReady && Prepared.Slots[i].Rank == was.Rank)
                    {
                        Prepared.Expend(i);
                    }
                }
            }
            else if (IsSpontaneous && old.IsSpontaneous)
            {
                for (var rank = 1; rank <= SpellRanks.Max; rank++)
                {
                    Slots.SetUsed(rank, old.Slots.Used(rank));
                }
            }
        }

        public bool HasThesis(string subclassId) => _build.SubclassIds.Contains(subclassId);

        /// <summary>A sensible first preparation: the first spells that fit each slot, so a new caster isn't empty-handed.</summary>
        public SpellPreparation DefaultPreparation()
        {
            if (_build.Prepared != null)
            {
                return new SpellPreparation { Cantrips = _build.Prepared.Cantrips.ToList(), Slots = _build.Prepared.Slots.ToList() };
            }

            var prep = new SpellPreparation();
            for (var i = 0; i < CantripCount; i++)
            {
                prep.Cantrips.Add(PreparableCantrips(i).OrderByDescending(WorksInCombat).Select(s => s.Id).FirstOrDefault(id => !prep.Cantrips.Contains(id)));
            }

            foreach (var slot in Prepared?.Slots ?? (IReadOnlyList<PreparedSlot>)Array.Empty<PreparedSlot>())
            {
                var options = PreparableFor(slot).Where(s => s.Rank == slot.Rank || slot.OnlySpells != null).OrderByDescending(WorksInCombat).Select(s => s.Id).ToList();
                prep.Slots.Add(options.FirstOrDefault(id => !prep.Slots.Contains(id)) ?? options.FirstOrDefault());
            }

            return prep;
        }

        /// <summary>
        /// P-2 fix 11: spells the combat code can cast (they have an effect and a casting time) come first in a new
        /// caster's preparation, so a fresh character isn't handed spells that do nothing in a fight.
        /// </summary>
        public static bool WorksInCombat(SpellData spell) => spell.Effect != null && spell.CastActions.Count > 0;

        // ---------- building ----------

        private IEnumerable<SpellData> Preparable(bool cantrips)
        {
            IEnumerable<SpellData> spells;
            if (Spellbook != null)
            {
                spells = Spellbook.Select(Spell);
            }
            else
            {
                var granted = new HashSet<string>(Saint?.GrantedSpells.Select(g => g.Spell) ?? Enumerable.Empty<string>());
                spells = _registry.OfType<SpellData>().Where(s => !s.IsFocus
                    && ((s.Traditions.Contains(Tradition) && s.Rarity == "common") || granted.Contains(s.Id)));
            }

            return spells.Where(s => s.IsCantrip == cantrips).OrderBy(s => s.Rank).ThenBy(s => s.Name);
        }

        private List<PreparedSlot> BuildPreparedSlots(IReadOnlyList<SpellBlend> blends, out List<string> problems)
        {
            problems = new List<string>();
            _extraCantripOnly.Clear();
            var ordinary = new int[SpellRanks.Max + 1];
            for (var rank = 1; rank <= _row.Ranks.Count; rank++)
            {
                ordinary[rank] = _row.Ranks[rank - 1];
            }

            var bonus = new List<int>();
            foreach (var blend in blends ?? Array.Empty<SpellBlend>())
            {
                var problem = BlendProblem(blend, ordinary, bonus, blends);
                if (problem != null)
                {
                    problems.Add(problem);
                    continue;
                }

                ordinary[blend.FromRank] -= blend.ToRank == 0 ? 1 : 2;
                if (blend.ToRank > 0)
                {
                    bonus.Add(blend.ToRank);
                }
            }

            var slots = new List<PreparedSlot>();
            for (var rank = 1; rank <= SpellRanks.Max; rank++)
            {
                for (var n = 0; n < ordinary[rank]; n++)
                {
                    slots.Add(new PreparedSlot(rank));
                }
            }

            slots.AddRange(bonus.Select(r => new PreparedSlot(r, "blended slot")));
            foreach (var extra in ExtraSlotsInForce())
            {
                var ranks = extra.Rank == ExtraSlotData.Highest ? new[] { HighestRank }
                    : extra.Rank == ExtraSlotData.Each ? Enumerable.Range(1, HighestRank).ToArray()
                    : Array.Empty<int>();
                if (extra.Rank == ExtraSlotData.Cantrip)
                {
                    if (extra.Only != ExtraSlotData.FromCurriculum || CurriculumSpells(0).Count > 0)
                    {
                        _extraCantripOnly.AddRange(Enumerable.Repeat(extra.Name, extra.Count));
                    }

                    continue;
                }

                foreach (var rank in ranks.Where(r => r >= 1))
                {
                    var only = extra.Only == ExtraSlotData.FromFont ? FontSpells()
                        : extra.Only == ExtraSlotData.FromCurriculum ? CurriculumSpells(rank)
                        : null;
                    if (only != null && only.Count == 0)
                    {
                        continue; // e.g. unified magical theory has no curriculum, so no curriculum slots
                    }

                    for (var n = 0; n < extra.Count; n++)
                    {
                        slots.Add(new PreparedSlot(rank, extra.Name, only));
                    }
                }
            }

            return slots;
        }

        private string BlendProblem(SpellBlend blend, int[] ordinary, List<int> bonus, IReadOnlyList<SpellBlend> all)
        {
            if (blend.FromRank < 1 || blend.FromRank > HighestRank)
            {
                return $"Spell Blending: there are no rank {blend.FromRank} slots to trade.";
            }

            if (blend.ToRank == 0)
            {
                if (all.Count(b => b.ToRank == 0) > 1)
                {
                    return "Spell Blending: only one slot at a time can be traded for cantrips.";
                }

                return ordinary[blend.FromRank] < 1 ? $"Spell Blending: no rank {blend.FromRank} slot left to trade." : null;
            }

            if (ordinary[blend.FromRank] < 2)
            {
                return $"Spell Blending: a bonus slot takes two rank {blend.FromRank} slots.";
            }

            if (blend.ToRank <= blend.FromRank || blend.ToRank > blend.FromRank + 2 || blend.ToRank > HighestRank)
            {
                return $"Spell Blending: a bonus slot must be 1 or 2 ranks above the traded slots and a rank you can cast (up to {HighestRank}).";
            }

            return bonus.Contains(blend.ToRank) ? $"Spell Blending: you already have a rank {blend.ToRank} bonus slot." : null;
        }

        /// <summary>Each extra-slot entry in force at this level (a later entry with the same name and rank replaces an earlier one).</summary>
        private IEnumerable<ExtraSlotData> ExtraSlotsInForce()
        {
            return Casting.ExtraSlots.Where(e => e.Level <= Level).GroupBy(e => (e.Name, e.Rank)).Select(g => g.OrderBy(e => e.Level).Last());
        }

        private IReadOnlyCollection<string> FontSpells()
        {
            switch (Saint?.DivineFont)
            {
                case "heal":
                    return new[] { SpellIds.Heal };
                case "harm":
                    return new[] { SpellIds.Harm };
                case "either":
                    return new[] { SpellIds.Heal, SpellIds.Harm };
                default:
                    return Array.Empty<string>();
            }
        }

        /// <summary>The school curriculum's spells of one rank (0 = cantrips) that are in the spellbook.</summary>
        private IReadOnlyCollection<string> CurriculumSpells(int rank)
        {
            var curriculum = _subclasses.SelectMany(s => s.Curriculum).Where(c => c.Rank == rank).SelectMany(c => c.Spells);
            return curriculum.Where(id => Spellbook == null || Spellbook.Contains(id) || rank == 0).Distinct().ToList();
        }

        private IReadOnlyCollection<string> BuildSpellbook()
        {
            return new HashSet<string>(_build.Spells.Concat(_build.LevelUps.Where(l => l.Level <= Level).SelectMany(l => l.Spells)));
        }

        private Repertoire BuildRepertoire()
        {
            var repertoire = new Repertoire();
            foreach (var id in _build.Spells.Concat(_build.LevelUps.Where(l => l.Level <= Level).SelectMany(l => l.Spells)))
            {
                var spell = Spell(id);
                repertoire.Learn(id, spell.Rank, spell.Rank);
            }

            // Cantrip Expansion's picks.
            foreach (var id in _expansionCantrips)
            {
                repertoire.Learn(id, 0, 0);
            }

            // Sorcerous gifts: the bloodline's spells join the repertoire once the sorcerer can cast that rank.
            var gifts = _subclasses.SelectMany(s => s.GrantedSpells).Concat(_variant?.GrantedSpells ?? Enumerable.Empty<RankedSpellData>());
            foreach (var gift in gifts.Where(g => g.Rank <= HighestRank))
            {
                var spell = Spell(gift.Spell);
                repertoire.Learn(gift.Spell, spell.Rank, Math.Max(spell.Rank, gift.Rank));
            }

            if (Casting.SignatureSpellsFrom.HasValue && Level >= Casting.SignatureSpellsFrom.Value)
            {
                foreach (var id in _build.SignatureSpells.Where(repertoire.Knows))
                {
                    repertoire.Signature.Add(id);
                }
            }

            return repertoire;
        }

        private bool IsFocusCantrip(string id) => _registry.TryGet<SpellData>(id, out var spell) && spell.IsCantrip;

        private IEnumerable<string> FocusSpellsFor(BuiltCharacter built)
        {
            // HH-3: focus spells that class features give outright.
            foreach (var featureId in built.Character.Features)
            {
                if (_registry.TryGet<ClassFeatureData>(featureId, out var feature))
                {
                    foreach (var id in feature.FocusSpells)
                    {
                        yield return id;
                    }
                }
            }

            foreach (var subclass in _subclasses.Where(s => s.InitialFocusSpell != null))
            {
                yield return subclass.InitialFocusSpell;
            }

            foreach (var featId in built.Feats.Distinct())
            {
                var grant = _registry.Get<FeatData>(featId).FocusSpell;
                if (grant == null)
                {
                    continue;
                }

                if (grant.From == FocusSpellGrantData.FromSpell)
                {
                    yield return grant.Spell;
                    continue;
                }

                if (grant.From == FocusSpellGrantData.FromDomain)
                {
                    foreach (var domainId in built.ChosenFor(featId))
                    {
                        var domain = _registry.Get<DomainData>(domainId);
                        yield return grant.Which == FocusSpellGrantData.Initial ? domain.DomainSpell : domain.AdvancedDomainSpell;
                    }

                    continue;
                }

                foreach (var subclass in _subclasses)
                {
                    var id = grant.Which == FocusSpellGrantData.Advanced ? subclass.AdvancedFocusSpell
                        : grant.Which == FocusSpellGrantData.Greater ? subclass.GreaterFocusSpell
                        : subclass.InitialFocusSpell;
                    if (id != null)
                    {
                        yield return id;
                    }
                }
            }
        }

        private string Name(string id) => _registry.TryGet<SpellData>(id, out var s) ? s.Name : id;
    }
}
