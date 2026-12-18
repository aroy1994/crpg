using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Spells;
using Crpg.Game.Healing;
using Crpg.Game.Inventory;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Party
{
    /// <summary>
    /// Looking after the party outside combat: Treat Wounds, an 8-hour rest, and drinking healing consumables. Each
    /// returns lines for the screen and moves the party clock on.
    /// </summary>
    public static class PartyCare
    {
        public const string TreatWoundsImmunity = "treat-wounds";
        public const string BattleMedicineImmunity = "battle-medicine";
        public const int RestMinutes = 8 * 60;

        public static bool HasToolkit(PartyMember member) => Medicine.HasToolkit(Carried(member).Select(i => i.ItemId));

        public static bool IsInjured(PartyMember member) => !member.Character.IsDead && member.Character.HitPoints < member.Character.MaxHitPoints;

        /// <summary>Why this healer can't Treat Wounds at all right now, or null.</summary>
        public static string WhyNotHealer(PartyMember healer)
        {
            if (healer.Character.IsDead || healer.Character.HitPoints == 0)
            {
                return $"{healer.Name} is in no state to help.";
            }

            if (!HasToolkit(healer))
            {
                return $"{healer.Name} needs a healer's toolkit.";
            }

            var skill = Medicine.SkillFor(healer.Character, healer.Built.Feats.ToList());
            return healer.Character.Proficiencies[skill] >= ProficiencyRank.Trained ? null : $"{healer.Name} isn't trained in Medicine.";
        }

        /// <summary>Why this patient can't be treated now, or null.</summary>
        public static string WhyNotPatient(PartyState party, PartyMember patient)
        {
            if (patient.Character.IsDead)
            {
                return $"{patient.Name} is dead.";
            }

            if (!IsInjured(patient))
            {
                return $"{patient.Name} isn't hurt.";
            }

            var left = party.Clock.ImmunityLeft(TreatWoundsImmunity, patient.Build.Id);
            return left > 0 ? $"{patient.Name} was treated recently ({left} min to go)." : null;
        }

        /// <summary>The party member best at treating wounds (with a toolkit), or null.</summary>
        public static PartyMember BestHealer(PartyState party)
        {
            return party.Members.Where(m => WhyNotHealer(m) == null)
                .OrderByDescending(m => m.Character.GetStatistic(Medicine.SkillFor(m.Character, m.Built.Feats.ToList())).Modifier)
                .FirstOrDefault();
        }

        /// <summary>
        /// Treat Wounds on up to the healer's patient limit (most hurt first), one check each. Takes 10 minutes, or an
        /// hour to double the healing. Patients are then immune for an hour from the start (10 minutes with Continual
        /// Recovery). With no tier given, the healer uses the one with the best average result.
        /// </summary>
        public static IReadOnlyList<string> TreatWounds(PartyState party, PartyMember healer, IDiceRoller roller, bool fullHour = false, TreatWoundsTier tier = null)
        {
            var lines = new List<string>();
            var whyNot = WhyNotHealer(healer);
            if (whyNot != null)
            {
                lines.Add(whyNot);
                return lines;
            }

            var feats = healer.Built.Feats.ToList();
            var skill = Medicine.SkillFor(healer.Character, feats);
            tier = tier ?? Medicine.BestTier(healer.Character, skill);
            var patients = party.Members.Where(m => WhyNotPatient(party, m) == null)
                .OrderBy(m => m.Character.HitPoints / (float)m.Character.MaxHitPoints)
                .Take(Medicine.MaxPatients(healer.Character, skill, feats))
                .ToList();
            if (patients.Count == 0)
            {
                lines.Add("Nobody needs (or can have) Treat Wounds right now.");
                return lines;
            }

            var started = party.Clock.Minutes;
            foreach (var patient in patients)
            {
                var result = Medicine.Roll(roller, healer.Character, skill, tier, fullHour);
                var change = Medicine.Apply(result, patient.Character, endsWounded: true);
                party.Clock.SetImmune(TreatWoundsImmunity, patient.Build.Id, started + Medicine.ImmunityFor(feats));
                var effect = change > 0 ? $"regains {change} HP" : change < 0 ? $"takes {-change} damage" : "no effect";
                lines.Add($"{healer.Name} treats {patient.Name} ({(skill == Medicine.NatureSkill ? "Nature" : "Medicine")} {result.Check.Total} vs {tier}): {Combat.CombatLog.DescribeDegree(result.Check.Degree)}, {effect}.");
            }

            party.Clock.Advance(fullHour ? Medicine.FullHourMinutes : Medicine.TreatWoundsMinutes);
            return lines;
        }

        /// <summary>
        /// Rest for 8 hours (Player Core): each member regains Constitution modifier (minimum 1) × level HP, drained and
        /// doomed drop by 1, and fatigued ends. Anyone back at full HP after it also loses wounded. Only once every 24 hours.
        /// </summary>
        /// <summary>The start of the line Rest returns when the last rest was less than a day ago.</summary>
        public const string TooSoonPrefix = "The party rested less than a day";

        public static IReadOnlyList<string> Rest(PartyState party)
        {
            var lines = new List<string>();
            var clock = party.Clock;
            if (clock.LastRestStarted.HasValue && clock.Minutes - clock.LastRestStarted.Value < PartyClock.MinutesPerDay)
            {
                var wait = PartyClock.MinutesPerDay - (clock.Minutes - clock.LastRestStarted.Value);
                lines.Add($"{TooSoonPrefix} ago ({wait / 60}h {wait % 60}m until resting helps again).");
                return lines;
            }

            clock.LastRestStarted = clock.Minutes;
            foreach (var member in party.Members.Where(m => !m.Character.IsDead))
            {
                var c = member.Character;
                // A-4, Fast Recovery: twice the HP, and drained drops by 2.
                var fast = c.FastAfflictionRecovery;
                var amount = Math.Max(1, c.Attributes[CoreAttribute.Constitution]) * c.Level * (fast ? 2 : 1);
                var regained = c.Heal(amount);
                Lower(c, ConditionCatalog.Drained);
                if (fast)
                {
                    Lower(c, ConditionCatalog.Drained);
                }

                Lower(c, ConditionCatalog.Doomed);
                c.Conditions.Remove(ConditionCatalog.Fatigued);
                if (c.HitPoints == c.MaxHitPoints)
                {
                    c.Conditions.Remove(ConditionCatalog.Wounded);
                }

                lines.Add($"{member.Name} regains {regained} HP ({c.HitPoints}/{c.MaxHitPoints}).");
                foreach (var problem in member.Spells.PrepareDaily(member.Spells.NextPreparation))
                {
                    lines.Add($"{member.Name}: {problem}");
                }
            }

            // Hero points: anyone below the rest minimum (1) goes up to it.
            var heroPoints = HeroPoints.SettingsFrom(party.Registry);
            foreach (var member in party.Members.Where(m => !m.Character.IsDead && m.HeroPoints.Current < heroPoints.AfterRest))
            {
                member.HeroPoints.TopUpTo(heroPoints.AfterRest);
                lines.Add($"{member.Name} wakes with {member.HeroPoints.Current} hero point{(member.HeroPoints.Current == 1 ? string.Empty : "s")}.");
            }

            foreach (var member in party.Members)
            {
                member.DailyUses.Clear();

                // FF-4: blessings "until your next rest" end here; FF-5: so does being well fed, and its temporary HP.
                if (member.Buffs.EndAtRest().Any(b => b.Item.Elixir.TemporaryHitPointsPerLevel > 0))
                {
                    member.Character.RemoveTemporaryHitPoints();
                }
            }

            lines.AddRange(ItemCasting.DailyPreparations(party.Members.Where(m => !m.Character.IsDead).Select(m => (m.Name, m.Spells))));
            clock.Advance(RestMinutes);
            party.RaiseRested();
            return lines;
        }

        /// <summary>Every consumable this member carries.</summary>
        public static IEnumerable<InventoryItem> Consumables(PartyMember member) => Carried(member).Where(i => i.Item is ConsumableData);

        /// <summary>The healing consumables this member carries (potions, elixirs of life).</summary>
        public static IEnumerable<InventoryItem> HealingItems(PartyMember member)
        {
            return Carried(member).Where(i => i.Item is ConsumableData c && !string.IsNullOrEmpty(c.Healing));
        }

        /// <summary>Drinks an elixir with timed bonuses outside combat (on the drinker).</summary>
        public static string UseElixir(PartyState party, PartyMember member, InventoryItem item)
        {
            if (!(item.Item is ConsumableData consumable) || consumable.Elixir == null)
            {
                return $"{item.Item.Name} can't be drunk for an effect.";
            }

            var line = member.Buffs.Drink(consumable, party.Clock.Seconds);
            TakeOne(member, item);
            return $"{member.Name} drinks a {consumable.Name}. {line}";
        }

        /// <summary>Drinks (or gives) one healing consumable outside combat: 1 action, so no time passes worth counting.</summary>
        public static string UseHealingItem(PartyMember user, InventoryItem item, PartyMember patient, IDiceRoller roller)
        {
            if (!(item.Item is ConsumableData consumable) || string.IsNullOrEmpty(consumable.Healing))
            {
                return $"{item.Item.Name} doesn't heal.";
            }

            if (patient.Character.IsDead)
            {
                return $"{patient.Name} is beyond a potion's help.";
            }

            var rolled = DiceExpression.Parse(consumable.Healing).Roll(roller).Total;
            var restored = patient.Character.Heal(rolled);
            TakeOne(user, item);
            var who = user == patient ? $"{user.Name} drinks" : $"{user.Name} gives {patient.Name}";
            return $"{who} a {consumable.Name}: {restored} HP ({patient.Character.HitPoints}/{patient.Character.MaxHitPoints}).";
        }

        /// <summary>Removes one of an item (a stack goes down by one).</summary>
        public static void TakeOne(PartyMember owner, InventoryItem item)
        {
            if (item.Quantity > 1 && owner.Inventory.Grid.Contains(item))
            {
                owner.Inventory.Grid.Split(item, 1);
            }
            else
            {
                owner.Inventory.Remove(item);
            }
        }

        private static IEnumerable<InventoryItem> Carried(PartyMember member) => member.Inventory.Grid.Items.Concat(member.Inventory.Equipment.Worn);

        private static void Lower(Character c, string condition)
        {
            var value = c.Conditions.ValueOf(condition);
            if (value > 1)
            {
                c.Conditions.SetValue(condition, value - 1);
            }
            else if (value == 1)
            {
                c.Conditions.Remove(condition);
            }
        }
    }
}
