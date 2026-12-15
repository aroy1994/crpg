using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Combat;
using Crpg.Game.Inventory;
using Crpg.Game.Spells;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Progression;

namespace Crpg.Game.Party
{
    /// <summary>
    /// One character in the party: their build (every choice, as content IDs), XP, and the engine character built
    /// from it. Level-ups and respecs change the build and rebuild; damage taken carries over.
    /// </summary>
    public sealed class PartyMember
    {
        private readonly ContentRegistry _registry;

        public PartyMember(BuildData build, ContentRegistry registry)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            Build = build ?? throw new ArgumentNullException(nameof(build));
            Built = CharacterFactory.Create(build, registry);
            Spells = new Spellcaster(Built, registry);
            Spells.CarryOver(null);
            Buffs = new TimedBuffs(Character);
            Inventory = new CharacterInventory();
            Inventory.LoadStartingKit(Built, registry);
            AttachItems(Spells);
            ItemCasting.DailyPreparations(new[] { (Name, Spells) });
            Inventory.Changed += () =>
            {
                if (!_restoring)
                {
                    Replace(Build);
                }
            };
            Character.UpdateEncumbrance(Inventory.TotalBulk);
            HeroPoints = new Crpg.Game.Party.HeroPoints(Crpg.Game.Party.HeroPoints.SettingsFrom(registry).Max);
        }

        /// <summary>What this member does while exploring (M7): Search, Avoid Notice, Scout...</summary>
        public Crpg.Game.Exploration.ExplorationActivity Activity { get; set; }

        /// <summary>A Pick a Lock critical failure broke this member's picks; fixed at the next rest (M7).</summary>
        public bool BrokenPicks { get; set; }

        /// <summary>
        /// A-2: whether this member keeps their light cantrip's orb up (the sheet's toggle). The spell lasts until the
        /// next daily preparations, so it's a standing choice rather than something cast each time; off by default.
        /// </summary>
        public bool LightOrbOn { get; set; }

        /// <summary>Hero points (task 4-9), with the sheet's "Ask to use hero points" toggle.</summary>
        public HeroPoints HeroPoints { get; }

        /// <summary>Source name of the loyalty modifier in breakdowns.</summary>
        public const string LoyaltySource = "Loyalty";

        private int _loyaltyBonus;
        private bool _restoring;

        /// <summary>
        /// Saved items whose content isn't loaded (a DLC that's missing), kept as they were so the next save writes
        /// them back instead of losing them.
        /// </summary>
        public List<Newtonsoft.Json.Linq.JToken> KeptItems { get; } = new List<Newtonsoft.Json.Linq.JToken>();

        /// <summary>
        /// Loading a save: empties the inventory, lets <paramref name="fill"/> put the saved items back, then rebuilds
        /// once (instead of once per item).
        /// </summary>
        public void RestoreInventory(Action fill)
        {
            _restoring = true;
            try
            {
                foreach (var item in Inventory.Equipment.All.ToList())
                {
                    Inventory.Equipment.Unequip(item);
                }

                foreach (var item in Inventory.Grid.Items.ToList())
                {
                    Inventory.Grid.Remove(item);
                }

                fill();
            }
            finally
            {
                _restoring = false;
            }

            Replace(Build);
        }

        /// <summary>Loading a save: XP and levels still to retake after a respec.</summary>
        public void RestoreProgress(int experience, int pendingRespecLevels)
        {
            Experience = Math.Max(0, experience);
            PendingRespecLevels = Math.Max(0, pendingRespecLevels);
        }

        /// <summary>
        /// Status bonus to initiative and Will saves from a Loyal companion's approval (S-7), kept through rebuilds. The
        /// party sets it from player standing.
        /// </summary>
        public int LoyaltyBonus
        {
            get => _loyaltyBonus;
            set
            {
                _loyaltyBonus = value;
                ApplyLoyalty();
            }
        }

