using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Party;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Exploration
{
    /// <summary>What a character does while the party walks around (Player Core exploration activities, M7).</summary>
    public enum ExplorationActivity
    {
        None,

        /// <summary>Look for hidden things: a free secret Seek when something hidden comes in range.</summary>
        Search,

        /// <summary>Move stealthily: roll Stealth instead of Perception for initiative.</summary>
        AvoidNotice,

        /// <summary>Walk with the shield up: it's raised when combat starts, before your first turn.</summary>
        Defend,

        /// <summary>Scout ahead: everyone in the party gets +1 circumstance to initiative.</summary>
        Scout,

        /// <summary>Keep casting detect magic: notice magical hidden things (needs the cantrip).</summary>
        DetectMagic,

        /// <summary>Follow an ally who Avoids Notice: use their skill with your level added and a bonus by their rank.</summary>
        FollowTheExpert,
    }

    /// <summary>The rules for exploration activities: who can pick which, and what they do when a fight starts.</summary>
    public static class ExplorationActivities
    {
        public const string DetectMagicSpellId = "spell.detect-magic";

        public static readonly string StealthId = StandardStatistics.SkillId("stealth");

        /// <summary>Scout: +1 circumstance bonus to every party member's initiative (Player Core).</summary>
        public const int ScoutBonus = 1;

        public static string Name(ExplorationActivity activity)
        {
            switch (activity)
            {
                case ExplorationActivity.AvoidNotice: return "Avoid Notice";
                case ExplorationActivity.DetectMagic: return "Detect Magic";
                case ExplorationActivity.FollowTheExpert: return "Follow the Expert";
                case ExplorationActivity.None: return "None";
                default: return activity.ToString();
            }
        }

        /// <summary>Why this member can't take up the activity, or null.</summary>
        public static string WhyNot(PartyMember member, ExplorationActivity activity)
        {
            if (activity != ExplorationActivity.None && IsFatigued(member))
            {
                return "Too tired (fatigued): rest first.";
            }

            switch (activity)
            {
                case ExplorationActivity.Defend:
                    return member.Inventory.Equipment.OffHand?.Item is Crpg.Data.ShieldData ? null : "Needs a shield in hand.";
                case ExplorationActivity.DetectMagic:
                    return member.Spells.Cantrips().Contains(DetectMagicSpellId) ? null : "Needs the detect magic cantrip.";
                default:
                    return null;
            }
        }

        /// <summary>Fatigued characters can't keep up exploration activities while traveling (Player Core).</summary>
        public static bool IsFatigued(PartyMember member) => member.Character.Conditions.Has(Crpg.Rules.Conditions.ConditionCatalog.Fatigued);

        /// <summary>The activity that actually counts: none while fatigued, whatever was picked before.</summary>
        public static ExplorationActivity Effective(PartyMember member) =>
            IsFatigued(member) ? ExplorationActivity.None
            : Sneaking.SneakMode.On ? ExplorationActivity.AvoidNotice // GG-1: sneaking is Avoiding Notice for everyone
            : member.Activity;

        public static IEnumerable<ExplorationActivity> Available(PartyMember member)
        {
            return System.Enum.GetValues(typeof(ExplorationActivity)).Cast<ExplorationActivity>().Where(a => WhyNot(member, a) == null);
        }

        /// <summary>
        /// Sets up each party combatant's initiative before the fight starts: Avoid Notice rolls Stealth, Follow the
        /// Expert rolls the expert's Stealth with the follower's level and a +2/+3/+4 bonus, and Scout gives everyone +1.
        /// </summary>
        public static void PrepareInitiative(PartyState party, IEnumerable<Combatant> combatants)
        {
            var byCharacter = combatants.ToDictionary(c => c.Creature);
            var scouting = party.Members.Any(m => Effective(m) == ExplorationActivity.Scout && !m.Character.IsDead);
            var expert = BestSneak(party);
            foreach (var member in party.Members)
            {
                if (!byCharacter.TryGetValue(member.Character, out var combatant))
                {
                    continue;
                }

                combatant.InitiativeStatistic = null;
                combatant.InitiativeModifiers.Clear();
                if (scouting)
                {
                    combatant.InitiativeModifiers.Add(new Modifier("Scout", ScoutBonus, ModifierType.Circumstance));
                }

                if (Effective(member) == ExplorationActivity.AvoidNotice)
                {
                    combatant.InitiativeStatistic = StealthId;
                }
                else if (Effective(member) == ExplorationActivity.FollowTheExpert && expert != null && expert != member)
                {
                    combatant.InitiativeStatistic = StealthId;
                    combatant.InitiativeModifiers.AddRange(FollowBonus(member, expert));
                }
            }
        }

        /// <summary>
        /// Follow the Expert (Player Core): an untrained follower adds their level as proficiency, and everyone following
        /// gets a circumstance bonus by the expert's rank: +2 expert, +3 master, +4 legendary.
        /// </summary>
        public static IEnumerable<Modifier> FollowBonus(PartyMember follower, PartyMember expert)
        {
            var rank = expert.Character.Proficiencies[StealthId];
            if (rank < ProficiencyRank.Expert)
            {
                yield break;
            }

            if (follower.Character.Proficiencies[StealthId] == ProficiencyRank.Untrained)
            {
                yield return new Modifier("Follow the Expert (level)", follower.Level, ModifierType.Untyped);
            }

            yield return new Modifier($"Follow the Expert ({expert.Name})", (int)rank, ModifierType.Circumstance);
        }

        /// <summary>
        /// Avoid Notice at the start of a fight (Player Core): the Stealth initiative roll is compared with each enemy's
        /// Perception DC, as for Sneak. Anyone who meets it and has cover or concealment from that enemy starts the fight
        /// undetected by it. Followers of an expert count too (they rolled Stealth as well).
        /// </summary>
        public static IEnumerable<string> ApplyAvoidNotice(PartyState party, Encounter encounter)
        {
            var byCharacter = encounter.Combatants.ToDictionary(c => c.Creature);
            foreach (var member in party.Members.Where(m => !m.Character.IsDead))
            {
                var activity = Effective(member);
                if ((activity != ExplorationActivity.AvoidNotice && activity != ExplorationActivity.FollowTheExpert)
                    || !byCharacter.TryGetValue(member.Character, out var sneak) || sneak.InitiativeRoll == null || sneak.InitiativeStatistic != StealthId)
                {
                    continue;
                }

                var unnoticedBy = new List<string>();
                foreach (var enemy in encounter.FoesOf(sneak).Where(e => e.CanFight))
                {
                    var dc = enemy.Creature.GetStatistic(StandardStatistics.Perception).Dc;
                    if (sneak.Initiative >= dc && Stealth.CanHideFrom(encounter, enemy, sneak))
                    {
                        encounter.Detection.Set(enemy, sneak, Awareness.Undetected);
                        unnoticedBy.Add(enemy.Name);
                    }
                }

                if (unnoticedBy.Count > 0)
                {
                    yield return $"{member.Name} goes unnoticed by {string.Join(", ", unnoticedBy)}.";
                }
            }
        }

        /// <summary>Defend: raise the shields of those who were defending, before anyone's first turn.</summary>
        public static IEnumerable<string> RaiseDefendingShields(PartyState party, IEnumerable<Combatant> combatants)
        {
            var byCharacter = combatants.ToDictionary(c => c.Creature);
            foreach (var member in party.Members.Where(m => Effective(m) == ExplorationActivity.Defend))
            {
                if (byCharacter.TryGetValue(member.Character, out var combatant) && combatant.ShieldBonus > 0)
                {
                    combatant.ShieldRaised = true;
                    yield return $"{member.Name} was defending: shield raised (+{combatant.ShieldBonus} AC).";
                }
            }
        }

        /// <summary>The party member Avoiding Notice with the best Stealth rank, expert or better, for followers.</summary>
        private static PartyMember BestSneak(PartyState party)
        {
            return party.Members
                .Where(m => Effective(m) == ExplorationActivity.AvoidNotice && !m.Character.IsDead && m.Character.Proficiencies[StealthId] >= ProficiencyRank.Expert)
                .OrderByDescending(m => m.Character.Proficiencies[StealthId])
                .FirstOrDefault();
        }
    }
}
