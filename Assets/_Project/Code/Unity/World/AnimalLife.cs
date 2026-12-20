using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Animation;
using Crpg.Game.World;
using Crpg.Unity.Art;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.World
{
    /// <summary>
    /// DD-10: puts a scene's animals (Data/Animals) into it when the scene opens. They move by code, never rigged:
    /// wander their patch, stop to peck or sit, and scatter from the party (crows lift off and come back). A group with
    /// no model is a simple placeholder shape and appears only while the developer switch is on.
    /// FF-1: the valley's wildlife too (birds fly, the heron wades, fish rise, frogs hop, moths dance at night), each
    /// kind only at its hours (settings.world-life, nature).
    /// </summary>
    public static class AnimalLife
    {
        public static List<Animal> Spawn(ContentRegistry registry, string scene)
        {
            var made = new List<Animal>();
            if (registry == null)
            {
                return made;
            }

            var nature = Nature.Settings(registry);
            var root = new GameObject("Animals");
            var wildlife = Resources.Load<Material>("Wildlife/Wildlife");
            foreach (var group in registry.OfType<AnimalSetData>().Where(s => s.Scene == scene).SelectMany(s => s.Groups))
            {
                if (group.Kind == "moths")
                {
                    made.Add(MothSwarm(group, root.transform, nature));
                    continue;
                }

                // MQ-7: "meshy-animals/dog" is a Meshy animal prefab; anything else is a Resources path ("Wildlife/crow").
                var model = string.IsNullOrEmpty(group.Model) ? null
                    : MeshyAnimalLibrary.IsKey(group.Model) ? MeshyAnimalLibrary.Find(group.Model)
                    : Resources.Load<GameObject>(group.Model);
                if (model == null && !DeveloperMode.IsOn)
                {
                    continue; // no model yet: placeholders are for building and testing only
                }

                var random = new System.Random(group.Id.GetHashCode());
                for (var i = 0; i < group.Count; i++)
                {
                    var go = new GameObject($"{group.Kind} ({group.Id} {i + 1})");
                    go.transform.SetParent(root.transform, false);
                    var body = model != null ? Object.Instantiate(model, go.transform, false) : Placeholder(group.Kind);
                    body.transform.SetParent(go.transform, false);
                    // MQ-1: the Meshy wildlife and the MQ-7 animals bring their own painted materials (M_crow...); only
                    // a model left in vertex colours wears the shared wildlife material.
                    if (model != null && wildlife != null && !Painted(body))
                    {
                        foreach (var renderer in body.GetComponentsInChildren<Renderer>())
                        {
                            renderer.sharedMaterial = wildlife;
                        }
                    }

                    var animal = go.AddComponent<Animal>();
                    var angle = (float)(random.NextDouble() * Mathf.PI * 2f);
                    var reach = (float)random.NextDouble() * group.Radius;
                    animal.Set(group, new Vector3(group.At[0] + (Mathf.Cos(angle) * reach), 0f, group.At[1] + (Mathf.Sin(angle) * reach)), random.Next(), nature);
                    made.Add(animal);
                }
            }

            Debug.Log($"DD-10/FF-1: {made.Count} animals in {scene} (developer switch {(DeveloperMode.IsOn ? "on" : "off")})");
            return made;
        }

        private static bool Painted(GameObject body) =>
            body.GetComponentsInChildren<Renderer>().Any(r => r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("M_", System.StringComparison.Ordinal));

        /// <summary>FF-1: a few pale moths dancing round a lamp or over the water at night: a small particle swarm.</summary>
        private static Animal MothSwarm(AnimalGroupData group, Transform parent, NatureSettingsData nature)
        {
            var go = new GameObject($"moths ({group.Id})");
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.startLifetime = 4f;
            main.startSpeed = 0.15f;
            main.startSize = 0.035f;
            main.startColor = new Color(0.92f, 0.88f, 0.78f);
            main.maxParticles = group.Count * 4;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = system.emission;
            emission.rateOverTime = group.Count;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = Mathf.Max(0.3f, group.Radius);
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 1.2f;
            noise.frequency = 1.5f;
            noise.scrollSpeed = 1f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("Wildlife/Moth");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var animal = go.AddComponent<Animal>();
            animal.Set(group, new Vector3(group.At[0], 0f, group.At[1]), 0, nature);
            return animal;
        }

        /// <summary>A plain stand-in: a body, and a head where the kind has one worth showing.</summary>
        private static GameObject Placeholder(string kind)
        {
            var (size, color) = kind switch
            {
                "chicken" => (new Vector3(0.25f, 0.28f, 0.35f), new Color(0.85f, 0.8f, 0.7f)),
                "dog" => (new Vector3(0.3f, 0.45f, 0.8f), new Color(0.4f, 0.3f, 0.2f)),
                "cat" => (new Vector3(0.18f, 0.25f, 0.45f), new Color(0.35f, 0.33f, 0.3f)),
                "crow" => (new Vector3(0.16f, 0.18f, 0.3f), new Color(0.08f, 0.08f, 0.09f)),
                "horse" => (new Vector3(0.55f, 1.5f, 2.1f), new Color(0.36f, 0.24f, 0.15f)),
                "fox" => (new Vector3(0.22f, 0.4f, 0.75f), new Color(0.72f, 0.36f, 0.14f)),
                "deer" => (new Vector3(0.35f, 1.1f, 1.2f), new Color(0.55f, 0.4f, 0.27f)),
                _ => (new Vector3(0.35f, 0.7f, 0.9f), new Color(0.75f, 0.72f, 0.65f)),
            };
            var root = new GameObject(kind);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = shader != null ? new Material(shader) : null;
            material?.SetColor("_BaseColor", color);
            void Part(string name, Vector3 at, Vector3 scale)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.name = name;
                Object.Destroy(part.GetComponent<Collider>());
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = at;
                part.transform.localScale = scale;
                if (material != null)
                {
                    part.GetComponent<MeshRenderer>().sharedMaterial = material;
                }
            }

            Part("Body", new Vector3(0f, size.y * 0.5f, 0f), new Vector3(size.x, size.y * 0.6f, size.z));
            Part("Head", new Vector3(0f, size.y * 0.85f, size.z * 0.5f), new Vector3(size.x * 0.7f, size.y * 0.35f, size.z * 0.3f));
            return root;
        }
    }

    /// <summary>
    /// DD-10: one animal: wanders, pauses, scatters from the party, and settles again. FF-1: each kind has its own way
    /// of moving (walking, flying, wading, swimming, hopping) and is only about at its hours.
    /// </summary>
    public sealed class Animal : MonoBehaviour
    {
        public const float ScareDistance = 3f;

        /// <summary>Beyond this from where the camera looks, an animal is hidden and still (costs nothing).</summary>
        public const float AwakeDistance = 70f;

        private enum Way { Walk, Fly, Wade, Swim, Hop, Swarm }

        private AnimalGroupData _group;
        private NatureSettingsData _nature;
        private Way _way;
        private Vector3 _home;
        private Vector3 _target;
        private float _pauseUntil;
        private float _fleeUntil;
        private System.Random _random;
        private float _bob;
        private PartyController _party;
        private Transform _model;
        private Transform _head;
        private Quaternion _headRest;
        private readonly List<(Transform Wing, Quaternion Pose, float Side)> _wings = new List<(Transform Wing, Quaternion Pose, float Side)>();
        private Transform _folded;
        private Transform _tail;
        private Quaternion _tailRest;
        private Renderer[] _renderers = new Renderer[0];
        private FigureLocomotion _locomotion;
        private Vector3 _lastPosition;
        private ParticleSystem _swarm;
        private bool _shown = true;
        private float _nextCheck;
        private bool _about = true;
        private bool _awake = true;

        // A flight, hop or leap: from, to, how high, how long, and when it started.
        private Vector3 _arcFrom;
        private Vector3 _arcTo;
        private float _arcHeight;
        private float _arcSeconds;
        private float _arcStart = -1f;

        public string Kind => _group?.Kind;

        /// <summary>FF-6: the group's data id (dog-tavern).</summary>
        public string GroupId => _group?.Id;

        /// <summary>FF-6: a fed dog trots at the heels of this (the party's leader) while it's set.</summary>
        public Transform Following { get; set; }

        /// <summary>Running (or flying) from the party right now.</summary>
        public bool Fleeing => Time.time < _fleeUntil;

        /// <summary>FF-1: in the air (or mid-hop or mid-leap) right now.</summary>
        public bool Airborne => _arcStart >= 0f;

        /// <summary>FF-1: shown now (about at this hour and near where the camera looks).</summary>
        public bool Shown => _shown;

        private float Speed => _group.Kind switch
        {
            "horse" => 1.2f, "dog" => 1.6f, "crow" => 4f, "chicken" => 0.9f, "deer" => 2.2f, "fox" => 1.4f,
            "squirrel" => 1.8f, "sparrow" => 1.2f, _ => 1.1f,
        };

        private float Scare => _group.Tethered ? 0f : _group.Kind switch
        {
            "deer" => 10f, "fox" => 7f, "heron" => 8f, "crow" => 5f, "owl" => 5f, "sparrow" => 3.5f, "squirrel" => 4f,
            "frog" => 2.5f, "fish" => 0f, "moths" => 0f, _ => ScareDistance,
        };

        public void Set(AnimalGroupData group, Vector3 at, int seed, NatureSettingsData nature = null)
        {
            _group = group;
            _nature = nature ?? new NatureSettingsData();
            _random = new System.Random(seed);
            _home = new Vector3(group.At[0], 0f, group.At[1]);
            _way = group.Kind switch
            {
                "crow" or "sparrow" or "owl" => Way.Fly,
                "heron" => Way.Wade,
                "fish" => Way.Swim,
                "frog" => Way.Hop,
                "moths" => Way.Swarm,
                _ => Way.Walk,
            };
            _swarm = GetComponent<ParticleSystem>();
            _model = transform.childCount > 0 ? transform.GetChild(0) : null;
            Parts();
            transform.position = Ground(at);
            transform.rotation = Quaternion.Euler(0f, (float)(_random.NextDouble() * 360f), 0f);
            _target = transform.position;
            if (_way == Way.Swarm)
            {
                transform.position = new Vector3(at.x, Ground(at).y + 1.6f, at.z);
            }

            if (_way == Way.Swim)
            {
                Show(false);
                _pauseUntil = Time.time + 2f + (float)(_random.NextDouble() * 8f);
            }

            Folded(true);
        }

        /// <summary>Finds the model's moving parts and turns it to face the way its head points.</summary>
        private void Parts()
        {
            if (_model == null)
            {
                return;
            }

            _renderers = _model.GetComponentsInChildren<Renderer>();
            // MQ-7: a rigged animal (the dog) walks with its own clips while the code moves it, and idles when it stops.
            var animator = _model.GetComponentInChildren<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.applyRootMotion = false;
                _locomotion = new FigureLocomotion(animator, new LocomotionProfile { WalkClipSpeed = 1.2f, RunClipSpeed = 2.6f });
            }

            var all = _model.GetComponentsInChildren<Transform>();
            Transform Named(string name) => all.FirstOrDefault(t => t.name == name);
            var body = Named("Body") ?? _model;
            _head = Named("Head");
            _tail = Named("Tail");
            _folded = Named("Folded");
            // The model's own forward, whatever the export did: towards its head (or away from its tail).
            Vector3? forward = _head != null && _head != body ? _head.position - body.position
                : _tail != null ? body.position - _tail.position : (Vector3?)null;
            if (forward.HasValue)
            {
                var flat = new Vector3(forward.Value.x, 0f, forward.Value.z);
                if (flat.sqrMagnitude > 1e-6f)
                {
                    _model.localRotation = Quaternion.FromToRotation(flat.normalized, Vector3.forward) * _model.localRotation;
                }
            }

            if (_head != null)
            {
                _headRest = _head.localRotation;
            }

            if (_tail != null)
            {
                _tailRest = _tail.localRotation;
            }

            foreach (var wing in all.Where(t => t.name == "WingL" || t.name == "WingR"))
            {
                var side = Mathf.Sign(Vector3.Dot(wing.position - body.position, transform.right));
                _wings.Add((wing, wing.localRotation, side == 0f ? (wing.name == "WingR" ? 1f : -1f) : side));
            }
        }

        private void Update()
        {
            if (_group == null)
            {
                return;
            }

            if (Time.time >= _nextCheck)
            {
                // Twice a second: is it about at this hour, and is the camera near enough to matter?
                _nextCheck = Time.time + 0.5f + (float)(_random.NextDouble() * 0.2f);
                var clock = GameSession.PartyForScene()?.Clock.Minutes ?? RoutineWalker.NoClockMinutes;
                _about = Nature.AnimalAbout(_group.Kind, clock, _nature);
                var look = LookPoint();
                _awake = !look.HasValue || Vector3.Distance(Flat(look.Value), Flat(transform.position)) < AwakeDistance;
                if (_way == Way.Swarm)
                {
                    SwarmOn(_about && _awake);
                    return;
                }

                if (_way != Way.Swim && !Airborne)
                {
                    Show(_about && _awake);
                }
            }

            if (!_awake || _way == Way.Swarm || (!_about && !Airborne))
            {
                return;
            }

            Step();
            _party ??= FindAnyObjectByType<PartyController>();
            var leader = _party != null ? _party.Leader : null;
            if (Airborne)
            {
                Arc();
                return;
            }

            if (Following != null)
            {
                Heel();
                Breathe();
                return;
            }

            if (leader != null && Scare > 0f && !Fleeing && Vector3.Distance(Flat(leader.transform.position), Flat(transform.position)) < Scare)
            {
                Startle(leader.transform.position);
                return;
            }

            switch (_way)
            {
                case Way.Swim:
                    Swim();
                    break;
                case Way.Wade:
                    Wade();
                    break;
                default:
                    Wander();
                    break;
            }

            Breathe();
        }

        /// <summary>MQ-7: tells a rigged animal's clips how fast it went last frame.</summary>
        private void Step()
        {
            if (_locomotion == null)
            {
                return;
            }

            var moved = Flat(transform.position) - Flat(_lastPosition);
            _lastPosition = transform.position;
            var speed = Time.deltaTime > 0f ? moved.magnitude / Time.deltaTime : 0f;
            _locomotion.Apply(speed > 20f ? 0f : speed, 1f, Time.deltaTime);
        }

        /// <summary>Scatter: walkers run, birds fly off and land again further away, frogs hop into the water.</summary>
        private void Startle(Vector3 from)
        {
            var away = (Flat(transform.position) - Flat(from)).normalized;
            if (away.sqrMagnitude < 0.01f)
            {
                away = transform.forward;
            }

            _fleeUntil = Time.time + 2.5f;
            _pauseUntil = 0f;
            switch (_way)
            {
                case Way.Fly:
                case Way.Wade:
                {
                    // Off over the patch and down again, well away from the party (or back to the patch).
                    var landing = _home + (Quaternion.Euler(0f, (float)(_random.NextDouble() * 120f) - 60f, 0f) * away * (_group.Radius + 4f + (float)(_random.NextDouble() * 4f)));
                    var high = _group.Kind switch { "sparrow" => 1.8f, "heron" => 2.5f, "owl" => 3.5f, _ => 4.5f };
                    Fly(Ground(landing), high + (float)_random.NextDouble() * 2f);
                    _fleeUntil = Time.time + _arcSeconds + 3f;
                    break;
                }

                case Way.Hop:
                {
                    // A couple of quick hops, towards the water if any is near.
                    var to = transform.position + (away * 0.8f);
                    if (WaterSurface.Near(transform.position, 3f, out var water))
                    {
                        to = Vector3.MoveTowards(transform.position, water, 0.9f);
                    }

                    Leap(Ground(to), 0.25f, 0.35f);
                    _fleeUntil = Time.time + 6f;
                    break;
                }

                default:
                    _target = Ground(transform.position + (away * (_group.Kind == "deer" ? 12f : _group.Kind == "fox" ? 8f : 4f)));
                    break;
            }
        }

        /// <summary>FF-6: keeps a couple of metres off the leader's heels, trotting to catch up.</summary>
        private void Heel()
        {
            var to = Flat(Following.position) - Flat(transform.position);
            if (to.magnitude < 1.8f)
            {
                return;
            }

            var step = Speed * (to.magnitude > 5f ? 2.2f : 1.4f) * Time.deltaTime;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to.normalized), 360f * Time.deltaTime);
            transform.position = Ground(transform.position + (to.normalized * Mathf.Min(step, to.magnitude - 1.8f)));
            _target = transform.position;
        }

        private void Wander()
        {
            if (Time.time < _pauseUntil)
            {
                // Pecking, nibbling or sitting: a small bob of the head for birds, stillness for the rest.
                _bob += Time.deltaTime * 6f;
                if (_head != null && (_group.Kind == "chicken" || _group.Kind == "crow" || _group.Kind == "sparrow"))
                {
                    _head.localRotation = _headRest * Quaternion.AngleAxis(Mathf.Max(0f, Mathf.Sin(_bob)) * 35f, HeadSide());
                }
                else if (_head == null && _model != null && (_group.Kind == "chicken" || _group.Kind == "crow"))
                {
                    _model.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(_bob)) * 25f, 0f, 0f);
                }
                else if (_head != null && _group.Kind == "owl")
                {
                    // An owl turns its head slowly, one way and the other.
                    _head.localRotation = _headRest * Quaternion.AngleAxis(Mathf.Sin(_bob * 0.08f) * 80f, HeadUp());
                }

                return;
            }

            if (_way == Way.Fly && !Fleeing && _random.NextDouble() < 0.25)
            {
                // Birds go from spot to spot in short flights rather than walking far.
                var spot = PatchPoint();
                if (Vector3.Distance(spot, transform.position) > 1.5f)
                {
                    Fly(spot, _group.Kind == "sparrow" ? 0.8f : 2f);
                    return;
                }
            }

            var step = (Fleeing ? Speed * 2.5f : Speed) * Time.deltaTime;
            var to = _target - transform.position;
            to.y = 0f;
            if (to.magnitude <= step || _group.Tethered)
            {
                transform.position = _target;
                _pauseUntil = Time.time + 1.5f + (float)(_random.NextDouble() * (_group.Kind == "cat" || _group.Kind == "owl" ? 20f : _group.Kind == "frog" ? 12f : 5f));
                _target = PatchPoint();
                return;
            }

            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to.normalized), 360f * Time.deltaTime);
            var next = transform.position + (to.normalized * step);
            next.y = Mathf.MoveTowards(transform.position.y, _target.y, step * 3f);
            transform.position = next;
            if (_tail != null && _group.Kind == "squirrel")
            {
                _tail.localRotation = _tailRest * Quaternion.AngleAxis(Mathf.Sin(Time.time * 14f) * 12f, HeadSide());
            }
        }

        /// <summary>The heron: stands still in the shallows a long while, then strikes at a fish, and sometimes moves on.</summary>
        private void Wade()
        {
            if (Time.time < _pauseUntil)
            {
                if (_head != null)
                {
                    var left = _pauseUntil - Time.time;
                    var strike = left < 0.5f ? Mathf.Sin((0.5f - left) / 0.5f * Mathf.PI) : 0f;
                    _head.localRotation = _headRest * Quaternion.AngleAxis(strike * 55f, HeadSide());
                }

                return;
            }

            _pauseUntil = Time.time + 8f + (float)(_random.NextDouble() * 14f);
            if (_random.NextDouble() < 0.3)
            {
                Fly(PatchPoint(), 1.2f);
            }
        }

        /// <summary>A fish rising: unseen under the water, then now and then a quick leap out and back in.</summary>
        private void Swim()
        {
            if (Time.time < _pauseUntil)
            {
                return;
            }

            _pauseUntil = Time.time + 5f + (float)(_random.NextDouble() * 15f);
            var spot = PatchPoint();
            // QB-4 round 2: fish rise only in clear water, never in the grey below the tailings seep.
            if (!WaterSurface.NearClear(spot, Mathf.Max(3f, _group.Radius), out var water))
            {
                return;
            }

            var heading = Quaternion.Euler(0f, (float)(_random.NextDouble() * 360f), 0f) * Vector3.forward;
            transform.position = water - (Vector3.up * 0.15f);
            transform.rotation = Quaternion.LookRotation(heading);
            Show(_about);
            Leap(water + (heading * 0.7f) - (Vector3.up * 0.15f), 0.45f, 0.6f);
        }

        /// <summary>Starts a flight along a curve to a landing spot: wings out and beating.</summary>
        private void Fly(Vector3 to, float height)
        {
            var distance = Vector3.Distance(Flat(transform.position), Flat(to));
            var speed = _group.Kind switch { "sparrow" => 6f, "heron" => 4f, "owl" => 5f, _ => 6.5f };
            Leap(to, height, Mathf.Max(0.6f, distance / speed));
            Folded(false);
        }

        private void Leap(Vector3 to, float height, float seconds)
        {
            _arcFrom = transform.position;
            _arcTo = to;
            _arcHeight = height;
            _arcSeconds = seconds;
            _arcStart = Time.time;
            var flat = Flat(to - transform.position);
            if (flat.sqrMagnitude > 1e-4f)
            {
                transform.rotation = Quaternion.LookRotation(flat.normalized);
            }
        }

        private void Arc()
        {
            var t = Mathf.Clamp01((Time.time - _arcStart) / Mathf.Max(0.01f, _arcSeconds));
            var along = _way == Way.Fly || _way == Way.Wade ? Mathf.SmoothStep(0f, 1f, t) : t;
            var position = Vector3.Lerp(_arcFrom, _arcTo, along) + (Vector3.up * (4f * _arcHeight * t * (1f - t)));
            var dir = position - transform.position;
            transform.position = position;
            if (_way == Way.Swim && dir.sqrMagnitude > 1e-6f)
            {
                transform.rotation = Quaternion.LookRotation(dir.normalized); // a leaping fish follows its curve
            }

            if (_wings.Count > 0)
            {
                // Wing beats: quick and full at take-off, slower with glides as the flight goes on.
                var beats = _group.Kind switch { "sparrow" => 14f, "heron" => 2.6f, "owl" => 4f, _ => 6f };
                var glide = t > 0.35f && t < 0.8f && _group.Kind != "sparrow" ? 0.35f : 1f;
                var flap = Mathf.Sin(Time.time * beats * Mathf.PI * 2f) * 55f * glide;
                var axis = transform.forward;
                foreach (var (wing, rest, side) in _wings)
                {
                    var local = wing.parent.InverseTransformDirection(axis);
                    wing.localRotation = Quaternion.AngleAxis(flap * side, local) * rest;
                }
            }

            if (t >= 1f)
            {
                _arcStart = -1f;
                foreach (var (wing, rest, _) in _wings)
                {
                    wing.localRotation = rest;
                }

                Folded(true);
                _target = transform.position;
                _pauseUntil = Time.time + 2f + (float)(_random.NextDouble() * 6f);
                if (_way == Way.Swim)
                {
                    Show(false);
                }
                else if (_way == Way.Hop && WaterSurface.Near(transform.position, 0.6f, out _))
                {
                    // In the water: gone for a while.
                    Show(false);
                    _pauseUntil = Time.time + 15f;
                }
            }
        }

        /// <summary>A slow breath for whatever is standing still.</summary>
        private void Breathe()
        {
            if (_model != null && _way != Way.Swim)
            {
                var s = 1f + (Mathf.Sin((Time.time * 1.7f) + transform.position.x) * 0.015f);
                _model.localScale = new Vector3(1f, s, 1f);
            }
        }

        private void Folded(bool folded)
        {
            if (_folded != null)
            {
                _folded.gameObject.SetActive(folded);
            }

            foreach (var (wing, _, _) in _wings)
            {
                wing.gameObject.SetActive(!folded);
            }
        }

        private void Show(bool shown)
        {
            if (_shown == shown)
            {
                return;
            }

            _shown = shown;
            foreach (var renderer in _renderers)
            {
                if (renderer != null)
                {
                    renderer.enabled = shown;
                }
            }
        }

        private void SwarmOn(bool on)
        {
            _shown = on;
            if (_swarm == null)
            {
                return;
            }

            if (on && !_swarm.isPlaying)
            {
                _swarm.Play();
            }
            else if (!on && _swarm.isPlaying)
            {
                _swarm.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private Vector3 PatchPoint()
        {
            var angle = (float)(_random.NextDouble() * Mathf.PI * 2f);
            var reach = (float)_random.NextDouble() * _group.Radius;
            return Ground(_home + new Vector3(Mathf.Cos(angle) * reach, 0f, Mathf.Sin(angle) * reach));
        }

        private Vector3 HeadSide() => _head != null && _head.parent != null ? _head.parent.InverseTransformDirection(transform.right) : Vector3.right;

        private Vector3 HeadUp() => _head != null && _head.parent != null ? _head.parent.InverseTransformDirection(Vector3.up) : Vector3.up;

        private static Vector3? LookPoint()
        {
            var camera = Camera.main;
            if (camera == null)
            {
                return null;
            }

            return camera.transform.position + (camera.transform.forward * 16f);
        }

        private Vector3 Ground(Vector3 at)
        {
            if (_group != null && (_group.Kind == "crow" || _group.Kind == "owl"))
            {
                // Crows and owls sit on whatever is highest there (a roof ridge, a branch); on open fields, the ground.
                return Physics.Raycast(new Vector3(at.x, 60f, at.z), Vector3.down, out var roof, 90f, ~0, QueryTriggerInteraction.Ignore) ? roof.point : at;
            }

            if (_group != null && _group.Kind == "heron" && WaterSurface.Near(at, 6f, out var water))
            {
                // The shallows: from the bank (where the patch is) a little way into the water, standing on the bottom
                // there with the water no higher than its knees.
                var towardsBank = new Vector3(at.x - water.x, 0f, at.z - water.z);
                var spot = towardsBank.sqrMagnitude > 0.01f ? water + (towardsBank.normalized * 1.6f) : water;
                var bottom = Physics.RaycastAll(new Vector3(spot.x, 60f, spot.z), Vector3.down, 90f, ~0, QueryTriggerInteraction.Ignore);
                var floor = bottom.Length > 0 ? bottom.Min(h => h.point.y) : water.y - 0.2f;
                return new Vector3(spot.x, Mathf.Max(floor, water.y - 0.2f), spot.z);
            }

            if (NavMesh.SamplePosition(new Vector3(at.x, at.y + 1f, at.z), out var hit, 3f, NavMesh.AllAreas))
            {
                return hit.position;
            }

            // Off the walkable ground (a bank, the valley's slopes): the ground under it.
            return Physics.Raycast(new Vector3(at.x, 60f, at.z), Vector3.down, out var ground, 90f, ~0, QueryTriggerInteraction.Ignore) ? ground.point : at;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
