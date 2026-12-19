using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Spells;
using Crpg.Rules.Conditions;
using Crpg.UI.Common;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Combat
{
    /// <summary>
    /// B-9: the combat HUD in UI Toolkit (replaces the M2 IMGUI one): turn order with HP, conditions and hero points;
    /// the action bar with action pips, reaction and MAP; action buttons with tooltips and number-key shortcuts; the
    /// More row and the Spells panel; the hero point prompt; the combat log with expandable breakdowns; floating text;
    /// the target preview text; and the Victory/Defeat banner. Each section is rebuilt only when what it shows changes.
    /// </summary>
    public sealed class CombatHudView
    {
        /// <summary>Actions that fit on the bar; the rest go on the More row.</summary>
        public const int BarSlots = 8;

        private readonly CombatController _controller;
        private readonly Func<string> _sceneHint;
        private readonly float _floatingSeconds;
        private readonly VisualElement _container;
        private readonly HoverTip _tip;

        private readonly VisualElement _turnOrder;
        private readonly Label _warning;
        private readonly Label _startBanner;
        private readonly VisualElement _bar;
        private readonly VisualElement _more;
        private readonly VisualElement _spells;
        private readonly VisualElement _prompt;
        private readonly VisualElement _logPanel;
        private readonly ScrollView _logScroll;
        private readonly Button _logToggle;
        private readonly VisualElement _banner;
        private readonly Label _hint;
        private readonly Label _hover;
        private readonly VisualElement _floatLayer;

        private readonly Dictionary<Combatant, (string key, IReadOnlyList<ICombatAction> actions)> _actions = new Dictionary<Combatant, (string, IReadOnlyList<ICombatAction>)>();
        private readonly HashSet<CombatLogEntry> _expanded = new HashSet<CombatLogEntry>();
        private readonly HashSet<string> _spellshapes = new HashSet<string>();
        private readonly List<(Label label, FloatingText text, Vector3 at, float start)> _floating = new List<(Label, FloatingText, Vector3, float)>();

        private string _turnKey;
        private string _barKey;
        private string _spellKey;
        private string _promptKey;
        private string _bannerKey;
        private string _hintKey;
        private Encounter _logEncounter;
        private int _logCount = -1;
        private bool _logDirty;
        private CombatLogEntry _autoExpanded;
        private bool _bannerDismissed;
        private bool _logOpen = true;

        /// <summary>Z-2 (R5-10): how long the "Combat!" banner stays up when a fight starts, in real seconds.</summary>
        public const float StartBannerSeconds = 1.5f;

        private float _startBannerUntil = float.NegativeInfinity;

        /// <summary>Z-2 (R5-15): the Victory or Defeat box is on screen: clicks on it never reach the world.</summary>
        private bool _resultBoxOpen;

        /// <summary>Z-2 (R5-15): the box was just closed by a press; the world still ignores the mouse until that press is let go.</summary>
        private bool _holdWorldUntilRelease;

        private int _resultBoxClosedFrame = -1;
        private bool _hidden;

        /// <summary>Whose actions the bar last showed (the spell list closes when the turn passes on).</summary>
        private Combatant _barActor;

        /// <summary>The actions on the bar and More row, in key-slot order (slot 1 first).</summary>
        private List<ICombatAction> _slotActions = new List<ICombatAction>();

        /// <summary>The spell rows, in key-slot order while the Spells panel is open.</summary>
        private List<CastSpellAction> _slotSpells = new List<CastSpellAction>();

        /// <summary>Where the spell list was scrolled to, kept across rebuilds.</summary>
        private float _spellScroll;

        public CombatHudView(VisualElement root, CombatController controller, Func<string> sceneHint, float floatingSeconds)
        {
            _controller = controller;
            _sceneHint = sceneHint;
            _floatingSeconds = floatingSeconds;

            // Behind the windows and menus, which already keep clear of the HUD's bands (O-1).
            _container = Layer("combat-hud");
            root.Insert(0, _container);

            _floatLayer = Layer("combat-floats");
            _container.Add(_floatLayer);
            _turnOrder = UiFrame.Apply(Box("combat-turn-order"), UiFrame.Dark); // QB-8: every HUD strip in the dark frame
            _container.Add(Centered("combat-top", _turnOrder));
            _warning = UiKit.Label(string.Empty, "combat-warning");
            _warning.pickingMode = PickingMode.Ignore;
            _container.Add(Centered("combat-warning-row", _warning));
            _startBanner = UiKit.Label("Combat!", "combat-banner-title", "combat-start-banner");
            _startBanner.pickingMode = PickingMode.Ignore;
            _container.Add(Centered("combat-start-row", _startBanner));
            Show(_startBanner.parent, false);

            _logPanel = UiFrame.Apply(Box("combat-log"), UiFrame.Dark);
            _logToggle = UiKit.Button("Combat log ▾", ToggleLog, "combat-log-toggle");
            var logHeader = UiKit.Row(_logToggle, UiKit.Label("Click an entry for the full roll.", "combat-small"));
            _logPanel.Add(logHeader);
            _logScroll = new ScrollView(ScrollViewMode.Vertical);
            _logScroll.AddToClassList("combat-log-scroll");
            _logPanel.Add(_logScroll);
            _container.Add(_logPanel);

            var bottom = Layer("combat-bottom");
            bottom.pickingMode = PickingMode.Ignore;
            _spells = UiFrame.Apply(Box("combat-spells"), UiFrame.Dark);
            _more = UiFrame.Apply(Box("combat-more"), UiFrame.Dark);
            _prompt = Box("combat-prompt");
            _bar = UiFrame.Apply(Box("combat-bar"), UiFrame.Dark);
            bottom.Add(_spells);
            bottom.Add(_more);
            bottom.Add(_prompt);
            bottom.Add(_bar);
            _container.Add(bottom);

            _banner = UiFrame.Apply(Box("combat-banner"), UiFrame.Wood);
            _container.Add(Centered("combat-banner-row", _banner));
            _hint = UiKit.Label(string.Empty, "combat-hint");
            _hint.pickingMode = PickingMode.Ignore;
            _container.Add(_hint);
            _hover = UiKit.Label(string.Empty, "combat-hover");
            _hover.pickingMode = PickingMode.Ignore;
            _container.Add(_hover);
            _tip = new HoverTip(_container);

            controller.FloatingTextShown += OnFloatingText;
            controller.CombatStarted += OnCombatStarted;
            controller.ActionPerformed += OnActionPerformed;
            controller.HudMenuOpen = () => SpellListOpen || MoreOpen;
            Crpg.Unity.Interface.UiPointer.Register(BlocksWorldClicks);
        }

        public bool SpellListOpen { get; set; }

        public bool MoreOpen { get; set; }

        public VisualElement Container => _container;

        /// <summary>The action buttons now on the bar and More row, for tests.</summary>
        public IReadOnlyList<ICombatAction> SlotActions => _slotActions;

        public void Detach()
        {
            _controller.FloatingTextShown -= OnFloatingText;
            _controller.CombatStarted -= OnCombatStarted;
            _controller.ActionPerformed -= OnActionPerformed;
            _controller.HudMenuOpen = null;
            Crpg.Unity.Interface.UiPointer.Unregister(BlocksWorldClicks);
            _container.RemoveFromHierarchy();
        }

        /// <summary>
        /// Z-2 (R5-15): a click on the Victory or Defeat box never reaches the world behind it, and the press that closes
        /// the box isn't also a walking order (the world waits for that press to be let go). The box's own rectangle is
        /// checked here as well as by the panel's picking, so it holds however the press arrives. The rest of the screen
        /// stays live: the box doesn't have to be closed to walk on.
        /// </summary>
        private bool BlocksWorldClicks(Vector2 screen)
        {
            if (_hidden)
            {
                return false;
            }

            if (_holdWorldUntilRelease)
            {
                return true;
            }

            if (!_resultBoxOpen || _container.panel == null)
            {
                return false;
            }

            var at = RuntimePanelUtils.ScreenToPanel(_container.panel, new Vector2(screen.x, Screen.height - screen.y));
            return _banner.worldBound.Contains(at);
        }

        /// <summary>Z-2 (R5-15): the spell list closes once a spell is cast; it doesn't come back after every cast.</summary>
        private void OnActionPerformed(ICombatAction action)
        {
            if (action is CastSpellAction && SpellListOpen)
            {
                SpellListOpen = false;
                _spellKey = null;
                _barKey = null;
            }
        }

        private void OnCombatStarted()
        {
            _startBannerUntil = Time.unscaledTime + StartBannerSeconds;
            _barActor = null;
            _bannerDismissed = false;
            SpellListOpen = false;
            MoreOpen = false;
            _actions.Clear();
            _expanded.Clear();
            _autoExpanded = null;
            _logCount = -1;
        }

        private void OnFloatingText(FloatingText text, Vector3 at)
        {
            var label = new Label(text.Text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("combat-float");
            label.AddToClassList(FloatClass(text.Kind));
            _floatLayer.Add(label);
            _floating.Add((label, text, at, Time.time));
        }

        // ---- Each frame ----

        public void Tick()
        {
            var hidden = Crpg.Unity.Interface.UiPointer.IsMenuOpen() || Crpg.Unity.Interface.HudLayout.HudHidden;
            _hidden = hidden;
            _container.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
            ReleaseWorldHold();
            if (hidden)
            {
                _tip.Hide();
                return;
            }

            UpdateFloatingText();
            var encounter = _controller.Encounter;
            var active = encounter != null && encounter.IsActive;
            Show(_startBanner.parent, active && Time.unscaledTime < _startBannerUntil);
            Show(_turnOrder.parent, active);
            Show(_bar, active);
            // P-1: an encounter stays on the controller after it ends, so "is there a fight" means an active one: scene
            // hints (the ladder after Dace) come back, and the log closes, once a fight is over.
            Show(_logPanel, active);
            UpdateHint(active ? encounter : null);
            if (encounter == null)
            {
                _resultBoxOpen = false;
                Show(_warning, false);
                Show(_more, false);
                Show(_spells, false);
                Show(_prompt, false);
                Show(_banner.parent, false);
                _hover.style.display = DisplayStyle.None;
                return;
            }

            if (active)
            {
                UpdateTurnOrder(encounter);
                UpdateWarning(encounter);
                UpdateBar(encounter);
                UpdateSpells(encounter);
                UpdatePrompt();
                UpdateHover();
                HandleKeys(encounter);
            }
            else
            {
                Show(_warning, false);
                Show(_more, false);
                Show(_spells, false);
                Show(_prompt, false);
                _hover.style.display = DisplayStyle.None;
            }

            UpdateLog(encounter);
            UpdateBanner(encounter);
        }

        // ---- Turn order ----

        private void UpdateTurnOrder(Encounter encounter)
        {
            var order = encounter.OrderForDisplay.ToList();
            var key = string.Join("|", order.Select(c => $"{c.Name}:{c.Creature.HitPoints}/{c.Creature.MaxHitPoints}:{c.CanFight}:{c.IsDying}:{c == encounter.Active}:{c.HeroPoints?.Current}:{c.Initiative}:{ConditionsText(c)}:{c.KnownFacts.Count}:{c.IsDelaying}:{encounter.ReturningAfterThisTurn.Contains(c)}:{c.AdjustmentTag}"));
            if (key == _turnKey)
            {
                return;
            }

            _turnKey = key;
            _tip.Hide();
            _turnOrder.Clear();
            foreach (var c in order)
            {
                var view = _controller.ViewOf(c);
                var color = view != null ? view.Color : Color.grey;
                var tile = Box("combat-tile");
                tile.style.backgroundColor = c.CanFight ? color * 0.85f : color * 0.4f;
                tile.EnableInClassList("combat-tile--active", c == encounter.Active);
                tile.EnableInClassList("combat-tile--delaying", c.IsDelaying);
                // V-2: party members' tiles carry their portrait.
                var member = view != null ? _controller.MemberOf(view) : null;
                if (member != null)
                {
                    var face = new Image { image = Crpg.Unity.Characters.PortraitLibrary.For(member.Build), scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore };
                    face.AddToClassList("combat-tile-portrait");
                    tile.Add(face);
                }

                var pips = HeroPointPips(c);
                tile.Add(UiKit.Label($"<b>{c.TileName}</b>{pips}", "combat-tile-name"));
                if (!string.IsNullOrEmpty(c.AdjustmentTag))
                {
                    // Z-2 (R5-12): weak or elite is a small tag under the name, never part of it.
                    var tag = UiKit.Label(c.AdjustmentTag, "combat-tile-tag");
                    tag.pickingMode = PickingMode.Ignore;
                    tile.Add(tag);
                }

                var status = c.IsDying ? $"DYING {c.Creature.Conditions.ValueOf(ConditionCatalog.Dying)}" : !c.CanFight ? (c.InTheFight ? "can't act" : "down") : $"{c.Creature.HitPoints}/{c.Creature.MaxHitPoints} HP";
                tile.Add(UiKit.Label($"{status}  ({c.Initiative})", "combat-tile-status"));
                if (c.IsDelaying)
                {
                    // A-3: a delaying party member's tile is the button to bring them back.
                    var returning = encounter.ReturningAfterThisTurn.Contains(c);
                    tile.Add(UiKit.Label(returning ? "acts after this turn" : c.IsPlayerControlled ? "delaying: click to act next" : "delaying", "combat-tile-conditions"));
                    var delayer = c;
                    tile.RegisterCallback<ClickEvent>(_ => _controller.ToggleReturnFromDelay(delayer));
                }
                var conditions = ConditionsText(c);
                if (conditions.Length > 0)
                {
                    // V-3: an icon for each condition, then the words.
                    var icons = Box("combat-tile-icons");
                    foreach (var condition in c.Creature.Conditions.Active.Where(i => i.Id != ConditionCatalog.Dying))
                    {
                        icons.Add(UiIcons.Icon("condition-icon", UiIcons.ForCondition(condition.Id)));
                    }

                    tile.Add(icons);
                    tile.Add(UiKit.Label(conditions, "combat-tile-conditions"));
                }

                var hp = Box("combat-tile-hp");
                hp.style.width = Length.Percent(c.Creature.MaxHitPoints <= 0 ? 0f : 100f * Mathf.Clamp01((float)c.Creature.HitPoints / c.Creature.MaxHitPoints));
                tile.Add(hp);
                var combatant = c;
                _tip.Attach(tile, () => TileTip(combatant), () => combatant.StatBlock?.Id);
                _turnOrder.Add(tile);
            }
        }

        private static string ConditionsText(Combatant c) =>
            string.Join(", ", c.Creature.Conditions.Active.Where(i => i.Id != ConditionCatalog.Dying).Select(i => i.DisplayName));

        private static string SaveName(string saveId) => string.IsNullOrEmpty(saveId) ? string.Empty : Crpg.Rules.Statistics.StandardStatistics.Get(saveId).DisplayName;

        /// <summary>"at the end of this round", "in 3 rounds", "in 10 minutes", "in 1 day".</summary>
        internal static string Until(long seconds)
        {
            var round = Crpg.Rules.Actions.TurnState.SecondsPerRound;
            if (seconds <= round)
            {
                return "at the end of this round";
            }

            if (seconds < 60 * 10)
            {
                var rounds = (int)((seconds + round - 1) / round);
                return $"in {rounds} rounds";
            }

            if (seconds < 60 * 60 * 2)
            {
                return $"in {(seconds + 59) / 60} minutes";
            }

            if (seconds < 60 * 60 * 48)
            {
                return $"in {(seconds + 3599) / 3600} hours";
            }

            return $"in {(seconds + 86399) / 86400} days";
        }

        private static string TileTip(Combatant c)
        {
            var tagged = string.IsNullOrEmpty(c.AdjustmentTag) ? string.Empty : $"  <size=13><color=#d6b262>{c.AdjustmentTag}</color></size>";
            var lines = new List<string> { $"<b>{Crpg.Game.Text.Sentences.Start(c.Name)}</b>{tagged}", $"{c.Creature.HitPoints}/{c.Creature.MaxHitPoints} HP · AC {c.Creature.ArmorClass().Dc}" };
            var conditions = ConditionsText(c);
            if (conditions.Length > 0)
            {
                // P-2 fix 15: what each condition does, not just its name.
                foreach (var condition in c.Creature.Conditions.Active.Where(i => i.Id != ConditionCatalog.Dying))
                {
                    var what = ContentSource.Registry.TryGet<Crpg.Data.ConditionData>(condition.Id, out var data) ? data.Description : null;
                    lines.Add($"<b>{condition.DisplayName}</b>" + (string.IsNullOrEmpty(what) ? string.Empty : ": " + what));
                }
            }

            foreach (var affliction in c.Creature.Afflictions.Active.Where(a => !a.Cleansed))
            {
                // P-2 fix 15: a disease or poison says its stage and when the next save comes.
                var stage = affliction.InOnset ? "not yet showing" : $"stage {affliction.Stage}";
                var left = affliction.InOnset ? affliction.OnsetRemainingSeconds : affliction.StageLengthSeconds - affliction.SecondsInStage;
                lines.Add($"<b>{affliction.Definition.Name}</b> ({stage}): next {SaveName(affliction.Definition.SaveId)} save {Until(left)}, DC {affliction.Dc}.");
            }

            if (c.HeroPoints != null)
            {
                lines.Add($"Hero points: {c.HeroPoints.Current}");
            }

            if (c.KnownFacts.Count > 0)
            {
                lines.Add("<b>Known</b> (Recall Knowledge)");
                lines.AddRange(c.KnownFacts.Select(f => "· " + f));
            }

            return string.Join("\n", lines);
        }

        /// <summary>A party member's hero points as gold pips after the name (nothing for creatures).</summary>
        public static string HeroPointPips(Combatant c)
        {
            return c.HeroPoints == null || c.HeroPoints.Current == 0 ? string.Empty : $" <color=#f2c84b><size=13>{new string('◆', c.HeroPoints.Current)}</size></color>";
        }

        private void UpdateWarning(Encounter encounter)
        {
            var warning = _controller.EncounterWarning;
            var show = warning != null && encounter.Round <= 1;
            Show(_warning, show);
            if (show)
            {
                _warning.text = warning;
            }
        }

        // ---- Action bar ----

        private void UpdateBar(Encounter encounter)
        {
            var actor = encounter.Active;
            if (actor == null)
            {
                Show(_bar, false);
                return;
            }

            if (_barActor != null && _barActor != actor)
            {
                // Z-2 (R5-15): a spell list left open doesn't follow the turn to the next caster.
                SpellListOpen = false;
            }

            _barActor = actor;
            var turn = actor.Creature.Turn;
            var player = _controller.IsPlayerTurn;
            var actions = player ? ActionsFor(actor) : new List<ICombatAction>();
            var states = actions.Select(a => State(encounter, actor, a)).ToList();
            var hasSpells = player && actor.Caster != null && CastSpellAction.For(actor, _spellshapes).Count > 0;
            if (!hasSpells)
            {
                SpellListOpen = false;
            }

            var overflow = actions.Count > BarSlots ? actions.Skip(BarSlots).ToList() : new List<ICombatAction>();
            if (overflow.Count == 0)
            {
                MoreOpen = false;
            }

            var pendingInMore = overflow.Contains(_controller.PendingAction);
            var key = $"{actor.Name}|{turn.ActionsRemaining}|{turn.ReactionsRemaining}|{MapText(actor)}|{player}|{_controller.IsBusy}|{_controller.PendingAction?.Id}|{MoreOpen}|{SpellListOpen}|{hasSpells}|{FocusText(actor)}|"
                + string.Join(",", actions.Select((a, i) => $"{a.Id}:{states[i].cost}:{states[i].usable}")) + "|" + GameInput.Keys(GameInput.Spells);
            if (key == _barKey)
            {
                return;
            }

            _barKey = key;
            _tip.Hide();
            _bar.Clear();
            _more.Clear();
            var pips = new string('◆', turn.ActionsRemaining) + new string('◇', Mathf.Max(0, 3 - turn.ActionsRemaining));
            var reaction = turn.ReactionsRemaining > 0 ? "◆ ready" : "◇ used";
            var who = actor.Side == CombatSide.Party ? "Your turn" : actor.Side == CombatSide.Allies ? "Ally turn" : "Enemy turn";
            if (actor.Side == CombatSide.Party)
            {
                // V-4: the action bar hint, the first time it fills with a party member's actions.
                Crpg.Game.Story.HintEvents.Raise(Crpg.Data.HintData.PlayerTurn);
            }

            var header = UiKit.Label($"<b>{who}: {actor.Name}</b>  ·  Actions <size=18>{pips}</size>  ·  Reaction {reaction}  ·  MAP next: {MapText(actor)}", "combat-bar-header");
            _bar.Add(header);
            var row = Box("combat-bar-row");
            _bar.Add(row);
            _slotActions = actions.ToList();
            if (!player)
            {
                // P-2 fix 14: a party member busy moving shows nothing here (the prompt above says enough).
                if (actor.Side != CombatSide.Party)
                {
                    row.Add(UiKit.Label(actor.Side == CombatSide.Allies ? "Watching your ally act…" : "Watching the enemy act…", "combat-small"));
                }

                Show(_more, false);
                return;
            }

            for (var i = 0; i < actions.Count && i < BarSlots; i++)
            {
                row.Add(ActionButton(actions[i], states[i], i));
            }

            var spacer = new VisualElement { pickingMode = PickingMode.Ignore };
            spacer.style.flexGrow = 1f;
            row.Add(spacer);
            if (overflow.Count > 0)
            {
                var more = UiKit.Button($"More\n<size=13>{overflow.Count} ▸</size>", () =>
                {
                    MoreOpen = !MoreOpen;
                    SpellListOpen &= !MoreOpen;
                    _barKey = null;
                }, "combat-action");
                more.EnableInClassList("combat-action--selected", MoreOpen || pendingInMore);
                row.Add(more);
                for (var i = 0; i < overflow.Count; i++)
                {
                    _more.Add(ActionButton(overflow[i], states[BarSlots + i], BarSlots + i));
                }
            }

            Show(_more, overflow.Count > 0 && (MoreOpen || pendingInMore));
            if (hasSpells)
            {
                var castingNow = _controller.PendingAction is CastSpellAction;
                var spells = UiKit.Button($"Spells\n<size=13>{FocusText(actor)}</size>", () =>
                {
                    SpellListOpen = !(SpellListOpen || castingNow);
                    MoreOpen &= !SpellListOpen;
                    if (castingNow)
                    {
                        _controller.CancelPendingAction();
                    }

                    _barKey = null;
                }, "combat-action");
                spells.EnableInClassList("combat-action--selected", SpellListOpen || castingNow);
                _tip.Attach(spells, () => $"<b>Spells</b>\nOpen the spell list. Key: {GameInput.Keys(GameInput.Spells)}");
                row.Add(spells);
            }

            // A-3: Delay, only before doing anything else this turn.
            var whyNoDelay = _controller.WhyCantDelay;
            var delay = UiKit.Button("Delay\n<size=13>(free)</size>", _controller.DelayPlayerTurn, "combat-action", "combat-delay");
            delay.SetEnabled(whyNoDelay == null);
            _tip.Attach(delay, () => "<b>Delay</b> (free action, at the start of your turn)\nStep out of the turn order. Click this character's tile in the turn order to act again after the current turn ends; your place in the order moves there. You can't use reactions while delaying, persistent damage happens now, and if a whole round passes the delayed turn is lost."
                + (whyNoDelay != null ? $"\n<color=#ff9a7a>{whyNoDelay}</color>" : string.Empty));
            row.Add(WithIcon(delay, "delay"));

            var end = UiKit.Button($"End Turn\n<size=13>({GameInput.Keys(GameInput.EndTurn)})</size>", _controller.EndPlayerTurn, "combat-action", "combat-end-turn");
            row.Add(WithIcon(end, "end"));
        }

        private (int cost, bool usable) State(Encounter encounter, Combatant actor, ICombatAction action)
        {
            var cost = action.Cost(encounter, actor, ActionTarget.None);
            var usable = cost <= actor.Creature.Turn.ActionsRemaining && Encounter.ConditionBlock(action, actor) == null
                && (action.TargetKind != ActionTargetKind.None || action.WhyNot(encounter, actor, ActionTarget.None) == null);
            return (cost, usable);
        }

        private VisualElement ActionButton(ICombatAction action, (int cost, bool usable) state, int slot)
        {
            var keyText = slot < GameInput.ActionSlotCount ? GameInput.Keys(GameInput.ActionSlot(slot)) : string.Empty;
            var button = UiKit.Button($"{action.Name}\n{CombatController.Pips(state.cost)}{(keyText.Length > 0 ? $" <size=13><color=#a9a49a>[{keyText}]</color></size>" : string.Empty)}", () => Choose(action), "combat-action");
            button.SetEnabled(state.usable);
            button.EnableInClassList("combat-action--selected", _controller.PendingAction == action);
            _tip.Attach(button, () => ActionTip(action, state.cost, keyText));
            return WithIcon(button, UiIcons.ForAction(action.Id));
        }

        /// <summary>
        /// V-3: a button with its painted icon laid over its left edge. The icon can't be a child of the button: a text
        /// element with children stops sizing itself to its text, and long names would be clipped.
        /// </summary>
        private static VisualElement WithIcon(Button button, string key)
        {
            var wrap = Box("combat-action-wrap");
            wrap.Add(button);
            var icon = UiIcons.Icon("action-icon", key);
            icon.EnableInClassList("action-icon--disabled", !button.enabledSelf);
            wrap.Add(icon);
            return wrap;
        }

        private void Choose(ICombatAction action)
        {
            _controller.ChooseAction(action);
            _barKey = null;
        }

        private string ActionTip(ICombatAction action, int cost, string key)
        {
            var encounter = _controller.Encounter;
            var actor = encounter?.Active;
            var lines = new List<string> { $"<b>{action.Name}</b>  {CombatController.Pips(cost)}" };
            var registry = ContentSource.Registry;
            var traits = ActionInfo.Traits(registry, action);
            if (traits.Count > 0)
            {
                lines.Add($"<color=#d6b262>{string.Join(", ", traits).ToUpperInvariant()}</color>");
            }

            var description = ActionInfo.Description(registry, action);
            if (!string.IsNullOrEmpty(description))
            {
                lines.Add(description);
            }

            if (action.TargetKind != ActionTargetKind.None)
            {
                lines.Add(action.TargetKind == ActionTargetKind.Ground ? "Then click a spot." : $"Then click {(action.TargetKind == ActionTargetKind.Ally ? "an ally" : "a foe")}.");
            }
            else if (encounter != null && actor != null)
            {
                var why = Encounter.ConditionBlock(action, actor) ?? action.WhyNot(encounter, actor, ActionTarget.None);
                if (why != null)
                {
                    lines.Add($"<color=#ff9a7a>{why}</color>");
                }
            }

            if (key.Length > 0)
            {
                lines.Add($"<size=13>Key: {key}</size>");
            }

            return string.Join("\n", lines);
        }

        /// <summary>The actor's actions, rebuilt when standing or being held changes what's offered (Stand, Escape).</summary>
        private IReadOnlyList<ICombatAction> ActionsFor(Combatant actor)
        {
            var key = $"{actor.Creature.Conditions.Has(ConditionCatalog.Prone)}|{Grapples.Holds(actor).Any()}";
            if (!_actions.TryGetValue(actor, out var cached) || cached.key != key)
            {
                cached = (key, CombatActions.For(actor));
                _actions[actor] = cached;
            }

            return cached.actions;
        }

        private static string FocusText(Combatant actor)
        {
            var focus = actor.Caster?.Focus;
            return focus != null && focus.Max > 0 ? $"Focus {focus.Current}/{focus.Max}" : string.Empty;
        }

        /// <summary>Z-2 (R5-15): the real penalty for the weapon in hand: "−5", or "−4 agile" only with an agile weapon.</summary>
        private static string MapText(Combatant actor) => AttackPenaltyText.Next(actor);

        // ---- Keys ----

        private void HandleKeys(Encounter encounter)
        {
            if (!_controller.IsPlayerTurn || Crpg.Unity.Interface.UiPointer.IsTyping())
            {
                return;
            }

            if (GameInput.Pressed(GameInput.Menu) && (SpellListOpen || MoreOpen))
            {
                // Z-2 (R5-15): Esc closes the spell list (or the More row) first; the game menu waits for the next Esc
                // (PartyScreens asks the controller's HasOpenHudMenu).
                SpellListOpen = false;
                MoreOpen = false;
                _spellKey = null;
                _barKey = null;
                return;
            }

            if (GameInput.Pressed(GameInput.Spells) && encounter.Active?.Caster != null)
            {
                SpellListOpen = !SpellListOpen;
                MoreOpen &= !SpellListOpen;
                _barKey = null;
                return;
            }

            for (var slot = 0; slot < GameInput.ActionSlotCount; slot++)
            {
                if (!GameInput.Pressed(GameInput.ActionSlot(slot)))
                {
                    continue;
                }

                if (SpellListOpen)
                {
                    if (slot < _slotSpells.Count)
                    {
                        ChooseSpell(_slotSpells[slot]);
                    }
                }
                else if (slot < _slotActions.Count)
                {
                    var action = _slotActions[slot];
                    var actor = encounter.Active;
                    if (State(encounter, actor, action).usable)
                    {
                        Choose(action);
                    }
                }

                return;
            }
        }

        // ---- Spells ----

        private void UpdateSpells(Encounter encounter)
        {
            var actor = encounter.Active;
            // P-2 fix 10: the list steps aside while a spell is being aimed, and comes back after.
            var aiming = _controller.PendingAction is CastSpellAction aimed && aimed.TargetKind != ActionTargetKind.None;
            var open = SpellListOpen && actor != null && _controller.IsPlayerTurn && actor.Caster != null;
            Show(_spells, open && !aiming);
            if (!open)
            {
                _spellKey = null;
                _slotSpells.Clear();
                return;
            }

            var spells = CastSpellAction.For(actor, _spellshapes);
            var turn = actor.Creature.Turn;
            var states = spells.Select(s =>
            {
                var why = s.WhyNot(encounter, actor, ActionTarget.None);
                var blocked = !s.IsSupported || !s.Option.Usable;
                var cost = s.Cost(encounter, actor, ActionTarget.None);
                var usable = !blocked && cost <= turn.ActionsRemaining && (s.TargetKind != ActionTargetKind.None || why == null);
                return (spell: s, cost, usable, why, blocked);
            }).ToList();
            var pending = (_controller.PendingAction as CastSpellAction)?.Id;
            var key = $"{actor.Name}|{SlotSummary(actor.Caster)}|{pending}|{string.Join(",", _spellshapes)}|" + string.Join(",", states.Select(s => $"{s.spell.Id}:{s.cost}:{s.usable}"));
            if (key == _spellKey)
            {
                return;
            }

            _spellKey = key;
            _tip.Hide();
            _spells.Clear();
            var header = Box("combat-spells-header");
            header.Add(UiKit.Label($"<b>Spells</b>    {SlotSummary(actor.Caster)}    <color=#c8d2e6>Spell DC {actor.Creature.GetStatistic(Crpg.Rules.Statistics.StandardStatistics.SpellDc).Dc}</color>", "combat-small"));
            var grow = new VisualElement { pickingMode = PickingMode.Ignore };
            grow.style.flexGrow = 1f;
            header.Add(grow);

            // Spellshape feats: toggles that add their extra action to every spell in the list they fit.
            foreach (var shape in Spellshapes.Feats.Where(f => actor.Feats.Contains(f.Value)).Select(f => f.Key))
            {
                var on = _spellshapes.Contains(shape);
                var id = shape;
                var toggle = UiKit.Button($"{Spellshapes.Name(shape)} Spell +◆", () =>
                {
                    if (!_spellshapes.Remove(id))
                    {
                        _spellshapes.Add(id);
                    }

                    _controller.CancelPendingAction();
                    _spellKey = null;
                }, "combat-spellshape");
                toggle.EnableInClassList("combat-action--selected", on);
                header.Add(toggle);
            }

            _spells.Add(header);
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("combat-spells-scroll");
            _spells.Add(scroll);

            // P-2 fix 10: keep the list where the player had scrolled it.
            var keepOffset = _spellScroll;
            scroll.verticalScroller.valueChanged += v => _spellScroll = v;
            scroll.schedule.Execute(() => scroll.scrollOffset = new Vector2(0f, keepOffset));

            // P-2 fix 10: one row per spell. Copies of it (prepared twice, several slots) show as ×N, and a spell
            // with several action counts (Heal) gets a small button for each.
            _slotSpells = new List<CastSpellAction>();
            foreach (var group in states.GroupBy(s => GroupName(s.spell)))
            {
                scroll.Add(UiKit.Label($"<color=#ffd77a><b>{group.Key}</b></color>", "combat-spell-group"));
                foreach (var same in group.GroupBy(s => RowKey(s.spell)))
                {
                    var entries = same.ToList();
                    var copies = entries.Where(e => e.spell.Option.Usable).Select(e => e.spell.Option.SlotIndex).Distinct().Count();
                    var byCost = entries.GroupBy(e => e.spell.Actions).OrderBy(c => c.Key)
                        .Select(c => c.Any(e => e.usable) ? c.First(e => e.usable) : c.First()).ToList();
                    var main = byCost.Any(e => e.usable) ? byCost.First(e => e.usable) : byCost[0];
                    var spell = main.spell;
                    var index = _slotSpells.Count;
                    _slotSpells.Add(spell);
                    var keyText = index < GameInput.ActionSlotCount ? GameInput.Keys(GameInput.ActionSlot(index)) : string.Empty;
                    var times = copies > 1 ? $" <color=#ffd77a>×{copies}</color>" : string.Empty;
                    var rowBox = Box("combat-spell-row");
                    var row = UiKit.Button($"{CombatController.Pips(main.cost)}  {spell.Name}{times}{Heightened(spell)}   <color=#c8d2e6><size=13>{Describe(spell)}</size></color>"
                        + (keyText.Length > 0 ? $"  <size=13><color=#a9a49a>[{keyText}]</color></size>" : string.Empty),
                        () => ChooseSpell(spell), "combat-spell");
                    row.style.flexGrow = 1f;
                    row.SetEnabled(main.usable);
                    row.EnableInClassList("combat-action--selected", entries.Any(e => e.spell.Id == pending));
                    var why = main.why;
                    var blocked = main.blocked;
                    _tip.Attach(row, () => !spell.IsSupported ? (spell.IsReaction ? spell.UnsupportedReason : $"{spell.Spell.Name} can't be cast in combat yet (see docs/M4-status.md).") : blocked ? why : Tip(spell), () => spell.Spell?.Id);
                    rowBox.Add(row);
                    if (byCost.Count > 1)
                    {
                        foreach (var choice in byCost)
                        {
                            var pick = choice.spell;
                            var costButton = UiKit.Button(CombatController.Pips(choice.cost), () => ChooseSpell(pick), "combat-spell-cost");
                            costButton.SetEnabled(choice.usable);
                            costButton.EnableInClassList("combat-action--selected", pending == pick.Id);
                            _tip.Attach(costButton, () => Tip(pick), () => pick.Spell?.Id);
                            rowBox.Add(costButton);
                        }
                    }

                    scroll.Add(rowBox);
                }
            }
        }

        /// <summary>Castings that are the same spell at the same rank from the same source share one row.</summary>
        private static string RowKey(CastSpellAction spell) =>
            $"{spell.Spell.Id}|{spell.Option.Kind}|{spell.Option.Rank}|{spell.Option.IsHeightened}|{spell.Option.Item?.GetHashCode()}|{string.Join("+", spell.Option.Spellshapes)}";

        private void ChooseSpell(CastSpellAction spell)
        {
            if (_controller.PendingAction is CastSpellAction pending && pending.Id == spell.Id)
            {
                _controller.CancelPendingAction();
            }
            else
            {
                _controller.ChooseAction(spell);
                SpellListOpen = spell.TargetKind != ActionTargetKind.None && _controller.PendingAction != null;
            }

            _spellKey = null;
            _barKey = null;
        }

        private static string GroupName(CastSpellAction spell)
        {
            switch (spell.Option.Kind)
            {
                case SpellSourceKind.Cantrip: return "Cantrips (at will)";
                case SpellSourceKind.Focus: return "Focus spells (1 Focus Point)";
                case SpellSourceKind.Scroll: return "Scrolls";
                case SpellSourceKind.Wand: return "Wands (once a day)";
                case SpellSourceKind.Staff: return spell.Option.Item != null ? $"{spell.Option.Item.Item.Name} ({spell.Option.Item.Charges} charges)" : "Staff";
                default: return $"Rank {spell.Option.Rank}";
            }
        }

        private static string SlotSummary(Spellcaster caster)
        {
            if (caster.Slots != null)
            {
                return string.Join("  ", Enumerable.Range(1, caster.HighestRank).Where(r => caster.Slots.Total(r) > 0).Select(r => $"R{r} {caster.Slots.Remaining(r)}/{caster.Slots.Total(r)}"));
            }

            if (caster.Prepared != null)
            {
                var ready = caster.Prepared.Slots.Count(s => s.IsReady);
                return $"{ready}/{caster.Prepared.Slots.Count} prepared slots ready";
            }

            return string.Empty;
        }

        private static string Heightened(CastSpellAction spell) => spell.Option.IsHeightened ? $" <size=13>(heightened to {spell.Option.Rank})</size>" : string.Empty;

        private static string Describe(CastSpellAction spell)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(spell.Option.Label))
            {
                parts.Add(spell.Option.Label);
            }

            if (spell.Option.Kind == SpellSourceKind.PreparedSlot && !spell.Option.Usable)
            {
                parts.Add("spent");
            }

            var numbers = spell.Numbers;
            if (numbers.Area != null && numbers.Area.SizeFeet > 0)
            {
                parts.Add($"{numbers.Area.SizeFeet}-ft {numbers.Area.Shape}");
            }

            if (!string.IsNullOrEmpty(numbers.Defense))
            {
                parts.Add(numbers.Defense == "ac" ? "attack" : numbers.Defense);
            }

            if (!spell.IsSupported)
            {
                parts.Add(spell.IsReaction ? "reaction" : "not in combat yet");
            }

            return string.Join(" · ", parts);
        }

        private static string Tip(CastSpellAction spell)
        {
            var effect = spell.Spell.Effect;
            var numbers = spell.Numbers;
            var lines = new List<string> { $"<b>{spell.Spell.Name}</b>  {CombatController.Pips(spell.Actions)}" };
            var traits = ActionInfo.Traits(ContentSource.Registry, spell);
            if (traits.Count > 0)
            {
                lines.Add($"<color=#d6b262>{string.Join(", ", traits).ToUpperInvariant()}</color>");
            }

            var range = SpellResolver.RangeFeet(spell.Spell, numbers);
            if (range > 0f)
            {
                lines.Add(range <= SpellResolver.TouchReachFeet ? "Range: touch" : $"Range: {range} ft");
            }

            if (numbers.Damage.Count > 0)
            {
                lines.Add("Damage: " + string.Join(" + ", numbers.Damage.Select(d => $"{d.Dice} {d.Type}")));
            }

            if (numbers.Healing != null)
            {
                lines.Add($"Healing: {numbers.Healing}{(numbers.HealingBonus > 0 ? " + " + numbers.HealingBonus : string.Empty)}");
            }

            if (!string.IsNullOrEmpty(spell.Spell.Description))
            {
                lines.Add(spell.Spell.Description);
            }

            if (effect != null && effect.Narrative)
            {
                lines.Add("<i>No combat effect.</i>");
            }

            return string.Join("\n", lines);
        }

        // ---- Hero point prompt ----

        private void UpdatePrompt()
        {
            var prompt = _controller.HeroPointQuestion;
            Show(_prompt, prompt != null);
            var key = prompt == null ? null : $"{prompt.Who.Name}|{prompt.Text}|{prompt.Who.HeroPoints?.Current}";
            if (key == _promptKey)
            {
                return;
            }

            _promptKey = key;
            _prompt.Clear();
            if (prompt == null)
            {
                return;
            }

            _prompt.Add(UiKit.Label($"<b><color=#f2c84b>Hero point</color></b>  {prompt.Who.Name}: {HeroPointPips(prompt.Who)}", "combat-small"));
            _prompt.Add(UiKit.Label(prompt.Text, "combat-prompt-text"));
            var row = UiKit.Row(
                UiKit.Button(prompt.Yes, () => _controller.AnswerHeroPoint(true), "crpg-button--primary"),
                UiKit.Button(prompt.No, () => _controller.AnswerHeroPoint(false)),
                UiKit.Label("<size=13>Turn off asking on the character sheet.</size>", "combat-small"));
            _prompt.Add(row);
        }

        // ---- Hover text (target preview) ----

        private void UpdateHover()
        {
            // The More key: the creature under the pointer opens its page (once faced, which every foe in the fight is).
            var page = Crpg.UI.Story.EncyclopediaMore.PageFor(_controller.HoverContentId);
            Crpg.UI.Story.EncyclopediaMore.PointInWorld(page);
            var text = Crpg.UI.Story.EncyclopediaMore.WithHint(_controller.HoverText, page);
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (string.IsNullOrEmpty(text) || mouse == null || _container.panel == null)
            {
                _hover.style.display = DisplayStyle.None;
                return;
            }

            var screen = mouse.position.ReadValue();
            var at = RuntimePanelUtils.ScreenToPanel(_container.panel, new Vector2(screen.x, Screen.height - screen.y));
            _hover.text = text;
            _hover.style.display = DisplayStyle.Flex;

            // Z-2 (R5-15): the text sits below and right of the pointer, but never over the action bar's header (the
            // "MAP next" readout) or off the screen: near the bottom it goes above the pointer, near the right edge
            // to its left. Its size is last frame's (a guess the first time it shows), which is close enough.
            var width = Measured(_hover.resolvedStyle.width, HoverGuessWidth);
            var height = Measured(_hover.resolvedStyle.height, HoverGuessHeight);
            var left = at.x + HoverOffsetX;
            var top = at.y + HoverOffsetY;
            if (top + height > BottomPanelsTop() - HoverGap)
            {
                top = at.y - height - HoverGap;
            }

            var panelWidth = _container.resolvedStyle.width;
            if (!float.IsNaN(panelWidth) && panelWidth > 0f && left + width > panelWidth)
            {
                left = at.x - width - HoverGap;
            }

            _hover.style.left = Mathf.Max(0f, left);
            _hover.style.top = Mathf.Max(0f, top);
        }

        private const float HoverOffsetX = 18f;
        private const float HoverOffsetY = 14f;
        private const float HoverGap = 8f;
        private const float HoverGuessWidth = 260f;
        private const float HoverGuessHeight = 64f;

        private static float Measured(float value, float guess) => float.IsNaN(value) || value <= 0f ? guess : value;

        /// <summary>The top edge of the panels at the bottom of the screen that are showing (bar, More row, spells, prompt).</summary>
        private float BottomPanelsTop()
        {
            var top = float.PositiveInfinity;
            foreach (var panel in new[] { _bar, _more, _spells, _prompt })
            {
                if (panel.resolvedStyle.display == DisplayStyle.None)
                {
                    continue;
                }

                var edge = panel.worldBound.yMin;
                if (!float.IsNaN(edge) && panel.worldBound.height > 0f)
                {
                    top = Mathf.Min(top, edge);
                }
            }

            return top;
        }

        // ---- Floating text ----

        private void UpdateFloatingText()
        {
            var camera = _controller.ViewCamera;
            for (var i = _floating.Count - 1; i >= 0; i--)
            {
                if (Time.time - _floating[i].start > _floatingSeconds)
                {
                    _floating[i].label.RemoveFromHierarchy();
                    _floating.RemoveAt(i);
                }
            }

            if (camera == null || _container.panel == null)
            {
                return;
            }

            var stacked = new Dictionary<Combatant, int>();
            foreach (var (label, text, at, start) in _floating)
            {
                var age = (Time.time - start) / _floatingSeconds;
                stacked.TryGetValue(text.Target, out var index);
                stacked[text.Target] = index + 1;
                var screen = camera.WorldToScreenPoint(at);
                if (screen.z < 0f)
                {
                    label.style.display = DisplayStyle.None;
                    continue;
                }

                var point = RuntimePanelUtils.ScreenToPanel(_container.panel, new Vector2(screen.x, Screen.height - screen.y));
                label.style.display = DisplayStyle.Flex;
                label.style.left = point.x - 120f;
                label.style.top = point.y - (age * 40f) - (index * 22f) - 12f;
                label.style.opacity = 1f - (age * age);
            }
        }

        /// <summary>V-3: the floating text's color lives in the USS (combat-float--hit and so on).</summary>
        private static string FloatClass(FloatingTextKind kind)
        {
            switch (kind)
            {
                case FloatingTextKind.CriticalHit: return "combat-float--critical";
                case FloatingTextKind.Hit: return "combat-float--hit";
                case FloatingTextKind.Miss: return "combat-float--miss";
                case FloatingTextKind.Heal: return "combat-float--heal";
                default: return "combat-float--plain";
            }
        }

        // ---- Log ----

        private void ToggleLog()
        {
            _logOpen = !_logOpen;
            _logToggle.text = _logOpen ? "Combat log ▾" : "Combat log ▸";
            _logPanel.EnableInClassList("combat-log--closed", !_logOpen);
            Show(_logScroll, _logOpen);
        }

        private void UpdateLog(Encounter encounter)
        {
            var entries = encounter.Log.Entries;
            if (encounter != _logEncounter)
            {
                _logEncounter = encounter;
                _logCount = -1;
            }

            if (entries.Count != _logCount)
            {
                _logCount = entries.Count;

                // The newest roll opens by itself so its numbers are visible; the one it replaces closes again.
                var newest = Crpg.Game.Settings.GameplayOptions.ShowRollBreakdowns ? entries.LastOrDefault(e => e.Details.Count > 0) : null;
                if (newest != null && newest != _autoExpanded)
                {
                    if (_autoExpanded != null)
                    {
                        _expanded.Remove(_autoExpanded);
                    }

                    _expanded.Add(newest);
                    _autoExpanded = newest;
                }

                _logDirty = true;
            }

            if (!_logDirty)
            {
                return;
            }

            _logDirty = false;
            _logScroll.Clear();
            foreach (var entry in entries)
            {
                var open = _expanded.Contains(entry);
                // GG-E: terms in the log link to the Encyclopedia.
                var line = Crpg.UI.Story.EncyclopediaLinks.Label((entry.Details.Count > 0 ? (open ? "▾ " : "▸ ") : "   ") + entry.Summary, "combat-log-entry");
                var item = entry;
                line.RegisterCallback<ClickEvent>(_ =>
                {
                    if (!_expanded.Remove(item))
                    {
                        _expanded.Add(item);
                    }

                    if (item == _autoExpanded)
                    {
                        _autoExpanded = null;
                    }

                    _logDirty = true;
                });
                _logScroll.Add(line);
                if (open)
                {
                    foreach (var detail in entry.Details)
                    {
                        _logScroll.Add(UiKit.Label($"<color=#c8d2e6>{detail}</color>", "combat-log-detail"));
                    }
                }
            }

            // Scroll to the newest once the new lines have a size.
            _logScroll.schedule.Execute(() => _logScroll.scrollOffset = new Vector2(0f, float.MaxValue)).StartingIn(0);
        }

        /// <summary>Whether a log entry's breakdown is open (tests).</summary>
        public bool IsExpanded(CombatLogEntry entry) => _expanded.Contains(entry);

        // ---- Result ----

        private void UpdateBanner(Encounter encounter)
        {
            var state = encounter.State == EncounterState.Victory && !_bannerDismissed ? "victory" : encounter.State == EncounterState.Defeat ? "defeat" : null;
            if (state != "defeat")
            {
                _defeatSeenAt = -1f;
            }
            else if (_defeatSeenAt < 0f)
            {
                _defeatSeenAt = Time.unscaledTime;
            }

            // Z-1 (R5-7): the party going down is shown first (who fell, and how close to death), then the Defeat box.
            if (state == "defeat" && Time.unscaledTime - _defeatSeenAt < FallenSeconds)
            {
                state = "fallen";
            }

            Show(_banner.parent, state != null);
            if (_resultBoxOpen && state == null)
            {
                // Closed by a press on Continue: that same press mustn't reach the world (see BlocksWorldClicks).
                _holdWorldUntilRelease = true;
                _resultBoxClosedFrame = Time.frameCount;
            }

            _resultBoxOpen = state != null;
            var key = state == null ? null : $"{state}|{encounter.ExperienceAwarded}";
            if (key == _bannerKey)
            {
                return;
            }

            _bannerKey = key;
            _banner.Clear();
            if (state == "victory")
            {
                _banner.Add(UiKit.Label("Victory", "combat-banner-title"));
                _banner.Add(UiKit.Label($"Each party member earns {encounter.ExperienceAwarded} XP.", "combat-banner-text"));
                // P-2 fix 15: no "Restart test" here; a won fight just goes on.
                _banner.Add(UiKit.Row(UiKit.Button("Continue", () => { _bannerDismissed = true; _bannerKey = null; }, "crpg-button--primary")));
            }
            else if (state == "fallen")
            {
                _banner.Add(UiKit.Label("<color=#ff6655>Knocked out</color>", "combat-banner-title"));
                foreach (var member in encounter.Party)
                {
                    _banner.Add(UiKit.Label(FallenLine(member), "combat-banner-text"));
                }
            }
            else if (state == "defeat")
            {
                _banner.Add(UiKit.Label("<color=#ff6655>Defeat</color>", "combat-banner-title"));
                _banner.Add(UiKit.Label("The whole party is down.", "combat-banner-text"));
                if (Crpg.Unity.Session.DeveloperMode.IsOn)
                {
                    // P-4 fix 21: restarting the fight at full health is a developer tool.
                    _banner.Add(UiKit.Row(UiKit.Button("Restart (dev)", _controller.Restart, "crpg-button--primary")));
                }
                else
                {
                    var latest = Crpg.Unity.Session.SaveService.Instance.Slots.Latest();
                    var row = UiKit.Row();
                    if (latest != null)
                    {
                        row.Add(UiKit.Button("Load last save", () => Crpg.Unity.Session.SaveService.Instance.Load(latest), "crpg-button--primary"));
                    }

                    row.Add(UiKit.Button("Main menu", () => UnityEngine.SceneManagement.SceneManager.LoadScene(Crpg.Unity.Session.SceneNames.MainMenu)));
                    _banner.Add(row);
                }
            }
        }

        /// <summary>How long the "Knocked out" box stays up before the Defeat box replaces it.</summary>
        public const float FallenSeconds = 2.5f;

        private float _defeatSeenAt = -1f;

        private static string FallenLine(Combatant member)
        {
            if (member.Creature.IsDead)
            {
                return $"{member.Name} is dead.";
            }

            var dying = member.Creature.Conditions.ValueOf(ConditionCatalog.Dying);
            return dying > 0 ? $"{member.Name} is dying {dying}." : $"{member.Name} is unconscious.";
        }

        /// <summary>Z-2 (R5-15): lets the world have the mouse back once the press that closed the result box is over.</summary>
        private void ReleaseWorldHold()
        {
            if (!_holdWorldUntilRelease || Time.frameCount <= _resultBoxClosedFrame)
            {
                return;
            }

            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null || (!mouse.leftButton.isPressed && !mouse.leftButton.wasReleasedThisFrame))
            {
                _holdWorldUntilRelease = false;
            }
        }

        // ---- Scene hint ----

        private void UpdateHint(Encounter encounter)
        {
            var lines = new List<string>();
            if (encounter == null)
            {
                var hint = _sceneHint();
                if (!string.IsNullOrEmpty(hint))
                {
                    lines.Add(hint);
                }

                if (_controller.EncounterWarning != null)
                {
                    lines.Add($"<color=#ff7a5c><b>{_controller.EncounterWarning}</b></color>");
                }
            }

            var key = string.Join("\n", lines);
            if (key == _hintKey)
            {
                return;
            }

            _hintKey = key;
            _hint.text = key;
            Show(_hint, lines.Count > 0);
        }

        // ---- Helpers ----

        private static void Show(VisualElement element, bool show) => element.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;

        private static VisualElement Box(string className)
        {
            var box = UiKit.Box(className);
            box.pickingMode = PickingMode.Position;
            return box;
        }

        /// <summary>A full-screen layer that lets clicks through to the world except on its panels.</summary>
        private static VisualElement Layer(string className)
        {
            var layer = UiKit.Box(className);
            layer.pickingMode = PickingMode.Ignore;
            return layer;
        }

        private static VisualElement Centered(string className, VisualElement child)
        {
            var row = Layer(className);
            row.Add(child);
            return row;
        }
    }
}
