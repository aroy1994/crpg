using Crpg.Game.Text;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    public sealed class ShortNamesTests
    {
        // One unit per character keeps the cases readable.
        private static float Chars(string s) => s.Length;

        [Test]
        public void ANameThatFits_IsLeftAlone()
        {
            Assert.AreEqual("Giant Rat", ShortNames.Fit("Giant Rat", Chars, 12));
        }

        [Test]
        public void MiddleWordsBecomeInitialsFirst_KeepingEliteAndWhatItIs()
        {
            Assert.AreEqual("Elite Hollow B. Sergeant", ShortNames.Fit("Elite Hollow Banner Sergeant", Chars, 24));
            Assert.AreEqual("Elite H. B. Sergeant", ShortNames.Fit("Elite Hollow Banner Sergeant", Chars, 20));
            Assert.AreEqual("E. H. B. Sergeant", ShortNames.Fit("Elite Hollow Banner Sergeant", Chars, 17));
        }

        [Test]
        public void TheLastWordIsCutOnlyWhenNothingElseFits()
        {
            Assert.AreEqual("E. H. B. Serg…", ShortNames.Fit("Elite Hollow Banner Sergeant", Chars, 14));
            Assert.AreEqual("Centi…", ShortNames.Fit("Centipede", Chars, 6));
        }
    }
}
