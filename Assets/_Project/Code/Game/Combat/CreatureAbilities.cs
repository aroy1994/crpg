using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Spells;
using Crpg.Rules.Dice;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// A stat-block creature's abilities in a fight: what's structured in its data (auras, active abilities, spells,
    /// reactions, actions per turn) plus what it has used up so far.
    /// </summary>
    public sealed class CreatureAbilities
    {
        public CreatureAbilities(Combatant owner, CreatureData data, ContentRegistry registry)
        {
            Owner = owner;
            Data = data;
            Registry = registry;
            ActionsPerTurn = data.Abilities.Where(a => a.ActionsPerTurn != null).Select(a => DiceExpression.Parse(a.ActionsPerTurn)).FirstOrDefault();
            PreyPrecision = data.Abilities.Where(a => a.PreyPrecisionDice != null).Select(a => DiceExpression.Parse(a.PreyPrecisionDice)).FirstOrDefault();
            foreach (var entry in data.Spellcasting)
            {
                foreach (var listed in entry.Spells)
                {
                    if (registry != null && registry.TryGet<SpellData>(listed.Spell, out var spell))
                    {
                        _spells.Add(new CreatureSpellUse(spell, listed.Rank, spell.IsCantrip || listed.Uses == 0 ? -1 : listed.Uses, listed.SelfOnly));
                    }
                }
            }

            foreach (var ability in data.Abilities.Where(a => a.Activity?.Kind == CreatureActivityData.Effect && a.Activity.Use != null))
            {
                _abilitySpells[ability] = AsSpell(data, ability);
            }
        }

        // ---------- spells ----------

        /// <summary>One spell in a creature's list and how many casts it has left (−1: at will).</summary>
        public sealed class CreatureSpellUse
        {
            public CreatureSpellUse(SpellData spell, int rank, int usesLeft, bool selfOnly)
            {
                Spell = spell;
                Rank = rank;
                UsesLeft = usesLeft;
                SelfOnly = selfOnly;
            }

            public SpellData Spell { get; }

            public int Rank { get; }

            public int UsesLeft { get; set; }

            public bool SelfOnly { get; }
        }

        private readonly List<CreatureSpellUse> _spells = new List<CreatureSpellUse>();
        private readonly Dictionary<AbilityData, SpellData> _abilitySpells = new Dictionary<AbilityData, SpellData>();

        public IReadOnlyList<CreatureSpellUse> Spells => _spells;

        /// <summary>The spells it can still cast.</summary>
        public IEnumerable<SpellCastOption> CastOptions()
        {
            return _spells.Where(s => s.UsesLeft != 0).Select(s => new SpellCastOption(SpellSourceKind.Creature, s.Spell, s.Rank) { Source = s });
        }

        /// <summary>Its active abilities that resolve like spells, usable this round.</summary>
        public IEnumerable<SpellCastOption> AbilityOptions(int round)
        {
            return _abilitySpells.Where(kv => CanUse(kv.Key, round))
                .Select(kv => new SpellCastOption(SpellSourceKind.Ability, kv.Value, kv.Value.Rank) { Source = kv.Key, Dc = kv.Key.Activity.Use.Dc > 0 ? kv.Key.Activity.Use.Dc : (int?)null });
        }

        /// <summary>Spends a creature spell or ability use; returns the rank it's cast at.</summary>
        public int Spend(SpellCastOption option, int round)
        {
            switch (option.Source)
            {
                case CreatureSpellUse use when use.UsesLeft > 0:
                    use.UsesLeft--;
                    break;
                case AbilityData ability:
                    MarkUsed(ability, round);
                    break;
            }

            return option.Rank;
        }

        /// <summary>
        /// An active ability as a spell the resolver can run: its own name, traits, area and effect, at a rank of half the
        /// creature's level (rounded up) for incapacitation.
        /// </summary>
        public static SpellData AsSpell(CreatureData creature, AbilityData ability)
        {
            var use = ability.Activity?.Use ?? ability.OnDeath ?? ability.Aura?.Save;
            var actions = int.TryParse(ability.Actions, out var n) ? n : 1;
            return new SpellData
            {
                Id = $"ability.{creature.Id}.{ability.Name}",
                Name = ability.Name,
                Description = ability.Description,
                Traits = ability.Traits.ToList(),
                Rank = System.Math.Max(1, (creature.Level + 1) / 2),
                CastActions = new List<int> { actions },
                Defense = use.Defense,
                Area = use.Area,
                RangeFeet = use.RangeFeet > 0 ? use.RangeFeet : (int?)null,
                DurationSeconds = use.DurationRounds > 0 ? use.DurationRounds * Crpg.Game.Combat.Spells.SpellResolver.SecondsPerRound : (int?)null,
                Effect = use.Effect,
            };
        }

        public Combatant Owner { get; }

        public CreatureData Data { get; }

        /// <summary>For looking up spells (null in tests that don't need them).</summary>
        public ContentRegistry Registry { get; }

        /// <summary>Rolled each turn for how many actions it gets (Sloth), or null for the usual 3.</summary>
        public DiceExpression ActionsPerTurn { get; }

        /// <summary>Extra precision damage against its prey, first hit each round (Precision Edge).</summary>
        public DiceExpression PreyPrecision { get; }

        /// <summary>The creature it's hunting (Hunt Prey), or null.</summary>
        public Combatant Prey { get; set; }

        /// <summary>Its last Strike that hit: the target, the Strike's name, the round and the actions left after it (for Grab).</summary>
        public (Combatant Target, string Weapon, int Round, int ActionsLeft)? LastHit { get; set; }

        /// <summary>The round it last hit its prey (Precision Edge works on the first hit each round).</summary>
        public int PreyHitRound { get; set; } = -1;

        /// <summary>Abilities with an aura.</summary>
        public IEnumerable<AbilityData> Auras => Data.Abilities.Where(a => a.Aura != null);

        /// <summary>Auras switched on by their action (Piteous Moan) this fight.</summary>
        public ISet<AbilityData> AurasOn { get; } = new HashSet<AbilityData>();

        /// <summary>An aura works while the creature can act, from the start unless an action turns it on.</summary>
        public bool AuraActive(AbilityData ability)
        {
            return ability.Aura != null && Owner.CanFight && (ability.Actions == null || ability.Activity?.Kind != CreatureActivityData.AuraOn || AurasOn.Contains(ability));
        }

        /// <summary>Its death effect has gone off (once).</summary>
        public bool DeathTriggered { get; set; }

        /// <summary>It has taken damage this fight (Zealous Frenzy needs that).</summary>
        public bool Damaged => Owner.Creature.HitPoints < Owner.Creature.MaxHitPoints;

        private readonly Dictionary<AbilityData, int> _lastUsedRound = new Dictionary<AbilityData, int>();

        public bool CanUse(AbilityData ability, int round)
        {
            var activity = ability.Activity;
            if (activity == null)
            {
                return false;
            }

            if (activity.AfterDamaged && !Damaged)
            {
                return false;
            }

            if (!_lastUsedRound.TryGetValue(ability, out var last))
            {
                return true;
            }

            // "Once per minute" and "once per day" both mean once a fight here (fights rarely pass 10 rounds).
            return activity.Frequency == CreatureActivityData.PerRound ? last != round : activity.Frequency == null;
        }

        public void MarkUsed(AbilityData ability, int round) => _lastUsedRound[ability] = round;

        public AbilityData WithReaction(string key) => Data.Abilities.FirstOrDefault(a => a.Reaction == key);
    }
}
