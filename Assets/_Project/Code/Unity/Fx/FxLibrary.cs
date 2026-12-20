using Crpg.Unity.Combat;
using UnityEngine;

namespace Crpg.Unity.Fx
{
    /// <summary>
    /// QB-6: the materials the life and combat accent effects draw with, built by the editor (CombatFxBuilder) into a
    /// Resources folder so the shaders are in every build. The soft dots come from the combat library; the hard shapes
    /// (facets, frost flakes, leaves) are this task's own.
    /// </summary>
    public sealed class FxLibrary : ScriptableObject
    {
        public const string ResourceName = "FxLibrary";

        [Tooltip("Additive soft dot (sparks, motes, ward-free glows).")]
        public Material glow;

        [Tooltip("Blended soft dot (dust, smoke, breath, mist, clods).")]
        public Material soft;

        [Tooltip("Additive diamond facet (arcane geometry).")]
        public Material facet;

        [Tooltip("Additive six-pointed frost flake (the Mark, the Touched).")]
        public Material flake;

        [Tooltip("Additive pointed leaf (primal growth).")]
        public Material growth;

        [Tooltip("Blended pointed leaf (real leaves falling).")]
        public Material leaf;

        private static FxLibrary _loaded;
        private static bool _tried;

        public static FxLibrary Load()
        {
            if (!_tried)
            {
                _tried = true;
                _loaded = Resources.Load<FxLibrary>(ResourceName);
            }

            return _loaded;
        }

        /// <summary>The material for a kind of particle, falling back to the combat library's soft dots when this library isn't built.</summary>
        public static Material For(FxRecipe recipe) => Pick(Load(), recipe);

        /// <summary>The material for a kind of particle from a given library (the editor passes the asset it just built).</summary>
        public static Material Pick(FxLibrary library, FxRecipe recipe)
        {
            Material chosen = null;
            if (library != null)
            {
                switch (recipe)
                {
                    case FxRecipe.Facet: chosen = library.facet; break;
                    case FxRecipe.Flake: chosen = library.flake; break;
                    case FxRecipe.Growth: chosen = library.growth; break;
                    case FxRecipe.Leaf: chosen = library.leaf; break;
                    case FxRecipe.Dust:
                    case FxRecipe.Breath:
                    case FxRecipe.Clod:
                    case FxRecipe.Smoke:
                    case FxRecipe.Wisp: chosen = library.soft; break;
                    default: chosen = library.glow; break;
                }
            }

            if (chosen != null)
            {
                return chosen;
            }

            // Not built yet: soft dots from the combat library (blended for the dusty kinds, additive for the rest).
            var blended = recipe == FxRecipe.Dust || recipe == FxRecipe.Breath || recipe == FxRecipe.Clod || recipe == FxRecipe.Smoke || recipe == FxRecipe.Wisp || recipe == FxRecipe.Leaf;
            return blended && CreatureAuras.Shade != null ? CreatureAuras.Shade : CreatureAuras.Glow;
        }
    }
}
