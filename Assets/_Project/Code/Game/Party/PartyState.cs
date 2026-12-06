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

        public PartyState(ContentRegistry registry, int startingCopper = 0)
        {
            Registry = registry ?? throw new ArgumentNullException(nameof(registry));
            Purse = new Purse(startingCopper);
            Clock.Advanced += ExpireBuffs;
            Standing = new PlayerStanding(registry, () => Clock.Seconds);
            Flags = new StoryFlags(registry);
            Standing.PartyCompanions = () => _members.Where(m => m.IsCompanion).Select(m => m.Build.CompanionId);
            Standing.Changed += change =>
            {
                if (change.Kind == StandingKind.Companion)
                {
                    UpdateLoyalty();
                }
            };
        }

        /// <summary>Real time played, in seconds (the save slot list shows it). The Unity side adds to it each frame.</summary>
        public double PlaySeconds { get; set; }

        /// <summary>
        /// Save sections owned by later systems (quests, dialogue), stored as raw JSON so the save keeps them even
        /// before those systems read them.
        /// </summary>
        public Dictionary<string, Newtonsoft.Json.Linq.JToken> SaveSections { get; } = new Dictionary<string, Newtonsoft.Json.Linq.JToken>();

        /// <summary>Saved characters whose content isn't loaded, kept to write back.</summary>
        public List<Newtonsoft.Json.Linq.JToken> KeptMembers { get; } = new List<Newtonsoft.Json.Linq.JToken>();

        /// <summary>Saved stash and loot items whose content isn't loaded, kept to write back.</summary>
        public List<Newtonsoft.Json.Linq.JToken> KeptStash { get; } = new List<Newtonsoft.Json.Linq.JToken>();

        public List<Newtonsoft.Json.Linq.JToken> KeptLoot { get; } = new List<Newtonsoft.Json.Linq.JToken>();

        /// <summary>Raised after the party rests (the autosave listens).</summary>
        public event Action Rested;

        public void RaiseRested() => Rested?.Invoke();

        /// <summary>Yarn variables and dialogue check attempts (task 4-5).</summary>
        public Crpg.Game.Dialogue.DialogueState Dialogue { get; set; } = new Crpg.Game.Dialogue.DialogueState();

        /// <summary>The global story flags (task 4-7).</summary>
        public StoryFlags Flags { get; }

        /// <summary>Morality, the Mark, reputation and companion approval (task 4-6).</summary>
        public PlayerStanding Standing { get; }

        public ContentRegistry Registry { get; }

        public IReadOnlyList<PartyMember> Members => _members;

        /// <summary>The player's own character: the first member who isn't a companion.</summary>
        public PartyMember MainCharacter => _members.FirstOrDefault(m => !m.IsCompanion);

        public Purse Purse { get; }

        public Stash Stash { get; } = new Stash();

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
            }
        }

        /// <summary>Gives each member the same XP (PF2e party XP: everyone earns the full amount).</summary>
        public void AwardExperience(int amount)
        {
            foreach (var member in _members)
            {
                member.AddExperience(amount);
            }
        }
    }
}
