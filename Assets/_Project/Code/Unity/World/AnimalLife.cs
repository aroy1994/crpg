using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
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

            var root = new GameObject("Animals");
            foreach (var group in registry.OfType<AnimalSetData>().Where(s => s.Scene == scene).SelectMany(s => s.Groups))
            {
                var model = string.IsNullOrEmpty(group.Model) ? null : Resources.Load<GameObject>(group.Model);
                if (model == null && !DeveloperMode.IsOn)
                {
                    continue; // no model yet: placeholders are for building and testing only
                }

                var random = new System.Random(group.Id.GetHashCode());
                for (var i = 0; i < group.Count; i++)
                {
                    var go = model != null ? Object.Instantiate(model) : Placeholder(group.Kind);
                    go.name = $"{group.Kind} ({group.Id} {i + 1})";
                    go.transform.SetParent(root.transform, false);
                    var animal = go.AddComponent<Animal>();
                    var angle = (float)(random.NextDouble() * Mathf.PI * 2f);
                    var reach = (float)random.NextDouble() * group.Radius;
                    animal.Set(group, new Vector3(group.At[0] + (Mathf.Cos(angle) * reach), 0f, group.At[1] + (Mathf.Sin(angle) * reach)), random.Next());
                    made.Add(animal);
                }
            }

            Debug.Log($"DD-10: {made.Count} animals in {scene} (developer switch {(DeveloperMode.IsOn ? "on" : "off")})");
            return made;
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
                _ => (new Vector3(0.35f, 0.7f, 0.9f), new Color(0.75f, 0.72f, 0.65f)),
            };
            var root = new GameObject(kind);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = shader != null ? new Material(shader) : null;
            material?.SetColor("_BaseColor", color);
            void Part(Vector3 at, Vector3 scale)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(part.GetComponent<Collider>());
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = at;
                part.transform.localScale = scale;
                if (material != null)
                {
                    part.GetComponent<MeshRenderer>().sharedMaterial = material;
                }
            }

            Part(new Vector3(0f, size.y * 0.5f, 0f), new Vector3(size.x, size.y * 0.6f, size.z));
            Part(new Vector3(0f, size.y * 0.85f, size.z * 0.5f), new Vector3(size.x * 0.7f, size.y * 0.35f, size.z * 0.3f));
            return root;
        }
    }

    /// <summary>DD-10: one animal: wanders, pauses, scatters from the party, and settles again.</summary>
    public sealed class Animal : MonoBehaviour
    {
        public const float ScareDistance = 3f;

        private AnimalGroupData _group;
        private Vector3 _home;
        private Vector3 _target;
        private float _pauseUntil;
        private float _fleeUntil;
        private System.Random _random;
        private float _bob;
        private PartyController _party;

        public string Kind => _group?.Kind;

        /// <summary>Running (or flying) from the party right now.</summary>
        public bool Fleeing => Time.time < _fleeUntil;

        private float Speed => _group.Kind switch { "horse" => 1.2f, "dog" => 1.6f, "crow" => 4f, "chicken" => 0.9f, _ => 1.1f };

        public void Set(AnimalGroupData group, Vector3 at, int seed)
        {
            _group = group;
            _random = new System.Random(seed);
            _home = new Vector3(group.At[0], 0f, group.At[1]);
            transform.position = Ground(at);
            transform.rotation = Quaternion.Euler(0f, (float)(_random.NextDouble() * 360f), 0f);
            _target = transform.position;
        }

        private void Update()
        {
            if (_group == null)
            {
                return;
            }

            _party ??= FindAnyObjectByType<PartyController>();
            var leader = _party != null ? _party.Leader : null;
            if (!_group.Tethered && leader != null && Vector3.Distance(Flat(leader.transform.position), Flat(transform.position)) < ScareDistance && !Fleeing)
            {
                // Scatter: away from the party, a little past the patch's edge.
                var away = (Flat(transform.position) - Flat(leader.transform.position)).normalized;
                _target = Ground(transform.position + (away * (_group.Kind == "crow" ? 6f : 4f)));
                _fleeUntil = Time.time + 2.5f;
                _pauseUntil = 0f;
            }

            if (Time.time < _pauseUntil)
            {
                // Pecking or settling: a small bob for birds, stillness for the rest.
                _bob += Time.deltaTime * 6f;
                if (_group.Kind == "chicken" || _group.Kind == "crow")
                {
                    transform.GetChild(0).localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(_bob)) * 25f, 0f, 0f);
                }

                return;
            }

            var step = (Fleeing ? Speed * 2.5f : Speed) * Time.deltaTime;
            var to = _target - transform.position;
            to.y = 0f;
            if (to.magnitude <= step || _group.Tethered)
            {
                transform.position = _target;
                _pauseUntil = Time.time + 1.5f + (float)(_random.NextDouble() * (_group.Kind == "cat" ? 20f : 5f));
                var angle = (float)(_random.NextDouble() * Mathf.PI * 2f);
                var reach = (float)_random.NextDouble() * _group.Radius;
                _target = Ground(_home + new Vector3(Mathf.Cos(angle) * reach, 0f, Mathf.Sin(angle) * reach));
                return;
            }

            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to.normalized), 360f * Time.deltaTime);
            var next = transform.position + (to.normalized * step);
            next.y = Mathf.MoveTowards(transform.position.y, _target.y, step * 3f);
            transform.position = next;
        }

        private Vector3 Ground(Vector3 at)
        {
            if (_group != null && _group.Kind == "crow")
            {
                // Crows sit on whatever is highest there (a roof ridge).
                return Physics.Raycast(new Vector3(at.x, 40f, at.z), Vector3.down, out var roof, 60f, ~0, QueryTriggerInteraction.Ignore) ? roof.point : at;
            }

            return NavMesh.SamplePosition(new Vector3(at.x, 1f, at.z), out var hit, 3f, NavMesh.AllAreas) ? hit.position : at;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
