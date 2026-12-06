using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Rules.Checks;
using Crpg.Rules.Creatures;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Exploration
{
    public enum HiddenKind
    {
        Trap,
        SecretDoor,
        Cache,
    }

    /// <summary>A trap, secret door or hidden cache, and whether the party has found it (M7).</summary>
    public sealed class HiddenThing
    {
        public HiddenThing(string id, HiddenKind kind, int dc, ProficiencyRank noticeRank = ProficiencyRank.Untrained, bool magical = false)
        {
            Id = id;
            Kind = kind;
            Dc = dc;
            NoticeRank = noticeRank;
            Magical = magical;
        }

        public static HiddenThing ForTrap(string id, TrapData trap)
        {
            return new HiddenThing(id, HiddenKind.Trap, trap.StealthDc, HiddenThings.Rank(trap.NoticeProficiency)) { Trap = trap };
        }

        public string Id { get; }

        public HiddenKind Kind { get; }

        /// <summary>The Perception DC to notice it.</summary>
        public int Dc { get; }

        /// <summary>The Perception rank needed to notice it at all.</summary>
        public ProficiencyRank NoticeRank { get; }

        /// <summary>Gives off a magic aura (Detect Magic shows that something is there).</summary>
        public bool Magical { get; }

        public TrapData Trap { get; private set; }

        public bool Found { get; set; }

        public bool Disabled { get; set; }

        /// <summary>Who has already had their secret check, so walking back and forth doesn't reroll.</summary>
        public ISet<PartyMember> Checked { get; } = new HashSet<PartyMember>();
    }

    /// <summary>Finding hidden things, and the traps among them (Player Core Search, GM Core hazards).</summary>
    public static class HiddenThings
    {
        public static readonly string ThieveryId = StandardStatistics.SkillId("thievery");

        public static ProficiencyRank Rank(string proficiency)
        {
            switch (proficiency)
            {
                case "trained": return ProficiencyRank.Trained;
                case "expert": return ProficiencyRank.Expert;
                case "master": return ProficiencyRank.Master;
                case "legendary": return ProficiencyRank.Legendary;
                default: return ProficiencyRank.Untrained;
            }
        }

        /// <summary>
        /// True when this member gets a secret Perception check against the thing now: they're Searching (a hazard with
        /// no minimum proficiency can be noticed by anyone, GM Core), they have the rank it needs, they can see in the
        /// light where it is, and they haven't checked already.
        /// </summary>
        public static bool GetsCheck(PartyMember member, HiddenThing thing, Vision vision, LightLevel lightThere)
        {
            if (thing.Found || thing.Checked.Contains(member) || member.Character.IsDead)
            {
                return false;
            }

            var searching = ExplorationActivities.Effective(member) == ExplorationActivity.Search;
            var anyone = thing.Kind == HiddenKind.Trap && thing.NoticeRank == ProficiencyRank.Untrained;
            return (searching || anyone)
                && member.Character.Proficiencies[StandardStatistics.Perception] >= thing.NoticeRank
                && Lighting.CanSearch(vision, lightThere);
        }

        /// <summary>The secret Perception check (Seek). Success finds it. Returns a log line when found, otherwise null.</summary>
        public static string SecretCheck(PartyMember member, HiddenThing thing, IDiceRoller roller)
        {
            thing.Checked.Add(member);
            var check = member.Character.GetStatistic(StandardStatistics.Perception).Roll(roller, thing.Dc);
            if (!check.Degree.IsSuccess())
            {
                return null;
            }

            thing.Found = true;
            return $"{member.Name} notices {Describe(thing)}.";
        }

        /// <summary>Detect Magic: a member keeping it up senses a magical hidden thing nearby (not where it is exactly).</summary>
        public static string SenseMagic(PartyMember member, HiddenThing thing)
        {
            if (!thing.Magical || thing.Found || ExplorationActivities.Effective(member) != ExplorationActivity.DetectMagic || thing.Checked.Contains(member))
            {
                return null;
            }

            thing.Checked.Add(member);
            return $"{member.Name} senses a magic aura nearby.";
        }

        public static string WhyCantDisable(PartyMember member, HiddenThing thing)
        {
            if (thing.Trap == null || thing.Disabled)
            {
                return "There's nothing to disable.";
            }

            var skill = thing.Trap.DisableSkill;
            return member.Character.Proficiencies[skill] >= Rank(thing.Trap.DisableProficiency)
                ? null
                : $"{member.Name} needs to be {thing.Trap.DisableProficiency} in {StandardStatistics.Get(skill).DisplayName}.";
        }

        public static PartyMember BestDisabler(PartyState party, HiddenThing thing)
        {
            return party.Members.Where(m => !m.Character.IsDead && WhyCantDisable(m, thing) == null)
                .OrderByDescending(m => m.Character.GetStatistic(thing.Trap.DisableSkill).Modifier).FirstOrDefault();
        }

        /// <summary>
        /// Disable a Device: success disables it (a critical success too); failure does nothing; critical failure sets it
        /// off on the one trying. Returns the log lines.
        /// </summary>
        public static IReadOnlyList<string> Disable(PartyMember member, HiddenThing thing, IDiceRoller roller)
        {
            var why = WhyCantDisable(member, thing);
            if (why != null)
            {
                return new[] { why };
            }

            var trap = thing.Trap;
            var check = member.Character.GetStatistic(trap.DisableSkill).Roll(roller, trap.DisableDc);
            var roll = $"{StandardStatistics.Get(trap.DisableSkill).DisplayName} {check.Total} vs DC {trap.DisableDc}";
            if (check.Degree.IsSuccess())
            {
                thing.Disabled = true;
                return new[] { $"{member.Name} disables the {trap.Name} ({roll})." };
            }

            if (check.Degree == DegreeOfSuccess.CriticalFailure)
            {
                var lines = new List<string> { $"{member.Name} sets off the {trap.Name} ({roll}, critical failure)!" };
                lines.AddRange(Spring(thing, member.Name, member.Character, roller));
                return lines;
            }

            return new[] { $"{member.Name} can't disable the {trap.Name} ({roll})." };
        }

        /// <summary>
        /// The trap goes off on a victim: its Strike against AC, or the victim's save, then damage (double on a critical
        /// hit or critically failed save, half on a successful save, none on a critical success) and its condition.
        /// </summary>
        public static IReadOnlyList<string> Spring(HiddenThing thing, string victimName, Character victim, IDiceRoller roller)
        {
            var trap = thing.Trap;
            thing.Found = true;
            var lines = new List<string>();
            var multiplier = 1.0;
            if (trap.AttackBonus.HasValue)
            {
                var attack = Check.Roll(roller, new[] { new Rules.Modifiers.Modifier(trap.Name, trap.AttackBonus.Value) }, victim.ArmorClass().Dc);
                if (!attack.Degree.IsSuccess())
                {
                    lines.Add($"The {trap.Name} misses {victimName} (attack {attack.Total} vs AC {victim.ArmorClass().Dc}).");
                    return lines;
                }

                multiplier = attack.Degree == DegreeOfSuccess.CriticalSuccess ? 2 : 1;
            }
            else if (trap.Save != null)
            {
                var save = victim.GetStatistic(trap.Save).Roll(roller, trap.SaveDc);
                multiplier = save.Degree == DegreeOfSuccess.CriticalSuccess ? 0 : save.Degree == DegreeOfSuccess.Success ? 0.5 : save.Degree == DegreeOfSuccess.CriticalFailure ? 2 : 1;
                lines.Add($"{victimName} rolls {StandardStatistics.Get(trap.Save).DisplayName} {save.Total} vs DC {trap.SaveDc}: {save.Degree}.");
            }

            var rolled = int.TryParse(trap.Damage, out var fixedDamage) ? fixedDamage : DiceExpression.Parse(trap.Damage).Roll(roller).Total;
            var amount = (int)(rolled * multiplier);
            if (amount > 0)
            {
                var damage = new DamageRollResult(new[] { new DamageAmount(trap.DamageType, amount, amount) }, new DiceRollResult[0], Rules.Modifiers.ModifierBreakdown.Empty, multiplier >= 2);
                var taken = victim.TakeDamage(damage);
                lines.Add($"The {trap.Name} hits {victimName} for {taken.Amount} {trap.DamageType} damage ({victim.HitPoints}/{victim.MaxHitPoints} HP).");
                if (trap.ConditionId != null)
                {
                    victim.Conditions.Add(trap.ConditionId, trap.ConditionValue);
                    lines.Add($"{victimName} is {trap.ConditionId.Replace("condition.", string.Empty)}.");
                }

                var affliction = Rules.Afflictions.AfflictionCatalog.Find(trap.Affliction);
                if (affliction != null && !victim.IsDead)
                {
                    lines.Add(victim.Afflictions.Expose(affliction, roller));
                }
            }
            else
            {
                lines.Add($"{victimName} avoids the {trap.Name}.");
            }

            return lines;
        }

        private static string Describe(HiddenThing thing)
        {
            switch (thing.Kind)
            {
                case HiddenKind.Trap: return $"a trap: {thing.Trap?.Name ?? "a hazard"}";
                case HiddenKind.SecretDoor: return "a secret door";
                default: return "a hidden cache";
            }
        }
    }
}
