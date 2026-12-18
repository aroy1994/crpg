using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Movement;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// HH-1 (G3): animal companions (Player Core). A hero whose feat picked a companion type brings it into every fight
    /// beside them. The companion has the minion trait: it has no turn of its own and acts only when its master spends
    /// 1 action to Command it, getting 2 actions chosen by the companion AI. Its numbers follow the young companion
    /// rules: level equal to the master's, trained (level + 2) in Perception, saves, unarmed attacks and unarmored
    /// defense, and HP of the type's HP plus 6 + Con per level.
    /// </summary>
    public static class AnimalCompanions
    {
        public const int CommandActions = 1;
        public const int MinionActions = 2;
        public const string CompanionTrait = "trait.minion";
        public const string AnimalTrait = "trait.animal";

        /// <summary>The companion type the hero's feats picked, or null.</summary>
        public static AnimalCompanionData TypeOf(BuiltCharacter built, ContentRegistry registry)
        {
            if (built?.FeatChoices == null || registry == null)
            {
                return null;
            }

            foreach (var choice in built.FeatChoices)
            {
                if (registry.TryGet<FeatData>(choice.Feat, out var feat) && feat.Choice?.Kind == FeatChoiceKind.AnimalCompanion)
                {
                    var id = choice.Values?.FirstOrDefault();
                    if (id != null && registry.TryGet<AnimalCompanionData>(id, out var type))
                    {
                        return type;
                    }
                }
            }

            return null;
        }

        /// <summary>A young companion's stat block at the master's level.</summary>
        public static CreatureData StatBlock(AnimalCompanionData type, int level, string name = null)
        {
            int Attr(string key) => type.Attributes.TryGetValue(key, out var v) ? v : 0;
            var trained = level + 2;
            var strength = Attr("strength");
            var dexterity = Attr("dexterity");
            var skills = new Dictionary<string, int>
            {
                ["skill.acrobatics"] = dexterity + trained,
                ["skill.athletics"] = strength + trained,
            };
            if (type.Skill != null && !skills.ContainsKey(type.Skill))
            {
                var attribute = StandardStatistics.Get(type.Skill).Attribute;
                skills[type.Skill] = Attr(attribute.ToString().ToLowerInvariant()) + trained;
            }

            return new CreatureData
            {
                Id = "creature.companion." + type.Id.Substring(AnimalCompanionData.IdPrefix.Length),
                Name = name ?? type.Name,
                Description = type.Description,
                Traits = new List<string> { AnimalTrait, CompanionTrait },
                Level = level,
                Size = type.Size,
                Perception = Attr("wisdom") + trained,
                Senses = type.Senses.ToList(),
                Attributes = new Dictionary<string, int>(type.Attributes),
                Skills = skills,
                ArmorClass = 10 + dexterity + trained,
                Saves = new SavesData { Fortitude = Attr("constitution") + trained, Reflex = dexterity + trained, Will = Attr("wisdom") + trained },
                HitPoints = type.HitPoints + ((6 + Attr("constitution")) * level),
                Speed = type.Speed,
                OtherSpeeds = new Dictionary<string, int>(type.OtherSpeeds),
                Strikes = type.Attacks.Select(a =>
                {
                    var finesse = a.Traits.Contains("trait.finesse");
                    var attack = (finesse ? System.Math.Max(strength, dexterity) : strength) + trained;
                    var bonus = strength == 0 ? string.Empty : strength > 0 ? "+" + strength : strength.ToString();
                    return new StrikeData { Name = a.Name, AttackBonus = attack, Damage = a.Damage + bonus, DamageType = a.DamageType, Traits = a.Traits.Concat(new[] { "trait.unarmed" }).Distinct().ToList() };
                }).ToList(),
            };
        }

        /// <summary>Brings each fighting hero's companion into the fight, next to its master. Call once the encounter has its registry.</summary>
        public static void JoinAll(Encounter encounter)
        {
            if (encounter?.Registry == null)
            {
                return;
            }

            var masters = encounter.Combatants.Where(c => c.CompanionTypeId != null && !c.IsRemoved).ToList();
            foreach (var master in masters)
            {
                if (encounter.Combatants.Any(c => c.CompanionOf == master) || !encounter.Registry.TryGet<AnimalCompanionData>(master.CompanionTypeId, out var type))
                {
                    continue;
                }

                var block = StatBlock(type, master.Creature.Level, master.CompanionName);
                var companion = CombatantFactory.FromCreature(block, master.Id + "#companion", master.Order, CombatSide.Allies, encounter.Registry);
                companion.Position = new GroundPoint(master.Position.X + 5, master.Position.Z);
                companion.CompanionOf = master;
                companion.SummonedBy = master;
                var holder = new CombatEffect(type.Name, CombatEffectKind.Summoning, master);
                holder.ForRounds(master, int.MaxValue / 2);
                encounter.AddEffect(master, holder);
                companion.SummonHolder = holder;
                encounter.Join(companion);
                encounter.Log.Add($"{companion.Name} fights beside {master.Name}.");
            }
        }

        /// <summary>The master's companion still in the fight, or null.</summary>
        public static Combatant CompanionOf(Encounter encounter, Combatant master) =>
            encounter.Combatants.FirstOrDefault(c => c.CompanionOf == master && !c.IsRemoved && !c.IsBanished);
    }

    /// <summary>Command an Animal (1 action, auditory, concentrate): the companion takes 2 actions now. Once a turn.</summary>
    public sealed class CommandCompanionAction : ICombatAction
    {
        public const string ActionId = "action.command-an-animal";

        public string Id => ActionId;

        public string Name => "Command an Animal";

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => AnimalCompanions.CommandActions;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (AnimalCompanions.CompanionOf(encounter, actor) == null)
            {
                return "Your companion isn't in the fight.";
            }

            return actor.TurnUses.Contains(ActionId) ? "Your companion already acted this turn." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            actor.TurnUses.Add(ActionId);
            var companion = AnimalCompanions.CompanionOf(encounter, actor);
            var summary = $"{actor.Name} commands {companion.Name}.";
            encounter.Log.Add(summary);
            Ai.Minions.Act(encounter, companion);
            return new ActionOutcome(summary);
        }
    }
}
