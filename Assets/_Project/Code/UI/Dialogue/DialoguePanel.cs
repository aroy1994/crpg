using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Crpg.Data;
using Crpg.Game.Dialogue;
using Crpg.Game.Party;
using Crpg.UI.Common;
using Crpg.Unity.Characters;
using Crpg.Unity.Content;
using Crpg.Unity.Dialogue;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Yarn.Unity;

namespace Crpg.UI.Dialogue
{
    /// <summary>One option as the panel shows it.</summary>
    public sealed class ShownOption
    {
        public DialogueOption Option { get; set; }

        /// <summary>The option's skill check, or null.</summary>
        public DialogueCheck Check { get; set; }

        public CheckStatus Status { get; set; }

        /// <summary>What the button says: "[Diplomacy DC 15] Talk him round." plus a result for used checks.</summary>
        public string Text { get; set; }

        public bool Enabled { get; set; }
    }

    /// <summary>
    /// The bottom-of-screen dialogue panel and Yarn's presenter: speaker name and portrait, the line (click or Space
    /// to go on), numbered options (keys 1-9) with check labels, used checks greyed with their result, [The Mark]
    /// whispers, and a short note of each check roll. Checks are rolled here, by the rules engine through
    /// <see cref="DialogueApi"/>, between the player's pick and Yarn running the option.
    /// </summary>
    public sealed class DialoguePanel : DialoguePresenterBase
    {
        public const string MarkTag = "mark";

        /// <summary>FF-13: "#pc:background.miner" on an option.</summary>
        public const string IdentityTagPrefix = "pc:";
        /// <remarks>Z-4 (R5-24): the name shows without brackets ("[The Mark]" stays the tag on the Mark's options).</remarks>
        public const string MarkSpeaker = "The Mark";

        private VisualElement _panel;
        private VisualElement _portrait;
        private Label _portraitLetter;
        private Label _speaker;
        private Label _text;

        /// <summary>GG-E: the line again with its terms linked, shown in place of <see cref="_text"/> when it has any.</summary>
        private VisualElement _linked;

        private void ShowLinked(string text)
        {
            _linked?.RemoveFromHierarchy();
            _linked = null;
            _text.style.display = DisplayStyle.Flex;
            var linked = string.IsNullOrEmpty(text) ? null : Crpg.UI.Story.EncyclopediaLinks.Label(text, "dialogue-text");
            if (linked == null || linked is Label)
            {
                return;
            }

            linked.EnableInClassList("dialogue-text--mark", IsMarkLine);
            _linked = linked;
            _text.parent.Insert(_text.parent.IndexOf(_text) + 1, linked);
            _text.style.display = DisplayStyle.None;
        }
        private Label _roll;
        private Label _hint;
        private VisualElement _options;
        private DialogueController _controller;
        private List<ShownOption> _shown = new List<ShownOption>();
        private ShownOption _picked;
        private PartyMember _pickedRoller;
        private List<PartyMember> _rollers;
        private PartyMember _heroPointOffer;
        private bool? _heroPointAnswer;
        private bool _clearRollAfterLine;

        public bool IsOpen => _panel != null && _panel.style.display == DisplayStyle.Flex;

        /// <summary>True while a line is on screen waiting for click/Space.</summary>
        public bool IsWaitingOnLine { get; private set; }

        /// <summary>True while options are on screen waiting for a pick.</summary>
        public bool IsWaitingOnOptions => _shown.Count > 0 && _rollers == null && _heroPointOffer == null;

        /// <summary>True while offering a hero point reroll after a failed check (4-9).</summary>
        public bool IsOfferingHeroPoint => _heroPointOffer != null;

        /// <summary>Answers the hero point offer: true rerolls (spending 1), false keeps the result.</summary>
        public void AnswerHeroPoint(bool reroll)
        {
            if (_heroPointOffer != null)
            {
                _heroPointAnswer = reroll;
            }
        }

        /// <summary>True while asking which party member rolls a check.</summary>
        public bool IsChoosingRoller => _rollers != null;

        public string Speaker => _speaker?.text;

        public string Text => _text?.text;

        public string RollNote => _roll?.text;

        public bool IsMarkLine { get; private set; }

        /// <summary>Counts lines shown, so a test can tell a new line from the one it just continued.</summary>
        public int LineCount { get; private set; }

        /// <summary>Counts option sets shown, likewise.</summary>
        public int OptionsCount { get; private set; }

