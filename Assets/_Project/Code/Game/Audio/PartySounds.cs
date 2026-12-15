using System;
using System.Collections.Generic;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Story;

namespace Crpg.Game.Audio
{
    /// <summary>
    /// BB-3: turns things that happen to the party into sound cues: a quest moving on or ending, a level gained, a
    /// hero point earned, a text added to the Library, a rest, the morning, a trap noticed. It only listens to events
    /// the game already raises and says which cue to play; the audio director plays it (or nothing, if the cue is empty).
    /// </summary>
    public sealed class PartySounds
    {
        /// <summary>The hour (0-23) the morning sound belongs to.</summary>
        public const int DawnHour = 6;

        private readonly Action<string> _play;
        private readonly Dictionary<PartyMember, int> _levels = new Dictionary<PartyMember, int>();
        private readonly Dictionary<PartyMember, int> _heroPoints = new Dictionary<PartyMember, int>();
        private readonly Dictionary<PartyMember, Action> _heroHandlers = new Dictionary<PartyMember, Action>();
        private PartyState _party;
        private int _libraryCount;
        private long _clockMinutes;
        private long _morningAt = long.MinValue;

        /// <param name="play">Called with the cue ID each time something should sound.</param>
        public PartySounds(Action<string> play)
        {
            _play = play ?? throw new ArgumentNullException(nameof(play));
        }

        public PartyState Party => _party;

        /// <summary>Starts listening to a party (and stops listening to the one before). Null just stops.</summary>
        public void Attach(PartyState party)
        {
            if (party == _party)
            {
                return;
            }

            Detach();
            _party = party;
            if (party == null)
            {
                return;
            }

            _libraryCount = party.Library.Found.Count;
            _clockMinutes = party.Clock.Minutes;
            party.Quests.Changed += OnQuest;
            party.Library.Changed += OnLibrary;
            party.Rested += OnRested;
            party.Clock.Advanced += OnClock;
            party.Changed += WatchMembers;
            HintEvents.Raised += OnHint;
            WatchMembers();
        }

        public void Detach()
        {
            if (_party == null)
            {
                return;
            }

            _party.Quests.Changed -= OnQuest;
            _party.Library.Changed -= OnLibrary;
            _party.Rested -= OnRested;
            _party.Clock.Advanced -= OnClock;
            _party.Changed -= WatchMembers;
            HintEvents.Raised -= OnHint;
            foreach (var member in new List<PartyMember>(_levels.Keys))
            {
                Unwatch(member);
            }

            _party = null;
        }

        private void OnQuest(QuestEvent change)
        {
            _play(change.Kind == QuestEventKind.Completed ? AudioIds.QuestDone : AudioIds.QuestUpdated);
        }

        private void OnLibrary()
        {
            // The Library also reports rewards given on a second reading: only a new text sounds.
            var count = _party.Library.Found.Count;
            if (count > _libraryCount)
            {
                _play(AudioIds.LibraryAdd);
            }

            _libraryCount = count;
        }

        private void OnRested()
        {
            // A night's rest that ran into the morning already had the morning's sound: one is enough.
            if (_party.Clock.Minutes - _morningAt > 120)
            {
                _play(AudioIds.Rest);
            }
        }

        private void OnClock()
        {
            var now = _party.Clock.Minutes;
            if (CrossedDawn(_clockMinutes, now))
            {
                _morningAt = now;
                _play(AudioIds.Morning);
            }

            _clockMinutes = now;
        }

        /// <summary>True when the clock passed six in the morning on its way from one time to the other.</summary>
        public static bool CrossedDawn(long fromMinutes, long toMinutes)
        {
            if (toMinutes <= fromMinutes)
            {
                return false;
            }

            const long dawn = DawnHour * 60;
            // The first dawn strictly after the earlier time.
            var day = fromMinutes / PartyClock.MinutesPerDay;
            var next = (day * PartyClock.MinutesPerDay) + dawn;
            if (next <= fromMinutes)
            {
                next += PartyClock.MinutesPerDay;
            }

            return next <= toMinutes;
        }

        private void OnHint(string trigger)
        {
            if (trigger == HintData.TrapFound)
            {
                _play(AudioIds.TrapFound);
            }
        }

        // ---- Each member's level and hero points ----

        private void WatchMembers()
        {
            var now = new HashSet<PartyMember>(_party.Members);
            foreach (var member in new List<PartyMember>(_levels.Keys))
            {
                if (!now.Contains(member))
                {
                    Unwatch(member);
                }
            }

            foreach (var member in now)
            {
                if (_levels.ContainsKey(member))
                {
                    continue;
                }

                _levels[member] = member.Level;
                _heroPoints[member] = member.HeroPoints.Current;
                member.Changed += OnMemberChanged;
                var who = member;
                Action handler = () => OnHeroPoints(who);
                _heroHandlers[member] = handler;
                member.HeroPoints.Changed += handler;
            }
        }

        private void Unwatch(PartyMember member)
        {
            member.Changed -= OnMemberChanged;
            if (_heroHandlers.TryGetValue(member, out var handler))
            {
                member.HeroPoints.Changed -= handler;
            }

            _heroHandlers.Remove(member);
            _levels.Remove(member);
            _heroPoints.Remove(member);
        }

        private void OnMemberChanged(PartyMember member)
        {
            if (_levels.TryGetValue(member, out var before) && member.Level > before)
            {
                _play(AudioIds.LevelUp);
            }

            _levels[member] = member.Level;
        }

        private void OnHeroPoints(PartyMember member)
        {
            var now = member.HeroPoints.Current;
            if (_heroPoints.TryGetValue(member, out var before) && now > before)
            {
                _play(AudioIds.HeroPoint);
            }

            _heroPoints[member] = now;
        }
    }
}
