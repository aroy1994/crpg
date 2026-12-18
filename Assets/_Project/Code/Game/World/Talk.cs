using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.World
{
    /// <summary>
    /// FF-3: "Ask about". Which of a townsperson's topics are open (the story's unlock tags, and whether they've come
    /// to like the party), what they think of the party as a talk opens, and the town's rumours. Plain rules over the
    /// party's flags, standing and the people's memory, so the Yarn functions only ask.
    /// </summary>
    public static class Talk
    {
        public static TalkSettingsData Settings(ContentRegistry registry) =>
            registry?.OfType<SettingsData>().Select(s => s.WorldLife?.Talk).FirstOrDefault(t => t != null) ?? new TalkSettingsData();

        public static TopicSetData SetFor(ContentRegistry registry, string personId) =>
            registry?.OfType<TopicSetData>().FirstOrDefault(s => s.Person == personId);

        public static TopicSetData SetOf(ContentRegistry registry, string topicId) =>
            registry?.OfType<TopicSetData>().FirstOrDefault(s => s.Topic(topicId) != null);

        /// <summary>Whether this person counts the party a friend: standing, warm memories, or a good few talks.</summary>
        public static bool Friendly(TopicSetData set, PersonData person, PartyState party, TalkSettingsData talk, PeopleSettingsData people)
        {
            if (party == null)
            {
                return false;
            }

            if (person != null && !string.IsNullOrEmpty(person.IndividualId) && party.Standing.Get(person.IndividualId) >= talk.FriendlyStanding)
            {
                return true;
            }

            var personId = person?.Id ?? set?.Person;
            var warmth = party.People.Memories(personId).Sum(m => people?.Memory(m)?.Warmth ?? 0);
            if (warmth >= talk.FriendlyWarmth)
            {
                return true;
            }

            return set != null && set.Topics.Count(t => party.People.HasHeard(t.Id)) >= talk.FriendlyAfterTopics;
        }

        /// <summary>Whether the person will talk at all (their set's own requirement).</summary>
        public static bool Talks(TopicSetData set, PartyState party) =>
            set != null && party != null && set.Requires.All(f => party.Flags.GetBool(f));

        public static bool IsOpen(TopicSetData set, TopicData topic, PersonData person, PartyState party, TalkSettingsData talk, PeopleSettingsData people)
        {
            if (topic == null || !Talks(set, party))
            {
                return false;
            }

            if (topic.Closes && party.People.HasHeard(topic.Id))
            {
                return false;
            }

            // FF-13: some things are only said to a dwarf, a miner, a cleric of St. Wendel...
            if (!string.IsNullOrEmpty(topic.Identity) && !Identity.Matches(party, topic.Identity))
            {
                return false;
            }

            foreach (var tag in topic.Unlock)
            {
                if (tag == TalkUnlockData.Friendly)
                {
                    if (!Friendly(set, person, party, talk, people))
                    {
                        return false;
                    }

                    continue;
                }

                var unlock = talk.Unlock(tag);
                if (unlock == null || !unlock.AnyFlags.Any(f => party.Flags.GetBool(f)))
                {
                    return false;
                }
            }

            return true;
        }

        public static IEnumerable<TopicData> Open(TopicSetData set, PersonData person, PartyState party, TalkSettingsData talk, PeopleSettingsData people) =>
            set?.Topics.Where(t => IsOpen(set, t, person, party, talk, people)) ?? Enumerable.Empty<TopicData>();

        /// <summary>
        /// The opinion that opens a talk: the first line in the settings whose condition fits, or empty. A greeting
        /// word ("warm", "cold", "fearful", "spit") checks <see cref="PeopleReactions.GreetingFor"/>; a flag.* the story;
        /// anything else a memory this person has (exact, or by its ending: "-kind").
        /// </summary>
        public static string Opinion(PersonData person, PartyState party, TalkSettingsData talk, PeopleSettingsData people, Func<string, bool> inParty)
        {
            if (person == null || party == null)
            {
                return string.Empty;
            }

            var greeting = PeopleReactions.GreetingFor(person, party, people).ToString().ToLowerInvariant();
            var memories = party.People.Memories(person.Id);
            foreach (var opinion in talk.Opinions)
            {
                if (!string.IsNullOrEmpty(opinion.Companion) && (inParty == null || !inParty(opinion.Companion)))
                {
                    continue;
                }

                if (Fits(opinion.When, greeting, memories, party))
                {
                    return opinion.Line;
                }
            }

            return string.Empty;
        }

        private static bool Fits(string when, string greeting, IReadOnlyCollection<string> memories, PartyState party)
        {
            if (when == OpinionData.Anyone)
            {
                return true;
            }

            if (when.StartsWith("flag.", StringComparison.Ordinal))
            {
                return party.Flags.GetBool(when);
            }

            return when == greeting || memories.Any(m => m == when || m.EndsWith(when, StringComparison.Ordinal));
        }

        /// <summary>A rumour fit to tell now; <paramref name="roll"/> is any number, taken modulo the open ones.</summary>
        public static string Rumour(PartyState party, TalkSettingsData talk, int roll)
        {
            var open = talk.Rumours.Where(r => string.IsNullOrEmpty(r.After) || (party != null && party.Flags.GetBool(r.After))).ToList();
            return open.Count == 0 ? string.Empty : open[((roll % open.Count) + open.Count) % open.Count].Line;
        }
    }
}

namespace Crpg.Game.World
{
    /// <summary>A topic with its set, person and the settings that decide it (the dialogue API's lookup).</summary>
    public readonly struct TopicContext
    {
        public TopicContext(TopicSetData set, TopicData topic, PersonData person, TalkSettingsData talk, PeopleSettingsData people)
        {
            Set = set;
            Topic = topic;
            Person = person;
            TalkSettings = talk;
            PeopleSettings = people;
        }

        public TopicSetData Set { get; }

        public TopicData Topic { get; }

        public PersonData Person { get; }

        public TalkSettingsData TalkSettings { get; }

        public PeopleSettingsData PeopleSettings { get; }
    }
}
