using System;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Game.Spells;
using Crpg.Game.Story;
using Crpg.Rules.Conditions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>4-4: saves write every part of the game state by ID and read it back the same.</summary>
    public class SaveTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static string FixturePath => Path.Combine(UnityEngine.Application.dataPath, "_Project", "Tests", "EditMode", "Fixtures", "save-v1.json");

        private static readonly DateTime SavedAt = new DateTime(2026, 12, 5, 18, 30, 0, DateTimeKind.Utc);

        private static InventoryItem Give(PartyMember member, string itemId, string spellId = null, int quantity = 1)
        {
            var item = new InventoryItem(Registry.Get<ItemData>(itemId), quantity) { Spell = spellId == null ? null : Registry.Get<SpellData>(spellId) };
            Assert.IsTrue(member.Inventory.Grid.TryAdd(item), itemId);
            return item;
        }

        /// <summary>A party with something changed in every part of the state.</summary>
        internal static (PartyState party, LootPile loot) RichGame()
        {
            var party = new PartyState(Registry, 12345);
            foreach (var id in new[] { "build.hero", "build.wren-ashby", "build.vance", "build.quickstart-sorcerer" })
            {
                party.Add(Registry.Get<BuildData>(id).Clone());
            }

            var hero = party.Members[0];
            var wren = party.Members[1];
            var vance = party.Members[2];
            var sorcerer = party.Members[3];

            party.Clock.Advance(90);
            var staff = Give(vance, "item.staff-of-fire");
            Give(vance, "item.1st-rank-scroll", "spell.heal", 2);
            var wand = Give(vance, "item.magic-wand-1st-rank-spell", "spell.sleep");
            PartyCare.Rest(party);
            Assert.AreSame(staff, vance.Spells.PreparedStaff);
            wand.UsedToday = true;
            vance.Spells.Prepared.Expend(0);
            vance.Spells.Focus.Spend();
            var planned = vance.Spells.LastPreparation.Clone();
            planned.Slots.Reverse();
            vance.Spells.ChoosePreparation(planned);
            sorcerer.Spells.Slots.Spend(1);

            hero.AddExperience(400);
            hero.DisabledReactions.Add("reaction.test");
            hero.Character.Conditions.Add(ConditionCatalog.Get(ConditionCatalog.Wounded), 1);
            hero.Character.Conditions.Add(ConditionCatalog.Get(ConditionCatalog.Drained), 1);
            hero.Buffs.Drink(Registry.Get<ConsumableData>("item.cheetahs-elixir-lesser"), party.Clock.Seconds);
            hero.Character.SetHitPoints(hero.Character.MaxHitPoints - 5);
            hero.Character.GainTemporaryHitPoints(3);
            var moved = hero.Inventory.Grid.Items.First();
            hero.Inventory.Grid.Remove(moved);
            Assert.IsTrue(hero.Inventory.Grid.TryPlace(moved, 7, 4));
            hero.LooseUses["item.arrows"] = 6;

            var shield = wren.Inventory.Equipment.OffHand;
            Assert.IsNotNull(shield, "Wren carries a shield");
            shield.Damage = 4;

            party.Stash.Add(new InventoryItem(Registry.Get<ItemData>("item.elixir-of-life-minor"), 2));
            party.Clock.SetImmune(PartyCare.TreatWoundsImmunity, hero.Build.Id, party.Clock.Minutes + 60);
            party.PlaySeconds = 3725.5;

            var standing = party.Standing;
            standing.Meet("faction.grey-company");
            standing.Change("faction.grey-company", 20, "kept the camp safe");
            standing.Change("companion.wren-ashby", -35, "lied to her");
            standing.ChangeMark("favor", "took the whisper's help");
            standing.Change(StandingIds.LawChaos, -12, "broke a curfew");
            standing.IsMarkHidden = true;
            party.Flags.Set("flag.test-gate-opened", true);
            party.Flags.Set("flag.test-gate-visits", 3);
            party.Dialogue.Variables["$asked_about_toll"] = true;

            var loot = new LootPile();
            loot.Add(new InventoryItem(Registry.Get<ItemData>("item.longsword")));
            loot.AddCopper(77);
            return (party, loot);
        }

        private static JObject Save(PartyState party, LootPile loot)
        {
            var header = new SaveHeader { Name = "Before the gate", Kind = SaveKind.Manual, SavedAtUtc = SavedAt };
            var scene = new SceneState
            {
                Scene = "Test_Movement",
                Location = "Test grounds",
                Camera = new CameraState { X = 1, Y = 10, Z = -3, Zoom = 12 },
                Positions = party.Members.Select((m, i) => new PositionState { BuildId = m.Build.Id, X = i, Y = 0, Z = 2 * i, Yaw = 90 }).ToList(),
            };
            return SaveWriter.Write(party, loot, header, scene, "0.1.0-test");
        }

        /// <summary>Saves, loads, saves again: the two files must match exactly.</summary>
        private static (JObject first, LoadedGame loaded, JObject second) RoundTrip(PartyState party, LootPile loot)
        {
            var first = Save(party, loot);
            var loaded = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(first)), Registry);
            var second = Save(loaded.Party, loaded.Loot);
            return (first, loaded, second);
        }

        [Test]
        public void EveryPartOfTheState_SurvivesSaveAndLoad()
        {
            var (party, loot) = RichGame();
            var (first, loaded, second) = RoundTrip(party, loot);

            Assert.IsTrue(JToken.DeepEquals(first, second), "Second save differs:\n" + Diff(first, second));
            Assert.IsEmpty(loaded.Missing);
        }

        [Test]
        public void LoadedGame_HasTheSameNumbers()
        {
            var (party, loot) = RichGame();
            var (_, loaded, _) = RoundTrip(party, loot);
            var p = loaded.Party;
            var hero = p.Members[0];
            var vance = p.Members[2];

            Assert.AreEqual(party.Members.Select(m => m.Build.Id), p.Members.Select(m => m.Build.Id));
            Assert.AreEqual(party.Members[0].Character.HitPoints, hero.Character.HitPoints);
            Assert.AreEqual(3, hero.Character.TemporaryHitPoints);
            Assert.IsTrue(hero.Character.Conditions.Has(ConditionCatalog.Drained));
            Assert.AreEqual(1, hero.Buffs.Active.Count);
            Assert.AreEqual(party.Members[0].Character.Speed, hero.Character.Speed, "the elixir's Speed bonus is back");
            Assert.AreEqual(400, hero.Experience);
            Assert.AreEqual(new GridPosition(7, 4), hero.Inventory.Grid.PositionOf(hero.Inventory.Grid.ItemAt(7, 4)));
            Assert.AreEqual(4, p.Members[1].Inventory.Equipment.OffHand.Damage);
            Assert.IsTrue(vance.Spells.Prepared.Slots[0].Expended);
            Assert.AreEqual(vance.Spells.Focus.Max - 1, vance.Spells.Focus.Current);
            Assert.IsNotNull(vance.Spells.Planned);
            Assert.AreEqual("item.staff-of-fire", vance.Spells.PreparedStaff?.ItemId);
            Assert.AreEqual(1, vance.Spells.PreparedStaff.Charges);
            Assert.IsTrue(vance.Inventory.Grid.Items.Single(i => i.ItemId == "item.magic-wand-1st-rank-spell").UsedToday);
            Assert.AreEqual("spell.heal", vance.Inventory.Grid.Items.Single(i => i.ItemId == "item.1st-rank-scroll").Spell.Id);
            Assert.AreEqual(1, p.Members[3].Spells.Slots.Used(1));
            Assert.AreEqual(12345, p.Purse.Copper);
            Assert.AreEqual(2, p.Stash.Items.Single().Quantity);
            Assert.AreEqual(77, loaded.Loot.Copper);
            Assert.AreEqual(party.Clock.Seconds, p.Clock.Seconds);
            Assert.IsTrue(p.Clock.IsImmune(PartyCare.TreatWoundsImmunity, hero.Build.Id));
            Assert.AreEqual(3725.5, p.PlaySeconds);
            Assert.AreEqual(20, p.Standing.Get("faction.grey-company"));
            Assert.AreEqual(-10, p.Standing.Get("faction.hollow-banners"));
            Assert.IsTrue(p.Standing.HasMet("faction.grey-company"));
            Assert.IsTrue(p.Standing.IsMarkHidden);
            Assert.AreEqual(party.Standing.Log.Count, p.Standing.Log.Count);
            Assert.IsTrue(p.Flags.GetBool("flag.test-gate-opened"));
            Assert.AreEqual(3, p.Flags.GetInt("flag.test-gate-visits"));
            Assert.AreEqual(true, p.Dialogue.Variables["$asked_about_toll"]);
            Assert.AreEqual("Test grounds", loaded.Header.Location);
            Assert.AreEqual(4, loaded.Scene.Positions.Count);
            Assert.AreEqual(12f, loaded.Scene.Camera.Zoom);
        }

        [Test]
        public void WarningState_IsKeptSoItDoesntFireAgainAfterALoad()
        {
            var (party, loot) = RichGame();
            var (_, loaded, _) = RoundTrip(party, loot);
            var warnings = 0;
            loaded.Party.Standing.CompanionWarning += _ => warnings++;

            loaded.Party.Standing.Change("companion.wren-ashby", -2, "test");
            Assert.AreEqual(0, warnings, "Wren already warned at −35");
        }

        [Test]
        public void SaveFile_RefersToContentByIdOnly()
        {
            var (party, loot) = RichGame();
            var text = SaveFormat.Text(Save(party, loot));

            StringAssert.Contains($"\"saveVersion\": {SaveMigrations.CurrentVersion}", text);
            StringAssert.Contains("\"item\": \"item.staff-of-fire\"", text);
            StringAssert.DoesNotContain("Staff of Fire", text, "names aren't saved, only IDs");
            StringAssert.DoesNotContain("sourceFile", text);
        }

        [Test]
        public void V1Fixture_StillLoads()
        {
            Assert.IsTrue(File.Exists(FixturePath), "the v1 fixture save is missing");
            var loaded = SaveReader.Read(SaveFormat.Parse(File.ReadAllText(FixturePath)), Registry);

            Assert.IsEmpty(loaded.Missing);
            Assert.AreEqual(4, loaded.Party.Members.Count);
            Assert.AreEqual("build.hero", loaded.Party.Members[0].Build.Id);
            Assert.AreEqual(400, loaded.Party.Members[0].Experience);
            Assert.AreEqual(20, loaded.Party.Standing.Get("faction.grey-company"));
            Assert.IsTrue(loaded.Party.Flags.GetBool("flag.test-gate-opened"));
            Assert.AreEqual("item.staff-of-fire", loaded.Party.Members[2].Spells.PreparedStaff?.ItemId);
            Assert.AreEqual("Before the gate", loaded.Header.Name);
            Assert.IsTrue(loaded.Party.Members.All(m => m.HeroPoints.Current == 1 && m.HeroPoints.Ask), "v1 saves have no hero points: everyone keeps the starting 1, asking on");
            Assert.AreEqual(PlaythroughMigration.LegacyId("Hero"), loaded.Party.PlaythroughId, "a format 1 save gets its playthrough from the hero's name");
            Assert.AreEqual(loaded.Party.PlaythroughId, loaded.Header.Playthrough);
        }

        [Test]
        public void HeroPoints_AndTheAskToggle_SurviveSaveAndLoad()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            party.Add(Registry.Get<BuildData>("build.tobs").Clone());
            party.Members[0].HeroPoints.Current = 3;
            party.Members[1].HeroPoints.Current = 0;
            party.Members[1].HeroPoints.Ask = false;

            var (_, loaded, _) = RoundTrip(party, new LootPile());
            Assert.AreEqual(3, loaded.Party.Members[0].HeroPoints.Current);
            Assert.IsTrue(loaded.Party.Members[0].HeroPoints.Ask);
            Assert.AreEqual(0, loaded.Party.Members[1].HeroPoints.Current);
            Assert.IsFalse(loaded.Party.Members[1].HeroPoints.Ask);
        }

        /// <summary>Writes the v1 fixture. Run by hand only, once, when the format is first released; never again.</summary>
        [Test, Explicit("Writes the permanent v1 fixture")]
        public void WriteV1Fixture()
        {
            var (party, loot) = RichGame();
            File.WriteAllText(FixturePath, SaveFormat.Text(Save(party, loot)));
        }

        private sealed class AddFieldMigration : ISaveMigration
        {
            public int From => 1;

            public void Upgrade(JObject save) => save["header"]["name"] = save["header"].Value<string>("name") + " (upgraded)";
        }

        [Test]
        public void Migration_UpgradesAnOlderSaveStepByStep()
        {
            var (party, loot) = RichGame();
            var save = Save(party, loot);
            save["saveVersion"] = 1;

            SaveMigrations.Upgrade(save, 2, new ISaveMigration[] { new AddFieldMigration() });

            Assert.AreEqual(2, save.Value<int>("saveVersion"));
            Assert.AreEqual("Before the gate (upgraded)", save["header"].Value<string>("name"));
        }

        [Test]
        public void Playthrough_IsNewForANewParty_AndKeptBySaveAndLoad()
        {
            var (party, loot) = RichGame();
            var other = new PartyState(Registry);
            Assert.AreNotEqual(party.PlaythroughId, other.PlaythroughId, "every new game is its own playthrough");

            var (_, loaded, _) = RoundTrip(party, loot);
            Assert.AreEqual(party.PlaythroughId, loaded.Party.PlaythroughId);
        }

        [Test]
        public void LegacyPlaythrough_IsTheSameForTheSameHero_AndDiffersBetweenHeroes()
        {
            Assert.AreEqual(PlaythroughMigration.LegacyId("Hero"), PlaythroughMigration.LegacyId(" hero "));
            Assert.AreNotEqual(PlaythroughMigration.LegacyId("Hero"), PlaythroughMigration.LegacyId("Wren Ashby"));
        }

        [Test]
        public void NewerSave_IsRefusedWithAClearMessage()
        {
            var (party, loot) = RichGame();
            var save = Save(party, loot);
            save["saveVersion"] = SaveMigrations.CurrentVersion + 1;

            var e = Assert.Throws<SaveTooNewException>(() => SaveReader.Read(save, Registry));
            StringAssert.Contains("newer version of the game", e.Message);
        }

        [Test]
        public void MissingPackAndIds_AreListed_AndKeptInTheNextSave()
        {
            var (party, loot) = RichGame();
            var save = Save(party, loot);
            ((JArray)save["packs"]).Add(new JObject { ["id"] = "dlc-ferry", ["version"] = "1" });
            ((JArray)save["stash"]).Add(new JObject { ["item"] = "item.ferry-key", ["quantity"] = 1 });
            ((JArray)save["party"][0]["items"]).Add(new JObject { ["item"] = "item.ferryman-blade", ["slot"] = "grid" });
            save["standing"]["values"]["faction.ferrymen"] = 15;
            save["flags"]["flag.ferry-burned"] = true;
            var stranger = (JObject)save["party"][1].DeepClone();
            stranger["build"]["id"] = "build.ferry-witch";
            stranger["build"]["classId"] = "class.ferry-witch";
            ((JArray)save["party"]).Add(stranger);

            var loaded = SaveReader.Read(save, Registry);
            CollectionAssert.IsSupersetOf(loaded.Missing, new[] { "pack dlc-ferry", "item.ferry-key", "item.ferryman-blade", "faction.ferrymen", "flag.ferry-burned", "class.ferry-witch" });
            Assert.AreEqual(4, loaded.Party.Members.Count, "the stranger isn't loaded");

            var again = Save(loaded.Party, loaded.Loot);
            var text = SaveFormat.Text(again);
            foreach (var kept in new[] { "item.ferry-key", "item.ferryman-blade", "faction.ferrymen", "flag.ferry-burned", "class.ferry-witch" })
            {
                StringAssert.Contains(kept, text, kept + " was dropped");
            }
        }

        private static string Diff(JToken a, JToken b, string path = "")
        {
            if (JToken.DeepEquals(a, b))
            {
                return string.Empty;
            }

            if (a is JObject oa && b is JObject ob)
            {
                return string.Concat(oa.Properties().Select(p => p.Name).Union(ob.Properties().Select(p => p.Name)).Select(n => Diff(oa[n], ob[n], path + "." + n)));
            }

            if (a is JArray aa && b is JArray ab && aa.Count == ab.Count)
            {
                return string.Concat(aa.Select((x, i) => Diff(x, ab[i], $"{path}[{i}]")));
            }

            return $"{path}: {a?.ToString(Newtonsoft.Json.Formatting.None)} vs {b?.ToString(Newtonsoft.Json.Formatting.None)}\n";
        }
    }
}
