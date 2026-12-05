using System;
using System.Collections.Generic;

namespace Crpg.Rules.Dice
{
    /// <summary>
    /// Returns a fixed sequence of rolls, for tests. Throws if a scripted value can't come from the die being
    /// rolled, or if the script runs out, so a test fails loudly instead of silently rolling something else.
    /// </summary>
    public sealed class ScriptedDiceRoller : IDiceRoller
    {
        private readonly Queue<int> _rolls;

        public ScriptedDiceRoller(params int[] rolls)
        {
            _rolls = new Queue<int>(rolls ?? Array.Empty<int>());
        }

        public int Remaining => _rolls.Count;

        public void Enqueue(params int[] rolls)
        {
            foreach (var roll in rolls)
            {
                _rolls.Enqueue(roll);
            }
        }

        public int Roll(int sides)
        {
            if (_rolls.Count == 0)
            {
                throw new InvalidOperationException($"ScriptedDiceRoller ran out of rolls (asked for a d{sides}).");
            }

            var roll = _rolls.Dequeue();
            if (roll < 1 || roll > sides)
            {
                throw new InvalidOperationException($"Scripted roll {roll} is impossible on a d{sides}.");
            }

            return roll;
        }
    }
}
