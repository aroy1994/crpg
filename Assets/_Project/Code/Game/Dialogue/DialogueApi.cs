using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;

namespace Crpg.Game.Dialogue
{
    /// <summary>Where a dialogue check option stands.</summary>
    public enum CheckStatus
    {
        /// <summary>Not tried yet.</summary>
        Open,

        /// <summary>Tried: final for the rest of the game (shown greyed with its result).</summary>
        Used,

        /// <summary>Failed before, tagged #retry_on_improve, and someone who can roll it is now better at the skill.</summary>
        Reopened,
    }

    /// <summary>
    /// Everything dialogue scripts can ask or do, as plain methods: standing, flags, party, skill checks and the
    /// autosave hook. The Yarn commands and functions are thin wrappers over this, so it's all testable without Yarn.
    /// </summary>
    public sealed partial class DialogueApi
    {
        public const string CritSuccess = "crit_success";
        public const string Success = "success";
        public const string Failure = "failure";
        public const string CritFailure = "crit_failure";

        private const int LogLength = 50;

        public DialogueApi(PartyState party, IDiceRoller dice = null)
        {
            Party = party ?? throw new ArgumentNullException(nameof(party));
            Dice = dice ?? new RandomDiceRoller();
        }

        public PartyState Party { get; }

        public IDiceRoller Dice { get; set; }

        public DialogueState State => Party.Dialogue;

        /// <summary>The <c>&lt;&lt;autosave&gt;&gt;</c> command; the Unity side points it at the save system.</summary>
        public Action<string> Autosave { get; set; } = _ => { };

        /// <summary>The check rolled most recently in this conversation (what check_result() reads).</summary>
        public CheckAttempt LastCheck { get; private set; }

        // ---- Standing ----

        public int Standing(string id) => Party.Standing.Get(id);

        public string StandingWord(string id) => Party.Standing.GetWord(id);

        public string MoralityLabel() => Party.Standing.GetMoralityLabel();

        public int MarkStage() => Party.Standing.GetMarkStage();

        /// <summary>
        /// &lt;&lt;standing id amount&gt;&gt;. A companion who isn't in the active party (waiting at camp, or not yet met)
        /// didn't witness the choice, so their approval doesn't move (M5).
        /// </summary>
        public void ChangeStanding(string id, int amount)
        {
            if (Party.Standing.KindOf(id) == Crpg.Game.Story.StandingKind.Companion && Companion(id) == null)
            {
                return;
            }

            Party.Standing.Change(id, amount, "dialogue");
        }

        /// <summary>T-5: time passes in a conversation (digging out the trapped miners).</summary>
        public void PassTime(int minutes) => Party.Clock.Advance(minutes);

        /// <summary>V-1: moves the clock on to the next time it's the given hour (0–23), such as waking in the morning.</summary>
        public void PassUntilHour(int hour) => Party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(Party.Clock.Minutes, hour));

        /// <summary>T-4: news that reaches a recruited companion wherever they are (in the party or waiting at camp), such as
        /// Wren hearing that the player took Blackwood's silver. Companions never recruited don't hear it.</summary>
        public void News(string companionId, int amount)
        {
            if (Party.FindCompanion(companionId) != null)
            {
                Party.Standing.Change(companionId, amount, "news");
            }
        }

        // ---- Quests (M5) ----

        /// <summary>Lines for the game log when a quest pays out (the Unity side shows them).</summary>
        public Action<string> Report { get; set; } = _ => { };

        public void QuestStart(string questId) => Party.Quests.Start(questId);

        public void QuestStage(string questId, string stageId) => Party.Quests.SetStage(questId, stageId);

        public void QuestObjective(string questId, string objectiveId) => Party.Quests.CompleteObjective(questId, objectiveId);

        public void QuestComplete(string questId)
        {
            foreach (var line in Party.Quests.Complete(questId))
            {
                Report("Reward: " + line);
            }
        }

        public void QuestFail(string questId) => Party.Quests.Fail(questId);

        public string QuestState(string questId) => Party.Quests.StateOf(questId);

        public string QuestStageOf(string questId) => Party.Quests.StageOf(questId);

        // ---- Companions joining and leaving (M5) ----

        public void JoinParty(string companionId)
        {
            Report(Party.JoinParty(companionId));
            HintEvents.Raise(Crpg.Data.HintData.CompanionJoined);
        }

        // ---- FF-12: the camp scene ----

        /// <summary>camp_kind(): "outdoors", "company" or "inn" (the scene words the place by it).</summary>
        public string CampKind() => Crpg.Game.World.CampScene.Current?.Kind ?? "outdoors";

        /// <summary>camp_talk(): tonight's camp conversation node, or "".</summary>
        public string CampTalk() => Crpg.Game.World.CampScene.Current?.Talk ?? string.Empty;

