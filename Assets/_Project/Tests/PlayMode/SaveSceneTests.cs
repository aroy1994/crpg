using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Story;
using Crpg.UI.Party;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>4-4 in the test scene: save mid-scene, change things, load, and everything is back.</summary>
    public class SaveSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            GameSession.Clear();
            foreach (var slot in SaveService.Instance.Slots.List())
            {
                SaveService.Instance.Slots.Delete(slot);
            }

            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            HeroPointQuiet.ForSceneParty();
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            GameSession.Clear();
            yield return null;
        }

        private static IEnumerator WaitFor(System.Func<bool> condition, float seconds = 10f)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition() && Time.realtimeSinceStartup - start < seconds)
            {
                yield return null;
            }

            Assert.IsTrue(condition(), "timed out");
        }

        [UnityTest]
        public IEnumerator Quicksave_ThenChanges_ThenQuickload_PutsEverythingBack()
        {
            var service = SaveService.Instance;
            var party = GameSession.PartyForScene();
            var controller = Object.FindAnyObjectByType<PartyController>();
            var hero = party.Members[0];
            var heroView = controller.Members.First(v => v.Slot == 0);

            var savedPosition = heroView.transform.position + new Vector3(3f, 0f, 2f);
            heroView.Agent.Warp(savedPosition);
            hero.Character.SetHitPoints(hero.Character.MaxHitPoints - 4);
            var potion = new InventoryItem(ContentSource.Registry.Get<ItemData>("item.elixir-of-life-minor"), 3);
            Assert.IsTrue(hero.Inventory.Grid.TryAdd(potion));
            party.Standing.Change("faction.grey-company", 15, "test");
            party.Flags.Set("flag.test-gate-visits", 2);
            party.Purse.Add(500);
            var copper = party.Purse.Copper;

            service.QuickSave();
            yield return WaitFor(() => service.Slots.Quicksave() != null);

            heroView.Agent.Warp(savedPosition + new Vector3(-6f, 0f, -4f));
            hero.Character.SetHitPoints(hero.Character.MaxHitPoints);
            hero.Inventory.Grid.Remove(hero.Inventory.Grid.Items.First(i => i.ItemId == "item.elixir-of-life-minor"));
            party.Standing.Change("faction.grey-company", -40, "test");
            party.Flags.Set("flag.test-gate-visits", 9);

            Assert.IsNull(service.Load(service.Slots.Quicksave()));
            yield return WaitFor(() => GameSession.Party != party && Object.FindAnyObjectByType<PartyController>() != null && Object.FindAnyObjectByType<PartyController>() != controller);
            yield return null;
            yield return null;

            var loaded = GameSession.PartyForScene();
            var loadedHero = loaded.Members[0];
            var view = Object.FindAnyObjectByType<PartyController>().Members.First(v => v.Slot == 0);
            Assert.Less(Vector3.Distance(savedPosition, view.transform.position), 0.6f, "the hero is back where they stood");
            Assert.AreEqual(loadedHero.Character.MaxHitPoints - 4, loadedHero.Character.HitPoints);
            Assert.AreEqual(3, loadedHero.Inventory.Grid.Items.Single(i => i.ItemId == "item.elixir-of-life-minor").Quantity);
            Assert.AreEqual(15, loaded.Standing.Get("faction.grey-company"));
            Assert.AreEqual(2, loaded.Flags.GetInt("flag.test-gate-visits"));
            Assert.AreEqual(copper, loaded.Purse.Copper);
            Assert.AreSame(loaded, Object.FindAnyObjectByType<PartyScreens>().Party, "the screens show the loaded party");
        }

        [UnityTest]
        public IEnumerator Combat_BlocksSaving_ButNotTheMenu()
        {
            var service = SaveService.Instance;
            var combat = Object.FindAnyObjectByType<CombatController>();
            combat.StartCombat("test");
            yield return null;

            service.QuickSave();
            yield return null;
            Assert.AreEqual(Crpg.Game.Saves.SaveSlots.CombatMessage, service.LastMessage);
            Assert.IsNull(service.Slots.Quicksave());

            var screens = Object.FindAnyObjectByType<PartyScreens>();
            screens.GameMenu.Open();
            screens.GameMenu.OpenScreen(Crpg.UI.Menu.SaveLoadMode.Save);
            Assert.IsNull(screens.GameMenu.Screen, "the Save screen doesn't open in combat");
            screens.GameMenu.OpenScreen(Crpg.UI.Menu.SaveLoadMode.Load);
            Assert.IsNotNull(screens.GameMenu.Screen, "loading is allowed any time");
            screens.GameMenu.Close();
        }

        [UnityTest]
        public IEnumerator ManualSave_ShowsInTheLoadScreen_WithItsThumbnail()
        {
            var service = SaveService.Instance;
            var screens = Object.FindAnyObjectByType<PartyScreens>();
            service.SaveManual("By the barrels");
            yield return WaitFor(() => service.Slots.List().Any(s => s.Label == "By the barrels"));

            screens.GameMenu.Open();
            screens.GameMenu.OpenScreen(Crpg.UI.Menu.SaveLoadMode.Load);
            var slot = screens.GameMenu.Screen.Slots.Single(s => s.Label == "By the barrels");
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.IsNotNull(slot.ThumbnailPath, "a thumbnail beside the save");
            }

            Assert.AreEqual("Test grounds", slot.Header.Location);
            screens.GameMenu.Close();
        }
    }
}
