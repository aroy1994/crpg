using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Spells;

namespace Crpg.Game.Combat.Spells
{
    /// <summary>
    /// Cast a Spell (Player Core) with one particular slot, cantrip or focus spell, using a set number of actions (a
    /// variable-action spell such as Heal gets one of these per action count).
    /// </summary>
    public sealed class CastSpellAction : ICombatAction
    {
        public CastSpellAction(SpellCastOption option, int actions)
        {
            Option = option;
            Actions = actions;
        }

        public SpellCastOption Option { get; }

        public SpellData Spell => Option.Spell;

        public int Actions { get; }

        public string Id => $"action.cast:{Spell.Id}:{Option.Kind}:{Option.Rank}:{Option.SlotIndex}:{Option.Item?.GetHashCode()}:{Actions}:{string.Join("+", Option.Spellshapes)}";

        public string Name => (Spell.CastActions.Count > 1 ? $"{Spell.Name} ({Actions})" : Spell.Name)
            + string.Concat(Option.Spellshapes.Select(s => $" +{Spellshapes.Name(s)}"));

        public SpellNumbers Numbers => SpellNumbers.For(Option, Actions);

        /// <summary>The engine can run this spell's effect (others are listed but can't be cast in combat yet).</summary>
        public bool IsSupported => Spell.Effect != null && Spell.CastActions.Count > 0;

        /// <summary>BB-7: a working reaction spell: listed, but it goes off by itself on its trigger and is never cast from the bar.</summary>
        public bool IsReaction => Spell.Effect?.Reaction != null;

        /// <summary>Why a listed spell can't be picked from the bar.</summary>
        public string UnsupportedReason => IsReaction
            ? $"{Spell.Name} is a reaction: it's cast by itself when its trigger happens."
            : $"{Spell.Name} can't be cast in combat yet.";

        public ActionTargetKind TargetKind
        {
            get
            {
                var numbers = Numbers;
                var effect = Spell.Effect ?? new SpellEffectData();
                if (effect.Summon != null)
                {
                    return ActionTargetKind.Ground; // where the summoned creature appears
                }

                if (numbers.Area != null && SpellArea.TryParseShape(numbers.Area.Shape, out var shape))
                {
                    return shape == AreaShape.Emanation ? ActionTargetKind.None : ActionTargetKind.Ground;
                }

                if (effect.Target == SpellEffectData.Self || (effect.Narrative && Spell.Targets == null))
                {
                    return ActionTargetKind.None;
                }

                return effect.Target == SpellEffectData.Enemy || (effect.Target == SpellEffectData.Creature && effect.Damage.Count > 0 && effect.Healing == null && effect.HealingBonus == 0) ? ActionTargetKind.Enemy : ActionTargetKind.Ally;
            }
        }

        /// <summary>The spell's own actions plus one for each spellshape.</summary>
        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => Actions + Option.Spellshapes.Count;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (!IsSupported)
            {
                return UnsupportedReason;
            }

            if ((actor.Caster == null && actor.Abilities == null) || !Option.Usable)
            {
                return Option.Kind == SpellSourceKind.Focus ? "No Focus Points left." : "That slot is spent.";
            }

            // HH-3: one hex and one composition a turn (Player Core, hex and composition traits).
            foreach (var (trait, reason) in OncePerTurnTraits)
            {
                if (Spell.Traits.Contains(trait) && actor.TurnUses.Contains(trait))
                {
                    return reason;
                }
            }

