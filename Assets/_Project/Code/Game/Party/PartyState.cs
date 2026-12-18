using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Story;

namespace Crpg.Game.Party
{
    /// <summary>The party between scenes: up to four members, shared gold and the shared stash.</summary>
    public sealed class PartyState
    {
        public const int MaxMembers = 4;

        private readonly List<PartyMember> _members = new List<PartyMember>();
        private readonly List<PartyMember> _camp = new List<PartyMember>();

        public PartyState(ContentRegistry registry, int startingCopper = 0)
        {
            Registry = registry ?? throw new ArgumentNullException(nameof(registry));
            Purse = new Purse(startingCopper);
            Clock.Advanced += ExpireBuffs;
            Standing = new PlayerStanding(registry, () => Clock.Seconds);
            Flags = new StoryFlags(registry);
            Quests = new QuestLog(this);
            Library = new Library(registry, Flags) { PlayerName = () => MainCharacter?.Name };
            Library.Computed = readable => Crpg.Game.World.NoticeBoard.IsBoard(registry, readable.Id) ? Crpg.Game.World.NoticeBoard.Text(this, readable, readable.Alternates.FirstOrDefault(a => Flags.GetBool(a.WhenFlag))?.Text ?? readable.Text) : null;
            Standing.PartyCompanions = () => _members.Where(m => m.IsCompanion).Select(m => m.Build.CompanionId);
            Standing.Changed += change =>
            {
                if (change.Kind == StandingKind.Companion)
                {
                    UpdateLoyalty();
                }
            };
        }

        /// <summary>
        /// Z-1 (D6): names this game among the saves (a new party is a new playthrough; a loaded one keeps its own). The
        /// autosave slots are kept per playthrough.
        /// </summary>
        public string PlaythroughId { get; set; } = System.Guid.NewGuid().ToString("N").Substring(0, 12);

        /// <summary>
        /// Z-1 (R5-3): the IDs of the encounters this party has won. Saves don't record who is dead in a scene, so without
        /// this a save made after a fight brought the enemies back (and their XP with them).
        /// </summary>
        public HashSet<string> BeatenEncounters { get; } = new HashSet<string>();

        /// <summary>EE-1: the areas the party has walked into (area IDs); free travel goes only to these.</summary>
        public HashSet<string> VisitedAreas { get; } = new HashSet<string>();

        /// <summary>
        /// Z-5: the Journal's Library: every lore book and readable the party has found, to reread, and which books have
        /// given their first-read reward. Saved (an additive list: older saves load with it empty).
        /// </summary>
        public Library Library { get; }

        /// <summary>Real time played, in seconds (the save slot list shows it). The Unity side adds to it each frame.</summary>
        public double PlaySeconds { get; set; }

        /// <summary>
        /// Save sections owned by later systems (quests, dialogue), stored as raw JSON so the save keeps them even
        /// before those systems read them.
        /// </summary>
        public Dictionary<string, Newtonsoft.Json.Linq.JToken> SaveSections { get; } = new Dictionary<string, Newtonsoft.Json.Linq.JToken>();

        /// <summary>
        /// DD-12: the player's holding (release 2), or null: nothing in release 1 grants one, and nothing may assume one
        /// exists. Saved in the "holdings" section.
        /// </summary>
        public Holdings.HoldingState Holding { get; set; }

        /// <summary>A saved holding whose content isn't loaded (its pack is missing), kept as raw JSON to write back.</summary>
        public Newtonsoft.Json.Linq.JObject KeptHolding { get; set; }

        /// <summary>Saved characters whose content isn't loaded, kept to write back.</summary>
        public List<Newtonsoft.Json.Linq.JToken> KeptMembers { get; } = new List<Newtonsoft.Json.Linq.JToken>();

        /// <summary>Saved stash and loot items whose content isn't loaded, kept to write back.</summary>
        public List<Newtonsoft.Json.Linq.JToken> KeptStash { get; } = new List<Newtonsoft.Json.Linq.JToken>();

        public List<Newtonsoft.Json.Linq.JToken> KeptLoot { get; } = new List<Newtonsoft.Json.Linq.JToken>();

        /// <summary>Raised after the party rests (the autosave listens).</summary>
        public event Action Rested;

        public void RaiseRested()
        {
            Rested?.Invoke();
            HintEvents.Raise(HintData.Rested);
        }

        /// <summary>Yarn variables and dialogue check attempts (task 4-5).</summary>
        public Crpg.Game.Dialogue.DialogueState Dialogue { get; set; } = new Crpg.Game.Dialogue.DialogueState();

        /// <summary>Quests and their journal, and the dreams already dreamt (M5).</summary>
        public QuestLog Quests { get; }

        /// <summary>Companions waiting at camp (M5): they don't fight or witness choices, but they still get XP.</summary>
        public IReadOnlyList<PartyMember> Camp => _camp;

