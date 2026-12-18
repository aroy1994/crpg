using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Checks;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>
    /// Recall Knowledge about a creature (Player Core): 1 action, a secret check with a skill that fits the creature's
    /// traits against its level-based DC (harder for uncommon, rare and unique creatures). A success reveals one fact
    /// (its weakest save first, then weaknesses, resistances, immunities and its strongest save); a critical success
    /// reveals two. A failure reveals nothing; a critical failure gives a false fact, shown like a true one. Each
    /// character gets one try per creature per fight (the rules: no retry without new information). What the party
    /// learns is kept on the creature, so the HUD can show it.
    /// </summary>
    public sealed class RecallKnowledgeAction : ICombatAction
    {
        /// <summary>GG-E: the party recalled something about a foe (the Encyclopedia keeps it).</summary>
        public static event System.Action<Combatant, System.Collections.Generic.IReadOnlyList<string>> Recalled;

        public const string DubiousKnowledgeFeatId = "feat.dubious-knowledge";

        /// <summary>Player Core's creature identification skills, by creature trait.</summary>
        private static readonly Dictionary<string, string[]> SkillsByTrait = new Dictionary<string, string[]>
        {
            ["trait.aberration"] = new[] { "occultism" },
            ["trait.animal"] = new[] { "nature" },
            ["trait.astral"] = new[] { "occultism" },
            ["trait.beast"] = new[] { "arcana", "nature" },
            ["trait.celestial"] = new[] { "religion" },
            ["trait.construct"] = new[] { "arcana", "crafting" },
            ["trait.dragon"] = new[] { "arcana" },
            ["trait.dream"] = new[] { "occultism" },
            ["trait.elemental"] = new[] { "arcana", "nature" },
            ["trait.ethereal"] = new[] { "occultism" },
            ["trait.fey"] = new[] { "nature" },
            ["trait.fiend"] = new[] { "religion" },
            ["trait.fungus"] = new[] { "nature" },
            ["trait.humanoid"] = new[] { "society" },
            ["trait.monitor"] = new[] { "religion" },
            ["trait.ooze"] = new[] { "occultism" },
            ["trait.plant"] = new[] { "nature" },
            ["trait.spirit"] = new[] { "occultism" },
            ["trait.undead"] = new[] { "religion" },
        };

        public string Id => "action.recall-knowledge";

        public string Name => "Recall Knowledge";

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var foe = target.Creature;
            if (foe == null || foe.IsRemoved || !actor.IsFoeOf(foe))
            {
                return "Pick an enemy.";
            }

            return foe.RecalledBy.Contains(actor.Id) ? $"{actor.Name} has already tried to recall what {foe.Name} is." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var summary = Attempt(encounter, actor, target.Creature, null);
            return new ActionOutcome(summary);
        }

        /// <summary>The skills that can identify the creature (Society for a creature with no listed trait).</summary>
        public static IReadOnlyList<string> SkillsFor(Combatant foe)
        {
            var traits = foe.StatBlock?.Traits ?? new List<string>();
            var skills = traits.Where(SkillsByTrait.ContainsKey).SelectMany(t => SkillsByTrait[t]).Distinct().ToList();
            return (skills.Count > 0 ? skills : new List<string> { "society" }).Select(StandardStatistics.SkillId).ToList();
        }

        /// <summary>The creature's level-based DC, raised for rarity.</summary>
        public static int DcFor(Combatant foe)
        {
            var traits = foe.StatBlock?.Traits ?? new List<string>();
            var rarity = traits.Contains("trait.unique") ? LevelBasedDc.Unique : traits.Contains("trait.rare") ? LevelBasedDc.Rare : traits.Contains("trait.uncommon") ? LevelBasedDc.Uncommon : 0;
            return LevelBasedDc.ForLevel(foe.Creature.Level) + rarity;
        }

        /// <summary>
        /// Rolls the secret check (no hero point offer: the player doesn't see the roll) and reveals what it earns.
        /// Also used by Combat Assessment, with its +2 on a critical hit.
        /// </summary>
        public static string Attempt(Encounter encounter, Combatant actor, Combatant foe, Modifier extra)
        {
            foe.RecalledBy.Add(actor.Id);
            var skill = SkillsFor(foe).OrderByDescending(s => actor.Creature.GetStatistic(s).Modifier).First();
            // Z-5: what the party has read about this creature counts too (a circumstance bonus, so it doesn't add to
            // Combat Assessment's: the higher of the two applies).
            var bonuses = new[] { extra, encounter.RecallKnowledgeBonus?.Invoke(actor, foe) }.Where(m => m != null).ToList();
            var statistic = actor.Creature.GetStatistic(skill, bonuses.Count > 0 ? bonuses : null);
            var modifiers = statistic.Breakdown.Applied.ToList();
            var check = Check.Resolve(encounter.Roller.Roll(20), modifiers, DcFor(foe));

            var learned = new List<string>();
            switch (check.Degree)
            {
                case DegreeOfSuccess.CriticalSuccess:
                    learned.AddRange(NewFacts(foe).Take(2));
                    break;
                case DegreeOfSuccess.Success:
                    learned.AddRange(NewFacts(foe).Take(1));
                    break;
                case DegreeOfSuccess.Failure:
                    if (actor.Feats.Contains(DubiousKnowledgeFeatId))
                    {
                        // One true and one false, in an order that doesn't give away which is which.
                        var pair = new[] { NewFacts(foe).FirstOrDefault(), FalseFact(foe) }.Where(f => f != null).OrderBy(f => f).ToList();
                        learned.AddRange(pair);
                    }

                    break;
                default:
                    learned.Add(FalseFact(foe));
                    break;
            }

            foreach (var fact in learned.Where(f => f != null))
            {
                foe.KnownFacts.Add(fact);
            }

            if (actor.Side == CombatSide.Party)
            {
                Recalled?.Invoke(foe, learned.Where(f => f != null).ToList());
            }

            var name = skill.Substring(skill.IndexOf('.') + 1);
            var summary = learned.Count == 0
                ? $"{actor.Name} tries to recall what {foe.Name} is ({name}) but nothing useful comes to mind."
                : $"{actor.Name} recalls about {foe.Name} ({name}): {string.Join("; ", learned)}.";
            encounter.Log.Add(summary);
            encounter.Log.Float(actor, learned.Count == 0 ? "Nothing" : "Recalled");
            return summary;
        }

        /// <summary>True facts about the creature not yet known, in the order they're worth learning.</summary>
        public static IEnumerable<string> NewFacts(Combatant foe)
        {
            return TrueFacts(foe).Where(f => !foe.KnownFacts.Contains(f));
        }

        public static IEnumerable<string> TrueFacts(Combatant foe)
        {
            foreach (var fact in foe.StatBlock?.LoreFacts ?? new List<string>())
            {
                yield return fact;
            }

            var saves = Saves(foe);
            yield return $"weakest save: {saves.First().Name}";
            var defenses = foe.Creature.Defenses;
            if (defenses.Weaknesses.Count > 0)
            {
                yield return "weak to " + string.Join(", ", defenses.Weaknesses.Select(w => $"{w.Key} {w.Value}"));
            }

            if (defenses.Resistances.Count > 0)
            {
                yield return "resists " + string.Join(", ", defenses.Resistances.Select(r => $"{r.Key} {r.Value}"));
            }

            if (defenses.Immunities.Count > 0)
            {
                yield return "immune to " + string.Join(", ", defenses.Immunities);
            }

            yield return $"strongest save: {saves.Last().Name}";
        }

        /// <summary>A believable wrong answer: its strongest save named as its weakest.</summary>
        public static string FalseFact(Combatant foe)
        {
            return $"weakest save: {Saves(foe).Last().Name}";
        }

        private static List<(string Name, int Modifier)> Saves(Combatant foe)
        {
            return new[] { StandardStatistics.Fortitude, StandardStatistics.Reflex, StandardStatistics.Will }
                .Select(s => (Name: char.ToUpperInvariant(s[0]) + s.Substring(1), foe.Creature.GetStatistic(s).Modifier))
                .OrderBy(s => s.Modifier)
                .ToList();
        }
    }

    /// <summary>
    /// Combat Assessment (fighter 1): a melee Strike; on a hit, Recall Knowledge about the target at once, with +2
    /// circumstance on a critical hit. (The target's 1-day immunity is kept as one use per target per fight.)
    /// </summary>
    public sealed class CombatAssessmentAction : StrikeAction
    {
        public const string FeatId = "feat.combat-assessment";

        public CombatAssessmentAction(CombatWeapon weapon)
            : base(weapon)
        {
        }

        public override string Id => "action.combat-assessment:" + Weapon.Id;

        public override string Name => "Combat Assessment";

        public override string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (Weapon.IsRanged)
            {
                return "Needs a melee weapon.";
            }

            return target.Creature != null && target.Creature.AssessedBy.Contains(actor.Id) ? "Already assessed this fight." : base.WhyNot(encounter, actor, target);
        }

        protected override void AfterStrike(Encounter encounter, Combatant actor, Combatant foe, StrikeResult result)
        {
            foe.AssessedBy.Add(actor.Id);
            if (result.Degree.IsSuccess() && !foe.IsRemoved)
            {
                var bonus = result.Degree == DegreeOfSuccess.CriticalSuccess ? new Modifier("Combat Assessment", 2, ModifierType.Circumstance) : null;
                RecallKnowledgeAction.Attempt(encounter, actor, foe, bonus);
            }
        }
    }
}
