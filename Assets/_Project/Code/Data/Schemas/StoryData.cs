using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// A quest (M5): who gives it, its stages in order (each with journal text and objectives), and the rewards for
    /// completing it. Yarn moves it along with the quest commands; objectives can also complete themselves when a story
    /// flag is set (a chest opened, a door found).
    /// </summary>
    public sealed class QuestData : ContentItem
    {
        public const string Main = "main";
        public const string Side = "side";
        public const string CompanionQuest = "companion";

        public static readonly IReadOnlyCollection<string> Categories = new[] { Main, Side, CompanionQuest };

        /// <summary>Who gives it, as the journal shows it ("Sergeant Marsh").</summary>
        [JsonProperty(Required = Required.Always)]
        public string Giver { get; set; }

        /// <summary>The individual or companion giving it (optional), for standing rewards and the journal.</summary>
        public string GiverId { get; set; }

        public string Category { get; set; } = Side;

        public List<QuestStageData> Stages { get; set; } = new List<QuestStageData>();

        public QuestRewardData Rewards { get; set; } = new QuestRewardData();

        /// <summary>Journal text when the quest is completed (optional).</summary>
        public string CompletedText { get; set; }

        /// <summary>Journal text when the quest fails (optional).</summary>
        public string FailedText { get; set; }

        public QuestStageData Stage(string id) => Stages.FirstOrDefault(s => s.Id == id);

        public override IEnumerable<string> CheckFields()
        {
            if (!Categories.Contains(Category))
            {
                yield return $"category \"{Category}\" must be main, side or companion";
            }

            if (Stages.Count == 0)
            {
                yield return "a quest needs at least one stage";
            }

            foreach (var duplicate in Stages.GroupBy(s => s.Id).Where(g => g.Count() > 1))
            {
                yield return $"stage \"{duplicate.Key}\" is listed twice";
            }

            foreach (var stage in Stages)
            {
                if (Checks.IsBlank(stage.Id) || Checks.IsBlank(stage.Journal))
                {
                    yield return "every stage needs an id and journal text";
                }

                if (stage.NextStageWhenDone != null && Stage(stage.NextStageWhenDone) == null)
                {
                    yield return $"stage \"{stage.Id}\" moves on to \"{stage.NextStageWhenDone}\", which isn't a stage";
                }

                foreach (var duplicate in stage.Objectives.GroupBy(o => o.Id).Where(g => g.Count() > 1))
                {
                    yield return $"objective \"{duplicate.Key}\" is listed twice in stage \"{stage.Id}\"";
                }
            }

            if (Rewards.Experience < 0 || Rewards.Copper < 0 || Rewards.HeroPoints < 0)
            {
                yield return "rewards can't be negative";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            if (GiverId != null)
            {
                yield return new ContentReference("giverId", GiverId, typeof(ContentItem));
            }

            foreach (var item in Rewards.Items)
            {
                yield return new ContentReference("rewards.items", item, typeof(ItemData));
            }

            foreach (var objective in Stages.SelectMany(s => s.Objectives).Where(o => o.CompleteOnFlag != null))
            {
                yield return new ContentReference("completeOnFlag", objective.CompleteOnFlag, typeof(FlagData));
            }
        }
    }

    public sealed class QuestStageData
    {
        [JsonProperty(Required = Required.Always)]
        public string Id { get; set; }

        /// <summary>The journal entry added when the quest reaches this stage.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Journal { get; set; }

        public List<QuestObjectiveData> Objectives { get; set; } = new List<QuestObjectiveData>();

        /// <summary>When every objective that isn't optional is done, the quest moves on to this stage (optional).</summary>
        public string NextStageWhenDone { get; set; }

        /// <summary>
        /// T-9: XP each party member gets the first time the quest reaches this stage (a story milestone; PF2e awards XP
        /// for accomplishments as well as fights). 0 for none.
        /// </summary>
        public int Experience { get; set; }
    }

    public sealed class QuestObjectiveData
    {
        [JsonProperty(Required = Required.Always)]
        public string Id { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Text { get; set; }

        /// <summary>Z-1 (D1): one line saying where to go for it, shown under the objective in the Journal (optional).</summary>
        public string Where { get; set; }

        /// <summary>Nice to do, but the stage can move on without it.</summary>
        public bool Optional { get; set; }

        /// <summary>The objective ticks itself off when this boolean story flag becomes true (optional).</summary>
        public string CompleteOnFlag { get; set; }
    }

    public sealed class QuestRewardData
    {
        public int Experience { get; set; }

        public int Copper { get; set; }

        public List<string> Items { get; set; } = new List<string>();

        /// <summary>Standing changes: a standing ID and an amount.</summary>
        public Dictionary<string, int> Standing { get; set; } = new Dictionary<string, int>();

        public int HeroPoints { get; set; }
    }

    /// <summary>
    /// A dream (M5): a Yarn node that plays, once, after a completed rest when its conditions hold. The highest priority
    /// eligible dream plays; offers inside it use the Mark commands.
    /// </summary>
    /// <summary>
    /// T-7: a short exchange between companions (2–4 lines), played once when every companion it names is in the party
    /// and its trigger fires: entering an area for the first time ("area", with areaId), right after its flags come
    /// true ("flag"), or after a rest with no dream ("rest"). A companion quest's opening scene uses the same data with
    /// one companion and, if it needs one, a minimum approval.
    /// </summary>
    public sealed class BanterData : ContentItem
    {
        public const string AreaTrigger = "area";
        public const string FlagTrigger = "flag";
        public const string RestTrigger = "rest";

        [JsonProperty(Required = Required.Always)]
        public string YarnNode { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Trigger { get; set; }

        /// <summary>For "area" banter: the area entered.</summary>
        public string AreaId { get; set; }

        /// <summary>Companions who must all be in the party (two for banter, one for a companion's own scene).</summary>
        public List<string> Companions { get; set; } = new List<string>();

        /// <summary>Approval every named companion must have at least (30 is Loyal), or null for none.</summary>
        public int? MinApproval { get; set; }

        public List<string> RequiresFlags { get; set; } = new List<string>();

        public List<string> RequiresNotFlags { get; set; } = new List<string>();

        public int Priority { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            if (Checks.IsBlank(YarnNode))
            {
                yield return "banter needs a yarnNode";
            }

            if (Trigger != AreaTrigger && Trigger != FlagTrigger && Trigger != RestTrigger)
            {
                yield return "trigger must be area, flag or rest";
            }

            if (Trigger == AreaTrigger && Checks.IsBlank(AreaId))
            {
                yield return "area banter needs an areaId";
            }

            if (Trigger == FlagTrigger && RequiresFlags.Count == 0)
            {
                yield return "flag banter needs requiresFlags";
            }

            if (Companions.Count < 1)
            {
                yield return "banter needs at least one companion";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var id in RequiresFlags.Concat(RequiresNotFlags))
            {
                yield return new ContentReference("requiresFlags", id, typeof(FlagData));
            }

            foreach (var id in Companions)
            {
                yield return new ContentReference("companions", id, typeof(CompanionData));
            }

            if (!string.IsNullOrEmpty(AreaId))
            {
                yield return new ContentReference("areaId", AreaId, typeof(AreaData));
            }
        }
    }

    public sealed class DreamData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public string YarnNode { get; set; }

        public int Priority { get; set; }

        /// <summary>Mark stage range (0 Faint … 3 Claimed), inclusive.</summary>
        public int MinMarkStage { get; set; }

        public int MaxMarkStage { get; set; } = 99;

        public List<string> RequiresFlags { get; set; } = new List<string>();

        public List<string> RequiresNotFlags { get; set; } = new List<string>();

        /// <summary>Quests that must be completed first.</summary>
        public List<string> RequiresQuests { get; set; } = new List<string>();

        public bool OnceOnly { get; set; } = true;

        public override IEnumerable<string> CheckFields()
        {
            if (Checks.IsBlank(YarnNode))
            {
                yield return "a dream needs a yarnNode";
            }

            if (MinMarkStage < 0 || MaxMarkStage < MinMarkStage)
            {
                yield return "minMarkStage must be 0 or more and no more than maxMarkStage";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var id in RequiresFlags.Concat(RequiresNotFlags))
            {
                yield return new ContentReference("requiresFlags", id, typeof(FlagData));
            }

            foreach (var id in RequiresQuests)
            {
                yield return new ContentReference("requiresQuests", id, typeof(QuestData));
            }
        }
    }
}

namespace Crpg.Data
{
    /// <summary>
    /// T-4: an in-game text the player can read (a letter, a notice, an inscription). <c>description</c> says what it
    /// looks like (shown in italics above the text); <c>text</c> is the text itself, with blank lines between paragraphs.
    /// Items point at one with <c>readable</c>; Yarn opens one with <c>&lt;&lt;read readable.x&gt;&gt;</c>.
    /// </summary>
    public sealed class ReadableData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public string Text { get; set; }

        /// <summary>Z-5: the Library section it is kept in (one of <see cref="LibraryCategories.All"/>; a letter unless it says).</summary>
        public string Category { get; set; } = LibraryCategories.Letter;

        public override IEnumerable<string> CheckFields()
        {
            if (Checks.IsBlank(Text))
            {
                yield return "a readable needs its text";
            }

            if (!LibraryCategories.All.Contains(Category))
            {
                yield return $"category \"{Category}\" must be one of {string.Join(", ", LibraryCategories.All)}";
            }
        }
    }
}
