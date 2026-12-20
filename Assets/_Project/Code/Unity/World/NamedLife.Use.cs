using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Unity.Art;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-A: townsfolk use the place they're at: they sit on the bench, lean on the rail, warm up at the fire, work
    /// the anvil or the washing stone, kneel at a grave. They take a free spot near where their day sends them (never
    /// one someone else has), walk up to it, turn and settle into it, and play its clips: the pose's enter clip, then its
    /// idle (the Animator state each clip names in data). A clip the controller doesn't have (the Mixamo clips are
    /// laptop-only, and a few aren't made yet) borrows its stand-in instead: kneel, pray, talk, idle or the old overhead strike.
    /// </summary>
    public sealed partial class NamedLife
    {
        private static readonly HashSet<int> Parameters = new HashSet<int>();
        private static RuntimeAnimatorController _parametersOf;

        private UseSpot _using;
        private Animator _animator;
        private bool _animatorLooked;
        private float _settleStart = -1f;
        private Quaternion _settleFrom;
        private string _standIn;
        private float _nextStrike;
        private float _talkUntil;
        private LifeClipPlayer _life;
        private string _lifeEnter;
        private string _lifeIdle;
        private string _lifeExit;
        private float _lifeEnterFade = 0.3f;
        private float _lifeExitFade = 0.3f;
        private string _walkAfter;
        private float _walkGiveUp;
        private float? _faceYaw;
        private bool _crowdHome;
        private bool _inCrowd;
        private Vector3 _settlePlaceFrom;
        private bool _lifeSnap;
        private UseSpot _fitted;

        /// <summary>The spot they're using now (null when walking, indoors or simply standing).</summary>
        public UseSpot Using => _using;

        /// <summary>What plays now: "kneel", "pray", "talk", "strike", "idle", or the life clip's state (for tests and the owner's checks).</summary>
        public string Playing => _standIn == Life ? _lifeIdle : _standIn ?? "idle";

        /// <summary>The stand-in word for "a real life clip plays".</summary>
        private const string Life = "life";

        /// <summary>Using a spot, or busy at a task (work, talk, kneel) where they stand.</summary>
        public bool Occupied => _using != null || (Step != null && !string.IsNullOrEmpty(Step.Task) && !_walking && _shown);

        private static ContentRegistry _animationOf;
        private static AnimationLifeData _animation;

        /// <summary>The use-spot poses and life clips (the party's seats read them too).</summary>
        public static AnimationLifeData AnimationSettings => Animation;

        /// <summary>The settings, looked up once per registry (asked every frame).</summary>
        private static AnimationLifeData Animation
        {
            get
            {
                var registry = ContentSource.Registry;
                if (_animation == null || _animationOf != registry)
                {
                    _animationOf = registry;
                    _animation = registry?.OfType<SettingsData>().Select(s => s.WorldLife?.Animation).FirstOrDefault(a => a != null) ?? new AnimationLifeData();
                }

                return _animation;
            }
        }

        /// <summary>The kinds of spot that fit what the day has them doing at this place.</summary>
        private List<string> KindsFor(LifeStep step, string spotId)
        {
            var kinds = new List<string>();
            if (step == null || step.Indoors || step.Activity == ScheduleData.Patrol)
            {
                return kinds;
            }

            var role = (_person?.Role ?? string.Empty).ToLowerInvariant();
            var spot = spotId ?? string.Empty;
            switch (step.Activity)
            {
                case ScheduleData.Work:
                    if (role.Contains("smith"))
                    {
                        kinds.Add(UseKinds.Anvil);
                    }

                    if (role.Contains("wash") || role.Contains("laundr"))
                    {
                        kinds.Add(UseKinds.WashingStone);
                    }

                    if (role.Contains("carpenter") || role.Contains("alchem") || role.Contains("clerk") || role.Contains("cook") || role.Contains("baker"))
                    {
                        kinds.Add(UseKinds.Workbench);
                    }

                    if (role.Contains("guard") || role.Contains("watch") || role.Contains("sergeant") || role.Contains("miner"))
                    {
                        // Guards at rest and idle miners lean on the rail by the gate.
                        kinds.Add(UseKinds.Rail);
                        kinds.Add(UseKinds.Well);
                    }

                    if (role.Contains("priest") || role.Contains("brother") || role.Contains("sister") || role.Contains("bishop"))
                    {
                        kinds.Add(UseKinds.Altar);
                        kinds.Add(UseKinds.Pew);
                    }

                    break;
                case ScheduleData.Meal:
                case ScheduleData.Tavern:
                    kinds.AddRange(new[] { UseKinds.Chair, UseKinds.Stool, UseKinds.Bench, UseKinds.Fire });
                    break;
                case ScheduleData.Wake:
                case ScheduleData.Wander:
                case ScheduleData.Home:
                    if (spot.Contains("graveyard"))
                    {
                        kinds.Add(UseKinds.Grave);
                    }
                    else if (spot.Contains("chapel"))
                    {
                        kinds.AddRange(new[] { UseKinds.Steps, UseKinds.Pew, UseKinds.Altar });
                    }
                    else
                    {
                        kinds.AddRange(new[] { UseKinds.Bench, UseKinds.Stool, UseKinds.Fire, UseKinds.Rail, UseKinds.Well, UseKinds.Steps });
                    }

                    break;
                case ScheduleData.Sleep:
                    kinds.AddRange(new[] { UseKinds.Bedroll, UseKinds.Bed });
                    break;
            }

            if (_person != null && _person.Has("child"))
            {
                // Children don't sit at the anvil or the bar: the steps, the benches and the fire at most.
                kinds.RemoveAll(k => k != UseKinds.Bench && k != UseKinds.Steps && k != UseKinds.Fire);
            }

            return kinds;
        }

        /// <summary>Where they go for a place: a free spot to use near it, else the place itself.</summary>
        private Vector3 UsePoint(string spotId, Vector3 place)
        {
            ReleaseUse();
            if (Step == null || Step.Indoors)
            {
                return place;
            }

            var spot = UseSpot.Best(KindsFor(Step, spotId), place, Animation.SpotSearchRange, this, _person?.Id);
            if (spot == null || !spot.TryClaim(this))
            {
                return place;
            }

            _using = spot;
            return spot.transform.position;
        }

        /// <summary>Indoors for their step, or sent home from a gathering that was full.</summary>
        private bool Hidden => (Step != null && Step.Indoors) || _crowdHome;

        /// <summary>
        /// QB-7: at a gathering place (the Lucky Strike): a seat or a patch of floor of their own (<see cref="CrowdPlaces"/>),
        /// or home when it and its overflow are full. Null for any other place (the old way: a free spot near it, else a
        /// point within it).
        /// </summary>
        private Vector3? CrowdPoint(string spotId)
        {
            _crowdHome = false;
            _inCrowd = false;
            CrowdPlaces.Release(this);
            if (Step == null || Step.Indoors || !CrowdPlaces.IsCrowdPlace(spotId))
            {
                return null;
            }

            ReleaseUse();
            var place = CrowdPlaces.Claim(this, spotId, _seed, wantsSeat: true, force: Step.Pinned);
            if (place == null)
            {
                return null;
            }

            if (place.Value.Home)
            {
                _crowdHome = true;
                return HomePoint();
            }

            _inCrowd = true;
            if (place.Value.Seat != null && place.Value.Seat.TryClaim(this))
            {
                _using = place.Value.Seat;
                return place.Value.Point;
            }

            _faceYaw = place.Value.Yaw;
            return place.Value.Point;
        }

        /// <summary>Their own door (the place they sleep), for an evening the tavern was too full for.</summary>
        private Vector3 HomePoint()
        {
            var home = _schedule?.Slots.FirstOrDefault(s => s.Activity == ScheduleData.Sleep)?.Spots.FirstOrDefault();
            return string.IsNullOrEmpty(home) || home == ScheduleData.Post ? _post : PlaceOf(home);
        }

        private void ReleaseUse()
        {
            if (_using != null)
            {
                _using.Release(this);
                _using = null;
            }

            _settleStart = -1f;
            if (_fitted != null)
            {
                _fitted = null;
                SeatFit.For(FigureAnimator(), transform)?.Stand();
            }
        }

        /// <summary>At the spot: turn to its way and settle (at once when simply put there).</summary>
        private void SettleIntoUse(bool instant)
        {
            if (_using == null && _inCrowd)
            {
                // QB-7: standing in a crowd they stand easy; a word with a neighbour (Mingle) moves their hands now and then.
                SetStandIn("idle");
                return;
            }

            if (_using == null)
            {
                // The smith hammering where he stands still gets the hammering clip, when it's in.
                var task = TaskStandIn();
                SetStandIn(task == "strike" && UseLife(null, Animation.Clip("work.hammer")?.State, null) ? Life : task);
                return;
            }

            if (_using.IsFurnitureSeat && !SeatInReach())
            {
                // QB-10: their walk ended too far from the seat (a crowd, a blocked path): they stand rather than sit on air.
                ReleaseUse();
                SetStandIn("idle");
                return;
            }

            if (instant)
            {
                transform.rotation = _using.transform.rotation;
                if (_using.IsFurnitureSeat)
                {
                    var stand = _using.transform.position;
                    transform.position = new Vector3(stand.x, transform.position.y, stand.z);
                }

                _settleStart = -1f;
            }
            else
            {
                _settleFrom = transform.rotation;
                _settlePlaceFrom = transform.position;
                _settleStart = Time.time;
            }

            // Put there already (out of sight, or a loaded game): seated at once, not sitting down in front of everyone.
            _lifeSnap = instant;

            var pose = Animation.Pose(_using.Kind);
            _lifeEnterFade = pose?.EnterFade ?? 0.3f;
            _lifeExitFade = pose?.ExitFade ?? 0.3f;
            if (pose != null && UseLife(Animation.Clip(pose.Enter)?.State, Animation.Clip(pose.IdleFor(_person?.Id, _using.Id))?.State, Animation.Clip(pose.Exit)?.State))
            {
                SetStandIn(Life);
                return;
            }

            SetStandIn(pose == null ? "idle" : Animation.Clip(pose.Idle)?.StandIn ?? "idle");
        }

        /// <summary>QB-10: near enough the seat's stand point (and the seat near enough that) to sit down here.</summary>
        private bool SeatInReach()
        {
            var stand = _using.transform.position;
            var seat = _using.SeatPoint;
            return Crpg.Game.Animation.SeatPlacement.CanSit(stand.x, stand.z, transform.position.x, transform.position.z, seat.x, seat.z);
        }

        /// <summary>Remembers a pose's life clips when the figure's controller has the idle one.</summary>
        private bool UseLife(string enter, string idle, string exit)
        {
            var animator = FigureAnimator();
            _life ??= animator != null ? new LifeClipPlayer(animator) : null;
            if (_life == null || !_life.CanPlay(idle))
            {
                return false;
            }

            _lifeEnter = enter;
            _lifeIdle = idle;
            _lifeExit = exit;
            return true;
        }

        /// <summary>The stand-in for a slot's task where there's no spot to use.</summary>
        private string TaskStandIn()
        {
            switch (Step?.Task)
            {
                case "kneel": return "kneel";
                case "talk":
                case "buy":
                case "call": return "talk";
                case "hammer": return "strike";
                default: return "idle";
            }
        }

        /// <summary>Every frame while standing: finish settling, keep the clip going, talk when talking.</summary>
        private void TickUse()
        {
            if (_faceYaw != null && !_walking && _settleStart < 0f && !Crpg.Unity.Dialogue.ConversationFacing.IsTurning(transform))
            {
                // QB-7: turning to a neighbour or into the room is a smooth turn, never a snap.
                var yaw = Crpg.Game.Movement.Facing.Step(transform.eulerAngles.y, _faceYaw.Value, Time.deltaTime);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (Mathf.Abs(Crpg.Game.Movement.Facing.Delta(yaw, _faceYaw.Value)) <= Crpg.Game.Movement.Facing.Settled)
                {
                    _faceYaw = null;
                }
            }

            if (_settleStart >= 0f && _using != null)
            {
                var t = Mathf.Clamp01((Time.time - _settleStart) / Mathf.Max(0.05f, Animation.SettleSeconds));
                transform.rotation = Quaternion.Slerp(_settleFrom, _using.transform.rotation, t);
                if (_using.IsFurnitureSeat)
                {
                    // QB-10: the last step onto the seat's stand point while turning to sit (the walk stops within a pace of it).
                    var stand = _using.transform.position;
                    var from = new Vector3(_settlePlaceFrom.x, transform.position.y, _settlePlaceFrom.z);
                    transform.position = Vector3.Lerp(from, new Vector3(stand.x, transform.position.y, stand.z), Mathf.SmoothStep(0f, 1f, t));
                }

                if (t >= 1f)
                {
                    _settleStart = -1f;
                }
            }

            if (_walking || !_shown)
            {
                Drive("idle");
                return;
            }

            // Far from the party: idle only (and the Animator culls what's off screen).
            var leader = Leader();
            var near = leader == null || (leader.position - transform.position).sqrMagnitude <= Animation.FullAnimationRange * Animation.FullAnimationRange;
            var play = Time.time < _talkUntil && _standIn != "strike" && _standIn != Life ? "talk" : _standIn ?? "idle";
            Drive(near ? play : "idle");
        }

        private void SetStandIn(string standIn) => _standIn = standIn;

        /// <summary>
        /// QB-7: someone seated (or at any pose with a getting-up clip) gets up through it before walking off, instead of
        /// sliding away while the clip blends out. True while they're still getting up (the walk waits); the walk is
        /// remembered and made once they're up (or after the pose's <see cref="UsePoseData.ExitSeconds"/> at most).
        /// </summary>
        private bool StandUpFirst(string spotId)
        {
            if (_walkAfter != null)
            {
                _walkAfter = spotId;
                if ((_life != null && _life.GettingUp) && Time.time < _walkGiveUp)
                {
                    return true;
                }

                _walkAfter = null;
                return false;
            }

            if (_walking || !_shown || _life == null || !_life.Active || string.IsNullOrEmpty(_lifeExit) || !_life.CanPlay(_lifeExit))
            {
                return false;
            }

            var pose = _using != null ? Animation.Pose(_using.Kind) : null;
            _life.Stop(_lifeExit, _lifeExitFade);
            SetStandIn("idle");
            _walkAfter = spotId;
            _walkGiveUp = Time.time + (pose?.ExitSeconds ?? 1.6f);
            return true;
        }

        /// <summary>QB-7: once up from a seat, off they go to where they were going.</summary>
        private void WalkWhenUp()
        {
            if (_walkAfter != null && (_life == null || !_life.GettingUp || Time.time >= _walkGiveUp))
            {
                WalkTo(_walkAfter);
            }
        }

        /// <summary>A word with a neighbour: hands move for a few seconds.</summary>
        private void TalkFor(float seconds) => _talkUntil = Time.time + seconds;

        /// <summary>
        /// QB-10: true while the spot's life clip is really being played. <see cref="Playing"/> names the pose they hold,
        /// but beyond <see cref="AnimationLifeData.FullAnimationRange"/> of the party a body only stands idle (and stands up
        /// from a seat), so a seat held far away is not sat on.
        /// </summary>
        public bool ShowsLife { get; private set; }

        private void Drive(string play)
        {
            var animator = FigureAnimator();
            ShowsLife = play == Life && _life != null && animator != null && animator.runtimeAnimatorController != null;
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            if (play == Life && _life != null)
            {
                SetBool(animator, HumanoidAnimatorParameters.Kneel, false);
                SetBool(animator, HumanoidAnimatorParameters.Pray, false);
                SetBool(animator, HumanoidAnimatorParameters.Talk, false);
                _life.Play(_lifeSnap ? null : _lifeEnter, _lifeIdle, _lifeSnap ? 0f : _lifeEnterFade);
                _life.Tick();
                if (_using != null && _using.IsFurnitureSeat && _fitted != _using)
                {
                    // QB-10: the hips go over the seat, whatever the clip does with them (tried again next frame if
                    // the figure can't take it yet).
                    var fit = SeatFit.For(animator, transform);
                    if (fit != null)
                    {
                        _fitted = _using;
                        fit.Sit(_using.SeatPoint, _lifeEnter, _lifeIdle, _lifeExit, _lifeSnap);
                    }
                }

                _lifeSnap = false;
                if (_using != null && _using.Kind == UseKinds.Anvil && Time.time >= _nextStrike)
                {
                    // The ring of metal, about once a blow of the hammering clip.
                    _nextStrike = Time.time + Random.Range(0.9f, 1.3f);
                    Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.WeaponHit, transform.position, 0.35f);
                }

                return;
            }

            // Walking off, far away or back to a stand-in: stand up (through the exit clip when standing still).
            _life?.Stop(_walking ? null : _lifeExit, _lifeExitFade);
            SetBool(animator, HumanoidAnimatorParameters.Kneel, play == "kneel" || play == "pray");
            SetBool(animator, HumanoidAnimatorParameters.Pray, play == "pray");
            SetBool(animator, HumanoidAnimatorParameters.Talk, play == "talk");
            if (play == "strike" && Time.time >= _nextStrike)
            {
                // Stand-in until the hammering clip: the overhead strike, with the ring of metal at the anvil.
                _nextStrike = Time.time + Random.Range(1.6f, 2.4f);
                if (Has(animator, HumanoidAnimatorParameters.AttackGreat))
                {
                    animator.SetTrigger(HumanoidAnimatorParameters.AttackGreat);
                }

                if (_using != null && _using.Kind == UseKinds.Anvil)
                {
                    Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.WeaponHit, transform.position, 0.35f);
                }
            }
        }

        private Animator FigureAnimator()
        {
            if (!_animatorLooked)
            {
                _animatorLooked = true;
                _animator = GetComponentInChildren<Animator>();
                if (_animator != null)
                {
                    // Off-screen figures don't play their clips.
                    _animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                }
            }

            return _animator;
        }

        private static void SetBool(Animator animator, string name, bool on)
        {
            if (Has(animator, name) && animator.GetBool(name) != on)
            {
                animator.SetBool(name, on);
            }
        }

        private static bool Has(Animator animator, string name)
        {
            if (_parametersOf != animator.runtimeAnimatorController)
            {
                _parametersOf = animator.runtimeAnimatorController;
                Parameters.Clear();
                foreach (var parameter in animator.parameters)
                {
                    Parameters.Add(parameter.nameHash);
                }
            }

            return Parameters.Contains(Animator.StringToHash(name));
        }
    }
}
