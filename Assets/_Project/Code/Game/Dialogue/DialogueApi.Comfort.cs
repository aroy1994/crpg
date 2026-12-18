using Crpg.Game.World;

namespace Crpg.Game.Dialogue
{
    /// <summary>FF-5: meals, cooking and beds, for the generated Comfort.yarn.</summary>
    public sealed partial class DialogueApi
    {
        public bool MealOnMenu(string mealId) => Comfort.OnMenu(Party, Comfort.Settings(Party.Registry).Meal(mealId));

        /// <summary>The whole party's price for a meal, in copper.</summary>
        public int MealPrice(string mealId)
        {
            var meal = Comfort.Settings(Party.Registry).Meal(mealId);
            return meal == null ? 0 : Comfort.PartyPrice(Party, meal);
        }

        /// <summary>The whole party's price, written as coins ("8 cp").</summary>
        public string MealPriceText(string mealId) => Crpg.Game.Inventory.Purse.Format(MealPrice(mealId));

        public string BuyMeal(string mealId) => Comfort.BuyMeal(Party, mealId);

        public int CanCook() => Comfort.CanCook(Party);

        public int Cook() => Comfort.Cook(Party);

        public bool CanRest() => Comfort.CanRest(Party);

        public bool Bunk() => Activities.Bunk(Party);
    }
}
