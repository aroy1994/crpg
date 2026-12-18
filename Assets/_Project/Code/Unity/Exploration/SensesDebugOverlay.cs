using System.Collections.Generic;
using Crpg.Game.Sneaking;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Crpg.Unity.Exploration
{
    /// <summary>
    /// GG-0, developer switch only: F8 draws each watcher's view (a fan of its sight range, coloured by its state) and,
    /// around each party figure, how far its steps carry right now. Off in release builds.
    /// </summary>
    public sealed class SensesDebugOverlay : MonoBehaviour
    {
        private const int ArcPoints = 16;
        private const int RingPoints = 24;
        private readonly List<LineRenderer> _lines = new List<LineRenderer>();
        private Material _material;

        /// <summary>Drawn now (F8 toggles; tests set it).</summary>
        public static bool Show { get; set; }

        /// <summary>How many shapes are on screen (tests).</summary>
        public int Drawn { get; private set; }

        private void Update()
        {
            if (!DeveloperMode.IsOn)
            {
                Show = false;
            }
            else if (Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame)
            {
                Show = !Show;
            }

            var used = 0;
            var director = WatchDirector.Instance;
            var exploration = ExplorationController.Instance;
            if (Show && director != null && exploration != null)
            {
                var settings = director.Settings;
                var perUnit = exploration.FeetPerUnit;
                foreach (var (who, state, wary) in director.Watching())
                {
                    var half = (float)(wary ? settings.AlertViewHalfAngle : settings.ViewHalfAngle);
                    var radius = (float)settings.SightFeet / perUnit;
                    var line = Line(used++);
                    line.positionCount = ArcPoints + 2;
                    var origin = who.position + (Vector3.up * 0.1f);
                    line.SetPosition(0, origin);
                    for (var i = 0; i <= ArcPoints; i++)
                    {
                        var angle = Mathf.Lerp(-half, half, i / (float)ArcPoints);
                        line.SetPosition(i + 1, origin + (Quaternion.Euler(0f, angle, 0f) * who.forward * radius));
                    }

                    line.loop = true;
                    line.startColor = line.endColor = Colour(state);
                }

                foreach (var figure in exploration.PartyViews)
                {
                    if (figure == null || !figure.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    var feet = director.HearingFeetOf(figure);
                    if (feet <= 0f)
                    {
                        continue;
                    }

                    var line = Line(used++);
                    line.positionCount = RingPoints;
                    line.loop = true;
                    for (var i = 0; i < RingPoints; i++)
                    {
                        var angle = i * Mathf.PI * 2f / RingPoints;
                        line.SetPosition(i, figure.transform.position + (Vector3.up * 0.1f) + (new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * feet / perUnit));
                    }

                    line.startColor = line.endColor = new Color(0.4f, 0.7f, 1f, 0.8f);
                }
            }

            for (var i = used; i < _lines.Count; i++)
            {
                _lines[i].enabled = false;
            }

            Drawn = used;
        }

        private static Color Colour(AlertState state) =>
            state == AlertState.Alert ? new Color(1f, 0.25f, 0.2f, 0.9f)
            : state == AlertState.Searching ? new Color(1f, 0.65f, 0.2f, 0.9f)
            : state == AlertState.Suspicious ? new Color(1f, 0.95f, 0.5f, 0.9f)
            : new Color(0.6f, 1f, 0.6f, 0.7f);

        private LineRenderer Line(int index)
        {
            while (_lines.Count <= index)
            {
                var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (_material == null && shader != null)
                {
                    _material = new Material(shader);
                }

                var line = new GameObject("Senses (debug)").AddComponent<LineRenderer>();
                line.transform.SetParent(transform, false);
                line.material = _material;
                line.widthMultiplier = 0.06f;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                _lines.Add(line);
            }

            _lines[index].enabled = true;
            return _lines[index];
        }
    }
}
