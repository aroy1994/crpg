using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Spells;
using Crpg.Rules.Conditions;
using Crpg.Unity.Combat;
using UnityEngine;

namespace Crpg.UI.Combat
{
    /// <summary>
    /// Placeholder combat screens drawn with Unity's immediate-mode GUI: turn order, action bar, hover hints,
    /// floating text, the combat log and the Victory/Defeat banner. Only reads the controller and calls its methods.
    /// </summary>
    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] private CombatController controller;

        [SerializeField, Tooltip("Seconds floating text stays up.")]
        private float floatingSeconds = 1.8f;

        [SerializeField, TextArea, Tooltip("B-1: this scene's own hint line above the controls (empty: none).")]
        private string sceneHint;

        /// <summary>The test scene's hint line.</summary>
        public const string TestSceneHint = "Combat: walk through the doorway into the north room, or click an enemy, to start a fight.";

        /// <summary>This scene's hint line above the controls; empty for none.</summary>
        public string SceneHint { get => sceneHint; set => sceneHint = value; }

        private readonly List<(FloatingText text, Vector3 at, float start)> _floating = new List<(FloatingText, Vector3, float)>();
        private readonly List<Rect> _panels = new List<Rect>();
        private readonly HashSet<CombatLogEntry> _expanded = new HashSet<CombatLogEntry>();
        /// <summary>Each combatant's action list, rebuilt when its key changes (it fell prone, got grabbed...).</summary>
        private readonly Dictionary<Combatant, (string key, IReadOnlyList<ICombatAction> actions)> _actions = new Dictionary<Combatant, (string, IReadOnlyList<ICombatAction>)>();

        /// <summary>The "More" row above the action bar, for actions that don't fit on it.</summary>
        private bool _moreOpen;
        private bool _logOpen = true;
        private bool _spellsOpen;
        private Vector2 _spellScroll;
        private string _spellTip;
        private int _spellListFrame = -1;
        private Combatant _spellListOwner;
        private IReadOnlyList<CastSpellAction> _spellList = new List<CastSpellAction>();
        private readonly HashSet<string> _spellshapes = new HashSet<string>();
        private CombatLogEntry _autoExpanded;
        private bool _bannerDismissed;
        private Vector2 _logScroll;
        private int _logCount;
        private GUIStyle _center;
        private GUIStyle _small;
        private GUIStyle _floatStyle;
        private GUIStyle _banner;

        private void OnEnable()
        {
            if (controller == null)
            {
                return;
            }

            controller.FloatingTextShown += OnFloatingText;
            controller.CombatStarted += OnCombatStarted;
            if (LegacyImgui)
            {
                controller.IsPointerOverUi = IsOverPanel;
            }
        }

        /// <summary>B-9: the old IMGUI HUD, kept only until the UI Toolkit one has passed every PlayMode test.</summary>
        public static bool LegacyImgui { get; set; }

        private CombatHudView _view;

        /// <summary>The UI Toolkit HUD (null until the party screens' document is ready).</summary>
        public CombatHudView View => _view;

        private void Update()
        {
            if (controller == null || LegacyImgui)
            {
                return;
            }

            if (_view == null)
            {
                // The HUD lives in the party screens' UI document, behind their windows.
                var root = FindAnyObjectByType<Crpg.UI.Party.PartyScreens>()?.Root;
                if (root == null)
                {
                    return;
                }

                _view = new CombatHudView(root, controller, () => sceneHint, floatingSeconds);
            }

            _view.Tick();
        }

        private void OnDisable()
        {
            if (controller == null)
            {
                return;
            }

            controller.FloatingTextShown -= OnFloatingText;
            controller.CombatStarted -= OnCombatStarted;
            _view?.Detach();
            _view = null;
        }

        /// <summary>The Spells panel above the action bar (the Spells button toggles it).</summary>
        public bool SpellListOpen
        {
            get => _view != null ? _view.SpellListOpen : _spellsOpen;
            set
            {
                _spellsOpen = value;
                if (_view != null)
                {
                    _view.SpellListOpen = value;
                }
            }
        }

        /// <summary>The More row above the action bar (actions that don't fit on the bar).</summary>
        public bool MoreOpen
        {
            get => _view != null ? _view.MoreOpen : _moreOpen;
            set
            {
                _moreOpen = value;
                if (_view != null)
                {
                    _view.MoreOpen = value;
                }
            }
        }

        private void OnFloatingText(FloatingText text, Vector3 at) => _floating.Add((text, at, Time.time));

        private void OnCombatStarted()
        {
            _bannerDismissed = false;
            _spellsOpen = false;
            _moreOpen = false;
            _actions.Clear();
            _expanded.Clear();
            _autoExpanded = null;
        }

        /// <summary>Mouse position from the Input System (origin bottom-left) against panels drawn last frame (origin top-left).</summary>
        private bool IsOverPanel(Vector2 screen)
        {
            var gui = Crpg.Unity.Interface.HudLayout.ToGui(screen);
            return _panels.Any(r => r.Contains(gui));
        }

        private void OnGUI()
        {
            if (!LegacyImgui)
            {
                return;
            }

            // The Esc menu covers the game; IMGUI would draw over it.
            if (Crpg.Unity.Interface.UiPointer.IsMenuOpen() || Crpg.Unity.Interface.HudLayout.HudHidden)
            {
                return;
            }

            if (controller == null)
            {
                return;
            }

            Crpg.Unity.Interface.HudLayout.BeginGui();
            if (Event.current.type == EventType.Layout)
            {
                _panels.Clear();
            }

            MakeStyles();
            DrawFloatingText();
            var encounter = controller.Encounter;
            if (encounter == null)
            {
                var warning = controller.EncounterWarning;
                var lines = new List<string>();
                if (!string.IsNullOrEmpty(sceneHint))
                {
                    lines.Add(sceneHint);
                }

                if (warning != null)
                {
                    lines.Add($"<color=#ff7a5c><b>{warning}</b></color>");
                }

                if (lines.Count > 0)
                {
                    DrawHint(string.Join("\n", lines));
                }

                return;
            }

            if (encounter.IsActive)
            {
                DrawTurnOrder(encounter);
                DrawDangerWarning(encounter);
                DrawActionBar(encounter);
                DrawSpellList(encounter);
                DrawHoverText();
                DrawHeroPointPrompt();
            }

            DrawLog(encounter);
            DrawResult(encounter);
        }

        // ---- Turn order ----

        private void DrawTurnOrder(Encounter encounter)
        {
            var order = encounter.OrderForDisplay.ToList();
            var width = Mathf.Min(104f, ((Crpg.Unity.Interface.HudLayout.Width - 20f) / Mathf.Max(1, order.Count)) - 6f);
            const float height = 46f;
            var x = (Crpg.Unity.Interface.HudLayout.Width - (order.Count * (width + 6f))) / 2f;
            var area = Panel(new Rect(x - 6f, 6f, (order.Count * (width + 6f)) + 6f, height + 12f));
            GUI.Box(area, GUIContent.none);
            for (var i = 0; i < order.Count; i++)
            {
                var c = order[i];
                var view = controller.ViewOf(c);
                var rect = new Rect(x + (i * (width + 6f)), 12f, width, height);
                var active = c == encounter.Active;
                var color = view != null ? view.Color : Color.grey;
                DrawRect(active ? new Rect(rect.x - 3f, rect.y - 3f, rect.width + 6f, rect.height + 6f) : Rect.zero, Color.white);
                DrawRect(rect, c.CanFight ? color * 0.85f : color * 0.4f);
                var status = c.IsDying ? $"DYING {c.Creature.Conditions.ValueOf(ConditionCatalog.Dying)}" : !c.CanFight ? "down" : $"{c.Creature.HitPoints}/{c.Creature.MaxHitPoints} HP";
                // B-1: the name keeps to one line (the tile is name + status, two lines at most).
                var pips = HeroPointPips(c);
                var room = width - 8f - (pips.Length > 0 ? MeasureTile(pips) : 0f);
                var name = Crpg.Game.Text.ShortNames.Fit(c.Name, n => MeasureTile($"<b>{n}</b>"), room);
                GUI.Label(rect, $"<b>{name}</b>{pips}\n{status}  ({c.Initiative})", _center);
            }
        }

        private float MeasureTile(string text)
        {
            _tileMeasure ??= new GUIStyle(_center) { wordWrap = false };
            return _tileMeasure.CalcSize(new GUIContent(text)).x;
        }

        private GUIStyle _tileMeasure;

        /// <summary>A party member's hero points as gold pips after the name (nothing for creatures).</summary>
        public static string HeroPointPips(Combatant c)
        {
            return c.HeroPoints == null || c.HeroPoints.Current == 0 ? string.Empty : $" <color=#f2c84b><size=10>{new string('◆', c.HeroPoints.Current)}</size></color>";
        }

        /// <summary>4-8: the "dangerous for your level" warning, under the turn order for the fight's first round.</summary>
        private void DrawDangerWarning(Encounter encounter)
        {
            var warning = controller.EncounterWarning;
            if (warning == null || encounter.Round > 1)
            {
                return;
            }

            GUI.Label(new Rect((Crpg.Unity.Interface.HudLayout.Width - 600f) / 2f, 70f, 600f, 24f), $"<color=#ff7a5c><b>{warning}</b></color>", _center);
        }

        // ---- Hero point prompt ----

        /// <summary>The question a paused action is waiting on: reroll a failed check, or Heroic Recovery.</summary>
        private void DrawHeroPointPrompt()
        {
            var prompt = controller.HeroPointQuestion;
            if (prompt == null)
            {
                return;
            }

            const float width = 620f;
            const float height = 128f;
            var area = Panel(new Rect((Crpg.Unity.Interface.HudLayout.Width - width) / 2f, Crpg.Unity.Interface.HudLayout.Height - 100f - height - 78f, width, height));
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none);
            GUI.Label(new Rect(area.x + 14f, area.y + 8f, width - 28f, 20f), $"<b><color=#f2c84b>Hero point</color></b>  {prompt.Who.Name}: {HeroPointPips(prompt.Who)}", _small);
            GUI.Label(new Rect(area.x + 14f, area.y + 30f, width - 28f, 50f), prompt.Text, _small);
            if (GUI.Button(new Rect(area.x + 14f, area.yMax - 42f, 220f, 32f), prompt.Yes))
            {
                controller.AnswerHeroPoint(true);
            }

            if (GUI.Button(new Rect(area.x + 244f, area.yMax - 42f, 120f, 32f), prompt.No))
            {
                controller.AnswerHeroPoint(false);
            }

            GUI.Label(new Rect(area.x + 376f, area.yMax - 38f, width - 390f, 30f), "<size=10>Turn off asking on the character sheet.</size>", _small);
        }

        // ---- Action bar ----

        private void DrawActionBar(Encounter encounter)
        {
            var actor = encounter.Active;
            if (actor == null)
            {
                return;
            }

            var turn = actor.Creature.Turn;
            var area = Panel(new Rect((Crpg.Unity.Interface.HudLayout.Width - 760f) / 2f, Crpg.Unity.Interface.HudLayout.Height - 100f, 760f, 94f));
            GUI.Box(area, GUIContent.none);
            var pips = new string('◆', turn.ActionsRemaining) + new string('◇', Mathf.Max(0, 3 - turn.ActionsRemaining));
            var reaction = turn.ReactionsRemaining > 0 ? "◆ ready" : "◇ used";
            var who = actor.Side == CombatSide.Party ? "Your turn" : actor.Side == CombatSide.Allies ? "Ally turn" : "Enemy turn";
            GUI.Label(new Rect(area.x + 10f, area.y + 2f, area.width - 20f, 28f), $"<b>{who}: {actor.Name}</b>    Actions <size=18>{pips}</size>    Reaction {reaction}    MAP next: {MapText(turn)}", _small);

            if (!controller.IsPlayerTurn)
            {
                GUI.Label(new Rect(area.x + 10f, area.y + 34f, area.width - 20f, 40f), controller.IsBusy ? "Moving…" : (actor.Side == CombatSide.Allies ? "Watching your ally act…" : "Watching the enemy act…"), _small);
                return;
            }

            var actions = ActionsFor(actor);
            var x = area.x + 8f;
            var y = area.y + 34f;
            var hasSpells = actor.Caster != null && SpellsFor(actor).Count > 0;
            if (!hasSpells)
            {
                _spellsOpen = false;
            }

            // Fill the bar; whatever doesn't fit goes on the More row, so no action is ever unreachable.
            const float moreWidth = 70f;
            var right = area.xMax - (hasSpells ? 180f : 96f);
            var widths = actions.Select(ButtonWidth).ToList();
            var fits = widths.Sum(w => w + 4f) <= right - x;
            var onBar = new List<ICombatAction>();
            for (var i = 0; i < actions.Count; i++)
            {
                if (!fits && x + widths[i] > right - moreWidth - 4f)
                {
                    break;
                }

                DrawActionButton(encounter, actor, actions[i], new Rect(x, y, widths[i], 52f));
                onBar.Add(actions[i]);
                x += widths[i] + 4f;
            }

            var overflow = actions.Except(onBar).ToList();
            if (overflow.Count == 0)
            {
                _moreOpen = false;
            }
            else
            {
                var pendingThere = overflow.Contains(controller.PendingAction);
                if (GUI.Toggle(new Rect(right - moreWidth, y, moreWidth, 52f), _moreOpen || pendingThere, $"More\n<size=10>{overflow.Count} ▸</size>", GUI.skin.button) != (_moreOpen || pendingThere))
                {
                    _moreOpen = !_moreOpen;
                    _spellsOpen &= !_moreOpen;
                }

                if (_moreOpen)
                {
                    DrawMoreRow(encounter, actor, overflow, area);
                }
            }

            if (hasSpells)
            {
                var castingNow = controller.PendingAction is CastSpellAction;
                if (GUI.Toggle(new Rect(area.xMax - 176f, y, 80f, 52f), _spellsOpen || castingNow, $"Spells\n{FocusText(actor)}", GUI.skin.button) != (_spellsOpen || castingNow))
                {
                    _spellsOpen = !(_spellsOpen || castingNow);
                    _moreOpen &= !_spellsOpen;
                    if (castingNow)
                    {
                        controller.CancelPendingAction();
                    }
                }
            }

            if (GUI.Button(new Rect(area.xMax - 92f, y, 84f, 52f), "End Turn\n(Space)"))
            {
                controller.EndPlayerTurn();
            }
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

        private static float ButtonWidth(ICombatAction action) => Mathf.Max(78f, GUI.skin.button.CalcSize(new GUIContent(action.Name)).x + 12f);

        private void DrawActionButton(Encounter encounter, Combatant actor, ICombatAction action, Rect rect)
        {
            var cost = action.Cost(encounter, actor, ActionTarget.None);
            var usable = cost <= actor.Creature.Turn.ActionsRemaining && (action.TargetKind != ActionTargetKind.None || action.WhyNot(encounter, actor, ActionTarget.None) == null);
            GUI.enabled = usable;
            var selected = controller.PendingAction == action;
            if (GUI.Toggle(rect, selected, $"{action.Name}\n{CombatController.Pips(cost)}", GUI.skin.button) != selected)
            {
                controller.ChooseAction(action);
            }

            GUI.enabled = true;
        }

        /// <summary>The overflow actions, in a row just above the action bar.</summary>
        private void DrawMoreRow(Encounter encounter, Combatant actor, IReadOnlyList<ICombatAction> overflow, Rect bar)
        {
            var width = overflow.Sum(a => ButtonWidth(a) + 4f) + 12f;
            var row = Panel(new Rect(bar.xMax - width, bar.y - 66f, width, 62f));
            GUI.Box(row, GUIContent.none);
            var x = row.x + 6f;
            foreach (var action in overflow)
            {
                var w = ButtonWidth(action);
                DrawActionButton(encounter, actor, action, new Rect(x, row.y + 5f, w, 52f));
                x += w + 4f;
            }
        }

        private static string FocusText(Combatant actor)
        {
            var focus = actor.Caster.Focus;
            return focus != null && focus.Max > 0 ? $"<size=10>Focus {focus.Current}/{focus.Max}</size>" : string.Empty;
        }

        // ---- Spell list ----

        /// <summary>Rebuilt once a frame so spent slots and Focus Points show at once.</summary>
        private IReadOnlyList<CastSpellAction> SpellsFor(Combatant actor)
        {
            if (_spellListFrame != Time.frameCount || _spellListOwner != actor)
            {
                if (_spellListOwner != actor)
                {
                    _spellshapes.Clear();
                }

                _spellList = CastSpellAction.For(actor, _spellshapes);
                _spellListFrame = Time.frameCount;
                _spellListOwner = actor;
            }

            return _spellList;
        }

        private void DrawSpellList(Encounter encounter)
        {
            var actor = encounter.Active;
            if (!_spellsOpen || actor == null || !controller.IsPlayerTurn || actor.Caster == null)
            {
                return;
            }

            var spells = SpellsFor(actor);
            var groups = spells.GroupBy(GroupName).ToList();
            const float rowHeight = 24f;
            var contentHeight = groups.Sum(g => 22f + (g.Count() * (rowHeight + 2f))) + 6f;
            var width = 520f;
            var height = Mathf.Min(contentHeight + 40f, Crpg.Unity.Interface.HudLayout.Height * 0.5f);
            var area = Panel(new Rect((Crpg.Unity.Interface.HudLayout.Width - 760f) / 2f, Crpg.Unity.Interface.HudLayout.Height - 104f - height, width, height));
            DrawRect(area, new Color(0.08f, 0.09f, 0.12f, 0.95f));
            GUI.Box(area, GUIContent.none);
            GUI.Label(new Rect(area.x + 10f, area.y + 6f, width - 20f, 22f), $"<b>Spells</b>    {SlotSummary(actor.Caster)}    <color=#c8d2e6>Spell DC {actor.Creature.GetStatistic(Crpg.Rules.Statistics.StandardStatistics.SpellDc).Dc}</color>", _small);

            // Spellshape feats: toggles that add their extra action to every spell in the list they fit.
            var shapeX = area.xMax - 8f;
            foreach (var shape in Spellshapes.Feats.Where(f => actor.Feats.Contains(f.Value)).Select(f => f.Key).Reverse())
            {
                var on = _spellshapes.Contains(shape);
                var label = $"{Spellshapes.Name(shape)} Spell +◆";
                var w = _small.CalcSize(new GUIContent(label)).x + 16f;
                shapeX -= w + 4f;
                if (GUI.Toggle(new Rect(shapeX, area.y + 4f, w, 22f), on, label, GUI.skin.button) != on)
                {
                    if (!_spellshapes.Remove(shape))
                    {
                        _spellshapes.Add(shape);
                    }

                    _spellListFrame = -1;
                    controller.CancelPendingAction();
                }
            }
            _spellTip = null;
            var inner = new Rect(area.x + 4f, area.y + 32f, width - 8f, height - 36f);
            _spellScroll = GUI.BeginScrollView(inner, _spellScroll, new Rect(0f, 0f, inner.width - 20f, contentHeight));
            var y = 0f;
            var turn = actor.Creature.Turn;
            foreach (var group in groups)
            {
                GUI.Label(new Rect(6f, y, inner.width - 30f, 20f), $"<color=#ffd77a><b>{group.Key}</b></color>", _small);
                y += 22f;
                foreach (var spell in group)
                {
                    var row = new Rect(6f, y, inner.width - 32f, rowHeight);
                    var why = spell.WhyNot(encounter, actor, ActionTarget.None);
                    var blocked = !spell.IsSupported || !spell.Option.Usable;
                    var cost = spell.Cost(encounter, actor, ActionTarget.None);
                    var usable = !blocked && cost <= turn.ActionsRemaining && (spell.TargetKind != ActionTargetKind.None || why == null);
                    GUI.enabled = usable;
                    var selected = controller.PendingAction is CastSpellAction pending && pending.Id == spell.Id;
                    var label = $"{CombatController.Pips(cost)}  {spell.Name}{Heightened(spell)}   <color=#c8d2e6><size=11>{Describe(spell)}</size></color>";
                    if (GUI.Toggle(row, selected, label, Left()) != selected)
                    {
                        if (selected)
                        {
                            controller.CancelPendingAction();
                        }
                        else
                        {
                            controller.ChooseAction(spell);
                            _spellsOpen = spell.TargetKind != ActionTargetKind.None && controller.PendingAction != null;
                        }
                    }

                    GUI.enabled = true;
                    if (row.Contains(Event.current.mousePosition))
                    {
                        _spellTip = !spell.IsSupported ? $"{spell.Spell.Name} can't be cast in combat yet (see docs/M4-status.md)." : blocked ? why : Tip(spell);
                    }

                    y += rowHeight + 2f;
                }
            }

            GUI.EndScrollView();
            if (!string.IsNullOrEmpty(_spellTip))
            {
                var size = _small.CalcSize(new GUIContent(_spellTip));
                var tipWidth = Mathf.Min(size.x + 14f, 360f);
                var tipHeight = _small.CalcHeight(new GUIContent(_spellTip), tipWidth - 14f) + 8f;
                var tip = new Rect(area.xMax + 6f, area.y, tipWidth, tipHeight);
                DrawRect(tip, new Color(0.05f, 0.05f, 0.07f, 0.95f));
                GUI.Label(new Rect(tip.x + 7f, tip.y + 4f, tipWidth - 14f, tipHeight), _spellTip, _small);
            }
        }

        private GUIStyle _left;

        private GUIStyle Left()
        {
            if (_left == null)
            {
                _left = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft, richText = true, fontSize = 12, padding = new RectOffset(8, 8, 2, 2) };
            }

            return _left;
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

        private static string Heightened(CastSpellAction spell) => spell.Option.IsHeightened ? $" <size=10>(heightened to {spell.Option.Rank})</size>" : string.Empty;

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
                parts.Add("not in combat yet");
            }

            return string.Join(" · ", parts);
        }

        private static string Tip(CastSpellAction spell)
        {
            var effect = spell.Spell.Effect;
            var numbers = spell.Numbers;
            var lines = new List<string> { $"<b>{spell.Spell.Name}</b>  {CombatController.Pips(spell.Actions)}" };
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

        private static string MapText(Rules.Actions.TurnState turn)
        {
            var penalty = turn.NextAttackPenalty(false);
            var agile = turn.NextAttackPenalty(true);
            return penalty == null ? "0" : $"{penalty.Value} ({agile.Value} agile)";
        }

        private void DrawHoverText()
        {
            if (string.IsNullOrEmpty(controller.HoverText) || (_spellsOpen && !string.IsNullOrEmpty(_spellTip)))
            {
                return;
            }

            var mouse = Event.current.mousePosition;
            var size = _small.CalcSize(new GUIContent(controller.HoverText));
            var rect = new Rect(mouse.x + 18f, mouse.y + 14f, size.x + 14f, size.y + 8f);
            GUI.Box(rect, GUIContent.none);
            GUI.Label(new Rect(rect.x + 7f, rect.y + 4f, size.x, size.y), controller.HoverText, _small);
        }

        // ---- Floating text ----

        private void DrawFloatingText()
        {
            var camera = controller.ViewCamera;
            _floating.RemoveAll(f => Time.time - f.start > floatingSeconds);
            if (camera == null)
            {
                return;
            }

            var stacked = new Dictionary<Combatant, int>();
            foreach (var (text, at, start) in _floating)
            {
                var age = (Time.time - start) / floatingSeconds;
                stacked.TryGetValue(text.Target, out var index);
                stacked[text.Target] = index + 1;
                var screen = camera.WorldToScreenPoint(at);
                if (screen.z < 0f)
                {
                    continue;
                }

                var at2 = Crpg.Unity.Interface.HudLayout.ToGui(screen);
                var y = at2.y - (age * 40f) - (index * 22f);
                var color = ColorFor(text.Kind);
                color.a = 1f - (age * age);
                _floatStyle.normal.textColor = color;
                GUI.Label(new Rect(at2.x - 120f, y - 12f, 240f, 26f), text.Text, _floatStyle);
            }
        }

        private static Color ColorFor(FloatingTextKind kind)
        {
            switch (kind)
            {
                case FloatingTextKind.CriticalHit: return new Color(1f, 0.55f, 0.15f);
                case FloatingTextKind.Hit: return new Color(1f, 0.9f, 0.35f);
                case FloatingTextKind.Miss: return new Color(0.75f, 0.8f, 0.9f);
                case FloatingTextKind.Heal: return new Color(0.45f, 1f, 0.5f);
                default: return Color.white;
            }
        }

        // ---- Log ----

        private void DrawLog(Encounter encounter)
        {
            var width = Mathf.Min(430f, Crpg.Unity.Interface.HudLayout.Width * 0.32f);
            var height = _logOpen ? Mathf.Min(340f, Crpg.Unity.Interface.HudLayout.Height * 0.38f) : 30f;
            var area = Panel(new Rect(Crpg.Unity.Interface.HudLayout.Width - width - 8f, Crpg.Unity.Interface.HudLayout.Height - height - 104f, width, height));
            GUI.Box(area, GUIContent.none);
            if (GUI.Button(new Rect(area.x + 4f, area.y + 4f, 120f, 22f), _logOpen ? "Combat log ▾" : "Combat log ▸"))
            {
                _logOpen = !_logOpen;
            }

            if (!_logOpen)
            {
                return;
            }

            GUI.Label(new Rect(area.x + 130f, area.y + 6f, area.width - 134f, 20f), "Click an entry for the full roll.", _small);
            var entries = encounter.Log.Entries;
            if (entries.Count != _logCount)
            {
                _logCount = entries.Count;
                _logScroll.y = float.MaxValue;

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
            }

            var inner = new Rect(area.x + 4f, area.y + 30f, area.width - 8f, area.height - 34f);
            var contentHeight = 10f;
            foreach (var entry in entries)
            {
                contentHeight += _small.CalcHeight(new GUIContent(entry.Summary), inner.width - 24f) + 6f;
                if (_expanded.Contains(entry))
                {
                    contentHeight += entry.Details.Sum(d => _small.CalcHeight(new GUIContent(d), inner.width - 40f) + 2f);
                }
            }

            _logScroll = GUI.BeginScrollView(inner, _logScroll, new Rect(0f, 0f, inner.width - 20f, Mathf.Max(inner.height, contentHeight)));
            var y = 0f;
            foreach (var entry in entries)
            {
                var summaryHeight = _small.CalcHeight(new GUIContent(entry.Summary), inner.width - 24f);
                if (GUI.Button(new Rect(0f, y, inner.width - 22f, summaryHeight + 4f), (entry.Details.Count > 0 ? (_expanded.Contains(entry) ? "▾ " : "▸ ") : "   ") + entry.Summary, _small))
                {
                    if (!_expanded.Remove(entry))
                    {
                        _expanded.Add(entry);
                    }

                    if (entry == _autoExpanded)
                    {
                        _autoExpanded = null;
                    }
                }

                y += summaryHeight + 6f;
                if (_expanded.Contains(entry))
                {
                    foreach (var detail in entry.Details)
                    {
                        var h = _small.CalcHeight(new GUIContent(detail), inner.width - 40f);
                        GUI.Label(new Rect(16f, y, inner.width - 40f, h), $"<color=#c8d2e6>{detail}</color>", _small);
                        y += h + 2f;
                    }
                }
            }

            GUI.EndScrollView();
        }

        // ---- Result ----

        private void DrawResult(Encounter encounter)
        {
            if (encounter.State == EncounterState.Victory && !_bannerDismissed)
            {
                var area = Panel(new Rect((Crpg.Unity.Interface.HudLayout.Width - 360f) / 2f, Crpg.Unity.Interface.HudLayout.Height * 0.22f, 360f, 150f));
                DrawRect(area, new Color(0.08f, 0.09f, 0.12f, 0.97f));
                GUI.Box(area, GUIContent.none);
                GUI.Label(new Rect(area.x, area.y + 12f, area.width, 50f), "Victory", _banner);
                GUI.Label(new Rect(area.x, area.y + 62f, area.width, 24f), $"Each party member earns {encounter.ExperienceAwarded} XP.", _center);
                if (GUI.Button(new Rect(area.x + 30f, area.y + 100f, 140f, 34f), "Continue"))
                {
                    _bannerDismissed = true;
                }

                if (GUI.Button(new Rect(area.x + 190f, area.y + 100f, 140f, 34f), "Restart test"))
                {
                    controller.Restart();
                }
            }
            else if (encounter.State == EncounterState.Defeat)
            {
                var area = Panel(new Rect((Crpg.Unity.Interface.HudLayout.Width - 360f) / 2f, Crpg.Unity.Interface.HudLayout.Height * 0.22f, 360f, 150f));
                DrawRect(area, new Color(0.08f, 0.09f, 0.12f, 0.97f));
                GUI.Box(area, GUIContent.none);
                GUI.Label(new Rect(area.x, area.y + 12f, area.width, 50f), "<color=#ff6655>Defeat</color>", _banner);
                GUI.Label(new Rect(area.x, area.y + 62f, area.width, 24f), "The whole party is down.", _center);
                if (GUI.Button(new Rect(area.x + 110f, area.y + 100f, 140f, 34f), "Restart"))
                {
                    controller.Restart();
                }
            }
        }

        // ---- Helpers ----

        private void DrawHint(string text)
        {
            GUI.Label(new Rect(10f, Crpg.Unity.Interface.HudLayout.Height - 70f, 700f, 44f), text, _small);
        }

        private Rect Panel(Rect rect)
        {
            if (Event.current.type == EventType.Repaint || Event.current.type == EventType.Layout)
            {
                _panels.Add(rect);
            }

            return rect;
        }

        private static void DrawRect(Rect rect, Color color)
        {
            if (rect.width <= 0f)
            {
                return;
            }

            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void MakeStyles()
        {
            if (_center != null)
            {
                return;
            }

            _center = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true, fontSize = 12, wordWrap = true };
            _center.normal.textColor = Color.white;
            _small = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 12, wordWrap = true, alignment = TextAnchor.UpperLeft };
            _small.normal.textColor = Color.white;
            _floatStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 17, fontStyle = FontStyle.Bold };
            _banner = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 34, fontStyle = FontStyle.Bold, richText = true };
            _banner.normal.textColor = new Color(1f, 0.9f, 0.5f);
        }
    }
}
