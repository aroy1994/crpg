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
    /// QB-9: the ground is read under the foot itself (<see cref="GroundSounds.Resolve"/>: a laid patch, a named piece
    /// such as a bridge deck, river water, a roofed area's floor, the painted ground's grass, earth, mud or gravel);
    /// each walker steps by its ancestry's profile (a halfling higher, lighter and quicker, a dwarf lower, heavier and
    /// booted); and the party and armed fighters add a layer for what they wear, with a rustle of gear every few steps.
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

            /// <summary>QB-9: the walker's step profile and what it wears (null: townsfolk, who make the ground step alone).</summary>
            public WalkerSizeData Size = new WalkerSizeData();
            public string Wear;
            public int Steps;
        }

        private readonly Dictionary<NavMeshAgent, Walker> _walkers = new Dictionary<NavMeshAgent, Walker>();
        private AreaZone[] _zones = new AreaZone[0];
        private AreaData _sceneArea;
        private Transform _ears;
        private float _nextRefresh;
        private GroundIndex _ground;
        private readonly GroundClues _clues = new GroundClues();

        /// <summary>QB-9: the pitch of the last footstep's size, before the cue's own spread (tests).</summary>
        public float LastSizePitch { get; private set; } = 1f;

        /// <summary>QB-9: the wear layer played with the last footstep, or null (tests).</summary>
        public string LastWearCue { get; private set; }

        /// <summary>QB-9: the ground the last footstep was on (tests).</summary>
        public string LastSurface { get; private set; }

        private static FootstepSettingsData Settings =>
            ContentSource.Registry?.OfType<SettingsData>().Select(s => s.Soundscape?.Footsteps).FirstOrDefault(f => f != null) ?? new FootstepSettingsData();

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

                var steps = walker.Cadence.Advance(agent.velocity.magnitude, agent.transform.lossyScale.y * (float)walker.Size.Stride, Time.deltaTime);
                if (steps > 0)
                {
                    Step(agent.transform.position, walker);
                }
            }
        }

        private void Step(Vector3 at, Walker walker)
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

            var settings = Settings;
            LastSurface = SurfaceAt(at, settings);
            LastCue = Footsteps.CueFor(LastSurface);
            var size = walker.Size ?? new WalkerSizeData();
            var volume = walker.Volume * (float)size.Volume;
            LastVolume = volume;
            LastSizePitch = (float)size.Pitch;
            StepsPlayed++;
            var heard = volume * Mathf.Sqrt(near);
            AudioDirector.Play(LastCue, at, heard, LastSizePitch);

            // QB-9: what the walker wears, under the ground step; a dwarf's boots whatever he wears; gear every few steps.
            LastWearCue = null;
            if (walker.Wear != null)
            {
                LastWearCue = Footsteps.WearStepCue(walker.Wear);
                AudioDirector.Play(LastWearCue, at, heard * (float)settings.WearVolume, LastSizePitch);
                walker.Steps++;
                if (walker.Steps % System.Math.Max(1, settings.FoleyEvery) == 0)
                {
                    AudioDirector.Play(Footsteps.WearFoleyCue(walker.Wear), at, heard * (float)settings.FoleyVolume, LastSizePitch);
                }
            }

            if (size.Boots && walker.Wear != Footsteps.Armour)
            {
                AudioDirector.Play(AudioIds.FootstepBoot, at, heard * (float)settings.WearVolume, LastSizePitch);
            }
        }

        /// <summary>QB-9: the ground under a foot (see <see cref="GroundSounds.Resolve"/>).</summary>
        public string SurfaceAt(Vector3 at, FootstepSettingsData settings)
        {
            var scene = SceneManager.GetActiveScene();
            if (_ground == null || _ground.Scene != scene)
            {
                _ground = GroundIndex.Read(scene, settings);
            }

            _clues.Patch = Crpg.Unity.World.SurfacePatch.At(at);
            _clues.ObjectSurface = _ground.PieceAt(at);
            _clues.Wading = Crpg.Unity.World.WaterSurface.Near(at, 1.2f, out var water) && at.y <= water.y + (float)settings.WaterDepth && at.y > water.y - 1.5f;
            _clues.Area = AreaAt(at);
            _clues.Painted = _ground.PaintedAt(at, out var layers) ? layers : (GroundLayers?)null;
            return GroundSounds.Resolve(_clues, settings);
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
                if (_walkers.TryGetValue(agent, out var known))
                {
                    Describe(agent, known); // armour put on or taken off since
                    continue;
                }

                var volume = VolumeFor(agent);
                if (volume > 0f)
                {
                    var walker = new Walker { Agent = agent, Volume = volume };
                    Describe(agent, walker);
                    _walkers[agent] = walker;
                }
            }

            foreach (var gone in _walkers.Keys.Where(a => a == null || !seen.Contains(a)).ToList())
            {
                _walkers.Remove(gone);
            }
        }

        /// <summary>
        /// QB-9: the walker's step profile (by its ancestry when it is in the party, else by its figure's size) and what
        /// it wears (the party by its armour; armed fighters in boots and leather; townsfolk no layer at all).
        /// </summary>
        private static void Describe(NavMeshAgent agent, Walker walker)
        {
            var settings = Settings;
            string ancestry = null;
            var member = agent.GetComponentInParent<Crpg.Unity.Movement.PartyMember>();
            var party = Crpg.Unity.Session.GameSession.Party;
            if (member != null && party != null && member.Slot >= 0 && member.Slot < party.Members.Count)
            {
                ancestry = party.Members[member.Slot].Build?.AncestryId;
            }

            walker.Size = Footsteps.SizeOf(settings, ancestry, agent.transform.lossyScale.y);
            var view = agent.GetComponentInParent<CombatantView>();
            if (view == null)
            {
                walker.Wear = null;
                return;
            }

            var character = view.Combatant?.Creature as Crpg.Rules.Creatures.Character;
            walker.Wear = view.Side == CombatSide.Party || character != null
                ? Footsteps.WearOf(character?.Armor?.Name, character?.Armor?.ProficiencyKey)
                : Footsteps.Leather;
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
