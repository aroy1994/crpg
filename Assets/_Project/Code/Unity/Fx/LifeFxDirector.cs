using System.Collections.Generic;
using Crpg.Game.Exploration;
using Crpg.Game.Fx;
using Crpg.Game.World;
using Crpg.Unity.Combat;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Crpg.Unity.Fx
{
    /// <summary>
    /// QB-6: runs the scene's small life effects within the budget. A few times a second it reads the hour, the weather,
    /// the wind and the mist, turns each ambient emitter up or down by its gate (pausing those off screen or far off),
    /// throws rain splashes on the ground around the camera, puffs the breath of the figures nearest the camera when
    /// it's cold, and gives the Marked their frost. The builder puts one in every story scene; a scene built before
    /// QB-6 gets one when it opens.
    /// </summary>
    public sealed class LifeFxDirector : MonoBehaviour
    {
        /// <summary>Seconds between ticks.</summary>
        public const float TickSeconds = 0.25f;

        /// <summary>Rain splashes per tick at full rain on High (about 110 a second).</summary>
        public const int SplashesPerTick = 28;

        public const float SplashRadius = 13f;

        private static readonly Color BreathColor = new Color(0.86f, 0.88f, 0.9f);
        private static readonly Color SplashColor = new Color(0.75f, 0.8f, 0.85f);

        private readonly List<Animator> _figures = new List<Animator>();
        private readonly Dictionary<Animator, float> _nextBreath = new Dictionary<Animator, float>();
        private readonly List<(Animator Figure, float Distance)> _nearest = new List<(Animator, float)>();
        private readonly Plane[] _frustum = new Plane[6];
        private float _nextTick;
        private float _nextScan;

        public static LifeFxDirector Instance { get; private set; }

        public EffectPlace Place { get; private set; }

        /// <summary>For tests and screenshots: the breath showing now (0-1) and the splashes thrown in the last tick.</summary>
        public float BreathNow { get; private set; }

        public int SplashesLastTick { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        /// <summary>A story scene (one with combat) built before QB-6 still gets a director.</summary>
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Instance != null || !scene.IsValid())
            {
                return;
            }

            var combat = FindAnyObjectByType<CombatController>();
            if (combat != null)
            {
                new GameObject("Effects (life)").AddComponent<LifeFxDirector>();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            Place = LifeEffects.PlaceFor(gameObject.scene.name);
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
            foreach (var combat in FindObjectsByType<CombatController>(FindObjectsSortMode.None))
            {
                if (combat.GetComponent<CombatAccents>() == null)
                {
                    combat.gameObject.AddComponent<CombatAccents>();
                }
            }
        }

        private void Update()
        {
            if (Time.time < _nextTick)
            {
                return;
            }

            _nextTick = Time.time + TickSeconds;
            FxEmitters.SetLevel(Crpg.Unity.Settings.GraphicsQuality.Current);
            var budget = FxEmitters.Budget;
            var camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            GeometryUtility.CalculateFrustumPlanes(camera, _frustum);
            var focus = Focus(camera);
            var clock = GameSession.PartyForScene()?.Clock.Minutes ?? RoutineWalker.NoClockMinutes;
            var hour = TimeOfDay.HourOfDay(clock);
            var weather = WeatherDirector.Instance != null ? WeatherDirector.Instance.Showing : WeatherKind.Clear;
            // A room in an outdoor scene (the Lucky Strike, the homes) is warm and dry.
            var indoors = Place == EffectPlace.Outdoors && HomeInterior.At(new Vector3(focus.x, 0f, focus.z)) != null;
            var rain = WeatherDirector.Instance != null && Place == EffectPlace.Outdoors && !indoors ? WeatherDirector.Instance.RainAmount : 0f;
            var nature = NatureDirector.Instance;

            foreach (var ambient in AmbientFx.All)
            {
                ambient.Tick(budget, Strength(ambient.Gate, hour, rain, nature), _frustum, focus);
            }

            Splashes(focus, rain, budget);
            BreathNow = (Place == EffectPlace.Outdoors && !indoors) || Place == EffectPlace.ElderCold
                ? LifeEffects.Breath(hour, weather, nature != null ? nature.FrostNow : 0f, Place)
                : 0f;
            if (Time.time >= _nextScan)
            {
                _nextScan = Time.time + 3f;
                Scan();
            }

            Breath(focus, budget);
        }

        private float Strength(AmbientGate gate, double hour, float rain, NatureDirector nature)
        {
            switch (gate)
            {
                case AmbientGate.Hearth: return LifeEffects.HearthSmoke(hour);
                case AmbientGate.ForgeWork: return LifeEffects.ForgeWorking(hour) ? 1f : 0f;
                case AmbientGate.Drips: return LifeEffects.Drips(rain, Place == EffectPlace.Outdoors ? WeatherDirector.Wetness : 0f);
                case AmbientGate.Mist: return nature != null ? nature.MistNow : 0f;
                case AmbientGate.Wind: return Mathf.Clamp01(0.2f + NatureDirector.WindStrength * 1.6f);
                default: return 1f;
            }
        }

        /// <summary>Where the camera looks on the ground (the culling and the splashes centre on it).</summary>
        private static Vector3 Focus(Camera camera)
        {
            var ray = new Ray(camera.transform.position, camera.transform.forward);
            if (Physics.Raycast(ray, out var hit, 300f, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.point;
            }

            var ground = new Plane(Vector3.up, Vector3.zero);
            return ground.Raycast(ray, out var along) ? ray.GetPoint(along) : camera.transform.position;
        }

        // ---- Rain splashes ----

        private void Splashes(Vector3 focus, float rain, EffectBudget budget)
        {
            SplashesLastTick = 0;
            if (rain < 0.05f)
            {
                return;
            }

            var count = Mathf.RoundToInt(SplashesPerTick * rain * budget.SplashScale);
            for (var i = 0; i < count; i++)
            {
                var offset = Random.insideUnitCircle * SplashRadius;
                var from = new Vector3(focus.x + offset.x, focus.y + 25f, focus.z + offset.y);
                if (!Physics.Raycast(from, Vector3.down, out var hit, 60f, ~0, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                // Only on the ground near the focus: not on a roof the cutaway hides, nor down a well.
                if (Mathf.Abs(hit.point.y - focus.y) > 2.5f)
                {
                    continue;
                }

                var at = hit.point + (hit.normal * 0.03f);
                FxEmitters.Emit(FxRecipe.Splash, at, (Vector3.up * Random.Range(0.9f, 1.5f)) + (Random.insideUnitSphere * 0.4f), Random.Range(0.025f, 0.045f), Random.Range(0.18f, 0.28f), SplashColor * new Color(1f, 1f, 1f, 0.55f));
                SplashesLastTick++;
            }
        }

        // ---- Breath and the Mark ----

        private void Scan()
        {
            _figures.Clear();
            foreach (var animator in FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                if (animator.isActiveAndEnabled && animator.isHuman && animator.avatar != null)
                {
                    _figures.Add(animator);
                }
            }

            foreach (var mark in FindObjectsByType<Crpg.Unity.Story.MarkIndicator>(FindObjectsSortMode.None))
            {
                if (mark.GetComponent<MarkFrost>() == null)
                {
                    mark.gameObject.AddComponent<MarkFrost>();
                }
            }
        }

        private void Breath(Vector3 focus, EffectBudget budget)
        {
            if (BreathNow < 0.05f || budget.BreathFigures <= 0)
            {
                return;
            }

            _nearest.Clear();
            foreach (var figure in _figures)
            {
                if (figure == null || !figure.isActiveAndEnabled)
                {
                    continue;
                }

                var d = Vector3.Distance(figure.transform.position, focus);
                if (d < 22f && GeometryUtility.TestPlanesAABB(_frustum, new Bounds(figure.transform.position + Vector3.up, Vector3.one * 2f)))
                {
                    _nearest.Add((figure, d));
                }
            }

            _nearest.Sort((a, b) => a.Distance.CompareTo(b.Distance));
            for (var i = 0; i < _nearest.Count && i < budget.BreathFigures; i++)
            {
                var figure = _nearest[i].Figure;
                if (_nextBreath.TryGetValue(figure, out var next) && Time.time < next)
                {
                    continue;
                }

                _nextBreath[figure] = Time.time + Random.Range(3.2f, 4.4f);
                var head = figure.GetBoneTransform(HumanBodyBones.Head);
                if (head == null || !FxEmitters.TryBurst(1.8f))
                {
                    continue;
                }

                var forward = figure.transform.forward;
                var mouth = head.position + (forward * 0.13f) - (Vector3.up * 0.06f);
                var color = BreathColor * new Color(1f, 1f, 1f, 0.2f * BreathNow);
                for (var k = 0; k < 3; k++)
                {
                    FxEmitters.Emit(FxRecipe.Breath, mouth, (forward * Random.Range(0.25f, 0.4f)) + (Vector3.up * 0.06f) + (Random.insideUnitSphere * 0.05f), Random.Range(0.08f, 0.13f), Random.Range(1.2f, 1.7f), color);
                }
            }
        }
    }
}
