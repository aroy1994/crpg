using System;
using Crpg.Game.Inventory;
using Crpg.Unity.Combat;
using Crpg.Unity.World;
using UnityEngine;

namespace Crpg.Unity.Exploration
{
    /// <summary>
    /// DD-3: something the party can search out of combat: a body now, containers and pickups later (DD-4). Clicking
    /// it walks the party over and opens its own search window (the UI does that, through the Interactable of kind
    /// Search beside this). Until it has been searched it glints faintly; once searched its hover outline is dimmer.
    /// </summary>
    [RequireComponent(typeof(Interactable))]
    public sealed class Searchable : MonoBehaviour
    {
        /// <summary>How far (meters) the party must be to search it.</summary>
        public const float Reach = 2.2f;

        private Func<bool> _isSearched;
        private Action _markSearched;
        private Light _glint;
        private Renderer _standIn;
        private float _phase;

        /// <summary>What is in it.</summary>
        public LootPile Pile { get; private set; }

        /// <summary>The search window's title ("Hollow Banner Cutthroat", "Strongbox").</summary>
        public string Title { get; private set; }

        /// <summary>The body this is, or null.</summary>
        public Body Body { get; private set; }

        public bool Searched => _isSearched != null && _isSearched();

        /// <summary>DD-4: a pickup: clicking it takes it at once (no window), and it disappears.</summary>
        public bool IsPickup { get; set; }

        /// <summary>DD-4: a container with its lock still shut.</summary>
        public bool IsLocked => GetComponent<LockedContainer>() is LockedContainer box && !box.Lock.IsOpen;

        public Interactable Interactable => GetComponent<Interactable>();

        /// <summary>Marks it searched (the window has opened) and updates its glint and outline.</summary>
        public void MarkSearched()
        {
            _markSearched?.Invoke();
            Refresh();
        }

        /// <summary>
        /// A body where a combatant fell. Its own figure lies there already (seen from the fight); the marker adds the
        /// click target, and when there is no figure (a loaded save) a covered shape stands in for it.
        /// </summary>
        public static Searchable ForBody(Body body, CombatantView fallen)
        {
            var go = new GameObject("Body: " + body.Name);
            go.transform.position = new Vector3(body.X, body.Y, body.Z);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.25f, 0f);
            box.size = new Vector3(1.4f, 0.5f, 1.4f);
            var interactable = go.AddComponent<Interactable>();
            interactable.MakeSearch(body.Name);
            var searchable = go.AddComponent<Searchable>();
            searchable.Body = body;
            searchable.Pile = body.Pile;
            searchable.Title = body.Name;
            searchable._isSearched = () => body.Searched;
            searchable._markSearched = () => body.Searched = true;
            if (fallen == null)
            {
                searchable.AddStandIn();
            }

            searchable.AddGlint();
            searchable.Refresh();
            return searchable;
        }

        /// <summary>DD-4: a container or pickup with its own pile and its own record of being searched.</summary>
        public static Searchable For(GameObject go, string title, LootPile pile, Func<bool> isSearched, Action markSearched)
        {
            var interactable = go.GetComponent<Interactable>() ?? go.AddComponent<Interactable>();
            interactable.MakeSearch(title);
            var searchable = go.GetComponent<Searchable>() ?? go.AddComponent<Searchable>();
            searchable.Pile = pile;
            searchable.Title = title;
            searchable._isSearched = isSearched;
            searchable._markSearched = markSearched;
            searchable.AddGlint();
            searchable.Refresh();
            return searchable;
        }

        /// <summary>Glint and outline follow what's left: an emptied or searched thing stops glinting.</summary>
        public void Refresh()
        {
            var fresh = !Searched && Pile != null && !Pile.IsEmpty;
            if (_glint != null)
            {
                _fresh = fresh;
                _glint.enabled = fresh && _near;
            }

            Interactable.HoverStrength = Searched ? 0.45f : 1f;
            if (_standIn != null)
            {
                // Its own material (hovering clears property blocks): a few bodies at most.
                _standIn.material.SetColor("_BaseColor", Searched ? new Color(0.12f, 0.1f, 0.09f) : new Color(0.2f, 0.17f, 0.14f));
            }
        }

