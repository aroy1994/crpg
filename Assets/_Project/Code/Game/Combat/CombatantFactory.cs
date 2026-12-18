using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;

namespace Crpg.Game.Combat
{
    /// <summary>Turns content data (a character build or a creature stat block) into a combatant.</summary>
    public static class CombatantFactory
    {
        public const string HealersToolkitId = "item.healers-toolkit";

        /// <summary>P-1 (playtest fix 4): every character can punch, so the fist is always among their Strikes.</summary>
        public const string FistId = "item.fist";

        public static IEnumerable<WeaponData> WithFist(IEnumerable<WeaponData> weapons, ContentRegistry registry)
        {
            var list = weapons.ToList();
            if (registry != null && list.All(w => w.Id != FistId) && registry.TryGet<WeaponData>(FistId, out var fist))
            {
                list.Add(fist);
            }

            return list;
        }

        public static Combatant FromBuild(BuiltCharacter built, ContentRegistry registry, int order)
        {
            var combatant = new Combatant(built.Build.Id, built.Character, CombatSide.Party, WithFist(built.Weapons, registry).Select(CombatWeapon.From)
                .Select(w => w.Id == FistId && built.Character.Features.Contains(ClassMoves.PowerfulFist) ? ClassMoves.WithPowerfulFist(w) : w), order)
            {
                Shield = built.Shield != null ? new CombatShield(built.Shield.Id, built.Shield.Name, built.Shield.AcBonus, built.Shield.Hardness, built.Shield.HitPoints, built.Shield.BreakThreshold) : null,
                HasHealersToolkit = built.HasGear(HealersToolkitId),
                PrecisionDiceVsOffGuard = SneakAttackDice(built.Character, registry),
            };
            combatant.HeldWeaponIds = DefaultHeld(combatant);
            combatant.Vision = Exploration.Lighting.VisionOf(built.Build, registry);
            combatant.CompanionTypeId = AnimalCompanions.TypeOf(built, registry)?.Id;
            combatant.SubclassIds.UnionWith(built.Build.SubclassIds);
            combatant.HuntersEdge = built.Build.SubclassIds.FirstOrDefault(s => s == HuntPrey.Flurry || s == HuntPrey.Precision || s == HuntPrey.Outwit);
            var caster = new Crpg.Game.Spells.Spellcaster(built, registry);
            if (caster.IsCaster || caster.Focus.HasPool)
            {
                caster.CarryOver(null);
                combatant.Caster = caster;
            }

            combatant.Pack = new CombatPack(built.Gear.OfType<ConsumableData>().GroupBy(g => g.Id).Select(g => (g.First(), g.Count())));

            foreach (var feat in built.Feats)
            {
                combatant.Feats.Add(feat);
            }

            foreach (var feature in built.Character.Features)
            {
                combatant.Features.Add(feature);
            }

            foreach (var choice in built.Build.FeatChoices.Concat(built.Build.LevelUps.Where(l => l.Level <= built.Character.Level).SelectMany(l => l.FeatChoices)))
            {
                if (!combatant.FeatChoices.TryGetValue(choice.Feat, out var values))
                {
                    combatant.FeatChoices[choice.Feat] = values = new List<string>();
                }

                values.AddRange(choice.Values);
            }

            ApplyFeatureRules(combatant);
            combatant.TerrainIgnores.AddRange(DifficultTerrain.IgnoresFrom(registry, built.Feats.Append(built.Build.HeritageId)));
            foreach (var feat in built.Feats.Distinct())
            {
                if (registry != null && registry.TryGet<FeatData>(feat, out var data))
                {
                    combatant.SaveRules.AddRange(data.SaveRules);
                    combatant.SpellRules.AddRange(data.SpellRules);
                    if (data.Strike != null)
                    {
                        combatant.StrikeFeats.Add(data);
                    }

                    if (data.ActionRules != null)
                    {
                        combatant.StateActions.Add(Actions.FeatDataStateAction.From(data));
                    }

                    if (data.Reaction != null)
                    {
                        combatant.DataReactions.Add(new Reactions.DataReaction(data.Id, data.Name, data.Reaction));
                    }
                }
            }

            ClassMovesHH5.ApplyGuardiansArmor(combatant);

            // HH-1: class features whose action is data (Rage, Hunt Prey).
            foreach (var feature in combatant.Features)
            {
                if (registry == null || !registry.TryGet<ClassFeatureData>(feature, out var featureData))
                {
                    continue;
                }

                if (featureData.ActionRules != null)
                {
                    combatant.StateActions.Add(Actions.FeatDataStateAction.From(featureData));
                }

                if (featureData.Reaction != null)
                {
                    combatant.DataReactions.Add(new Reactions.DataReaction(featureData.Id, featureData.Name, featureData.Reaction));
                }

                if (featureData.Resource != null)
                {
                    var pool = featureData.Resource;
                    combatant.ResourceMax[pool.Id] = Reactions.ResourcePools.CountAt(pool, built.Character.Level, name =>
                        System.Enum.TryParse<Crpg.Rules.Statistics.CoreAttribute>(name, true, out var a) ? built.Character.Attributes[a] : 0);
                    combatant.ResourceRefill[pool.Id] = pool.Refill;
                }
            }

            return combatant;
        }

