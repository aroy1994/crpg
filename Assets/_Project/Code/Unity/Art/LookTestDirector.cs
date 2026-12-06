using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// A-1 art look test (scene Art_LookTest): not gameplay. Lets you walk the party around the two set pieces,
    /// switch the two lighting presets, cast the test spell and flip the characters between the plain and painted look.
    /// Keys: click = move, 1 = mine corner, 2 = street at dusk, C = cast, T = talk, P = painted look on/off.
    /// </summary>
    public sealed class LookTestDirector : MonoBehaviour
    {
        public enum Preset
        {
            Dungeon,
            TownDusk,
        }

        [System.Serializable]
        public sealed class PresetSetup
        {
            [Tooltip("Everything that belongs to this lighting preset: its Volume (profile) and its lights.")]
            public GameObject root;
            public Transform partySpot;
            public Color ambientSky;
            public Color ambientEquator;
            public Color ambientGround;
            public Color background;
        }

        [SerializeField] private LookTestWalker[] party = new LookTestWalker[0];
        [SerializeField] private Renderer[] characterRenderers = new Renderer[0];
        [SerializeField] private Material[] plainMaterials = new Material[0];
        [SerializeField] private Material[] paintedMaterials = new Material[0];
        [SerializeField] private PresetSetup dungeon = new PresetSetup();
        [SerializeField] private PresetSetup townDusk = new PresetSetup();
        [SerializeField] private Movement.IsometricCameraRig cameraRig;

        [Header("Spell")]
        [SerializeField] private LookTestWalker caster;
        [SerializeField] private Transform target;
        [SerializeField] private GameObject circle;
        [SerializeField] private GameObject bolt;
        [SerializeField] private GameObject hit;
        [SerializeField] private float boltSpeed = 7f;

        private Camera _camera;

        public Preset Current { get; private set; }

        public bool Painted { get; private set; }

        public bool Casting { get; private set; }

        public LookTestWalker[] Party => party;

        private void Start()
        {
            _camera = cameraRig != null ? cameraRig.GetComponentInChildren<Camera>() : Camera.main;
            SetPreset(Preset.Dungeon);
            SetPainted(false);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) GoTo(Preset.Dungeon);
                if (keyboard.digit2Key.wasPressedThisFrame) GoTo(Preset.TownDusk);
                if (keyboard.pKey.wasPressedThisFrame) SetPainted(!Painted);
                if (keyboard.cKey.wasPressedThisFrame) StartCoroutine(Cast());
                if (keyboard.tKey.wasPressedThisFrame) SetTalking(!party[0].Talking);
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && _camera != null
                && Physics.Raycast(_camera.ScreenPointToRay(mouse.position.ReadValue()), out var hitInfo, 200f))
            {
                MoveParty(hitInfo.point);
            }
        }

        /// <summary>Switches the lighting preset and puts the party on that set piece.</summary>
        public void GoTo(Preset preset)
        {
            SetPreset(preset);
            var spot = Setup(preset).partySpot;
            for (var i = 0; i < party.Length; i++)
            {
                party[i].Agent.Warp(spot.position + Formation(spot, i));
                party[i].transform.rotation = spot.rotation;
            }

            cameraRig?.LookAt(spot.position);
        }

        public void SetPreset(Preset preset)
        {
            Current = preset;
            dungeon.root.SetActive(preset == Preset.Dungeon);
            townDusk.root.SetActive(preset == Preset.TownDusk);
            var setup = Setup(preset);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = setup.ambientSky;
            RenderSettings.ambientEquatorColor = setup.ambientEquator;
            RenderSettings.ambientGroundColor = setup.ambientGround;
            if (_camera != null)
            {
                _camera.backgroundColor = setup.background;
            }
        }

        /// <summary>Swaps every character between the plain (URP lit) and painted materials.</summary>
        public void SetPainted(bool painted)
        {
            Painted = painted;
            foreach (var renderer in characterRenderers)
            {
                var materials = renderer.sharedMaterials;
                for (var m = 0; m < materials.Length; m++)
                {
                    var index = System.Array.IndexOf(painted ? plainMaterials : paintedMaterials, materials[m]);
                    if (index >= 0)
                    {
                        materials[m] = painted ? paintedMaterials[index] : plainMaterials[index];
                    }
                }

                renderer.sharedMaterials = materials;
            }
        }

        public void SetTalking(bool talking)
        {
            foreach (var member in party)
            {
                member.Talking = talking;
            }
        }

        public void MoveParty(Vector3 point)
        {
            var leader = party[0].transform;
            var facing = point - leader.position;
            facing.y = 0f;
            var frame = new GameObject().transform;
            frame.SetPositionAndRotation(point, facing.sqrMagnitude > 0.01f ? Quaternion.LookRotation(facing) : leader.rotation);
            for (var i = 0; i < party.Length; i++)
            {
                party[i].Agent.SetDestination(point + Formation(frame, i));
            }

            Destroy(frame.gameObject);
        }

        /// <summary>
        /// The test spell: a magic circle under the caster, a bolt that flies to the dummy, then a hit. Exposes a
        /// pause point for the screenshot (<paramref name="holdMidFlight"/> stops the bolt halfway).
        /// </summary>
        public IEnumerator Cast(bool holdMidFlight = false)
        {
            if (Casting || caster == null || target == null)
            {
                yield break;
            }

            Casting = true;
            caster.Agent.ResetPath();
            caster.TurnToward(target.position);
            caster.Talking = true; // the basic-motions pack has no casting clip: the talk gesture stands in
            circle.transform.position = caster.transform.position + (Vector3.up * 0.05f);
            Play(circle);
            yield return new WaitForSeconds(0.9f);

            var start = caster.transform.position + (Vector3.up * 1.4f * caster.transform.lossyScale.y) + (caster.transform.forward * 0.5f);
            var end = target.position + (Vector3.up * 1.1f);
            bolt.transform.position = start;
            Play(bolt);
            foreach (var trail in bolt.GetComponentsInChildren<TrailRenderer>())
            {
                trail.Clear();
            }

            var travel = Vector3.Distance(start, end) / boltSpeed;
            for (var t = 0f; t < travel; t += Time.deltaTime)
            {
                if (holdMidFlight && t >= travel * 0.5f)
                {
                    bolt.transform.position = Vector3.Lerp(start, end, 0.5f);
                    yield break; // left mid-flight for the screenshot; Casting stays true
                }

                bolt.transform.position = Vector3.Lerp(start, end, t / travel);
                yield return null;
            }

            bolt.SetActive(false);
            hit.transform.position = end;
            Play(hit);
            caster.Talking = false;
            yield return new WaitForSeconds(1.5f);
            circle.SetActive(false);
            hit.SetActive(false);
            Casting = false;
        }

        private static void Play(GameObject effect)
        {
            effect.SetActive(true);
            foreach (var system in effect.GetComponentsInChildren<ParticleSystem>())
            {
                system.Clear();
                system.Play();
            }
        }

        private PresetSetup Setup(Preset preset) => preset == Preset.Dungeon ? dungeon : townDusk;

        /// <summary>A loose 2-by-2 formation behind the point, so the four don't fight over one spot.</summary>
        private static Vector3 Formation(Transform frame, int index)
        {
            return (frame.right * (index % 2 == 0 ? -0.8f : 0.8f)) - (frame.forward * (1.1f * (index / 2)));
        }
    }
}
