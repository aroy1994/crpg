using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Movement;
using UnityEngine;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// FF-16: a thing in the scene that can be used in a fight (data: Data/CombatProps). The fight picks it up as a
    /// <see cref="CombatProp"/>; once used, this shows it: the barrel rolls and tips, the lamp drops, the stall goes
    /// over (and blocks lines through it, so it is cover), the brazier spills.
    /// </summary>
    public sealed class CombatPropView : MonoBehaviour
    {
        [SerializeField] private string propId;
        [SerializeField] private string kindId;
        [SerializeField, Tooltip("A few words for the hover (\"Hanging lamp\").")] private string displayName;
        [SerializeField, Tooltip("The soft additive particle material for spilled fire (the kit's campfire flames).")] private Material fireMaterial;

        private bool _shown;
        private Vector3 _home;
        private Quaternion _homeRotation;

        public string PropId { get => propId; set => propId = value; }

        public string KindId { get => kindId; set => kindId = value; }

        public string DisplayName { get => displayName; set => displayName = value; }

        public Material FireMaterial { get => fireMaterial; set => fireMaterial = value; }

        /// <summary>The fight's prop for this thing (null outside a fight).</summary>
        public CombatProp Prop { get; private set; }

        public static IEnumerable<CombatProp> AllIn(FeetConversion feet, CombatWorldSettingsData settings)
        {
            foreach (var view in FindObjectsByType<CombatPropView>(FindObjectsSortMode.None).Where(v => v.isActiveAndEnabled))
            {
                var kind = settings.Kind(view.kindId);
                if (kind == null)
                {
                    continue;
                }

                var at = view.transform.position;
                var data = new CombatPropData { Id = view.propId, Kind = view.kindId, Name = view.displayName, At = new List<float> { at.x, at.z } };
                view.Prop = new CombatProp(data, kind, new GroundPoint(feet.ToFeet(at.x), feet.ToFeet(at.z)));
                view._shown = false;
                view._home = view.transform.position;
                view._homeRotation = view.transform.rotation;
                yield return view.Prop;
            }
        }

        private void Update()
        {
            if (Prop == null || _shown || !Prop.Used)
            {
                return;
            }

            _shown = true;
            switch (kindId)
            {
                case "stall":
                    // Over on its side: its colliders now cross the lines behind it.
                    transform.rotation = _homeRotation * Quaternion.Euler(80f, 0f, 0f);
                    break;
                case "lamp":
                    transform.position = new Vector3(_home.x, GroundY(_home), _home.z);
                    transform.rotation = _homeRotation * Quaternion.Euler(0f, 0f, 70f);
                    break;
                case "barrel":
                case "cart":
                    transform.position = _home + (transform.forward * 1.2f);
                    if (kindId == "barrel")
                    {
                        transform.rotation = _homeRotation * Quaternion.Euler(0f, 0f, 90f);
                    }

                    break;
                case "brazier":
                    transform.rotation = _homeRotation * Quaternion.Euler(0f, 0f, 75f);
                    break;
            }
        }

        /// <summary>Back as it was (a new fight here, or a reload).</summary>
        public void Restore()
        {
            if (_shown)
            {
                transform.SetPositionAndRotation(_home, _homeRotation);
                _shown = false;
            }
        }

        private static float GroundY(Vector3 at) =>
            Physics.Raycast(new Vector3(at.x, at.y + 0.2f, at.z), Vector3.down, out var hit, 20f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : at.y - 2f;
    }

    /// <summary>FF-16: fire and water on the ground while a fight's zones from props last (light, flame, a sheen of water).</summary>
    public sealed class CombatZoneVisuals : MonoBehaviour
    {
        private readonly Dictionary<object, GameObject> _shown = new Dictionary<object, GameObject>();

        public static CombatZoneVisuals Instance { get; private set; }

        private void Awake() => Instance = this;

        private void Update()
        {
            var combat = FindAnyObjectByType<CombatController>();
            var encounter = combat != null && combat.InCombat ? combat.Encounter : null;
            if (encounter == null && _shown.Count == 0)
            {
                // QB-13: nothing burning and no fight: the lists below were new garbage every frame of exploring.
                return;
            }

            var live = encounter == null ? new List<Crpg.Game.Combat.Spells.SpellZone>()
                : encounter.Zones.Where(z => !z.IsOver && (z.Data.TerrainTags.Contains("fire") || z.Data.TerrainTags.Contains("water"))).ToList();
            foreach (var gone in _shown.Keys.Where(k => !live.Contains(k)).ToList())
            {
                Destroy(_shown[gone]);
                _shown.Remove(gone);
            }

            foreach (var zone in live.Where(z => !_shown.ContainsKey(z)))
            {
                var feet = combat.Feet;
                var at = new Vector3(feet.ToUnits(zone.Area.Origin.X), 0f, feet.ToUnits(zone.Area.Origin.Z));
                at.y = Physics.Raycast(at + (Vector3.up * 30f), Vector3.down, out var hit, 60f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : 0f;
                _shown[zone] = zone.Data.TerrainTags.Contains("fire") ? Fire(at, feet.ToUnits(zone.Area.SizeFeet)) : Water(at, feet.ToUnits(zone.Area.SizeFeet));
            }
        }

        private static GameObject Fire(Vector3 at, float radius)
        {
            var root = new GameObject("Burning Oil (FF-16)");
            root.transform.position = at;
            var light = new GameObject("Fire").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = Vector3.up * 0.7f;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.52f, 0.22f);
            light.range = radius * 4f;
            light.intensity = 2.6f;
            var flames = new GameObject("Flames").AddComponent<ParticleSystem>();
            flames.transform.SetParent(root.transform, false);
            flames.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var main = flames.main;
            main.startLifetime = 0.7f;
            main.startSpeed = 1.4f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.3f, 0.9f), new Color(1f, 0.35f, 0.1f, 0.7f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = flames.emission;
            emission.rateOverTime = 60f * radius;
            var shape = flames.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            var colour = flames.colorOverLifetime;
            colour.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.15f), 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0f, 1f) });
            colour.color = fade;
            var renderer = flames.GetComponent<ParticleSystemRenderer>();
            var material = FindObjectsByType<CombatPropView>(FindObjectsSortMode.None).Select(v => v.FireMaterial).FirstOrDefault(m => m != null);
            renderer.sharedMaterial = material != null ? material : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { color = new Color(1f, 0.6f, 0.25f) };
            return root;
        }

        private static GameObject Water(Vector3 at, float radius)
        {
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Flood Water (FF-16)";
            Destroy(disc.GetComponent<Collider>());
            disc.transform.position = at + (Vector3.up * 0.03f);
            disc.transform.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.25f, 0.33f, 0.36f, 1f) };
            material.SetFloat("_Smoothness", 0.9f);
            disc.GetComponent<Renderer>().material = material;
            return disc;
        }
    }
}
