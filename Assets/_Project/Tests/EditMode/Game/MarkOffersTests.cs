using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Game.Party;
using Crpg.Game.Story;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>BB-8: the two counters for the Mark's offers.</summary>
    public class MarkOffersTests
    {
        [Test]
        public void ANewGame_AndAnOldSave_StartBothCountersAtZero()
        {
            var party = new PartyState(TestContent.Loaded.Registry);
            Assert.AreEqual(0, party.Flags.GetInt(MarkOffers.AcceptedFlag));
            Assert.AreEqual(0, party.Flags.GetInt(MarkOffers.RefusedFlag));
        }

        [Test]
        public void TakingAnOffer_CountsAsAccepted_PickingSomethingElse_AsRefused()
        {
            var choices = new[] { "Ask him plainly.", "[The Mark] Let the cold in your hand ask him.", "Leave." };
            Assert.AreEqual(true, MarkOffers.Answer(choices, choices[1]));
            Assert.AreEqual(false, MarkOffers.Answer(choices, choices[0]));
            Assert.AreEqual(true, MarkOffers.Answer(new[] { "[Accept the Mark's gift] Let it in.", "No." }, "[Accept the Mark's gift] Let it in."));
            Assert.IsNull(MarkOffers.Answer(new[] { "Yes.", "No." }, "Yes."), "no offer among the choices: nothing to count");
            Assert.IsFalse(MarkOffers.IsOffer("Ask about the Mark."), "only the label makes an offer");
        }

        [Test]
        public void Recording_AddsOneToTheRightCounter()
        {
            var party = new PartyState(TestContent.Loaded.Registry);
            MarkOffers.Record(party.Flags, true);
            MarkOffers.Record(party.Flags, true);
            MarkOffers.Record(party.Flags, false);
            Assert.AreEqual(2, party.Flags.GetInt(MarkOffers.AcceptedFlag));
            Assert.AreEqual(1, party.Flags.GetInt(MarkOffers.RefusedFlag));
        }

        /// <summary>Every choice in the story that spends Mark carries one of the two labels, so none is missed.</summary>
        [Test]
        public void EveryChoiceThatCallsOnTheMark_CarriesAnOfferLabel()
        {
            var folder = Path.Combine("Assets", "_Project", "Dialogue");
            var unlabelled = Directory.GetFiles(folder, "*.yarn", SearchOption.AllDirectories)
                .Where(f => !f.Replace('\\', '/').Contains("/Test/"))
                .SelectMany(f => File.ReadAllLines(f).Select(l => l.Trim()).Where(l => l.StartsWith("->") && Regex.IsMatch(l, @"\\\[[^\]]*Mark[^\]]*\\\]"))
                    .Where(l => !MarkOffers.IsOffer(l.Substring(2).Replace("\\[", "[").Replace("\\]", "]")))
                    .Select(l => Path.GetFileName(f) + ": " + l))
                .ToList();
            CollectionAssert.IsEmpty(unlabelled);
        }
    }
}
