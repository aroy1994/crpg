using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.Theft
{
    /// <summary>
    /// DD-5: what the party has stolen and who knows. Seen thefts per scene, the owners who will miss something later
    /// (an unseen theft), and the owners who have already said so (one bark each at most). Saved with the party.
    /// </summary>
    public sealed class TheftLedger
    {
        private readonly Dictionary<string, int> _seen = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly HashSet<string> _toNotice = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _noticed = new HashSet<string>(StringComparer.Ordinal);

        public IReadOnlyDictionary<string, int> SeenByScene => _seen;

        /// <summary>Owners who will find something missing next time (unseen thefts).</summary>
        public IReadOnlyCollection<string> ToNotice => _toNotice;

        /// <summary>Owners who have already noticed (and said so once).</summary>
        public IReadOnlyCollection<string> Noticed => _noticed;

        private readonly List<string> _stolenInTown = new List<string>();

        /// <summary>Items stolen in the confrontation scene since the sergeant last came (what "give it back" returns).</summary>
        public IReadOnlyList<string> StolenInTown => _stolenInTown;

        public void RecordStolenInTown(IEnumerable<string> itemIds) => _stolenInTown.AddRange(itemIds);

        public void ForgetStolenInTown() => _stolenInTown.Clear();

        /// <summary>The watch sergeant has confronted the party about thefts.</summary>
        public bool Confronted { get; set; }

        private readonly HashSet<string> _done = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>GG-3: what the party has done today, as "kind|who|day" (a pocket picked, a home broken into).</summary>
        public IReadOnlyCollection<string> Done => _done;

        public bool DidToday(string kind, string who, long day) => _done.Contains($"{kind}|{who}|{day}");

        public void MarkDone(string kind, string who, long day)
        {
            _done.RemoveWhere(d => !d.EndsWith("|" + day, StringComparison.Ordinal)); // only today's matter
            _done.Add($"{kind}|{who}|{day}");
        }

        public int SeenIn(string scene) => scene != null && _seen.TryGetValue(scene, out var n) ? n : 0;

        public void AddSeen(string scene) => _seen[scene ?? string.Empty] = SeenIn(scene) + 1;

        public void WillNotice(string owner)
        {
            if (!_noticed.Contains(owner))
            {
                _toNotice.Add(owner);
            }
        }

        public void MarkNoticed(string owner)
        {
            _toNotice.Remove(owner);
            _noticed.Add(owner);
        }

        public TheftState Export() => new TheftState
        {
            Seen = _seen.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => new TheftCount { Scene = p.Key, Count = p.Value }).ToList(),
            ToNotice = _toNotice.OrderBy(o => o, StringComparer.Ordinal).ToList(),
            Noticed = _noticed.OrderBy(o => o, StringComparer.Ordinal).ToList(),
            StolenInTown = _stolenInTown.ToList(),
            Confronted = Confronted,
            Done = _done.OrderBy(d => d, StringComparer.Ordinal).ToList(),
        };

        public void Import(TheftState state)
        {
            _seen.Clear();
            _toNotice.Clear();
            _noticed.Clear();
            Confronted = false;
            _stolenInTown.Clear();
            _done.Clear();
            if (state == null)
            {
                return;
            }

            foreach (var count in state.Seen ?? new List<TheftCount>())
            {
                _seen[count.Scene ?? string.Empty] = count.Count;
            }

            _toNotice.UnionWith(state.ToNotice ?? new List<string>());
            _noticed.UnionWith(state.Noticed ?? new List<string>());
            Confronted = state.Confronted;
            _stolenInTown.AddRange(state.StolenInTown ?? new List<string>());
            _done.UnionWith(state.Done ?? new List<string>());
        }
    }

    /// <summary>DD-5: the theft ledger as saved.</summary>
    public sealed class TheftState
    {
        /// <summary>A list, not a map: saves camel-case map keys, and scene names must stay as they are.</summary>
        public List<TheftCount> Seen { get; set; } = new List<TheftCount>();

        public List<string> ToNotice { get; set; } = new List<string>();

        public List<string> Noticed { get; set; } = new List<string>();

        public List<string> StolenInTown { get; set; } = new List<string>();

        public bool Confronted { get; set; }

        /// <summary>GG-3: today's pockets picked and homes broken into (older saves have none).</summary>
        public List<string> Done { get; set; } = new List<string>();
    }

    public sealed class TheftCount
    {
        public string Scene { get; set; }

        public int Count { get; set; }
    }

    /// <summary>DD-5: what a theft led to, for the game to show (a bark, the sergeant).</summary>
    public sealed class TheftOutcome
    {
        public bool Seen { get; set; }

        /// <summary>The watch sergeant should come now (a second seen theft in town).</summary>
        public bool Confront { get; set; }

        /// <summary>Standing changes made, as (id, amount) pairs.</summary>
        public List<(string Id, int Amount)> Changes { get; } = new List<(string, int)>();
    }

    /// <summary>
    /// DD-5: the rules for taking what belongs to someone. Standing changes all go through PlayerStanding, so dialogue
    /// and quests see them like any other.
    /// </summary>
    public static class TheftRules
    {
        /// <summary>Set when a theft is seen (barks and dialogue react).</summary>
        public const string TheftSeenFlag = "flag.theft-seen";

        /// <summary>FF-6: the day of the last seen theft (the watch's notice fades a week after).</summary>
        public const string TheftSeenDayFlag = "flag.theft-seen-day";

        public static TheftSettingsData Settings(ContentRegistry registry) =>
            registry.OfType<SettingsData>().Select(s => s.WorldLife?.Theft).FirstOrDefault(t => t != null) ?? new TheftSettingsData();

        /// <summary>The faction an owner belongs to: itself for a faction, its data's faction for a person.</summary>
        public static string FactionOf(string owner, ContentRegistry registry)
        {
            if (string.IsNullOrEmpty(owner))
            {
                return null;
            }

            if (owner.StartsWith("faction."))
            {
                return owner;
            }

            return registry.TryGet<IndividualData>(owner, out var person) && !string.IsNullOrEmpty(person.FactionId) ? person.FactionId : null;
        }

        /// <summary>
        /// The party takes something of <paramref name="owner"/>'s in <paramref name="scene"/>. Seen: standing falls with
        /// the owner and their faction, and a second seen theft in town brings the sergeant. Unseen: nothing now, but the
        /// owner will miss it (and some owners always do). Companions in the party react either way.
        /// </summary>
        public static TheftOutcome Steal(PartyState party, string owner, bool seen, string scene, ContentRegistry registry) =>
            Steal(party, owner, seen, scene, registry, Enumerable.Empty<string>());

        /// <summary>As above, naming the items taken (kept so the sergeant can ask for them back).</summary>
        public static TheftOutcome Steal(PartyState party, string owner, bool seen, string scene, ContentRegistry registry, IEnumerable<string> itemIds)
        {
            var outcome = new TheftOutcome { Seen = seen };
            if (string.IsNullOrEmpty(owner))
            {
                return outcome;
            }

            var settings = Settings(registry);
            var standing = party.Standing;
            if (scene == settings.ConfrontScene)
            {
                party.Thefts.RecordStolenInTown(itemIds ?? Enumerable.Empty<string>());
            }

            if (seen)
            {
                Change(standing, owner, -settings.SeenOwnerLoss, outcome);
                var faction = FactionOf(owner, registry);
                if (faction != null && faction != owner)
                {
                    Change(standing, faction, -settings.SeenFactionLoss, outcome);
                }

                party.Thefts.AddSeen(scene);
                if (party.Flags.IsDeclared(TheftSeenFlag))
                {
                    party.Flags.Set(TheftSeenFlag, true);
                }

                if (party.Flags.IsDeclared(TheftSeenDayFlag))
                {
                    party.Flags.Set(TheftSeenDayFlag, (int)party.Clock.Day);
                }

                if (!party.Thefts.Confronted && scene == settings.ConfrontScene && party.Thefts.SeenIn(scene) >= settings.ConfrontAfter)
                {
                    outcome.Confront = true;
                }
            }
            else
            {
                party.Thefts.WillNotice(owner);
            }

            // FF-11: a companion waiting in the valley who is near enough to see reacts just the same.
            var companions = new HashSet<string>(standing.PartyCompanions().Concat(standing.WatchingCompanions()));
            foreach (var reaction in settings.Reactions.Where(r => companions.Contains(r.Companion)))
            {
                Change(standing, reaction.Companion, reaction.Amount, outcome);
            }

            return outcome;
        }

        /// <summary>
        /// On arriving somewhere: owners who will notice a theft, and do now: always-noticed owners lose standing; each
        /// says so once. Returns the owners who noticed (one bark each).
        /// </summary>
        public static List<string> NoticeLater(PartyState party, ContentRegistry registry)
        {
            var settings = Settings(registry);
            var noticed = party.Thefts.ToNotice.ToList();
            foreach (var owner in noticed)
            {
                if (settings.AlwaysNoticed.Contains(owner) || settings.AlwaysNoticed.Contains(FactionOf(owner, registry)))
                {
                    party.Standing.Change(owner, -settings.NoticedLaterLoss, "missed something after the party's visit");
                }

                party.Thefts.MarkNoticed(owner);
            }

            return noticed;
        }

        /// <summary>
        /// The sergeant's "give it back": the things stolen in town that the party still carries go back (one of each
        /// recorded). Returns how many went back.
        /// </summary>
        public static int ReturnStolen(PartyState party)
        {
            var returned = 0;
            foreach (var id in party.Thefts.StolenInTown)
            {
                foreach (var member in party.Members)
                {
                    var item = member.Inventory.AllItems.FirstOrDefault(i => i.ItemId == id);
                    if (item != null && member.Inventory.Remove(item))
                    {
                        returned++;
                        break;
                    }
                }
            }

            party.Thefts.ForgetStolenInTown();
            return returned;
        }

        private static void Change(Crpg.Game.Story.PlayerStanding standing, string id, int amount, TheftOutcome outcome)
        {
            if (amount == 0)
            {
                return;
            }

            standing.Change(id, amount, amount < 0 ? "saw the party steal" : "liked seeing the party take what it wanted");
            outcome.Changes.Add((id, amount));
        }
    }
}
