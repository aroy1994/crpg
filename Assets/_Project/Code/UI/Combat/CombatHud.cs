using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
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

        private readonly List<(FloatingText text, Vector3 at, float start)> _floating = new List<(FloatingText, Vector3, float)>();
        private readonly List<Rect> _panels = new List<Rect>();
        private readonly HashSet<CombatLogEntry> _expanded = new HashSet<CombatLogEntry>();
        private readonly Dictionary<Combatant, IReadOnlyList<ICombatAction>> _actions = new Dictionary<Combatant, IReadOnlyList<ICombatAction>>();
        private bool _logOpen = true;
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
            controller.IsPointerOverUi = IsOverPanel;
        }

        private void OnDisable()
        {
            if (controller == null)
            {
                return;
            }

            controller.FloatingTextShown -= OnFloatingText;
            controller.CombatStarted -= OnCombatStarted;
        }

        private void OnFloatingText(FloatingText text, Vector3 at) => _floating.Add((text, at, Time.time));

        private void OnCombatStarted()
        {
            _bannerDismissed = false;
            _actions.Clear();
            _expanded.Clear();
            _autoExpanded = null;
        }

        /// <summary>Mouse position from the Input System (origin bottom-left) against panels drawn last frame (origin top-left).</summary>
        private bool IsOverPanel(Vector2 screen)
        {
            var gui = new Vector2(screen.x, Screen.height - screen.y);
            return _panels.Any(r => r.Contains(gui));
        }

        private void OnGUI()
        {
            if (controller == null)
            {
                return;
            }

            if (Event.current.type == EventType.Layout)
            {
                _panels.Clear();
            }

            MakeStyles();
            DrawFloatingText();
            var encounter = controller.Encounter;
            if (encounter == null)
            {
                DrawHint("Combat: walk through the doorway into the north room, or click an enemy, to start a fight.");
                return;
            }

            if (encounter.IsActive)
            {
                DrawTurnOrder(encounter);
                DrawActionBar(encounter);
                DrawHoverText();
            }

            DrawLog(encounter);
            DrawResult(encounter);
        }

        // ---- Turn order ----

        private void DrawTurnOrder(Encounter encounter)
        {
            var order = encounter.OrderForDisplay.ToList();
            var width = Mathf.Min(104f, ((Screen.width - 20f) / Mathf.Max(1, order.Count)) - 6f);
            const float height = 46f;
            var x = (Screen.width - (order.Count * (width + 6f))) / 2f;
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
                GUI.Label(rect, $"<b>{c.Name}</b>\n{status}  ({c.Initiative})", _center);
            }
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
            var area = Panel(new Rect((Screen.width - 760f) / 2f, Screen.height - 100f, 760f, 94f));
            GUI.Box(area, GUIContent.none);
            var pips = new string('◆', turn.ActionsRemaining) + new string('◇', Mathf.Max(0, 3 - turn.ActionsRemaining));
            var reaction = turn.ReactionsRemaining > 0 ? "◆ ready" : "◇ used";
            var who = actor.Side == CombatSide.Party ? "Your turn" : "Enemy turn";
            GUI.Label(new Rect(area.x + 10f, area.y + 2f, area.width - 20f, 28f), $"<b>{who}: {actor.Name}</b>    Actions <size=18>{pips}</size>    Reaction {reaction}    MAP next: {MapText(turn)}", _small);

            if (!controller.IsPlayerTurn)
            {
                GUI.Label(new Rect(area.x + 10f, area.y + 34f, area.width - 20f, 40f), controller.IsBusy ? "Moving…" : "Watching the enemy act…", _small);
                return;
            }

            if (!_actions.TryGetValue(actor, out var actions))
            {
                actions = CombatActions.For(actor);
                _actions[actor] = actions;
            }

            var x = area.x + 8f;
            var y = area.y + 34f;
            foreach (var action in actions)
            {
                var cost = action.Cost(encounter, actor, ActionTarget.None);
                var label = $"{action.Name}\n{CombatController.Pips(cost)}";
                var usable = cost <= turn.ActionsRemaining && (action.TargetKind != ActionTargetKind.None || action.WhyNot(encounter, actor, ActionTarget.None) == null);
                var width = Mathf.Max(78f, _small.CalcSize(new GUIContent(action.Name)).x + 16f);
                if (x + width > area.xMax - 96f)
                {
                    break;
                }

                GUI.enabled = usable;
                var selected = controller.PendingAction == action;
                if (GUI.Toggle(new Rect(x, y, width, 52f), selected, label, GUI.skin.button) != selected)
                {
                    controller.ChooseAction(action);
                }

                GUI.enabled = true;
                x += width + 4f;
            }

            if (GUI.Button(new Rect(area.xMax - 92f, y, 84f, 52f), "End Turn\n(Space)"))
            {
                controller.EndPlayerTurn();
            }
        }

        private static string MapText(Rules.Actions.TurnState turn)
        {
            var penalty = turn.NextAttackPenalty(false);
            var agile = turn.NextAttackPenalty(true);
            return penalty == null ? "0" : $"{penalty.Value} ({agile.Value} agile)";
        }

        private void DrawHoverText()
        {
            if (string.IsNullOrEmpty(controller.HoverText))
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

                var y = Screen.height - screen.y - (age * 40f) - (index * 22f);
                var color = ColorFor(text.Kind);
                color.a = 1f - (age * age);
                _floatStyle.normal.textColor = color;
                GUI.Label(new Rect(screen.x - 120f, y - 12f, 240f, 26f), text.Text, _floatStyle);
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
            var width = Mathf.Min(430f, Screen.width * 0.32f);
            var height = _logOpen ? Mathf.Min(340f, Screen.height * 0.38f) : 30f;
            var area = Panel(new Rect(Screen.width - width - 8f, Screen.height - height - 104f, width, height));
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
                var newest = entries.LastOrDefault(e => e.Details.Count > 0);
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
                var area = Panel(new Rect((Screen.width - 360f) / 2f, Screen.height * 0.22f, 360f, 150f));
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
                var area = Panel(new Rect((Screen.width - 360f) / 2f, Screen.height * 0.22f, 360f, 150f));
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
            GUI.Label(new Rect(10f, Screen.height - 52f, 700f, 24f), text, _small);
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
