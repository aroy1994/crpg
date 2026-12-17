using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Audio;
using Crpg.Game.Combat;
using Crpg.Unity.Art;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Crpg.Unity.Audio
{
    /// <summary>
    /// BB-3: footsteps for everyone who walks. It lives on the audio director and watches the scene's NavMeshAgents
    /// rather than sitting on each figure, so scenes built before it need no rebuild. <see cref="FootstepCadence"/>
    /// counts the steps from the distance walked; the ground is the area's surface where the walker stands
    /// (<see cref="Footsteps.SurfaceOf"/>); the party is loudest, townsfolk quietest, and creatures without boots
    /// (rats, oozes, anything not driven as a humanoid figure) make no footsteps at all.
    /// </summary>
    public sealed class FootstepSounds : MonoBehaviour
    {
        /// <summary>Seconds between looks for new walkers and area zones.</summary>
        private const float RefreshEvery = 1f;

        /// <summary>Metres from what the camera looks at beyond which a step isn't played; it fades toward that edge.</summary>
        public const float HearWithin = 26f;

        private sealed class Walker
        {
            public NavMeshAgent Agent;
            public float Volume;
            public readonly FootstepCadence Cadence = new FootstepCadence();
        }

        private readonly Dictionary<NavMeshAgent, Walker> _walkers = new Dictionary<NavMeshAgent, Walker>();
        private AreaZone[] _zones = new AreaZone[0];
        private AreaData _sceneArea;
        private Transform _ears;
        private float _nextRefresh;

        /// <summary>Footsteps asked for since the game started (tests).</summary>
        public int StepsPlayed { get; private set; }

        /// <summary>The cue of the last footstep (tests).</summary>
        public string LastCue { get; private set; }

        /// <summary>How loud the last footstep was against the cue's own volume, before distance (tests).</summary>
        public float LastVolume { get; private set; }

        /// <summary>How many walkers are being followed (tests).</summary>
        public int Walkers => _walkers.Count;

        /// <summary>Looks at the scene again now (tests, after putting a walker in).</summary>
        public void RefreshNow() => Refresh();

        private void Update()
        {
            if (Time.unscaledTime >= _nextRefresh)
            {
                Refresh();
            }

            foreach (var walker in _walkers.Values)
            {
                var agent = walker.Agent;
                if (agent == null || !agent.isActiveAndEnabled)
                {
                    continue;
                }

                var steps = walker.Cadence.Advance(agent.velocity.magnitude, agent.transform.lossyScale.y, Time.deltaTime);
                if (steps > 0)
                {
                    Step(agent.transform.position, walker.Volume);
                }
            }
        }

        private void Step(Vector3 at, float volume)
        {
            var near = 1f;
            if (_ears != null)
            {
                var flat = at - _ears.position;
                flat.y = 0f;
                near = 1f - Mathf.Clamp01(flat.magnitude / HearWithin);
                if (near <= 0f)
                {
                    return;
                }
            }

            // DD-11: a patch of mud or straw underfoot wins over the area's ground.
            LastCue = Footsteps.CueFor(Crpg.Unity.World.SurfacePatch.At(at) ?? Footsteps.SurfaceOf(AreaAt(at)));
            LastVolume = volume;
            StepsPlayed++;
            AudioDirector.Play(LastCue, at, volume * Mathf.Sqrt(near));
        }

        /// <summary>The area a point is in: the smallest zone there, else the first area in data that names this scene.</summary>
        private AreaData AreaAt(Vector3 point)
        {
            AreaZone best = null;
            foreach (var zone in _zones)
            {
                if (zone != null && zone.isActiveAndEnabled && zone.Contains(point) && (best == null || zone.Volume < best.Volume))
                {
                    best = zone;
                }
            }

            var registry = ContentSource.Registry;
            return best != null && registry != null && registry.TryGet<AreaData>(best.AreaId, out var area) ? area : _sceneArea;
        }

        private void Refresh()
        {
            _nextRefresh = Time.unscaledTime + RefreshEvery;
            _zones = FindObjectsByType<AreaZone>(FindObjectsSortMode.None);
            var scene = SceneManager.GetActiveScene().name;
            _sceneArea = ContentSource.Registry?.OfType<AreaData>().FirstOrDefault(a => a.Scene == scene);

            // What the camera looks at is where the player is listening from (the camera itself hangs far overhead).
            var rig = FindAnyObjectByType<IsometricCameraRig>();
            _ears = rig != null ? rig.transform : null;

            var seen = new HashSet<NavMeshAgent>();
            foreach (var agent in FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None))
            {
                seen.Add(agent);
                if (_walkers.ContainsKey(agent))
                {
                    continue;
                }

                var volume = VolumeFor(agent);
                if (volume > 0f)
                {
                    _walkers[agent] = new Walker { Agent = agent, Volume = volume };
                }
            }

            foreach (var gone in _walkers.Keys.Where(a => a == null || !seen.Contains(a)).ToList())
            {
                _walkers.Remove(gone);
            }
        }

        /// <summary>How loud this walker's steps are; 0 for a creature that makes none.</summary>
        public static float VolumeFor(NavMeshAgent agent)
        {
            var view = agent.GetComponentInParent<CombatantView>();
            if (view == null)
            {
                return Footsteps.TownsfolkVolume; // someone of the town on their round
            }

            if (view.Side == CombatSide.Party)
            {
                var creature = view.Combatant?.Creature;
                var armor = (creature as Crpg.Rules.Creatures.Character)?.Armor?.ProficiencyKey;
                return Footsteps.PartyVolume * (creature == null ? 1f : Footsteps.GearScale(creature.Size, armor));
            }

            // A foe or an ally in a fight: only those shown as people (the humanoid drivers) wear boots.
            var person = view.GetComponentInChildren<FigureAnimator>(true) != null || view.GetComponentInChildren<FigureMotion>(true) != null;
            return person ? Footsteps.FighterVolume : 0f;
        }
    }
}
