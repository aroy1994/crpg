using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Crpg.Editor.WorldObjects
{
    /// <summary>
    /// DD-4: lists the landmarks of each story scene (named objects, people, doors, areas) with where they stand, so
    /// world objects can be placed beside the things they belong to. Writes Logs/anchors-&lt;scene&gt;.txt.
    /// </summary>
    public static class SceneAnchorDump
    {
        public static readonly string[] StoryScenes =
        {
            "Opening_Deepdelve", "Silverdell", "Chapel_StWendel", "Road_BurntMill", "Mine_UpperWorkings", "Mine_DeepWorks", "Mine_Breach",
        };

        public static void DumpFromCommandLine()
        {
            foreach (var scene in StoryScenes)
            {
                var path = AssetDatabase.FindAssets("t:Scene " + scene).Select(AssetDatabase.GUIDToAssetPath).First(p => Path.GetFileNameWithoutExtension(p) == scene);
                var opened = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var text = new StringBuilder();
                foreach (var root in opened.GetRootGameObjects())
                {
                    Walk(root.transform, 0, text);
                }

                File.WriteAllText(Path.Combine("Logs", "anchors-" + scene + ".txt"), text.ToString());
            }
        }

        private static void Walk(Transform t, int depth, StringBuilder text)
        {
            var p = t.position;
            var tags = string.Empty;
            var interactable = t.GetComponent<Crpg.Unity.World.Interactable>();
            if (interactable != null)
            {
                tags += " [" + interactable.Kind + "]";
            }

            if (t.GetComponent<Crpg.Unity.Exploration.ExplorationTarget>() != null)
            {
                tags += " [target]";
            }

            var zone = t.GetComponent<Crpg.Unity.Exploration.AreaZone>();
            if (zone != null)
            {
                tags += $" [area {zone.AreaId} size {zone.Size.x:0},{zone.Size.z:0}]";
            }

            text.AppendLine($"{new string(' ', depth * 2)}{t.name} @ {p.x:0.0},{p.y:0.0},{p.z:0.0} yaw {t.eulerAngles.y:0}{tags}");
            // Deep enough for houses and their rooms; not every mesh part.
            if (depth >= 3 || t.name.StartsWith("BM ") || t.name.StartsWith("Mine Kit: "))
            {
                return;
            }

            foreach (Transform child in t)
            {
                Walk(child, depth + 1, text);
            }
        }
    }
}