        public void CampCook()
        {
            if (Crpg.Game.World.CampScene.Current != null)
            {
                Crpg.Game.World.CampScene.Current.Cook = true;
            }
        }

        public void CampWatch(string companionId) => Report(Crpg.Game.World.CampScene.SetWatch(Party, companionId));

        public void CampTend()
        {
            foreach (var line in Crpg.Game.World.CampScene.Tend(Party, Dice))
            {
                Report(line);
            }
        }

        public void CampTalkPlayed() => Crpg.Game.World.CampScene.TalkPlayed(Party);

        /// <summary>&lt;&lt;camp_sleep&gt;&gt;: the scene ends with the party going to sleep (the camp director rests them).</summary>
        public void CampSleep()
        {
            if (Crpg.Game.World.CampScene.Current != null)
            {
                Crpg.Game.World.CampScene.Current.Sleep = true;
            }
        }

        /// <summary>FF-11: &lt;&lt;join_from_world&gt;&gt;: a companion met in the valley comes along now.</summary>
        public void JoinFromWorld(string companionId)
        {
            Report(Party.BringIn(companionId));
        }

        public void LeaveParty(string companionId)
        {
            var line = Party.LeaveParty(companionId);
            if (line != null)
            {
                Report(line);
            }
        }

        // ---- The inquisitor's suspicion (M5) ----

        public void ChangeSuspicion(int amount) => Party.Standing.Change(Crpg.Game.Story.StandingIds.Suspicion, amount, "dialogue");

        /// <summary>0 Unaware, 1 Curious, 2 Suspicious, 3 Hunting.</summary>
        public int SuspicionStage() => Party.Standing.GetSuspicionStage();

        /// <summary>&lt;&lt;hide_mark true|false&gt;&gt;: content (a Deception that worked, a bandage) covers or uncovers the Mark.</summary>
        public void HideMark(bool hidden) => Party.Standing.IsMarkHidden = hidden;

        public bool MarkVisible() => Party.MarkVisible;

        /// <summary>GG-4: from 9 in the evening to 5 in the morning (after-hours routes).</summary>
        public bool Night() => Crpg.Game.Sneaking.EncounterRoutines.InSpan(Crpg.Game.Exploration.TimeOfDay.HourOfDay(Party.Clock.Minutes), 21, 5);

        public const string DeceptionSkill = "skill.deception";

        /// <summary>mark_hidden(): true when onlookers can't see the Mark (it doesn't show yet, content hid it, or clothes cover it).</summary>
        public bool MarkHidden() => !Party.MarkVisible;

        /// <summary>The last close-look Deception roll, for the conversation to describe (null if none was needed).</summary>
        public Crpg.Rules.Checks.CheckResult LastMarkLook { get; private set; }

        /// <summary>
        /// mark_close_look(dc): someone looks closely at a covered Mark. Clothes alone won't do: the main character
        /// rolls Deception against the DC (usually the onlooker's Perception DC) to keep it hidden. Returns true when
        /// the Mark stays hidden: it doesn't show yet or content hid it (no roll), or the Deception succeeds. A Mark
        /// that isn't covered at all is seen without a roll.
        /// </summary>
        public bool MarkCloseLook(int dc)
        {
            LastMarkLook = null;
            if (Party.Standing.GetMarkStage() < Crpg.Game.Story.PlayerStanding.MarkVisibleFromStage || Party.Standing.IsMarkHidden)
            {
                return true;
            }

            if (!Party.MarkCoveredByClothes || Party.MainCharacter == null)
            {
                return false;
            }

            LastMarkLook = Party.MainCharacter.Character.GetStatistic(DeceptionSkill).Roll(Dice, dc);
            return LastMarkLook.Degree == Crpg.Rules.Checks.DegreeOfSuccess.Success || LastMarkLook.Degree == Crpg.Rules.Checks.DegreeOfSuccess.CriticalSuccess;
        }

        public void Meet(string id) => Party.Standing.Meet(id);

        /// <summary>FF-2: a townsperson remembers something of the party ("rude", "helped"); "person.x", "memory".</summary>
        public void Remember(string personId, string memory) => Party.People.Remember(personId, memory);

        // FF-3: Ask about. The generated Ask_ nodes offer a topic when TopicOpen says so, and mark it heard.
        private Crpg.Game.World.TopicContext TopicContext(string topicId)
        {
            var set = Crpg.Game.World.Talk.SetOf(Party.Registry, topicId);
            var person = set == null || !Party.Registry.TryGet<Crpg.Data.PersonData>(set.Person, out var p) ? null : p;
            return new Crpg.Game.World.TopicContext(set, set?.Topic(topicId), person,
                Crpg.Game.World.Talk.Settings(Party.Registry), Crpg.Game.World.Week.Settings(Party.Registry));
        }

