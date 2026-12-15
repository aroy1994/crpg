using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Editor.Art;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crpg.Tests.EditMode.Art
{
    /// <summary>
    /// CC-0 and CC-1 (Batch 11, the art switch): the plain rules of the converter (which shader, how the maps move,
    /// which glows stay, where the legacy copies go), and that no scene of the build is left in the old look.
    /// </summary>
    public class ArtLookTests
    {
        // ---- The world's materials ----

        [Test]
        public void AFlatColourBecomesPlainUrpLit()
        {
            var plan = ArtLookRules.PlanWorld(new ArtLookRules.PaintedSource { Name = "Plaster" }, usedByAFadingWall: false);
            Assert.AreEqual(ArtLookRules.UrpLitShader, plan.Shader);
            Assert.IsFalse(plan.VertexTint);
            Assert.IsFalse(plan.NormalMap);
            Assert.IsFalse(plan.MaskMap);
            Assert.AreEqual(ArtLookRules.PlainSmoothness, plan.Smoothness, 0.0001f);
            Assert.AreEqual(0f, plan.Metallic);
            Assert.IsFalse(plan.Emission);
            Assert.AreEqual("none", plan.EmissionNote);
        }

        [Test]
        public void VertexColoursNeedOurShader()
        {
            var plan = ArtLookRules.PlanWorld(new ArtLookRules.PaintedSource { Name = "Kit Paint", VertexColors = true }, usedByAFadingWall: false);
            Assert.AreEqual(ArtLookRules.WorldLitShader, plan.Shader);
            Assert.IsTrue(plan.VertexTint);
        }

        [Test]
        public void AFadingWallNeedsOurShader()
        {
            var plan = ArtLookRules.PlanWorld(new ArtLookRules.PaintedSource { Name = "Stone Wall" }, usedByAFadingWall: true);
            Assert.AreEqual(ArtLookRules.WorldLitShader, plan.Shader, "URP Lit has no _Fade");
            Assert.IsFalse(plan.VertexTint);
        }

        [Test]
        public void ABakedPieceKeepsItsMaps()
        {
            var source = new ArtLookRules.PaintedSource { Name = "M_barrel", HasNormalMap = true, HasMaskMap = true };
            var plan = ArtLookRules.PlanWorld(source, usedByAFadingWall: false);
            Assert.AreEqual(ArtLookRules.UrpLitShader, plan.Shader);
            Assert.IsTrue(plan.NormalMap);
            Assert.IsTrue(plan.MaskMap);
            // With a mask the material's smoothness only scales the mask's alpha.
            Assert.AreEqual(ArtLookRules.MaskSmoothnessScale, plan.Smoothness, 0.0001f);
        }

        [TestCase(0f, 0.12f)]
        [TestCase(0.5f, 0.425f)]
        [TestCase(0.8f, 0.68f)]
        [TestCase(1f, 0.7f)]
        public void AHandSetSheenCarriesOverButNeverAsAMirror(float sheen, float expected)
        {
            Assert.AreEqual(expected, ArtLookRules.SmoothnessFromSheen(sheen), 0.0001f);
        }

        [Test]
        public void TheMatteSmoothnessIsStableWhenABuilderRunsAgain()
        {
            // A builder that doesn't set the sheen leaves the lit smoothness on the material; reading it back as a
            // sheen must give the same value again, or every rebuild would shift the surface.
            Assert.AreEqual(ArtLookRules.PlainSmoothness, ArtLookRules.SmoothnessFromSheen(ArtLookRules.PlainSmoothness), 0.0001f);
        }

        // ---- Glows: fire, lamps, spells, ward-light and the Mark only ----

        [TestCase("M_mine_lantern_post", "T_mine_lantern_post_Emission", true)]
        [TestCase("Kit Glow", "", true)]
        [TestCase("Kit Rune", "", true)]
        [TestCase("Kit Ward", "", true)]
        [TestCase("Campfire", "", true)]
        [TestCase("Chapel Window", "", true)]
        [TestCase("Lantern Glow", "", true)]
        [TestCase("Broken Ward", "", true)]
        [TestCase("Breach Glow", "", true)]
        [TestCase("M_sword_arming_magic_gold", "T_sword_arming_magic_gold_Emission", true)]
        [TestCase("M_wand_gem", "T_wand_gem_Emission", true)]
        [TestCase("M_crypt_wall_torch_sconce", "", true)]
        [TestCase("M_iron-brazier", "", true)]
        [TestCase("elder_glow", "T_elder_detail_Emission", true)]
        [TestCase("Daylight", "", false)]
        [TestCase("M_camp_cooking_pot_tripod", "", true)] // CC-1: the pot hangs over its camp fire; the glow is the embers
        [TestCase("Market Stall", "", false)]
        [TestCase("Plaster", "", false)]
        public void OnlyTheAllowedLightSourcesGlow(string material, string glowMap, bool allowed)
        {
            Assert.AreEqual(allowed, ArtLookRules.EmissionAllowed(material, glowMap, glowMap.Length > 0, out var why), why);
        }

        [Test]
        public void AMarketIsNotTheMark()
        {
            // Whole words only: "market" must not pass because it starts with "mark".
            Assert.IsFalse(ArtLookRules.EmissionAllowed("market_detail", "T_market_detail_Emission", true, out _));
            Assert.IsTrue(ArtLookRules.EmissionAllowed("The Mark", string.Empty, false, out _));
        }

        [Test]
        public void ElderStoneGlowsOnlyThroughAMap()
        {
            // Ward-light runs in carved channels: a whole stone glowing by a flat colour is not ward-light.
            Assert.IsFalse(ArtLookRules.EmissionAllowed("M_elder_vault_frame", string.Empty, false, out _));
            Assert.IsTrue(ArtLookRules.EmissionAllowed("M_elder_vault_frame", "T_elder_vault_frame_Emission", true, out _));
        }

        [Test]
        public void ADisallowedGlowIsDroppedAndSaysWhy()
        {
            var plan = ArtLookRules.PlanWorld(new ArtLookRules.PaintedSource { Name = "Daylight", EmissionStrength = 0.6f }, usedByAFadingWall: false);
            Assert.IsFalse(plan.Emission);
            StringAssert.StartsWith("dropped", plan.EmissionNote);

            plan = ArtLookRules.PlanWorld(new ArtLookRules.PaintedSource { Name = "Lantern Glow", EmissionStrength = 2f }, usedByAFadingWall: false);
            Assert.IsTrue(plan.Emission);
            StringAssert.StartsWith("kept", plan.EmissionNote);
        }

        [Test]
        public void NamesSplitIntoWords()
        {
            CollectionAssert.AreEqual(new[] { "m", "mine", "lantern", "post" }, ArtLookRules.Words("M_mine_lantern_post").ToList());
            CollectionAssert.AreEqual(new[] { "regalia", "crown", "plinth" }, ArtLookRules.Words("regaliaCrownPlinth").ToList());
            CollectionAssert.AreEqual(new[] { "iron", "candle", "sconce" }, ArtLookRules.Words("iron-candle-sconce 2").ToList());
            CollectionAssert.IsEmpty(ArtLookRules.Words(null).ToList());
        }

        // ---- Characters ----

        [TestCase("town-guard_Painted", true)]
        [TestCase("blackwood-man-at-arms_Painted", true)]
        [TestCase("captain-hale_Painted", true)]
        [TestCase("weaver_Painted", false)]
        [TestCase("father-tobin_Painted_Tint_grey", false)]
        public void OnlyArmouredCharactersGuessAtMetal(string material, bool armoured)
        {
            Assert.AreEqual(armoured ? ArtLookRules.ArmouredMetalGuess : 0f, ArtLookRules.MetalGuessFor(material));
        }

        [Test]
        public void SkinIsSoftClothIsMatteMetalIsWorn()
        {
            Assert.Less(ArtLookRules.FigureClothSmoothness, ArtLookRules.FigureSkinSmoothness);
            Assert.LessOrEqual(ArtLookRules.FigureSkinSmoothness, 0.35f, "skin must not be glossy");
            Assert.LessOrEqual(ArtLookRules.FigureMetalSmoothness, 0.5f, "metal is worn, not polished");
        }

        // ---- What may be changed ----

        [TestCase("Assets/_Project/Scenes/Greybox/Materials/Stone.mat", true)]
        [TestCase("Assets/_Project/Art/ThirdParty/Polytope/Carter 23_Painted.mat", true)]
        [TestCase("Assets/_Project/Art/Legacy/Materials/Scenes/Greybox/Materials/Stone.mat", false)]
        [TestCase("Assets/_Project/Art/LookTest/Materials/B_Stone.mat", false)]
        [TestCase("Assets/Polytope Studio/Lowpoly_Characters/Materials/PT_Armors_Material.mat", false)]
        [TestCase("Assets/Settings/PC_RPAsset.asset", false)]
        public void OnlyOurOwnMaterialsAreChanged(string path, bool mayChange)
        {
            Assert.AreEqual(mayChange, ArtLookRules.MayChange(path));
        }

        [Test]
        public void PackFilesAreOutsideTheProjectFolder()
        {
            Assert.IsTrue(ArtLookRules.IsPackFile("Assets/StylizedHandPaintedDungeon(Free)/Materials/Wall.mat"));
            Assert.IsFalse(ArtLookRules.IsPackFile("Assets/_Project/Art/ThirdParty/L2SDungeon/Wall.mat"));
            Assert.IsFalse(ArtLookRules.IsPackFile("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Lit.mat"));
        }

        // ---- Legacy copies ----

        [Test]
        public void ALegacyCopyKeepsItsNameAndMirrorsItsFolder()
        {
            var a = ArtLookRules.LegacyPathFor("Assets/_Project/Scenes/Greybox/Materials/Stone.mat");
            var b = ArtLookRules.LegacyPathFor("Assets/_Project/Scenes/Test_Movement/Materials/Stone.mat");
            Assert.AreEqual("Assets/_Project/Art/Legacy/Materials/Scenes/Greybox/Materials/Stone.mat", a);
            Assert.AreNotEqual(a, b, "two materials with one name must not share a copy");
            Assert.AreEqual("Stone.mat", Path.GetFileName(a));
            Assert.AreEqual("Stone.mat", Path.GetFileName(b));
        }

        [Test]
        public void SettingsAssetsGoBesideTheMaterials()
        {
            Assert.AreEqual("Assets/_Project/Art/Legacy/Settings/Settings/PC_RPAsset.asset", ArtLookRules.LegacyPathFor("Assets/Settings/PC_RPAsset.asset"));
            Assert.AreEqual("Assets/_Project/Art/Legacy/Settings/Art/Lighting/Preset_Dungeon.asset", ArtLookRules.LegacyPathFor(@"Assets\_Project\Art\Lighting\Preset_Dungeon.asset"));
            Assert.Throws<System.ArgumentException>(() => ArtLookRules.LegacyPathFor("Packages/com.unity.something/X.mat"));
        }

        [Test]
        public void TheLegacyMapRoundTrips()
        {
            var map = new ArtLookRules.LegacyMap();
            map.Set("Assets/_Project/Art/Legacy/Materials/Scenes/Greybox/Materials/Stone.mat", "Assets/_Project/Scenes/Greybox/Materials/Stone.mat", "0123456789abcdef0123456789abcdef");
            map.Set("Assets/_Project/Art/Legacy/Materials/Art/Generated/Materials/Kit Paint.mat", "Assets/_Project/Art/Generated/Materials/Kit Paint.mat", "fedcba9876543210fedcba9876543210");

            var back = ArtLookRules.LegacyMap.FromJson(map.ToJson());
            Assert.AreEqual(1, back.Version);
            Assert.AreEqual(2, back.Entries.Count);
            // Sorted by original, so the file diffs cleanly.
            Assert.AreEqual("Assets/_Project/Art/Generated/Materials/Kit Paint.mat", back.Entries[0].Original);
            var stone = back.ForOriginal("Assets/_Project/Scenes/Greybox/Materials/Stone.mat", null);
            Assert.IsNotNull(stone);
            Assert.AreEqual("0123456789abcdef0123456789abcdef", stone.Guid);
            Assert.AreEqual("Assets/_Project/Art/Legacy/Materials/Scenes/Greybox/Materials/Stone.mat", stone.Legacy);
        }

        [Test]
        public void TheLegacyMapFindsAMovedAssetByItsGuid()
        {
            var map = new ArtLookRules.LegacyMap();
            map.Set("Assets/_Project/Art/Legacy/Materials/A/Stone.mat", "Assets/_Project/A/Stone.mat", "0123456789abcdef0123456789abcdef");
            Assert.IsNotNull(map.ForOriginal("Assets/_Project/Moved/Stone.mat", "0123456789abcdef0123456789abcdef"));
            Assert.IsNull(map.ForOriginal("Assets/_Project/Moved/Stone.mat", "ffffffffffffffffffffffffffffffff"));

            // Setting it again updates the one entry instead of adding a second.
            map.Set("Assets/_Project/Art/Legacy/Materials/A/Stone.mat", "Assets/_Project/Moved/Stone.mat", "0123456789abcdef0123456789abcdef");
            Assert.AreEqual(1, map.Entries.Count);
            Assert.AreEqual("Assets/_Project/Moved/Stone.mat", map.Entries[0].Original);
        }

        [Test]
        public void AnEmptyOrMissingMapIsAnEmptyMap()
        {
            Assert.AreEqual(0, ArtLookRules.LegacyMap.FromJson(null).Entries.Count);
            Assert.AreEqual(0, ArtLookRules.LegacyMap.FromJson("  ").Entries.Count);
        }

        // ---- Which look is live ----

        [Test]
        public void ThePaintedLookIsLiveUntilConvertRuns()
        {
            var state = ArtLookRules.LookState.FromJson(null);
            Assert.IsFalse(state.IsLit);
            Assert.AreEqual(ArtLookRules.LookState.Painted, state.Look);
        }

        [Test]
        public void AWorldMaterialKeepsTheFadeUnlessConvertListedItAsPlain()
        {
            var state = new ArtLookRules.LookState { Look = ArtLookRules.LookState.Lit, Plain = new List<string> { "aaaa" } };
            var back = ArtLookRules.LookState.FromJson(state.ToJson());
            Assert.IsTrue(back.IsLit);
            Assert.IsFalse(back.NeedsFade("aaaa"));
            Assert.IsTrue(back.NeedsFade("bbbb"), "a material Convert has not seen must keep the wall fade");
            Assert.IsTrue(back.NeedsFade(string.Empty), "a material that is not an asset must keep the wall fade");
        }

        // ---- The scenes ----

        [Test]
        public void NoSceneOfTheBuildIsLeftInTheOldLook()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToList();
            Assert.IsNotEmpty(scenes, "the build list is empty");
            var left = new List<string>();
            foreach (var scene in scenes)
            {
                var old = AssetDatabase.GetDependencies(scene, true).Where(d => ArtLookRules.OldLookShaderPaths.Contains(d)).Select(Path.GetFileNameWithoutExtension).ToList();
                if (old.Count > 0)
                {
                    left.Add($"{Path.GetFileNameWithoutExtension(scene)} ({string.Join(", ", old)})");
                }
            }

            Assert.IsEmpty(left, "These scenes still use Crpg/World/Painted or Crpg/Art/MaskTint: " + string.Join("; ", left) + ".\n" +
                "Fix: " + ArtLookRules.ConvertHint + ", then rebuild the scenes; CRPG > Art > Check Look names every renderer.");
        }

        [Test]
        public void TheLitShadersCompileWithEveryFeatureOn()
        {
            Compile(ArtLookRules.WorldLitShader, "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP", "_EMISSION", "_VERTEXCOLORUSE_WEAR", "FOG_EXP2");
            Compile(ArtLookRules.WorldLitShader, "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_ALPHATEST_ON", "_VERTEXCOLORUSE_SWAY", "FOG_EXP2");
            Compile(ArtLookRules.WorldLitShader, "_VERTEXCOLORUSE_TINT", "_EMISSION", "FOG_LINEAR");
            Compile(ArtLookRules.FigureLitShader, "_BASE_ONLY", "_CLOTH_TINT", "FOG_EXP2");
        }

        private static void Compile(string shaderName, params string[] keywords)
        {
            var shader = Shader.Find(shaderName);
            Assert.IsNotNull(shader, shaderName);
            var material = new Material(shader);
            foreach (var keyword in keywords)
            {
                material.EnableKeyword(keyword);
            }

            for (var pass = 0; pass < shader.passCount; pass++)
            {
                ShaderUtil.CompilePass(material, pass, true);
            }

            Object.DestroyImmediate(material);
            var errors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                .Select(m => $"{m.message} (line {m.line})").ToList();
            Assert.IsEmpty(errors, shaderName + " [" + string.Join(" ", keywords) + "]\n" + string.Join("\n", errors));
        }
    }
}
