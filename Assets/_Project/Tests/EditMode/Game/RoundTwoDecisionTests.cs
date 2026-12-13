using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// U-1: the Decisions Log's round-2 review decisions, pinned. The Mark's favor offers on the main path (about
    /// eight), the gifts, daily suspicion only from Spreading, proof bands, and S2's giver.
    /// </summary>
    public class RoundTwoDecisionTests
    {
        private const string Folder = "Assets/_Project/Dialogue";

        /// <summary>The favor offers a player meets on the main path (one accepted choice each), by node.</summary>
        private static readonly string[] MainPathFavors =
        {
            "Silverdell_Rook", "Silverdell_OsricPenn", "M3_MarkWhisper", "M4_VaneMark", "S1_Tarrow", "M6_Fragment", "C3_Margin", "M5_VettelMarkAgain",
        };

        /// <summary>The Mark's two gifts: the first dream, and breaking the ward.</summary>
        private static readonly string[] Gifts = { "M4_DreamAccept", "M6_Break" };

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static string NodeBody(string title)
        {
            foreach (var file in Directory.GetFiles(Folder, "*.yarn", SearchOption.AllDirectories))
            {
                var match = Regex.Match(File.ReadAllText(file), @"title:\s*" + Regex.Escape(title) + @"\s*\r?\n(.*?)\r?\n===", RegexOptions.Singleline);
                if (match.Success)
                {
                    return match.Groups[1].Value;
                }
            }

            return null;
        }

        [Test]
        public void TheMark_AboutEightFavors_AlwaysAcceptingEndsNear54_Marked()
        {
            Assert.AreEqual(8, MainPathFavors.Length);
            foreach (var node in MainPathFavors)
            {
                StringAssert.Contains("<<mark favor>>", NodeBody(node) ?? string.Empty, node);
            }

            foreach (var node in Gifts)
            {
                StringAssert.Contains("<<mark gift>>", NodeBody(node) ?? string.Empty, node);
            }

            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            var standing = party.Standing;
            standing.ChangeMark("marking", "M1");
            Assert.AreEqual(0, standing.GetMarkStage(), "never accepting stays Faint");

            foreach (var _ in MainPathFavors)
            {
                standing.ChangeMark("favor", "test");
            }

            foreach (var _ in Gifts)
            {
                standing.ChangeMark("gift", "test");
            }

            var mark = standing.Get(Crpg.Game.Story.StandingIds.Mark);
            Assert.AreEqual(54, mark, "always accepting");
            Assert.AreEqual(2, standing.GetMarkStage(), "Marked, not Claimed (Claimed is for release 2)");
        }

        [Test]
        public void Suspicion_RisesDaily_OnlyFromSpreading()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            party.Standing.ChangeMark("marking", "M1");
            party.Standing.SuspicionDays(5, party.MarkVisible, true);
            Assert.AreEqual(0, party.Standing.Get(Crpg.Game.Story.StandingIds.Suspicion), "Faint: no daily suspicion");

            party.Standing.ChangeMark("gift", "test");
            Assert.AreEqual(1, party.Standing.GetMarkStage());
            party.Standing.SuspicionDays(5, party.MarkVisible, true);
            Assert.AreEqual(10, party.Standing.Get(Crpg.Game.Story.StandingIds.Suspicion), "+2 a day from Spreading");
        }

        /// <summary>bestiary-lore.md: creatures show their in-world names, and renamed abilities, in the HUD.</summary>
        [TestCase("creature.giant-rat", "Tunnel Rat")]
        [TestCase("creature.giant-centipede", "Rubble Crawler")]
        [TestCase("creature.hunting-spider", "Shaft Spider")]
        [TestCase("creature.giant-bat", "Gallery Bat")]
        [TestCase("creature.sump-ooze", "Sump Slime")]
        [TestCase("creature.blackwood-knight", "Raven Knight")]
        [TestCase("creature.pyre-zealot", "Ashen Zealot")]
        [TestCase("creature.touched-hollowling", "Hollowling")]
        [TestCase("creature.touched-sluggard", "Sluggard")]
        [TestCase("creature.touched-wretch", "Stood-Up")]
        [TestCase("creature.touched-horror", "Touched Horror")]
        [TestCase("creature.vigil-armor", "Ward-Frame")]
        [TestCase("creature.vigil-stone-guardian", "The Hands")]
        [TestCase("creature.vigil-phantom-knight", "Vigil Sentinel")]
        public void Creatures_ShowTheirBestiaryNames(string id, string name)
        {
            Assert.AreEqual(name, Registry.Get<CreatureData>(id).Name);
        }

        [TestCase("creature.touched-wretch", "Timber Groan,Bursts Apart,sump spew", "Piteous Moan,Bursting Death,bile")]
        [TestCase("creature.touched-horror", "frost limb,shard spit,Clinging Frost,The Cold Fever,Ward-bleed", "tentacle,larva,Brood Fever,Revolting Stench")]
        [TestCase("creature.vigil-phantom-knight", "ring-staff,ward-bolt", "phantom sword,phantom bow")]
        [TestCase("creature.giant-rat", "Rat Fever", "Putrid Plague")]
        public void Creatures_ShowRenamedAbilities(string id, string shown, string hidden)
        {
            var creature = Registry.Get<CreatureData>(id);
            var names = string.Join("; ", creature.Abilities.Select(a => a.Name).Concat(creature.Strikes.Select(s => s.Name)));
            foreach (var n in shown.Split(','))
            {
                StringAssert.Contains(n, names, id);
            }

            foreach (var n in hidden.Split(','))
            {
                StringAssert.DoesNotContain(n.ToLowerInvariant(), names.ToLowerInvariant(), id);
            }
        }

        [Test]
        public void S2_IsGivenByLudoBrack()
        {
            var quest = Registry.Get<QuestData>("quest.s2-paper-debts");
            StringAssert.Contains("Ludo Brack", quest.Giver);
            StringAssert.Contains("S2_Brack", File.ReadAllText(Folder + "/Town/M2.yarn"), "Brack's hub opens S2");
        }

        [Test]
        public void ProofBands_Are0To1_2To3_4To5()
        {
            var body = NodeBody("M7_Given") ?? string.Empty;
            Assert.AreEqual(6, Regex.Matches(body, "inc_flag flag.m7-proof-strength").Count, "six sources (4c fix 33 adds Bea Holloway)");
            var flat = Regex.Replace(body, @"\s+", " ");
            StringAssert.Contains("<<if $proof <= 1>> <<set_flag flag.m7-proof-thin true>>", flat, "0-1 is thin");
            StringAssert.Contains("<<elseif $proof >= 4>> <<set_flag flag.m7-proof-strong true>>", flat, "4-6 is strong; 2-3 is solid");
        }
    }
}