        public bool TopicOpen(string topicId)
        {
            var c = TopicContext(topicId);
            return Crpg.Game.World.Talk.IsOpen(c.Set, c.Topic, c.Person, Party, c.TalkSettings, c.PeopleSettings);
        }

        public bool TopicNew(string topicId) => !Party.People.HasHeard(topicId);

        /// <summary>Marks the topic heard, and keeps its memory and flag if it has them.</summary>
        public void TopicHeard(string topicId)
        {
            var c = TopicContext(topicId);
            Party.People.Hear(topicId);
            if (c.Topic == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(c.Topic.Remember))
            {
                Party.People.Remember(c.Set.Person, c.Topic.Remember);
            }

            if (!string.IsNullOrEmpty(c.Topic.Sets))
            {
                Party.Flags.Set(c.Topic.Sets, true);
            }
        }

        /// <summary>Whether the person talks at all yet (Dace only once he's been saved).</summary>
        public bool Talks(string personId) => Crpg.Game.World.Talk.Talks(Crpg.Game.World.Talk.SetFor(Party.Registry, personId), Party);

        public string Opinion(string personId) =>
            !Party.Registry.TryGet<Crpg.Data.PersonData>(personId, out var person) ? string.Empty
            : Crpg.Game.World.Talk.Opinion(person, Party, Crpg.Game.World.Talk.Settings(Party.Registry), Crpg.Game.World.Week.Settings(Party.Registry), InParty);

        public string Rumour(int roll) => Crpg.Game.World.Talk.Rumour(Party, Crpg.Game.World.Talk.Settings(Party.Registry), roll);

        public void Mark(string amountName) => Party.Standing.ChangeMark(amountName, "dialogue");

        /// <summary>
        /// T-4: shows a readable (a letter, a notice) or, from Z-5, a lore book. Either goes into the Journal's Library,
        /// and a book gives its reward the first time its words are read. Unknown IDs are a content error.
        /// </summary>
        public void Read(string readableId)
        {
            var result = Party.Library.Open(readableId);
            if (result.FirstFound)
            {
                Report($"Added to the Library: {result.Entry.Name}.");
            }

            if (result.Reward != null)
            {
                Report("Reward: " + result.Reward.Text);
            }
        }

        // ---- Flags ----

        public bool Flag(string id) => Party.Flags.GetBool(id);

        public int FlagInt(string id) => Party.Flags.GetInt(id);

