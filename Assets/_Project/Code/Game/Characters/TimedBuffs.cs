using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Creatures;
using Crpg.Rules.Modifiers;

namespace Crpg.Game.Characters
{
    /// <summary>One elixir's effect on a character, with when it ends (in party-clock seconds).</summary>
    public sealed class TimedBuff
    {
        public TimedBuff(ConsumableData item, long endsAtSecond)
        {
            Item = item;
            EndsAtSecond = endsAtSecond;
            Modifiers = item.Elixir.Modifiers.Select(m => m.ToModifier(item.Name)).ToList();
        }

        public ConsumableData Item { get; }

        public long EndsAtSecond { get; }

        public IReadOnlyList<Modifier> Modifiers { get; }
    }

    /// <summary>
    /// The elixirs working on a character: their modifiers sit in the character's constant modifiers, plus a status
    /// bonus to Speed. Drinking the same elixir again restarts it rather than stacking (same-type bonuses don't stack
    /// anyway). Re-attached when the character is rebuilt (an equipment change).
    /// </summary>
    public sealed class TimedBuffs
    {
        private readonly List<TimedBuff> _active = new List<TimedBuff>();
        private Character _character;

        public TimedBuffs(Character character)
        {
            _character = character;
            _character.AfflictionSaveModifiers = AfflictionSaveModifiers;
        }

        /// <summary>A-4: the best sight an elixir gives now ("darkvision"), or null.</summary>
        public string Vision => _active.Select(b => b.Item.Elixir.Vision).Where(v => v != null).OrderByDescending(v => v == "darkvision").FirstOrDefault();

        /// <summary>A-4: save rules from the elixirs working now (Antidote, Antiplague).</summary>
        public IEnumerable<Crpg.Data.SaveRuleData> SaveRules => _active.SelectMany(b => b.Item.Elixir.SaveRules);

        /// <summary>A-4: an elixir's bonus to saves against a poison or disease (the best of each type counts).</summary>
        private IEnumerable<Modifier> AfflictionSaveModifiers(Crpg.Rules.Afflictions.AfflictionKind kind)
        {
            var trait = "trait." + kind.ToString().ToLowerInvariant();
            return SaveRules.Where(r => r.Bonus != 0 && r.Traits.Contains(trait))
                .Select(r => new Modifier(Prefix + "against " + kind.ToString().ToLowerInvariant(), r.Bonus, Crpg.Game.Combat.SaveTraits.ModifierTypeOf(r.BonusType)));
        }

        public IReadOnlyList<TimedBuff> Active => _active;

        /// <summary>The best status bonus to Speed from the elixirs working now.</summary>
        public int SpeedBonus => _active.Select(b => b.Item.Elixir.SpeedBonus).DefaultIfEmpty(0).Max();

        /// <summary>Starts an elixir: its bonuses now, temporary HP, and any damage it deals the drinker. Returns a line for the log.</summary>
        public string Drink(ConsumableData item, long nowSecond)
        {
            var elixir = item.Elixir;
            _active.RemoveAll(b => b.Item.Id == item.Id);
            _active.Add(new TimedBuff(item, nowSecond + (elixir.DurationMinutes * 60L)));
            if (elixir.TemporaryHitPoints > 0)
            {
                _character.GainTemporaryHitPoints(elixir.TemporaryHitPoints);
            }

            var hurt = elixir.DamagePerLevel * _character.Level;
            if (hurt > 0)
            {
                _character.TakeDamage(hurt);
            }

            Apply();
            return hurt > 0 ? $"{item.Name} takes hold ({hurt} damage as it does)." : $"{item.Name} takes hold for {elixir.DurationMinutes} min.";
        }

        /// <summary>Puts back an elixir from a save: its bonuses only (temporary HP and damage were saved with the character).</summary>
        public void Restore(ConsumableData item, long endsAtSecond)
        {
            _active.RemoveAll(b => b.Item.Id == item.Id);
            _active.Add(new TimedBuff(item, endsAtSecond));
            Apply();
        }

        /// <summary>
        /// FF-4: a saint's blessing (a status bonus): it replaces any other blessing working on the character (blessings
        /// don't stack with each other), and lasts until <paramref name="endsAtSecond"/>.
        /// </summary>
        public void Bless(ConsumableData blessing, long endsAtSecond, string blessingPrefix)
        {
            _active.RemoveAll(b => b.Item.Id.StartsWith(blessingPrefix));
            _active.Add(new TimedBuff(blessing, endsAtSecond));
            Apply();
        }

        /// <summary>
        /// FF-5: a comfort (well fed, well rested): it replaces itself, and grants temporary HP by level if it has them
        /// (the higher of those and any temporary HP already held, as temporary HP never stack).
        /// </summary>
        public void Comfort(ConsumableData comfort, long endsAtSecond)
        {
            _active.RemoveAll(b => b.Item.Id == comfort.Id);
            _active.Add(new TimedBuff(comfort, endsAtSecond));
            var temporary = comfort.Elixir.TemporaryHitPointsPerLevel * _character.Level;
            if (temporary > 0)
            {
                _character.GainTemporaryHitPoints(temporary);
            }

            Apply();
        }

        public bool Has(string itemId) => _active.Any(b => b.Item.Id == itemId);

        /// <summary>FF-4: a rest ends what lasts "until your next rest". Returns the ones that ended.</summary>
        public IReadOnlyList<TimedBuff> EndAtRest()
        {
            var ended = _active.Where(b => b.Item.Elixir.EndsOnRest).ToList();
            foreach (var buff in ended)
            {
                _active.Remove(buff);
            }

            if (ended.Count > 0)
            {
                Apply();
            }

            return ended;
        }

        /// <summary>Ends elixirs whose time is up. Returns the ones that ended.</summary>
        public IReadOnlyList<TimedBuff> Expire(long nowSecond)
        {
            var ended = _active.Where(b => b.EndsAtSecond <= nowSecond).ToList();
            if (ended.Count == 0)
            {
                return ended;
            }

            foreach (var buff in ended)
            {
                _active.Remove(buff);
                if (buff.Item.Elixir.TemporaryHitPoints > 0)
                {
                    _character.RemoveTemporaryHitPoints();
                }
            }

            Apply();
            return ended;
        }

        /// <summary>Ends every elixir at once (a fresh start).</summary>
        public void Clear()
        {
            _active.Clear();
            Apply();
        }

        /// <summary>Points at a rebuilt character and puts the active bonuses on it.</summary>
        public void Attach(Character character)
        {
            _character = character;
            _character.AfflictionSaveModifiers = AfflictionSaveModifiers;
            Apply();
        }

        private void Apply()
        {
            _character.ConstantModifiers.RemoveAll(m => m.Source.StartsWith(Prefix));
            foreach (var buff in _active)
            {
                _character.ConstantModifiers.AddRange(buff.Modifiers.Select(m => new Modifier(Prefix + m.Source, m.Value, m.Type, m.Targets)));
            }

            // Status bonuses to Speed don't stack: the best one counts.
            _character.StatusSpeedBonus = SpeedBonus;
        }

        // Marks the modifiers this class owns, so it can take them off again without touching feat or rune modifiers.
        private const string Prefix = "elixir: ";
    }
}
