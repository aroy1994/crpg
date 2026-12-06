using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Exploration;
using Crpg.Game.Movement;
using Crpg.Game.Spells;

namespace Crpg.Game.Combat.Spells
{
    /// <summary>
    /// A spell area that stays after the casting (Grease, Mud Pit, Entangling Flora, Web, Mist, Darkness): difficult
    /// terrain, concealment, darkness, and a save for creatures caught in it. It lasts as long as the spell's effect on
    /// the caster (its duration, or while Sustained).
    /// </summary>
    public sealed class SpellZone
    {
        public SpellZone(Combatant caster, SpellCastOption option, SpellArea area, SpellZoneData data, CombatEffect holder)
        {
            Caster = caster;
            Option = option;
            Area = area;
            Data = data;
            Holder = holder;
        }

        public Combatant Caster { get; }

        public SpellCastOption Option { get; }

        public SpellArea Area { get; }

        public SpellZoneData Data { get; }

        /// <summary>The effect on the caster that times the zone; the zone ends with it.</summary>
        public CombatEffect Holder { get; }

        /// <summary>Creatures inside after the last check (to spot who entered).</summary>
        public HashSet<Combatant> Inside { get; } = new HashSet<Combatant>();

        public bool IsOver => !Caster.Effects.Contains(Holder);

        public bool Contains(Combatant creature) => !creature.IsRemoved && Area.Contains(creature.Position);

        public string Name => Option.Spell.Name;
    }

    /// <summary>Lingering spell areas in a fight: placing them, movement through them, and their saves.</summary>
    public static class SpellZones
    {
        /// <summary>Lays down the zone for a cast spell (called by the resolver once targets are handled).</summary>
        public static SpellZone Place(Encounter encounter, Combatant caster, SpellCastOption option, SpellArea area, int rounds)
        {
            var spell = option.Spell;
            var holder = new CombatEffect(spell.Name, CombatEffectKind.Zone, caster) { SpellId = spell.Id };
            if (spell.Sustained)
            {
                holder.UntilEndOfTurn(encounter, caster, next: true);
            }
            else
            {
                holder.ForRounds(caster, rounds);
            }

            encounter.AddEffect(caster, holder);
            var zone = new SpellZone(caster, option, area, spell.Effect.Zone, holder);
            encounter.Zones.Add(zone);
            encounter.Log.Add($"{spell.Name} covers the area.");

            foreach (var creature in encounter.Combatants.Where(zone.Contains).ToList())
            {
                zone.Inside.Add(creature);
                if (zone.Data.Triggers.Contains(SpellZoneData.OnCast))
                {
                    Trigger(encounter, zone, creature);
                }
            }

            return zone;
        }

        public static IEnumerable<SpellZone> Active(Encounter encounter)
        {
            encounter.Zones.RemoveAll(z => z.IsOver);
            return encounter.Zones;
        }

        /// <summary>
        /// Extra feet a walk costs through difficult terrain: the length of the straight line from start to end inside
        /// each difficult zone counts twice. Flying creatures ignore it.
        /// </summary>
        public static float DifficultExtraFeet(Encounter encounter, Combatant mover, GroundPoint from, GroundPoint to)
        {
            if (mover.Creature.FlySpeed > 0)
            {
                return 0f;
            }

            var extra = 0f;
            foreach (var zone in Active(encounter).Where(z => z.Data.Difficult))
            {
                extra += LengthInside(zone.Area, from, to);
            }

            return extra;
        }

        /// <summary>Approximate length of a segment inside an area, by sampling every foot.</summary>
        private static float LengthInside(SpellArea area, GroundPoint from, GroundPoint to)
        {
            var length = GroundPoint.Distance(from, to);
            var steps = System.Math.Max(1, (int)System.Math.Ceiling(length));
            var inside = 0;
            for (var i = 0; i < steps; i++)
            {
                var t = (i + 0.5f) / steps;
                if (area.Contains(new GroundPoint(from.X + (to.X - from.X) * t, from.Z + (to.Z - from.Z) * t)))
                {
                    inside++;
                }
            }

            return length * inside / steps;
        }

        /// <summary>
        /// The flat check zones put on targeting: mist conceals those inside (and those outside from those inside);
        /// darkness hides what's in it from eyes that need light.
        /// </summary>
        public static int TargetingDc(Encounter encounter, Combatant observer, Combatant target)
        {
            var dc = 0;
            foreach (var zone in Active(encounter))
            {
                var targetIn = zone.Contains(target);
                var observerIn = zone.Contains(observer);
                if (zone.Data.Concealing && (targetIn || observerIn))
                {
                    dc = System.Math.Max(dc, Encounter.ConcealedFlatCheckDc);
                }

                if (zone.Data.Darkness && (targetIn || observerIn))
                {
                    dc = System.Math.Max(dc, Lighting.FlatCheckDc(Lighting.Perceive(observer.Vision, LightLevel.Darkness)));
                }
            }

            return dc;
        }

        /// <summary>After any action: creatures that entered a zone (other than by a Step) roll its save.</summary>
        public static void AfterAction(Encounter encounter, Combatant actor, ICombatAction action)
        {
            foreach (var zone in Active(encounter).ToList())
            {
                foreach (var creature in encounter.Combatants.ToList())
                {
                    var now = zone.Contains(creature);
                    var was = zone.Inside.Contains(creature);
                    if (now && !was)
                    {
                        zone.Inside.Add(creature);
                        var stepped = creature == actor && action is StepAction;
                        if (zone.Data.Triggers.Contains(SpellZoneData.OnEnter) && !stepped)
                        {
                            Trigger(encounter, zone, creature);
                        }
                    }
                    else if (!now && was)
                    {
                        zone.Inside.Remove(creature);
                    }
                }
            }
        }

        /// <summary>At the start of a creature's turn inside a zone that acts then.</summary>
        public static void StartOfTurn(Encounter encounter, Combatant creature)
        {
            foreach (var zone in Active(encounter).Where(z => z.Data.Triggers.Contains(SpellZoneData.OnStartOfTurn) && z.Contains(creature)).ToList())
            {
                Trigger(encounter, zone, creature);
            }
        }

        private static void Trigger(Encounter encounter, SpellZone zone, Combatant creature)
        {
            if (zone.Data.Effect == null || creature.IsRemoved || (zone.Data.Effect.ExcludeSelf && creature == zone.Caster))
            {
                return;
            }

            var spell = new SpellData
            {
                Id = zone.Option.Spell.Id,
                Name = zone.Name,
                Rank = zone.Option.Rank,
                Traits = zone.Option.Spell.Traits,
                Defense = zone.Data.Defense,
                CastActions = new List<int> { 1 },
                DurationSeconds = zone.Option.Spell.DurationSeconds,
                Effect = zone.Data.Effect,
            };
            var option = new SpellCastOption(SpellSourceKind.Ability, spell, zone.Option.Rank) { Dc = zone.Option.Dc ?? zone.Caster.Creature.GetStatistic(Rules.Statistics.StandardStatistics.SpellDc).Dc };
            var before = creature.Effects.ToList();
            SpellResolver.Affect(encounter, zone.Caster, option, new[] { creature }, $"{creature.Name} is caught in the {zone.Name}");

            // "Until it leaves the area": what the zone did ends once the creature is out of it.
            if (zone.Data.WhileInside)
            {
                foreach (var effect in creature.Effects.Except(before))
                {
                    effect.StillApplies = c => zone.Contains(c) && !zone.IsOver;
                }
            }
        }
    }
}