        /// <summary>
        /// Without an inventory to ask (a bare build), the first weapon is in hand, and a second one-handed melee weapon
        /// goes in the other hand when the first is one-handed melee too and there's no shield.
        /// </summary>
        private static IList<string> DefaultHeld(Combatant combatant)
        {
            var held = new List<string>();

            // The fist is never "held": it doesn't take up a hand (the unarmed trait).
            var weapons = combatant.Weapons.Where(w => w.Id != FistId).ToList();
            var first = weapons.FirstOrDefault();
            if (first == null)
            {
                return held;
            }

            held.Add(first.Id);
            var second = weapons.Skip(1).FirstOrDefault();
            if (combatant.Shield == null && first.Hands == 1 && !first.IsRanged && second != null && second.Hands == 1 && !second.IsRanged)
            {
                held.Add(second.Id);
            }

            return held;
        }

        public static Combatant FromCreature(CreatureData data, string id, int order) => FromCreature(data, id, order, CombatSide.Enemies);

        /// <summary>A creature from its stat block, on the given side (B-1: allies use stat blocks too).</summary>
        public static Combatant FromCreature(CreatureData data, string id, int order, CombatSide side) => FromCreature(data, id, order, side, null);

        /// <summary>
        /// A creature from its stat block. Its abilities bring their engine rules: granted feats and features
        /// (Reactive Strike, Shield Block...), a shield, auras and active abilities. Spells need the registry to look up.
        /// </summary>
        public static Combatant FromCreature(CreatureData data, string id, int order, CombatSide side, ContentRegistry registry)
        {
            var creature = data.ToStatBlockCreature();
            var precision = data.Abilities.FirstOrDefault(a => a.PrecisionDiceVsOffGuard != null)?.PrecisionDiceVsOffGuard;
            var combatant = new Combatant(id, creature, side, data.Strikes.Select(CombatWeapon.From), order)
            {
                PrecisionDiceVsOffGuard = precision != null ? DiceExpression.Parse(precision) : null,
                StatBlock = data,
                Shield = data.Shield != null ? new CombatShield(null, data.Shield.Name, data.Shield.AcBonus, data.Shield.Hardness, data.Shield.HitPoints, data.Shield.BreakThreshold) : null,
            };
            combatant.HeldWeaponIds = DefaultHeld(combatant);
            combatant.Vision = data.Senses.Any(s => s.Contains("darkvision")) ? Exploration.Vision.Darkvision
                : data.Senses.Any(s => s.Contains("low-light")) ? Exploration.Vision.LowLight : Exploration.Vision.Normal;
            foreach (var granted in data.Abilities.SelectMany(a => a.Grants))
            {
                (granted.StartsWith("feature.", System.StringComparison.Ordinal) ? combatant.Features : combatant.Feats).Add(granted);
            }

            ApplyFeatureRules(combatant);
            if (data.IgnoresDifficultTerrain != null)
            {
                combatant.TerrainIgnores.Add(data.IgnoresDifficultTerrain);
            }

            combatant.Abilities = new CreatureAbilities(combatant, data, registry);
            return combatant;
        }

        /// <summary>Class feature rules that live on the creature itself (Bravery's lower frightened).</summary>
        private static void ApplyFeatureRules(Combatant combatant)
        {
            if (combatant.Features.Contains(BraveryFeatureId))
            {
                combatant.Creature.FrightenedReduction = 1;
            }
        }

        /// <summary>Bravery (fighter, Player Core): a Will success against fear is a critical success; frightened gained is 1 lower.</summary>
        public const string BraveryFeatureId = "feature.fighter.bravery";

        /// <summary>Sneak attack dice from any class feature that gives them, at the character's level.</summary>
        private static DiceExpression SneakAttackDice(Character character, ContentRegistry registry)
        {
            return character.Features
                .Select(id => registry.TryGet<ClassFeatureData>(id, out var feature) ? feature.PrecisionDiceAt(character.Level) : null)
                .FirstOrDefault(d => d != null);
        }
    }
}