        public IReadOnlyList<ShownOption> Options => _shown;

        public IReadOnlyList<PartyMember> Rollers => _rollers ?? new List<PartyMember>();

        private DialogueApi Api => _controller?.Api;

        /// <summary>Builds the panel inside the party screens' root.</summary>
        public void Attach(VisualElement root)
        {
            _panel = UiFrame.Apply(UiKit.Box("dialogue-panel"), UiFrame.Wood); // QB-8
            _panel.style.display = DisplayStyle.None;
            _portrait = UiKit.Box("dialogue-portrait");
            _portraitLetter = UiKit.Label("", "dialogue-portrait-letter");
            _portrait.Add(_portraitLetter);
            _panel.Add(_portrait);

            var body = UiKit.Box("dialogue-body");
            _speaker = UiKit.Label("", "dialogue-speaker");
            _roll = UiKit.Label("", "dialogue-roll");
            _text = UiKit.Label("", "dialogue-text");
            _options = UiKit.Box("dialogue-options");
            _hint = UiKit.Label("Click or press Space to continue", "dialogue-hint");
            body.Add(_speaker);
            body.Add(_roll);
            body.Add(_text);
            body.Add(_options);
            body.Add(_hint);
            _panel.Add(body);
            _panel.RegisterCallback<ClickEvent>(_ => { if (IsWaitingOnLine) Continue(); });
            // The dream vignette covers the whole screen (behind the panel and the windows). A-2: one smooth radial
            // gradient (a generated texture stretched to the screen) instead of the old stepped rings. PT-1: it is now
            // the Mark's cold (DreamFrost): the veil, frost creeping in from the edges, fading in and out with MarkChill.
            _vignette = UiKit.Box("dream-vignette");
            _vignette.pickingMode = PickingMode.Ignore;
            _vignette.style.display = DisplayStyle.None;
            _frost = new DreamFrost(_vignette);

            (root.parent ?? root).Insert(0, _vignette);
            root.Add(_panel);

            // P-4 fix 25: the speaker's name floats over the speaker while they talk.
            _worldName = UiKit.Label("", "dialogue-world-name");
            _worldName.pickingMode = PickingMode.Ignore;
            _worldName.style.display = DisplayStyle.None;
            root.Add(_worldName);
        }

        private Label _worldName;
        private Transform _speakerFigure;