        private void ApplyLoyalty()
        {
            Character.ConstantModifiers.RemoveAll(m => m.Source == LoyaltySource);
            if (_loyaltyBonus > 0)
            {
                Character.ConstantModifiers.Add(new Crpg.Rules.Modifiers.Modifier(LoyaltySource, _loyaltyBonus, Crpg.Rules.Modifiers.ModifierType.Status,
                    new[] { Crpg.Rules.Statistics.StatTags.Initiative, Crpg.Rules.Statistics.StatTags.Will }));
            }
        }

        /// <summary>U-1: the Devoted move this companion has unlocked (a feat ID), or null. The party sets it from approval.</summary>
        public string DevotedFeatId { get; set; }

        /// <summary>Elixirs working on this member.</summary>
        public TimedBuffs Buffs { get; }

        /// <summary>Reactions the player has switched off for this character (by reaction ID); all are on by default.</summary>
        public ISet<string> DisabledReactions { get; } = new HashSet<string>();

        /// <summary>Once-a-day abilities used since the last rest, by feat ID (Halfling Luck).</summary>
        public ISet<string> DailyUses { get; } = new HashSet<string>();

        /// <summary>Hands this member's lasting state to its combatant: reaction toggles (shared, so changes apply at once) and shield wear.</summary>
        public void JoinFight(Combatant combatant, PartyClock clock = null)
        {
            combatant.DisabledReactions = DisabledReactions;
            if (DevotedFeatId != null)
            {
                combatant.Feats.Add(DevotedFeatId);
            }

            combatant.DailyUses = DailyUses;
            combatant.HeroPoints = HeroPoints;
            combatant.Buffs = Buffs;
            combatant.Caster = Spells;
            Spells.InFight = true;
            combatant.TracksAmmunition = true;
            combatant.Pack = new CombatPack(PartyCare.Consumables(this).GroupBy(i => i.ItemId).Select(g =>
            {
                var item = (ConsumableData)g.First().Item;
                return (item, (g.Sum(i => i.Quantity) * item.BundleSize) + LooseCount(item.Id));
            }));
            foreach (var healer in clock?.ImmuneFrom(PartyCare.BattleMedicineImmunity, Build.Id) ?? Enumerable.Empty<string>())
            {
                combatant.BattleMedicineFrom.Add(healer);
            }

            combatant.Vision = Exploration.Lighting.VisionOf(this, _registry);

            // A-3: worn and held gear that lets its wearer ignore difficult terrain (Arboreal Boots).
            combatant.TerrainIgnores.AddRange(Inventory.Equipment.All.Select(i => i.Item.IgnoresDifficultTerrain).Where(i => i != null));

            combatant.HeldWeaponIds = new[] { Inventory.Equipment.MainHand, Inventory.Equipment.OffHand }
                .Where(i => i?.Item is WeaponData).Select(i => i.ItemId).ToList();
            var shield = EquippedShield(combatant);
            if (shield != null)
            {
                combatant.Shield.Damage = shield.Damage;
            }
        }

        /// <summary>Keeps what the fight did: shield wear, consumables used, Battle Medicine received (immune for a day).</summary>
        public void LeaveFight(Combatant combatant, PartyClock clock = null)
        {
            // Scrolls read during the fight are used up now. The combatant may hold an older spellcaster if the
            // character was rebuilt, so take the record from it.
            var caster = combatant.Caster ?? Spells;
            var scrolls = caster.EndFight();
            Spells.EndFight();
            foreach (var (scroll, count) in scrolls.Select(p => (p.Key, p.Value)))
            {
                for (var i = 0; i < count; i++)
                {
                    PartyCare.TakeOne(this, scroll);
                }
            }

            foreach (var used in combatant.Pack.Used)
            {
                SpendUses(used.Key, used.Value);
            }

            foreach (var healer in combatant.BattleMedicineFrom.Where(h => clock != null && !clock.IsImmune(PartyCare.BattleMedicineImmunity, Build.Id, h)))
            {
                clock.SetImmune(PartyCare.BattleMedicineImmunity, Build.Id, clock.Minutes + Healing.Medicine.BattleMedicineImmunityMinutes, healer);
            }

            var shield = EquippedShield(combatant);
            if (shield != null)
            {
                shield.Damage = combatant.Shield.Damage;
            }
        }

