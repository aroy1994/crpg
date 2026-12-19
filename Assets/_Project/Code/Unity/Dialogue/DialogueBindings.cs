using System;
using Yarn.Unity;

namespace Crpg.Unity.Dialogue
{
    /// <summary>
    /// The Yarn commands and functions writers use (listed in Assets/_Project/Dialogue/README.md and declared in
    /// crpg.ysls.json so the Yarn compiler type-checks scripts). Each one forwards to <see cref="Crpg.Game.Dialogue.DialogueApi"/>.
    /// Yarn numbers are floats, so number-returning functions return float.
    /// Yarn keeps registered actions in one static table for the whole run (not per runner), so they're registered
    /// once and each call goes to the API of the conversation running now.
    /// </summary>
    public static class DialogueBindings
    {
        private static bool _registered;

        /// <summary>The API the commands and functions act on (set by the dialogue controller).</summary>
        public static Crpg.Game.Dialogue.DialogueApi Current { get; set; }

        public static void EnsureRegistered(DialogueRunner runner)
        {
            if (_registered)
            {
                return;
            }

            _registered = true;
            Func<Crpg.Game.Dialogue.DialogueApi> api = () => Current ?? throw new InvalidOperationException("No conversation is running.");
            Command(runner, "standing", (Action<string, int>)((id, amount) => api().ChangeStanding(id, amount)));
            Command(runner, "meet", (Action<string>)(id => api().Meet(id)));
            Command(runner, "remember", (Action<string, string>)((person, memory) => api().Remember(person, memory)));
            Command(runner, "topic_heard", (Action<string>)(id => api().TopicHeard(id)));
            Command(runner, "mark", (Action<string>)(amount => api().Mark(amount)));
            Command(runner, "fight", (Action<string>)(id => { if (Story.StoryDirector.Instance != null) { Story.StoryDirector.Instance.PendingFight = id; } }));
            Command(runner, "pass_time", (Action<int>)(minutes => api().PassTime(minutes)));
            Command(runner, "pass_until_hour", (Action<int>)(hour => api().PassUntilHour(hour)));
            Command(runner, "news", (Action<string, int>)((id, amount) => api().News(id, amount)));
            Command(runner, "anathema", (Action)(() => api().AnathemaStrike(1)));
            Command(runner, "anathema_gift", (Action)(() => api().AnathemaStrike(3)));
            Command(runner, "atone", (Action)(() => api().Atone()));
            Function(runner, "anathema_strikes", (Func<float>)(() => api().Party.Flags.GetInt(Crpg.Game.Party.PartyState.AnathemaStrikesFlag)));
            Function(runner, "atonement_cost", (Func<float>)(() => api().AtonementCost()));
            Command(runner, "read", (Func<string, System.Collections.IEnumerator>)(id => Read(api(), id)));
            Command(runner, "end_screen", (Func<System.Collections.IEnumerator>)(() => EndScreen(api())));
            Command(runner, "mirror", (Func<int, System.Collections.IEnumerator>)(fee => Mirror(api(), fee)));
            Command(runner, "before_council", (Func<System.Collections.IEnumerator>)(() => BeforeCouncil(api())));
            Command(runner, "set_flag", (Action<string, string>)((id, value) => api().SetFlag(id, value)));
            Command(runner, "inc_flag", (Action<string>)(id => api().IncrementFlag(id)));
            Command(runner, "autosave", (Action)(() => api().RequestAutosave()));
            Command(runner, "autosave_now", (Action)(() => api().RequestAutosaveNow()));
            // BB-2: the night before the council (the scene's own director sets the yard and starts the fight).
            Command(runner, "night_before_begin", (Action)(() => { var roster = api().BeginNightBefore(); Story.NightBeforeDirector.Instance?.SetTheYard(roster); }));
            Command(runner, "night_before_fight", (Action)(() => Story.NightBeforeDirector.Instance?.RequestFight()));
            Command(runner, "night_before_open_door", (Action)(() => { api().OpenNightBeforeDoor(); Story.NightBeforeDirector.Instance?.ClearTheYard(); }));
            Function(runner, "proof_lost", (Func<float>)(() => api().ProofLost()));
            Function(runner, "night_taken", (Func<string, bool>)(id => api().NightTaken(id)));
            Command(runner, "hero_point", (Action)(() => api().AwardHeroPoints(Crpg.Game.Party.HeroPoints.SettingsFrom(api().Party.Registry).Milestone)));

            Command(runner, "quest_start", (Action<string>)(id => api().QuestStart(id)));
            Command(runner, "quest_stage", (Action<string, string>)((id, stage) => api().QuestStage(id, stage)));
            Command(runner, "quest_objective", (Action<string, string>)((id, objective) => api().QuestObjective(id, objective)));
            Command(runner, "quest_complete", (Action<string>)(id => api().QuestComplete(id)));
            Command(runner, "quest_fail", (Action<string>)(id => api().QuestFail(id)));
            Command(runner, "join_party", (Action<string>)(id => api().JoinParty(id)));
            Command(runner, "join_from_world", (Action<string>)(id => api().JoinFromWorld(id)));
            // FF-12: the camp scene.
            Command(runner, "camp_cook", (Action)(() => api().CampCook()));
            Command(runner, "camp_watch", (Action<string>)(id => api().CampWatch(id)));
            Command(runner, "camp_tend", (Action)(() => api().CampTend()));
            Command(runner, "camp_talk_played", (Action)(() => api().CampTalkPlayed()));
            Command(runner, "camp_sleep", (Action)(() => api().CampSleep()));
            Function(runner, "camp_kind", (Func<string>)(() => api().CampKind()));
            Function(runner, "camp_talk", (Func<string>)(() => api().CampTalk()));
            Command(runner, "leave_party", (Action<string>)(id => api().LeaveParty(id)));
            Command(runner, "suspicion", (Action<int>)(amount => api().ChangeSuspicion(amount)));
            Command(runner, "hide_mark", (Action<bool>)(hidden => api().HideMark(hidden)));

            // T-3: story items and staging for scripted scenes.
            Command(runner, "give_item", (Action<string>)(id => api().GiveItem(id)));
            Command(runner, "take_item", (Action<string>)(id => api().TakeItem(id)));
            Command(runner, "tend_wounds", (Action)(() => api().TendWounds()));

            // T-4: story feats (the Mark's gifts) and coin.
            Command(runner, "grant_feat", (Action<string>)(id => api().GrantStoryFeat(id)));
            Command(runner, "give_copper", (Action<int>)(copper => api().GiveCopper(copper)));
            // GG-7: the bank.
            Command(runner, "bank_deposit", (Action<int>)(copper => api().BankDeposit(copper)));
            Command(runner, "bank_withdraw", (Action<int>)(copper => api().BankWithdraw(copper)));
            Command(runner, "bank_borrow", (Action<int>)(copper => api().BankBorrow(copper)));
            Command(runner, "bank_repay", (Action)(() => api().BankRepay()));
            Function(runner, "banked", (Func<int>)(() => api().Banked()));
            Function(runner, "owed", (Func<int>)(() => api().Owed()));
            Function(runner, "loan_limit", (Func<int>)(() => api().LoanLimit()));
            Function(runner, "loan_due", (Func<int>)(() => api().LoanDue()));
            Function(runner, "coins", (Func<int, string>)(copper => Crpg.Game.Inventory.Purse.Format(copper)));
            Command(runner, "pay_copper", (Action<int>)(copper => api().PayCopper(copper)));
            Command(runner, "return_stolen", (Action)(() => api().ReturnStolen()));
            Command(runner, "theft_settled", (Action)(() => api().TheftSettled()));
            Function(runner, "has_feat", (Func<string, bool>)(id => api().HasStoryFeat(id)));
            Function(runner, "copper", (Func<float>)(() => api().Copper));
            Function(runner, "theft_fine", (Func<float>)(() => api().TheftFine));
            Command(runner, "hint", (Action<string>)Story.Stage.SetHint);
            Command(runner, "hint_enemy", (Action<string>)Story.Stage.SetEnemyHint);
            Command(runner, "recover", (Action<int, int>)((days, hour) => api().Recover(days, hour)));
            Command(runner, "journal", (Action<string, string>)((quest, text) => api().JournalNote(quest, text)));
            Command(runner, "camera_to", (Func<string, float, float, System.Collections.IEnumerator>)Story.Stage.CameraTo);
            Command(runner, "camera_to_party", (Func<float, System.Collections.IEnumerator>)Story.Stage.CameraToParty);
            Command(runner, "shake", (Action<float, float>)Story.Stage.Shake);
            Command(runner, "flash", (Action<string, float>)Story.Stage.Flash);
            Command(runner, "fade_out", (Func<float, System.Collections.IEnumerator>)(seconds => Story.Stage.Fade(1f, seconds)));
            Command(runner, "fade_in", (Func<float, System.Collections.IEnumerator>)(seconds => Story.Stage.Fade(0f, seconds)));
            Command(runner, "show", (Action<string>)(id => Story.Stage.Show(id, true)));
            Command(runner, "hide", (Action<string>)(id => Story.Stage.Show(id, false)));
            Command(runner, "burst", (Action<string>)Story.Stage.Burst);
            Command(runner, "move_party", (Action<string>)Story.Stage.MoveParty);
            Command(runner, "travel", (Action<string, string>)Story.Stage.Travel);
            // PT-1: generated story sounds, and the party knocked down and getting up (the opening's blast).
            Command(runner, "sfx", (Action<string>)Story.Stage.Sound);
            Command(runner, "party_fall", (Action)Story.Stage.PartyFall);
            Command(runner, "party_lie", (Action)Story.Stage.PartyLie);
            // PT-2: the blast throws the party toward the deep gallery; Coombs walks into the mine ahead of them.
            Command(runner, "party_thrown", (Action<string>)Story.Stage.PartyThrown);
            Command(runner, "npc_walk", (Action<string, string, bool>)Story.Stage.NpcWalk);
            // QA 0.1.10 H-7: the blast throws Coombs down at the face too.
            Command(runner, "npc_thrown", (Action<string, string>)Story.Stage.NpcThrown);
            Command(runner, "hero_clip", (Func<string, System.Collections.IEnumerator>)Story.Stage.HeroClip);
            Command(runner, "party_get_up", (Func<float, System.Collections.IEnumerator>)Story.Stage.PartyGetUp);
            Function(runner, "has_item", (Func<string, bool>)(id => api().HasItem(id)));
            Function(runner, "can_cast", (Func<string, bool>)(id => api().CanCast(id)));
            Command(runner, "cast_spell", (Action<string>)(id => api().CastForStory(id)));

            Function(runner, "standing", (Func<string, float>)(id => api().Standing(id)));
            Function(runner, "quest_state", (Func<string, string>)(id => api().QuestState(id)));
            Function(runner, "quest_stage", (Func<string, string>)(id => api().QuestStageOf(id)));
            Function(runner, "suspicion_stage", (Func<float>)(() => api().SuspicionStage()));
            Function(runner, "mark_forbidden", (Func<bool>)(() => api().MarkForbidden()));
            Function(runner, "pc_background", (Func<string>)(() => api().PlayerBackground));
            Function(runner, "pc_is", (Func<string, bool>)(id => api().PlayerIs(id)));
            Function(runner, "pc_class", (Func<string>)(() => api().PlayerClass));
            Function(runner, "pc_saint", (Func<string>)(() => api().PlayerSaint));
            Function(runner, "pc_tradition", (Func<string>)(() => api().PlayerTradition));
            Function(runner, "mark_visible", (Func<bool>)(() => api().MarkVisible()));
            Function(runner, "sneaking", (Func<bool>)(() => Crpg.Game.Sneaking.SneakMode.On));
            Function(runner, "night", (Func<bool>)(() => api().Night()));
            Function(runner, "topic_open", (Func<string, bool>)(id => api().TopicOpen(id)));
            Function(runner, "topic_new", (Func<string, bool>)(id => api().TopicNew(id)));
            Function(runner, "talks", (Func<string, bool>)(id => api().Talks(id)));
            Function(runner, "opinion", (Func<string, string>)(id => api().Opinion(id)));
            Function(runner, "rumour", (Func<float, string>)(roll => api().Rumour((int)roll)));

            // FF-5: meals, cooking and beds.
            Function(runner, "meal_on_menu", (Func<string, bool>)((a0) => api().MealOnMenu(a0)));
            Function(runner, "meal_price", (Func<string, float>)((a0) => (float)(api().MealPrice(a0))));
            Function(runner, "meal_price_text", (Func<string, string>)((a0) => api().MealPriceText(a0)));
            Function(runner, "buy_meal", (Func<string, string>)((a0) => api().BuyMeal(a0)));
            Function(runner, "can_cook", (Func<float>)(() => (float)(api().CanCook())));
            Function(runner, "cook", (Func<float>)(() => (float)(api().Cook())));
            Function(runner, "can_rest", (Func<bool>)(() => api().CanRest()));
            Function(runner, "well_drink", (Func<string>)(() => api().WellDrink()));
            Function(runner, "bunk", (Func<bool>)(() => api().Bunk()));

            // FF-4: the valley's activities.
            Function(runner, "act_open", (Func<string, bool>)((a0) => api().ActivityOpen(a0)));
            Function(runner, "act_result", (Func<string>)(() => api().ActivityResult()));
            Function(runner, "act_night", (Func<bool>)(() => api().ActivityNight()));
            Function(runner, "act_barred", (Func<bool>)(() => api().ActivityBarred()));
            Function(runner, "act_bell_hour", (Func<bool>)(() => api().ActivityBellHour()));
            Function(runner, "act_memorial", (Func<float>)(() => (float)(api().ActivityMemorial())));
            Function(runner, "act_given", (Func<float>)(() => (float)(api().ActivityGiven())));
            Function(runner, "act_rare", (Func<bool>)(() => api().ActivityRareHooked()));
            Function(runner, "act_unknown_herbs", (Func<float>)(() => (float)(api().ActivityUnknownHerbs())));
            Function(runner, "act_has_to_sell", (Func<string, bool>)((a0) => api().ActivityHasToSell(a0)));
            Function(runner, "act_job_up", (Func<string, bool>)((a0) => api().ActivityJobUp(a0)));
            Function(runner, "act_board_empty", (Func<bool>)(() => api().ActivityBoardEmpty()));
            Function(runner, "act_gather", (Func<string, float>)((a0) => (float)(api().ActivityGather(a0))));
            Function(runner, "act_track", (Func<string, bool>)((a0) => api().ActivityTrack(a0)));
            Function(runner, "act_strike", (Func<bool>)(() => api().ActivityStrike()));
            Function(runner, "act_cast", (Func<string, string>)((a0) => api().ActivityCast(a0)));
            Function(runner, "act_land", (Func<bool>)(() => api().ActivityLand()));
            Function(runner, "act_learn", (Func<float>)(() => (float)(api().ActivityLearn())));
            Function(runner, "act_sell", (Func<string, float>)((a0) => (float)(api().ActivitySell(a0))));
            Function(runner, "act_pray", (Func<string, string>)((a0) => api().ActivityPray(a0)));
            Function(runner, "act_candle", (Func<string, bool>)((a0) => api().ActivityCandle(a0)));
            Function(runner, "act_tithe", (Func<string, bool>)((a0) => api().ActivityTithe(a0)));
            Function(runner, "act_tithe_copper", (Func<float>)(() => (float)(api().ActivityTitheCopper())));
            Function(runner, "act_give", (Func<bool, bool>)((a0) => api().ActivityGive(a0)));
            Function(runner, "act_job", (Func<string, float>)((a0) => (float)(api().ActivityJob(a0))));
            Function(runner, "act_dice", (Func<float, float>)((a0) => (float)(api().ActivityDice((int)a0))));
            Function(runner, "act_cheat", (Func<float, string, float>)((a0, a1) => (float)(api().ActivityCheat((int)a0, a1))));
            Function(runner, "act_wrestled", (Func<string, bool, float>)((a0, a1) => (float)(api().ActivityWrestled(a0, a1))));
            Function(runner, "act_bed", (Func<bool>)(() => api().ActivityBed()));
            Command(runner, "act_use", (Action<string>)(key => api().ActivityUse(key)));
            Command(runner, "bark_cue", (Action<string>)(id => Crpg.Unity.World.AmbientBarks.Cue(id)));
            Function(runner, "mark_hidden", (Func<bool>)(() => api().MarkHidden()));
            Function(runner, "mark_close_look", (Func<float, bool>)(dc => api().MarkCloseLook((int)dc)));
            Function(runner, "standing_word", (Func<string, string>)(id => api().StandingWord(id)));
            Function(runner, "morality_label", (Func<string>)(() => api().MoralityLabel()));
            Function(runner, "mark_stage", (Func<float>)(() => api().MarkStage()));
            Function(runner, "flag", (Func<string, bool>)(id => api().Flag(id)));
            Function(runner, "flag_int", (Func<string, float>)(id => api().FlagInt(id)));
            Function(runner, "in_party", (Func<string, bool>)(id => api().InParty(id)));
            Function(runner, "recruited", (Func<string, bool>)(id => api().Recruited(id)));
            Function(runner, "approval_word", (Func<string, string>)(id => api().ApprovalWord(id)));
            Function(runner, "approval_at_least", (Func<string, string, bool>)((id, word) => api().ApprovalAtLeast(id, word)));
            Function(runner, "check_result", (Func<string>)(() => api().CheckResult()));
            Function(runner, "check_passed", (Func<bool>)(() => api().CheckPassed()));
        }

