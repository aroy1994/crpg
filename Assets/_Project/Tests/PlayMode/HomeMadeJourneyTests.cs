using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Saves;
using Crpg.Rules.Statistics;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// P-1: a home-made character (made the way character creation makes one, not a Quick Start build) plays from the
    /// opening through the Deep Gallery, the rat fights and Dace to the chapel, saving on the way (a manual save and an
    /// autosave), then loads each save and lands where it was made. Run it in the built player:
    /// -runTests -testPlatform StandaloneWindows64 -testFilter Crpg.Tests.PlayMode.HomeMadeJourneyTests
    /// </summary>
    public class HomeMadeJourneyTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            SaveFolderSetup.UseTestOptions();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            GameSession.Clear();
            SaveFolderSetup.UseTestOptions();
            yield return null;
        }

        private static PartyController Party => Object.FindAnyObjectByType<PartyController>();

        /// <summary>A human fighter with every creation step filled in, as the creation screens would.</summary>
        internal static BuildData HomeMadeFighter()
        {
            var draft = new CharacterDraft(ContentSource.Registry);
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

            draft.Name = "Hale Marrow";
            foreach (var step in draft.Steps)
            {
                CollectionAssert.IsEmpty(draft.Problems(step), "creation step " + step);
            }

            return draft.ToBuild(GameSession.PlayerBuildId);
        }

        [UnityTest]
        public IEnumerator AHomeMadeCharacter_PlaysToTheChapel_SavingOnTheWay_AndTheSavesLoad()
        {
            VirtualInput.RequireScreen();
            GameSession.NewGame(HomeMadeFighter());
            GameSession.BeginNewGame();
            yield return OpeningSceneTests.WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Opening && Party != null, "the opening");
            HeroPointQuiet.ForSceneParty();
            var party = GameSession.PartyForScene();
            var hero = party.MainCharacter;
            Assert.AreEqual("player", hero.Build.Pack, "a home-made character");
            Assert.IsNotNull(hero.Inventory.Equipment.MainHand, "fix 4: it starts with a weapon in hand");
            Assert.IsNotNull(hero.Inventory.Equipment.Armor, "and armor on");
            Assert.Greater(party.Purse.Copper, 0, "and money");

            yield return OpeningSceneTests.Talk("the opening's first lines", OpeningSceneTests.Prefer());
            // PT-2: Coombs at the mine mouth, in through the adit, and the blast at the face.
            yield return OpeningSceneTests.ThroughTheBlast();
            Assert.IsTrue(party.Flags.GetBool("flag.m1-blast"));

            // A manual save in the Deep Gallery, before the rats.
            yield return new WaitForSeconds(0.5f);
            var service = SaveService.Instance;
            SaveResult manual = null;
            service.SaveManual("Deep Gallery", done: r => manual = r);
            yield return OpeningSceneTests.WaitFor(() => manual != null, "the manual save", 10f);
            Assert.IsTrue(manual.Saved, "the manual save: " + manual.Message);
            var savedAt = Party.Leader.transform.position;
            var manualAt = System.DateTime.UtcNow;

            OpeningSceneTests.Warp(new Vector3(51f, 0f, 0f));
            yield return OpeningSceneTests.Talk("the collapse", OpeningSceneTests.Prefer());
            yield return OpeningSceneTests.Fight("encounter.opening-rat", required: true);
            yield return OpeningSceneTests.Fight("encounter.opening-rat-tunnel", required: false);
            Assert.IsTrue(Object.FindAnyObjectByType<Crpg.Unity.Combat.CombatController>().Views
                .Any(v => v.Combatant != null && v.Combatant.Weapons.Any(w => w.Id == Crpg.Game.Combat.CombatantFactory.FistId)), "an unarmed Strike is listed");

            OpeningSceneTests.Warp(new Vector3(23f, 0f, 0f));
            yield return OpeningSceneTests.Talk("the injured miner", OpeningSceneTests.Prefer("carry you"));

            // An autosave since the fights (one held back because another was made moments before is made a little later).
            yield return OpeningSceneTests.WaitFor(() => service.Slots.List().Any(s => s.Kind == SaveKind.Auto && s.Header != null && s.Header.SavedAtUtc > manualAt), "an autosave after the fights", 45f);
            var autosave = service.Slots.List().Where(s => s.Kind == SaveKind.Auto).OrderByDescending(s => s.Header?.SavedAtUtc ?? System.DateTime.MinValue).First();
            Debug.Log($"P1 journey: autosave \"{autosave.Label}\" at {autosave.Header?.Location}, {autosave.Header?.SavedAtUtc}");

            // Z-2: clicks no longer pass through the Victory box, so close it as a player would.
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            var goOn = VirtualInput.FindButton(screens.Root, "Continue");
            if (goOn != null && goOn.worldBound.width > 1f)
            {
                yield return VirtualInput.ClickButton(goOn, "Continue");
                yield return new WaitForSeconds(0.3f);
            }

            // Out by the ladder, with a real click.
            var ladder = Object.FindObjectsByType<Crpg.Unity.World.Interactable>(FindObjectsSortMode.None)
                // PT-2 added "Into the mine" at the mine mouth, so the opening has two walk spots now.
                .Single(i => i.Kind == Crpg.Unity.World.InteractableKind.Walk && i.DisplayName == "Ladder up");
            // The pointer was left wherever the last button was; at a screen edge it pans the camera away while the
            // test waits. Park it mid-screen and look at the hero again, as a player would before clicking the ladder.
            yield return VirtualInput.Point(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            Object.FindAnyObjectByType<Crpg.Unity.Movement.IsometricCameraRig>().LookAt(Object.FindAnyObjectByType<PartyController>().Leader.transform.position);
            yield return new WaitForSeconds(0.5f);
            var ladderPoint = VirtualInput.ScreenPointOf(ladder.GetComponent<Collider>().bounds.center);
            yield return VirtualInput.Point(ladderPoint);
            var ladderHits = Physics.RaycastAll(Camera.main.ScreenPointToRay(ladderPoint), 500f).OrderBy(h => h.distance).Select(h => $"{h.collider.name}{(h.collider.isTrigger ? " (trigger)" : "")}");
            var fight = Object.FindAnyObjectByType<Crpg.Unity.Combat.CombatController>();
            Debug.Log($"P1 journey: the ladder click at {ladderPoint} hits {string.Join(", ", ladderHits)}; UI over it {Crpg.Unity.Interface.UiPointer.IsOver(ladderPoint)}; menu open {Crpg.Unity.Interface.UiPointer.IsMenuOpen()}; in combat {fight.InCombat}; hint showing {screens.Hints.Showing?.Id}; hover name '{screens.HoverName}'; leader at {Object.FindAnyObjectByType<PartyController>().Leader.transform.position}; dialogue open {Crpg.Unity.Dialogue.DialogueController.IsAnyOpen}");
            yield return VirtualInput.Click(ladderPoint);
            yield return new WaitForSeconds(3f);
            Debug.Log($"P1 journey: 3 s after the ladder click the leader is at {Object.FindAnyObjectByType<PartyController>().Leader.transform.position}; UI over it {Crpg.Unity.Interface.UiPointer.IsOver(ladderPoint)}");
            yield return OpeningSceneTests.WaitFor(() => party.Flags.GetBool("flag.m1-escaped"), "climbing the ladder", 20f);
            yield return OpeningSceneTests.Talk("daylight", OpeningSceneTests.Prefer());
            yield return OpeningSceneTests.WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Chapel && Party != null, "the chapel");
            yield return OpeningSceneTests.Talk("waking with Father Tobin", OpeningSceneTests.Prefer("Something cold"));

            foreach (var s in service.Slots.List())
            {
                Debug.Log($"P1 journey slot: {s.Kind} \"{s.Label}\" at {s.Header?.Location} {s.Header?.SavedAtUtc:HH:mm:ss} ({System.IO.Path.GetFileName(s.Path)})");
            }

            // Load the manual save: back in the Deep Gallery, before the rats, where the party stood.
            var slot = service.Slots.List().Single(s => s.Kind == SaveKind.Manual);
            Assert.IsNull(service.Load(slot));
            yield return OpeningSceneTests.WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Opening && Party != null, "the manual save's scene", 20f);
            yield return new WaitForSeconds(0.5f);
            var loaded = GameSession.PartyForScene();
            Assert.AreEqual("Hale Marrow", loaded.MainCharacter.Character.Name);
            Assert.IsTrue(loaded.Flags.GetBool("flag.m1-blast"), "after the blast");
            Assert.IsFalse(loaded.Flags.GetBool("flag.m1-escaped"), "not yet out");
            Assert.Less(Vector3.Distance(Party.Leader.transform.position, savedAt), 2f, "where the party stood");
            Assert.AreEqual("The Deep Gallery", slot.Header.Location);

            // And the autosave.
            Assert.IsNull(service.Load(service.Slots.List().First(s => s.Path == autosave.Path)));
            yield return OpeningSceneTests.WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Opening && Party != null, "the autosave's scene", 20f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(GameSession.PartyForScene().Flags.GetBool("flag.m1-blast"));
        }
    }
}
