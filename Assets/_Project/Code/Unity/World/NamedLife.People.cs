using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.World;
using Crpg.Unity.Combat;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-2: townsfolk among themselves and the world: two who meet say something by how they're tied (rivals stop and
    /// argue), the watch sends late drinkers home, a fight sends people indoors, a body in the street makes them step
    /// back and say a word for the dead.
    /// </summary>
    public sealed partial class NamedLife
    {
        private static readonly List<NamedLife> Living = new List<NamedLife>();
        private static readonly Dictionary<(string, string), long> LastMet = new Dictionary<(string, string), long>();

        private PersonData _person;
        private float _arguingUntil;
        private long _sentHomeUntil = -1;
        private float _bodySeenAt = -999f;

        /// <summary>How they last greeted the party (for tests and the journal).</summary>
        public Greeting Greeting { get; private set; } = Greeting.Polite;

        /// <summary>The last word said to another townsperson (for tests).</summary>
        public string LastToNeighbour { get; private set; }

        /// <summary>Arguing with a rival just now.</summary>
        public bool Arguing => Time.time < _arguingUntil;

        public static IReadOnlyList<NamedLife> Everyone => Living;

        private void OnEnable() => Living.Add(this);

        private void OnDisable()
        {
            Living.Remove(this);
            CrowdPlaces.Release(this);
            ReleaseUse();
        }

        /// <summary>A fight is on within reach of them.</summary>
        /// <summary>Tests: as though a fight were on near everyone (null: look for one).</summary>
        public static bool? FightOverride
        {
            get => _fightOverride;
            set
            {
                _fightOverride = value;
                LifeCadence.Wake();
            }
        }

        private static bool? _fightOverride;

        private bool FightNear()
        {
            if (FightOverride.HasValue)
            {
                return FightOverride.Value;
            }

            var combat = FindAnyObjectByType<CombatController>();
            if (combat == null || !combat.InCombat)
            {
                return false;
            }

            var leader = Leader();
            return leader != null && Vector3.Distance(leader.position, transform.position) <= PeopleBook.Settings.FleeFightRange;
        }

        /// <summary>The watch sent them home: home it is until the hour ends.</summary>
        private LifeStep SentHome(LifeStep step)
        {
            if (step == null || Clock >= _sentHomeUntil)
            {
                return step;
            }

            var home = _schedule.Slots.FirstOrDefault(s => s.Activity == ScheduleData.Sleep)?.Spots.FirstOrDefault() ?? step.Spot;
            return new LifeStep { Activity = ScheduleData.Home, Spot = home, Spots = new[] { home }, Indoors = true, Where = "sent home by the watch", Reason = "watch" };
        }

        /// <summary>Every second or so: a word with anyone nearby, the watch's rounds, a body in the street.</summary>
        private void Mingle()
        {
            if (_person == null || !_shown || Step == null || Step.Indoors)
            {
                return;
            }

            var settings = PeopleBook.Settings;
            SeeBodies(settings);
            if (_walking || Arguing)
            {
                return;
            }

            foreach (var other in Living)
            {
                if (other == this || other._person == null || !other._shown || other.Arguing
                    || (other.transform.position - transform.position).sqrMagnitude > settings.MeetRange * settings.MeetRange)
                {
                    continue;
                }

                if (MovesOn(other, settings) || other.MovesOn(this, settings))
                {
                    return;
                }

                var key = string.CompareOrdinal(_person.Id, other._person.Id) < 0 ? (_person.Id, other._person.Id) : (other._person.Id, _person.Id);
                if (LastMet.TryGetValue(key, out var when) && Clock - when < settings.MeetAgainMinutes)
                {
                    continue;
                }

                LastMet[key] = Clock;
                Talk(other, settings);
                return;
            }
        }

        private void Talk(NamedLife other, PeopleSettingsData settings)
        {
            var lines = Meetings.Lines(_person, other._person, Clock);
            if (_using == null)
            {
                Face(other.transform.position);
            }

            if (other._using == null)
            {
                other.Face(transform.position);
            }

            TalkFor(4f);
            other.TalkFor(4f);
            var barks = FindAnyObjectByType<AmbientBarks>();
            var (first, line) = lines[0];
            var speaker = first ? this : other;
            speaker.LastToNeighbour = line;
            barks?.Say(speaker.transform, line);
            if (lines.Count > 1)
            {
                var (secondFirst, reply) = lines[1];
                var replier = secondFirst ? this : other;
                replier.LastToNeighbour = reply;
                barks?.SayLater(replier.transform, reply, 2.2f);
            }

            if (Meetings.Argue(_person, other._person))
            {
                // Rivals stop where they are and have it out.
                _arguingUntil = other._arguingUntil = Time.time + settings.ArgueSeconds;
                StopWalking();
                other.StopWalking();
            }
        }

        /// <summary>The watch on its rounds tells a drinker still at the tavern late to go home.</summary>
        private bool MovesOn(NamedLife drinker, PeopleSettingsData settings)
        {
            var hour = (int)TimeOfDay.HourOfDay(Clock);
            var late = hour >= settings.MoveDrunksFrom || hour < 5;
            if (!late || !IsWatch() || drinker._person == null || !drinker._person.Has("drinker") || drinker.Step == null
                || drinker.Step.Activity != ScheduleData.Tavern || drinker._sentHomeUntil > Clock)
            {
                return false;
            }

            Face(drinker.transform.position);
            LastToNeighbour = "Time you were home. Go on.";
            drinker.LastToNeighbour = "All right, all right...";
            var barks = FindAnyObjectByType<AmbientBarks>();
            barks?.Say(transform, LastToNeighbour);
            barks?.SayLater(drinker.transform, drinker.LastToNeighbour, 2f);
            drinker._sentHomeUntil = Clock + TimeOfDay.MinutesUntilHour(Clock, (hour + 1) % 24) + 1;
            drinker.Choose(false);
            return true;
        }

        private bool IsWatch() => _person != null && (_person.Role.Contains("guard") || _person.Role.Contains("watch"));

        private void SeeBodies(PeopleSettingsData settings)
        {
            if (Time.time - _bodySeenAt < 60f)
            {
                return;
            }

            foreach (var body in GameSession.Bodies.All)
            {
                var at = new Vector3(body.X, transform.position.y, body.Z);
                if ((at - transform.position).sqrMagnitude <= settings.BodyRange * settings.BodyRange)
                {
                    _bodySeenAt = Time.time;
                    LastToNeighbour = "Saints keep them...";
                    FindAnyObjectByType<AmbientBarks>()?.Say(transform, LastToNeighbour);
                    StepAwayFrom(at);
                    return;
                }
            }
        }

        private void Face(Vector3 point)
        {
            var to = point - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
            {
                // QB-7: a smooth turn to them (TickUse), not a snap.
                _faceYaw = Quaternion.LookRotation(to).eulerAngles.y;
            }
        }

        /// <summary>A couple of steps back from something they'd rather not be near (the Mark, a body).</summary>
        private void StepAwayFrom(Vector3 point)
        {
            var away = transform.position - point;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
            {
                away = -transform.forward;
            }

            var target = transform.position + (away.normalized * 2.5f);
            if (NavMesh.SamplePosition(target, out var hit, 2f, NavMesh.AllAreas))
            {
                transform.position = Vector3.MoveTowards(transform.position, hit.position + (Vector3.up * (transform.position.y - hit.position.y)), 2.5f);
                Face(point);
            }
        }
    }
}
