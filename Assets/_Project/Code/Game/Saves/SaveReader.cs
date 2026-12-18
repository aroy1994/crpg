using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Rules.Conditions;
using Newtonsoft.Json.Linq;

namespace Crpg.Game.Saves
{
    /// <summary>A save read back into game objects, with anything the loaded content couldn't account for.</summary>
    public sealed class LoadedGame
    {
        public PartyState Party { get; set; }

        public LootPile Loot { get; set; }

        public SaveHeader Header { get; set; }

        public SceneState Scene { get; set; }

        /// <summary>DD-3: the bodies in the saved scene (empty for older saves).</summary>
        public BodyList Bodies { get; set; } = new BodyList();

        public string GameVersion { get; set; }

        /// <summary>Packs and IDs the save uses that aren't loaded; their data is kept and saved again.</summary>
        public List<string> Missing { get; } = new List<string>();
    }

    /// <summary>
    /// Reads a save: migrates the raw JSON to the current version, then rebuilds the party and story state. Content
    /// that isn't loaded doesn't stop the load: it's listed in <see cref="LoadedGame.Missing"/> and kept as raw JSON
    /// so the next save still has it.
    /// </summary>
    public static class SaveReader
    {
        public static SaveHeader ReadHeader(JObject raw)
        {
            SaveMigrations.Upgrade(raw);
            return SaveFormat.From<SaveHeader>(raw["header"] ?? new JObject());
        }

        public static LoadedGame Read(JObject raw, ContentRegistry registry)
        {
            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            SaveMigrations.Upgrade(raw);
            var file = SaveFormat.From<SaveFile>(raw);
            var result = new LoadedGame { Header = file.Header, Scene = file.Scene, GameVersion = file.GameVersion };
            var missing = new SortedSet<string>(StringComparer.Ordinal);
            var loadedPacks = new HashSet<string>(registry.All.Select(i => i.Pack).Concat(registry.Packs.Select(p => p.ShortName)));
            foreach (var pack in file.Packs.Where(p => !loadedPacks.Contains(p.Id)))
            {
                missing.Add($"pack {pack.Id}");
            }

            var party = new PartyState(registry, Math.Max(0, file.Copper));
            party.PlaySeconds = file.Header?.PlaySeconds ?? 0;
            if (!string.IsNullOrEmpty(file.Header?.Playthrough))
            {
                party.PlaythroughId = file.Header.Playthrough;
            }

            party.Difficulty = System.Enum.TryParse<Combat.Difficulty>(file.Difficulty ?? "normal", true, out var difficulty) ? difficulty : Combat.Difficulty.Normal;
            party.Clock.Restore(file.Clock.Seconds, file.Clock.LastRestStarted, file.Clock.Immunities);
            foreach (var raw0 in file.Party)
            {
                ReadMember(party, raw0, registry, missing);
            }

            foreach (var token in file.Stash)
            {
                var item = ReadItem(token, registry, missing);
                if (item != null)
                {
                    party.Stash.Add(item);
                }
                else
                {
                    party.KeptStash.Add(token.DeepClone());
                }
            }

            var loot = new LootPile();
            foreach (var token in file.Loot.Items)
            {
                var item = ReadItem(token, registry, missing);
                if (item != null)
                {
                    loot.Add(item);
                }
                else
                {
                    party.KeptLoot.Add(token.DeepClone());
                }
            }

            loot.AddCopper(file.Loot.Copper);
            var missingStanding = new List<string>();
            party.Standing.Import(file.Standing, missingStanding);
            missing.UnionWith(missingStanding);
            party.Flags.Import(file.Flags);
            party.BeatenEncounters.Clear();
            party.BeatenEncounters.UnionWith(file.BeatenEncounters ?? new List<string>());
            party.Library.Import(file.Library);
            // EE-1: kept as saved (an area from a pack that's gone comes back with it); older saves count the areas their flags show.
            party.VisitedAreas.Clear();
            if (file.VisitedAreas != null)
            {
                party.VisitedAreas.UnionWith(file.VisitedAreas);
            }
            else
            {
                Travel.TravelPlanner.MarkVisitedFromFlags(party, registry);
            }

            ReadWorldObjects(party.WorldObjects, file.WorldObjects, registry, missing);
            party.Thefts.Import(file.Thefts);
            party.Trade.Import(file.Trade);
            party.Lore.Import(file.Encyclopedia);
            party.People.Import(file.People);
            party.Activities.Import(file.Activities);
            party.WeatherOverride = Enum.TryParse<Crpg.Game.World.WeatherKind>(file.WeatherOverride ?? string.Empty, true, out var weather) ? weather : (Crpg.Game.World.WeatherKind?)null;
            Holdings.HoldingSave.Import(party, file.Holdings, missing);
            missing.UnionWith(party.Flags.Undeclared.Keys);
            var missingQuests = new List<string>();
            party.Quests.Import(file.Quests, missingQuests);
            missing.UnionWith(missingQuests);
            party.Dialogue = file.Dialogue == null ? new Crpg.Game.Dialogue.DialogueState() : SaveFormat.From<Crpg.Game.Dialogue.DialogueState>(file.Dialogue) ?? new Crpg.Game.Dialogue.DialogueState();

            result.Party = party;
            result.Loot = loot;
            result.Bodies = ReadBodies(file.Scene?.Bodies, registry, missing);
            result.Missing.AddRange(missing);
            return result;
        }

