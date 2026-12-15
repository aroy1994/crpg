using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.Story
{
    /// <summary>One line of the point-of-no-return list.</summary>
    public sealed class UnfinishedQuest
    {
        public string QuestId { get; set; }

        public string Name { get; set; }

        /// <summary><see cref="QuestData.Side"/> or <see cref="QuestData.CompanionQuest"/>.</summary>
        public string Category { get; set; }

        /// <summary>False for a quest that could still be picked up but hasn't been.</summary>
        public bool Started { get; set; }

        /// <summary>What finishing it would add ("Proof: +1 if finished"), or null when the quest's data doesn't say.</summary>
        public string Adds { get; set; }
    }

    /// <summary>
    /// BB-1: the warning before the M7 council. It lists the side and companion quests still unfinished and what each
    /// would add, read from the quests' own data (<see cref="QuestData.BeforeNoReturn"/>): no quest is named in code.
    /// </summary>
    public static class PointOfNoReturn
    {
        /// <summary>The card isn't content and isn't kept in the Library; this ID only names it for the panel and tests.</summary>
        public const string CardId = "readable.before-council";

        /// <summary>
        /// Side quests first, then companion quests, each by ID. An active quest is always listed. One not yet started
        /// is listed only if its data says so. A quest tied to a companion who is gone is left out, and so is one whose
        /// data says it has given all it can. Finished and failed quests are never listed.
        /// </summary>
        public static IReadOnlyList<UnfinishedQuest> Unfinished(PartyState party)
        {
            var list = new List<UnfinishedQuest>();
            var quests = party.Registry.OfType<QuestData>()
                .Where(q => q.Category == QuestData.Side || q.Category == QuestData.CompanionQuest)
                .OrderBy(q => q.Category == QuestData.Side ? 0 : 1)
                .ThenBy(q => q.Id, StringComparer.Ordinal);
            foreach (var quest in quests)
            {
                var status = party.Quests.StatusOf(quest.Id);
                var stake = quest.BeforeNoReturn;
                if (status != QuestStatus.Active && !(status == QuestStatus.NotStarted && stake != null && stake.ListBeforeStarted))
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(stake?.RequiresCompanion) && party.FindCompanion(stake.RequiresCompanion) == null)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(stake?.HideWhenFlag) && party.Flags.GetBool(stake.HideWhenFlag))
                {
                    continue;
                }

                var won = stake != null && !string.IsNullOrEmpty(stake.DoneFlag) && party.Flags.GetBool(stake.DoneFlag);
                list.Add(new UnfinishedQuest
                {
                    QuestId = quest.Id,
                    Name = quest.Name,
                    Category = quest.Category,
                    Started = status == QuestStatus.Active,
                    Adds = won && !string.IsNullOrEmpty(stake.AddsWhenDone) ? stake.AddsWhenDone : stake?.Adds,
                });
            }

            return list;
        }

        /// <summary>"Powder and Lies. Proof: +1 if Tarrow names a name." (with "(not started)" after the name when it isn't).</summary>
        public static string Line(UnfinishedQuest quest, NoReturnCardData words = null)
        {
            words = words ?? new NoReturnCardData();
            var name = quest.Started || string.IsNullOrEmpty(words.NotStarted) ? quest.Name : $"{quest.Name} {words.NotStarted}";
            return string.IsNullOrEmpty(quest.Adds) ? $"<b>{name}</b>" : $"<b>{name}</b>\n{quest.Adds}";
        }

        /// <summary>The list as a card for the reading panel.</summary>
        public static ReadableData Card(PartyState party)
        {
            var words = StoryEnding.Settings(party)?.NoReturn ?? new NoReturnCardData();
            var unfinished = Unfinished(party);
            var text = new StringBuilder();
            void Section(string heading, string category)
            {
                var quests = unfinished.Where(q => q.Category == category).ToList();
                if (quests.Count == 0)
                {
                    return;
                }

                if (text.Length > 0)
                {
                    text.Append("\n\n");
                }

                text.Append(heading.ToUpperInvariant());
                foreach (var quest in quests)
                {
                    text.Append("\n\n").Append(Line(quest, words));
                }
            }

            Section(words.SideHeading, QuestData.Side);
            Section(words.CompanionHeading, QuestData.CompanionQuest);
            return new ReadableData
            {
                Id = CardId,
                SchemaVersion = ContentTypes.CurrentSchemaVersion,
                Name = words.Title,
                Description = words.Intro,
                Category = LibraryCategories.Notice,
                Text = text.Length == 0 ? words.NothingLeft : text.ToString(),
            };
        }
    }
}
