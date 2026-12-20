using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.World;
using Crpg.Unity.Art;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-7: the companions' own words for places and pastimes (<see cref="CompanionLines"/>): when the party comes near
    /// a line's place, the companion says it over their head, once. One line at a time, with a pause between.
    /// </summary>
    public sealed class CompanionLinesDirector : MonoBehaviour
    {
        public const float CheckSeconds = 0.5f;
        public const float DefaultRadius = 6f;

        /// <summary>A box (a place's name box, an area) counts this much bigger.</summary>
        public const float BoxMargin = 2f;

        /// <summary>Seconds between one companion line and the next.</summary>
        public const float PauseSeconds = 12f;

        /// <summary>
        /// QB-13 (hitch): a place that isn't in this scene is looked for again at most this often. Every line of every place is
        /// checked twice a second, and each miss used to scan every Transform in the scene (20 ms and 4 MB of garbage at the
        /// Deepdelve Gate, where none of Silverdell's places exist).
        /// </summary>
        public const float MissRetrySeconds = 30f;

        private readonly Dictionary<string, Transform> _near = new Dictionary<string, Transform>();
        private readonly Dictionary<string, float> _missedUntil = new Dictionary<string, float>();
        private Transform[] _transforms;
        private ActivitySpot[] _spots;
        private float _scannedUntil;
        private float _next;
        private float _quietUntil;

        public static CompanionLinesDirector Instance { get; private set; }

        /// <summary>The last line said and who said it (for tests).</summary>
        public string LastId { get; private set; }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (Time.unscaledTime < _next)
            {
                return;
            }

            _next = Time.unscaledTime + CheckSeconds;
            if (Time.unscaledTime >= _quietUntil)
            {
                TrySay();
            }
        }

        /// <summary>Says the first line due, if any; true when one was said.</summary>
        public bool TrySay()
        {
            var party = GameSession.PartyForScene();
            var controller = FindAnyObjectByType<PartyController>();
            var leader = controller != null && controller.Leader != null ? controller.Leader.transform : null;
            if (party == null || leader == null || ContentSource.Registry == null || Crpg.Unity.Dialogue.DialogueController.IsAnyOpen
                || Crpg.Unity.Interface.UiPointer.IsMenuOpen())
            {
                return false;
            }

            // Nobody remarks on the scenery mid-fight.
            var exploration = FindAnyObjectByType<Crpg.Unity.Exploration.ExplorationController>();
            if (exploration != null && exploration.Combat != null && exploration.Combat.InCombat)
            {
                return false;
            }

            foreach (var member in controller.Members.Where(m => m != null && m.isActiveAndEnabled))
            {
                var companion = member.GetComponentInChildren<PartyFigure>(true)?.CompanionId;
                if (string.IsNullOrEmpty(companion))
                {
                    continue;
                }

                var line = CompanionLines.Due(party, companion, b => IsNear(b, leader.position)).FirstOrDefault();
                if (line == null)
                {
                    continue;
                }

                CompanionLines.Said(party, line);
                LastId = line.Id;
                var barks = FindAnyObjectByType<AmbientBarks>();
                for (var i = 0; i < line.Lines.Count; i++)
                {
                    if (barks != null)
                    {
                        barks.SayLater(member.transform, line.Lines[i], i * AmbientBarks.PairLineSeconds);
                    }
                }

                _quietUntil = Time.unscaledTime + PauseSeconds + (line.Lines.Count * AmbientBarks.PairLineSeconds);
                return true;
            }

            return false;
        }

        /// <summary>Whether a point is at a line's place: inside its object's box (a little bigger) or within its radius.</summary>
        public bool IsNear(BarkData line, Vector3 at)
        {
            var target = !string.IsNullOrEmpty(line.Spot)
                ? Find(line.Spot, () => AllSpots().FirstOrDefault(s => s != null && s.Id == line.Spot)?.transform)
                : Find(line.Near, () => AllTransforms().FirstOrDefault(t => t != null && t.name == line.Near && t.gameObject.scene == gameObject.scene));
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                return false;
            }

            // Someone who's indoors (or away) isn't there to be talked about.
            if (target.TryGetComponent<NamedLife>(out var life) && !life.IsShown)
            {
                return false;
            }

            var box = target.GetComponent<Collider>();
            if (box != null && string.IsNullOrEmpty(line.Spot) && line.Radius <= 0f)
            {
                var bounds = box.bounds;
                bounds.Expand(new Vector3(BoxMargin * 2f, 100f, BoxMargin * 2f));
                return bounds.Contains(at);
            }

            var flat = target.position - at;
            flat.y = 0f;
            var radius = line.Radius > 0f ? line.Radius : DefaultRadius;
            return flat.sqrMagnitude <= radius * radius;
        }

        // One scene scan serves every missing place for a while, instead of one scan per place.
        private Transform[] AllTransforms()
        {
            if (_transforms == null || Time.unscaledTime >= _scannedUntil)
            {
                _transforms = FindObjectsByType<Transform>(FindObjectsSortMode.None);
                _spots = FindObjectsByType<ActivitySpot>(FindObjectsSortMode.None);
                _scannedUntil = Time.unscaledTime + MissRetrySeconds;
            }

            return _transforms;
        }

        private ActivitySpot[] AllSpots()
        {
            AllTransforms();
            return _spots;
        }

        private Transform Find(string key, System.Func<Transform> find)
        {
            if (string.IsNullOrEmpty(key))
            {
                return null;
            }

            if (_near.TryGetValue(key, out var found) && found != null)
            {
                return found;
            }

            if (_missedUntil.TryGetValue(key, out var until) && Time.unscaledTime < until)
            {
                return null;
            }

            found = find();
            if (found != null)
            {
                _near[key] = found;
                _missedUntil.Remove(key);
            }
            else
            {
                _missedUntil[key] = Time.unscaledTime + MissRetrySeconds;
            }

            return found;
        }
    }
}
