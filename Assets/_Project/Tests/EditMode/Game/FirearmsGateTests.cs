using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Settings;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>HH-7: firearms content stays out of the game while settings.firearms is off (the default).</summary>
    public class FirearmsGateTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [TearDown]
        public void Reset() => FirearmsGate.Override = null;

        [Test]
        public void Firearms_AreOffByDefault()
        {
            Assert.IsFalse(Registry.Get<SettingsData>(FirearmsGate.SettingsId).Firearms.Enabled);
            Assert.IsFalse(FirearmsGate.On(Registry));
        }

        [Test]
        public void WhileOff_NoGatedClassOrSubclassCanBePicked()
        {
            var draft = CharacterDraft.FromBuild(Registry.Get<BuildData>("build.quickstart-fighter").Clone(), Registry);
            Assert.IsFalse(draft.ClassOptions.Any(c => c.Traits.Contains(FirearmsGate.Trait)), "no gated class");
            var gated = Registry.OfType<ContentItem>().Where(c => c.Traits.Contains(FirearmsGate.Trait)).ToList();
            foreach (var item in gated)
            {
                Assert.IsFalse(FirearmsGate.Allows(Registry, item), item.Id);
            }
        }

        [Test]
        public void TurnedOn_TheyAreAllowed()
        {
            FirearmsGate.Override = true;
            foreach (var item in Registry.OfType<ContentItem>().Where(c => c.Traits.Contains(FirearmsGate.Trait)))
            {
                Assert.IsTrue(FirearmsGate.Allows(Registry, item), item.Id);
            }
        }

        [Test]
        public void NoShopOrLootListsAGatedItem()
        {
            var gated = Registry.OfType<ContentItem>().Where(c => c.Traits.Contains(FirearmsGate.Trait)).Select(c => c.Id).ToHashSet();
            var users = Registry.OfType<ContentItem>().Where(c => !gated.Contains(c.Id) && c.References().Any(r => gated.Contains(r.TargetId))).Select(c => c.Id).ToList();
            CollectionAssert.IsEmpty(users, "only gated content may point at gated content (shops, loot, builds)");
        }
    }
}