        private void AddGlint()
        {
            if (_glint != null)
            {
                return;
            }

            // A faint, small, shadowless glimmer just above it: enough to catch the eye, never a glow.
            var glint = new GameObject("Glint");
            glint.transform.SetParent(transform, false);
            glint.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            _glint = glint.AddComponent<Light>();
            _glint.type = LightType.Point;
            _glint.color = new Color(1f, 0.93f, 0.78f);
            _glint.range = 1.3f;
            _glint.intensity = 0f;
            _glint.shadows = LightShadows.None;
            _phase = UnityEngine.Random.value * 6f;
        }

        private void AddStandIn()
        {
            // A covered shape the size of someone lying down (the fallen figure isn't saved).
            var shape = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            shape.name = "Covered Body";
            Destroy(shape.GetComponent<Collider>());
            shape.transform.SetParent(transform, false);
            shape.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            shape.transform.localRotation = Quaternion.Euler(90f, Mathf.Abs(Body.Id.GetHashCode() % 180), 0f);
            shape.transform.localScale = new Vector3(0.55f, 0.75f, 0.3f);
            _standIn = shape.GetComponent<Renderer>();
        }

        /// <summary>DD-4: a short lift-and-settle as it's opened (the models have no separate lid), with the chest sound. Not for bodies.</summary>
        public void PlayOpen()
        {
            if (Body != null)
            {
                // DD-11: cloth and buckles, nothing more.
                Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.SearchBody, transform.position);
                return;
            }

            var model = GetComponent<WorldObject>()?.Data?.Model;
            Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.Foley.OpenCue(model), transform.position);
            _openStarted = Time.time;
            _restScale = transform.localScale;
        }

        private float _openStarted = -10f;
        private bool _fresh;
        private bool _near;

        /// <summary>At most this many glints shine at once (the ones nearest the camera's focus): lights cost frames.</summary>
        public const int MaxGlints = 8;

        private static readonly System.Collections.Generic.List<Searchable> Live = new System.Collections.Generic.List<Searchable>();
        private static int _rankedFrame = -1;

        private void OnEnable() => Live.Add(this);

        private void OnDisable() => Live.Remove(this);

        /// <summary>Once a frame: lets only the nearest unsearched things glint (within 30 m of where the camera looks).</summary>
        private static void RankGlints()
        {
            if (_rankedFrame == Time.frameCount)
            {
                return;
            }

            _rankedFrame = Time.frameCount;
            var camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            var look = camera.transform.position + (camera.transform.forward * 18f);
            var shown = 0;
            foreach (var thing in System.Linq.Enumerable.OrderBy(Live, s => (s.transform.position - look).sqrMagnitude))
            {
                thing._near = thing._fresh && shown < MaxGlints && (thing.transform.position - look).sqrMagnitude < 900f;
                if (thing._near)
                {
                    shown++;
                }
            }
        }
        private Vector3 _restScale;

        private void Update()
        {
            // The opening jolt: 0.35 s, up a little and back.
            var opening = Time.time - _openStarted;
            if (opening >= 0f && opening < 0.35f)
            {
                var bump = Mathf.Sin(opening / 0.35f * Mathf.PI) * 0.06f;
                transform.localScale = new Vector3(_restScale.x * (1f + bump), _restScale.y * (1f + (bump * 1.6f)), _restScale.z * (1f + bump));
            }
            else if (_openStarted > 0f && opening < 1f)
            {
                transform.localScale = _restScale;
            }

            RankGlints();
            if (_glint != null)
            {
                _glint.enabled = _fresh && _near;
            }

            if (_glint != null && _glint.enabled)
            {
                // A slow shimmer: mostly dark, a soft rise every few seconds.
                var t = Mathf.Repeat(Time.time + _phase, 3.2f);
                _glint.intensity = t < 0.8f ? Mathf.Sin(t / 0.8f * Mathf.PI) * 1.1f : 0f;
            }
        }
    }
}
