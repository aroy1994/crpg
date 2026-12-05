namespace Crpg.Rules.Dice
{
    /// <summary>
    /// The single source of randomness for the rules engine. Everything that rolls goes through this,
    /// so tests can substitute a scripted roller and force any outcome.
    /// </summary>
    public interface IDiceRoller
    {
        /// <summary>Rolls one die with the given number of sides. Returns a value from 1 to <paramref name="sides"/>.</summary>
        int Roll(int sides);
    }
}
