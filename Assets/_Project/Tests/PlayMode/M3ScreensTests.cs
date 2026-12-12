using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Inventory;
using Crpg.Rules.Statistics;
using Crpg.UI.Creation;
using Crpg.UI.Party;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>M3 in the running game: creation, the character sheet, levelling up, and the inventory.</summary>
    public class M3ScreensTests
    {
        private const string CreationScenePath = "Assets/_Project/Scenes/CharacterCreation.unity";
        private const string PlayScenePath = "Assets/_Project/Scenes/Test_Movement.unity";

        [UnityTest]
        public IEnumerator Creation_WithScriptedChoices_StartsTheGameWithTheCharacter()
        {
            yield return Load(CreationScenePath);
            var screen = Object.FindAnyObjectByType<CharacterCreationScreen>();
            var view = screen.View;
            var draft = view.Draft;

            draft.SetAncestry("ancestry.human");
            draft.HeritageId = "heritage.versatile-human";
            draft.SetBackground("background.guard");
            draft.SetClass("class.fighter");
            draft.AncestryFreeBoosts.AddRange(new[] { CoreAttribute.Strength, CoreAttribute.Constitution });
            draft.BackgroundBoost = CoreAttribute.Strength;
            draft.BackgroundFreeBoost = CoreAttribute.Dexterity;
            draft.KeyAttribute = CoreAttribute.Strength;
            draft.FreeBoosts.AddRange(new[] { CoreAttribute.Strength, CoreAttribute.Dexterity, CoreAttribute.Constitution, CoreAttribute.Wisdom });
            draft.ClassOneOfSkill = "skill.athletics";
            draft.FreeSkills.AddRange(new[] { "skill.medicine", "skill.survival", "skill.acrobatics" });
            for (var i = 0; i < draft.FeatSlots.Count; i++)
            {
                draft.SetFeat(i, draft.FeatOptions(i).First(f => !draft.Feats.Contains(f.Id) && f.Choice == null).Id);
            }

            draft.Appearance.Hair = "hair.long";
            draft.Portrait = CreationCatalog.Portraits[3].Id;
            draft.Name = "Test Champion";

            // Walk the steps with the Next button, as a player would, then finish on Review.
            while (view.Step != CreationStep.Review)
            {
                view.Next();
            }

            CollectionAssert.IsEmpty(draft.Steps.SelectMany(draft.Problems));
            view.Next();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.NewGameScene, 20f);
            yield return null;

            var main = GameSession.Party.MainCharacter;
            Assert.AreEqual("Test Champion", main.Name);
            Assert.AreEqual("class.fighter", main.Build.ClassId);
            Assert.AreEqual(GameSession.PlayerBuildId, main.Build.Id);
            Assert.AreEqual(4, main.Character.Attributes[CoreAttribute.Strength]);
            Assert.AreEqual(1, GameSession.Party.Members.Count, "T-3: the story starts the main character alone");
        }

        [UnityTest]
        public IEnumerator Sheet_Opens_AndLevelsUpOnce()
        {
            GameSession.NewGame(ContentSource.Registry.Get<BuildData>("build.quickstart-rogue").Clone(), withTestCompanions: true);
            yield return Load(PlayScenePath);
            var screens = Object.FindAnyObjectByType<PartyScreens>();
            screens.Select(0);
            screens.OpenSheet();
            Assert.IsTrue(screens.SheetOpen);
            screens.Sheet.ShowTab(SheetTab.Skills);
            screens.Sheet.ShowTab(SheetTab.FeatsAndFeatures);
            screens.Sheet.ShowTab(SheetTab.Spells);
            screens.Sheet.ShowTab(SheetTab.Conditions);
            screens.Sheet.ShowTab(SheetTab.Summary);
            yield return null;

            var member = screens.SelectedMember;
            var hpBefore = member.Character.MaxHitPoints;
            member.AddExperience(1000);
            screens.OpenLevelUp(member);
            Assert.IsNotNull(screens.LevelUp, "the level-up screen opens");
            var plan = screens.LevelUp.Plan;
            plan.SkillIncreases.AddRange(plan.SkillIncreaseOptions.Take(plan.SkillIncreaseCount));
            for (var i = 0; i < plan.FeatSlots.Count; i++)
            {
                plan.SetFeat(i, plan.FeatOptions(i).First(f => f.Choice == null).Id);
            }

            screens.LevelUp.Render();
            screens.LevelUp.Confirm();
            yield return null;

            Assert.AreEqual(2, member.Level);
            Assert.AreEqual(0, member.Experience);
            Assert.AreEqual(hpBefore + 8 + member.Character.Attributes[CoreAttribute.Constitution], member.Character.MaxHitPoints, "rogue: 8 + Con per level");
            Assert.IsNull(screens.LevelUp, "the screen closes");
        }

        [UnityTest]
        public IEnumerator Inventory_MovesAnItemInTheGrid_ThenEquipsIt()
        {
            GameSession.NewGame(ContentSource.Registry.Get<BuildData>("build.quickstart-fighter").Clone(), withTestCompanions: true);
            yield return Load(PlayScenePath);
            var screens = Object.FindAnyObjectByType<PartyScreens>();
            screens.Select(0);
            screens.OpenInventory();
            var member = screens.SelectedMember;
            var inventory = member.Inventory;

            var dagger = new InventoryItem(ContentSource.Registry.Get<ItemData>("item.dagger"));
            Assert.IsTrue(inventory.Grid.TryAdd(dagger));
            var gridTarget = DropTarget.Grid(member, InventoryView.CellSize);
            var cellPoint = new Vector2(4.5f, 2.5f) * InventoryView.CellSize; // the middle of cell (4, 2)
            Assert.IsNull(screens.Drag.Drop(ItemSource.InGrid(inventory, dagger), gridTarget, cellPoint));
            Assert.AreEqual(new GridPosition(4, 2), inventory.Grid.PositionOf(dagger));

            var longsword = inventory.Equipment.MainHand;
            Assert.IsNull(screens.Drag.Drop(ItemSource.InGrid(inventory, dagger), DropTarget.InSlot(member, EquipSlot.MainHand)));
            Assert.AreSame(dagger, inventory.Equipment.MainHand);
            Assert.IsTrue(inventory.Grid.Contains(longsword), "the longsword went into the pack");
            Assert.AreEqual("item.dagger", member.Build.Weapons[0], "the character's Strikes follow the hands");

            var combat = Object.FindAnyObjectByType<Crpg.Unity.Combat.CombatController>();
            var view = combat.Views.First(v => combat.MemberOf(v) == member);
            Assert.AreEqual("item.dagger", view.Combatant.Weapons.First().Id, "the scene's combatant was rebuilt");
            yield return null;
        }

        private static IEnumerator Load(string path)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
            yield return null;
            yield return null;
        }

        private static IEnumerator WaitFor(System.Func<bool> condition, float seconds)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition() && Time.realtimeSinceStartup - start < seconds)
            {
                yield return null;
            }
        }
    }
}
