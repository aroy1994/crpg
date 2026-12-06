using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Exploration
{
    /// <summary>A lock on a door or chest, and how far the party has got with it (M7).</summary>
    public sealed class LockState
    {
        public LockState(string grade, string keyItemId = null)
        {
            Grade = grade;
            KeyItemId = keyItemId;
        }

        /// <summary>"poor", "simple", "average", "good" or "superior" (Player Core lock grades, in exploration settings).</summary>
        public string Grade { get; }

        public string KeyItemId { get; }

        public bool IsOpen { get; set; }

        /// <summary>Pick a Lock successes so far.</summary>
        public int Progress { get; set; }

        /// <summary>A Force Open critical failure jams it: later attempts take a −2 circumstance penalty.</summary>
        public bool Jammed { get; set; }

        /// <summary>Forced open: it works no more (the contents are fine).</summary>
        public bool Broken { get; set; }
    }

    /// <summary>Opening locks (Player Core): a key, Pick a Lock (Thievery with thieves' tools) or Force Open (Athletics).</summary>
    public static class Locks
    {
        public static readonly string ThieveryId = StandardStatistics.SkillId("thievery");
        public static readonly string AthleticsId = StandardStatistics.SkillId("athletics");

        /// <summary>Force Open without a crowbar: −2 item penalty.</summary>
        public const int NoCrowbarPenalty = -2;

        /// <summary>Force Open after a jam: −2 circumstance penalty.</summary>
        public const int JammedPenalty = -2;

        public static LockGradeData GradeOf(LockState lockState, ExplorationSettingsData settings)
        {
            return settings.Locks.FirstOrDefault(l => l.Grade == lockState.Grade)
                ?? throw new KeyNotFoundException($"No lock grade \"{lockState.Grade}\" in the exploration settings.");
        }

        /// <summary>The party member carrying the key, or null.</summary>
        public static PartyMember KeyHolder(PartyState party, LockState lockState)
        {
            return lockState.KeyItemId == null ? null : party.Members.FirstOrDefault(m => Carries(m, new[] { lockState.KeyItemId }));
        }

        public static bool Carries(PartyMember member, IEnumerable<string> itemIds)
        {
            var ids = new HashSet<string>(itemIds);
            return member.Inventory.AllItems.Any(i => ids.Contains(i.Item.Id));
        }

        public static string WhyCantPick(PartyMember member, LockState lockState, ExplorationSettingsData settings)
        {
            if (lockState.IsOpen)
            {
                return "It's already open.";
            }

            if (member.Character.IsDead)
            {
                return $"{member.Name} is dead.";
            }

            if (member.BrokenPicks)
            {
                return $"{member.Name}'s picks are broken until the next rest.";
            }

            return Carries(member, settings.LockpickItems) ? null : $"{member.Name} needs thieves' tools.";
        }

        /// <summary>The best member to Pick a Lock: the highest Thievery modifier among those who can.</summary>
        public static PartyMember BestPicker(PartyState party, LockState lockState, ExplorationSettingsData settings)
        {
            return party.Members.Where(m => WhyCantPick(m, lockState, settings) == null)
                .OrderByDescending(m => m.Character.GetStatistic(ThieveryId).Modifier).FirstOrDefault();
        }

        public static PartyMember BestForcer(PartyState party, ExplorationSettingsData settings)
        {
            return party.Members.Where(m => !m.Character.IsDead)
                .OrderByDescending(m => ForceOpenStatistic(m, null, settings).Modifier).FirstOrDefault();
        }

        /// <summary>
        /// Pick a Lock (2 actions): critical success counts as two successes, success as one; critical failure breaks
        /// the picks (Player Core). Repairing or replacing picks isn't built: they're usable again after a rest.
        /// </summary>
        public static string PickALock(PartyMember member, LockState lockState, ExplorationSettingsData settings, IDiceRoller roller)
        {
            var why = WhyCantPick(member, lockState, settings);
            if (why != null)
            {
                return why;
            }

            var grade = GradeOf(lockState, settings);
            var check = member.Character.GetStatistic(ThieveryId).Roll(roller, grade.Dc);
            var roll = $"Thievery {check.Total} vs DC {grade.Dc}";
            switch (check.Degree)
            {
                case DegreeOfSuccess.CriticalSuccess:
                    lockState.Progress += 2;
                    break;
                case DegreeOfSuccess.Success:
                    lockState.Progress += 1;
                    break;
                case DegreeOfSuccess.CriticalFailure:
                    member.BrokenPicks = true;
                    return $"{member.Name} breaks their picks on the lock ({roll}, critical failure).";
                default:
                    return $"{member.Name} can't work the lock ({roll}).";
            }

            if (lockState.Progress >= grade.Successes)
            {
                lockState.IsOpen = true;
                return $"{member.Name} picks the lock ({roll}).";
            }

            return $"{member.Name} makes progress on the lock: {lockState.Progress}/{grade.Successes} ({roll}).";
        }

        /// <summary>
        /// Force Open (Athletics): critical success opens it cleanly, success breaks it open, critical failure jams it.
        /// The rules give no DC for a lock, so this uses the lock's Pick a Lock DC (owner's question).
        /// </summary>
        public static string ForceOpen(PartyMember member, LockState lockState, ExplorationSettingsData settings, IDiceRoller roller)
        {
            if (lockState.IsOpen)
            {
                return "It's already open.";
            }

            var grade = GradeOf(lockState, settings);
            var check = ForceOpenStatistic(member, lockState, settings).Roll(roller, grade.Dc);
            var roll = $"Athletics {check.Total} vs DC {grade.Dc}";
            switch (check.Degree)
            {
                case DegreeOfSuccess.CriticalSuccess:
                    lockState.IsOpen = true;
                    return $"{member.Name} forces it open without damage ({roll}).";
                case DegreeOfSuccess.Success:
                    lockState.IsOpen = true;
                    lockState.Broken = true;
                    return $"{member.Name} breaks it open ({roll}).";
                case DegreeOfSuccess.CriticalFailure:
                    lockState.Jammed = true;
                    return $"{member.Name} jams it shut ({roll}, critical failure).";
                default:
                    return $"{member.Name} can't force it ({roll}).";
            }
        }

        public static string UseKey(PartyState party, LockState lockState, ContentRegistry registry)
        {
            var holder = KeyHolder(party, lockState);
            if (holder == null)
            {
                return null;
            }

            lockState.IsOpen = true;
            var name = registry.TryGet<ItemData>(lockState.KeyItemId, out var key) ? key.Name : "the key";
            return $"{holder.Name} opens it with {name}.";
        }

        private static StatisticValue ForceOpenStatistic(PartyMember member, LockState lockState, ExplorationSettingsData settings)
        {
            var modifiers = new List<Modifier>();
            if (!Carries(member, settings.CrowbarItems))
            {
                modifiers.Add(new Modifier("no crowbar", NoCrowbarPenalty, ModifierType.Item));
            }

            if (lockState?.Jammed == true)
            {
                modifiers.Add(new Modifier("jammed", JammedPenalty, ModifierType.Circumstance));
            }

            return member.Character.GetStatistic(AthleticsId, modifiers);
        }
    }
}
