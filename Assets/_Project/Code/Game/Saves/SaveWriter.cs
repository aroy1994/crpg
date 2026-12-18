using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Newtonsoft.Json.Linq;

namespace Crpg.Game.Saves
{
    /// <summary>Turns the game's state into a save file. The Unity side supplies what only it knows (scene, positions, thumbnail).</summary>
    public static class SaveWriter
    {
        /// <summary>Version written for content that didn't come with a pack manifest (hand-built registries in tests).</summary>
        public const string DefaultPackVersion = "1";

        public static JObject Write(PartyState party, LootPile loot, SaveHeader header, SceneState scene, string gameVersion)
        {
            if (party == null)
            {
                throw new ArgumentNullException(nameof(party));
            }

            header = header ?? new SaveHeader();
            header.PlaySeconds = party.PlaySeconds;
            header.PartyLevel = party.Members.Select(m => m.Level).DefaultIfEmpty(1).Max();
            header.Location = header.Location ?? scene?.Location;
            header.Playthrough = party.PlaythroughId;
            var file = new SaveFile
            {
                SaveVersion = SaveMigrations.CurrentVersion,
                GameVersion = gameVersion,
                Packs = PacksOf(party.Registry),
                Header = header,
                Scene = scene ?? new SceneState(),
                Difficulty = party.Difficulty.ToString().ToLowerInvariant(),
                Clock = new ClockState
                {
                    Seconds = party.Clock.Seconds,
                    LastRestStarted = party.Clock.LastRestStarted,
                    Immunities = party.Clock.Immunities.ToDictionary(p => p.Key, p => p.Value),
                },
                Party = party.Members.Select(Member)
                    .Concat(party.Camp.Select(m => { var o = Member(m); o["atCamp"] = true; return o; }))
                    .Concat(party.KeptMembers.Select(k => (JObject)k.DeepClone())).ToList(),
                Stash = party.Stash.Items.Select(i => (JToken)Item(i, null, null)).Concat(party.KeptStash.Select(k => k.DeepClone())).ToList(),
                Copper = party.Purse.Copper,
                Loot = new LootState
                {
                    Items = (loot?.Items ?? new List<InventoryItem>()).Select(i => (JToken)Item(i, null, null)).Concat(party.KeptLoot.Select(k => k.DeepClone())).ToList(),
                    Copper = loot?.Copper ?? 0,
                },
                Standing = party.Standing.Export(),
                Flags = new Dictionary<string, object>(party.Flags.Export()),
                BeatenEncounters = party.BeatenEncounters.OrderBy(id => id, System.StringComparer.Ordinal).ToList(),
                VisitedAreas = party.VisitedAreas.OrderBy(id => id, System.StringComparer.Ordinal).ToList(),
                Library = party.Library.Export(),
                WorldObjects = WriteWorldObjects(party.WorldObjects),
                Thefts = party.Thefts.Export(),
                Trade = party.Trade.Export(),
                Encyclopedia = party.Lore.Export(),
                People = party.People.Export(),
                Activities = party.Activities.Export(),
                WeatherOverride = party.WeatherOverride?.ToString().ToLowerInvariant(),
                Holdings = Holdings.HoldingSave.Export(party),
                Quests = party.Quests.Export(),
                Dialogue = SaveFormat.ToJson(party.Dialogue),
            };
            return SaveFormat.ToJson(file);
        }

        private static JObject Section(PartyState party, string name)
        {
            return party.SaveSections.TryGetValue(name, out var section) && section is JObject o ? (JObject)o.DeepClone() : new JObject();
        }

