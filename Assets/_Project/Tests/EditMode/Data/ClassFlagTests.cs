using Crpg.Data;
using Crpg.Game.Characters;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Data
{
    /// <summary>HH-1 (G12): class behaviour comes from class data flags, not class IDs in code.</summary>
    public class ClassFlagTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [Test]
        public void TheCleric_FollowsASaint_AndTheOthersDoNot()
        {
            Assert.IsTrue(ClassData.FollowsSaint(Registry, "class.cleric"));
            foreach (var id in new[] { "class.fighter", "class.rogue", "class.sorcerer", "class.wizard", "class.nobody", null })
            {
                Assert.IsFalse(ClassData.FollowsSaint(Registry, id), id ?? "null");
            }

            var draft = new CharacterDraft(Registry);
            draft.SetClass("class.cleric");
            Assert.IsTrue(draft.IsCleric, "the saint step shows");
            draft.SetClass("class.fighter");
            Assert.IsFalse(draft.IsCleric);
        }
    }
}
