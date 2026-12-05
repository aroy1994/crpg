using System;

namespace Crpg.Rules.Dice
{
    /// <summary>Real dice for play. Pass a seed to make a sequence repeatable (useful for replays and bug reports).</summary>
    public sealed class RandomDiceRoller : IDiceRoller
    {
        private readonly Random _random;

        public RandomDiceRoller()
        {
            _random = new Random();
        }

        public RandomDiceRoller(int seed)
        {
            _random = new Random(seed);
        }

        public int Roll(int sides)
        {
            if (sides < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(sides), sides, "A die needs at least one side.");
            }

            return _random.Next(1, sides + 1);
        }
    }
}
