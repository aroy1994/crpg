using System;
using UnityEditor;

namespace Crpg.Editor
{
    /// <summary>
    /// First-import settings for the Meshy characters that Tools/Blender/build_meshy_character.py exports to
    /// Assets/_Project/Art/Generated/Characters/&lt;slug&gt;/ (docs/art/meshy-pipeline.md): Humanoid with an avatar made
    /// from the model, no animation (clips come from Mixamo and Kevin Iglesias), no imported materials (the builder
    /// makes our own), and the textures sized and typed. Runs only when a file has no .meta yet, so later Inspector
    /// edits are kept. The avatar check and any bone-mapping fix happen in <see cref="MeshyCharacterBuilder"/>.
    /// </summary>
    public sealed class MeshyCharacterImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/_Project/Art/Generated/Characters/";

        private bool InFolder => assetPath.StartsWith(Folder, StringComparison.Ordinal);

        private void OnPreprocessModel()
        {
            if (!InFolder || !assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            if (!importer.importSettingsMissing)
            {
                return;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importBlendShapes = false;
            // Blender writes Z-up; bake the conversion into the mesh and bones so the root has no -90 degree rotation.
            importer.bakeAxisConversion = true;
            importer.optimizeGameObjects = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
        }

        private void OnPreprocessTexture()
        {
            if (!InFolder || !assetPath.Contains("/Textures/"))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            if (!importer.importSettingsMissing)
            {
                return;
            }

            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (assetPath.Contains("_Normal"))
            {
                importer.textureType = TextureImporterType.NormalMap;
            }
            else if (assetPath.Contains("_MetallicRoughness"))
            {
                importer.sRGBTexture = false;
            }
        }
    }
}