        /// <summary>Sets a bool flag from "true"/"false" or an int flag from a number, by the flag's declared type.</summary>
        public void SetFlag(string id, string value)
        {
            if (!Party.Flags.IsDeclared(id))
            {
                throw new ArgumentException($"\"{id}\" isn't a declared flag.", nameof(id));
            }

            if (bool.TryParse(value, out var b))
            {
                Party.Flags.Set(id, b);
            }
            else if (int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var i))
            {
                Party.Flags.Set(id, i);
            }
            else if (float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f) && f == Math.Floor(f))
            {
                Party.Flags.Set(id, (int)f);
            }
            else
            {
                throw new ArgumentException($"\"{value}\" isn't true, false or a whole number.", nameof(value));
            }
        }

        public void IncrementFlag(string id) => Party.Flags.Increment(id);

        // ---- Party ----

        public PartyMember Companion(string companionId) => Party.Members.FirstOrDefault(m => m.Build.CompanionId == companionId);

        public bool InParty(string companionId)
        {
            Party.Standing.KindOf(companionId);
            return Companion(companionId) != null;
        }

        /// <summary>4c: still with you, in the party or waiting at camp (someone who left for good isn't).</summary>
        public bool Recruited(string companionId) => Party.FindCompanion(companionId) != null;

        public string ApprovalWord(string companionId) => Party.Standing.GetWord(companionId);

        /// <summary>True when the companion's approval word is <paramref name="word"/> or better (Neutral, Friendly, Loyal...).</summary>
        public bool ApprovalAtLeast(string companionId, string word)
        {
            var words = Party.Standing.Settings.Words;
            var band = words.FindIndex(w => string.Equals(w.Approval, word, StringComparison.OrdinalIgnoreCase));
            if (band < 0)
            {
                throw new ArgumentException($"\"{word}\" isn't an approval word.", nameof(word));
            }

            return Party.Standing.Get(companionId) >= words[band].Min;
        }

        // ---- Checks (D-1, D-2) ----

        /// <summary>Party members who may roll this check (the main character, a named companion, or anyone when the player chooses).</summary>
        public IReadOnlyList<PartyMember> Rollers(DialogueCheck check)
        {
            HintEvents.Raise(Crpg.Data.HintData.DialogueCheck);
            switch (check.Roller)
            {
                case CheckRoller.Choose:
                    return Party.Members.Where(m => !m.Character.IsDead).ToList();
                case CheckRoller.Companion:
                    var companion = Companion(check.CompanionId);
                    return companion == null ? new List<PartyMember>() : new List<PartyMember> { companion };
                default:
                    return Party.MainCharacter == null ? new List<PartyMember>() : new List<PartyMember> { Party.MainCharacter };
            }
        }

        public int ModifierOf(PartyMember member, string skill) => member.Character.GetStatistic(skill).Modifier;

        public CheckAttempt AttemptOf(DialogueCheck check) => State.Checks.TryGetValue(check.LineId, out var attempt) ? attempt : null;

        public CheckStatus StatusOf(DialogueCheck check)
        {
            var attempt = AttemptOf(check);
            if (attempt == null || (check.Repeatable && Rollers(check).Count > 0))
            {
                return Rollers(check).Count > 0 ? CheckStatus.Open : CheckStatus.Used;
            }

            if (!attempt.Succeeded && check.RetryOnImprove && Rollers(check).Any(m => ModifierOf(m, check.Skill) > attempt.Modifier))
            {
                return CheckStatus.Reopened;
            }

            return CheckStatus.Used;
        }

        /// <summary>4c: applies the story's adjustments to a check read from tags (#dc_less). Returns the same check.</summary>
        public DialogueCheck Prepare(DialogueCheck check)
        {
            // BB-1: "#check:religion:level" takes its DC from the level table, by the main character's level.
            if (check != null && check.DcByLevel)
            {
                check.Dc = LevelBasedDc.ForLevel(Party.MainCharacter?.Level ?? 1);
                check.DcByLevel = false;
            }

            if (check?.DcLessFlag != null)
            {
                check.Dc = Math.Max(1, check.Dc - Math.Max(0, Party.Flags.GetInt(check.DcLessFlag)));
                check.DcLessFlag = null;
            }

            return check;
        }

        public bool CanTry(DialogueCheck check) => StatusOf(check) != CheckStatus.Used;

        /// <summary>Rolls the check with the member's real modifier (the rules engine decides the degree) and remembers it.</summary>
        public CheckAttempt Roll(DialogueCheck check, PartyMember roller = null)
        {
            if (!CanTry(check))
            {
                throw new InvalidOperationException($"The check on {check.LineId} has been tried and can't be tried again.");
            }

            var candidates = Rollers(check);
            roller = roller ?? candidates.OrderByDescending(m => ModifierOf(m, check.Skill)).First();
            if (!candidates.Contains(roller))
            {
                throw new ArgumentException($"{roller.Name} can't roll this check.", nameof(roller));
            }

            return RollAndRecord(check, roller, heroPoint: false);
        }

        // ---- Hero points ----

        /// <summary>
        /// Who could spend a hero point to reroll this attempt: the member who rolled it, if it failed, it isn't already
        /// a reroll, they have a point and their "Ask to use hero points" toggle is on. Null otherwise.
        /// </summary>
        public PartyMember HeroPointRerollFor(CheckAttempt attempt)
        {
            if (attempt == null || attempt.Succeeded || attempt.HeroPointReroll)
            {
                return null;
            }

            var member = Party.Members.FirstOrDefault(m => m.Build.Id == attempt.RolledBy);
            return member != null && member.HeroPoints.CanOffer ? member : null;
        }

        /// <summary>Spends 1 hero point to reroll the last attempt at this check; the second result stands.</summary>
        public CheckAttempt RerollWithHeroPoint(DialogueCheck check)
        {
            State.Checks.TryGetValue(check.LineId, out var attempt);
            var member = HeroPointRerollFor(attempt) ?? throw new InvalidOperationException($"The check on {check.LineId} can't be rerolled with a hero point.");
            member.HeroPoints.SpendOne();
            return RollAndRecord(check, member, heroPoint: true);
        }

        // ---- The Mark's Second Chance (4c-2) ----

        /// <summary>
        /// How many times the Mark has offered Second Chance or Cold Surge (an int flag). PM default (round 3): Second
        /// Chance at most three times in the release. The two share the budget so that accepting everything, side
        /// quests included, stays below Claimed (70): see StoryFixes4c2Tests.
        /// </summary>
        public const string MarkBoonOffersFlag = "flag.mark-boon-offers";

        public const int MarkBoonLimit = 3;

        public bool MarkBoonLeft => Party.Flags.GetInt(MarkBoonOffersFlag) < MarkBoonLimit;

        /// <summary>An offer was shown (it counts toward the three, taken or not).</summary>
        public void MarkBoonOffered() => Party.Flags.Set(MarkBoonOffersFlag, Party.Flags.GetInt(MarkBoonOffersFlag) + 1);

        /// <summary>Main-quest checks are the options in M1–M7's nodes, whose line IDs start "line:m&lt;n&gt;_".</summary>
        public static bool IsMainQuestCheck(DialogueCheck check) => check?.LineId != null && Regex.IsMatch(check.LineId, @"^line:m\d+_");

        /// <summary>
        /// Can the Mark offer Second Chance on this attempt: a failed main-quest check, not already rerolled (one fortune
        /// effect per check), the Mark is on the hero, and the Mark's offers aren't used up? Returns who rerolls, or null.
        /// </summary>
        public PartyMember SecondChanceFor(DialogueCheck check, CheckAttempt attempt)
        {
            if (attempt == null || attempt.Succeeded || attempt.HeroPointReroll || attempt.SecondChance || !IsMainQuestCheck(check)
                || Party.Standing.Get(Crpg.Game.Story.StandingIds.Mark) <= 0 || !MarkBoonLeft)
            {
                return null;
            }

            return Party.Members.FirstOrDefault(m => m.Build.Id == attempt.RolledBy);
        }

        /// <summary>Accepts: a favor's worth of Mark (and a strike for a forbidden cleric), then the reroll stands.</summary>
        public CheckAttempt RerollWithSecondChance(DialogueCheck check)
        {
            State.Checks.TryGetValue(check.LineId, out var attempt);
            var member = Party.Members.FirstOrDefault(m => m.Build.Id == attempt?.RolledBy)
                ?? throw new InvalidOperationException($"The check on {check.LineId} has no attempt to reroll.");
            Mark("favor");
            AnathemaStrike();
            var again = RollAndRecord(check, member, heroPoint: false);
            again.SecondChance = true;
            return again;
        }

        /// <summary>The <c>&lt;&lt;hero_point&gt;&gt;</c> command: every party member gains hero points (a story milestone).</summary>
        public void AwardHeroPoints(int amount)
        {
            foreach (var member in Party.Members)
            {
                member.HeroPoints.Gain(amount);
            }
        }

        private CheckAttempt RollAndRecord(DialogueCheck check, PartyMember roller, bool heroPoint)
        {
            var statistic = roller.Character.GetStatistic(check.Skill);
            var result = statistic.Roll(Dice, check.Dc);
            var attempt = new CheckAttempt
            {
                LineId = check.LineId,
                Skill = check.Skill,
                Dc = check.Dc,
                RolledBy = roller.Build.Id,
                Modifier = statistic.Modifier,
                NaturalRoll = result.NaturalRoll,
                Total = result.Total,
                Degree = result.Degree,
                HeroPointReroll = heroPoint,
            };
            State.Checks[check.LineId] = attempt;
            LastCheck = attempt;
            State.Log.Add($"{roller.Name}: {Describe(check, attempt)}{(heroPoint ? " (hero point reroll)" : string.Empty)}");
            if (State.Log.Count > LogLength)
            {
                State.Log.RemoveAt(0);
            }

            return attempt;
        }

        /// <summary>"Diplomacy 12 + 7 = 19 vs DC 15: success".</summary>
        public static string Describe(DialogueCheck check, CheckAttempt attempt)
        {
            return $"{check.SkillName} {attempt.NaturalRoll} {(attempt.Modifier < 0 ? "-" : "+")} {Math.Abs(attempt.Modifier)} = {attempt.Total} vs DC {attempt.Dc}: {Words(attempt.Degree)}";
        }

        public static string Words(DegreeOfSuccess degree)
        {
            switch (degree)
            {
                case DegreeOfSuccess.CriticalSuccess: return "critical success";
                case DegreeOfSuccess.Success: return "success";
                case DegreeOfSuccess.Failure: return "failure";
                default: return "critical failure";
            }
        }

        /// <summary>check_result(): the last check's degree as crit_success, success, failure or crit_failure ("" before any check).</summary>
        public string CheckResult()
        {
            if (LastCheck == null)
            {
                return string.Empty;
            }

            switch (LastCheck.Degree)
            {
                case DegreeOfSuccess.CriticalSuccess: return CritSuccess;
                case DegreeOfSuccess.Success: return Success;
                case DegreeOfSuccess.Failure: return Failure;
                default: return CritFailure;
            }
        }

        public bool CheckPassed() => LastCheck != null && LastCheck.Succeeded;

        /// <summary>A new conversation starts with no "last check" (check_result() is empty until one is rolled).</summary>
        public void ForgetLastCheck() => LastCheck = null;

        public void RequestAutosave() => Autosave("before a choice");

        /// <summary>
        /// BB-1: the <c>&lt;&lt;autosave_now&gt;&gt;</c> command: an autosave that the "one was made moments ago" rule can't
        /// skip, for the few places where the story must be on disk (the end of the chapter). The Unity side points it
        /// at the save system; until then it is an ordinary autosave.
        /// </summary>
        public Action<string> AutosaveNow { get; set; }

        public void RequestAutosaveNow() => (AutosaveNow ?? Autosave)("the end of a chapter");

        // ---- BB-1: the point of no return ----

        /// <summary>
        /// The <c>&lt;&lt;before_council&gt;&gt;</c> command: shows the card listing the side and companion quests still
        /// unfinished and what each would add. It isn't kept in the Library (it is a warning, not a paper).
        /// </summary>
        public Crpg.Data.ReadableData ShowUnfinishedQuests()
        {
            var card = PointOfNoReturn.Card(Party);
            Readables.Open(card);
            return card;
        }

        // ---- BB-2: the night before the council ----

        /// <summary>
        /// The <c>&lt;&lt;night_before_begin&gt;&gt;</c> command: night falls and whoever the player earned comes to stand
        /// with the party (their flags are set for the script's lines). The Unity side then sets the yard.
        /// </summary>
        public NightBeforeRoster BeginNightBefore() => NightBefore.Begin(Party);

        /// <summary>The <c>&lt;&lt;night_before_open_door&gt;&gt;</c> command: no fight; the witnesses and the chest are taken.</summary>
        public void OpenNightBeforeDoor() => NightBefore.OpenTheDoor(Party);

        /// <summary><c>proof_lost()</c>: points of proof strength Harrow's men carried off in the night.</summary>
        public int ProofLost() => NightBefore.ProofLost(Party);

        /// <summary><c>night_taken("vettel")</c>: was this witness (or "chest") taken in the night?</summary>
        public bool NightTaken(string targetId) => NightBefore.WasTaken(Party, targetId);

        // ---- T-3: story items ----

        /// <summary>Puts one of the item into the first pack (of the main character first) that has room.</summary>
        public void GiveItem(string itemId)
        {
            var item = new Crpg.Game.Inventory.InventoryItem(Party.Registry.Get<Crpg.Data.ItemData>(itemId));
            var placed = Party.Members.OrderBy(m => m == Party.MainCharacter ? 0 : 1).Any(m => m.Inventory.Grid.TryAdd(item));
            Report(placed ? $"Received: {item.Item.Name}" : $"No room for {item.Item.Name}");
        }

        /// <summary>Takes one of the item from whoever carries it (packs or worn); false when nobody has it.</summary>
        public bool TakeItem(string itemId)
        {
            foreach (var member in Party.Members)
            {
                var item = member.Inventory.AllItems.FirstOrDefault(i => i.Item.Id == itemId);
                if (item != null && member.Inventory.Remove(item))
                {
                    Report($"Gave away: {item.Item.Name}");
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// T-3: days of care (the chapel after the blast): a full night's rest (spells, hero points, conditions), then
        /// everyone alive is back to full HP.
        /// </summary>
        public void TendWounds()
        {
            PartyCare.Rest(Party);
            foreach (var member in Party.Members.Where(m => !m.Character.IsDead))
            {
                member.Character.Heal(member.Character.MaxHitPoints);
            }
        }

        /// <summary>
        /// Z-4 (D7): days in a sickbed. The care is <see cref="TendWounds"/>; then the clock moves on so the hero wakes
        /// at <paramref name="hour"/> o'clock exactly <paramref name="days"/> days after the day they went under. A new
        /// game starts on day 1, so "asleep three days" wakes on day 4 (the old count rested first, then added three
        /// whole days, then waited for morning: day 5).
        /// </summary>
        public void Recover(int days, int hour)
        {
            var clock = Party.Clock;
            var startDay = clock.Day;
            TendWounds();
            var wake = ((long)(startDay - 1 + Math.Max(1, days)) * PartyClock.MinutesPerDay) + (hour * 60);
            if (wake > clock.Minutes)
            {
                clock.Advance((int)(wake - clock.Minutes));
            }
        }

        /// <summary>Z-4 (R5-24): a line for an active quest's journal (what someone said), written once.</summary>
        public void JournalNote(string questId, string text) => Party.Quests.Note(questId, text);

        // ---- T-4: story feats and coin ----

        /// <summary>
        /// Gives the main character a story feat (a Mark gift, a rite's blessing): it joins their build, so it's saved and
        /// survives rebuilds, and its effects apply now. Nothing happens if they already have it.
        /// </summary>
        public void GrantStoryFeat(string featId)
        {
            var member = Party.MainCharacter;
            var feat = Party.Registry.Get<Crpg.Data.FeatData>(featId);
            if (member == null || member.Build.StoryFeats.Contains(featId))
            {
                return;
            }

            member.Build.StoryFeats.Add(featId);
            Crpg.Data.FeatEffects.Apply(member.Character, feat);
            Report($"{member.Name} gains {feat.Name}.");
        }

        public bool HasStoryFeat(string featId) => Party.MainCharacter?.Build.StoryFeats.Contains(featId) ?? false;

        /// <summary>T-4: the main character's background, class and saint IDs (empty when none), for lines that
        /// depend on who the player is.</summary>
        public string PlayerBackground => Party.MainCharacter?.Build.BackgroundId ?? string.Empty;

        /// <summary>FF-13: pc_is(id): the player character is this ancestry, heritage, background, class or saint, or the Mark shows at stage N ("mark.N").</summary>
        public bool PlayerIs(string id) => Crpg.Game.World.Identity.Matches(Party, id);

        /// <summary>FF-13: the tag an identity option shows ("[Dwarf]").</summary>
        public string IdentityTag(string id) => Crpg.Game.World.Identity.Tag(Party.Registry, id);

        public string PlayerClass => Party.MainCharacter?.Build.ClassId ?? string.Empty;

        public string PlayerSaint => Party.MainCharacter?.Build.SaintId ?? string.Empty;

        /// <summary>T-4: is the main character a cleric whose saint's anathema forbids the Mark's bargains?</summary>
        public bool MarkForbidden()
        {
            var build = Party.MainCharacter?.Build;
            if (build == null || !Crpg.Data.ClassData.FollowsSaint(Party.Registry, build.ClassId) || string.IsNullOrEmpty(build.SaintId))
            {
                return false;
            }

            return Party.Registry.TryGet<Crpg.Data.SaintData>(build.SaintId, out var saint) && saint.ForbidsMarkBargains;
        }

        /// <summary>T-6: strikes that break a cleric's anathema (PM default: three).</summary>
        public const int AnathemaStrikesToBreak = 3;

        /// <summary>
        /// T-6: accepting a Mark offer as such a cleric is a strike against their saint's anathema: one for a favor, three
        /// for a gift. The saint warns at the first and second; at the third, anathema is broken (flag.anathema-broken) and
        /// the cleric loses divine font and cleric spellcasting until Father Tobin's atonement. Returns the strikes now.
        /// </summary>
        public int AnathemaStrike(int strikes = 1)
        {
            if (!MarkForbidden() || Party.Flags.GetBool(PartyState.AnathemaBrokenFlag))
            {
                return Party.Flags.GetInt(PartyState.AnathemaStrikesFlag);
            }

            var total = Math.Min(AnathemaStrikesToBreak, Party.Flags.GetInt(PartyState.AnathemaStrikesFlag) + strikes);
            Party.Flags.Set(PartyState.AnathemaStrikesFlag, total);
            var saint = Party.Registry.Get<Crpg.Data.SaintData>(Party.MainCharacter.Build.SaintId).Name;
            if (total >= AnathemaStrikesToBreak)
            {
                Party.Flags.Set(PartyState.AnathemaBrokenFlag, true);
                Report?.Invoke($"{saint} has turned away. Your divine font and cleric spells are gone until you atone (Father Tobin).");
            }
            else
            {
                Report?.Invoke(total == 1
                    ? $"A cold weight settles on your prayers. {saint} has seen what you took. (Anathema: 1 of {AnathemaStrikesToBreak})"
                    : $"Your prayers come back hollow. {saint} will not watch this again. (Anathema: 2 of {AnathemaStrikesToBreak})");
            }

            return total;
        }

        /// <summary>
        /// T-6: the Atone ritual's cost (Player Core 2 / Remaster: 20 gp times the target's level), in copper. Father
        /// Tobin leads it; the cleric pays the materials and a day passes.
        /// </summary>
        public int AtonementCost() => 2000 * Math.Max(1, Party.MainCharacter?.Level ?? 1);

        /// <summary>T-6: Father Tobin's atonement: pays the cost, takes a day, and restores the saint's gifts.</summary>
        public bool Atone()
        {
            var cost = AtonementCost();
            if (!Party.Flags.GetBool(PartyState.AnathemaBrokenFlag) || !Party.Purse.CanAfford(cost))
            {
                return false;
            }

            Party.Purse.TrySpend(cost);
            Party.Clock.Advance(24 * 60);
            Party.Flags.Set(PartyState.AnathemaBrokenFlag, false);
            Party.Flags.Set(PartyState.AnathemaStrikesFlag, 0);
            Party.Flags.Set("flag.atoned", true);
            return true;
        }

        /// <summary>arcane, divine, occult or primal; empty for a character who casts no spells.</summary>
        public string PlayerTradition => Party.MainCharacter?.Spells?.Tradition ?? string.Empty;

        /// <summary>Coin in copper (100 cp is 1 gp).</summary>
        public int Copper => Party.Purse.Copper;

        private Crpg.Data.EconomySettingsData Economy => Crpg.Game.Trade.Economy.Settings(Party.Registry);

        private int PartyLevel => Party.Members.Count == 0 ? 1 : Party.Members.Max(m => m.Level);

        /// <summary>GG-7: the bank. Each reports what happened (or why not).</summary>
        public void BankDeposit(int copper) => Report(Crpg.Game.Trade.Bank.Deposit(Party, copper, Economy) ?? $"The House holds {Crpg.Game.Inventory.Purse.Format(Party.Trade.Banked)} of yours.");

        public void BankWithdraw(int copper) => Report(Crpg.Game.Trade.Bank.Withdraw(Party, copper) ?? $"Received {Crpg.Game.Inventory.Purse.Format(copper)}.");

        public void BankBorrow(int copper) => Report(Crpg.Game.Trade.Bank.Borrow(Party, copper, PartyLevel, Economy) ?? $"Borrowed {Crpg.Game.Inventory.Purse.Format(copper)}; {Crpg.Game.Inventory.Purse.Format(Party.Trade.Owed)} due in {Economy.LoanDays} days.");

        public void BankRepay() => Report(Crpg.Game.Trade.Bank.Repay(Party) ?? "The loan is cleared.");

        public int Banked() => Party.Trade.Banked;

        public int Owed() => Party.Trade.Owed;

        public int LoanLimit() => Crpg.Game.Trade.Bank.LoanLimit(PartyLevel, Economy);

        public int LoanDue() => Party.Trade.DueDay <= 0 ? 0 : (int)Math.Max(0, Party.Trade.DueDay - Party.Clock.Day);

        public void GiveCopper(int copper)
        {
            Party.Purse.Add(copper);
            Report($"Received {Crpg.Game.Inventory.Purse.Format(copper)}.");
        }

        /// <summary>DD-5: the fine the watch asks for theft, in copper (settings.world-life).</summary>
        public int TheftFine => Crpg.Game.Theft.TheftRules.Settings(Party.Registry).FineCopper;

        /// <summary>DD-5: gives back what was stolen in town (what the party still carries).</summary>
        public void ReturnStolen()
        {
            var count = Crpg.Game.Theft.TheftRules.ReturnStolen(Party);
            Report(count == 0 ? "Nothing to give back." : $"Gave back {count} stolen item(s).");
        }

        /// <summary>DD-5: the sergeant has dealt with the party's thefts (she won't come again for these).</summary>
        public void TheftSettled()
        {
            Party.Thefts.Confronted = true;
            Party.Thefts.ForgetStolenInTown();
        }

        /// <summary>Pays from the party purse; false (and nothing paid) when there isn't enough.</summary>
        public bool PayCopper(int copper)
        {
            var paid = Party.Purse.TrySpend(copper);
            if (paid)
            {
                Report($"Paid {Crpg.Game.Inventory.Purse.Format(copper)}.");
            }

            return paid;
        }

        public bool HasItem(string itemId) => Party.Members.Any(m => m.Inventory.AllItems.Any(i => i.Item.Id == itemId));

        /// <summary>
        /// P-4 fix 29: can someone in the party cast this spell right now from their own magic (a cantrip, focus point,
        /// unspent prepared slot or spell slot)? Items and scrolls don't count.
        /// </summary>
        public bool CanCast(string spellId) => CastOption(spellId).member != null;

        /// <summary>P-4 fix 29: casts a spell outside a fight for a story beat, spending what it costs. False if no one can.</summary>
        public bool CastForStory(string spellId)
        {
            var (member, option) = CastOption(spellId);
            if (member == null)
            {
                return false;
            }

            member.Spells.Spend(option);
            Report($"{member.Name} casts {option.Spell.Name}.");
            return true;
        }

        private (Party.PartyMember member, Spells.SpellCastOption option) CastOption(string spellId)
        {
            foreach (var member in Party.Members)
            {
                var option = member.Spells?.CastOptions()
                    .Where(o => o.Spell.Id == spellId && o.Usable && OwnMagic(o.Kind))
                    .OrderBy(o => o.Rank)
                    .FirstOrDefault();
                if (option != null)
                {
                    return (member, option);
                }
            }

            return (null, null);
        }

        private static bool OwnMagic(Spells.SpellSourceKind kind) =>
            kind == Spells.SpellSourceKind.Cantrip || kind == Spells.SpellSourceKind.PreparedSlot
            || kind == Spells.SpellSourceKind.SpontaneousSlot || kind == Spells.SpellSourceKind.Focus;
    }
}
