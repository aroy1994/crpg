using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Characters.Looks;
using Crpg.Unity.Content;
using UnityEngine;

namespace Crpg.Unity.Characters
{
    /// <summary>
    /// What builds a generated body from a <see cref="LookRecipe"/>. The UMA layer (Crpg.Uma) is the only one; it
    /// registers itself when the game starts, so this assembly never needs UMA.
    /// </summary>
    public interface IGeneratedBodyProvider
    {
        /// <summary>
        /// A body for the recipe under <paramref name="parent"/>, feet at the parent's origin, switched on. The
        /// returned object is unscaled (callers set its scale freely); the body's own height sits on a child. With
        /// <paramref name="driven"/> true it walks and fights (a FigureAnimator is added once it has a skeleton).
        /// Null when the body can't be built here (then the caller keeps its stand-in).
        /// </summary>
        GameObject Spawn(LookRecipe recipe, Transform parent, bool driven);

        /// <summary>Rebuilds a body made by <see cref="Spawn"/> with a new recipe, in place. False if it couldn't.</summary>
        bool Apply(GameObject body, LookRecipe recipe);

        /// <summary>Whether a wardrobe recipe is in the UMA library on this computer.</summary>
        bool HasRecipe(string recipeName);

        /// <summary>
        /// Whether a body can be built right now (a scene is loaded, the library is set up). Cheap, and it must not
        /// start the body builder itself: while it is false nothing asks the provider for anything.
        /// </summary>
        bool CanBuildNow { get; }
    }

    /// <summary>
    /// HH-9/HH-13: the generated hero bodies, for everything that draws a hero: the party slot
    /// (<see cref="Crpg.Unity.Art.PartyFigures"/>), the creation preview (<see cref="AppearanceView"/>) and the
    /// portraits (<see cref="AppearancePortraits"/>). Without a provider (UMA not imported, a batch tool) nothing
    /// changes: the stand-in figures are shown as before.
    /// </summary>
    public static class GeneratedBodies
    {
        private static LookBook _book;
        private static ContentRegistry _bookRegistry;

        public static IGeneratedBodyProvider Provider { get; set; }

        /// <summary>Tests set the registry the looks come from; null uses the game's.</summary>
        public static ContentRegistry RegistryOverride { get; set; }

        public static LookBook Book
        {
            get
            {
                var registry = RegistryOverride ?? ContentSource.Registry;
                if (_book == null || _bookRegistry != registry)
                {
                    _book = new LookBook(registry);
                    _bookRegistry = registry;
                    var provider = Provider;
                    _book.Available = look => provider == null || look.Recipes == null || look.Recipes.Values.SelectManyAll(provider.HasRecipe);
                }

                return _book;
            }
        }

        /// <summary>Forgets the cached look book (the provider or the content changed).</summary>
        public static void Reset() => _book = null;

        /// <summary>
        /// True when a generated body can be built now. False without a provider, between scenes or before UMA is
        /// set up: everything that draws a hero then shows the older figure, and the generator isn't offered.
        /// </summary>
        public static bool Ready => Provider != null && Provider.CanBuildNow;

        /// <summary>
        /// The look a build is drawn with, or null when it keeps another figure: a companion (their own model), a hero
        /// who chose a ready-made model body this scene can show (BB-5; the generator never picks one), or an ancestry
        /// with no appearance profile.
        /// </summary>
        public static AppearanceLookData LookOf(BuildData build)
        {
            if (!Ready || build == null || !string.IsNullOrEmpty(build.CompanionId))
            {
                return null;
            }

            if (HeroBodies.IsModel(build.Appearance?.Body) && Crpg.Unity.Art.PartyFigures.CanShow(build.Appearance.Body))
            {
                return null;
            }

            return LookResolver.For(Book, build);
        }

        /// <summary>The recipe for a build in its equipped armour, or null (see <see cref="LookOf"/>).</summary>
        public static LookRecipe RecipeOf(BuildData build)
        {
            var look = LookOf(build);
            return look == null ? null : LookRecipe.For(Book, look, LookResolver.ArmorCategoryOf(Book, build));
        }

        /// <summary>The recipe for a look being made (creation, the mirror): no armour, the travelling clothes.</summary>
        public static LookRecipe RecipeOf(AppearanceLookData look, string armorCategory = LookBook.NoArmor) =>
            !Ready || look == null ? null : LookRecipe.For(Book, look, armorCategory);

        /// <summary>The recipe for an appearance being shown (creation, a portrait), or null when it shows a model body or no look.</summary>
        public static LookRecipe RecipeOf(BuildAppearanceData appearance) =>
            appearance?.Look == null || (HeroBodies.IsModel(appearance.Body) && Crpg.Unity.Art.PartyFigures.CanShow(appearance.Body)) ? null : RecipeOf(appearance.Look);

        /// <summary>What a body is a copy of, so a slot already wearing it isn't rebuilt.</summary>
        public static string WearKey(LookRecipe recipe) => recipe == null ? null : "look|" + recipe.Look.Key() + "|" + string.Join(",", recipe.Wardrobe);

        public static GameObject Spawn(LookRecipe recipe, Transform parent, bool driven)
        {
            if (!Ready || recipe == null)
            {
                return null;
            }

            try
            {
                return Provider.Spawn(recipe, parent, driven);
            }
            catch (System.Exception e)
            {
                // A body that fails to build must never stop the game: the stand-in shows instead.
                Debug.LogError($"Generated body failed to build ({recipe.Race}): {e}");
                return null;
            }
        }

        public static bool Apply(GameObject body, LookRecipe recipe)
        {
            if (!Ready || body == null || recipe == null)
            {
                return false;
            }

            try
            {
                return Provider.Apply(body, recipe);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Generated body failed to rebuild ({recipe.Race}): {e}");
                return false;
            }
        }

        private static bool SelectManyAll(this System.Collections.Generic.IEnumerable<System.Collections.Generic.List<string>> lists, System.Func<string, bool> has)
        {
            foreach (var list in lists)
            {
                if (list == null)
                {
                    continue;
                }

                foreach (var name in list)
                {
                    if (!has(name))
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