        /// <summary>
        /// Uses left in opened bundles (shots left in a bundle of arrows), by item ID. An opened bundle has already
        /// left the inventory; its remaining uses live here.
        /// </summary>
        public IDictionary<string, int> LooseUses { get; } = new Dictionary<string, int>();

        private int LooseCount(string itemId) => LooseUses.TryGetValue(itemId, out var n) ? n : 0;

        /// <summary>Takes uses of a consumable from the inventory: loose ones first, then opening bundles as needed.</summary>
        public void SpendUses(string itemId, int uses)
        {
            var loose = LooseCount(itemId);
            while (uses > loose)
            {
                var item = PartyCare.Consumables(this).FirstOrDefault(i => i.ItemId == itemId);
                if (item == null)
                {
                    loose = uses;
                    break;
                }

                loose += ((ConsumableData)item.Item).BundleSize;
                PartyCare.TakeOne(this, item);
            }

            loose -= uses;
            if (loose > 0)
            {
                LooseUses[itemId] = loose;
            }
            else
            {
                LooseUses.Remove(itemId);
            }
        }

        private InventoryItem EquippedShield(Combatant combatant)
        {
            var held = Inventory.Equipment.OffHand;
            return combatant.Shield != null && held != null && held.ItemId == combatant.Shield.ItemId ? held : null;
        }

        /// <summary>Backpack grid and equipment. Equipping updates the character at once (armor, shield, Strikes, Bulk).</summary>
        public CharacterInventory Inventory { get; }

        public BuildData Build { get; private set; }

        public BuiltCharacter Built { get; private set; }

        /// <summary>BB-7: the rules this member's feats add to their castings of a spell (Healing Hands), for casting between fights.</summary>
        public IEnumerable<FeatSpellRuleData> SpellRulesFor(string spellId)
        {
            return Built.Feats.Distinct()
                .Select(id => _registry.TryGet<FeatData>(id, out var feat) ? feat : null)
                .Where(f => f != null)
                .SelectMany(f => f.SpellRules)
                .Where(r => r.Spells.Contains(spellId));
        }

        /// <summary>Spell slots, cantrips, focus spells and today's preparation.</summary>
        public Spellcaster Spells { get; private set; }

        public Character Character => Built.Character;

        public string Name => Build.Name;

        public int Level => Build.Level;

        public bool IsCompanion => Build.CompanionId != null;

        /// <summary>XP toward the next level. Can pass 1,000: the level-up waits for the player.</summary>
        public int Experience { get; private set; }

        /// <summary>Levels to take again after a respec (they cost no XP).</summary>
        public int PendingRespecLevels { get; private set; }

        public bool CanLevelUp => Level < Character.MaxLevel && (PendingRespecLevels > 0 || Experience >= ExperienceRules.PerLevel);

        /// <summary>Raised after any change to the build (level-up, respec, equipment), so screens can refresh.</summary>
        public event Action<PartyMember> Changed;

        public void AddExperience(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (Level < Character.MaxLevel)
            {
                Experience += amount;
                Changed?.Invoke(this);
            }
        }

        public LevelUpPlan PlanLevelUp()
        {
            if (!CanLevelUp)
            {
                throw new InvalidOperationException($"{Name} can't level up yet.");
            }

            return new LevelUpPlan(Build, _registry);
        }

        public void LevelUp(LevelUpPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            if (!CanLevelUp || plan.NewLevel != Level + 1)
            {
                throw new InvalidOperationException($"That plan isn't for {Name}'s next level.");
            }

            var build = plan.Apply();
            if (PendingRespecLevels > 0)
            {
                PendingRespecLevels--;
            }
            else
            {
                Experience -= ExperienceRules.PerLevel;
            }

            if (build.Level >= Character.MaxLevel)
            {
                Experience = 0;
            }

            Replace(build);
        }

