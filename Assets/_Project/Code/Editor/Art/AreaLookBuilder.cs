using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Game.Exploration;
using Crpg.Unity.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// CC-2: makes the area looks from <see cref="AreaLookNumbers"/>: a Volume profile per grade, an AreaLook asset
    /// per place, an AreaLookSet per scene, and the ambient occlusion settings on the game's renderer asset. Everything
    /// is rebuilt in place (same files, same GUIDs), so it is safe to run again after changing a number, and scenes
    /// that already point at the assets pick the change up without a rebuild. Writes Logs/area-look-build.txt.
    /// </summary>
    public static class AreaLookBuilder
    {
        public const string Folder = "Assets/_Project/Art/Look";
        /// <summary>
        /// QB-5: the grades moved to a new folder (new profiles, new GUIDs). The old Look/Profiles assets carried other
        /// work's uncommitted changes, so they were left as they are, unused; the look assets point here after a build.
        /// </summary>
        public const string ProfileFolder = Folder + "/Grades";

        /// <summary>The folder the grades were in before QB-5 (kept, no longer written).</summary>
        public const string OldProfileFolder = Folder + "/Profiles";
        public const string LookFolder = Folder + "/Looks";
        public const string SetFolder = Folder + "/Sets";
        public const string RendererPath = "Assets/Settings/PC_Renderer.asset";
        public const string ReportPath = "Logs/area-look-build.txt";
        public const string NumbersPath = "Logs/area-look-numbers.md";

        public static string ProfilePath(string grade) => $"{ProfileFolder}/Look_{grade}.asset";

        public static string LookPath(string lookId) => $"{LookFolder}/Look_{lookId}.asset";

        public static string SetPath(string scene) => $"{SetFolder}/LookSet_{scene}.asset";

        [MenuItem("CRPG/Art/Build Area Looks")]
        public static void Build()
        {
            var report = new StringBuilder();
            report.AppendLine($"Area looks built {DateTime.Now:yyyy-MM-dd HH:mm}");
            EnsureFolder(Folder);
            EnsureFolder(ProfileFolder);
            EnsureFolder(LookFolder);
            EnsureFolder(SetFolder);

            var profiles = new Dictionary<string, VolumeProfile>();
            foreach (var grade in AreaLookNumbers.Grades)
            {
                profiles[grade.Name] = BuildProfile(grade);
            }

            // QB-5: the air's grades (morning mist, overcast, rain), laid over every scene's looks.
            var layers = AreaLookNumbers.LayerGrades.Select(BuildLayerProfile).ToArray();
            report.AppendLine($"Profiles: {profiles.Count} area grades and {layers.Length} air layers in {ProfileFolder}");

            var looks = new Dictionary<string, AreaLook>();
            foreach (var spec in AreaLookNumbers.Looks)
            {
                looks[spec.Id] = BuildLook(spec, profiles, report);
            }

            report.AppendLine($"Looks: {looks.Count} in {LookFolder}");

            var sets = 0;
            foreach (var scene in AreaLookNumbers.Scenes)
            {
                sets += BuildSet(scene, looks, layers, report) ? 1 : 0;
            }

            report.AppendLine($"Sets: {sets} in {SetFolder}");
            try
            {
                ConfigureAmbientOcclusion(report);
            }
            catch (Exception e)
            {
                // The looks are still good without it; say so and carry on.
                Debug.LogException(e);
                report.AppendLine($"Ambient occlusion: SKIPPED, {e.GetType().Name}: {e.Message}");
            }

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Logs");
            File.WriteAllText(ReportPath, report.ToString());
            File.WriteAllText(NumbersPath, NumbersTable());
            Debug.Log($"CC-2: {report.ToString().TrimEnd()}\n(report: {ReportPath}; the numbers as a table: {NumbersPath})");
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>The set for a scene, building everything first when the assets aren't there yet (a fresh checkout).</summary>
        public static AreaLookSet SetFor(string scene)
        {
            if (AreaLookNumbers.Scenes.All(s => s.Scene != scene))
            {
                return null;
            }

            var set = AssetDatabase.LoadAssetAtPath<AreaLookSet>(SetPath(scene));
            if (set == null || set.Entries.Length == 0 || set.Entries.Any(e => e?.Look == null))
            {
                Build();
                set = AssetDatabase.LoadAssetAtPath<AreaLookSet>(SetPath(scene));
            }

            return set;
        }

        // ---- Profiles ----

        /// <summary>
        /// Tone mapping is Neutral, not ACES: the textures are painted as finished colours, and ACES would darken the
        /// midtones and pull saturated colours toward grey, the very thing the look test's Result complained of
        /// ("muddier and darker"). Neutral only rolls off the brightest highlights (flames, ward-light), so bloom has
        /// headroom and painted colours come through as painted. Exposure is not in the profile: it is a number of the
        /// look (per time of day), set at run time on a volume of its own.
        /// </summary>
        private static VolumeProfile BuildProfile(AreaLookNumbers.Grade grade)
        {
            var path = ProfilePath(grade.Name);
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            foreach (var component in profile.components.ToList())
            {
                Object.DestroyImmediate(component, true);
            }

            profile.components.Clear();

            // Every profile overrides the same settings, so two of them always blend value to value.
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            var colour = profile.Add<ColorAdjustments>(false);
            colour.contrast.Override(grade.Contrast);
            colour.saturation.Override(grade.Saturation);
            colour.colorFilter.Override(grade.Filter);
            var balance = profile.Add<WhiteBalance>(false);
            balance.temperature.Override(grade.Temperature);
            balance.tint.Override(grade.Tint);
            var lift = profile.Add<LiftGammaGain>(false);
            lift.lift.Override(grade.Lift);
            var bloom = profile.Add<Bloom>(false);
            bloom.threshold.Override(grade.BloomThreshold);
            bloom.intensity.Override(grade.BloomIntensity);
            bloom.scatter.Override(grade.BloomScatter);
            bloom.tint.Override(grade.BloomTint);
            var vignette = profile.Add<Vignette>(false);
            vignette.intensity.Override(grade.Vignette);
            vignette.smoothness.Override(AreaLookNumbers.VignetteSmoothness);
            // Set to nothing on purpose, so no default profile can bring them in (Art Direction: no grain, no aberration).
            profile.Add<FilmGrain>(false).intensity.Override(0f);
            profile.Add<ChromaticAberration>(false).intensity.Override(0f);

            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            EditorUtility.SetDirty(profile);
            return profile;
        }

        /// <summary>
        /// QB-5: an air layer's grade. It overrides only contrast, saturation, temperature and lift, so where it lies
        /// over an area grade the area keeps its own colour filter, bloom, vignette and tone mapping.
        /// </summary>
        private static VolumeProfile BuildLayerProfile(AreaLookNumbers.Grade grade)
        {
            var path = ProfilePath(grade.Name);
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            foreach (var component in profile.components.ToList())
            {
                Object.DestroyImmediate(component, true);
            }

            profile.components.Clear();
            var colour = profile.Add<ColorAdjustments>(false);
            colour.contrast.Override(grade.Contrast);
            colour.saturation.Override(grade.Saturation);
            var balance = profile.Add<WhiteBalance>(false);
            balance.temperature.Override(grade.Temperature);
            balance.tint.Override(grade.Tint);
            profile.Add<LiftGammaGain>(false).lift.Override(grade.Lift);
            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            EditorUtility.SetDirty(profile);
            return profile;
        }

        // ---- Looks and sets ----

        private static AreaLook BuildLook(AreaLookNumbers.Look spec, Dictionary<string, VolumeProfile> profiles, StringBuilder report)
        {
            var path = LookPath(spec.Id);
            var look = AssetDatabase.LoadAssetAtPath<AreaLook>(path);
            if (look == null)
            {
                look = ScriptableObject.CreateInstance<AreaLook>();
                AssetDatabase.CreateAsset(look, path);
            }

            look.LookId = spec.Id;
            look.FollowsClock = spec.FollowsClock;
            look.FixedTime = spec.FixedTime;
            look.SetLight(LookTime.Day, Light(spec.Day, profiles, spec.Id, report));
            look.SetLight(LookTime.Dusk, Light(spec.Dusk, profiles, spec.Id, report));
            look.SetLight(LookTime.Night, Light(spec.Night, profiles, spec.Id, report));
            EditorUtility.SetDirty(look);
            return look;
        }

        private static AreaLookLight Light(AreaLookNumbers.LightRow row, Dictionary<string, VolumeProfile> profiles, string lookId, StringBuilder report)
        {
            if (!profiles.TryGetValue(row.Grade, out var profile))
            {
                report.AppendLine($"  WARNING: look '{lookId}' names the grade '{row.Grade}', which is not in the table: it has no grade.");
            }

            return new AreaLookLight
            {
                KeyColor = row.Key, KeyIntensity = row.Intensity, KeyPitch = row.Pitch, KeyYaw = row.Yaw, ShadowStrength = row.Shadow,
                Sky = row.Sky, Equator = row.Equator, Ground = row.Ground, Reflections = row.Reflections,
                FogColor = row.Fog, FogStart = row.FogStart, FogEnd = row.FogEnd,
                Exposure = row.Exposure, WarmLights = row.Warm, CoolLights = row.Cool, FigureRim = row.Rim, Profile = profile,
            };
        }

        private static bool BuildSet(AreaLookNumbers.SceneLooks scene, Dictionary<string, AreaLook> looks, VolumeProfile[] layers, StringBuilder report)
        {
            var entries = new List<AreaLookSet.Entry>();
            foreach (var (lookId, areas) in scene.Looks)
            {
                if (!looks.TryGetValue(lookId, out var look))
                {
                    report.AppendLine($"  WARNING: scene '{scene.Scene}' names the look '{lookId}', which is not in the table: left out.");
                    continue;
                }

                entries.Add(new AreaLookSet.Entry { Look = look, AreaIds = areas });
            }

            if (entries.Count == 0)
            {
                return false;
            }

            var path = SetPath(scene.Scene);
            var set = AssetDatabase.LoadAssetAtPath<AreaLookSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<AreaLookSet>();
                AssetDatabase.CreateAsset(set, path);
            }

            set.Entries = entries.ToArray();
            set.BlendSeconds = AreaLookNumbers.BlendSeconds;
            set.LayerProfiles = layers;
            EditorUtility.SetDirty(set);
            return true;
        }

        // ---- Ambient occlusion on the game's renderer ----

        /// <summary>
        /// The game's renderer (Assets/Settings/PC_Renderer.asset, used by Low, Medium and High alike) already has the
        /// Screen Space Ambient Occlusion feature, tuned faint for the painted shader. Physically based materials need
        /// it stronger for contact shadows under eaves, carts and feet. A copy of the asset is kept first
        /// (ArtLegacy.BackUp, when Helper A's class is in the project). Per quality level it is then scaled at run
        /// time (<see cref="AreaLookQuality"/>): full on High, half resolution on Medium, off on Low.
        /// </summary>
        private static void ConfigureAmbientOcclusion(StringBuilder report)
        {
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererPath);
            if (renderer == null)
            {
                report.AppendLine($"Ambient occlusion: SKIPPED, no renderer asset at {RendererPath}.");
                return;
            }

            var feature = renderer.rendererFeatures.FirstOrDefault(f => f != null && f.GetType().Name == AreaLookQuality.AmbientOcclusionFeature);
            if (feature == null)
            {
                report.AppendLine($"Ambient occlusion: SKIPPED, {RendererPath} has no Screen Space Ambient Occlusion feature (add it in the asset's inspector, then run this again).");
                return;
            }

            var data = new SerializedObject(feature);
            var wanted = new (string name, float value)[]
            {
                ("Intensity", AreaLookNumbers.OcclusionIntensity),
                ("Radius", AreaLookNumbers.OcclusionRadius),
                ("DirectLightingStrength", AreaLookNumbers.OcclusionDirectLighting),
                ("Falloff", AreaLookNumbers.OcclusionFalloff),
            };
            var changes = new List<string>();
            foreach (var (name, value) in wanted)
            {
                var property = data.FindProperty("m_Settings." + name);
                if (property == null || property.propertyType != SerializedPropertyType.Float)
                {
                    report.AppendLine($"  WARNING: the ambient occlusion feature has no number '{name}' in this URP version: set it by hand.");
                }
                else if (!Mathf.Approximately(property.floatValue, value))
                {
                    changes.Add($"{name} {property.floatValue:0.###} -> {value:0.###}");
                }
            }

            if (changes.Count == 0 && feature.isActive)
            {
                report.AppendLine("Ambient occlusion: already as wanted, nothing changed.");
                return;
            }

            report.AppendLine("Ambient occlusion: " + BackUp(renderer));
            foreach (var (name, value) in wanted)
            {
                var property = data.FindProperty("m_Settings." + name);
                if (property != null && property.propertyType == SerializedPropertyType.Float)
                {
                    property.floatValue = value;
                }
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            feature.SetActive(true);
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(renderer);
            report.AppendLine($"Ambient occlusion on {RendererPath}: {string.Join(", ", changes)}.");
        }

        /// <summary>
        /// Helper A's rollback copy (ArtLegacy.BackUp(asset)), found by name so this compiles without it. When that
        /// class isn't in the project, a plain copy is put in Art/Legacy/Settings instead (once: the first copy is the
        /// old look, and a second run must not overwrite it with the new one).
        /// </summary>
        private static string BackUp(Object asset)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type;
                try
                {
                    type = assembly.GetTypes().FirstOrDefault(t => t.Name == "ArtLegacy");
                }
                catch (System.Reflection.ReflectionTypeLoadException)
                {
                    continue;
                }

                var method = type?.GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                    .FirstOrDefault(m => m.Name == "BackUp" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.IsAssignableFrom(asset.GetType()));
                if (method != null)
                {
                    method.Invoke(null, new object[] { asset });
                    return "backed up with ArtLegacy.BackUp.";
                }
            }

            const string legacy = "Assets/_Project/Art/Legacy";
            EnsureFolder(legacy);
            EnsureFolder(legacy + "/Settings");
            var source = AssetDatabase.GetAssetPath(asset);
            var copy = $"{legacy}/Settings/{Path.GetFileName(source)}";
            if (File.Exists(copy))
            {
                return $"ArtLegacy.BackUp not found; the earlier copy at {copy} is kept.";
            }

            return AssetDatabase.CopyAsset(source, copy)
                ? $"ArtLegacy.BackUp not found; copied to {copy} (to roll back, copy its content over {source})."
                : $"WARNING: ArtLegacy.BackUp not found and the copy to {copy} failed: no backup was made.";
        }

        // ---- Helpers ----

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Every number as two Markdown tables, for tuning after looking at screenshots.</summary>
        public static string NumbersTable()
        {
            string Rgb(Color c) => FormattableString.Invariant($"{c.r:0.##}, {c.g:0.##}, {c.b:0.##}");
            string N(float value) => value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            var text = new StringBuilder();
            text.AppendLine("# Area look numbers (from AreaLookNumbers.cs)");
            text.AppendLine();
            text.AppendLine("| Look | Time | Key colour | Key int. | Pitch | Yaw | Shadow | Sky | Equator | Ground | Refl. | Fog colour | Fog start | Fog end | Exposure | Warm x | Cool x | Rim | Grade |");
            text.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var look in AreaLookNumbers.Looks)
            {
                var times = look.FollowsClock || look.Id == "road"
                    ? new[] { ("day", look.Day), ("dusk", look.Dusk), ("night", look.Night) }
                    : new[] { ("always", look.Day) };
                foreach (var (time, row) in times)
                {
                    text.AppendLine($"| {look.Id} | {time} | {Rgb(row.Key)} | {N(row.Intensity)} | {N(row.Pitch)} | {N(row.Yaw)} | {N(row.Shadow)} | {Rgb(row.Sky)} | {Rgb(row.Equator)} | {Rgb(row.Ground)} | {N(row.Reflections)} | {Rgb(row.Fog)} | {N(row.FogStart)} | {N(row.FogEnd)} | {N(row.Exposure)} | {N(row.Warm)} | {N(row.Cool)} | {N(row.Rim)} | {row.Grade} |");
                }
            }

            text.AppendLine();
            text.AppendLine("| Grade | Filter | Temp. | Tint | Contrast | Saturation | Lift (r, g, b, offset) | Bloom threshold | Bloom int. | Bloom scatter | Bloom tint | Vignette |");
            text.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var g in AreaLookNumbers.Grades.Concat(AreaLookNumbers.LayerGrades))
            {
                text.AppendLine($"| {g.Name} | {Rgb(g.Filter)} | {N(g.Temperature)} | {N(g.Tint)} | {N(g.Contrast)} | {N(g.Saturation)} | {N(g.Lift.x)}, {N(g.Lift.y)}, {N(g.Lift.z)}, {N(g.Lift.w)} | {N(g.BloomThreshold)} | {N(g.BloomIntensity)} | {N(g.BloomScatter)} | {Rgb(g.BloomTint)} | {N(g.Vignette)} |");
            }

            text.AppendLine();
            text.AppendLine($"Tone mapping Neutral everywhere; vignette smoothness {N(AreaLookNumbers.VignetteSmoothness)}; area fade {N(AreaLookNumbers.BlendSeconds)} s; " +
                $"ambient occlusion intensity {N(AreaLookNumbers.OcclusionIntensity)}, radius {N(AreaLookNumbers.OcclusionRadius)}, direct lighting {N(AreaLookNumbers.OcclusionDirectLighting)}, falloff {N(AreaLookNumbers.OcclusionFalloff)}.");
            return text.ToString();
        }
    }
}
