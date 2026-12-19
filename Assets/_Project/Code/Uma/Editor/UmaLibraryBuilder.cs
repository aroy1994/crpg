using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Game.Characters.Looks;
using Crpg.Uma;
using Crpg.Unity.Characters;
using Crpg.Unity.Content;
using UMA;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor.Uma
{
    /// <summary>
    /// HH-9 to HH-11: checks and sets up everything the generated bodies need, in one batch run:
    /// the settings asset with the shared humanoid controllers; every body type's UMA race; every wardrobe recipe the
    /// looks name; every DNA name the sliders move; the shaders of UMA's materials under URP; and a test build of
    /// every pickable ancestry's two body types (underclothes on, renderers with supported shaders). Writes
    /// Logs/uma-library.log and exits 0 when nothing is wrong, 1 otherwise. Nothing under Assets/UMA is changed.
    /// </summary>
    public static class UmaLibraryBuilder
    {
        public const string SettingsFolder = "Assets/_Project/Art/Generated/Uma/Resources";
        public const string SettingsPath = SettingsFolder + "/" + CrpgUmaSettings.ResourceName + ".asset";
        public const string MaleController = "Assets/_Project/Art/Generated/Characters/Humanoid.controller";
        public const string FemaleController = "Assets/_Project/Art/Generated/Characters/Humanoid_Female.overrideController";
        public const string LogPath = "Logs/uma-library.log";

        /// <summary>Batch entry: -executeMethod Crpg.Editor.Uma.UmaLibraryBuilder.FromCommandLine</summary>
        public static void FromCommandLine()
        {
            var report = new Report();
            try
            {
                Build(report, buildBodies: true);
            }
            catch (Exception e)
            {
                report.Error("the builder stopped: " + e);
            }

            report.Write(LogPath);
            Debug.Log(report.Text);
            EditorApplication.Exit(report.Errors == 0 ? 0 : 1);
        }

        [MenuItem("CRPG/UMA/Build and check the generated bodies")]
        public static void FromMenu()
        {
            var report = new Report();
            Build(report, buildBodies: true);
            report.Write(LogPath);
            Debug.Log(report.Text);
        }

        public static void Build(Report report, bool buildBodies)
        {
            var settings = MakeSettings(report);
            var indexer = UMAAssetIndexer.Instance;
            if (indexer == null)
            {
                report.Error("UMA's asset index is missing: run Tools/Setup/install-uma.ps1, then UMA > Rebuild Global Library.");
                return;
            }

            var registry = ContentSource.Registry;
            var profiles = registry.OfType<AppearanceProfileData>().OrderBy(p => p.Id, StringComparer.Ordinal).ToList();
            var looks = registry.OfType<LookData>().OrderBy(l => l.Id, StringComparer.Ordinal).ToList();
            CheckProfiles(report, registry, profiles, indexer);
            CheckRecipes(report, looks, indexer);
            CheckDna(report, looks, profiles, indexer);
            CheckCompatibility(report, registry, profiles, indexer);
            CheckShaders(report, indexer);
            if (buildBodies)
            {
                BuildBodies(report, registry, profiles, settings);
            }
        }

        private static CrpgUmaSettings MakeSettings(Report report)
        {
            Directory.CreateDirectory(SettingsFolder);
            var settings = AssetDatabase.LoadAssetAtPath<CrpgUmaSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<CrpgUmaSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                report.Line($"made {SettingsPath}");
            }

            settings.controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(MaleController);
            settings.femaleController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(FemaleController);
            if (settings.controller == null)
            {
                report.Error($"{MaleController} is missing: run Crpg.Editor.HumanoidControllerBuilder.BuildFromCommandLine first.");
            }

            if (settings.femaleController == null)
            {
                report.Warning($"{FemaleController} is missing: the second body type uses the first one's clips.");
            }

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return settings;
        }

        private static void CheckProfiles(Report report, ContentRegistry registry, List<AppearanceProfileData> profiles, UMAAssetIndexer indexer)
        {
            foreach (var ancestry in registry.OfType<AncestryData>().Where(a => GameRelease.IsSelectable(a.PlayerSelectableFrom)).OrderBy(a => a.Id, StringComparer.Ordinal))
            {
                if (profiles.All(p => p.AncestryId != ancestry.Id))
                {
                    report.Error($"{ancestry.Id} is pickable but has no appearance profile (Data/Appearances)");
                }
            }

            foreach (var profile in profiles)
            {
                foreach (var body in profile.BodyTypes)
                {
                    if (indexer.GetRace(body.UmaRace) == null)
                    {
                        report.Error($"{profile.Id} {body.Id}: UMA race \"{body.UmaRace}\" is not in UMA's library");
                    }
                }

                if (profile.NotYetShown.Count > 0)
                {
                    report.Line($"{profile.Id}: not shown yet (needs art): {string.Join("; ", profile.NotYetShown)}");
                }
            }
        }

        private static void CheckRecipes(Report report, List<LookData> looks, UMAAssetIndexer indexer)
        {
            var found = 0;
            foreach (var look in looks.Where(l => l.Recipes != null))
            {
                foreach (var pair in look.Recipes)
                {
                    foreach (var name in pair.Value)
                    {
                        if (indexer.GetRecipe(name, false) != null)
                        {
                            found++;
                        }
                        else if (look.Generated)
                        {
                            report.Warning($"{look.Id} ({pair.Key}): \"{name}\" isn't made yet; it is left out of the generator until it is");
                        }
                        else
                        {
                            report.Error($"{look.Id} ({pair.Key}): UMA recipe \"{name}\" is not in UMA's library");
                        }
                    }
                }
            }

            report.Line($"wardrobe recipes found: {found}");
        }

        private static void CheckDna(Report report, List<LookData> looks, List<AppearanceProfileData> profiles, UMAAssetIndexer indexer)
        {
            var names = new HashSet<string>(looks.Where(l => l.Kind == LookData.Slider).SelectMany(l => l.Dna).Select(d => d.Name)
                .Concat(looks.Where(l => l.DnaOffsets != null).SelectMany(l => l.DnaOffsets.Keys)), StringComparer.Ordinal);
            foreach (var raceName in profiles.SelectMany(p => p.BodyTypes).Select(b => b.UmaRace).Distinct())
            {
                var race = indexer.GetRace(raceName);
                if (race == null)
                {
                    continue;
                }

                var has = new HashSet<string>(race.GetDNANames() ?? new List<string>(), StringComparer.Ordinal);
                var missing = names.Where(n => !has.Contains(n)).OrderBy(n => n, StringComparer.Ordinal).ToList();
                if (missing.Count > 0)
                {
                    report.Error($"race \"{raceName}\" has no DNA named {string.Join(", ", missing)}");
                }
            }
        }

        /// <summary>
        /// Every piece an ancestry offers is made for its body type's race (or a race it is cross-compatible with):
        /// UMA silently leaves off a piece made for another race. Clothes and underclothes that don't fit are errors
        /// (teen rating); hair and the like are warnings to fix in the data.
        /// </summary>
        private static void CheckCompatibility(Report report, ContentRegistry registry, List<AppearanceProfileData> profiles, UMAAssetIndexer indexer)
        {
            var dressing = registry.OfType<LookData>().Where(l => l.Kind == LookData.Outfit || l.Kind == LookData.Underclothes).Select(l => l.Id).ToList();
            foreach (var profile in profiles)
            {
                var offered = profile.Hair.Concat(profile.Beards).Concat(profile.Brows).Concat(profile.Marks).Concat(profile.Ages).Concat(dressing).Distinct();
                foreach (var body in profile.BodyTypes)
                {
                    var race = indexer.GetRace(body.UmaRace);
                    if (race == null)
                    {
                        continue;
                    }

                    foreach (var id in offered)
                    {
                        if (!registry.TryGet<LookData>(id, out var look))
                        {
                            continue;
                        }

                        foreach (var name in look.RecipesFor(body.Id))
                        {
                            var recipe = indexer.GetRecipe(name, false);
                            if (recipe == null || recipe.compatibleRaces == null || recipe.compatibleRaces.Count == 0
                                || recipe.compatibleRaces.Contains(race.raceName) || race.IsCrossCompatibleWith(recipe.compatibleRaces))
                            {
                                continue;
                            }

                            var line = $"{profile.Id} {body.Id} ({race.raceName}): {id} uses \"{name}\", made for {string.Join(", ", recipe.compatibleRaces)}";
                            if (look.Kind == LookData.Outfit || look.Kind == LookData.Underclothes)
                            {
                                report.Error(line);
                            }
                            else
                            {
                                report.Warning(line + " (it won't show)");
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// UMA materials whose shader can't draw under the current pipeline. Only the ones an overlay uses can reach
        /// a body, so those are warnings; unused ones (UMA ships a few for other pipelines) are listed and ignored.
        /// Pink materials on our own bodies are caught by the test builds below, as errors.
        /// </summary>
        private static void CheckShaders(Report report, UMAAssetIndexer indexer)
        {
            var used = new HashSet<UMAMaterial>(indexer.GetAllAssets<OverlayDataAsset>().Where(o => o != null && o.material != null).Select(o => o.material));
            var badUsed = new List<string>();
            var badUnused = new List<string>();
            foreach (var material in indexer.GetAllAssets<UMAMaterial>())
            {
                var shader = material != null && material.material != null ? material.material.shader : null;
                if (shader != null && (!shader.isSupported || shader.name == "Standard" || shader.name.StartsWith("Legacy", StringComparison.Ordinal)))
                {
                    (used.Contains(material) ? badUsed : badUnused).Add($"{material.name} ({shader.name})");
                }
            }

            if (badUsed.Count > 0)
            {
                report.Warning($"{badUsed.Count} UMA materials used by overlays have shaders this pipeline can't draw (re-import UMA's URP support from the UMA welcome window): {string.Join(", ", badUsed.Take(20))}");
            }

            if (badUnused.Count > 0)
            {
                report.Line($"ignored: {badUnused.Count} UMA materials no overlay uses have shaders this pipeline can't draw: {string.Join(", ", badUnused.Take(20))}");
            }

            if (badUsed.Count == 0 && badUnused.Count == 0)
            {
                report.Line("UMA materials: every shader is supported under the current pipeline");
            }
        }

        private static void BuildBodies(Report report, ContentRegistry registry, List<AppearanceProfileData> profiles, CrpgUmaSettings settings)
        {
            if (!UmaBodyProvider.SceneReady())
            {
                // A batch run may start with no scene; UMA puts its generator in a loaded one.
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            }

            if (!UmaBodyProvider.IgnoreTagDefined())
            {
                report.Error($"the tag \"{UMASettings.GetIgnoreTag()}\" is missing from Project Settings > Tags and Layers: UMA checks it on every body it builds, so generated bodies stay off until it is added");
                return;
            }

            GeneratedBodies.RegistryOverride = registry;
            UmaBodyProvider.Register();
            GeneratedBodies.Reset();
            var book = GeneratedBodies.Book;
            foreach (var profile in profiles)
            {
                foreach (var body in profile.BodyTypes)
                {
                    var look = LookGenerator.Complete(book, LookGenerator.Default(book, profile.AncestryId, 1, body.Id));
                    var recipe = LookRecipe.For(book, look);
                    var root = new GameObject("UMA Library Check");
                    try
                    {
                        var figure = GeneratedBodies.Spawn(recipe, root.transform, false);
                        if (figure == null)
                        {
                            report.Error($"{profile.Id} {body.Id}: the body didn't build (see the errors above)");
                            continue;
                        }

                        var renderers = figure.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                        var badShaders = renderers.SelectMany(r => r.sharedMaterials).Where(m => m == null || m.shader == null || !m.shader.isSupported).ToList();
                        var animator = figure.GetComponentInChildren<Animator>();
                        report.Line($"{profile.Id} {body.Id}: built ({recipe.Race}, {recipe.Height:0.00} m, {renderers.Length} renderers, " +
                            $"humanoid={(animator != null && animator.isHuman)}, controller={(animator != null && animator.runtimeAnimatorController != null ? animator.runtimeAnimatorController.name : "none")})");
                        if (renderers.Length == 0)
                        {
                            report.Error($"{profile.Id} {body.Id}: no renderers");
                        }

                        if (badShaders.Count > 0)
                        {
                            report.Error($"{profile.Id} {body.Id}: {badShaders.Count} materials would draw pink (missing or unsupported shader)");
                        }

                        if (animator == null || !animator.isHuman)
                        {
                            report.Error($"{profile.Id} {body.Id}: no humanoid Animator, so the shared clips can't play");
                        }
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(root);
                    }
                }
            }

            GeneratedBodies.RegistryOverride = null;
        }

        public sealed class Report
        {
            private readonly StringBuilder _text = new StringBuilder();

            public int Errors { get; private set; }

            public int Warnings { get; private set; }

            public string Text => _text + $"\n{Errors} errors, {Warnings} warnings\n";

            public void Line(string line) => _text.AppendLine(line);

            public void Error(string line)
            {
                Errors++;
                _text.AppendLine("ERROR " + line);
            }

            public void Warning(string line)
            {
                Warnings++;
                _text.AppendLine("WARNING " + line);
            }

            public void Write(string path)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, Text);
            }
        }
    }
}
