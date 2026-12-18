using System.Linq;
using Crpg.Data;
using Crpg.Game.Story;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-3: every favour plays from start to its kind ending through the real Yarn: ask the giver, follow the leads,
    /// settle it. Checks roll a natural 20 here; each step is one talk (pick the option, then Goodbye).
    /// </summary>
    public class FavourPlayTests
    {
        // Each favour: topics already heard (to open the asking), then "person|option" steps in order.
        private static readonly object[] Favours =
        {
            new object[] { "lucky-stone", "", new[] { "pip-coombs|lost something", "fenwick-tully|banded pebble on your tray|dead miner's pocket stone", "pip-coombs|Your father's stone" } },
            new object[] { "missing-plate", "topic.prudence.lady topic.prudence.jago topic.prudence.diggings", new[] { "prudence-eastley|Who could be taking", "felix-brindle|You carry parcels", "prudence-eastley|accounted for" } },
            new object[] { "road-home", "topic.gerta.going-home", new[] { "gerta-stone|Does a carter", "brunna-ironvein|widows' fund", "gerta-stone|The Compact pays" } },
            new object[] { "rab-letter", "topic.rab.nan", new[] { "rab-grieve|read Nan's letter|Write what he says" } },
            new object[] { "lettice-stones", "topic.lettice.stones", new[] { "lettice-ashworth|carry the wages", "durgan-ironvein|All of it" } },
            new object[] { "washing-stone", "", new[] { "hettie-larch|and the washing stone", "jennet-carrow|Mornings for you" } },
            new object[] { "col-letter", "topic.col.ravensmoor topic.col.night-of-the-blast topic.col.yeadons topic.col.his-brother", new[] { "col-beckett|anything I can do", "felix-brindle|Slip Col's letter" } },
            new object[] { "ursel-spear", "", new[] { "jem-tarrow|Grey Company spear", "jem-tarrow|Eight silver", "ursel-gill|Your spear" } },
            new object[] { "durgan-apprentice", "topic.durgan.an-apprentice", new[] { "durgan-ironvein|find you an apprentice", "lark|Durgan Ironvein needs", "durgan-ironvein|Lark wants the place" } },
            new object[] { "dewberry-trout", "", new[] { "dewberry-goodbody|for the kitchen", "dewberry-goodbody|fish the clean water", "dewberry-goodbody|Three trout for the pot" } },
            new object[] { "quince-ditch", "", new[] { "quince-hayward|Trouble in the orchard", "quince-hayward|For nothing" } },
            new object[] { "mill-sluice", "", new[] { "nicolas-coldwell|wrong at the mill", "nicolas-coldwell|Keep watch", "nicolas-coldwell|A fox" } },
            new object[] { "hamm-lamps", "topic.hamm.lamp-room", new[] { "old-hamm|something I can do for the nine", "bodvar-flintwell|lamp-room key", "old-hamm|Clean and light" } },
            new object[] { "brack-weights", "", new[] { "ludo-brack|can't leave his shop", "edda-orefast|Brack's weights" } },
            new object[] { "sybil-pies", "", new[] { "sybil-yeadon|Why is nobody buying", "ada-moss|Eat one of Sybil" } },
            new object[] { "rafe-loan", "topic.rafe.loan", new[] { "rafe-cotterill|The loan. Can I help", "osric-penn|Give Rafe Cotterill a month" } },
            new object[] { "wat-clause", "", new[] { "wat-cobb|read that paper|Tell him plainly" } },
            new object[] { "lark-coat", "", new[] { "dewberry-goodbody|How is Lark", "nell-hesketh|A warm coat", "lark|It's a coat" } },
            new object[] { "kell-letter", "topic.kell.infirmary topic.kell.father-tobin topic.kell.rook topic.kell.ashen", new[] { "brother-kell|something you need", "felix-brindle|Post Kell's letter" } },
            new object[] { "gorse-face", "topic.humphrey.second-foot", new[] { "wilmot-gorse|Something on your mind", "humphrey-raine|Gorse thinks he knows you", "wilmot-gorse|Come to the fire" } },
        };

        [TestCaseSource(nameof(Favours))]
        public void TheFavour_PlaysToItsKindEnding(string favour, string heard, string[] steps)
        {
            var party = YarnRun.NewParty();
            party.Flags.Set("flag.rook-arrived", true);
            foreach (var topic in heard.Split(' ').Where(t => t.Length > 0))
            {
                party.People.Hear(topic);
            }

            var quest = "quest.favour-" + favour;
            foreach (var step in steps)
            {
                var parts = step.Split('|');
                var set = Crpg.Game.World.Talk.SetFor(YarnRun.Registry, "person." + parts[0]);
                Assert.That(set, Is.Not.Null, parts[0]);
                var run = new YarnRun(party, parts.Skip(1).Concat(new[] { "Goodbye" }).ToArray()) { PreferOnce = true, RollChecks = true };
                run.Dice.Value = 20;
                run.Api.GiveCopper(200);
                run.Play(set.Node + "_Menu");
                Assert.That(run.Chosen.Any(c => c.IndexOf(parts[1], System.StringComparison.OrdinalIgnoreCase) >= 0), Is.True,
                    $"{favour}: {parts[0]} offered \"{parts[1]}\"\n{string.Join("\n", run.Offered)}");
            }

            Assert.That(party.Quests.Progress(quest).Status, Is.EqualTo(QuestStatus.Completed), favour);
            Assert.That(party.Flags.GetBool($"flag.favour-{favour}-done"), Is.True);
            var giver = YarnRun.Registry.OfType<QuestData>().Single(q => q.Id == quest).Giver;
            Assert.That(party.People.Memories(YarnRun.Registry.OfType<PersonData>().Single(p => p.Name == giver).Id).Any(m => m.EndsWith("-kind")), Is.True, "the giver remembers");
            Assert.That(party.Flags.GetInt("flag.favours-kind"), Is.EqualTo(1));
        }
    }
}
