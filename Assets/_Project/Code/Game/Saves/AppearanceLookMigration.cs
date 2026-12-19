using Crpg.Data;
using Crpg.Game.Characters.Looks;
using Newtonsoft.Json.Linq;

namespace Crpg.Game.Saves
{
    /// <summary>
    /// Format 2 to 3 (HH-13): a created hero's appearance carries a generated look. An older hero has none; it gets the
    /// default look for its ancestry, seeded from its name, so it looks the same every time the save loads (the same
    /// seed <see cref="LookResolver"/> would use). Companions keep their own made bodies, so they are left alone.
    /// </summary>
    public sealed class AppearanceLookMigration : ISaveMigration
    {
        public int From => 2;

        public void Upgrade(JObject save)
        {
            Upgrade(save["party"] as JArray);
            Upgrade(save["reserve"] as JArray);
        }

        private static void Upgrade(JArray members)
        {
            if (members == null)
            {
                return;
            }

            foreach (var member in members)
            {
                if (!(member?["build"] is JObject build) || !string.IsNullOrEmpty((string)build["companionId"]))
                {
                    continue;
                }

                var ancestry = (string)build["ancestryId"];
                if (string.IsNullOrEmpty(ancestry))
                {
                    continue;
                }

                if (!(build["appearance"] is JObject appearance))
                {
                    build["appearance"] = appearance = new JObject();
                }

                if (appearance["look"] is JObject)
                {
                    continue;
                }

                var name = (string)build["name"];
                appearance["look"] = new JObject
                {
                    ["version"] = AppearanceLookData.CurrentVersion,
                    ["ancestry"] = ancestry,
                    ["seed"] = LookGenerator.SeedFrom(string.IsNullOrWhiteSpace(name) ? (string)build["id"] : name),
                };
            }
        }
    }
}
