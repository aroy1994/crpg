using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Inventory;
using Crpg.Rules.Dice;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>M7 in the test scene: the dark cellar, a torch, searching, a trap, the secret door, the strongbox and resting.</summary>
    public class ExplorationSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";

        /// <summary>Every die shows the same number (capped at its sides).</summary>
        public sealed class FixedDice : IDiceRoller
        {
            public FixedDice(int value) => Value = value;

            public int Value { get; set; }

            public int Roll(int sides) => Mathf.Min(Value, sides);
        }

        private ExplorationController _exploration;
        private CombatController _combat;

        private static readonly Vector3 CellarMiddle = new Vector3(26f, 0f, -10f);

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
            yield return null;
            HeroPointQuiet.ForSceneParty();
            _exploration = Object.FindAnyObjectByType<ExplorationController>();
            _combat = Object.FindAnyObjectByType<CombatController>();
            Assert.IsNotNull(_exploration, "the test scene has the exploration controller");
            _exploration.Roller = new FixedDice(10);
        }

        private CombatantView[] PartyViews => _exploration.PartyViews.ToArray();

        /// <summary>Puts the party around a point (members a unit apart), then lets the controller look around.</summary>
        private void PutPartyAt(Vector3 point, params int[] only)
        {
            var views = PartyViews;
            for (var i = 0; i < views.Length; i++)
            {
                var spot = only.Length == 0 || only.Contains(i) ? point + new Vector3(i * 0.8f, 0f, 0f) : new Vector3(-4f - i, 0f, -12f);
                views[i].Agent.Warp(spot);
            }

            _exploration.Tick();
        }

        [UnityTest]
        public IEnumerator TheCellarIsDark_AndATorchLightsIt()
        {
            PutPartyAt(CellarMiddle);
            Assert.AreEqual("area.test-cellar", _exploration.CurrentArea.Id);
            Assert.AreEqual(LightLevel.Darkness, _exploration.PartyLight);

            var member = _exploration.MemberOf(PartyViews[0]);
            var torch = new InventoryItem(ContentSource.Registry.Get<ItemData>("item.torch"));
            member.Inventory.Grid.TryAdd(torch);
            Assert.IsNull(member.Inventory.TryEquip(torch, EquipSlot.OffHand));
            _exploration.Tick();
            yield return null;

            Assert.AreEqual(LightLevel.Bright, _exploration.PartyLight);
            Assert.IsNotNull(PartyViews[0].GetComponentInChildren<Light>(), "the torch bearer carries a point light");
            Assert.AreEqual(LightLevel.Dim, _exploration.LightAt(CellarMiddle + new Vector3(6f, 0f, 0f)), "30 ft away: dim");
            Assert.AreEqual(LightLevel.Darkness, _exploration.LightAt(new Vector3(33.5f, 0f, -17.5f)), "over 50 ft away, still in the cellar: darkness");
            CollectionAssert.Contains(_exploration.LightBearers.ToList(), member.Name);
        }

        [UnityTest]
        public IEnumerator Searching_FindsTheTrap_AndItsPlateShows()
        {
            var spears = Object.FindObjectsByType<HiddenSpot>(FindObjectsInactive.Exclude).Single(s => s.TrapId == "trap.spear-launcher");
            foreach (var member in _exploration.Party.Members)
            {
                member.Activity = ExplorationActivity.Search;
            }

            _exploration.Roller = new FixedDice(20);
            var torch = new InventoryItem(ContentSource.Registry.Get<ItemData>("item.torch"));
            var bearer = _exploration.MemberOf(PartyViews[0]);
            bearer.Inventory.Grid.TryAdd(torch);
            bearer.Inventory.TryEquip(torch, EquipSlot.OffHand);
            PutPartyAt(spears.transform.position + new Vector3(-3f, 0f, 1f));
            yield return null;

            Assert.IsTrue(spears.Thing.Found);
            Assert.IsTrue(spears.WhenFound.activeSelf, "the found trap is marked");
            Assert.IsTrue(_exploration.Recent.Any(l => l.Contains("Spear Launcher")));
        }

        [UnityTest]
        public IEnumerator SteppingOnAnUnnoticedTrap_SetsItOff()
        {
            var spears = Object.FindObjectsByType<HiddenSpot>(FindObjectsInactive.Exclude).Single(s => s.TrapId == "trap.spear-launcher");
            var victim = PartyViews[0].Combatant.Creature;
            var hp = victim.HitPoints;
            PutPartyAt(spears.transform.position, 0);
            yield return null;

            Assert.Less(victim.HitPoints, hp, "the spear hit");
            Assert.IsTrue(spears.Thing.Disabled, "spent");
        }

        [UnityTest]
        public IEnumerator TheSecretDoor_OpensOnceFound_AndTheCacheHoldsTheKey()
        {
            var door = Object.FindObjectsByType<HiddenSpot>(FindObjectsInactive.Exclude).Single(s => s.Kind == HiddenKind.SecretDoor);
            var cache = Object.FindObjectsByType<HiddenSpot>(FindObjectsInactive.Exclude).Single(s => s.Kind == HiddenKind.Cache);
            var dwarf = _exploration.Party.Members.First();
            dwarf.Activity = ExplorationActivity.Search;
            _exploration.Roller = new FixedDice(20);
            PutPartyAt(door.transform.position + new Vector3(-1.5f, 0f, 0f), 0);
            yield return null;

            if (!door.Thing.Found)
            {
                // A member who can't see in the dark finds nothing: light the way and look again.
                var torch = new InventoryItem(ContentSource.Registry.Get<ItemData>("item.torch"));
                dwarf.Inventory.Grid.TryAdd(torch);
                dwarf.Inventory.TryEquip(torch, EquipSlot.OffHand);
                door.Thing.Checked.Clear();
                _exploration.Tick();
            }

            Assert.IsTrue(door.Thing.Found);
            var open = _exploration.Options(door).Single(o => o.label.Contains("secret door"));
            open.act();
            Assert.IsFalse(door.Door.activeSelf, "the door is out of the way");

            PutPartyAt(cache.transform.position + new Vector3(-0.5f, 0f, -1f), 0);
            yield return null;
            Assert.IsTrue(cache.Thing.Found);
            _exploration.Options(cache).Single().act();
            Assert.IsTrue(GameSession.Loot.Items.Any(i => i.Item.Id == "item.cellar-key"));
        }

        [UnityTest]
        public IEnumerator TheStrongbox_TheKeyOpensIt_ButTheNeedleStings()
        {
            var box = Object.FindAnyObjectByType<LockedContainer>();
            var member = _exploration.MemberOf(PartyViews[0]);
            member.Inventory.Grid.TryAdd(new InventoryItem(ContentSource.Registry.Get<ItemData>("item.cellar-key")));
            PutPartyAt(box.transform.position + new Vector3(0f, 0f, 1.2f), 0);
            yield return null;

            Assert.IsTrue(_exploration.InReach(box));
            var labels = _exploration.Options(box).Select(o => o.label).ToList();
            Assert.IsTrue(labels.Any(l => l.StartsWith("Use the key")), string.Join(", ", labels));
            Assert.IsTrue(labels.Any(l => l.StartsWith("Force Open")));

            var hp = member.Character.HitPoints;
            _exploration.Options(box).First(o => o.label.StartsWith("Use the key")).act();
            Assert.IsTrue(box.Lock.IsOpen);
            Assert.Less(member.Character.HitPoints, hp, "the poisoned needle went off");
            _exploration.Options(box).Single(o => o.label == "Take the contents").act();
            Assert.IsTrue(GameSession.Loot.Items.Any(i => i.Item.Id == "item.minor-healing-potion"));
        }

        [UnityTest]
        public IEnumerator RestingInTheCellar_RatsCanInterrupt()
        {
            PutPartyAt(new Vector3(23f, 0f, -15f));
            Assert.IsNull(_exploration.WhyCantRest);
            _exploration.Roller = new FixedDice(1); // d100 1: interrupted; the first listed encounter
            var outcome = _exploration.Rest();
            yield return null;

            Assert.AreEqual("encounter.test-cellar-rats", outcome.InterruptedBy);
            Assert.IsTrue(_combat.InCombat, "the rats attack");
            Assert.IsTrue(_combat.Encounter.Combatants.Any(c => c.Name.Contains("Rat")), "the rats joined the fight");
        }

        [UnityTest]
        public IEnumerator RestingInTheYard_Completes()
        {
            PutPartyAt(new Vector3(-8f, 0f, -15f));
            var member = _exploration.Party.Members[0];
            member.Character.TakeDamage(3);
            var hp = member.Character.HitPoints;
            var outcome = _exploration.Rest();
            yield return null;
            Assert.IsTrue(outcome.Completed, string.Join(" / ", outcome.Lines) + outcome.WhyNot);
            Assert.Greater(member.Character.HitPoints, hp);
        }
    }
}