        /// <summary>
        /// True when the Mark shows (Spreading or worse) and nothing hides it: neither content (a Deception that
        /// covered it) nor worn items covering everywhere it shows at this stage (B-7: gloves, then a collar or hood too).
        /// </summary>
        public bool MarkVisible =>
            Standing.GetMarkStage() >= PlayerStanding.MarkVisibleFromStage && !Standing.IsMarkHidden && !MarkCoveredByClothes;

        /// <summary>Worn items cover every place the Mark shows at its current stage.</summary>
        public bool MarkCoveredByClothes =>
            MainCharacter != null && MarkCover.IsCovered(Standing.Settings.MarkStages[Standing.GetMarkStage()], MainCharacter.Inventory.Equipment.Worn.Select(i => i.Item));

        /// <summary>The global story flags (task 4-7).</summary>
        public StoryFlags Flags { get; }

        /// <summary>T-6: set when a cleric's anathema strikes reach three; cleared by Father Tobin's atonement.</summary>
        public const string AnathemaBrokenFlag = "flag.anathema-broken";

        /// <summary>T-6: strikes against a cleric's anathema (an accepted Mark favor is one, a gift three).</summary>
        public const string AnathemaStrikesFlag = "flag.anathema-strikes";

        /// <summary>Morality, the Mark, reputation and companion approval (task 4-6).</summary>
        public PlayerStanding Standing { get; }

        public ContentRegistry Registry { get; }

        public IReadOnlyList<PartyMember> Members => _members;

        /// <summary>The player's own character: the first member who isn't a companion.</summary>
        public PartyMember MainCharacter => _members.FirstOrDefault(m => !m.IsCompanion);

        public Purse Purse { get; }

        public Stash Stash { get; } = new Stash();

        /// <summary>DD-4: what has been picked up, searched and unlocked in the world, by object id.</summary>
        public WorldObjectLedger WorldObjects { get; } = new WorldObjectLedger();

        /// <summary>DD-8: weather set by the story or a test (null: the weather turns by itself). Saved.</summary>
        public Crpg.Game.World.WeatherKind? WeatherOverride { get; set; }

        /// <summary>DD-5: what the party has stolen and who knows.</summary>
        public Crpg.Game.Theft.TheftLedger Thefts { get; } = new Crpg.Game.Theft.TheftLedger();

        /// <summary>GG-5 to GG-7: shops' stock, the bank and loans.</summary>
        public Crpg.Game.Trade.TradeLedger Trade { get; } = new Crpg.Game.Trade.TradeLedger();

        /// <summary>GG-E: the Encyclopedia's found pages, unread dots and recalled creature facts.</summary>
        public Crpg.Game.Lore.EncyclopediaLedger Lore { get; } = new Crpg.Game.Lore.EncyclopediaLedger();

        /// <summary>FF-2: whom the party has met, and what each townsperson remembers of them.</summary>
        public Crpg.Game.World.PeopleMemory People { get; } = new Crpg.Game.World.PeopleMemory();

        /// <summary>FF-4: the valley's small things done (patches used today, herbs known, the memorial, jobs).</summary>
        public Crpg.Game.World.ActivityLog Activities { get; } = new Crpg.Game.World.ActivityLog();

        /// <summary>The party's clock (rest, Treat Wounds and healing immunities run on it).</summary>
        public PartyClock Clock { get; } = new PartyClock();

        /// <summary>The player difficulty setting (4-8), changeable any time from Options; saved.</summary>
        public Combat.Difficulty Difficulty { get; set; } = Combat.Difficulty.Normal;

        /// <summary>Elixirs run out as the clock moves.</summary>
        private void ExpireBuffs()
        {
            foreach (var member in _members)
            {
                member.Buffs.Expire(Clock.Seconds);
            }
        }

        public event Action Changed;

        public PartyMember Add(BuildData build)
        {
            if (_members.Count >= MaxMembers)
            {
                throw new InvalidOperationException($"The party is full ({MaxMembers}).");
            }

            var member = new PartyMember(build, Registry);
            member.CutOffFromSaint = () => member == MainCharacter && Flags.GetBool(AnathemaBrokenFlag);
            member.HeroPoints.Current = HeroPoints.SettingsFrom(Registry).Starting;
            _members.Add(member);
            UpdateLoyalty();
            Changed?.Invoke();
            return member;
        }

        /// <summary>S-7: a Loyal companion in the party gets the loyalty bonus; anyone else loses it.</summary>
        private void UpdateLoyalty()
        {
            foreach (var member in _members)
            {
                member.LoyaltyBonus = member.IsCompanion && Standing.IsLoyal(member.Build.CompanionId) ? Standing.Settings.Companion.LoyaltyBonus : 0;

                // U-1: a Devoted companion brings their Devoted move into fights.
                member.DevotedFeatId = member.IsCompanion && Standing.IsDevoted(member.Build.CompanionId) && Registry.TryGet<CompanionData>(member.Build.CompanionId, out var companion)
                    && !string.IsNullOrEmpty(companion.DevotedAbilityId) ? companion.DevotedAbilityId : null;
            }
        }

