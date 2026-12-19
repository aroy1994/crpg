using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;

namespace Crpg.Editor
{
    /// <summary>
    /// Sets up the owner's Mixamo clips (Assets/ThirdParty/Animations/Mixamo/, not in git) as Humanoid animations,
    /// so they retarget onto any Humanoid character (the Meshy models, the Polytope stand-ins).
    /// Runs only the first time a file is imported (no .meta yet), so later hand edits in the Inspector are kept.
    /// Source copies and the name list: Tools/Mixamo/README.md.
    /// </summary>
    public sealed class MixamoAnimationImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/ThirdParty/Animations/Mixamo/";

        // Mixamo names its take "mixamo.com". Files downloaded "with skin" also carry an empty "Take 001".
        private const string MixamoTake = "mixamo.com";

        // Clips that hold a pose and should repeat. Everything else plays once. FF-A's life clips (in Life/) add theirs
        // from LifeClipLibrary.Copies, where each is listed once with its source file.
        private static readonly HashSet<string> Looping = new HashSet<string>(new[]
        {
            "Idle_Injured", "Kneel_Idle", "Pray_Kneeling",
        }.Concat(LifeClipLibrary.LoopingNames));

        private static readonly HashSet<string> FirstImport = new HashSet<string>();

        private bool IsOurs => assetPath.StartsWith(Folder) && assetPath.EndsWith(".fbx");

        private void OnPreprocessModel()
        {
            if (!IsOurs) return;
            var importer = (ModelImporter)assetImporter;
            if (!importer.importSettingsMissing) return;
            FirstImport.Add(assetPath);

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
        }

        private void OnPreprocessAnimation()
        {
            if (!IsOurs || !FirstImport.Remove(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            ModelImporterClipAnimation[] takes = importer.defaultClipAnimations;
            if (takes == null || takes.Length == 0) return;

            ModelImporterClipAnimation clip = takes[0];
            foreach (ModelImporterClipAnimation take in takes)
            {
                if (take.takeName == MixamoTake) clip = take;
            }

            string cleanName = Path.GetFileNameWithoutExtension(assetPath);
            clip.name = cleanName;
            clip.loopTime = Looping.Contains(cleanName);

            // The game moves characters itself (grid and NavMesh), so the clip must never move or turn the
            // character's root: all root motion is baked into the pose, measured from the clip's own start.
            clip.lockRootRotation = true;
            clip.keepOriginalOrientation = true;
            clip.lockRootHeightY = true;
            clip.keepOriginalPositionY = true;
            clip.lockRootPositionXZ = true;
            clip.keepOriginalPositionXZ = true;

            importer.clipAnimations = new[] { clip };
        }
    }
}
