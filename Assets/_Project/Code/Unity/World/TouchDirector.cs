using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Animation;
using Crpg.Game.Exploration;
using Crpg.Game.Party;
using Crpg.Game.World;
using Crpg.Unity.Art;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-6: makes the town touchable. It puts a click box on the party's seats (benches, steps, rails, fires), the
    /// street lamps, the field gates and the stray dogs, closes the shutters while it rains, and swings a home's door
    /// as the party goes in. What each one says comes from <see cref="Touch"/> and the comfort settings. The weather
    /// director adds this to its scene, like the comfort director.
    /// </summary>
    public sealed class TouchDirector : MonoBehaviour
    {
        public const float ShutterCheckSeconds = 2f;

        private readonly List<Renderer> _shutters = new List<Renderer>();
        private readonly List<Renderer> _openShutters = new List<Renderer>();
        private TouchSettingsData _settings;
        private float _next;
        private bool _shuttersClosed = true;

        public static TouchDirector Instance { get; private set; }

        /// <summary>Whether the shutters are closed now (for tests).</summary>
        public bool ShuttersClosed => _shuttersClosed;

        public TouchSettingsData Settings => _settings;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            _settings = ContentSource.Registry != null ? Comfort.Settings(ContentSource.Registry).Touch : new TouchSettingsData();
            Install();
        }

        private void Update()
        {
            if (Time.unscaledTime < _next)
            {
                return;
            }

            _next = Time.unscaledTime + ShutterCheckSeconds;
            Refresh();
        }

        /// <summary>Puts click boxes on everything touchable that doesn't have one yet (tests call it).</summary>
        public void Install()
        {
            _settings ??= new TouchSettingsData();
            foreach (var spot in UseSpot.All.Where(s => s != null && _settings.SeatKinds.Contains(s.Kind) && s.GetComponent<SeatTouch>() == null && !AtAnActivity(s)).ToList())
            {
                var seat = Clickable<SeatTouch>(spot.gameObject, SeatName(spot.Kind), SeatBoxCenter, SeatBoxSize);
                seat.Spot = spot;
            }

            // The lantern posts' lights (a builder lamp is "<name> Light" with a flicker); campfires and glows aren't lamps.
            foreach (var lamp in FindObjectsByType<LightFlicker>(FindObjectsSortMode.None).Select(f => f.GetComponent<Light>()).Where(IsStreetLamp).ToList())
            {
                if (lamp.GetComponent<LampTouch>() != null)
                {
                    continue;
                }

                Clickable<LampTouch>(lamp.gameObject, "Street lamp", Vector3.zero, new Vector3(0.7f, 0.9f, 0.7f)).Lamp = lamp;
            }

            foreach (var gate in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(t => (t.name == "wood-fence-gate" || GateTouch.IsHinged(t.name)) && t.GetComponentInParent<GateTouch>() == null).ToList())
            {
                gate.gameObject.AddComponent<GateTouch>();
            }

            foreach (var dog in FindObjectsByType<Animal>(FindObjectsSortMode.None).Where(a => a.Kind == "dog" && a.GetComponent<DogTouch>() == null))
            {
                Clickable<DogTouch>(dog.gameObject, "Stray dog", new Vector3(0f, 0.35f, 0f), new Vector3(0.6f, 0.7f, 1f));
            }

            _shutters.Clear();
            _openShutters.Clear();
            foreach (var shutter in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // FF-18: the r3 open pair (folded back on the wall) shows whenever the closed pair doesn't. Its mesh is
                // called "Model", so the piece is known by the nearest name that says shutters.
                var piece = ShutterPiece(shutter.transform);
                if (piece != null)
                {
                    (piece.StartsWith("house_shutters_open") ? _openShutters : _shutters).Add(shutter);
                }
            }

            foreach (var shutter in _openShutters)
            {
                shutter.enabled = !_shuttersClosed;
            }
        }

        /// <summary>Shutters shut while it rains and stand open (out of the way) the rest of the time.</summary>
        public void Refresh()
        {
            if (FindObjectsByType<Animal>(FindObjectsSortMode.None).Any(a => a.Kind == "dog" && a.GetComponent<DogTouch>() == null))
            {
                Install();
            }

            var closed = WeatherDirector.Instance != null && WeatherDirector.Instance.Showing == WeatherKind.Rain;
            if (closed == _shuttersClosed)
            {
                return;
            }

            _shuttersClosed = closed;
            foreach (var shutter in _shutters.Where(s => s != null))
            {
                shutter.enabled = closed;
            }

            foreach (var shutter in _openShutters.Where(s => s != null))
            {
                shutter.enabled = !closed;
            }
        }

        /// <summary>DD-10/FF-6: the leaf of the door nearest a home's doorway swings open for a moment as the party goes in.</summary>
        public static void SwingDoorNear(Vector3 at)
        {
            var leaf = FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.name.StartsWith("house_door_leaf") && Vector3.Distance(t.position, at) < 2.5f)
                .OrderBy(t => Vector3.Distance(t.position, at))
                .FirstOrDefault();
            if (leaf != null && leaf.GetComponent<Swing>() == null)
            {
                leaf.gameObject.AddComponent<Swing>().Open(-100f, 2.5f);
            }
        }

        /// <summary>The shutter piece a renderer belongs to: its own name or one of its two parents', if it says shutters.</summary>
        private static string ShutterPiece(Transform t)
        {
            for (var i = 0; i < 3 && t != null; i++, t = t.parent)
            {
                if (t.name.StartsWith("house_shutters"))
                {
                    return t.name;
                }

                if (t.name.EndsWith(" house_shutters"))
                {
                    return "house_shutters";
                }
            }

            return null;
        }

        public static bool IsStreetLamp(Light lamp) =>
            lamp != null && lamp.name.EndsWith(" Light") && lamp.transform.position.y > 1f && !lamp.name.Contains("Fire");

        /// <summary>
        /// H-15: a seat whose click box would sit inside an activity spot's (the bench at the arm-wrestling table) is
        /// that activity's: a box of its own there would hide one or the other from the pointer.
        /// </summary>
        public static bool AtAnActivity(UseSpot spot)
        {
            var center = spot.transform.TransformPoint(SeatBoxCenter);
            return Physics.OverlapBox(center, SeatBoxSize * 0.5f, spot.transform.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
                .Any(c => c.GetComponentInParent<ActivitySpot>() != null);
        }

        /// <summary>H-15: the click box a seat gets (around the spot, from the ground up), for the scene checks too.</summary>
        public static readonly Vector3 SeatBoxCenter = new Vector3(0f, 0.5f, 0f);

        public static readonly Vector3 SeatBoxSize = new Vector3(1f, 1f, 1f);

        /// <summary>What a seat of this kind says under the pointer.</summary>
        public static string SeatName(string kind) => kind switch
        {
            "fire" => "Warm up at the fire",
            "rail" => "Lean on the rail",
            "steps" => "Sit on the steps",
            "stool" => "Sit down",
            _ => "Sit on the bench",
        };

        private static T Clickable<T>(GameObject go, string name, Vector3 center, Vector3 size) where T : Component
        {
            if (go.GetComponent<Collider>() == null)
            {
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true; // clickable without cutting the NavMesh
                box.center = center;
                box.size = size;
            }

            var interactable = go.GetComponent<Interactable>() ?? go.AddComponent<Interactable>();
            interactable.MakeTouch(name);
            return go.GetComponent<T>() ?? go.AddComponent<T>();
        }
    }

    /// <summary>FF-6: a seat for the party: everyone takes the nearest free seat of a like kind, and sits (or leans) there.</summary>
    public sealed class SeatTouch : MonoBehaviour, ITouchable
    {
        public const float GatherRange = 7f;

        public UseSpot Spot { get; set; }

        public string Use(PartyState party)
        {
            var controller = FindAnyObjectByType<PartyController>();
            var settings = TouchDirector.Instance != null ? TouchDirector.Instance.Settings : new TouchSettingsData();
            if (controller == null || Spot == null)
            {
                return null;
            }

            var kinds = Spot.Kind == settings.FireKind ? new[] { settings.FireKind, "bench", "stool", "steps" } : new[] { Spot.Kind };
            var seated = 0;
            foreach (var member in controller.Members.Where(m => m != null && m.isActiveAndEnabled && m.Agent != null && m.Agent.isOnNavMesh))
            {
                var seat = member == controller.Leader && Spot.FreeFor(member) ? Spot : UseSpot.Best(kinds, Spot.transform.position, GatherRange, member, null);
                if (seat == null || !seat.TryClaim(member))
                {
                    continue;
                }

                var sitter = member.GetComponent<PartySitter>() ?? member.gameObject.AddComponent<PartySitter>();
                sitter.Take(seat, Spot.Kind != "rail");
                seated++;
            }

            if (seated > 1 && Spot.Kind == settings.FireKind)
            {
                // Companions talk at a fire.
                Crpg.Unity.Story.StoryDirector.Instance?.TryBanter(BanterData.FireTrigger);
            }

            return null;
        }
    }

    /// <summary>
    /// FF-6: walks a party member to a seat, sits them, and gets up when they move on. FF-A: they play the spot's
    /// life clips (sit down then sit, lean on the rail, warm up at the fire); kneeling stands in when the clips aren't imported.
    /// </summary>
    public sealed class PartySitter : MonoBehaviour
    {
        private Crpg.Unity.Movement.PartyMember _member;
        private UseSpot _seat;
        private bool _sit;
        private bool _settled;
        private Crpg.Unity.Art.LifeClipPlayer _life;
        private string _exit;

        public UseSpot Seat => _seat;

        public bool Settled => _settled;

        public void Take(UseSpot seat, bool sit)
        {
            Leave();
            _member = GetComponent<Crpg.Unity.Movement.PartyMember>();
            _seat = seat;
            _sit = sit;
            _settled = false;
            _member.MoveTo(seat.transform.position, 1f);
        }

        public void Leave()
        {
            if (_seat != null)
            {
                _seat.Release(_member);
                Pose(StoryPose.Standing);
                _life?.Stop(_member != null && _member.IsMoving ? null : _exit);
            }

            _seat = null;
            _settled = false;
        }

        private void Update()
        {
            if (_seat == null || _member == null)
            {
                return;
            }

            // Run C: a furniture seat's stand point is a short slide past where the NavMesh lets the walk end.
            var near = Vector3.Distance(Flat(transform.position), Flat(_seat.transform.position)) < Crpg.Game.Animation.SeatPlacement.MaxArrivalGap;
            if (!_settled && near && !_member.IsMoving)
            {
                _settled = true;
                transform.rotation = Quaternion.Euler(0f, _seat.transform.eulerAngles.y, 0f);
                if (_sit)
                {
                    // QB-9: cloth, a creak of the seat and a soft settle.
                    Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.Sit, transform.position, 0.8f);
                }
                if (!PlayLife())
                {
                    Pose(_sit ? StoryPose.Kneeling : StoryPose.Standing);
                }
            }
            else if (_settled)
            {
                _life?.Tick();
            }
            else if (_settled && (!near || _member.IsMoving))
            {
                Leave();
            }
        }

        /// <summary>The seat's life clips, when the figure's controller has them.</summary>
        private bool PlayLife()
        {
            var settings = NamedLife.AnimationSettings;
            var pose = settings.Pose(_seat.Kind);
            var animator = GetComponentInChildren<FigureAnimator>()?.Animator;
            if (pose == null || animator == null)
            {
                return false;
            }

            _life ??= new Crpg.Unity.Art.LifeClipPlayer(animator);
            _exit = settings.Clip(pose.Exit)?.State;
            return _life.Play(settings.Clip(pose.Enter)?.State, settings.Clip(pose.IdleFor(name, _seat.Id))?.State);
        }

        private void Pose(StoryPose pose)
        {
            var figure = GetComponentInChildren<FigureAnimator>();
            if (figure != null)
            {
                figure.SetPose(pose);
            }
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }

    /// <summary>FF-6: a street lamp the party can put out or light again; somebody minds a dark street. The lamplighter relights them by day.</summary>
    public sealed class LampTouch : MonoBehaviour, ITouchable
    {
        public Light Lamp { get; set; }

        public bool IsOut => Lamp != null && !Lamp.enabled;

        public string Use(PartyState party)
        {
            if (Lamp == null)
            {
                return null;
            }

            var settings = TouchDirector.Instance != null ? TouchDirector.Instance.Settings : new TouchSettingsData();
            var wasOut = IsOut;
            Lamp.enabled = wasOut;
            if (!wasOut && Activities.IsNight(party) && !string.IsNullOrEmpty(settings.DarkStreetBark))
            {
                AmbientBarks.Cue(settings.DarkStreetBark);
            }

            return wasOut ? settings.LampLit : settings.LampOut;
        }

        private void Update()
        {
            var party = GameSession.PartyForScene();
            if (IsOut && party != null && !TimeOfDay.LampsLit(party.Clock.Minutes))
            {
                Lamp.enabled = true;
            }
        }
    }

    /// <summary>FF-6: a field gate: it swings open when pushed (clicked, or walked into) and swings back after.</summary>
    public sealed class GateTouch : MonoBehaviour, ITouchable
    {
        public const float PushDistance = 1.6f;

        /// <summary>FF-18: the r3 field gate, whose own origin is its hinge.</summary>
        public const string HingedName = "field_gate_hinged";

        /// <summary>MQ-12: r3's narrow wicket leaf (its origin is its hinge too), and its pair of posts, which don't swing.</summary>
        public const string WicketName = "field_gate_wicket";
        public const string WicketPostsName = "field_gate_wicket_posts";

        /// <summary>A gate whose own origin is its hinge.</summary>
        public static bool IsHinged(string name) => name == HingedName || name == WicketName;

        private Swing _swing;
        private PartyController _party;

        public bool IsOpen => _swing != null && _swing.IsOpen;

        private void Start()
        {
            // Hang the gate on a hinge at one end, so it swings rather than spins.
            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            var bounds = renderers[0].bounds;
            foreach (var r in renderers)
            {
                bounds.Encapsulate(r.bounds);
            }

            var hinge = new GameObject(name + " (hinge)").transform;
            hinge.SetParent(transform.parent, false);
            var alongX = bounds.size.x >= bounds.size.z;
            hinge.position = IsHinged(name) ? transform.position
                : alongX ? new Vector3(bounds.min.x, transform.position.y, bounds.center.z) : new Vector3(bounds.center.x, transform.position.y, bounds.min.z);
            hinge.rotation = transform.rotation;
            transform.SetParent(hinge, true);
            var box = hinge.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = hinge.InverseTransformPoint(bounds.center);
            box.size = Quaternion.Inverse(hinge.rotation) * bounds.size;
            box.size = new Vector3(Mathf.Abs(box.size.x), Mathf.Max(1f, Mathf.Abs(box.size.y)), Mathf.Max(0.5f, Mathf.Abs(box.size.z)));
            hinge.gameObject.AddComponent<Interactable>().MakeTouch("Gate");
            var touch = hinge.gameObject.AddComponent<GateLatch>();
            touch.Gate = this;
            _swing = hinge.gameObject.AddComponent<Swing>();
            _swing.KeepOpen = true;
        }

        private void Update()
        {
            if (_swing == null)
            {
                return;
            }

            _party ??= FindAnyObjectByType<PartyController>();
            var leader = _party != null ? _party.Leader : null;
            if (leader != null && !_swing.IsOpen && Vector3.Distance(leader.transform.position, _swing.transform.position) < PushDistance && leader.IsMoving)
            {
                Push();
            }
        }

        public void Push() => _swing?.Open(95f, 6f);

        public string Use(PartyState party)
        {
            if (_swing == null)
            {
                return null;
            }

            if (_swing.IsOpen)
            {
                _swing.Close();
            }
            else
            {
                _swing.Open(95f, 0f);
            }

            return null;
        }
    }

    /// <summary>The click box on a gate's hinge passes the click to the gate.</summary>
    public sealed class GateLatch : MonoBehaviour, ITouchable
    {
        public GateTouch Gate { get; set; }

        public string Use(PartyState party) => Gate != null ? Gate.Use(party) : null;
    }

    /// <summary>FF-6: a stray dog: given a scrap, it follows the party a while.</summary>
    public sealed class DogTouch : MonoBehaviour, ITouchable
    {
        private long _until = long.MinValue;

        public bool Following => GetComponent<Animal>()?.Following != null;

        public string Use(PartyState party)
        {
            var settings = TouchDirector.Instance != null ? TouchDirector.Instance.Settings : new TouchSettingsData();
            if (!Crpg.Game.World.Touch.FeedDog(party))
            {
                return settings.DogNoFood;
            }

            var leader = FindAnyObjectByType<PartyController>()?.Leader;
            var animal = GetComponent<Animal>();
            if (animal != null && leader != null)
            {
                animal.Following = leader.transform;
                _until = party.Clock.Minutes + settings.DogFollowMinutes;
            }

            return settings.DogFed;
        }

        private void Update()
        {
            var animal = GetComponent<Animal>();
            var party = GameSession.PartyForScene();
            if (animal != null && animal.Following != null && party != null && party.Clock.Minutes >= _until)
            {
                // It remembers its own corner and wanders back there.
                animal.Following = null;
            }
        }
    }

    /// <summary>Turns its object about its own up axis to open, and back to close.</summary>
    public sealed class Swing : MonoBehaviour
    {
        private Quaternion _shut;
        private float _angle;
        private float _target;
        private float _closeAt = float.MaxValue;
        private bool _started;

        /// <summary>Stays on its object after closing (a gate); a door's swing goes away once shut.</summary>
        public bool KeepOpen { get; set; }

        public bool IsOpen => _target != 0f;

        public void Open(float degrees, float seconds)
        {
            if (!_started)
            {
                _shut = transform.localRotation;
                _started = true;
            }

            _target = degrees;
            _closeAt = seconds > 0f ? Time.time + seconds : float.MaxValue;
        }

        public void Close() => _target = 0f;

        private void Update()
        {
            if (!_started)
            {
                return;
            }

            if (Time.time >= _closeAt)
            {
                _target = 0f;
                _closeAt = float.MaxValue;
            }

            _angle = Mathf.MoveTowards(_angle, _target, 160f * Time.deltaTime);
            transform.localRotation = _shut * Quaternion.Euler(0f, _angle, 0f);
            if (_angle == 0f && _target == 0f && !KeepOpen)
            {
                Destroy(this);
            }
        }
    }
}
