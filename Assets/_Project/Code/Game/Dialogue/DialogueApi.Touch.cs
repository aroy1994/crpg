using Crpg.Game.World;

namespace Crpg.Game.Dialogue
{
    /// <summary>FF-6: the touchable town's Yarn functions (the well).</summary>
    public sealed partial class DialogueApi
    {
        public string WellDrink() => Touch.DrinkWell(Party) ?? string.Empty;
    }
}
