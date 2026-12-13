using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Exploration;
using Crpg.Unity.Exploration;
using Crpg.Unity.Interface;
using UnityEngine;

namespace Crpg.UI.Exploration
{
    /// <summary>
    /// Out-of-combat exploration HUD (M7): the area and light indicator with the Rest button, each member's exploration
    /// activity (click to change), the panel for a clicked lock, trap or secret door, and the latest exploration lines.
    /// </summary>
    public sealed class ExplorationHud : MonoBehaviour
    {
        [SerializeField]
        private ExplorationController controller;

        private readonly List<Rect> _panels = new List<Rect>();
        private GUIStyle _box;
        private GUIStyle _label;
        private GUIStyle _title;
        private GUIStyle _name;
        private GUIStyle _button;

        private void OnEnable() => UiPointer.Register(IsOverPanel);

        private void OnDisable() => UiPointer.Unregister(IsOverPanel);

        private void Awake()
        {
            if (controller == null)
            {
                controller = FindAnyObjectByType<ExplorationController>();
            }
        }

        private bool IsOverPanel(Vector2 screen)
        {
            var gui = HudLayout.ToGui(screen);
            return _panels.Any(r => r.Contains(gui));
        }

        private Crpg.UI.Party.PartyScreens _screens;

        private void OnGUI()
        {
            if (UiPointer.IsMenuOpen() || HudLayout.HudHidden || controller == null || controller.Combat == null || controller.Combat.InCombat)
            {
                _panels.Clear();
                return;
            }

            HudLayout.BeginGui();
            if (Event.current.type == EventType.Layout)
            {
                _panels.Clear();
            }

            MakeStyles();
            if (_screens == null)
            {
                _screens = FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            }

            // V-3: the area panel sits where the inventory's header is; hide it while the inventory is open.
            if (_screens == null || !_screens.InventoryOpen)
            {
                DrawStatus();
            }

            if (_screens == null || !_screens.LeftWindowOpen)
            {
                DrawActivities();
            }

            DrawSelected();
            DrawRecent();
        }

        private void DrawStatus()
        {
            // U-1: the rest note goes under the button at full width, and the panel grows to fit it (it used to sit
            // beside the button and spill out of the panel when it ran to three lines).
            var area = controller.CurrentArea;
            var why = controller.WhyCantRest;
            var restNote = why ?? (area != null && area.RestInterruptChance > 0 ? "Rest may be interrupted here." : "Safe to rest.");
            var noteHeight = _label.CalcHeight(new GUIContent(restNote), 270f);
            var rect = Panel(new Rect(HudLayout.Width - 300f, 56f, 290f, 92f + noteHeight));
            GUI.Box(rect, GUIContent.none, _box);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 6f, 270f, 22f), area != null ? area.Name : "Unknown place", _title);
            var light = controller.PlaceLight;
            var color = light == LightLevel.Bright ? "#ffe9a8" : light == LightLevel.Dim ? "#b9a77a" : "#7f8aa6";
            var readout = controller.LightReadout;
            var cut = readout.IndexOf(" · ", System.StringComparison.Ordinal);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 30f, 270f, 22f), $"<color={color}>● {readout.Substring(0, cut)}</color>{readout.Substring(cut)}", _label);

            GUI.enabled = why == null;
            if (GUI.Button(new Rect(rect.x + 10f, rect.y + 56f, 120f, 28f), "Rest 8 hours", _button))
            {
                controller.Rest();
            }

            GUI.enabled = true;
            GUI.Label(new Rect(rect.x + 10f, rect.y + 88f, 270f, noteHeight), restNote, _label);
        }

        private void DrawActivities()
        {
            var party = controller.Party;
            if (party == null)
            {
                return;
            }

            var rect = Panel(new Rect(10f, 84f, 300f, 34f + (party.Members.Count * 26f)));
            GUI.Box(rect, GUIContent.none, _box);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 4f, 240f, 22f), "Exploration (click to change)", _title);
            var y = rect.y + 28f;
            foreach (var member in party.Members)
            {
                // U-1: one line per member (a long name used to wrap onto the next row): the short name, clipped.
                GUI.Label(new Rect(rect.x + 10f, y, 126f, 24f), new GUIContent(ShortName(member), member.Name), _name);
                if (GUI.Button(new Rect(rect.x + 140f, y, 150f, 22f), ExplorationActivities.Name(member.Activity), _button))
                {
                    var choices = ExplorationActivities.Available(member).ToList();
                    var next = (choices.IndexOf(member.Activity) + 1) % choices.Count;
                    member.Activity = choices[next];
                }

                y += 26f;
            }
        }

        private static string ShortName(Crpg.Game.Party.PartyMember member)
        {
            var space = member.Name.IndexOf(' ');
            return space > 0 ? member.Name.Substring(0, space) : member.Name;
        }

        private void DrawSelected()
        {
            var target = controller.Selected;
            if (target == null)
            {
                return;
            }

            var options = controller.Options(target);
            var status = controller.Status(target);
            var height = 40f + (options.Count * 30f) + (string.IsNullOrEmpty(status) ? 0f : 22f);
            var rect = Panel(new Rect((HudLayout.Width - 380f) / 2f, HudLayout.Height - height - 150f, 380f, height));
            GUI.Box(rect, GUIContent.none, _box);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 6f, 300f, 22f), target.DisplayName, _title);
            if (GUI.Button(new Rect(rect.xMax - 30f, rect.y + 6f, 22f, 22f), "×", _button))
            {
                controller.ClearSelection();
                return;
            }

            var y = rect.y + 32f;
            if (!string.IsNullOrEmpty(status))
            {
                GUI.Label(new Rect(rect.x + 10f, y, 360f, 22f), status, _label);
                y += 22f;
            }

            foreach (var (label, act) in options)
            {
                GUI.enabled = act != null;
                if (GUI.Button(new Rect(rect.x + 10f, y, 360f, 26f), label, _button))
                {
                    act();
                }

                GUI.enabled = true;
                y += 30f;
            }
        }

        private void DrawRecent()
        {
            var lines = controller.Recent;
            if (lines.Count == 0)
            {
                return;
            }

            var rect = new Rect(HudLayout.Width - 470f, HudLayout.Height - 30f - (lines.Count * 20f), 460f, 20f + (lines.Count * 20f));
            GUI.Box(rect, GUIContent.none, _box);
            for (var i = 0; i < lines.Count; i++)
            {
                GUI.Label(new Rect(rect.x + 8f, rect.y + 6f + (i * 20f), 450f, 20f), lines[i], _label);
            }
        }

        private Rect Panel(Rect rect)
        {
            if (Event.current.type == EventType.Repaint || Event.current.type == EventType.Layout)
            {
                _panels.Add(rect);
            }

            return rect;
        }

        private void MakeStyles()
        {
            if (_box != null)
            {
                return;
            }

            var background = new Texture2D(1, 1);
            background.SetPixel(0, 0, new Color(0.08f, 0.07f, 0.06f, 0.82f));
            background.Apply();
            _box = new GUIStyle(GUI.skin.box) { normal = { background = background } };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, wordWrap = true, normal = { textColor = new Color(0.9f, 0.87f, 0.8f) } };
            _title = new GUIStyle(_label) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = false };
            _name = new GUIStyle(_label) { wordWrap = false, clipping = TextClipping.Clip };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 13 };
        }
    }
}