        /// <summary>Gives each member the same XP (PF2e party XP: everyone earns the full amount), and the camp too.</summary>
        public void AwardExperience(int amount)
        {
            foreach (var member in _members.Concat(_camp))
            {
                member.AddExperience(amount);
            }
        }

        /// <summary>A member waiting at camp (loading a save, or joining a full party).</summary>
        public PartyMember AddToCamp(BuildData build)
        {
            var member = new PartyMember(build, Registry);
            member.HeroPoints.Current = HeroPoints.SettingsFrom(Registry).Starting;
            _camp.Add(member);
            Changed?.Invoke();
            return member;
        }

        public PartyMember FindCompanion(string companionId) => _members.Concat(_camp).FirstOrDefault(m => m.Build.CompanionId == companionId);

        /// <summary>
        /// &lt;&lt;join_party&gt;&gt;: a companion joins, into the party if there's room, else to wait at camp. Returns a
        /// line for the log, or why they can't.
        /// </summary>
        public string JoinParty(string companionId)
        {
            var companion = Registry.Get<CompanionData>(companionId);
            if (FindCompanion(companionId) != null)
            {
                return $"{companion.Name} is already with you.";
            }

            if (Standing.HasLeft(companionId))
            {
                return $"{companion.Name} has left for good.";
            }

            var build = Registry.OfType<BuildData>().FirstOrDefault(b => b.CompanionId == companionId)
                ?? throw new InvalidOperationException($"No build for {companionId}.");
            Standing.Meet(companionId);
            if (_members.Count < MaxMembers)
            {
                Add(build.Clone());
                return $"{companion.Name} joins the party.";
            }

            AddToCamp(build.Clone());
            return $"{companion.Name} joins you and waits at camp.";
        }

        /// <summary>&lt;&lt;leave_party&gt;&gt;: a companion leaves the story (from the party or the camp) for good.</summary>
        public string LeaveParty(string companionId)
        {
            var member = FindCompanion(companionId);
            if (member == null)
            {
                return null;
            }

            _members.Remove(member);
            _camp.Remove(member);
            Standing.CompanionLeaves(companionId);
            UpdateLoyalty();
            Changed?.Invoke();
            return $"{member.Name} leaves the party.";
        }

        /// <summary>
        /// FF-11: a companion found waiting in the valley comes along on the spot (not only at a camp). With the party full
        /// it says so: send someone to camp first.
        /// </summary>
        public string BringIn(string companionId)
        {
            var waiting = _camp.FirstOrDefault(m => m.Build.CompanionId == companionId);
            if (waiting == null)
            {
                return FindCompanion(companionId) != null ? $"{FindCompanion(companionId).Name} is already with you." : null;
            }

            if (_members.Count >= MaxMembers)
            {
                return "The party is full. Send someone to camp first.";
            }

            return Swap(null, waiting, atCamp: true);
        }

        /// <summary>Why the two can't swap places (only at a camp; the main character always stays), or null.</summary>
        public string WhyCantSwap(PartyMember active, PartyMember waiting, bool atCamp)
        {
            if (!atCamp)
            {
                return "Companions can only be swapped at a camp.";
            }

            if (active != null && !_members.Contains(active))
            {
                return $"{active.Name} isn't in the party.";
            }

            if (active != null && !active.IsCompanion)
            {
                return "Your own character always stays in the party.";
            }

            if (waiting != null && !_camp.Contains(waiting))
            {
                return $"{waiting.Name} isn't at camp.";
            }

            if (active == null && waiting != null && _members.Count >= MaxMembers)
            {
                return "The party is full.";
            }

            return null;
        }

        /// <summary>At a camp: sends an active companion to camp, brings a waiting one in, or both (in the same slot).</summary>
        public string Swap(PartyMember active, PartyMember waiting, bool atCamp)
        {
            var why = WhyCantSwap(active, waiting, atCamp);
            if (why != null)
            {
                return why;
            }

            var slot = active != null ? _members.IndexOf(active) : _members.Count;
            if (active != null)
            {
                _members.Remove(active);
                _camp.Add(active);
            }

            if (waiting != null)
            {
                _camp.Remove(waiting);
                _members.Insert(System.Math.Min(slot, _members.Count), waiting);
            }

            UpdateLoyalty();
            Changed?.Invoke();
            return waiting != null && active != null ? $"{waiting.Name} takes {active.Name}'s place."
                : waiting != null ? $"{waiting.Name} joins the party." : $"{active.Name} waits at camp.";
        }
    }
}
