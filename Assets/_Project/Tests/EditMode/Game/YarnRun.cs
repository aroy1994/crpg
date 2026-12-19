using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Crpg.Data;
using Crpg.Game.Dialogue;
using Crpg.Game.Party;
using Yarn.Compiler;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// 4c: plays the real Yarn scripts without Unity, the way a player would. The compiled program runs on Yarn's own
    /// virtual machine; every function and every state-changing command goes to <see cref="DialogueApi"/>, as in the
    /// game (staging commands like camera moves are only recorded). Options are picked by preferred text, else the first
    /// one available, so a test can walk a branch to its end and check what was said and set.
    /// </summary>
    public sealed class YarnRun : Yarn.IDialogueResponder
    {
        private const string ProjectFile = "Assets/_Project/Dialogue/Crpg.yarnproject";
        private const int MaxSteps = 5000;

        private static CompilationResult _compiled;

        private readonly Yarn.Dialogue _dialogue;
        private readonly string[] _prefer;
        private bool _done;

        public YarnRun(PartyState party, params string[] prefer)
        {
            Party = party;
            Dice = new FixedDice();
            Api = new DialogueApi(party, Dice);
            _prefer = prefer ?? Array.Empty<string>();
            var storage = new Yarn.MemoryVariableStore();
            storage.Program = Compiled.Program;
            _dialogue = new Yarn.Dialogue(storage) { Responder = this };
            _dialogue.Program = Compiled.Program;
            Register();
        }

        public PartyState Party { get; }

        /// <summary>FF-3: each preferred option is taken at most once a run (menus that loop back to themselves).</summary>
        public bool PreferOnce { get; set; }

        /// <summary>FF-4: bark sets cued by the dialogue (the town reacting), in order.</summary>
        public List<string> Cues { get; } = new List<string>();

        /// <summary>FF-3: roll an option's #check as the dialogue panel does (with <see cref="Dice"/>), so check_passed() answers.</summary>
        public bool RollChecks { get; set; }

        private readonly HashSet<string> _used = new HashSet<string>();

        /// <summary>What every die rolls (capped by its size): 10 by default; 20 passes checks, 1 fails them.</summary>
        public FixedDice Dice { get; }

        public DialogueApi Api { get; }

        /// <summary>Every line shown, as "Speaker: text" (or plain narration).</summary>
        public List<string> Lines { get; } = new List<string>();

        /// <summary>Every command run, as written ("set_flag flag.x true").</summary>
        public List<string> Commands { get; } = new List<string>();

        /// <summary>Every option offered (available or not), as "text" or "(unavailable) text".</summary>
        public List<string> Offered { get; } = new List<string>();

        public List<string> Chosen { get; } = new List<string>();

        /// <summary>The line IDs ("line:m6_vigil_sign_easy") of every option that was available.</summary>
        public List<string> OfferedLineIds { get; } = new List<string>();

        public List<string> Nodes { get; } = new List<string>();

        /// <summary>Lines and chosen options together, in order, for readable failure messages.</summary>
        public string Transcript => string.Join("\n", Lines);

        public static CompilationResult Compiled
        {
            get
            {
                if (_compiled == null)
                {
                    var project = Project.LoadFromFile(Path.GetFullPath(ProjectFile));
                    _compiled = Compiler.Compile(CompilationJob.CreateFromProject(project));
                }

                return _compiled;
            }
        }

        public static bool NodeExists(string node) => Compiled.Program.Nodes.ContainsKey(node);

        /// <summary>Plays a node to the end (or to a fight or a stop). Returns this run, for chaining asserts.</summary>
        public YarnRun Play(string node)
        {
            _done = false;
            _steps = 0;
            _dialogue.SetNode(node, CancellationToken.None).GetAwaiter().GetResult();
            _dialogue.Start(_cancel.Token).GetAwaiter().GetResult();
            return this;
        }

        private int _steps;
        private readonly CancellationTokenSource _cancel = new CancellationTokenSource();

        private void Step()
        {
            if (++_steps > MaxSteps)
            {
                throw new InvalidOperationException($"Didn't finish in {MaxSteps} steps.\n{Transcript}");
            }
        }

        public bool Said(string contains) => Lines.Any(l => l.IndexOf(contains, StringComparison.OrdinalIgnoreCase) >= 0);

        public bool Ran(string commandStart) => Commands.Any(c => c.StartsWith(commandStart, StringComparison.Ordinal));

        public bool WasOffered(string contains) => Offered.Any(o => !o.StartsWith("(unavailable)") && o.IndexOf(contains, StringComparison.OrdinalIgnoreCase) >= 0);

        // ---- Yarn handlers ----

        public ValueTask PrepareForLines(List<string> lineIDs, CancellationToken token) => default;

        public ValueTask HandleDialogueComplete()
        {
            _done = true;
            return default;
        }

        public ValueTask HandleNodeComplete(string node, CancellationToken token) => default;

        public ValueTask HandleNodeStart(string node, CancellationToken token)
        {
            Nodes.Add(node);
            return default;
        }

        public bool CanCallFunction(string functionName) => _functions.ContainsKey(functionName)
            || functionName == "visited" || functionName == "visited_count";

        public ValueTask<IConvertible> InvokeFunction(string functionName, IConvertible[] parameters, CancellationToken token)
        {
            if (functionName == "visited")
            {
                return new ValueTask<IConvertible>(_dialogue.GetNodeVisitCount(parameters[0].ToString()) > 0);
            }

            if (functionName == "visited_count")
            {
                return new ValueTask<IConvertible>((int)_dialogue.GetNodeVisitCount(parameters[0].ToString()));
            }

            var function = _functions[functionName];
            var args = function.Method.GetParameters().Select((p, i) => Convert.ChangeType(parameters[i], p.ParameterType)).ToArray();
            return new ValueTask<IConvertible>((IConvertible)function.DynamicInvoke(args));
        }

        public ValueTask HandleLine(Yarn.Line line, CancellationToken token)
        {
            Step();
            Lines.Add(Text(line.ID, line.Substitutions));
            return default;
        }

        public ValueTask<int> HandleOptions(Yarn.OptionSet options, CancellationToken token)
        {
            Step();
            var shown = options.Options.Select(o => (option: o, text: Tagged(o.Line.ID, Text(o.Line.ID, o.Line.Substitutions)))).ToList();
            foreach (var (option, text) in shown)
            {
                Offered.Add(option.IsAvailable ? text : "(unavailable) " + text);
                if (option.IsAvailable)
                {
                    OfferedLineIds.Add(option.Line.ID);
                }
            }

            var available = shown.Where(s => s.option.IsAvailable).ToList();
            if (available.Count == 0)
            {
                throw new InvalidOperationException("No option is available.\n" + Transcript);
            }

            var pick = available[0];
            foreach (var preferred in _prefer.Where(p => !PreferOnce || !_used.Contains(p)))
            {
                var match = available.FindIndex(s => s.text.IndexOf(preferred, StringComparison.OrdinalIgnoreCase) >= 0);
                if (match >= 0)
                {
                    pick = available[match];
                    _used.Add(preferred);
                    break;
                }
            }

            if (RollChecks && Compiled.StringTable.TryGetValue(pick.option.Line.ID, out var picked) && picked.metadata != null)
            {
                var check = DialogueCheck.FromTags(picked.metadata, pick.option.Line.ID);
                if (check != null)
                {
                    Api.Roll(Api.Prepare(check));
                }
            }

            Chosen.Add(pick.text);
            Lines.Add("> " + pick.text);
            return new ValueTask<int>(pick.option.ID);
        }

        public ValueTask HandleCommand(Yarn.Command command, CancellationToken token)
        {
            Step();
            Commands.Add(command.Text);
            var parts = Split(command.Text);
            Dispatch(parts[0], parts.Skip(1).ToArray());
            return default;
        }

        private void Dispatch(string name, string[] a)
        {
            switch (name)
            {
                case "standing": Api.ChangeStanding(a[0], int.Parse(a[1])); break;
                case "meet": Api.Meet(a[0]); break;
                case "topic_heard": Api.TopicHeard(a[0]); break;
                case "act_use": Api.ActivityUse(a[0]); break;
                case "bark_cue": Cues.Add(a[0]); break;
                case "remember": Api.Remember(a[0], a[1]); break;
                case "mark": Api.Mark(a[0]); break;
                case "pass_time": Api.PassTime(int.Parse(a[0])); break;
                case "pass_until_hour": Api.PassUntilHour(int.Parse(a[0])); break;
                case "news": Api.News(a[0], int.Parse(a[1])); break;
                case "anathema": Api.AnathemaStrike(1); break;
                case "anathema_gift": Api.AnathemaStrike(3); break;
                case "atone": Api.Atone(); break;
                case "read": Api.Read(a[0]); break;
                case "before_council": Api.ShowUnfinishedQuests(); break;
                case "night_before_begin": Api.BeginNightBefore(); break;
                case "night_before_open_door": Api.OpenNightBeforeDoor(); break;
                case "set_flag": Api.SetFlag(a[0], a[1]); break;
                case "inc_flag": Api.IncrementFlag(a[0]); break;
                case "quest_start": Api.QuestStart(a[0]); break;
                case "quest_stage": Api.QuestStage(a[0], a[1]); break;
                case "quest_objective": Api.QuestObjective(a[0], a[1]); break;
                case "quest_complete": Api.QuestComplete(a[0]); break;
                case "quest_fail": Api.QuestFail(a[0]); break;
                case "join_party": Api.JoinParty(a[0]); break;
                case "leave_party": Api.LeaveParty(a[0]); break;
                case "suspicion": Api.ChangeSuspicion(int.Parse(a[0])); break;
                case "hide_mark": Api.HideMark(bool.Parse(a[0])); break;
                case "give_item": Api.GiveItem(a[0]); break;
                case "take_item": Api.TakeItem(a[0]); break;
                case "cast_spell": Api.CastForStory(a[0]); break;
                case "tend_wounds": Api.TendWounds(); break;
                case "recover": Api.Recover(int.Parse(a[0]), int.Parse(a[1])); break;
                case "journal": Api.JournalNote(a[0], a[1]); break;
                case "grant_feat": Api.GrantStoryFeat(a[0]); break;
                case "give_copper": Api.GiveCopper(int.Parse(a[0])); break;
                case "pay_copper": Api.PayCopper(int.Parse(a[0])); break;
                case "hero_point": Api.AwardHeroPoints(HeroPoints.SettingsFrom(Api.Party.Registry).Milestone); break;
                default: break; // staging (camera, fades, hints, travel, end screen): recorded only
            }
        }

        private readonly Dictionary<string, Delegate> _functions = new Dictionary<string, Delegate>();

        private void Register()
        {
            var library = this;
            library.Fn("anathema_strikes", (Func<float>)(() => Api.Party.Flags.GetInt(PartyState.AnathemaStrikesFlag)));
            library.Fn("atonement_cost", (Func<float>)(() => Api.AtonementCost()));
            library.Fn("has_feat", (Func<string, bool>)(id => Api.HasStoryFeat(id)));
            library.Fn("copper", (Func<float>)(() => Api.Copper));
            library.Fn("has_item", (Func<string, bool>)(id => Api.HasItem(id)));
            library.Fn("can_cast", (Func<string, bool>)(id => Api.CanCast(id)));
            library.Fn("standing", (Func<string, float>)(id => Api.Standing(id)));
            library.Fn("quest_state", (Func<string, string>)(id => Api.QuestState(id)));
            library.Fn("quest_stage", (Func<string, string>)(id => Api.QuestStageOf(id)));
            library.Fn("suspicion_stage", (Func<float>)(() => Api.SuspicionStage()));
            library.Fn("mark_forbidden", (Func<bool>)(() => Api.MarkForbidden()));
            library.Fn("pc_background", (Func<string>)(() => Api.PlayerBackground));
            library.Fn("pc_is", (Func<string, bool>)(id => Api.PlayerIs(id)));
            library.Fn("pc_class", (Func<string>)(() => Api.PlayerClass));
            library.Fn("pc_saint", (Func<string>)(() => Api.PlayerSaint));
            library.Fn("pc_tradition", (Func<string>)(() => Api.PlayerTradition));
            library.Fn("mark_visible", (Func<bool>)(() => Api.MarkVisible()));
            library.Fn("topic_open", (Func<string, bool>)(id => Api.TopicOpen(id)));
            library.Fn("topic_new", (Func<string, bool>)(id => Api.TopicNew(id)));
            library.Fn("talks", (Func<string, bool>)(id => Api.Talks(id)));
            library.Fn("opinion", (Func<string, string>)(id => Api.Opinion(id)));
            library.Fn("rumour", (Func<float, string>)(roll => Api.Rumour((int)roll)));
            library.Fn("meal_on_menu", (Func<string, bool>)((a0) => Api.MealOnMenu(a0)));
            library.Fn("meal_price", (Func<string, float>)((a0) => (float)(Api.MealPrice(a0))));
            library.Fn("meal_price_text", (Func<string, string>)((a0) => Api.MealPriceText(a0)));
            library.Fn("buy_meal", (Func<string, string>)((a0) => Api.BuyMeal(a0)));
            library.Fn("can_cook", (Func<float>)(() => (float)(Api.CanCook())));
            library.Fn("cook", (Func<float>)(() => (float)(Api.Cook())));
            library.Fn("can_rest", (Func<bool>)(() => Api.CanRest()));
            library.Fn("well_drink", (Func<string>)(() => Api.WellDrink()));
            library.Fn("bunk", (Func<bool>)(() => Api.Bunk()));
            library.Fn("act_open", (Func<string, bool>)((a0) => Api.ActivityOpen(a0)));
            library.Fn("act_result", (Func<string>)(() => Api.ActivityResult()));
            library.Fn("act_night", (Func<bool>)(() => Api.ActivityNight()));
            library.Fn("act_barred", (Func<bool>)(() => Api.ActivityBarred()));
            library.Fn("act_bell_hour", (Func<bool>)(() => Api.ActivityBellHour()));
            library.Fn("act_memorial", (Func<float>)(() => (float)(Api.ActivityMemorial())));
            library.Fn("act_given", (Func<float>)(() => (float)(Api.ActivityGiven())));
            library.Fn("act_rare", (Func<bool>)(() => Api.ActivityRareHooked()));
            library.Fn("act_unknown_herbs", (Func<float>)(() => (float)(Api.ActivityUnknownHerbs())));
            library.Fn("act_has_to_sell", (Func<string, bool>)((a0) => Api.ActivityHasToSell(a0)));
            library.Fn("act_job_up", (Func<string, bool>)((a0) => Api.ActivityJobUp(a0)));
            library.Fn("act_board_empty", (Func<bool>)(() => Api.ActivityBoardEmpty()));
            library.Fn("act_gather", (Func<string, float>)((a0) => (float)(Api.ActivityGather(a0))));
            library.Fn("act_track", (Func<string, bool>)((a0) => Api.ActivityTrack(a0)));
            library.Fn("act_strike", (Func<bool>)(() => Api.ActivityStrike()));
            library.Fn("act_cast", (Func<string, string>)((a0) => Api.ActivityCast(a0)));
            library.Fn("act_land", (Func<bool>)(() => Api.ActivityLand()));
            library.Fn("act_learn", (Func<float>)(() => (float)(Api.ActivityLearn())));
            library.Fn("act_sell", (Func<string, float>)((a0) => (float)(Api.ActivitySell(a0))));
            library.Fn("act_pray", (Func<string, string>)((a0) => Api.ActivityPray(a0)));
            library.Fn("act_candle", (Func<string, bool>)((a0) => Api.ActivityCandle(a0)));
            library.Fn("act_tithe", (Func<string, bool>)((a0) => Api.ActivityTithe(a0)));
            library.Fn("act_tithe_copper", (Func<float>)(() => (float)(Api.ActivityTitheCopper())));
            library.Fn("act_give", (Func<bool, bool>)((a0) => Api.ActivityGive(a0)));
            library.Fn("act_job", (Func<string, float>)((a0) => (float)(Api.ActivityJob(a0))));
            library.Fn("act_dice", (Func<float, float>)((a0) => (float)(Api.ActivityDice((int)a0))));
            library.Fn("act_cheat", (Func<float, string, float>)((a0, a1) => (float)(Api.ActivityCheat((int)a0, a1))));
            library.Fn("act_wrestled", (Func<string, bool, float>)((a0, a1) => (float)(Api.ActivityWrestled(a0, a1))));
            library.Fn("act_bed", (Func<bool>)(() => Api.ActivityBed()));
            library.Fn("mark_hidden", (Func<bool>)(() => Api.MarkHidden()));
            library.Fn("mark_close_look", (Func<float, bool>)(dc => Api.MarkCloseLook((int)dc)));
            library.Fn("standing_word", (Func<string, string>)(id => Api.StandingWord(id)));
            library.Fn("morality_label", (Func<string>)(() => Api.MoralityLabel()));
            library.Fn("mark_stage", (Func<float>)(() => Api.MarkStage()));
            library.Fn("flag", (Func<string, bool>)(id => Api.Flag(id)));
            library.Fn("proof_lost", (Func<float>)(() => Api.ProofLost()));
            library.Fn("night_taken", (Func<string, bool>)(id => Api.NightTaken(id)));
            library.Fn("flag_int", (Func<string, float>)(id => Api.FlagInt(id)));
            library.Fn("in_party", (Func<string, bool>)(id => Api.InParty(id)));
            library.Fn("recruited", (Func<string, bool>)(id => Api.Recruited(id)));
            library.Fn("approval_word", (Func<string, string>)(id => Api.ApprovalWord(id)));
            library.Fn("approval_at_least", (Func<string, string, bool>)((id, word) => Api.ApprovalAtLeast(id, word)));
            library.Fn("check_result", (Func<string>)(() => Api.CheckResult()));
            library.Fn("check_passed", (Func<bool>)(() => Api.CheckPassed()));
        }

        private void Fn(string name, Delegate function) => _functions[name] = function;

        /// <summary>FF-13: an option tagged #pc:&lt;id&gt; shows "[Dwarf]" before its text, as the dialogue panel does.</summary>
        private string Tagged(string id, string text)
        {
            var who = Compiled.StringTable.TryGetValue(id, out var info) ? info.metadata?.FirstOrDefault(m => m.StartsWith("pc:", StringComparison.Ordinal)) : null;
            return who == null ? text : Api.IdentityTag(who.Substring(3)) + " " + text;
        }

        private static string Text(string id, string[] substitutions)
        {
            var text = Compiled.StringTable.TryGetValue(id, out var info) ? info.text : id;
            for (var i = 0; substitutions != null && i < substitutions.Length; i++)
            {
                text = text.Replace("{" + i + "}", substitutions[i]);
            }

            return text;
        }

        private static string[] Split(string command) =>
            Regex.Matches(command, "\"[^\"]*\"|\\S+").Cast<Match>().Select(m => m.Value.Trim('"')).ToArray();

        public sealed class FixedDice : Crpg.Rules.Dice.IDiceRoller
        {
            public int Value { get; set; } = 10;

            public int Roll(int sides) => Math.Max(1, Math.Min(Value, sides));
        }

        // ---- Parties for tests ----

        public static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>The hero alone, plus any companions given as (build, approval).</summary>
        public static PartyState NewParty(params (string build, int approval)[] companions)
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            foreach (var (build, approval) in companions)
            {
                var member = Registry.Get<BuildData>(build).Clone();
                party.Add(member);
                party.Standing.Set(member.CompanionId, approval, "test");
            }

            return party;
        }
    }
}
