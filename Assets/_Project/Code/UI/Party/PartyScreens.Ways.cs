using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Travel;
using Crpg.UI.Common;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    /// <summary>
    /// PT-3 (playtest #8): making the ways in and out findable. A Travel button stands over a way out while the party
    /// is at it (or the pointer has just been on it) and does what Shift-click does; the door under the pointer
    /// brightens with the door cursor; and the first door and the first way out the party comes near show their tips.
    /// </summary>
    public sealed partial class PartyScreens
    {
        /// <summary>How long (seconds) the Travel button stays after the pointer leaves the way out, to be reached.</summary>
        public const float TravelButtonLingerSeconds = 2.5f;

        private const float WayScanSeconds = 1f;

        private readonly List<Interactable> _ways = new List<Interactable>();
        private float _nextWayScan;
        private Button _travelButton;
        private Interactable _travelFor;
        private Interactable _lastHoveredExit;
        private float _hoveredExitUntil;
        private bool _pointerOnTravel;
        private bool _doorTipRaised;
        private bool _exitTipRaised;

        /// <summary>The Travel button beside a way out (tests read and click it).</summary>
        public Button TravelButton => _travelButton;

        /// <summary>The way out the Travel button is showing for, or null while it's hidden.</summary>
        public Interactable TravelButtonFor => _travelButton != null && _travelButton.style.display == DisplayStyle.Flex ? _travelFor : null;

        /// <summary>Called from Hover: lights a door under the pointer, remembers a way out, and raises the first-time tips.</summary>
        private void HoverWay(Interactable hovered)
        {
            DoorHighlight.Set(hovered);
            if (hovered == null)
            {
                return;
            }

            if (hovered.IsDoorway)
            {
                RaiseOnce(ref _doorTipRaised, Crpg.Data.HintData.NearDoor);
            }
            else if (hovered.Kind == InteractableKind.Exit)
            {
                _lastHoveredExit = hovered;
                _hoveredExitUntil = Time.unscaledTime + TravelButtonLingerSeconds;
                RaiseOnce(ref _exitTipRaised, Crpg.Data.HintData.NearExit);
            }
        }

        /// <summary>Called every frame out of conversations: places or hides the Travel button, and the nearness tips.</summary>
        private void TickWays()
        {
            var leader = Mover != null ? Mover.Leader : null;
            if (Time.unscaledTime >= _nextWayScan)
            {
                _nextWayScan = Time.unscaledTime + WayScanSeconds;
                _ways.Clear();
                _ways.AddRange(Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                    .Where(i => i.Kind == InteractableKind.Exit || i.Kind == InteractableKind.Door));
                if (leader != null && !InCombat)
                {
                    NearnessTips(leader.transform.position);
                }
            }

            Interactable show = null;
            if (!InCombat && !Crpg.Unity.Interface.HudLayout.HudHidden && !(AreaMap != null && AreaMap.IsOpen) && viewCamera != null)
            {
                if (_lastHoveredExit != null && _lastHoveredExit.isActiveAndEnabled && (Time.unscaledTime < _hoveredExitUntil || _pointerOnTravel))
                {
                    show = _lastHoveredExit;
                }
                else if (leader != null)
                {
                    show = NearestExit(leader.transform.position, WayLabels.TravelButtonMeters);
                }
            }

            PlaceTravelButton(show);
        }

        private void NearnessTips(Vector3 at)
        {
            if (_doorTipRaised && _exitTipRaised)
            {
                return;
            }

            // After the "getting around" tip, so a new game opens on how to walk, not on a door.
            if (!Crpg.Unity.Settings.OptionsService.Hints.Seen().Any(h => h.Trigger == Crpg.Data.HintData.Exploring))
            {
                return;
            }

            foreach (var way in _ways.Where(w => w != null && Flat(w.transform.position, at) <= WayLabels.TipMeters))
            {
                if (way.IsDoorway && !(way.GetComponent<HomeDoor>() is HomeDoor home && home.LeadsOut))
                {
                    RaiseOnce(ref _doorTipRaised, Crpg.Data.HintData.NearDoor);
                }
                else if (way.Kind == InteractableKind.Exit && !way.IsDoorway)
                {
                    RaiseOnce(ref _exitTipRaised, Crpg.Data.HintData.NearExit);
                }
            }
        }

        /// <summary>The nearest way to another area (not a door) within reach of the leader, or null.</summary>
        private Interactable NearestExit(Vector3 at, float reach) =>
            _ways.Where(w => w != null && w.isActiveAndEnabled && w.Kind == InteractableKind.Exit && !w.IsDoorway && Flat(w.transform.position, at) <= reach)
                .OrderBy(w => Flat(w.transform.position, at))
                .FirstOrDefault();

        private void PlaceTravelButton(Interactable exit)
        {
            if (exit == null || _root?.panel == null || Crpg.Unity.Session.TravelService.WhyNotLeave() != null)
            {
                HideTravelButton();
                return;
            }

            var top = TopOf(exit);
            var screen = viewCamera.WorldToScreenPoint(top);
            if (screen.z <= 0f || screen.x < 0f || screen.x > Screen.width || screen.y < 0f || screen.y > Screen.height)
            {
                HideTravelButton();
                return;
            }

            if (_travelButton == null)
            {
                _travelButton = UiKit.Button(WayLabels.TravelButton, TravelFromWay, "way-travel");
                _travelButton.RegisterCallback<PointerEnterEvent>(_ => _pointerOnTravel = true);
                _travelButton.RegisterCallback<PointerLeaveEvent>(_ => _pointerOnTravel = false);
                _root.Add(_travelButton);
            }

            _travelFor = exit;
            var panel = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(screen.x, Screen.height - screen.y));
            var local = _root.WorldToLocal(panel);
            _travelButton.style.left = local.x - 40f;
            _travelButton.style.top = Mathf.Max(0f, local.y - 44f);
            _travelButton.style.display = DisplayStyle.Flex;
        }

        private void HideTravelButton()
        {
            if (_travelButton != null)
            {
                _travelButton.style.display = DisplayStyle.None;
            }

            _pointerOnTravel = false;
        }

        /// <summary>The Travel button (tests call it too): the same as Shift-clicking the way out (the travel map), with the same checks first.</summary>
        public void TravelFromWay()
        {
            var why = Crpg.Unity.Session.TravelService.WhyNotLeave();
            if (why != null)
            {
                _notes?.ShowText(why, Time.unscaledTime, 3f);
                return;
            }

            HideTravelButton();
            AreaMap.OpenTravel();
        }

        /// <summary>Each tip is raised once a scene: the hint list shows it the first time ever and ignores it after.</summary>
        private static void RaiseOnce(ref bool raised, string trigger)
        {
            if (!raised)
            {
                raised = true;
                Crpg.Game.Story.HintEvents.Raise(trigger);
            }
        }

        private static Vector3 TopOf(Interactable way)
        {
            var collider = way.GetComponent<Collider>();
            var bounds = collider != null ? collider.bounds : new Bounds(way.transform.position, Vector3.one);
            return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        }

        private static float Flat(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
