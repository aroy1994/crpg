using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// AA-1: the Unity stage for every character in the cast table (<see cref="MeshyCast"/>), in two commands.
    ///  1. Import: copies what the Blender stage left in Tools/Meshy/_built/&lt;slug&gt;/ (git-ignored) into the
    ///     character's folder under Assets, skipping files that haven't changed.
    ///  2. Build: Humanoid avatar check, the painted material, the shared controller (the women's override, or an
    ///     idle-only one), a prefab with sockets, a material per clothes tint, and a report in
    ///     docs/art/meshy-characters.md.
    /// A character with no files is skipped and listed, so a half-finished Blender run can be imported as it grows.
    /// Batch: Unity -batchmode -executeMethod Crpg.Editor.MeshyCharacterPipeline.ImportBuiltFromCommandLine [-allTextures] [-overwriteRook]
    ///        Unity -batchmode -executeMethod Crpg.Editor.MeshyCharacterPipeline.BuildAllFromCommandLine
    /// Log lines start with "MESHY".
    /// </summary>
    public static class MeshyCharacterPipeline
    {
        public const string BuiltRoot = "Tools/Meshy/_built";
        public const string ReportPath = "docs/art/meshy-characters.md";
        public const string ReportStart = "<!-- BUILD-REPORT:START (written by CRPG > Art > Meshy > Build All Characters; don't edit by hand) -->";
        public const string ReportEnd = "<!-- BUILD-REPORT:END -->";

        /// <summary>The painted shader reads only the base color: the other maps are copied only when asked (-allTextures).</summary>
        private static readonly string[] UsedMaps = { "BaseColor" };

        private static readonly string[] AllMaps = { "BaseColor", "Normal", "Metallic", "Roughness", "MetallicRoughness", "Emission" };

        private const string KevinIdle = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Idles/HumanM@Idle01.fbx";

        /// <summary>One character's line in the report.</summary>
        public sealed class Row
        {
            public MeshyCast.Character Character;
            public bool Built;
            public float Height;
            public int Triangles;
            public int Lods;
            public bool AvatarValid;
            public string Controller = "-";
            public List<string> Problems = new List<string>();
        }

        // ---- Import ----

        [MenuItem("CRPG/Art/Meshy/Import Built Characters")]
        public static void ImportBuiltMenu() => ImportBuilt(false, false);

        public static void ImportBuiltFromCommandLine() => Run(() => ImportBuilt(HasFlag("-overwriteRook"), HasFlag("-allTextures")));

        /// <summary>
        /// Copies each character's FBX and textures into its folder. The web-made Rook goes to Characters/matthias-rook-web
        /// and never over the API-built one in Characters/matthias-rook, unless <paramref name="overwriteApiRook"/> says
        /// to copy it there as well. Returns how many files were copied.
        /// </summary>
        public static int ImportBuilt(bool overwriteApiRook, bool allTextures)
        {
            MeshyCast.Reload();
            var copied = 0;
            var unchanged = 0;
            var missing = new List<string>();
            foreach (var character in MeshyCast.Data.characters)
            {
                var source = $"{BuiltRoot}/{character.slug}";
                var fbx = $"{source}/{character.slug}.fbx";
                if (!File.Exists(fbx))
                {
                    missing.Add(character.slug);
                    continue;
                }

                var targets = new List<(string folder, string asset)> { (character.folder, character.asset) };
                if (overwriteApiRook && character.slug == MeshyCast.RookSlug)
                {
                    targets.Add((MeshyCharacterImporter.Folder + MeshyCast.ApiRookAsset, MeshyCast.ApiRookAsset));
                }

                foreach (var (folder, asset) in targets)
                {
                    Directory.CreateDirectory(folder + "/Textures");
                    Count(CopyIfChanged(fbx, $"{folder}/{asset}.fbx"), ref copied, ref unchanged);
                    foreach (var map in allTextures ? AllMaps : UsedMaps)
                    {
                        var png = $"{source}/Textures/{character.slug}_{map}.png";
                        if (File.Exists(png))
                        {
                            Count(CopyIfChanged(png, $"{folder}/Textures/{asset}_{map}.png"), ref copied, ref unchanged);
                        }
                        else if (map == "BaseColor")
                        {
                            Debug.LogWarning($"MESHY import {character.slug}: no {png}; its material will be plain white.");
                        }
                    }
                }
            }

            AssetDatabase.Refresh();
            Debug.Log($"MESHY import: {copied} file(s) copied, {unchanged} unchanged, {MeshyCast.Data.characters.Length - missing.Count} of {MeshyCast.Data.characters.Length} characters present"
                      + (missing.Count > 0 ? $"; not built yet in {BuiltRoot}: {string.Join(", ", missing)}" : string.Empty));
            return copied;
        }

        private static void Count(bool wasCopied, ref int copied, ref int unchanged)
        {
            if (wasCopied)
            {
                copied++;
            }
            else
            {
                unchanged++;
            }
        }

        /// <summary>Leaves an unchanged file alone, so a second run doesn't make Unity import everything again.</summary>
        private static bool CopyIfChanged(string from, string to)
        {
            var source = new FileInfo(from);
            var target = new FileInfo(to);
            if (target.Exists && target.Length == source.Length && target.LastWriteTimeUtc >= source.LastWriteTimeUtc)
            {
                return false;
            }

            File.Copy(from, to, true);
            return true;
        }

        // ---- Build ----

        [MenuItem("CRPG/Art/Meshy/Build All Characters")]
        public static void BuildAllMenu() => BuildAll();

        public static void BuildAllFromCommandLine() => Run(() => BuildAll(!HasFlag("-noPortraits")));

        /// <summary>
        /// Builds every character that has a model here. With <paramref name="renderPortraits"/> the cast's portraits are
        /// rendered again afterwards (PortraitRenderer photographs the Meshy model of anyone who has one), so a portrait
        /// never shows the old stand-in; a painted portrait in Art/Portraits/Painted still wins in the game.
        /// </summary>
        public static List<Row> BuildAll(bool renderPortraits = true)
        {
            MeshyCast.Reload();
            AssetDatabase.Refresh();
            HumanoidControllerBuilder.EnsureBuilt();
            var rows = new List<Row>();
            foreach (var character in MeshyCast.Data.characters)
            {
                try
                {
                    rows.Add(BuildOne(character));
                }
                catch (Exception e)
                {
                    // One bad file mustn't stop the other thirty.
                    Debug.LogException(e);
                    var failed = new Row { Character = character };
                    failed.Problems.Add("build failed: " + e.Message);
                    rows.Add(failed);
                }
            }

            AssetDatabase.SaveAssets();
            WriteReport(rows);
            Debug.Log($"MESHY build: {rows.Count(r => r.Built)} of {rows.Count} prefabs built, {rows.Count(r => r.Built && r.Problems.Count > 0)} with problems; report in {ReportPath}");
            if (renderPortraits && rows.Any(r => r.Built && !string.IsNullOrEmpty(r.Character.portrait)))
            {
                PortraitRenderer.RenderAll();
            }

            return rows;
        }

        public static Row BuildOne(MeshyCast.Character character)
        {
            var row = new Row { Character = character };
            var asset = MeshyCast.AssetOf(character);
            var modelPath = MeshyCast.ModelPath(character);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(modelPath) == null)
            {
                row.Problems.Add("no model here (Blender stage, then Import Built Characters)");
                return row;
            }

            EnsureHumanoidImport(modelPath);
            var avatar = MeshyCharacterBuilder.CheckAvatar(modelPath);
            row.AvatarValid = avatar != null && avatar.isValid && avatar.isHuman;
            if (!row.AvatarValid)
            {
                row.Problems.Add("avatar is not a valid Humanoid");
            }

            var material = MeshyCharacterBuilder.BuildMaterial(asset);
            if (material.GetTexture("_Texture2") == null)
            {
                row.Problems.Add("no base color texture");
            }

            var controller = character.IdleOnly ? IdleController(character, row) : HumanoidControllerBuilder.SharedFor(character.female);
            if (controller == null)
            {
                row.Problems.Add("no shared controller (CRPG > Art > Build Humanoid Controller needs the free animation pack)");
            }
            else
            {
                row.Controller = Path.GetFileName(AssetDatabase.GetAssetPath(controller));
                if (character.female && !character.IdleOnly && !(controller is AnimatorOverrideController))
                {
                    row.Problems.Add("the women's override is missing: the men's idle and walk are used");
                }
            }

            var prefab = MeshyCharacterBuilder.BuildPrefab(asset, controller, avatar, material, character.height);
            foreach (var tint in MeshyCast.TintsOf(character.slug))
            {
                TintMaterial(character, tint);
            }

            row.Built = prefab != null;
            if (prefab == null)
            {
                row.Problems.Add("the prefab wasn't saved");
                return row;
            }

            Measure(prefab, out row.Height, out row.Triangles, out row.Lods);
            if (Mathf.Abs(row.Height - character.height) > character.height * 0.05f)
            {
                row.Problems.Add($"height {row.Height:0.00} m is more than 5 % from the table's {character.height:0.00} m");
            }

            if (row.Lods < 2)
            {
                row.Problems.Add("no LOD group");
            }

            foreach (var socket in new[] { MeshyCharacterBuilder.RightHandSocket, MeshyCharacterBuilder.LeftHandSocket, MeshyCharacterBuilder.BackSocket })
            {
                if (MeshyCast.Socket(prefab, socket) == null)
                {
                    row.Problems.Add($"no {socket} socket");
                }
            }

            Debug.Log($"MESHY {character.slug}: {row.Height:0.00} m, {row.Triangles} triangles, {row.Lods} LODs, avatar {(row.AvatarValid ? "valid" : "INVALID")}, {row.Controller}"
                      + (row.Problems.Count > 0 ? "; problems: " + string.Join("; ", row.Problems) : string.Empty));
            return row;
        }

        /// <summary>
        /// A model whose .meta was made before the importer covered its folder (or by hand) may not be Humanoid yet:
        /// set what the first-import settings would have, and import it again.
        /// </summary>
        private static void EnsureHumanoidImport(string modelPath)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            if (importer.animationType == ModelImporterAnimationType.Human)
            {
                return;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.bakeAxisConversion = true;
            importer.optimizeGameObjects = false;
            importer.SaveAndReimport();
        }

        /// <summary>
        /// The howe-guard's controller: it stands and breathes, nothing more (it's kept for a later arc and is in no
        /// scene). It still has the Speed parameter, so anything that drives a figure can be put on it harmlessly.
        /// </summary>
        public static string IdleControllerPath(MeshyCast.Character character) => $"{MeshyCast.FolderOf(character)}/{MeshyCast.AssetOf(character)}_Idle.controller";

        private static RuntimeAnimatorController IdleController(MeshyCast.Character character, Row row)
        {
            var path = IdleControllerPath(character);
            MeshyCharacterBuilder.EnsureFolder(MeshyCast.FolderOf(character));
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            }

            var machine = controller.layers[0].stateMachine;
            foreach (var state in machine.states.ToList())
            {
                machine.RemoveState(state.state);
            }

            foreach (var parameter in controller.parameters.ToList())
            {
                controller.RemoveParameter(parameter);
            }

            controller.AddParameter(Crpg.Unity.Art.HumanoidAnimatorParameters.Speed, AnimatorControllerParameterType.Float);
            var idle = File.Exists(KevinIdle)
                ? AssetDatabase.LoadAllAssetsAtPath(KevinIdle).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"))
                : null;
            if (idle == null)
            {
                row.Problems.Add("no idle clip (the free animation pack isn't here): it stands in its rest pose");
            }

            var standing = machine.AddState("Idle");
            standing.motion = idle;
            machine.defaultState = standing;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        // ---- Clothes tints ----

        /// <summary>
        /// The character's material with the shader's clothes-only tint switched on (CrpgMaskTint, _CLOTH_TINT), saved
        /// beside it as &lt;asset&gt;_Tint_&lt;name&gt;.mat. Made on demand, so a scene build can ask for a tint the last
        /// character build didn't know. Null when the character's own material isn't built.
        /// </summary>
        public static Material TintMaterial(MeshyCast.Character character, string tintName)
        {
            var tint = MeshyCast.Data.tints.FirstOrDefault(t => t.name == tintName);
            var source = AssetDatabase.LoadAssetAtPath<Material>(MeshyCast.MaterialPath(character));
            if (tint == null || source == null)
            {
                if (tint == null)
                {
                    Debug.LogWarning($"MESHY {character.slug}: no tint named \"{tintName}\" in {MeshyCast.TablePath}.");
                }

                return null;
            }

            var path = MeshyCast.MaterialPath(character, tintName);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(source);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = source.shader;
            material.CopyPropertiesFromMaterial(source);
            var color = ColorUtility.TryParseHtmlString(tint.color, out var parsed) ? parsed : Color.grey;
            color.a = Mathf.Clamp01(tint.strength);
            material.SetColor("_ClothTint", color);
            material.SetFloat("_ClothTintGreyKeep", Mathf.Clamp01(tint.greyKeep));
            material.SetFloat("_ClothTintOn", 1f);
            material.EnableKeyword("_CLOTH_TINT");
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---- Measuring ----

        /// <summary>
        /// Height from the most detailed mesh's own bounds, carried through its renderer's transform (a skinned
        /// renderer's world bounds are padded, so they read tall); triangles of that mesh; and how many LOD levels.
        /// </summary>
        public static void Measure(GameObject prefab, out float height, out int triangles, out int lods)
        {
            height = 0f;
            triangles = 0;
            var group = prefab.GetComponentInChildren<LODGroup>(true);
            lods = group != null ? group.lodCount : 0;
            var renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh != null).ToList();
            if (renderers.Count == 0)
            {
                return;
            }

            var best = renderers.OrderByDescending(Triangles).First();
            triangles = Triangles(best);
            var bounds = best.sharedMesh.bounds;
            var low = float.MaxValue;
            var high = float.MinValue;
            for (var corner = 0; corner < 8; corner++)
            {
                var local = new Vector3((corner & 1) == 0 ? bounds.min.x : bounds.max.x, (corner & 2) == 0 ? bounds.min.y : bounds.max.y, (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                var y = prefab.transform.InverseTransformPoint(best.transform.TransformPoint(local)).y;
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }

            height = high - low;
        }

        private static int Triangles(SkinnedMeshRenderer renderer)
        {
            var mesh = renderer.sharedMesh;
            var indices = 0L;
            for (var sub = 0; sub < mesh.subMeshCount; sub++)
            {
                indices += mesh.GetIndexCount(sub);
            }

            return (int)(indices / 3);
        }

        // ---- Report ----

        /// <summary>Rewrites the build table in docs/art/meshy-characters.md, between its two marker lines; the rest of the doc is left as written.</summary>
        private static void WriteReport(List<Row> rows)
        {
            var table = new StringBuilder();
            table.AppendLine(ReportStart);
            table.AppendLine();
            table.AppendLine($"Built {DateTime.Now:yyyy-MM-dd HH:mm}: {rows.Count(r => r.Built)} of {rows.Count} characters have a prefab on this computer.");
            table.AppendLine();
            table.AppendLine("| Slug | Table height (m) | Measured (m) | Triangles (LOD0) | LODs | Avatar valid | Controller | Problems |");
            table.AppendLine("|---|---|---|---|---|---|---|---|");
            foreach (var row in rows)
            {
                var c = row.Character;
                var problems = row.Problems.Count == 0 ? "none" : string.Join("; ", row.Problems);
                table.AppendLine(row.Built
                    ? $"| {c.slug} | {c.height:0.00} | {row.Height:0.00} | {row.Triangles:N0} | {row.Lods} | {(row.AvatarValid ? "yes" : "**no**")} | {row.Controller} | {problems} |"
                    : $"| {c.slug} | {c.height:0.00} | - | - | - | - | - | {problems} |");
            }

            table.AppendLine();
            table.Append(ReportEnd);

            var path = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", ReportPath);
            var text = File.Exists(path) ? File.ReadAllText(path) : "# Meshy characters in the game\n\n" + ReportStart + "\n" + ReportEnd + "\n";
            var start = text.IndexOf("<!-- BUILD-REPORT:START", StringComparison.Ordinal);
            var end = text.IndexOf(ReportEnd, StringComparison.Ordinal);
            text = start >= 0 && end > start
                ? text.Substring(0, start) + table + text.Substring(end + ReportEnd.Length)
                : text.TrimEnd() + "\n\n" + table + "\n";
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
            File.WriteAllText(path, text.Replace("\r\n", "\n"));
        }

        // ---- Helpers ----

        private static bool HasFlag(string name) => Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;

        private static void Run(Action work)
        {
            try
            {
                work();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