        private static void Command(DialogueRunner runner, string name, Delegate handler) => runner.AddCommandHandler(name, handler);

        // T-4: the conversation waits while the player reads (unless no reading panel exists, as in some tests).
        private static System.Collections.IEnumerator Read(Crpg.Game.Dialogue.DialogueApi api, string id)
        {
            api.Read(id);
            while (Crpg.Game.Story.Readables.HasViewer && Crpg.Game.Story.Readables.Showing != null)
            {
                yield return null;
            }
        }

        /// <summary>BB-1: the point-of-no-return card; the conversation waits while the player reads the list.</summary>
        private static System.Collections.IEnumerator BeforeCouncil(Crpg.Game.Dialogue.DialogueApi api)
        {
            api.ShowUnfinishedQuests();
            while (Crpg.Game.Story.Readables.HasViewer && Crpg.Game.Story.Readables.Showing != null)
            {
                yield return null;
            }
        }

        /// <summary>T-6: the end screen; the conversation waits until the player closes it.</summary>
        private static System.Collections.IEnumerator EndScreen(Crpg.Game.Dialogue.DialogueApi api)
        {
            Crpg.Game.Story.StoryEnding.Show(api.Party);
            while (Crpg.Game.Story.StoryEnding.HasViewer && Crpg.Game.Story.StoryEnding.Showing != null)
            {
                yield return null;
            }
        }

        /// <summary>
        /// HH-13: Hesketh's mirror: the generator for the main character's look, for a fee paid only for a change. The
        /// conversation waits until the panel closes. Nothing opens without generated bodies or a panel to show it.
        /// </summary>
        private static System.Collections.IEnumerator Mirror(Crpg.Game.Dialogue.DialogueApi api, int feeCopper)
        {
            if (!Crpg.Unity.Characters.GeneratedBodies.Ready || !Crpg.Game.Characters.Looks.MirrorVisit.HasViewer)
            {
                yield break;
            }

            Crpg.Game.Characters.Looks.MirrorVisit.Open(api.Party, Crpg.Unity.Characters.GeneratedBodies.Book, feeCopper);
            while (Crpg.Game.Characters.Looks.MirrorVisit.HasViewer && Crpg.Game.Characters.Looks.MirrorVisit.Showing != null)
            {
                yield return null;
            }
        }

        private static void Function(DialogueRunner runner, string name, Delegate handler) => runner.AddFunction(name, handler);
    }
}
