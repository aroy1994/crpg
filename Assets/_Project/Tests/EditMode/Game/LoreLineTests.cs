using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// QB-8: the loading screen's lore lines. They are data, short, in the narrator's voice, and keep the setting's
    /// rules: no ": " (bark rule), never the Prisoner's name, no townsfolk-forbidden words, no Paizo setting names,
    /// nothing romantic.
    /// </summary>
    public class LoreLineTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>Words a lore line may never hold (case ignored).</summary>
        private static readonly string[] Forbidden =
        {
            "Vaelthas", // the Prisoner's true name (never shown in the first release)
            "Vigil", "ward stone", "ward-stone", // townsfolk never say these
            "Unwritten King", // scholars' and clergy's words only
            "Pathfinder", "Golarion", "Absalom", "Varisia", "Cheliax", "Pharasma", "Iomedae", "Desna", "Sarenrae", // no Paizo setting
            "romance", "kiss", "lover", "sweetheart", "courting", "courtship", // no romance
        };

        [Test]
        public void ThereAreEnoughLines_ForTheLoadingScreen()
        {
            Assert.GreaterOrEqual(Registry.OfType<LoreLineData>().Count(), 12);
        }

        [Test]
        public void EveryLine_IsShort_HasNoColonSpace_AndKeepsTheSettingsRules()
        {
            var problems = new List<string>();
            foreach (var line in Registry.OfType<LoreLineData>())
            {
                if (line.Text.Split(' ').Length >= 30)
                {
                    problems.Add($"{line.Id}: 30 words or more");
                }

                if (line.Text.Contains(": "))
                {
                    problems.Add($"{line.Id}: has \": \"");
                }

                foreach (var word in Forbidden.Where(w => line.Text.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    problems.Add($"{line.Id}: says \"{word}\"");
                }

                if (!string.IsNullOrEmpty(line.AfterFlag))
                {
                    if (!Registry.Contains(line.AfterFlag) || Registry.Get<FlagData>(line.AfterFlag).Type != FlagType.Bool)
                    {
                        problems.Add($"{line.Id}: {line.AfterFlag} isn't a bool flag");
                    }
                }
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void TheDataCheck_RejectsAColonSpace()
        {
            var line = new LoreLineData { Id = "loreline.test", Text = "Old Hamm: the lamps stay." };
            CollectionAssert.IsNotEmpty(line.CheckFields());
            line.Text = "The lamps stay where they are.";
            CollectionAssert.IsEmpty(line.CheckFields());
        }

        [Test]
        public void ALine_IsPicked_FromTheAllowedOnes()
        {
            var party = new PartyState(Registry);
            var allowed = LoadingTips.AllowedLore(Registry, party.Flags);
            Assert.IsNotEmpty(allowed);
            Assert.IsTrue(allowed.All(l => string.IsNullOrEmpty(l.AfterFlag)), "a new game sees only lines without a flag");
            Assert.AreEqual(allowed[0], LoadingTips.PickLore(Registry, party.Flags, n => 0));
            Assert.AreEqual(allowed[allowed.Count - 1], LoadingTips.PickLore(Registry, party.Flags, n => n - 1));
        }
    }
}
