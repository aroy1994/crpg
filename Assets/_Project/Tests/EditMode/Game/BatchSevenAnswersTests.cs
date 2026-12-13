using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Settings;
using Crpg.Game.Text;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>X-5: the owner-approved answers to Batch 6's questions that live outside Unity.</summary>
    public class BatchSevenAnswersTests
    {
        [Test]
        public void W3_ATileShowsTheNameWithoutItsThe_Capitalized()
        {
            Assert.AreEqual("Brood-mother", Sentences.Label("the brood-mother"));
            Assert.AreEqual("Cutthroat 2", Sentences.Label("Cutthroat 2"));
            Assert.AreEqual("Theodric", Sentences.Label("Theodric"), "a name starting with 'The' isn't cut");
        }

        [Test]
        public void W3_ALineStartingWithAName_StartsWithACapital()
        {
            Assert.AreEqual("The brood-mother bites Wren.", Sentences.Start("the brood-mother bites Wren."));
            Assert.AreEqual("<b>The brood-mother</b> acts.", Sentences.Start("<b>the brood-mother</b> acts."));
            Assert.AreEqual("Wren strikes.", Sentences.Start("Wren strikes."));
            Assert.AreEqual(string.Empty, Sentences.Start(string.Empty));

            var log = new CombatLog();
            log.Add("the brood-mother bites Wren.", "the bite deals 7 damage");
            Assert.AreEqual("The brood-mother bites Wren.", log.Entries[0].Summary);
            Assert.AreEqual("The bite deals 7 damage", log.Entries[0].Details[0]);
        }

        [Test]
        public void V3_UiScale_DefaultsTo100Percent_AndStaysBetween80And150()
        {
            Assert.AreEqual(1f, new PlayerOptions().Graphics.UiScale);
            Assert.AreEqual(1.5f, PlayerOptions.Parse("{\"Graphics\":{\"UiScale\":3}}").Graphics.UiScale);
            Assert.AreEqual(0.8f, PlayerOptions.Parse("{\"Graphics\":{\"UiScale\":0.2}}").Graphics.UiScale);
            Assert.AreEqual(1.25f, PlayerOptions.Parse("{\"Graphics\":{\"UiScale\":1.25}}").Graphics.UiScale);
            Assert.AreEqual(1f, PlayerOptions.Parse("{\"Graphics\":{}}").Graphics.UiScale, "an old options file gets 100%");
        }

        [Test]
        public void Looks_TheShopsAreTheOnesSilverdellLifeNames()
        {
            var merchants = TestContent.Loaded.Registry.OfType<MerchantData>().ToDictionary(m => m.Id);
            Assert.AreEqual("Hesketh's Wares", merchants["merchant.silverdell-outfitter"].Name);
            Assert.AreEqual("Ironvein Smithy", merchants["merchant.silverdell-smith"].Name);
        }
    }
}
