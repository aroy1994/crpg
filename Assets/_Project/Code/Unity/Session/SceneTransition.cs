using System.Collections;
using System.Collections.Generic;
using Crpg.Game.Movement;
using Crpg.Game.Travel;
using Crpg.Unity.Movement;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.Session
{
    /// <summary>
    /// PT-2 (item 8): every scene change is a fade to black and back, never a drop. Leaving through a door, gate or
    /// ladder, the hero walks to it, opens or climbs it (the Mixamo clips, <see cref="StoryClips"/>) and the screen
    /// fades; the loading card covers the load. Arriving, the party starts a couple of steps back from the spawn point
    /// and walks in through the way they came, the camera eases in from a little farther out, and the place's name
    /// shows (<see cref="Title"/>). A spawn point marked <see cref="PassageKind.Wake"/> opens on black with the hero
    /// lying down, for the scene's own conversation to fade in and get them up.
    /// The plain rules (kinds, timings, the walk-in point) are in <see cref="Passages"/>. Tests and tools that call
    /// <see cref="GameSession.Travel"/> directly still change scene at once.
    /// </summary>
    public sealed class SceneTransition : MonoBehaviour
    {
        private static SceneTransition _instance;

        private float _black;
        private float _titleShownAt = float.NegativeInfinity;
        private Coroutine _leaving;

        /// <summary>True from the moment the hero heads for a way out until the new scene has started.</summary>
        public static bool Busy => _instance != null && _instance._leaving != null;

        /// <summary>How black the screen is from leaving (0 clear, 1 black). Tests look at it.</summary>
        public static float Black => _instance != null ? _instance._black : 0f;

        /// <summary>The place's name shown on arriving (the UI draws it), or null.</summary>
        public static string Title { get; private set; }

        /// <summary>How visible the place's name is now, 0 to 1.</summary>
        public static float TitleAlpha
        {
            get
            {
                if (_instance == null || string.IsNullOrEmpty(Title))
                {
                    return 0f;
                }

                var t = Time.unscaledTime - _instance._titleShownAt;
                if (t < 0f || t > Passages.TitleSeconds)
                {
                    return 0f;
                }

                return Mathf.Clamp01(Mathf.Min(t / 0.6f, (Passages.TitleSeconds - t) / 0.9f));
            }
        }

        /// <summary>The last arrival's kind and the spawn it came in at (tests look at them).</summary>
        public static PassageKind LastArrival { get; private set; }

        public static string LastArrivalSpawn { get; private set; }

        private static SceneTransition Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("Scene Transition");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<SceneTransition>();
                }

                return _instance;
            }
        }

        // ---- Leaving ----

        /// <summary>
        /// Leaves through a way out: the hero walks to <paramref name="through"/>, opens or climbs it, the screen fades,
        /// then the scene changes. Returns false (and does nothing) when already leaving.
        /// </summary>
        public static bool Leave(string scene, string spawn, Transform through, PassageKind kind)
        {
            if (Busy)
            {
                return false;
            }

            var self = Instance;
            self._leaving = self.StartCoroutine(self.Leaving(scene, spawn, through, kind));
            return true;
        }

        /// <summary>A scene change with no way to walk through (the travel map, a story's <c>travel</c>): fade, then go.</summary>
        public static bool Cut(string scene, string spawn) => Leave(scene, spawn, null, PassageKind.Road);

        private IEnumerator Leaving(string scene, string spawn, Transform through, PassageKind kind)
        {
            // A story scene may already have faded to black (the opening's last line): carry on from there.
            _black = Mathf.Max(_black, Stage.FadeAmount);
            var leader = FindAnyObjectByType<PartyController>()?.Leader;
            if (through != null && leader != null && _black < 0.99f)
            {
                yield return WalkTo(leader, through.position);
                ConversationFaceTo(leader.transform, through);
                yield return new WaitForSeconds(0.25f);
                var clip = kind == PassageKind.Door ? StoryClips.OpenDoor
                    : kind == PassageKind.Gate ? StoryClips.OpenGate
                    : kind == PassageKind.Ladder ? StoryClips.ClimbStart
                    : null;
                var animator = StoryClips.Of(leader);
                if (StoryClips.Has(animator, clip))
                {
                    // The fade starts while the door is still swinging, so the walk through happens in the dark.
                    yield return StoryClips.Play(animator, clip, 0.6f);
                }
                else if (kind != PassageKind.Ladder)
                {
                    // No clip yet: a step on into the doorway reads as going through.
                    leader.MoveTo(through.position + ((through.position - leader.transform.position).normalized * 1f), 2.5f);
                }
            }

            yield return FadeTo(1f, Passages.FadeOutSeconds);
            GameSession.Travel(scene, spawn);
            // The loading card goes up with the load and covers it; without one (a bare test scene) stay black until
            // the arrival fades back.
            yield return null;
            if (Crpg.Unity.Interface.HudLayout.LoadingCardShown)
            {
                _black = 0f;
            }

            _leaving = null;
        }

        private static IEnumerator WalkTo(PartyMember leader, Vector3 way)
        {
            if (!NavMesh.SamplePosition(way, out var hit, 3f, NavMesh.AllAreas))
            {
                yield break;
            }

            var flat = hit.position - leader.transform.position;
            flat.y = 0f;
            if (flat.magnitude <= 1.2f || !leader.MoveTo(hit.position, 1f))
            {
                yield break;
            }

            var start = Time.time;
            while (leader != null && leader.IsMoving && Time.time - start < Passages.WalkToExitSeconds)
            {
                yield return null;
            }
        }

        private static void ConversationFaceTo(Transform body, Transform target) => Crpg.Unity.Dialogue.ConversationFacing.TurnTo(body, target);

        private IEnumerator FadeTo(float to, float seconds)
        {
            var from = _black;
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                _black = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }

            _black = to;
        }

        // ---- Arriving ----

        /// <summary>
        /// The party has just been placed at the spawn point it travelled to (called by <see cref="PartyController"/>
        /// as a scene starts; not for a loaded save, nor for a story's <c>move_party</c>).
        /// </summary>
        public static void Arrive(PartyController party, SpawnPoint spawn)
        {
            if (party == null || spawn == null)
            {
                return;
            }

            var self = Instance;
            var kind = Passages.Resolve(spawn.Arrival, spawn.Id, spawn.name);
            LastArrival = kind;
            LastArrivalSpawn = spawn.Id;
            self.StartCoroutine(self.Arriving(party, spawn, kind));
        }

        private IEnumerator Arriving(PartyController party, SpawnPoint spawn, PassageKind kind)
        {
            if (kind == PassageKind.Wake)
            {
                // Opens on black, lying down: the scene's conversation fades in and gets the hero up.
                Stage.SetFade(1f);
                Stage.PartyLie(party);
                _black = 0f;
                StartCoroutine(KeepLying(party));
                StartCoroutine(WakeIfNobodyDoes());
            }
            else
            {
                WalkIn(party, spawn, kind);
                StartCoroutine(EaseCamera(party));
                if (_black > 0f)
                {
                    StartCoroutine(FadeTo(0f, Passages.FadeInSeconds));
                }
            }

            // The place's name, once the loading card has gone.
            var wait = Time.unscaledTime + 8f;
            while ((Crpg.Unity.Interface.HudLayout.Loading || Crpg.Unity.Interface.HudLayout.LoadingCardShown) && Time.unscaledTime < wait)
            {
                yield return null;
            }

            if (kind == PassageKind.Wake)
            {
                // Waking: the name comes once there's something to see.
                wait = Time.unscaledTime + 20f;
                while (Stage.FadeAmount > 0.5f && Time.unscaledTime < wait)
                {
                    yield return null;
                }
            }

            if (spawn != null)
            {
                Title = PlaceName(spawn.transform.position);
                _titleShownAt = Time.unscaledTime;
            }
        }

        /// <summary>
        /// A way within one scene (the mine mouth into the adit): the party, just placed at the spawn point, walks in
        /// through it and the camera eases in. The caller does the fade.
        /// </summary>
        public static void WalkInHere(PartyController party, SpawnPoint spawn)
        {
            if (party == null || spawn == null)
            {
                return;
            }

            var self = Instance;
            var kind = Passages.Resolve(spawn.Arrival, spawn.Id, spawn.name);
            WalkIn(party, spawn, kind);
            self.StartCoroutine(EaseCamera(party));
        }

        /// <summary>Every member starts a couple of steps back, outside the way in, and walks to where they were placed.</summary>
        private static void WalkIn(PartyController party, SpawnPoint spawn, PassageKind kind)
        {
            var yaw = spawn.transform.eulerAngles.y;
            for (var i = 0; i < party.Members.Count; i++)
            {
                var member = party.Members[i];
                if (member == null || !member.Agent.isActiveAndEnabled || !member.Agent.isOnNavMesh)
                {
                    continue;
                }

                var end = member.transform.position;
                if (kind == PassageKind.Ladder && i == 0)
                {
                    // Up the ladder into view, then on.
                    var animator = StoryClips.Of(member);
                    if (StoryClips.Has(animator, StoryClips.ClimbTop))
                    {
                        party.StartCoroutine(StoryClips.Play(animator, StoryClips.ClimbTop));
                        continue;
                    }
                }

                var walk = WalkInPath(end, yaw);
                if (walk == null)
                {
                    continue;
                }

                var (from, to) = walk.Value;
                if (i == 0)
                {
                    LastWalkInMeters = Vector3.Distance(new Vector3(from.x, 0f, from.z), new Vector3(to.x, 0f, to.z));
                }

                var flat = to - from;
                flat.y = 0f;
                member.Agent.Warp(from);
                member.transform.rotation = Quaternion.LookRotation(flat.normalized);
                if (member.MoveTo(to, 1f))
                {
                    party.StartCoroutine(DropIfMoved(member, to));
                }
            }
        }

        /// <summary>
        /// A walk in is only a few steps of scene dressing: if the member is placed somewhere else meanwhile (a load, a
        /// warp, a scripted scene) or given another order, it must not carry on toward the entrance.
        /// </summary>
        private static IEnumerator DropIfMoved(PartyMember member, Vector3 to)
        {
            var last = member != null ? member.transform.position : Vector3.zero;
            var until = Time.time + 8f;
            while (member != null && Time.time < until)
            {
                yield return null;
                if (member == null || !member.Agent.isActiveAndEnabled || !member.Agent.isOnNavMesh)
                {
                    yield break;
                }

                var agent = member.Agent;
                var at = member.transform.position;
                var jumped = (at - last).sqrMagnitude > 1f; // farther in one frame than anyone walks
                last = at;
                var target = agent.destination - to;
                target.y = 0f;
                if (!agent.pathPending && target.sqrMagnitude > 0.25f)
                {
                    yield break; // a new order: it is theirs now
                }

                if (jumped)
                {
                    agent.ResetPath();
                    yield break;
                }

                if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.05f)
                {
                    yield break;
                }
            }
        }

        /// <summary>How far the leader walked in on the last arrival (meters). Tests look at it.</summary>
        public static float LastWalkInMeters { get; private set; }

        /// <summary>
        /// Where a walk in starts and ends. It starts <see cref="Passages.WalkInMeters"/> back from the placed spot, or
        /// as far back as the NavMesh goes (a spawn just inside a door has the wall right behind it); a walk cut short
        /// that way goes on past the spot instead, so it's always a few visible steps. Null when there's no clear
        /// straight walk at all.
        /// </summary>
        private static (Vector3 from, Vector3 to)? WalkInPath(Vector3 end, float yaw)
        {
            if (!NavMesh.SamplePosition(end, out var here, 1f, NavMesh.AllAreas))
            {
                return null;
            }

            end = here.position;
            var back = Passages.WalkInStart(new GroundPoint(end.x, end.z), yaw);
            var wanted = new Vector3(back.X, end.y, back.Z);
            var from = wanted;
            if (NavMesh.Raycast(end, wanted, out var edge, NavMesh.AllAreas))
            {
                // Stopped by the edge of the walkable ground: start just inside it.
                from = Vector3.MoveTowards(edge.position, end, 0.05f);
            }
            else if (NavMesh.SamplePosition(wanted, out var onGround, 0.5f, NavMesh.AllAreas))
            {
                from = onGround.position;
            }

            var along = end - from;
            along.y = 0f;
            var short_ = Passages.WalkInMeters - along.magnitude;
            var to = end;
            if (short_ > 0.05f)
            {
                // Walk on past the spot by what the wall took off the start.
                var forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                var further = end + (forward * short_);
                to = NavMesh.Raycast(end, further, out var stop, NavMesh.AllAreas) ? Vector3.MoveTowards(stop.position, end, 0.05f) : further;
            }

            var walk = to - from;
            walk.y = 0f;
            return walk.magnitude < 0.8f || NavMesh.Raycast(from, to, out _, NavMesh.AllAreas) ? null : (from, to);
        }

        private static IEnumerator EaseCamera(PartyController party)
        {
            var rig = FindAnyObjectByType<IsometricCameraRig>();
            // One ease at a time: a second one would take the first one's eased-out distance as the settled view.
            if (rig == null || CameraEasing)
            {
                yield break;
            }

            CameraEasing = true;
            var settled = rig.Distance;
            rig.Distance = settled * Passages.CameraStartScale;
            var from = rig.Distance;
            for (var t = 0f; t < Passages.CameraEaseSeconds && rig != null; t += Time.deltaTime)
            {
                // The loading card is still up for the first of it: start the ease when the scene shows.
                if (Crpg.Unity.Interface.HudLayout.Loading)
                {
                    t = 0f;
                }

                rig.Distance = Mathf.Lerp(from, settled, Mathf.SmoothStep(0f, 1f, t / Passages.CameraEaseSeconds));
                yield return null;
            }

            if (rig != null)
            {
                rig.Distance = settled;
            }

            CameraEasing = false;
        }

        /// <summary>
        /// The party's bodies can be swapped or dressed just after a scene starts (a character's own model): keep them
        /// lying while the screen is still black, until the scene starts to fade in.
        /// </summary>
        private static IEnumerator KeepLying(PartyController party)
        {
            var until = Time.unscaledTime + 15f;
            var getUps = Stage.GetUps;
            while (party != null && Time.unscaledTime < until && Stage.FadeAmount > 0.99f && Stage.GetUps == getUps)
            {
                Stage.PartyLie(party);
                yield return new WaitForSecondsRealtime(0.1f);
            }
        }

        /// <summary>True while the camera eases in after an arrival (tests wait for it before measuring the view).</summary>
        public static bool CameraEasing { get; private set; }

        /// <summary>A wake scene with no conversation to do it (a scene built without one): fade in and get up anyway.</summary>
        private static IEnumerator WakeIfNobodyDoes()
        {
            var until = Time.unscaledTime + 10f;
            while ((Crpg.Unity.Interface.HudLayout.Loading || Crpg.Unity.Interface.HudLayout.LoadingCardShown) && Time.unscaledTime < until)
            {
                yield return null;
            }

            yield return new WaitForSeconds(2.5f);
            if (Crpg.Unity.Dialogue.DialogueController.IsAnyOpen || Stage.FadeAmount < 0.99f)
            {
                yield break;
            }

            var director = FindAnyObjectByType<StoryDirector>();
            if (director != null && director.PendingCount > 0)
            {
                yield break;
            }

            Instance.StartCoroutine(Stage.Fade(0f, 2f));
            yield return Stage.PartyGetUp(2f);
        }

        /// <summary>The name of the area at a point, else the scene's place name.</summary>
        private static string PlaceName(Vector3 at)
        {
            var area = Crpg.Unity.Exploration.ExplorationController.Instance?.AreaAt(at);
            if (area != null && !string.IsNullOrEmpty(area.Name))
            {
                return area.Name;
            }

            var registry = Crpg.Unity.Content.ContentSource.Registry;
            return registry != null ? Crpg.Game.Story.LoadingTips.PlaceName(registry, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name) : null;
        }

        private void OnGUI()
        {
            if (_black <= 0f)
            {
                return;
            }

            // Drawn last of all, over the HUD: the screen really is black while the scene changes.
            GUI.depth = -1000;
            GUI.color = new Color(0f, 0f, 0f, _black);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
