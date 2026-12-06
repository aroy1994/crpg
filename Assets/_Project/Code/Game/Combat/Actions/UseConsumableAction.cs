using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Spells;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>
    /// Using a consumable on yourself that works through another system: a potion that gives a spell's effect
    /// (Invisibility Potion) or an item that leaves a lingering area around you (Smoke Ball). Drawing it is folded into
    /// the activation, like the other quick-use items here.
    /// </summary>
    public sealed class UseConsumableAction : ICombatAction
    {
        public UseConsumableAction(ConsumableData item)
        {
            Item = item;
        }

        public ConsumableData Item { get; }

        public string Id => "action.use-item:" + Item.Id;

        public string Name => Item.Name;

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public static bool Handles(ConsumableData item) => item.CastsSpell != null || item.Zone != null;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => int.TryParse(Item.Activation, out var actions) ? actions : 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return actor.Pack.Count(Item.Id) <= 0 ? $"No {Item.Name} left." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            actor.Pack.Use(Item.Id);
            var summary = $"{actor.Name} uses a {Item.Name}.";
            if (Item.CastsSpell != null && encounter.Registry != null && encounter.Registry.TryGet<SpellData>(Item.CastsSpell, out var spell))
            {
                var option = new SpellCastOption(SpellSourceKind.Cantrip, spell, Item.CastsSpellRank) { Label = Item.Name };
                SpellResolver.Affect(encounter, actor, option, new[] { actor }, summary);
            }
            else if (Item.Zone != null)
            {
                var asSpell = new SpellData { Id = Item.Id, Name = Item.Name, Rank = 1, Effect = new SpellEffectData { Zone = Item.Zone } };
                var area = new SpellArea(AreaShape.Burst, Item.ZoneBurstFeet, actor.Position, actor.Position);
                SpellZones.Place(encounter, actor, new SpellCastOption(SpellSourceKind.Cantrip, asSpell, 1), area, Item.ZoneRounds);
                encounter.Log.Add(summary);
            }
            else
            {
                encounter.Log.Add(summary);
            }

            encounter.Log.Float(actor, Item.Name);
            return new ActionOutcome(summary);
        }
    }
}