        /// <summary>
        /// P-4 fix 25: the figure in the scene that's speaking: a Talk interactable named like the speaker ("Foreman
        /// Coombs" finds "Foreman Jory Coombs"). Null for the narrator, the party and anyone not in the scene.
        /// </summary>
        private static Transform FigureOf(string speaker)
        {
            if (string.IsNullOrEmpty(speaker) || speaker == MarkSpeaker)
            {
                return null;
            }

            var words = speaker.Split(' ');
            Interactable best = null;
            foreach (var candidate in FindObjectsByType<Interactable>(FindObjectsSortMode.None))
            {
                var name = candidate.DisplayName ?? string.Empty;
                if (candidate.Kind != InteractableKind.Talk || name.Length == 0)
                {
                    continue;
                }

                if (string.Equals(name, speaker, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate.transform;
                }

                var parts = name.Split(' ');
                if (best == null && words.Length > 1 && parts.Length > 1
                    && string.Equals(parts[0], words[0], StringComparison.OrdinalIgnoreCase)
                    && string.Equals(parts[parts.Length - 1], words[words.Length - 1], StringComparison.OrdinalIgnoreCase))
                {
                    best = candidate;
                }
            }

            return best != null ? best.transform : null;
        }

        private void LateUpdate()
        {
            _frost?.Update(Crpg.Unity.Story.MarkChill.Amount, Crpg.Unity.Story.MarkChill.Shimmer, _dreamOn);
            if (_worldName == null)
            {
                return;
            }

            var camera = Camera.main;
            var show = IsOpen && IsWaitingOnLine && _speakerFigure != null && camera != null && _worldName.panel != null;
            if (show)
            {
                var screen = camera.WorldToScreenPoint(_speakerFigure.position + (Vector3.up * 2.4f));
                show = screen.z > 0f;
                if (show)
                {
                    var at = RuntimePanelUtils.ScreenToPanel(_worldName.panel, new Vector2(screen.x, Screen.height - screen.y));
                    _worldName.style.left = at.x;
                    _worldName.style.top = at.y;
                }
            }

            _worldName.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private VisualElement _vignette;
        private DreamFrost _frost;
        private bool _dreamOn;

        /// <summary>True while the dream presentation shows (tests and screenshots look at it).</summary>
        public bool ShowingDream => _vignette != null && _dreamOn;

        /// <summary>PT-1: a dream holds the Mark's cold for as long as it lasts (the overlay follows it in LateUpdate).</summary>
        private void SetDream(bool dream)
        {
            if (dream != _dreamOn)
            {
                Crpg.Unity.Story.MarkChill.Hold(dream);
            }

            _dreamOn = dream;
        }

        private void Start()
        {
            _controller = FindAnyObjectByType<DialogueController>();
            if (_controller != null)
            {
                _controller.Runner.AddPresenter(this);
            }
        }

        private void OnDestroy()
        {
            if (_controller != null && _controller.Runner != null)
            {
                _controller.Runner.RemovePresenter(this);
            }
        }

        // ---- Player input (tests call these too) ----

        public void Continue()
        {
            if (IsWaitingOnLine)
            {
                _controller.Runner.RequestNextContent();
            }
        }

        /// <summary>Picks the option with this number on screen (1-based, as the keys).</summary>
        public void Choose(int number)
        {
            if (_heroPointOffer != null)
            {
                AnswerHeroPoint(number == 1);
                return;
            }

            var index = number - 1;
            if (_rollers == null && index >= 0 && index < _shown.Count && _shown[index].Enabled)
            {
                _picked = _shown[index];
            }
        }

        /// <summary>
        /// Z-4 (R5-24): the number of the only choice on screen that can be picked, or null when there are none or
        /// several (or the panel is asking who rolls, or about a hero point: those are real decisions).
        /// </summary>
        public int? LoneChoice()
        {
            if (!IsWaitingOnOptions || _shown.Count != 1 || !_shown[0].Enabled)
            {
                return null;
            }

            return 1;
        }

        public void ChooseRoller(PartyMember member)
        {
            if (_rollers != null && _rollers.Contains(member))
            {
                _pickedRoller = member;
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !IsOpen)
            {
                return;
            }

            var advance = keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame;
            if (IsWaitingOnLine && advance)
            {
                Continue();
                return;
            }

            // Z-4 (R5-24): with one choice on screen (a lone "Go on."), Space or Enter takes it, like a line.
            if (advance && LoneChoice() is int only)
            {
                Choose(only);
                return;
            }

            for (var n = 1; n <= 9; n++)
            {
                if (keyboard[Key.Digit1 + (n - 1)].wasPressedThisFrame || keyboard[Key.Numpad1 + (n - 1)].wasPressedThisFrame)
                {
                    if (_rollers != null)
                    {
                        if (n <= _rollers.Count)
                        {
                            ChooseRoller(_rollers[n - 1]);
                        }
                    }
                    else
                    {
                        Choose(n);
                    }
                }
            }
        }

        // ---- Yarn presenter ----

        public override YarnTask OnDialogueStartedAsync(CancellationToken token)
        {
            SetRoll(string.Empty);
            _text.text = string.Empty;
            ShowLinked(null);
            _options.Clear();
            _panel.style.display = DisplayStyle.Flex;
            // P-4 fix 25: open but unseen until the first line or choice, so there's no empty panel flash.
            _panel.style.visibility = Visibility.Hidden;
            var dream = _controller != null && _controller.IsDream;
            _panel.EnableInClassList("dialogue-panel--dream", dream);
            SetDream(dream);
            return YarnTask.CompletedTask;
        }

        public override YarnTask OnDialogueCompleteAsync(CancellationToken token)
        {
            _panel.style.display = DisplayStyle.None;
            _panel.RemoveFromClassList("dialogue-panel--dream");
            SetDream(false);
            _shown = new List<ShownOption>();
            _rollers = null;
            IsWaitingOnLine = false;
            return YarnTask.CompletedTask;
        }

        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            IsMarkLine = line.Metadata != null && line.Metadata.Contains(MarkTag);
            if (IsMarkLine)
            {
                Crpg.Game.Story.HintEvents.Raise(Crpg.Data.HintData.MarkWhisper);
                // PT-1: the Mark speaking brings a touch of its cold with it (a dream already holds it all the way).
                Crpg.Unity.Story.MarkChill.Touch(4f, 0.55f);
            }

            var speaker = IsMarkLine ? MarkSpeaker : line.CharacterName ?? string.Empty;
            ShowSpeaker(speaker);
            _speakerFigure = FigureOf(speaker);
            // FF-8: the camera leans toward whoever speaks (or stays on the party when it's the narrator).
            Crpg.Unity.Movement.IsometricCameraRig.ConversationFocus = _speakerFigure;
            _worldName.text = speaker;
            _panel.style.visibility = Visibility.Visible;
            // P-4 fix 25: a choice button left focused would take Space for itself; Space belongs to "continue".
            _panel.focusController?.focusedElement?.Blur();
            _text.text = line.TextWithoutCharacterName.Text;
            _text.EnableInClassList("dialogue-text--mark", IsMarkLine);
            ShowLinked(_text.text);
            _options.Clear();
            _hint.style.display = DisplayStyle.Flex;

            // BB-3, the voice test: a line that has a voice plays it, if the player turned "Voiced lines" on. Never the
            // Mark's whisper (its speaker is hidden), and never anything but the few lines that have a cue.
            if (!IsMarkLine)
            {
                Crpg.Unity.Audio.VoicedLines.OnLine(line.TextID, line.CharacterName, line.TextWithoutCharacterName.Text);
            }

            LineCount++;
            IsWaitingOnLine = true;
            await YarnTask.WaitUntilCanceled(token.NextContentToken).SuppressCancellationThrow();
            IsWaitingOnLine = false;
            Crpg.Unity.Audio.VoicedLines.OnLineEnded();

            // A roll's note stays up for the line that answers it, then goes.
            if (_clearRollAfterLine)
            {
                SetRoll(string.Empty);
                _clearRollAfterLine = false;
            }
        }

        public override async YarnTask<DialogueOption> RunOptionsAsync(DialogueOption[] dialogueOptions, LineCancellationToken token)
        {
            _hint.style.display = DisplayStyle.None;
            _panel.style.visibility = Visibility.Visible;
            _speakerFigure = null;
            _shown = dialogueOptions.Where(o => o.IsAvailable).Select(Describe).Where(o => o != null).ToList();
            var offered = _shown.Where(o => o.Enabled).Select(RawText).ToList();
            _picked = null;
            OptionsCount++;
            ShowOptions();

            await YarnTask.WaitUntil(() => _picked != null, token.NextContentToken).SuppressCancellationThrow();
            var picked = _picked;
            if (picked == null)
            {
                _shown = new List<ShownOption>();
                return null;
            }

            if (picked.Check != null)
            {
                var roller = await PickRoller(picked.Check, token);
                var attempt = Api.Roll(picked.Check, roller);
                ShowAttempt(picked.Check, attempt);
                var offer = Api.HeroPointRerollFor(attempt);
                if (offer != null && await OfferHeroPoint(offer, token))
                {
                    attempt = Api.RerollWithHeroPoint(picked.Check);
                    ShowAttempt(picked.Check, attempt);
                }

                // 4c-2: the Mark's Second Chance, after a failed main-quest check (three offers in the release).
                var marked = Api.SecondChanceFor(picked.Check, attempt);
                if (marked != null)
                {
                    Api.MarkBoonOffered();
                    var taken = await OfferSecondChance(marked, token);
                    Crpg.Game.Story.MarkOffers.Record(Api.Party.Flags, taken);
                    if (taken)
                    {
                        attempt = Api.RerollWithSecondChance(picked.Check);
                        ShowAttempt(picked.Check, attempt);
                    }
                }

                _clearRollAfterLine = true;
            }

            CountMarkOffer(offered, picked);
            _shown = new List<ShownOption>();
            _options.Clear();
            return picked.Option;
        }

        private static string RawText(ShownOption option) => option.Option.Line.TextWithoutCharacterName.Text;

        /// <summary>
        /// BB-8: one of the Mark's offers taken, or turned down by picking something else. A choice the conversation
        /// comes back to (a list of questions) counts its refusal once, not every time another question is asked.
        /// </summary>
        private void CountMarkOffer(List<string> offered, ShownOption picked)
        {
            var answer = Crpg.Game.Story.MarkOffers.Answer(offered, RawText(picked));
            if (answer == null)
            {
                return;
            }

            var offerLines = string.Join("|", _shown.Where(o => o.Enabled && Crpg.Game.Story.MarkOffers.IsOffer(RawText(o))).Select(o => o.Option.TextID));
            if (answer == false && !_markOffersRefused.Add(offerLines))
            {
                return;
            }

            Crpg.Game.Story.MarkOffers.Record(Api.Party.Flags, answer.Value);
        }

        private readonly HashSet<string> _markOffersRefused = new HashSet<string>();

        // ---- Building the view ----

        /// <summary>The option as shown, or null to hide it (a check nobody here can roll, e.g. a companion who's away).</summary>
        private ShownOption Describe(DialogueOption option)
        {
            var text = option.Line.TextWithoutCharacterName.Text;
            // FF-13: an option only this character gets says why ("[Dwarf]", "[Miner]").
            var who = option.Line.Metadata?.FirstOrDefault(m => m.StartsWith(IdentityTagPrefix, StringComparison.Ordinal));
            if (who != null)
            {
                text = Api.IdentityTag(who.Substring(IdentityTagPrefix.Length)) + " " + text;
            }

            DialogueCheck check;
            try
            {
                check = Api.Prepare(DialogueCheck.FromTags(option.Line.Metadata, option.TextID));
            }
            catch (FormatException e)
            {
                Debug.LogError($"Dialogue option \"{text}\": {e.Message}");
                check = null;
            }

            if (check == null)
            {
                return new ShownOption { Option = option, Text = text, Enabled = true };
            }

            var status = Api.StatusOf(check);
            var attempt = Api.AttemptOf(check);
            if (status == CheckStatus.Used && attempt == null)
            {
                return null;
            }

            var shown = new ShownOption { Option = option, Check = check, Status = status, Enabled = status != CheckStatus.Used };
            shown.Text = $"{check.Label} {text}";
            if (status == CheckStatus.Used)
            {
                shown.Text += attempt.Succeeded ? "  (succeeded)" : $"  (failed: {attempt.Total} vs DC {attempt.Dc})";
            }
            else if (status == CheckStatus.Reopened)
            {
                shown.Text += "  (you've improved: try again)";
            }

            return shown;
        }

        private void ShowOptions()
        {
            _options.Clear();
            for (var i = 0; i < _shown.Count; i++)
            {
                var number = i + 1;
                var shown = _shown[i];
                var button = UiKit.Button($"{number}. {shown.Text}", () => Choose(number), "dialogue-option");
                button.SetEnabled(shown.Enabled);
                button.EnableInClassList("dialogue-option--check", shown.Check != null);
                button.EnableInClassList("dialogue-option--used", shown.Status == CheckStatus.Used && shown.Check != null);
                _options.Add(button);
            }
        }

        private void ShowAttempt(DialogueCheck check, CheckAttempt attempt)
        {
            var who = Api.Party.Members.First(m => m.Build.Id == attempt.RolledBy);
            SetRoll($"{who.Name}: {DialogueApi.Describe(check, attempt)}{(attempt.HeroPointReroll ? " (hero point reroll)" : string.Empty)}");
            _roll.EnableInClassList("dialogue-roll--success", attempt.Succeeded);
            _roll.EnableInClassList("dialogue-roll--failure", !attempt.Succeeded);
        }

        /// <summary>After a failed check: "Reroll (1 Hero Point)" or "Keep". True to reroll.</summary>
        private async YarnTask<bool> OfferHeroPoint(PartyMember member, LineCancellationToken token)
        {
            _heroPointOffer = member;
            _heroPointAnswer = null;
            _options.Clear();
            var n = member.HeroPoints.Current;
            _options.Add(UiKit.Label($"{member.Name} has {n} hero point{(n == 1 ? string.Empty : "s")} ({new string('◆', n)}). Spend 1 to reroll? The second roll stands.", "dialogue-who"));
            _options.Add(UiKit.Button("1. Reroll (1 Hero Point)", () => AnswerHeroPoint(true), "dialogue-option"));
            _options.Add(UiKit.Button("2. Keep the result", () => AnswerHeroPoint(false), "dialogue-option"));
            await YarnTask.WaitUntil(() => _heroPointAnswer != null, token.NextContentToken).SuppressCancellationThrow();
            var reroll = _heroPointAnswer == true;
            _heroPointOffer = null;
            _heroPointAnswer = null;
            return reroll;
        }

        private async YarnTask<bool> OfferSecondChance(PartyMember member, LineCancellationToken token)
        {
            _heroPointOffer = member;
            _heroPointAnswer = null;
            _options.Clear();
            var anathema = Api.MarkForbidden() ? " [Anathema] Your saint forbids the Mark's bargains." : string.Empty;
            _options.Add(UiKit.Label($"The cold in your hand stirs. Try again, and let it steady you? The Mark grows. The second roll stands.{anathema}", "dialogue-who"));
            _options.Add(UiKit.Button("1. [The Mark] Second Chance", () => AnswerHeroPoint(true), "dialogue-option"));
            _options.Add(UiKit.Button("2. Keep the result", () => AnswerHeroPoint(false), "dialogue-option"));
            await YarnTask.WaitUntil(() => _heroPointAnswer != null, token.NextContentToken).SuppressCancellationThrow();
            var reroll = _heroPointAnswer == true;
            _heroPointOffer = null;
            _heroPointAnswer = null;
            return reroll;
        }

        private async YarnTask<PartyMember> PickRoller(DialogueCheck check, LineCancellationToken token)
        {
            var candidates = Api.Rollers(check).ToList();
            if (check.Roller != CheckRoller.Choose || candidates.Count < 2)
            {
                return candidates.OrderByDescending(m => Api.ModifierOf(m, check.Skill)).First();
            }

            _rollers = candidates;
            _pickedRoller = null;
            _options.Clear();
            _options.Add(UiKit.Label($"Who tries? {check.Label}", "dialogue-who"));
            for (var i = 0; i < candidates.Count; i++)
            {
                var member = candidates[i];
                _options.Add(UiKit.Button($"{i + 1}. {member.Name} ({UiKit.Signed(Api.ModifierOf(member, check.Skill))})", () => ChooseRoller(member), "dialogue-option"));
            }

            await YarnTask.WaitUntil(() => _pickedRoller != null, token.NextContentToken).SuppressCancellationThrow();
            _rollers = null;
            return _pickedRoller ?? candidates[0];
        }

        private void SetRoll(string text)
        {
            _roll.text = text;
            _roll.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void ShowSpeaker(string speaker)
        {
            _speaker.text = speaker;
            _speaker.style.display = string.IsNullOrEmpty(speaker) ? DisplayStyle.None : DisplayStyle.Flex;
            _speaker.EnableInClassList("dialogue-speaker--mark", speaker == MarkSpeaker);
            _portrait.EnableInClassList("dialogue-portrait--mark", speaker == MarkSpeaker);
            // M5: dreams show no portraits, only the words.
            var dream = _controller != null && _controller.IsDream;
            _panel.EnableInClassList("dialogue-panel--dream", dream);
            if (_vignette != null)
            {
                SetDream(dream);
            }

            _portrait.style.display = string.IsNullOrEmpty(speaker) || dream ? DisplayStyle.None : DisplayStyle.Flex;
            var member = speaker == MarkSpeaker ? null : PartyMemberNamed(speaker);
            if (speaker == MarkSpeaker)
            {
                // Z-4 (R5-24): the Mark has a portrait of its own: the opened ring, never a face.
                _portrait.style.backgroundImage = new StyleBackground(MarkPortrait.Texture);
                _portraitLetter.text = string.Empty;
            }
            else if (member != null)
            {
                _portrait.style.backgroundImage = new StyleBackground(PortraitLibrary.For(member.Build));
                _portraitLetter.text = string.Empty;
            }
            else if (speaker != MarkSpeaker && PortraitLibrary.ForSpeaker(speaker, Api?.Party.Registry) is Texture2D cast)
            {
                // V-2: the people the party meets have painted portraits too.
                _portrait.style.backgroundImage = new StyleBackground(cast);
                _portraitLetter.text = string.Empty;
            }
            else
            {
                _portrait.style.backgroundImage = StyleKeyword.None;
                _portraitLetter.text = speaker == MarkSpeaker || string.IsNullOrEmpty(speaker) ? string.Empty : speaker.Substring(0, 1).ToUpperInvariant();
            }
        }

        /// <summary>The party member a line's speaker name means: a companion's short name ("Tobs") or a member's name.</summary>
        private PartyMember PartyMemberNamed(string speaker)
        {
            if (Api == null || string.IsNullOrEmpty(speaker))
            {
                return null;
            }

            foreach (var member in Api.Party.Members)
            {
                if (string.Equals(member.Name, speaker, StringComparison.OrdinalIgnoreCase))
                {
                    return member;
                }

                var companionId = member.Build.CompanionId;
                if (!string.IsNullOrEmpty(companionId) && ContentSource.Registry.TryGet<CompanionData>(companionId, out var companion)
                    && string.Equals(companion.ShortName, speaker, StringComparison.OrdinalIgnoreCase))
                {
                    return member;
                }
            }

            return null;
        }
    }
}
