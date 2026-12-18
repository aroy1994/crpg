using System.IO;
using System.Linq;
using UnityEditor;

namespace Crpg.Editor
{
    /// <summary>FF-10: reimports the Yarn project and writes its compile errors (and node count) to Logs/yarn-check.txt.</summary>
    public static class YarnCheck
    {
        private const string ProjectPath = "Assets/_Project/Dialogue/Crpg.yarnproject";

        public static void RunFromCommandLine()
        {
            AssetDatabase.ImportAsset(ProjectPath, ImportAssetOptions.ForceUpdate);
            var data = AssetDatabase.LoadAssetAtPath<Yarn.Unity.ProjectImportData>(ProjectPath);
            var project = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(ProjectPath);
            var lines = data == null ? new[] { "no import data" }
                : data.diagnostics.SelectMany(d => d.errorMessages.Select(e => (d.yarnFile != null ? d.yarnFile.name : "?") + ": " + e)).ToArray();
            File.WriteAllLines(Path.Combine("Logs", "yarn-check.txt"),
                new[] { "nodes: " + (project != null ? project.NodeNames.Length : -1) }.Concat(lines));
        }
    }
}