        private static JObject Member(PartyMember member)
        {
            var c = member.Character;
            var items = new List<JToken>();
            int? staff = null;
            void Add(InventoryItem item, string slot, GridPosition? at)
            {
                if (item == member.Spells.PreparedStaff)
                {
                    staff = items.Count;
                }

                items.Add(Item(item, slot, at));
            }

            var equipment = member.Inventory.Equipment;
            foreach (var (slot, item) in new[] { (EquipSlot.Armor, equipment.Armor), (EquipSlot.MainHand, equipment.MainHand), (EquipSlot.OffHand, equipment.OffHand) })
            {
                if (item != null)
                {
                    Add(item, SlotName(slot), null);
                }
            }

            foreach (var item in equipment.Worn)
            {
                Add(item, SlotName(EquipSlot.Worn), null);
            }

            foreach (var item in member.Inventory.Grid.Items)
            {
                Add(item, ItemState.Grid, member.Inventory.Grid.PositionOf(item));
            }

            items.AddRange(member.KeptItems.Select(k => k.DeepClone()));
            var state = new MemberState
            {
                Build = JObject.FromObject(member.Build, SaveFormat.Content),
                Experience = member.Experience,
                PendingRespecLevels = member.PendingRespecLevels,
                Damage = c.MaxHitPoints - c.HitPoints,
                TemporaryHitPoints = c.TemporaryHitPoints,
                Conditions = c.Conditions.Active.Where(i => i.PersistentDamage == null).Select(i => new ConditionState { Id = i.Id, Value = i.Value }).ToList(),
                Elixirs = member.Buffs.Active.Select(b => new ElixirState { Item = b.Item.Id, EndsAtSecond = b.EndsAtSecond }).ToList(),
                DisabledReactions = member.DisabledReactions.OrderBy(r => r, StringComparer.Ordinal).ToList(),
                DailyUses = member.DailyUses.OrderBy(r => r, StringComparer.Ordinal).ToList(),
                HeroPoints = member.HeroPoints.Current,
                AskHeroPoints = member.HeroPoints.Ask,
                Activity = member.Activity == Crpg.Game.Exploration.ExplorationActivity.None ? null : member.Activity.ToString(),
                BrokenPicks = member.BrokenPicks,
                LightOrb = member.LightOrbOn,
                Afflictions = member.Character.Afflictions.Active.Select(a => new AfflictionSave
                {
                    Id = a.Definition.Id,
                    Dc = a.Dc,
                    Stage = a.Stage,
                    StageAfterOnset = a.StageAfterOnset,
                    OnsetRemaining = a.OnsetRemainingSeconds,
                    Elapsed = a.ElapsedSeconds,
                    InStage = a.SecondsInStage,
                    StageLength = a.StageLengthSeconds,
                    SuccessesInARow = a.SuccessesInARow,
                    Cleansed = a.Cleansed,
                }).ToList(),
                LooseUses = new Dictionary<string, int>(member.LooseUses),
                Spells = member.Spells.Capture(),
                PreparedStaff = staff,
                Items = items,
            };
            return SaveFormat.ToJson(state);
        }

        public static string SlotName(EquipSlot slot) => char.ToLowerInvariant(slot.ToString()[0]) + slot.ToString().Substring(1);

        /// <summary>DD-4: the world objects the party has touched.</summary>
        public static List<WorldObjectState> WriteWorldObjects(WorldObjectLedger ledger)
        {
            return ledger.All.Where(r => r.Taken || r.Searched || r.Unlocked || r.Stolen).Select(r => new WorldObjectState
            {
                Id = r.Id,
                Taken = r.Taken,
                Searched = r.Searched,
                Unlocked = r.Unlocked,
                Stolen = r.Stolen,
                Items = r.Searched && r.Pile != null ? r.Pile.Items.Select(i => (JToken)Item(i, null, null)).ToList() : null,
                Copper = r.Searched && r.Pile != null ? r.Pile.Copper : 0,
            }).ToList();
        }

        /// <summary>DD-3: the bodies of the current scene, for its saved state.</summary>
        public static List<BodyState> WriteBodies(BodyList bodies)
        {
            return (bodies?.All ?? new List<Body>()).Select(b => new BodyState
            {
                Id = b.Id,
                Creature = b.CreatureId,
                Name = b.Name,
                X = b.X,
                Y = b.Y,
                Z = b.Z,
                Searched = b.Searched,
                Items = b.Pile.Items.Select(i => (JToken)Item(i, null, null)).ToList(),
                Copper = b.Pile.Copper,
            }).ToList();
        }

        private static JObject Item(InventoryItem item, string slot, GridPosition? at)
        {
            return SaveFormat.ToJson(new ItemState
            {
                Item = item.ItemId,
                Spell = item.Spell?.Id,
                Quantity = item.Quantity,
                Damage = item.Damage,
                Charges = item.Charges,
                UsedToday = item.UsedToday,
                Slot = slot,
                X = at?.X ?? 0,
                Y = at?.Y ?? 0,
            });
        }

        /// <summary>4-10: the installed packs by short name and their manifest versions (plus any pack named only by content).</summary>
        private static List<PackState> PacksOf(ContentRegistry registry)
        {
            var versions = registry.Packs.ToDictionary(p => p.ShortName, p => p.Version);
            return versions.Keys.Concat(registry.All.Select(i => i.Pack)).Distinct().OrderBy(p => p, StringComparer.Ordinal)
                .Select(p => new PackState { Id = p, Version = versions.TryGetValue(p, out var v) ? v : DefaultPackVersion }).ToList();
        }
    }
}
