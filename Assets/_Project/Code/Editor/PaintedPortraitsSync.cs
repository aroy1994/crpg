using System.IO;
using System.Linq;
using Crpg.Unity.Characters;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// X-2: keeps Resources/PaintedPortraits.asset listing every image in Art/Portraits/Painted, whenever that folder
    /// changes. The owner only drops files in (see docs/art/portraits.md).
    /// </summary>
    public sealed class PaintedPortraitsSync : AssetPostprocessor
    {
        public const string Folder = "Assets/_Project/Art/Portraits/Painted";
        public const string ListPath = "Assets/_Project/Art/Portraits/Resources/" + PaintedPortraits.ResourcePath + ".asset";

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(p => p.StartsWith(Folder + "/")))
            {
                // Run after this import pass so the new textures can be loaded.
                EditorApplication.delayCall += Sync;
            }
        }

        [MenuItem("CRPG/Art/Refresh Painted Portraits")]
        public static void Sync()
        {
            var list = AssetDatabase.LoadAssetAtPath<PaintedPortraits>(ListPath);
            if (list == null)
            {
                list = ScriptableObject.CreateInstance<PaintedPortraits>();
                AssetDatabase.CreateAsset(list, ListPath);
            }

            var textures = !AssetDatabase.IsValidFolder(Folder)
                ? new Texture2D[0]
                : AssetDatabase.FindAssets("t:Texture2D", new[] { Folder })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => Path.GetFileNameWithoutExtension(p).StartsWith("portrait."))
                    .OrderBy(p => p)
                    .Select(AssetDatabase.LoadAssetAtPath<Texture2D>)
                    .ToArray();
            list.Set(textures);
            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();
        }
    }
}
