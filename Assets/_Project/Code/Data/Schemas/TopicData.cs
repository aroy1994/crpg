using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// FF-3: one townsperson's "Ask about" topics. Their conversation node (generated from this file, see
    /// <see cref="Node"/>) offers each topic once it is open: some from the first meeting, others once the story or the
    /// person's regard unlocks them (<see cref="TopicData.Unlock"/>).
    /// </summary>
    public sealed class TopicSetData : ContentItem
    {
        /// <summary>The person.* who answers.</summary>
        public string Person { get; set; }

        /// <summary>The name their lines show.</summary>
        public string Speaker { get; set; }

        /// <summary>The Yarn node that opens a talk with them (Ask_...).</summary>
        public string Node { get; set; }

        /// <summary>Only when all these flags are set does the person talk at all (Dace Hollin only if he was saved).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Requires { get; set; } = new List<string>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<TopicData> Topics { get; set; } = new List<TopicData>();

        public TopicData Topic(string id) => Topics.FirstOrDefault(t => t.Id == id);

        public override IEnumerable<string> CheckFields()
        {
            if (string.IsNullOrWhiteSpace(Person) || !Person.StartsWith("person."))
            {
                yield return "a topic set needs its person.*";
            }

            if (string.IsNullOrWhiteSpace(Speaker) || string.IsNullOrWhiteSpace(Node))
            {
                yield return "a topic set needs a speaker and a node";
            }

            if (Topics.Count == 0)
            {
                yield return "a topic set needs topics";
            }

            foreach (var topic in Topics)
            {
                if (topic == null || string.IsNullOrWhiteSpace(topic.Id) || !topic.Id.StartsWith("topic."))
                {
                    yield return $"topic {topic?.Id}: ids start with topic.";
                    continue;
                }

                if (string.IsNullOrWhiteSpace(topic.Subject))
                {
                    yield return $"{topic.Id}: needs a subject";
                }

                if (!topic.Rumours && (topic.Lines.Count == 0 || topic.Lines.Any(string.IsNullOrWhiteSpace)))
                {
                    yield return $"{topic.Id}: needs its answer";
                }
            }

            foreach (var twice in Topics.Where(t => t != null).GroupBy(t => t.Id).Where(g => g.Count() > 1))
            {
                yield return $"{twice.Key}: listed twice";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            yield return new ContentReference("person", Person, typeof(PersonData));
            foreach (var topic in Topics.Where(t => !string.IsNullOrEmpty(t?.Leads)))
            {
                yield return new ContentReference(topic.Id + " leads", topic.Leads, typeof(QuestData));
            }

            foreach (var topic in Topics.Where(t => !string.IsNullOrEmpty(t?.Identity) && !t.Identity.StartsWith("mark.")))
            {
                yield return new ContentReference(topic.Id + " identity", topic.Identity, typeof(ContentItem));
            }
        }
    }

    public sealed class TopicData
    {
        public string Id { get; set; }

        /// <summary>What the player asks about, as the menu shows it ("the blast").</summary>
        public string Subject { get; set; }

        /// <summary>The answer, one line each.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Lines { get; set; } = new List<string>();

        /// <summary>Unlock tags from <see cref="TalkSettingsData.Unlocks"/>, all needed ("friendly", "after-rook"...).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Unlock { get; set; } = new List<string>();

        /// <summary>A stage direction shown after the answer, in italics (optional).</summary>
        public string Aside { get; set; }

        /// <summary>A memory the person keeps once they've told the player (optional).</summary>
        public string Remember { get; set; }

        /// <summary>A flag set once heard (optional; a found story on the map, say).</summary>
        public string Sets { get; set; }

        /// <summary>The errand this topic leads to (quest.favour-*; optional).</summary>
        public string Leads { get; set; }

        /// <summary>Once heard, the topic is gone from the menu (Lady Thorne won't speak of her son twice).</summary>
        public bool Closes { get; set; }

        /// <summary>
        /// FF-13: who may ask: an ancestry, heritage, background, class or saint id, or "mark.N" (null for anyone). The
        /// menu shows the option with that item's name as a tag ("[Miner] Ask about...").
        /// </summary>
        public string Identity { get; set; }

        /// <summary>The answer is a town rumour drawn at random (<see cref="TalkSettingsData.Rumours"/>).</summary>
        public bool Rumours { get; set; }
    }

    /// <summary>FF-3: what unlocks topics, and the words for opinions, rumours and companions' asides.</summary>
    public sealed class TalkSettingsData
    {
        /// <summary>Individual standing that counts as friendly (the standing words' "Friendly").</summary>
        public int FriendlyStanding { get; set; } = 10;

        /// <summary>Greeting warmth that counts as friendly (memories: a kindness done is +2).</summary>
        public int FriendlyWarmth { get; set; } = 2;

        /// <summary>Having heard this many of someone's topics also counts as friendly: they've come to know you.</summary>
        public int FriendlyAfterTopics { get; set; } = 3;

        /// <summary>The chance a companion in the party adds their own word after an answer.</summary>
        public double InterjectChance { get; set; } = 0.35;

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<TalkUnlockData> Unlocks { get; set; } = new List<TalkUnlockData>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<TalkRumourData> Rumours { get; set; } = new List<TalkRumourData>();

        /// <summary>What people say of the party as a talk opens, best match first (see <see cref="OpinionData"/>).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<OpinionData> Opinions { get; set; } = new List<OpinionData>();

        public TalkUnlockData Unlock(string tag) => Unlocks.FirstOrDefault(u => u.Tag == tag);

        public IEnumerable<string> Check()
        {
            if (!Unlocks.Any(u => u.Tag == TalkUnlockData.Friendly))
            {
                yield return "talk: the friendly unlock is computed but must be listed";
            }

            foreach (var unlock in Unlocks.Where(u => u == null || string.IsNullOrWhiteSpace(u.Tag)
                || (u.Tag != TalkUnlockData.Friendly && u.AnyFlags.Count == 0)))
            {
                yield return $"talk: unlock {unlock?.Tag} needs flags";
            }

            if (Rumours.Count == 0 || Rumours.Any(r => string.IsNullOrWhiteSpace(r?.Line)))
            {
                yield return "talk: rumours need lines";
            }

            if (!Opinions.Any(o => o.When == OpinionData.Anyone))
            {
                yield return "talk: some opinion must fit anyone";
            }

            foreach (var opinion in Opinions.Where(o => o == null || string.IsNullOrWhiteSpace(o.Line) || string.IsNullOrWhiteSpace(o.When)))
            {
                yield return $"talk: an opinion needs when and a line ({opinion?.Line})";
            }

            if (InterjectChance < 0 || InterjectChance > 1 || FriendlyAfterTopics < 1)
            {
                yield return "talk: interjectChance is 0..1 and friendlyAfterTopics at least 1";
            }
        }
    }

    /// <summary>An unlock tag: open once any of its flags is set. "friendly" is worked out from regard instead.</summary>
    public sealed class TalkUnlockData
    {
        public const string Friendly = "friendly";

        public string Tag { get; set; }

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> AnyFlags { get; set; } = new List<string>();

        public string Words { get; set; }
    }

    public sealed class TalkRumourData
    {
        public string Line { get; set; }

        /// <summary>Only told once this flag is set (optional).</summary>
        public string After { get; set; }
    }

    /// <summary>
    /// One opinion line. <see cref="When"/> is "anyone", a greeting (warm, cold, fearful, spit), a memory suffix
    /// ("-kind", "stole") or a flag (flag.*); the first that fits is said. <see cref="Companion"/> narrows it to a
    /// companion being in the party.
    /// </summary>
    public sealed class OpinionData
    {
        public const string Anyone = "anyone";

        public string When { get; set; }

        public string Companion { get; set; }

        public string Line { get; set; }
    }
}
