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
            // FF-1: the creatures', leaves', moths' and mist's materials.
            Art.NatureAssets.EnsureMaterials();
            report.Add("== Area looks ==");
            AreaLookBuilder.Build();
            report.Add("built (see Logs/area-look-build.txt)");
            // QB-10: the shared Humanoid controller is rebuilt in place (same GUID) so new blends and the stagger reach it.
            HumanoidControllerBuilder.Build();
            report.Add("humanoid controller rebuilt");
            report.Add("== Scenes ==");
            GreyboxBuilder.BuildAll();
            report.Add("all story scenes rebuilt");
            // FF-14: the shops' and halls' rooms (they bake the NavMesh again with their floors).
            GreyboxBuilder.PlaceInteriors();
            report.Add("interiors placed (see Logs/interiors-placed.txt)");
            // DD-4: the scenes are rebuilt from scratch, so their world objects go back in from the data.
            WorldObjects.WorldObjectPlacer.PlaceAll();
            Dressing.DressingPlacer.PlaceAll();
            Dressing.TownStatePlacer.PlaceAll();
            report.Add("world objects placed (see Logs/world-objects-placed.txt)");
            // FF-A: the benches, fires, anvils and graves townsfolk use, found from the furniture just placed.
            World.UseSpotPlacer.ScanAndPlaceAll();
            report.Add("use spots placed (see Logs/usespots.txt)");
            // FF-4: the herb patches, fishing pools, shrines, the job board and the memorial.
            GreyboxBuilder.PlaceActivitySpots();
            report.Add("activity spots placed (see Logs/activity-spots.txt)");
            // EE-2: the ground cover goes in after everything that stands on the ground.
            Dressing.GroundCoverPlacer.PlaceAll();
            report.Add("ground cover placed (see Logs/ground-cover.txt)");
            // The rebuild brings back the old character materials (ArtLookTests): convert them again.
            Art.ArtLookConverter.Convert();
            report.Add("art look converted");
            // FF-1: autumn: the broadleaf trees turn (green, gold, rust) and drop leaf litter.
            report.AddRange(Art.NatureAssets.ApplyToScenes());
            // QB-1: ruts, puddles, ash, oil, spilled grain, footprints and a contact patch under every prop, laid last
            // so they find everything that stands on the ground.
            Dressing.GroundDecalPlacer.PlaceAll();
            report.Add("ground decals placed (see Logs/ground-decals.txt)");
            // QB-5: lamp pools, light cones, window spills, wet rock and reflection probes (after everything stands).
            GreyboxBuilder.LightSlice();
            report.Add("slice lit (see Logs/qb5-lighting.txt)");
            // QB-6: smoke, sparks, motes in the beams just placed, drips, mist from the water, leaves and flicker.
            GreyboxBuilder.PlaceEffectsAll();
            report.Add("effects placed (see Logs/effects-placed.txt)");
            foreach (var line in GreyboxBuilder.GroundShapeReports)
            {
                report.Add($"ground shape, {line.Key}: {line.Value.Trim().Replace("\n", "; ")}");
            }

            // DD-11: new sounds go into the audio library; DD-7: every scene's props checked for floating and sinking.
            AudioLibraryBuilder.Build();
            report.Add("audio library rebuilt");
            Dressing.GroundingCheck.CheckAll();
            report.Add(System.IO.File.ReadAllLines(System.IO.Path.Combine("Logs", "grounding.txt"))[0]);
            Directory.CreateDirectory("Logs");
            File.WriteAllLines(ReportPath, report);
            Debug.Log(string.Join("\n", report));
        }

        /// <summary>DD-7: puts the world objects and set dressing back (scenes otherwise unchanged) and checks the grounding.</summary>
        public static void PlaceAndCheckFromCommandLine()
        {
            WorldObjects.WorldObjectPlacer.PlaceAll();
            Dressing.DressingPlacer.PlaceAll();
            Dressing.TownStatePlacer.PlaceAll();
            Dressing.GroundCoverPlacer.PlaceAll();
            Dressing.GroundDecalPlacer.PlaceAll();
            Dressing.GroundingCheck.CheckAll();
            EditorApplication.Exit(0);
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
