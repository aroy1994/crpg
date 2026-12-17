using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// Batch 12: one entry point that rebuilds everything the batch's scene work depends on, in order, so a single
    /// Unity run brings the scenes up to date: the Blender 2 surface materials (DD-1's Elder walls), the area looks
    /// (DD-1's tavern), then every story scene. Safe to run again. Report: Logs/batch12-rebuild.txt.
    /// Batch mode: -executeMethod Crpg.Editor.Batch12Rebuild.RunFromCommandLine
    /// </summary>
    public static class Batch12Rebuild
    {
        public const string ReportPath = "Logs/batch12-rebuild.txt";

        [MenuItem("CRPG/Batch 12/Rebuild Materials, Looks and Scenes")]
        public static void Run()
        {
            var report = new List<string> { $"Batch 12 rebuild {DateTime.Now:yyyy-MM-dd HH:mm}" };
            var notes = new List<string>();
            report.Add("== Surface materials ==");
            report.AddRange(Blender2Ground.BuildMaterials(notes));
            report.AddRange(notes);
            AssetDatabase.SaveAssets();
            report.Add("== Area looks ==");
            AreaLookBuilder.Build();
            report.Add("built (see Logs/area-look-build.txt)");
            report.Add("== Scenes ==");
            GreyboxBuilder.BuildAll();
            report.Add("all story scenes rebuilt");
            Directory.CreateDirectory("Logs");
            File.WriteAllLines(ReportPath, report);
            Debug.Log(string.Join("\n", report));
        }

        public static void RunFromCommandLine()
        {
            try
            {
                Run();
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