        private static void ReadMember(PartyState party, JObject raw, ContentRegistry registry, ISet<string> missing)
        {
            MemberState state;
            BuildData build;
            try
            {
                state = SaveFormat.From<MemberState>(raw);
                build = state.Build.ToObject<BuildData>(SaveFormat.Content);
            }
            catch (Exception e) when (e is Newtonsoft.Json.JsonException || e is ArgumentException)
            {
                missing.Add("a character the game can't read");
                party.KeptMembers.Add(raw.DeepClone());
                return;
            }

            var unknown = build.References().Select(r => r.TargetId).Where(id => id != null && !registry.Contains(id)).ToList();
            if (unknown.Count > 0 || (!state.AtCamp && party.Members.Count >= PartyState.MaxMembers))
            {
                missing.UnionWith(unknown);
                party.KeptMembers.Add(raw.DeepClone());
                return;
            }

            var member = state.AtCamp ? party.AddToCamp(build) : party.Add(build);
            var placed = new Dictionary<int, InventoryItem>();
            member.RestoreInventory(() =>
            {
                for (var i = 0; i < state.Items.Count; i++)
                {
                    var token = state.Items[i];
                    var item = ReadItem(token, registry, missing);
                    if (item == null)
                    {
                        member.KeptItems.Add(token.DeepClone());
                        continue;
                    }

                    Place(member.Inventory, item, SaveFormat.From<ItemState>(token));
                    placed[i] = item;
                }
            });

            member.RestoreProgress(state.Experience, state.PendingRespecLevels);
            member.DisabledReactions.Clear();
            member.DisabledReactions.UnionWith(state.DisabledReactions);
            member.DailyUses.Clear();
            member.DailyUses.UnionWith(state.DailyUses ?? new List<string>());
            if (state.HeroPoints.HasValue)
            {
                member.HeroPoints.Current = state.HeroPoints.Value;
            }

            member.HeroPoints.Ask = state.AskHeroPoints ?? true;
            member.Activity = System.Enum.TryParse<Crpg.Game.Exploration.ExplorationActivity>(state.Activity ?? string.Empty, out var activity) ? activity : Crpg.Game.Exploration.ExplorationActivity.None;
            member.BrokenPicks = state.BrokenPicks;
            member.LightOrbOn = state.LightOrb ?? true;
            foreach (var saved in state.Afflictions ?? new List<AfflictionSave>())
            {
                // An affliction from a content pack that's no longer installed is dropped, like a missing item.
                var definition = Crpg.Rules.Afflictions.AfflictionCatalog.Find(saved.Id);
                if (definition != null)
                {
                    member.Character.Afflictions.Restore(Crpg.Rules.Afflictions.AfflictionState.Restore(definition, saved.Dc, saved.Stage, saved.StageAfterOnset,
                        saved.OnsetRemaining, saved.Elapsed, saved.InStage, saved.StageLength, saved.SuccessesInARow, saved.Cleansed));
                }
            }

            member.LooseUses.Clear();
            foreach (var pair in state.LooseUses.Where(p => registry.Contains(p.Key)))
            {
                member.LooseUses[pair.Key] = pair.Value;
            }

            member.Spells.Restore(state.Spells);
            member.Spells.PreparedStaff = state.PreparedStaff.HasValue && placed.TryGetValue(state.PreparedStaff.Value, out var staff) ? staff : null;

            var c = member.Character;
            foreach (var condition in c.Conditions.Active.Select(i => i.Id).ToList())
            {
                c.Conditions.Remove(condition);
            }

            foreach (var condition in state.Conditions)
            {
                if (ConditionCatalog.IsLoaded && ConditionCatalog.All.Any(d => d.Id == condition.Id))
                {
                    c.Conditions.Add(ConditionCatalog.Get(condition.Id), condition.Value);
                }
                else
                {
                    missing.Add(condition.Id);
                }
            }

            member.Buffs.Clear();
            foreach (var elixir in state.Elixirs)
            {
                if (registry.TryGet<ConsumableData>(elixir.Item, out var item) && item.Elixir != null)
                {
                    member.Buffs.Restore(item, elixir.EndsAtSecond);
                }
                else
                {
                    missing.Add(elixir.Item);
                }
            }

            c.RemoveTemporaryHitPoints();
            c.GainTemporaryHitPoints(state.TemporaryHitPoints);
            c.UpdateEncumbrance(member.Inventory.TotalBulk);
            c.SetHitPoints(c.MaxHitPoints - state.Damage);
        }

