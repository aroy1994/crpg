using System;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Rules.Creatures;
using Crpg.Rules.Progression;

namespace Crpg.Game.Party
{
    /// <summary>
    /// One character in the party: their build (every choice, as content IDs), XP, and the engine character built
    /// from it. Level-ups and respecs change the build and rebuild; damage taken carries over.
    /// </summary>
    public sealed class PartyMember
    {
        private readonly ContentRegistry _registry;

        public PartyMember(BuildData build, ContentRegistry registry)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            Build = build ?? throw new ArgumentNullException(nameof(build));
            Built = CharacterFactory.Create(build, registry);
        }

        public BuildData Build { get; private set; }

        public BuiltCharacter Built { get; private set; }

        public Character Character => Built.Character;

        public string Name => Build.Name;

        public int Level => Build.Level;

        public bool IsCompanion => Build.CompanionId != null;

        /// <summary>XP toward the next level. Can pass 1,000: the level-up waits for the player.</summary>
        public int Experience { get; private set; }

        /// <summary>Levels to take again after a respec (they cost no XP).</summary>
        public int PendingRespecLevels { get; private set; }

        public bool CanLevelUp => Level < Character.MaxLevel && (PendingRespecLevels > 0 || Experience >= ExperienceRules.PerLevel);

        /// <summary>Raised after any change to the build (level-up, respec, equipment), so screens can refresh.</summary>
        public event Action<PartyMember> Changed;

        public void AddExperience(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (Level < Character.MaxLevel)
            {
                Experience += amount;
                Changed?.Invoke(this);
            }
        }

        public LevelUpPlan PlanLevelUp()
        {
            if (!CanLevelUp)
            {
                throw new InvalidOperationException($"{Name} can't level up yet.");
            }

            return new LevelUpPlan(Build, _registry);
        }

        public void LevelUp(LevelUpPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            if (!CanLevelUp || plan.NewLevel != Level + 1)
            {
                throw new InvalidOperationException($"That plan isn't for {Name}'s next level.");
            }

            var build = plan.Apply();
            if (PendingRespecLevels > 0)
            {
                PendingRespecLevels--;
            }
            else
            {
                Experience -= ExperienceRules.PerLevel;
            }

            if (build.Level >= Character.MaxLevel)
            {
                Experience = 0;
            }

            Replace(build);
        }

        /// <summary>Swaps in a changed build (same character) and rebuilds, keeping damage taken.</summary>
        public void Replace(BuildData build)
        {
            var damage = Character.MaxHitPoints - Character.HitPoints;
            Build = build ?? throw new ArgumentNullException(nameof(build));
            Built = CharacterFactory.Create(build, _registry);
            Character.SetHitPoints(Character.MaxHitPoints - damage);
            Changed?.Invoke(this);
        }

        /// <summary>Starts over at level 1 with a new build; the lost levels come back as free level-ups (see <see cref="Respec"/>).</summary>
        internal void ResetTo(BuildData levelOneBuild, int levelsToRetake)
        {
            PendingRespecLevels = levelsToRetake;
            Replace(levelOneBuild);
        }
    }
}