        /// <summary>Swaps in a changed build (same character) and rebuilds, keeping damage taken.</summary>
        public void Replace(BuildData build)
        {
            if (build == null)
            {
                throw new ArgumentNullException(nameof(build));
            }

            var old = Character;
            var damage = old.MaxHitPoints - old.HitPoints;
            Build = WithEquipment(build);
            Built = CharacterFactory.Create(Build, _registry);
            var oldSpells = Spells;
            Spells = new Spellcaster(Built, _registry);
            AttachItems(Spells);
            Spells.CarryOver(oldSpells);

            // The rebuilt character keeps what happened to the old one: conditions (wounded, drained...), temporary
            // HP, elixirs and damage. Encumbered is worked out again from the new load.
            foreach (var condition in old.Conditions.Active.Where(c => c.PersistentDamage == null && c.Id != ConditionCatalog.Encumbered).ToList())
            {
                Character.Conditions.Add(condition.Definition, condition.Value);
            }

            Character.GainTemporaryHitPoints(old.TemporaryHitPoints);
            Buffs?.Attach(Character);
            ApplyLoyalty();
            Character.SetHitPoints(Character.MaxHitPoints - damage);
            Character.UpdateEncumbrance(Inventory.TotalBulk);
            Changed?.Invoke(this);
        }

        /// <summary>
        /// The build with its equipment fields set from the inventory, so the engine character matches what is worn
        /// and held. Held weapons come first; packed weapons stay usable as Strikes because there's no draw action yet.
        /// </summary>
        private BuildData WithEquipment(BuildData build)
        {
            var copy = build.Clone();
            var equipment = Inventory.Equipment;
            var held = new[] { equipment.MainHand, equipment.OffHand }.Where(i => i?.Item is WeaponData);
            var packed = Inventory.Grid.Items.Where(i => i.Item is WeaponData);
            copy.Weapons = held.Concat(packed).Select(i => i.ItemId).ToList();
            copy.Armor = equipment.Armor?.ItemId;
            copy.Shield = equipment.OffHand?.Item is ShieldData ? equipment.OffHand.ItemId : null;
            copy.Gear = Inventory.Grid.Items.Concat(equipment.Worn)
                .Where(i => !(i.Item is WeaponData) && !(i.Item is ArmorData) && !(i.Item is ShieldData))
                .SelectMany(i => Enumerable.Repeat(i.Spec, i.Quantity)).ToList();
            copy.Worn = equipment.Worn.Select(i => i.ItemId).ToList();
            return copy;
        }

        /// <summary>Lets the spellcaster see scrolls, wands and staves carried, worn or held, and use up scrolls.</summary>
        /// <summary>T-6: whether this member is cut off from their saint (set by the party: the main character's anathema).</summary>
        public Func<bool> CutOffFromSaint { get; set; }

        private void AttachItems(Spellcaster spells)
        {
            spells.CutOffFromSaint = () => CutOffFromSaint?.Invoke() == true;
            spells.Items = () => Inventory.Grid.Items.Concat(Inventory.Equipment.Worn)
                .Concat(new[] { Inventory.Equipment.MainHand, Inventory.Equipment.OffHand }).Where(i => i != null).Distinct();
            spells.UseUp = item => PartyCare.TakeOne(this, item);
        }

        /// <summary>A fresh start (the combat scene's Restart): rebuilt at full HP with no conditions, elixirs or temporary HP.</summary>
        public void StartFresh()
        {
            Buffs.Clear();
            Built = CharacterFactory.Create(Build, _registry);
            var lastPreparation = Spells?.LastPreparation;
            Spells = new Spellcaster(Built, _registry);
            AttachItems(Spells);
            Spells.PrepareDaily(lastPreparation ?? Spells.DefaultPreparation());
            ItemCasting.DailyPreparations(new[] { (Name, Spells) });
            Buffs.Attach(Character);
            Character.UpdateEncumbrance(Inventory.TotalBulk);
            Changed?.Invoke(this);
        }

        /// <summary>Starts over at level 1 with a new build; the lost levels come back as free level-ups (see <see cref="Respec"/>).</summary>
        internal void ResetTo(BuildData levelOneBuild, int levelsToRetake)
        {
            PendingRespecLevels = levelsToRetake;
            Replace(levelOneBuild);
        }
    }
}
