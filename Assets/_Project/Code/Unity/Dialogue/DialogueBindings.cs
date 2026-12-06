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
            Command(runner, "mark", (Action<string>)(amount => api().Mark(amount)));
            Command(runner, "set_flag", (Action<string, string>)((id, value) => api().SetFlag(id, value)));
            Command(runner, "inc_flag", (Action<string>)(id => api().IncrementFlag(id)));
            Command(runner, "autosave", (Action)(() => api().RequestAutosave()));
            Command(runner, "hero_point", (Action)(() => api().AwardHeroPoints(Crpg.Game.Party.HeroPoints.SettingsFrom(api().Party.Registry).Milestone)));

            Function(runner, "standing", (Func<string, float>)(id => api().Standing(id)));
            Function(runner, "standing_word", (Func<string, string>)(id => api().StandingWord(id)));
            Function(runner, "morality_label", (Func<string>)(() => api().MoralityLabel()));
            Function(runner, "mark_stage", (Func<float>)(() => api().MarkStage()));
            Function(runner, "flag", (Func<string, bool>)(id => api().Flag(id)));
            Function(runner, "flag_int", (Func<string, float>)(id => api().FlagInt(id)));
            Function(runner, "in_party", (Func<string, bool>)(id => api().InParty(id)));
            Function(runner, "approval_word", (Func<string, string>)(id => api().ApprovalWord(id)));
            Function(runner, "approval_at_least", (Func<string, string, bool>)((id, word) => api().ApprovalAtLeast(id, word)));
            Function(runner, "check_result", (Func<string>)(() => api().CheckResult()));
            Function(runner, "check_passed", (Func<bool>)(() => api().CheckPassed()));
        }

        private static void Command(DialogueRunner runner, string name, Delegate handler) => runner.AddCommandHandler(name, handler);

        private static void Function(DialogueRunner runner, string name, Delegate handler) => runner.AddFunction(name, handler);
    }
}