            var numbers = Numbers;
            var range = SpellResolver.RangeFeet(Spell, numbers);
            switch (TargetKind)
            {
                case ActionTargetKind.Ground:
                    if (target.Point == null && target.Creature == null)
                    {
                        return "Choose where to aim.";
                    }

                    var aim = target.Point ?? target.Creature.Position;
                    var shape = numbers.Area != null && SpellArea.TryParseShape(numbers.Area.Shape, out var s) ? s : AreaShape.Burst;
                    if (shape == AreaShape.Burst && Movement.GroundPoint.Distance(actor.Position, aim) > range + CombatGeometry.ToleranceFeet)
                    {
                        return $"Out of range ({range} ft).";
                    }

                    return null;
                case ActionTargetKind.Enemy:
                case ActionTargetKind.Ally:
                    var creature = target.Creature;
                    if (creature == null || creature.IsRemoved)
                    {
                        return "Choose a target.";
                    }

                    if (!SpellResolver.Fits(Spell.Effect, actor, creature, area: false))
                    {
                        return "Not a valid target for this spell.";
                    }

                    return creature != actor && !CombatGeometry.InReach(actor, creature, range) ? $"Out of range ({(range <= SpellResolver.TouchReachFeet ? "touch" : range + " ft")})." : null;
                default:
                    return null;
            }
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            foreach (var (trait, _) in OncePerTurnTraits.Where(t => Spell.Traits.Contains(t.Trait)))
            {
                actor.TurnUses.Add(trait);
            }

            return SpellResolver.Cast(encounter, actor, Option, Actions, target);
        }

        public static readonly (string Trait, string Reason)[] OncePerTurnTraits =
        {
            ("trait.hex", "You've already cast a hex this turn."),
            ("trait.composition", "You've already cast a composition this turn."),
        };

        /// <summary>Who would be affected if cast at this target now (for the area preview).</summary>
        public IReadOnlyList<Combatant> Preview(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return SpellResolver.Targets(encounter, actor, Spell, Numbers, target).ToList();
        }

        /// <summary>
        /// Every cast this combatant can choose from, cheapest action count first (unsupported spells included, to show
        /// greyed out). With spellshapes chosen, each casting they fit gets them (those they don't fit stay plain).
        /// </summary>
        public static IReadOnlyList<CastSpellAction> For(Combatant combatant, IReadOnlyCollection<string> spellshapes = null)
        {
            var options = combatant.Caster?.CastOptions() ?? Enumerable.Empty<SpellCastOption>();
            if (combatant.Abilities != null)
            {
                options = options.Concat(combatant.Abilities.CastOptions());
            }

            return options
                .SelectMany(o => (o.Spell.CastActions.Count == 0 ? new List<int> { 0 } : o.Spell.CastActions).Select(a => new CastSpellAction(Shape(o, a, spellshapes), a)))
                .ToList();
        }

        private static SpellCastOption Shape(SpellCastOption option, int actions, IReadOnlyCollection<string> spellshapes)
        {
            foreach (var shape in spellshapes ?? (IReadOnlyCollection<string>)new string[0])
            {
                if (!option.Spellshapes.Contains(shape) && Spellshapes.Fits(option.Spell, SpellNumbers.For(option, actions), shape))
                {
                    option = option.WithSpellshape(shape);
                }
            }

            return option;
        }
    }

    /// <summary>Sustain (Player Core): 1 action to keep one of your sustained spells going until the end of your next turn.</summary>
    public sealed class SustainSpellAction : ICombatAction
    {
        public SustainSpellAction(ActiveSpell spell)
        {
            Spell = spell;
        }

        public ActiveSpell Spell { get; }

        public string Id => "action.sustain:" + Spell.Spell.Id;

        public string Name => "Sustain " + Spell.Spell.Name;

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return Spell.IsOver ? $"{Spell.Spell.Name} has ended." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            foreach (var (_, effect) in Spell.Effects)
            {
                effect.Sustain(encounter);
            }

            var summary = $"{actor.Name} sustains {Spell.Spell.Name}.";
            encounter.Log.Add(summary);
            Ai.Minions.Sustained(encounter, actor, Spell.Spell.Id);
            return new ActionOutcome(summary);
        }

        public static IEnumerable<SustainSpellAction> For(Combatant combatant)
        {
            combatant.ActiveSpells.RemoveAll(s => s.IsOver);
            return combatant.ActiveSpells.Select(s => new SustainSpellAction(s));
        }
    }
}
