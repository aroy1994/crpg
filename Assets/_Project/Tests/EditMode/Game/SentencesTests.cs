using Crpg.Game.Text;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>QA 0.1.10.1 H-3: the creation hints said "Choose a ancestry feat."</summary>
    public class SentencesTests
    {
        [TestCase("ancestry feat", "an ancestry feat")]
        [TestCase("class feat", "a class feat")]
        [TestCase("Elf", "an Elf")]
        [TestCase("skill feat", "a skill feat")]
        public void WithArticle_PicksAOrAn_ByTheFirstLetter(string words, string expected)
        {
            Assert.AreEqual(expected, Sentences.WithArticle(words));
        }

        [Test]
        public void WithArticle_LeavesEmptyTextAlone()
        {
            Assert.AreEqual(string.Empty, Sentences.WithArticle(string.Empty));
            Assert.IsNull(Sentences.WithArticle(null));
        }
    }
}
