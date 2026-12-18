using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.World;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-5: comfort in the scene. In the rain, a party member with no cloak or hood looks soaked (darker, as if
    /// wet through) and a soaked companion grumbles once a wet spell; nothing worse. At the mine's shift hours the
    /// Compact's crews change at the gate and someone nearby says so. The weather director adds this to its scene.
    /// </summary>
    public sealed class ComfortDirector : MonoBehaviour
    {
        /// <summary>How much darker a soaked figure looks.</summary>
        public const float SoakedShade = 0.72f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Color = Shader.PropertyToID("_Color");

        private readonly HashSet<string> _grumbled = new HashSet<string>();
        private readonly Dictionary<Renderer, bool> _shaded = new Dictionary<Renderer, bool>();
        private ComfortSettingsData _settings;
        private float _next;
        private int _lastHour = -1;
        private MaterialPropertyBlock _block;

        /// <summary>Who looks soaked now, by slot (for tests).</summary>
        public IReadOnlyList<bool> Soaked => _soaked;

        private readonly List<bool> _soaked = new List<bool>();

        private void Start()
        {
            _settings = ContentSource.Registry != null ? Comfort.Settings(ContentSource.Registry) : new ComfortSettingsData();
            Comfort.RainingNow = _ => WeatherDirector.Instance != null && WeatherDirector.Instance.Showing == WeatherKind.Rain;
        }

        private void Update()
        {
            if (Time.unscaledTime < _next)
            {
                return;
            }

            _next = Time.unscaledTime + 0.5f;
            Refresh();
        }

        /// <summary>Looks again now (tests call it).</summary>
        public void Refresh()
        {
            var party = GameSession.PartyForScene();
            var controller = FindAnyObjectByType<PartyController>();
            if (party == null || controller == null || _settings == null)
            {
                return;
            }

            var raining = WeatherDirector.Instance != null && WeatherDirector.Instance.Showing == WeatherKind.Rain;
            if (!raining)
            {
                _grumbled.Clear();
            }

            _soaked.Clear();
            for (var slot = 0; slot < controller.Members.Count && slot < party.Members.Count; slot++)
            {
                var member = party.Members[slot];
                var soaked = Comfort.IsSoaked(_settings, member, raining);
                _soaked.Add(soaked);
                Shade(controller.Members[slot].gameObject, soaked);
                if (soaked && _grumbled.Add(member.Build.Id) && Comfort.Grumble(_settings, member, new System.Random()) is string line)
                {
                    AmbientBarks.SayOver(controller.Members[slot].transform, line);
                }
            }

            ShiftHorn(party);
        }

        private void ShiftHorn(Crpg.Game.Party.PartyState party)
        {
            var hour = Activities.Hour(party);
            if (hour != _lastHour && _lastHour >= 0 && Comfort.IsShiftChange(_settings, hour) && !string.IsNullOrEmpty(_settings.ShiftBark)
                && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == SceneNames.Silverdell)
            {
                AmbientBarks.Cue(_settings.ShiftBark);
            }

            _lastHour = hour;
        }

        private void Shade(GameObject figure, bool soaked)
        {
            _block ??= new MaterialPropertyBlock();
            foreach (var renderer in figure.GetComponentsInChildren<Renderer>())
            {
                if (renderer is ParticleSystemRenderer || renderer.sharedMaterial == null)
                {
                    continue;
                }

                _shaded.TryGetValue(renderer, out var was);
                if (was == soaked)
                {
                    continue;
                }

                _shaded[renderer] = soaked;
                if (!soaked)
                {
                    renderer.SetPropertyBlock(null);
                    continue;
                }

                var material = renderer.sharedMaterial;
                var colorId = material.HasProperty(BaseColor) ? BaseColor : material.HasProperty(Color) ? Color : -1;
                if (colorId < 0)
                {
                    continue;
                }

                var c = material.GetColor(colorId);
                renderer.GetPropertyBlock(_block);
                _block.SetColor(colorId, new UnityEngine.Color(c.r * SoakedShade, c.g * SoakedShade, c.b * SoakedShade, c.a));
                renderer.SetPropertyBlock(_block);
            }
        }
    }
}
