using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Editor.World;
using Crpg.Game.Combat;
using Crpg.Game.Sneaking;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// H-16 (owner): stepping out into Old Dell by day, nobody cries "Intruders!" at a hero who isn't sneaking, and a
    /// level 1 party isn't told the town is dangerous for its level.
    /// </summary>
    public class TownCalmTests
    {
        private const string Rook = "person.matthias-rook";

        private static StealthSettingsData Stealth => StealthRules.Settings(TestContent.Loaded.Registry);

        [Test]
        public void Townsfolk_DontWatch_AHeroWhoIsntSneaking()
        {
            Assert.IsFalse(StealthRules.TownsfolkWatch(false, "person.ada-moss", Stealth), "someone in the street");
            Assert.IsFalse(StealthRules.TownsfolkWatch(false, null, Stealth), "a nameless townsperson");
        }

        [Test]
        public void Townsfolk_Watch_ASneakingParty()
        {
            Assert.IsTrue(StealthRules.TownsfolkWatch(true, "person.ada-moss", Stealth));
            Assert.IsTrue(StealthRules.TownsfolkWatch(true, null, Stealth));
        }

        [Test]
        public void TheInquisitor_StillWatches_ForTheMarkAtNight()
        {
            Assert.IsTrue(Stealth.Routes.Any(r => r.Kind == StealthRouteData.Avoid && r.Person == Rook), "the GG-4 route is still in the data");
            Assert.IsTrue(StealthRules.TownsfolkWatch(false, Rook, Stealth));
        }

        [Test]
        public void TheDangerLine_OnlyForAFightThePartyCouldWalkInto()
        {
            var plan = new EncounterPlan { Warning = EncounterPlan.DangerWarning };
            Assert.IsTrue(EncounterPlanner.WarnsNow(plan, false, true));
            Assert.IsFalse(EncounterPlanner.WarnsNow(plan, true, true), "asleep until a rest wakes it");
            Assert.IsFalse(EncounterPlanner.WarnsNow(plan, false, false), "kept out of sight by the story");
            Assert.IsFalse(EncounterPlanner.WarnsNow(new EncounterPlan(), false, true), "at the party's level");
            Assert.IsFalse(EncounterPlanner.WarnsNow(null, false, true), "not planned");
        }

        [Test]
        public void EveryTownArea_IsForLevelOne()
        {
            foreach (var area in TestContent.Loaded.Registry.OfType<AreaData>().Where(a => a.Town))
            {
                Assert.That(area.MinLevel ?? 1, Is.LessThanOrEqualTo(1), area.Id);
            }
        }

        [Test]
        public void NoTownScene_WarnsALevelOneParty()
        {
            var registry = TestContent.Loaded.Registry;
            foreach (var scene in registry.OfType<AreaData>().Where(a => a.Town && !string.IsNullOrEmpty(a.Scene)).Select(a => a.Scene).Distinct())
            {
                var path = AssetDatabase.FindAssets("t:Scene " + scene).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == scene);
                Assert.IsNotNull(path, scene);
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                CollectionAssert.IsEmpty(TownDangerCheck.Warnings(registry, 1), scene);
            }
        }
    }
}
