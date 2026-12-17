using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Story;

namespace Crpg.Game.Holdings
{
    /// <summary>
    /// What the holding may read and write of the player's standing. The game passes <see cref="StandingService"/>
    /// (PlayerStanding); tests pass a double to prove every write goes through here (H-A rule 4).
    /// </summary>
    public interface IHoldingStanding
    {
        int Get(string id);

        void Change(string id, int amount, string reason);

        /// <summary>The approval word (Devoted, Loyal... Disillusioned) for a companion or an individual.</summary>
        string ApprovalWord(string id);
    }

    /// <summary>What the holding may read and write of the story flags (the game passes <see cref="FlagService"/>).</summary>
    public interface IHoldingFlags
    {
        bool GetBool(string id);

        int GetInt(string id);

        /// <summary>True once the flag holds something other than its default.</summary>
        bool IsSet(string id);

        void Set(string id, bool value);

        void Set(string id, int value);
    }

    /// <summary>Skill modifiers from the rules engine: a seated advisor's or follower's own, and the player's.</summary>
    public interface IHoldingSkills
    {
        /// <summary>The person's modifier for a skill statistic (skill.society...); null if they have no build.</summary>
        int? SkillModifier(string personId, string skillId);

        int PlayerSkillModifier(string skillId);
    }

    /// <summary>The real standing service: PlayerStanding.</summary>
    public sealed class StandingService : IHoldingStanding
    {
        private readonly PlayerStanding _standing;

        public StandingService(PlayerStanding standing)
        {
            _standing = standing ?? throw new ArgumentNullException(nameof(standing));
        }

        public int Get(string id) => _standing.Get(id);

        public void Change(string id, int amount, string reason) => _standing.Change(id, amount, reason);

        /// <summary>The approval column of the standing band the value falls in, for companions and individuals alike.</summary>
        public string ApprovalWord(string id)
        {
            var value = _standing.Get(id);
            var words = _standing.Settings.Words;
            return (words.FirstOrDefault(w => value >= w.Min) ?? words.Last()).Approval;
        }
    }

    /// <summary>The real flag service: the global story-flag store.</summary>
    public sealed class FlagService : IHoldingFlags
    {
        private readonly StoryFlags _flags;

        public FlagService(StoryFlags flags)
        {
            _flags = flags ?? throw new ArgumentNullException(nameof(flags));
        }

        public bool GetBool(string id) => _flags.GetBool(id);

        public int GetInt(string id) => _flags.GetInt(id);

        public bool IsSet(string id) => _flags.IsSet(id);

        public void Set(string id, bool value) => _flags.Set(id, value);

        public void Set(string id, int value) => _flags.Set(id, value);
    }

    /// <summary>
    /// Skill modifiers through the rules engine. A companion in the party (or at camp) uses their character as they
    /// are now; otherwise their build is built fresh. An individual uses the build their seat-candidate data names.
    /// </summary>
    public sealed class PartySkills : IHoldingSkills
    {
        private readonly PartyState _party;
        private readonly Dictionary<string, Crpg.Rules.Creatures.Character> _built = new Dictionary<string, Crpg.Rules.Creatures.Character>();

        public PartySkills(PartyState party)
        {
            _party = party ?? throw new ArgumentNullException(nameof(party));
        }

        public int? SkillModifier(string personId, string skillId)
        {
            var character = CharacterOf(personId);
            return character?.GetStatistic(skillId).Modifier;
        }

        public int PlayerSkillModifier(string skillId)
        {
            var main = _party.MainCharacter;
            return main == null ? 0 : main.Character.GetStatistic(skillId).Modifier;
        }

        private Crpg.Rules.Creatures.Character CharacterOf(string personId)
        {
            var member = _party.Members.Concat(_party.Camp).FirstOrDefault(m => m.Build.CompanionId == personId);
            if (member != null)
            {
                return member.Character;
            }

            if (_built.TryGetValue(personId, out var cached))
            {
                return cached;
            }

            var registry = _party.Registry;
            BuildData build = null;
            if (registry.TryGet<CompanionData>(personId, out _))
            {
                build = registry.OfType<BuildData>().FirstOrDefault(b => b.CompanionId == personId);
            }
            else if (registry.TryGet<IndividualData>(personId, out var individual) && individual.SeatCandidate?.SeatBuild != null)
            {
                build = registry.Get<BuildData>(individual.SeatCandidate.SeatBuild);
            }
            else if (!registry.Contains(personId))
            {
                throw new ArgumentException($"\"{personId}\" isn't a companion or individual.", nameof(personId));
            }

            var character = build == null ? null : CharacterFactory.Create(build, registry).Character;
            _built[personId] = character;
            return character;
        }
    }
}
