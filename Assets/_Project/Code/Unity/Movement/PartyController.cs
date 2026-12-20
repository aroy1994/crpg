using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Crpg.Unity.Movement
{
    /// <summary>
    /// Turns mouse and keyboard input into party orders. The rules (who's selected, formation slots, feet) live
    /// in plain C# in Crpg.Game.Movement; this class only reads input, asks those classes, and moves agents.
    /// </summary>
    public sealed class PartyController : MonoBehaviour
    {
        [Header("Party")]
        [SerializeField, Tooltip("Party members in slot order: the main character first.")]
        private PartyMember[] members = new PartyMember[0];

        [SerializeField] private Camera viewCamera;
        [SerializeField] private IsometricCameraRig cameraRig;

        [SerializeField, Tooltip("Shown where the party was sent.")]
        private GameObject destinationMarker;

        [Header("Movement")]
        [SerializeField, Tooltip("How many feet one Unity unit stands for. PF2e distances are in feet.")]
        private float feetPerUnit = FeetConversion.DefaultFeetPerUnit;

        [SerializeField, Tooltip("Distance between members in a formation, in Unity units.")]
        private float formationSpacing = 1.5f;

        [SerializeField, Tooltip("How far a follower may drift from its place behind the leader before it moves again.")]
        private float followSlack = 0.75f;

        [SerializeField, Tooltip("Seconds between follower updates.")]
        private float followInterval = 0.2f;

        [Header("Selection")]
        [SerializeField, Tooltip("Mouse movement in pixels before a left-button press becomes a selection box.")]
        private float dragThreshold = 8f;

        /// <summary>Playtest #10: the left-button press the world owns (press-time UI check, dropped while a panel holds the world).</summary>
        public WorldPress Press => _press ??= new WorldPress(dragThreshold);

        private PartySelection _selection;
        private FeetConversion _feet;
        private readonly List<PartyMember> _lastOrdered = new List<PartyMember>();
        private WorldPress _press;
        private float _nextFollowUpdate;
        private GUIStyle _readoutStyle;

        public IReadOnlyList<PartyMember> Members => members;

        public PartySelection Selection => _selection ??= new PartySelection(Mathf.Max(1, members.Length));

        public FeetConversion Feet => _feet ??= new FeetConversion(feetPerUnit);

        public PartyMember Leader => members.Length > 0 ? members[PartySelection.LeaderSlot] : null;

        public PartyMember Primary => Selection.Primary is int slot ? members[slot] : null;

        /// <summary>Raised when the player clicks an enemy out of combat (an attack starts the fight).</summary>
        public event System.Action<Combat.CombatantView> EnemyClicked;

        /// <summary>P-1 (fix 5): a move order nobody could carry out (the screen point of the click, for a "can't go there" cue).</summary>
        public event System.Action<Vector2> MoveRefused;

        private void Start()
        {
            if (members.Length > 0 && members[0] != null && members[0].GetComponent<Story.MarkIndicator>() == null)
            {
                // Slot 0 is the main character, the one who carries the Mark.
                members[0].gameObject.AddComponent<Story.MarkIndicator>();
            }

            RefreshSelection();
            if (cameraRig != null && Leader != null)
            {
                cameraRig.LookAt(Leader.transform.position);
            }

            if (destinationMarker != null)
            {
                destinationMarker.SetActive(false);
            }

            // A loaded save puts everyone back where they stood.
            var saved = Session.GameSession.TakePendingScene();
            if (saved != null)
            {
                Session.SaveService.ApplyScene(saved, this, cameraRig);
            }
            else
            {
                var spawnId = Session.GameSession.TakePendingSpawn();
                PlaceAtSpawn(spawnId);
                // PT-2 (item 8): arriving through a way in, the party walks in (or wakes) rather than standing there.
                var spawn = FindSpawn(spawnId);
                if (spawn != null)
                {
                    Session.SceneTransition.Arrive(this, spawn);
                }
            }
        }

        private static World.SpawnPoint FindSpawn(string spawnId) => string.IsNullOrEmpty(spawnId)
            ? null
            : FindObjectsByType<World.SpawnPoint>(FindObjectsInactive.Exclude).FirstOrDefault(s => s.Id == spawnId);

        /// <summary>
        /// M8a: arriving through an exit, the party stands around the spawn point with that id, facing its way.
        /// </summary>
        public void PlaceAtSpawn(string spawnId)
        {
            if (string.IsNullOrEmpty(spawnId))
            {
                return;
            }

            var spawn = FindObjectsByType<World.SpawnPoint>(FindObjectsInactive.Exclude).FirstOrDefault(s => s.Id == spawnId);
            if (spawn == null)
            {
                Debug.LogWarning($"No spawn point \"{spawnId}\" in this scene.");
                return;
            }

            var right = spawn.transform.right;
            var back = -spawn.transform.forward;
            for (var i = 0; i < members.Length; i++)
            {
                var offset = (right * ((i % 2 == 0 ? -0.6f : 0.6f))) + (back * (0.9f * (i / 2)));
                var spot = spawn.transform.position + offset;
                if (UnityEngine.AI.NavMesh.SamplePosition(spot, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    spot = hit.position;
                }

                members[i].Agent.Warp(spot);
                members[i].transform.rotation = spawn.transform.rotation;
            }

            if (cameraRig != null)
            {
                cameraRig.LookAt(spawn.transform.position);
            }
        }

        /// <summary>Combat turns this controller off; the move marker shouldn't linger over the fight.</summary>
        private void OnDisable()
        {
            if (destinationMarker != null)
            {
                destinationMarker.SetActive(false);
            }

            if (_refusedMarker != null)
            {
                _refusedMarker.SetActive(false);
            }
        }

        private void Update()
        {
            if (Interface.UiPointer.IsMenuOpen() || Session.SceneTransition.Busy)
            {
                // PT-2: no new orders while the hero goes through a door to another scene.
                // Playtest #10: and a press already under way is dropped, so it can't turn into a selection box when
                // the conversation or menu that opened during it closes.
                Press.Cancel();
                return;
            }

            HandleNumberKeys();
            HandleMouse();
            UpdateFollowers();
            UpdateMarker();
        }

        /// <summary>
        /// Sends the selection to a point. The leader alone brings the rest along behind; a group spreads into a
        /// formation facing the way it's travelling. Public so tests (and later, scripted scenes) can give orders.
        /// </summary>
        public bool OrderMove(Vector3 point)
        {
            _lastOrdered.Clear();
            var selected = Selection.Selected.Select(s => members[s]).ToList();

            if (Selection.IsOnlyLeader)
            {
                if (Leader.MoveTo(point))
                {
                    _lastOrdered.Add(Leader);
                }

                foreach (var member in members.Where(m => m != Leader))
                {
                    member.IsFollowingLeader = true;
                }

                _nextFollowUpdate = 0f;
            }
            else
            {
                var centre = Average(selected.Select(m => m.transform.position));
                var heading = new GroundPoint(point.x - centre.x, point.z - centre.z);
                var places = Formation.Place(new GroundPoint(point.x, point.z), heading, selected.Count, formationSpacing);
                for (var i = 0; i < selected.Count; i++)
                {
                    selected[i].IsFollowingLeader = false;
                    if (selected[i].MoveTo(new Vector3(places[i].X, point.y, places[i].Z)))
                    {
                        _lastOrdered.Add(selected[i]);
                    }
                }
            }

            if (destinationMarker != null && _lastOrdered.Count > 0)
            {
                destinationMarker.transform.position = point + (Vector3.up * 0.03f);
                destinationMarker.SetActive(true);
            }

            return _lastOrdered.Count > 0;
        }

        private void HandleNumberKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            var keys = new[] { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6 };
            for (var slot = 0; slot < members.Length && slot < keys.Length; slot++)
            {
                if (keyboard[keys[slot]].wasPressedThisFrame)
                {
                    if (ShiftHeld())
                    {
                        Selection.Toggle(slot);
                    }
                    else
                    {
                        Selection.SelectOnly(slot);
                    }

                    RefreshSelection();
                }
            }
        }

        private void HandleMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null || viewCamera == null)
            {
                return;
            }

            var position = mouse.position.ReadValue();

            // Clicks on UI panels (sheet, inventory, a dialogue option) aren't orders. Playtest #10: the check is made
            // when the button goes down, so a press that starts on a panel never becomes a click or a selection box,
            // wherever it is let go.
            var overUi = Crpg.Unity.Interface.UiPointer.IsOver(position);
            var result = Press.Tick(false, overUi, mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame, position.x, position.y);
            if (result == WorldPressResult.BoxSelect)
            {
                SelectInBox(ScreenRect(new Vector2(Press.StartX, Press.StartY), position));
            }
            else if (result == WorldPressResult.Click)
            {
                Click(position, moveIfGround: true);
            }

            if (mouse.rightButton.wasPressedThisFrame && !overUi)
            {
                Click(position, moveIfGround: true, selectIfMember: false);
            }
        }

        private void Click(Vector2 screenPosition, bool moveIfGround, bool selectIfMember = true)
        {
            var ray = viewCamera.ScreenPointToRay(screenPosition);
            if (!World.WorldPick.Raycast(ray, out var hit))
            {
                return;
            }

            // Things to use (a door, a person, the ladder) answer the click themselves, from the party screens.
            if (hit.collider.GetComponentInParent<World.Interactable>() != null)
            {
                return;
            }

            var creature = hit.collider.GetComponentInParent<Combat.CombatantView>();
            if (creature != null && creature.Side == Crpg.Game.Combat.CombatSide.Enemies)
            {
                EnemyClicked?.Invoke(creature);
                return;
            }

            var member = hit.collider.GetComponentInParent<PartyMember>();
            if (member != null)
            {
                if (selectIfMember)
                {
                    if (ShiftHeld())
                    {
                        Selection.Toggle(member.Slot);
                    }
                    else
                    {
                        Selection.SelectOnly(member.Slot);
                    }

                    RefreshSelection();
                }

                return;
            }

            if (moveIfGround && !OrderMove(hit.point))
            {
                ShowRefused(hit.point);
                MoveRefused?.Invoke(screenPosition);
            }
        }

        // ---- Z-1 (R5-9): the "can't reach" marker ----

        /// <summary>Seconds the red marker stays where a refused click landed.</summary>
        public const float RefusedSeconds = 1.2f;

        public static readonly Color RefusedColor = new Color(0.9f, 0.25f, 0.2f, 1f);

        private GameObject _refusedMarker;
        private float _refusedUntil;

        /// <summary>The red marker, while it's showing (null otherwise). For tests.</summary>
        public GameObject RefusedMarker => _refusedMarker != null && _refusedMarker.activeSelf ? _refusedMarker : null;

        /// <summary>The marker where the party was sent, while it's showing (null otherwise). For tests.</summary>
        public GameObject MoveMarker => destinationMarker != null && destinationMarker.activeSelf ? destinationMarker : null;

        private void ShowRefused(Vector3 point)
        {
            if (destinationMarker == null)
            {
                return;
            }

            if (_refusedMarker == null)
            {
                // A red, smaller copy of the move marker, so it uses a material the build already has.
                _refusedMarker = Instantiate(destinationMarker, destinationMarker.transform.parent);
                _refusedMarker.name = "Can't Reach Marker";
                _refusedMarker.transform.localScale = destinationMarker.transform.localScale * 0.7f;
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", RefusedColor);
                block.SetColor("_Color", RefusedColor);
                foreach (var renderer in _refusedMarker.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.SetPropertyBlock(block);
                }
            }

            _refusedMarker.transform.position = point + (Vector3.up * 0.04f);
            _refusedMarker.SetActive(true);
            _refusedUntil = Time.unscaledTime + RefusedSeconds;
        }

        private void SelectInBox(Rect box)
        {
            var inside = members
                .Where(m => viewCamera.WorldToScreenPoint(m.transform.position) is var p && p.z > 0f && box.Contains(new Vector2(p.x, p.y)))
                .Select(m => m.Slot);
            Selection.SelectBox(inside, ShiftHeld());
            RefreshSelection();
        }

        private void UpdateFollowers()
        {
            if (Time.time < _nextFollowUpdate || Leader == null)
            {
                return;
            }

            _nextFollowUpdate = Time.time + followInterval;
            var followers = members.Where(m => m.IsFollowingLeader).OrderBy(m => m.Slot).ToList();
            if (followers.Count == 0)
            {
                return;
            }

            var velocity = Leader.Agent.velocity;
            var facing = velocity.sqrMagnitude > 0.01f ? velocity : Leader.transform.forward;
            var heading = new GroundPoint(facing.x, facing.z);
            var places = Formation.Place(Leader.Ground, heading, followers.Count + 1, formationSpacing);
            var moving = new Vector2(velocity.x, velocity.z).magnitude >= FollowPace.StoppedBelow;
            var ahead = new Vector3(facing.x, 0f, facing.z).normalized;
            for (var i = 0; i < followers.Count; i++)
            {
                var place = places[i + 1];
                var follower = followers[i];
                // QB-10: aim a little ahead while the leader walks (no braking mid-walk), catch up or ease off to keep
                // the spacing, and brake into the exact place once the leader stops.
                var toPlace = new Vector3(place.X - follower.transform.position.x, 0f, place.Z - follower.transform.position.z);
                var pace = FollowPace.Pace(Vector3.Dot(toPlace, ahead), formationSpacing, moving, GapAhead(follower, ahead));
                // Still walking: kept going to a fresh aim; once the leader stops, sent to the exact place (not past it to the
                // last aim, into the leader).
                if (GroundPoint.Distance(follower.Ground, place) > followSlack || follower.IsMoving)
                {
                    var aim = FollowPace.Aim(place, velocity.x, velocity.z);
                    follower.Trail(new Vector3(aim.X, Leader.transform.position.y, aim.Z), pace);
                }
                else
                {
                    follower.SetPace(1f);
                }
            }
        }

        /// <summary>QB-10: meters to the nearest party member in front of this one (along the way they walk), or null.</summary>
        private float? GapAhead(PartyMember follower, Vector3 ahead)
        {
            float? gap = null;
            foreach (var other in members)
            {
                if (other == null || other == follower)
                {
                    continue;
                }

                var to = other.transform.position - follower.transform.position;
                to.y = 0f;
                if (Vector3.Dot(to, ahead) <= 0f)
                {
                    continue;
                }

                var d = to.magnitude;
                if (gap == null || d < gap.Value)
                {
                    gap = d;
                }
            }

            return gap;
        }

        private void UpdateMarker()
        {
            if (_refusedMarker != null && _refusedMarker.activeSelf && Time.unscaledTime >= _refusedUntil)
            {
                _refusedMarker.SetActive(false);
            }

            if (destinationMarker != null && destinationMarker.activeSelf && _lastOrdered.All(m => !m.IsMoving))
            {
                destinationMarker.SetActive(false);
            }
        }

        /// <summary>Shows selection rings to match the selection (also used when combat hands control back).</summary>
        public void RefreshSelection()
        {
            foreach (var member in members)
            {
                member.SetSelected(Selection.IsSelected(member.Slot));
            }

            if (cameraRig != null)
            {
                cameraRig.SetFollowTarget(Primary != null ? Primary.transform : null);
            }
        }

        private void OnGUI()
        {
            if (Interface.HudLayout.HudHidden)
            {
                return;
            }

            if (Press.BoxSelecting && Mouse.current != null)
            {
                Interface.HudLayout.BeginGui();
                GUI.Box(Interface.HudLayout.ToGui(ScreenRect(new Vector2(Press.StartX, Press.StartY), Mouse.current.position.ReadValue())), GUIContent.none);
            }

            // P-4 fix 21: the readout box and the system-font control line are developer tools.
            if (!Session.DeveloperMode.IsOn)
            {
                return;
            }

            _readoutStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 14, richText = true };
            Interface.HudLayout.BeginGui();

            var primary = Primary;
            if (primary != null)
            {
                var names = string.Join(", ", Selection.Selected.Select(s => members[s].DisplayName));
                var planned = Feet.Describe(Feet.PathLengthFeet(primary.PlannedCorners));
                var remaining = Feet.Describe(Feet.PathLengthFeet(primary.RemainingCorners()));
                var text = $"<b>Selected:</b> {names}\n<b>{primary.DisplayName}</b>: last path {planned}, {remaining} to go\n" +
                           $"<size=13>1 unit = {Feet.FeetPerUnit:0.#} ft · camera follow: {(cameraRig != null && cameraRig.IsFollowing ? "on" : "off")} (F)</size>";
                GUI.Box(new Rect(10, 10, 360, 64), text, _readoutStyle);
            }

            GUI.Label(new Rect(10, Interface.HudLayout.Height - 26, 900, 22),
                "Left-click: select / move · Shift: add · Drag: box select · 1-4: pick · Right-click: move · WASD, edges, middle-drag: pan · Wheel: zoom");
        }

        private static Rect ScreenRect(Vector2 a, Vector2 b)
        {
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private static bool ShiftHeld()
        {
            var keyboard = Keyboard.current;
            return keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        }

        private static Vector3 Average(IEnumerable<Vector3> points)
        {
            var list = points.ToList();
            if (list.Count == 0)
            {
                return Vector3.zero;
            }

            var sum = Vector3.zero;
            list.ForEach(p => sum += p);
            return sum / list.Count;
        }

        private void OnValidate()
        {
            feetPerUnit = Mathf.Max(0.1f, feetPerUnit);
            formationSpacing = Mathf.Max(0.5f, formationSpacing);
            _feet = null;
        }
    }
}
