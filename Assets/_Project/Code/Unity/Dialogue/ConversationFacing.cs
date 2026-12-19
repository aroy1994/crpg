using System.Collections.Generic;
using Crpg.Game.Movement;
using Crpg.Unity.Movement;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.Dialogue
{
    /// <summary>
    /// PT-2 (item 7): people turn to each other when they talk. When a conversation starts, the person and the hero
    /// turn smoothly to face each other; on every line, whoever speaks faces the hero (or the hero faces whoever they
    /// answer) and everyone else in the conversation (the party, earlier speakers) faces the speaker. A bark aimed at
    /// the party does the same, and a companion's bark turns the rest of the party to them. Turns are smooth
    /// (<see cref="Facing.Step"/>), never a snap, and a body that's walking is left alone until it stops.
    /// </summary>
    /// <remarks>
    /// Playtest 2026-12-19 #3: it runs after the other late updates (a fire turning someone toward it, a use spot
    /// settling them), and while a conversation lasts everyone in it is held facing their target, so a schedule, a
    /// haggle or a settle that turns them away is turned back. The one talked to stops walking (and their agent stops
    /// steering their facing) until it ends. Someone seated, lying down or kneeling isn't spun on the spot: they keep
    /// their pose and look round with the head and shoulders instead (<see cref="LookTarget"/>, drawn by the idle life).
    /// </remarks>
    [DefaultExecutionOrder(200)]
    public sealed class ConversationFacing : MonoBehaviour
    {
        /// <summary>Party members farther than this from the hero don't join in (meters).</summary>
        public const float JoinRange = 12f;

        /// <summary>A turn not done by then is dropped (a bark's turn toward someone who walked off).</summary>
        public const float GiveUpSeconds = 4f;

        private static ConversationFacing _instance;

        private readonly Dictionary<Transform, Turn> _turns = new Dictionary<Transform, Turn>();
        private readonly List<Transform> _cast = new List<Transform>();
        private readonly List<Transform> _done = new List<Transform>();
        private readonly List<Transform> _held = new List<Transform>();
        private readonly List<(NavMeshAgent agent, bool stopped, bool rotates)> _paused = new List<(NavMeshAgent, bool, bool)>();
        private Transform _partner;
        private bool _talking;

        private struct Turn
        {
            public Transform Target;
            public float Started;
        }

        private static ConversationFacing Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new GameObject("Conversation Facing").AddComponent<ConversationFacing>();
                }

                return _instance;
            }
        }

        /// <summary>The one the hero is talking with now (tests look at it), or null.</summary>
        public static Transform Partner => _instance != null ? _instance._partner : null;

        /// <summary>True while this body still has a turn to finish (or is held facing someone in a conversation).</summary>
        public static bool IsTurning(Transform body) => _instance != null && body != null && _instance._turns.ContainsKey(body);

        /// <summary>True while any body has somewhere to face or look (so per-figure lookups can be skipped).</summary>
        public static bool Any => _instance != null && _instance._turns.Count > 0;

        /// <summary>
        /// Playtest #3: who this body should be looking at now (a conversation or a bark), or null. Someone who can't
        /// turn (seated, kneeling) looks with the head and shoulders; a standing one faces them and looks straight on.
        /// </summary>
        public static Transform LookTarget(Transform body) =>
            _instance != null && body != null && _instance._turns.TryGetValue(body, out var turn) && Upright(body) ? turn.Target : null;

        /// <summary>
        /// Playtest #3: someone who keeps their pose rather than turning on the spot: seated on a bench, chair, stool,
        /// pew or steps, in a bed, or kneeling or praying. They look round with the head and shoulders instead.
        /// </summary>
        public static bool KeepsPose(Transform body)
        {
            if (body == null)
            {
                return false;
            }

            var life = body.GetComponent<NamedLife>();
            if (life != null && life.Using != null && !life.IsWalking && (System.Linq.Enumerable.Contains(Crpg.Data.UseKinds.Seats, life.Using.Kind) || Lying(body)))
            {
                return true;
            }

            var figure = body.GetComponentInChildren<Crpg.Unity.Art.FigureAnimator>();
            return figure != null && figure.Pose != Crpg.Game.Animation.StoryPose.Standing;
        }

        // ---- Conversations ----

        /// <summary>A conversation started with someone (their name; null or empty for a story scene with nobody yet).</summary>
        public static void Began(string partnerName)
        {
            var self = Instance;
            self._talking = true;
            self._cast.Clear();
            self._partner = Find(partnerName);
            var hero = Hero();
            StopWalking(hero);
            if (self._partner != null && hero != null)
            {
                self.Join(self._partner);
                self.Pause(self._partner);
                TurnTo(self._partner, hero);
                TurnTo(hero, self._partner);
            }
        }

        /// <summary>A line is said (the speaker's name as Yarn has it; null or empty for narration and the Mark).</summary>
        public static void Line(string speakerName)
        {
            if (_instance == null || !_instance._talking)
            {
                return;
            }

            var self = _instance;
            var speaker = Find(speakerName);
            var hero = Hero();
            if (speaker == null || hero == null)
            {
                return;
            }

            if (self._partner == null && speaker != hero && speaker.GetComponentInParent<PartyMember>() == null)
            {
                // A story scene with nobody named at the start: the first one to speak is who the hero is talking to.
                self._partner = speaker;
            }

            self.Join(speaker);
            self.Pause(speaker);
            self.FaceSpeaker(speaker, hero);
        }

        /// <summary>The conversation is over: turns still under way finish, and nobody is held.</summary>
        public static void Ended()
        {
            if (_instance == null)
            {
                return;
            }

            _instance._talking = false;
            _instance._partner = null;
            _instance._cast.Clear();
            _instance.Resume();
        }

        // ---- Barks ----

        /// <summary>Someone says a line to the party (a greeting): they face the hero, and the party turns to them.</summary>
        public static void BarkAtParty(Transform speaker)
        {
            var hero = Hero();
            var body = BodyOf(speaker);
            if (hero == null || body == null || body == hero)
            {
                return;
            }

            TurnTo(body, hero);
            foreach (var member in Party(hero))
            {
                TurnTo(member, body);
            }
        }

        /// <summary>A party member says something to the others (banter, a grumble): the rest of the party turns to them.</summary>
        public static void PartyBark(Transform speaker)
        {
            var hero = Hero();
            var body = BodyOf(speaker);
            if (hero == null || body == null)
            {
                return;
            }

            foreach (var member in Party(hero))
            {
                if (member != body)
                {
                    TurnTo(member, body);
                }
            }

            if (body != hero)
            {
                TurnTo(hero, body);
            }
        }

        // ---- Turning ----

        /// <summary>
        /// Starts (or retargets) a smooth turn of <paramref name="body"/> toward <paramref name="target"/>. Someone lying
        /// down isn't turned, except the hero in a conversation: QA 0.1.10 H-11, waking in the chapel the hero is on the
        /// floor when Father Tobin first speaks, so the turn waits and is made once they're up.
        /// </summary>
        public static void TurnTo(Transform body, Transform target)
        {
            if (body == null || target == null || body == target || (!Upright(body) && !WaitsToTurn(body)))
            {
                return;
            }

            Instance._turns[body] = new Turn { Target = target, Started = Time.time };
        }

        /// <summary>The hero, down in a conversation: their turn is kept until they get up.</summary>
        private static bool WaitsToTurn(Transform body) => _instance != null && _instance._talking && body == Hero();

        /// <summary>
        /// QA 0.1.10 H-11: a story scene that starts as the hero walks (a trigger on the way, like Dace's) stops them, so
        /// they don't walk on through it with their back to whoever is talking. Not during an arrival's few steps in
        /// (the camera is still easing then), which the scene transition finishes on its own.
        /// </summary>
        private static void StopWalking(Transform hero)
        {
            var member = hero != null ? hero.GetComponent<PartyMember>() : null;
            if (member == null || Crpg.Unity.Session.SceneTransition.CameraEasing || Crpg.Unity.Session.SceneTransition.Busy)
            {
                return;
            }

            var agent = member.Agent;
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh && agent.hasPath)
            {
                agent.ResetPath();
            }
        }

        private void FaceSpeaker(Transform speaker, Transform hero)
        {
            // Everyone in it: the hero first, then whoever the hero is talking with, then the rest.
            var people = new List<Transform> { hero };
            if (_partner != null && !people.Contains(_partner))
            {
                people.Add(_partner);
            }

            foreach (var each in _cast)
            {
                if (each != null && !people.Contains(each))
                {
                    people.Add(each);
                }
            }

            foreach (var member in Party(hero))
            {
                if (!people.Contains(member))
                {
                    people.Add(member);
                }
            }

            var targets = Facing.WhoFacesWhom(people.Count, people.IndexOf(speaker), 0, _partner != null ? people.IndexOf(_partner) : -1);
            for (var i = 0; i < people.Count; i++)
            {
                if (targets[i] >= 0)
                {
                    TurnTo(people[i], people[targets[i]]);
                }
            }
        }

        /// <summary>
        /// Playtest #3: someone spoken to while walking stops where they are, and their agent stops steering their
        /// facing, until the conversation ends (then they carry on where they were going). Party members are left alone.
        /// </summary>
        private void Pause(Transform body)
        {
            var agent = body != null ? body.GetComponent<NavMeshAgent>() : null;
            if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh || body.GetComponentInParent<PartyMember>() != null
                || _paused.Exists(p => p.agent == agent))
            {
                return;
            }

            _paused.Add((agent, agent.isStopped, agent.updateRotation));
            agent.isStopped = true;
            agent.updateRotation = false;
        }

        private void Resume()
        {
            foreach (var (agent, stopped, rotates) in _paused)
            {
                if (agent != null)
                {
                    agent.updateRotation = rotates;
                    if (agent.isActiveAndEnabled && agent.isOnNavMesh)
                    {
                        agent.isStopped = stopped;
                    }
                }
            }

            _paused.Clear();
        }

        /// <summary>Playtest #3: in a conversation, its people stay facing (or looking at) their target until it ends.</summary>
        private bool Holds(Transform body, Transform hero)
        {
            if (!_talking || body == null)
            {
                return false;
            }

            return body == hero || _cast.Contains(body) || _held.Contains(body);
        }

        /// <summary>In a bed or on a bedroll: they neither turn nor look round (a head turned about the upright would roll).</summary>
        public static bool Lying(Transform body)
        {
            var life = body != null ? body.GetComponent<NamedLife>() : null;
            return life != null && life.Using != null && !life.IsWalking
                && (life.Using.Kind == Crpg.Data.UseKinds.Bed || life.Using.Kind == Crpg.Data.UseKinds.Bedroll);
        }

        private void Join(Transform body)
        {
            if (body != null && !_cast.Contains(body) && body.GetComponentInParent<PartyMember>() == null)
            {
                _cast.Add(body);
            }
        }

        private void LateUpdate()
        {
            if (_turns.Count == 0)
            {
                return;
            }

            _done.Clear();
            _held.Clear();
            var hero = _talking ? Hero() : null;
            if (hero != null)
            {
                _held.AddRange(Party(hero));
            }

            foreach (var pair in _turns)
            {
                var body = pair.Key;
                var turn = pair.Value;
                var held = Holds(body, hero);
                if (body == null || turn.Target == null || !body.gameObject.activeInHierarchy
                    || (!Upright(body) && !(held && body == hero))
                    || (!held && Time.time - turn.Started > GiveUpSeconds + (_talking ? 30f : 0f)))
                {
                    _done.Add(body);
                    continue;
                }

                if (!Upright(body))
                {
                    // QA 0.1.10 H-11: the hero, still on the floor in a conversation: the turn waits for them to get up.
                    continue;
                }

                if (KeepsPose(body))
                {
                    // Seated, abed or kneeling: no spin on the spot; the idle life turns the head and shoulders to the
                    // target while this entry lasts (the conversation, or a bark's few seconds).
                    continue;
                }

                if (Walking(body))
                {
                    // Their own feet turn them while they walk; pick the turn up once they stop.
                    continue;
                }

                var toward = Facing.YawToward(Ground(body.position), Ground(turn.Target.position));
                if (toward == null)
                {
                    _done.Add(body);
                    continue;
                }

                var yaw = Facing.Step(body.eulerAngles.y, toward.Value, Time.deltaTime);
                body.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (!held && Mathf.Abs(Facing.Delta(yaw, toward.Value)) <= Facing.Settled)
                {
                    _done.Add(body);
                }
            }

            foreach (var body in _done)
            {
                _turns.Remove(body);
            }
        }

        private void OnDestroy()
        {
            Resume();
            if (_instance == this)
            {
                _instance = null;
            }
        }

        // ---- Who is who ----

        /// <summary>The hero's body (the party's leader), or null.</summary>
        public static Transform Hero()
        {
            var party = FindAnyObjectByType<PartyController>();
            return party != null && party.Leader != null ? party.Leader.transform : null;
        }

        /// <summary>
        /// The body of the person with this name: a party member, or someone to talk to (by full name, by first and
        /// last name as "Foreman Coombs" is "Foreman Jory Coombs", or by first name as "Dace" is "Dace Hollin"); the
        /// nearest to the hero when several match. Null when nobody here has that name.
        /// </summary>
        public static Transform Find(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            var hero = Hero();
            var from = hero != null ? hero.position : Vector3.zero;
            Transform best = null;
            var bestScore = int.MaxValue;
            var bestDistance = float.MaxValue;

            void Consider(Component candidate, string candidateName)
            {
                var score = Crpg.Game.Dialogue.SpeakerNames.Match(name, candidateName);
                if (score < 0)
                {
                    return;
                }

                var body = BodyOf(candidate.transform);
                var distance = (body.position - from).sqrMagnitude;
                if (score < bestScore || (score == bestScore && distance < bestDistance))
                {
                    best = body;
                    bestScore = score;
                    bestDistance = distance;
                }
            }

            var party = FindAnyObjectByType<PartyController>();
            if (party != null)
            {
                foreach (var member in party.Members)
                {
                    if (member != null && member.isActiveAndEnabled)
                    {
                        Consider(member, member.DisplayName);
                    }
                }
            }

            foreach (var candidate in FindObjectsByType<Interactable>(FindObjectsInactive.Exclude))
            {
                if (candidate.Kind == InteractableKind.Talk && IsPerson(candidate.transform))
                {
                    Consider(candidate, candidate.DisplayName);
                }
            }

            return best;
        }

        /// <summary>
        /// True for someone who can turn: a party member, a townsperson or walker, or a person in a story scene (a
        /// capsule or a dressed figure). A notice, a plaque or a well clicked to "talk" to is not.
        /// </summary>
        public static bool IsPerson(Transform part)
        {
            if (part == null)
            {
                return false;
            }

            if (part.GetComponentInParent<PartyMember>() != null || part.GetComponentInParent<NamedLife>() != null || part.GetComponentInParent<RoutineWalker>() != null)
            {
                return true;
            }

            return part.GetComponent<CapsuleCollider>() != null || part.GetComponentInChildren<Animator>() != null;
        }

        /// <summary>The thing to turn for a speaker: the townsperson, walker or party member that owns it, else itself.</summary>
        public static Transform BodyOf(Transform part)
        {
            if (part == null)
            {
                return null;
            }

            var member = part.GetComponentInParent<PartyMember>();
            if (member != null)
            {
                return member.transform;
            }

            var life = part.GetComponentInParent<NamedLife>();
            if (life != null)
            {
                return life.transform;
            }

            var walker = part.GetComponentInParent<RoutineWalker>();
            return walker != null ? walker.transform : part;
        }

        private static IEnumerable<Transform> Party(Transform hero)
        {
            var party = FindAnyObjectByType<PartyController>();
            if (party == null)
            {
                yield break;
            }

            foreach (var member in party.Members)
            {
                if (member != null && member.isActiveAndEnabled && member.transform != hero
                    && (member.transform.position - hero.position).sqrMagnitude <= JoinRange * JoinRange)
                {
                    yield return member.transform;
                }
            }
        }

        /// <summary>Someone lying down (Dace under the prop) or knocked down isn't turned like a standing person.</summary>
        private static bool Upright(Transform body)
        {
            if (Vector3.Dot(body.up, Vector3.up) < 0.9f)
            {
                return false;
            }

            // QA 0.1.10 H-7: someone a story scene has thrown down (Coombs at the blast) lies where they fell.
            var casualty = body.GetComponent<Crpg.Unity.Story.StoryCasualty>();
            if (casualty != null && casualty.IsDown)
            {
                return false;
            }

            var figure = body.GetComponentInChildren<Crpg.Unity.Art.FigureAnimator>();
            return figure == null || (!figure.StoryDown && !figure.ShowsDown);
        }

        private static bool Walking(Transform body)
        {
            var agent = body.GetComponent<NavMeshAgent>();
            return agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh && agent.velocity.sqrMagnitude > 0.04f;
        }

        private static GroundPoint Ground(Vector3 at) => new GroundPoint(at.x, at.z);
    }
}
