using System.Linq;
using System.Text;
using Crpg.Game.Exploration;
using Crpg.UI.Common;
using Crpg.UI.Party;
using Crpg.Unity.Exploration;
using Crpg.Unity.Interface;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Exploration
{
    /// <summary>
    /// Out-of-combat exploration HUD (M7): the area and light indicator with the Rest button, each member's exploration
    /// activity (click to change), the panel for a clicked lock, trap or secret door, and the latest exploration lines.
    /// X-5 (V-3): UI Toolkit in the painted skin (it was IMGUI with the system font). Its panels live in the party
    /// screens' root, so they scale with the UI Scale option and block clicks to the world like every other panel.
    /// </summary>
    public sealed class ExplorationHud : MonoBehaviour
    {
        [SerializeField]
        private ExplorationController controller;

        private PartyScreens _screens;
        private VisualElement _status;
        private VisualElement _activities;
        private VisualElement _selected;
        private VisualElement _recent;
        private string _shown;

        // Z-4 (R5-20): a rest fades to black, shows "Eight hours pass." and fades back in.
        private readonly RestFade _fade = new RestFade();
        private VisualElement _veil;
        private Label _veilLine;

        /// <summary>The rest's fade (tests look at it).</summary>
        public RestFade Fade => _fade;

        /// <summary>The panels' root (tests look inside it).</summary>
        public VisualElement Root { get; private set; }

        /// <summary>H-5: the area panel at the top right (tests check the hint stays clear of it).</summary>
        public VisualElement AreaPanel => _status;

        private void Awake()
        {
            if (controller == null)
            {
                controller = FindAnyObjectByType<ExplorationController>();
            }
        }

        private void OnDisable()
        {
            _veil?.RemoveFromHierarchy();
            _veil = null;
            Root?.RemoveFromHierarchy();
            Root = null;
            _shown = null;
        }

        private void Update()
        {
            if (!Attach())
            {
                return;
            }

            TickFade();
            var hidden = UiPointer.IsMenuOpen() || HudLayout.HudHidden || controller == null || controller.Combat == null || controller.Combat.InCombat;
            Root.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
            if (controller == null)
            {
                return;
            }

            // Rebuilt only when something it shows has changed (kept up to date while hidden, so it's right on showing).
            var now = Signature();
            if (now == _shown)
            {
                return;
            }

            _shown = now;
            BuildStatus();
            BuildActivities();
            BuildSelected();
            BuildRecent();
        }

        private bool Attach()
        {
            if (Root != null)
            {
                return true;
            }

            _screens = _screens != null ? _screens : FindAnyObjectByType<PartyScreens>();
            var host = _screens != null && _screens.Toolbar != null ? _screens.Toolbar.parent : null;
            if (host == null)
            {
                return false;
            }

            Root = UiKit.Box("explore-hud");
            Root.pickingMode = PickingMode.Ignore;
            _status = Panel("explore-status");
            _activities = Panel("explore-activities");
            _selected = Panel("explore-selected");
            _recent = Panel("explore-recent");
            _recent.pickingMode = PickingMode.Ignore;
            host.Add(Root);
            _screens.Hints?.Avoid(_status); // H-5: a hint never covers the area panel
            return true;
        }

        private VisualElement Panel(string className)
        {
            var panel = UiFrame.Apply(UiKit.Box("explore-panel"), UiFrame.Dark); // QB-8
            panel.AddToClassList(className);
            Root.Add(panel);
            return panel;
        }

        private string Signature()
        {
            var text = new StringBuilder();
            var area = controller.CurrentArea;
            text.Append(area?.Name).Append('|').Append(controller.LightReadout).Append('|').Append(controller.WhyCantRest).Append('|');
            text.Append(_screens.InventoryOpen).Append(_screens.LeftWindowOpen).Append('|').Append(Crpg.Game.Sneaking.SneakMode.On).Append('|');
            if (controller.Party != null)
            {
                foreach (var member in controller.Party.Members)
                {
                    text.Append(member.Name).Append(member.Activity).Append(',');
                }
            }

            var target = controller.Selected;
            if (target != null)
            {
                text.Append('|').Append(target.DisplayName).Append(controller.Status(target));
                foreach (var (label, act) in controller.Options(target))
                {
                    text.Append(label).Append(act != null);
                }
            }

            text.Append('|').Append(string.Join("/", controller.Recent));
            return text.ToString();
        }

        private void BuildStatus()
        {
            _status.Clear();
            // V-3: the area panel sits where the inventory's header is; hide it while the inventory is open.
            _status.style.display = _screens.InventoryOpen ? DisplayStyle.None : DisplayStyle.Flex;
            var area = controller.CurrentArea;
            var why = controller.WhyCantRest;
            _status.Add(UiKit.Label(area != null ? area.Name : "Unknown place", "explore-title"));
            var light = controller.PlaceLight;
            var color = light == LightLevel.Bright ? "#ffe9a8" : light == LightLevel.Dim ? "#b9a77a" : "#7f8aa6";
            var readout = controller.LightReadout;
            var cut = readout.IndexOf(" · ", System.StringComparison.Ordinal);
            var lightLine = cut >= 0 ? $"<color={color}>● {readout.Substring(0, cut)}</color>{readout.Substring(cut)}" : readout;
            var lightLabel = UiKit.Label(lightLine, "explore-text");
            lightLabel.enableRichText = true;
            _status.Add(lightLabel);
            var rest = UiKit.Button("Rest 8 hours", BeginRest, "explore-button");
            rest.SetEnabled(why == null);
            _status.Add(rest);
            // GG-1: sneaking out of a fight (also the Sneak key).
            _status.Add(UiKit.Button(Crpg.Game.Sneaking.SneakMode.On ? "Stop sneaking" : "Sneak", controller.ToggleSneak, "explore-button"));
            var note = why ?? (area != null && area.RestInterruptChance > 0 ? "Rest may be interrupted here." : "Safe to rest.");
            _status.Add(UiKit.Label(note, "explore-text"));
        }

        /// <summary>
        /// Z-4 (R5-20): the Rest button. The screen goes black first, the party rests while nothing can be seen (the
        /// clock jumps, the light changes), then the line holds and the screen comes back.
        /// </summary>
        public void BeginRest()
        {
            if (controller == null)
            {
                return;
            }

            // Not allowed here: say why at once, with no fade.
            if (controller.WhyCantRest != null || Root == null)
            {
                controller.Rest();
                return;
            }

            if (_fade.IsRunning)
            {
                return;
            }

            // FF-12: the camp scene first (the fire, the meal, the watch, a talk); it calls back here when the party sleeps.
            var camp = Crpg.Unity.World.CampSceneDirector.Instance
                ?? new GameObject("Camp Scene").AddComponent<Crpg.Unity.World.CampSceneDirector>();
            if (Crpg.Game.World.CampScene.Current == null && camp.Begin(BeginRest))
            {
                return;
            }

            if (!_fade.Begin())
            {
                Crpg.Game.World.CampScene.End();
                return;
            }

            _veil = new VisualElement { name = "rest-veil" };
            // Only a picture: it never takes a click (the menus and the world behind it keep working).
            _veil.pickingMode = PickingMode.Ignore;
            _veil.style.position = Position.Absolute;
            _veil.style.left = 0;
            _veil.style.top = 0;
            _veil.style.right = 0;
            _veil.style.bottom = 0;
            _veil.style.alignItems = Align.Center;
            _veil.style.justifyContent = Justify.Center;
            _veilLine = UiKit.Label(string.Empty, "screen-title");
            _veilLine.pickingMode = PickingMode.Ignore;
            _veilLine.style.flexGrow = 0;
            _veilLine.style.unityTextAlign = TextAnchor.MiddleCenter;
            _veil.Add(_veilLine);
            Root.parent.Add(_veil);
            DrawFade();
        }

        private void TickFade()
        {
            if (!_fade.IsRunning)
            {
                return;
            }

            if (_fade.Tick(Time.unscaledDeltaTime))
            {
                var outcome = controller != null ? controller.Rest() : null;
                _fade.Rested(Resting.PassedMessage(outcome));
            }

            DrawFade();
            if (!_fade.IsRunning)
            {
                _veil?.RemoveFromHierarchy();
                _veil = null;
            }
        }

        private void DrawFade()
        {
            if (_veil != null)
            {
                _veil.style.backgroundColor = new Color(0f, 0f, 0f, _fade.Darkness);
                _veilLine.text = _fade.Message;
            }
        }

        private void BuildActivities()
        {
            _activities.Clear();
            var party = controller.Party;
            _activities.style.display = party == null || _screens.LeftWindowOpen ? DisplayStyle.None : DisplayStyle.Flex;
            if (party == null)
            {
                return;
            }

            _activities.Add(UiKit.Label("Exploration (click to change)", "explore-title"));
            foreach (var member in party.Members)
            {
                var who = UiKit.Label(ShortName(member), "explore-name");
                _screens.Tip?.Attach(who, () => member.Name); // QB-13: the full name on hover (tooltip only shows in the Editor)
                var button = UiKit.Button(ExplorationActivities.Name(member.Activity), () =>
                {
                    var choices = ExplorationActivities.Available(member).ToList();
                    var next = (choices.IndexOf(member.Activity) + 1) % choices.Count;
                    member.Activity = choices[next];
                }, "explore-button", "explore-activity");
                var row = UiKit.Row(who, button);
                row.AddToClassList("explore-row");
                _activities.Add(row);
            }
        }

        private static string ShortName(Crpg.Game.Party.PartyMember member)
        {
            var space = member.Name.IndexOf(' ');
            return space > 0 ? member.Name.Substring(0, space) : member.Name;
        }

        private void BuildSelected()
        {
            _selected.Clear();
            var target = controller.Selected;
            _selected.style.display = target == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (target == null)
            {
                return;
            }

            var close = UiKit.Button("×", () => controller.ClearSelection(), "explore-button", "explore-close");
            var title = UiKit.Label(target.DisplayName, "explore-title");
            title.style.flexGrow = 1;
            var head = UiKit.Row(title, close);
            head.AddToClassList("explore-row");
            _selected.Add(head);
            var status = controller.Status(target);
            if (!string.IsNullOrEmpty(status))
            {
                _selected.Add(UiKit.Label(status, "explore-text"));
            }

            foreach (var (label, act) in controller.Options(target))
            {
                var option = UiKit.Button(label, () => act?.Invoke(), "explore-button", "explore-option");
                option.SetEnabled(act != null);
                _selected.Add(option);
            }
        }

        private void BuildRecent()
        {
            _recent.Clear();
            var lines = controller.Recent;
            _recent.style.display = lines.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            foreach (var line in lines)
            {
                var label = UiKit.Label(line, "explore-text");
                label.enableRichText = true;
                label.pickingMode = PickingMode.Ignore;
                _recent.Add(label);
            }
        }
    }
}
