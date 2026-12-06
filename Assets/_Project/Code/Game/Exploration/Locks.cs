using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Spells;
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

        /// <summary>
        /// A-2: knock was cast on it. The spell lasts 1 minute, longer than the party spends at a lock, so the +4
        /// status bonus holds while they stay; it isn't saved (a reload is a fresh visit).
        /// </summary>
        public bool Knocked { get; set; }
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

        public const string KnockSpellId = "spell.knock";

        /// <summary>Knock (Player Core): +4 status bonus to Athletics and Thievery checks to open the target.</summary>
        public const int KnockBonus = 4;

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
                return $"{member.Name}'s picks are broken: swap in replacement picks or Repair them.";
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
        /// the picks (Player Core). Broken picks stay broken until replacement picks are swapped in or they're Repaired.
        /// </summary>
        public static string PickALock(PartyMember member, LockState lockState, ExplorationSettingsData settings, IDiceRoller roller)
        {
            var why = WhyCantPick(member, lockState, settings);
            if (why != null)
            {
                return why;
            }

            var grade = GradeOf(lockState, settings);
            var check = member.Character.GetStatistic(ThieveryId, KnockModifiers(lockState)).Roll(roller, grade.Dc);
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

        public static readonly string CraftingId = StandardStatistics.SkillId("crafting");

        /// <summary>The replacement picks this member carries that fit one of their toolkits, or null.</summary>
        public static InventoryItem ReplacementPicksFor(PartyMember member, ExplorationSettingsData settings)
        {
            var wanted = new HashSet<string>(member.Inventory.AllItems
                .Where(i => settings.ReplacementPicks.ContainsKey(i.Item.Id))
                .Select(i => settings.ReplacementPicks[i.Item.Id]));
            return member.Inventory.AllItems.FirstOrDefault(i => wanted.Contains(i.Item.Id));
        }

        /// <summary>Swaps fresh picks into a broken toolkit (no check, no Repair needed), using up one set of replacement picks.</summary>
        public static string ReplacePicks(PartyMember member, ExplorationSettingsData settings)
        {
            if (!member.BrokenPicks)
            {
                return $"{member.Name}'s picks aren't broken.";
            }

            var picks = ReplacementPicksFor(member, settings);
            if (picks == null)
            {
                return $"{member.Name} has no replacement picks for their toolkit.";
            }

            PartyCare.TakeOne(member, picks);
            member.BrokenPicks = false;
            return $"{member.Name} swaps fresh picks into the toolkit.";
        }

        /// <summary>Why this member can't Repair their broken picks, or null.</summary>
        public static string WhyCantRepairPicks(PartyMember member, ExplorationSettingsData settings)
        {
            if (!member.BrokenPicks)
            {
                return $"{member.Name}'s picks aren't broken.";
            }

            return Carries(member, settings.RepairItems) ? null : $"{member.Name} needs a repair toolkit.";
        }

        /// <summary>
        /// Repair the broken picks (Player Core): 10 minutes and a Crafting check against the DC to Craft the toolkit. A
        /// success or better fixes them. A critical failure damages an item in the rules; picks have no Hit Points here,
        /// so it's simply another failure.
        /// </summary>
        public static string RepairPicks(PartyMember member, ExplorationSettingsData settings, IDiceRoller roller)
        {
            var why = WhyCantRepairPicks(member, settings);
            if (why != null)
            {
                return why;
            }

            var check = member.Character.GetStatistic(CraftingId).Roll(roller, settings.PicksRepairDc);
            var roll = $"Crafting {check.Total} vs DC {settings.PicksRepairDc}";
            if (!check.Degree.IsSuccess())
            {
                return $"{member.Name} can't get the picks working ({roll}).";
            }

            member.BrokenPicks = false;
            return $"{member.Name} repairs the picks ({roll}).";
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

        // ---------- Knock (A-2) ----------

        private static List<Modifier> KnockModifiers(LockState lockState)
        {
            return lockState?.Knocked == true ? new List<Modifier> { new Modifier("knock", KnockBonus, ModifierType.Status) } : new List<Modifier>();
        }

        /// <summary>
        /// The way this member would cast knock now: a prepared knock not yet used, or knock from a spontaneous
        /// repertoire with a slot left, or a scroll, wand or staff; or null. Own slots come before items.
        /// </summary>
        public static SpellCastOption KnockOption(PartyMember member)
        {
            if (member.Spells == null || member.Character.IsDead)
            {
                return null;
            }

            return member.Spells.CastOptions().Where(o => o.Usable && o.Spell.Id == KnockSpellId)
                .OrderBy(o => o.Kind == SpellSourceKind.PreparedSlot || o.Kind == SpellSourceKind.SpontaneousSlot ? 0 : 1)
                .ThenBy(o => o.Rank)
                .FirstOrDefault();
        }

        /// <summary>The member who'd cast knock: whoever can, with the best Thievery check for the attempt that comes with it.</summary>
        public static PartyMember BestKnocker(PartyState party, LockState lockState)
        {
            if (lockState.IsOpen || lockState.Knocked)
            {
                return null;
            }

            return party.Members.Where(m => KnockOption(m) != null).OrderByDescending(m => KnockCheck(m, true).Modifier).FirstOrDefault();
        }

        /// <summary>
        /// The Thievery check made as part of casting knock: +4 status, and the caster adds their level even if
        /// untrained (Player Core). That's the trained-or-better proficiency's level part, so an untrained caster
        /// gets their level as a proficiency bonus here. No thieves' tools are needed: the spell does the work.
        /// </summary>
        private static StatisticValue KnockCheck(PartyMember member, bool knocked)
        {
            var modifiers = new List<Modifier>();
            if (knocked)
            {
                modifiers.Add(new Modifier("knock", KnockBonus, ModifierType.Status));
            }

            if (member.Character.Proficiencies[ThieveryId] == ProficiencyRank.Untrained)
            {
                modifiers.Add(new Modifier("knock: level, even untrained", member.Character.Level, ModifierType.Untyped));
            }

            return member.Character.GetStatistic(ThieveryId, modifiers);
        }

        /// <summary>
        /// Knock (Player Core, rank 2, 2 actions, 30 feet): spends the slot or item, gives the lock +4 status to
        /// Athletics and Thievery checks to open it, and makes the Thievery check that comes with the casting. Its
        /// successes count like Pick a Lock's; a failure just fails (there are no picks to break).
        /// </summary>
        public static string CastKnock(PartyMember caster, LockState lockState, ExplorationSettingsData settings, IDiceRoller roller)
        {
            if (lockState.IsOpen)
            {
                return "It's already open.";
            }

            var option = KnockOption(caster);
            if (option == null)
            {
                return $"{caster.Name} can't cast knock right now.";
            }

            caster.Spells.Spend(option);
            lockState.Knocked = true;
            var grade = GradeOf(lockState, settings);
            var check = KnockCheck(caster, true).Roll(roller, grade.Dc);
            var roll = $"Thievery {check.Total} vs DC {grade.Dc}";
            var spent = option.Kind == SpellSourceKind.PreparedSlot || option.Kind == SpellSourceKind.SpontaneousSlot ? $"a rank {option.Rank} slot" : option.Kind.ToString().ToLowerInvariant();
            if (check.Degree.IsSuccess())
            {
                lockState.Progress += check.Degree == DegreeOfSuccess.CriticalSuccess ? 2 : 1;
            }

            if (lockState.Progress >= grade.Successes)
            {
                lockState.IsOpen = true;
                return $"{caster.Name} casts knock ({spent}) and the lock springs open ({roll}).";
            }

            return check.Degree.IsSuccess()
                ? $"{caster.Name} casts knock ({spent}): {lockState.Progress}/{grade.Successes} ({roll}). The lock stays easier to open (+4)."
                : $"{caster.Name} casts knock ({spent}) but the lock holds ({roll}). It stays easier to open (+4).";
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

            modifiers.AddRange(KnockModifiers(lockState));

            return member.Character.GetStatistic(AthleticsId, modifiers);
        }
    }
}
