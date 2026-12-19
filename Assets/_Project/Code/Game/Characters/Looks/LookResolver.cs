using Crpg.Data;

namespace Crpg.Game.Characters.Looks
{
    /// <summary>
    /// HH-13: the look a build shows. A build with a saved look uses it (fitted to its ancestry); one without (an old
    /// save, a hand-written companion) gets the default look for its ancestry, seeded from its name so it is the same
    /// every time it is shown.
    /// </summary>
    public static class LookResolver
    {
        public static AppearanceLookData For(LookBook book, BuildData build)
        {
            if (book == null || build == null || !book.HasProfile(build.AncestryId))
            {
                return null;
            }

            var saved = build.Appearance?.Look;
            AppearanceLookData look;
            if (saved != null)
            {
                look = saved.Clone();
                LookGenerator.Fit(book, look, build.AncestryId);
            }
            else
            {
                look = LookGenerator.Default(book, build.AncestryId, SeedFor(build));
            }

            if (look.BodyType == null)
            {
                look.BodyType = BodyTypeHint(book.ProfileFor(build.AncestryId), build.Pronouns);
            }

            return LookGenerator.Complete(book, look);
        }

        /// <summary>
        /// A hero with no chosen body type (an old save) whose pronouns are she/her gets the second body type and
        /// he/him the first, so an older hero's new body matches how the game already speaks of them; else the seed picks.
        /// </summary>
        public static string BodyTypeHint(AppearanceProfileData profile, string pronouns)
        {
            if (profile == null || profile.BodyTypes.Count < 2 || string.IsNullOrWhiteSpace(pronouns))
            {
                return null;
            }

            var p = pronouns.Trim().ToLowerInvariant();
            return p.StartsWith("she") ? profile.BodyTypes[1].Id : p.StartsWith("he") ? profile.BodyTypes[0].Id : null;
        }

        /// <summary>The seed of a build with no saved look: its name, else its ID.</summary>
        public static int SeedFor(BuildData build) => LookGenerator.SeedFrom(string.IsNullOrWhiteSpace(build.Name) ? build.Id : build.Name);

        /// <summary>The armour category the build is dressed for ("none" without armour).</summary>
        public static string ArmorCategoryOf(LookBook book, BuildData build) => book.ArmorCategoryOf(build?.Armor);
    }
}