        private static void Place(CharacterInventory inventory, InventoryItem item, ItemState state)
        {
            if (state.Slot != null && state.Slot != ItemState.Grid && Enum.TryParse<EquipSlot>(state.Slot, true, out var slot)
                && inventory.Equipment.WhyNot(item, slot) == null)
            {
                foreach (var displaced in inventory.Equipment.Equip(item, slot))
                {
                    inventory.Grid.TryAdd(displaced);
                }

                return;
            }

            if (!inventory.Grid.TryPlace(item, state.X, state.Y))
            {
                inventory.Grid.TryAdd(item);
            }
        }

        /// <summary>DD-4: the world objects the party has touched; an opened container gets back what was left in it.</summary>
        public static void ReadWorldObjects(WorldObjectLedger ledger, IEnumerable<WorldObjectState> saved, ContentRegistry registry, ISet<string> missing)
        {
            ledger.Clear();
            foreach (var state in saved ?? Enumerable.Empty<WorldObjectState>())
            {
                if (string.IsNullOrEmpty(state?.Id))
                {
                    continue;
                }

                var record = ledger.For(state.Id);
                record.Taken = state.Taken;
                record.Searched = state.Searched;
                record.Unlocked = state.Unlocked;
                record.Stolen = state.Stolen;
                if (state.Items != null)
                {
                    record.Pile = new LootPile();
                    foreach (var token in state.Items)
                    {
                        var item = ReadItem(token, registry, missing);
                        if (item != null)
                        {
                            record.Pile.Add(item);
                        }
                    }

                    record.Pile.AddCopper(state.Copper);
                }
            }
        }

        /// <summary>DD-3: the saved bodies with what's left on them. An item whose content isn't loaded is dropped (and listed as missing).</summary>
        public static BodyList ReadBodies(IEnumerable<BodyState> saved, ContentRegistry registry, ISet<string> missing)
        {
            var bodies = new BodyList();
            foreach (var state in saved ?? Enumerable.Empty<BodyState>())
            {
                if (string.IsNullOrEmpty(state?.Id) || bodies.Find(state.Id) != null)
                {
                    continue;
                }

                var body = new Body(state.Id, state.Creature, state.Name, state.X, state.Y, state.Z) { Searched = state.Searched };
                foreach (var token in state.Items ?? new List<JToken>())
                {
                    var item = ReadItem(token, registry, missing);
                    if (item != null)
                    {
                        body.Pile.Add(item);
                    }
                }

                body.Pile.AddCopper(state.Copper);
                bodies.Add(body);
            }

            return bodies;
        }

        /// <summary>An item from its saved state, or null when its item or spell isn't loaded (those IDs go to <paramref name="missing"/>).</summary>
        private static InventoryItem ReadItem(JToken token, ContentRegistry registry, ISet<string> missing)
        {
            var state = SaveFormat.From<ItemState>(token);
            if (state?.Item == null || !registry.TryGet<ItemData>(state.Item, out var data))
            {
                missing.Add(state?.Item ?? "an unreadable item");
                return null;
            }

            SpellData spell = null;
            if (state.Spell != null && !registry.TryGet(state.Spell, out spell))
            {
                missing.Add(state.Spell);
                return null;
            }

            var quantity = data.Stacks() ? Math.Max(1, state.Quantity) : 1;
            return new InventoryItem(data, quantity)
            {
                Spell = spell,
                Damage = state.Damage,
                Charges = state.Charges,
                UsedToday = state.UsedToday,
            };
        }
    }
}
