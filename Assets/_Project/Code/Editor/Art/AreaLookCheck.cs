using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Game.Exploration;
using Crpg.Unity.Art;
using Crpg.Unity.Movement;
using Crpg.Unity.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// CC-2: measures how bright each area look comes out, so the looks can be tuned by numbers as well as by eye.
    /// For every scene with looks, every look and every time of day it has, the game camera is put over the party at
    /// zoom 8 and zoom 20 and the picture (with post-processing) is rendered small; the report gives the mean and the
    /// 5th-percentile brightness of the whole frame, the brightness of the ground beside the party and of the leader's
    /// chest, and flags anything under the floors below. Writes Logs/area-look-check.txt and the small pictures to
    /// Logs/area-look-check/. Edit mode, scenes are not saved. Needs a graphics device: run it WITHOUT -nographics.
    ///
    /// Brightness is Rec. 709 luma of the finished picture's display values (0 black, 1 white), i.e. what the monitor
    /// is sent, after tone mapping and grading. The exploration controller's darkening of dim and dark places does
    /// not run in Edit mode, so it is applied here by the scene's factor from the table (0.6 in the mines).
    /// </summary>
    public static class AreaLookCheck
    {
        public const string ReportPath = "Logs/area-look-check.txt";
        public const string PictureFolder = "Logs/area-look-check";

        /// <summary>The ground beside the party must be at least this bright: under it the floor reads as a black hole.</summary>
        public const float GroundFloor = 0.10f;

        /// <summary>The whole frame's mean must be at least this.</summary>
        public const float FrameFloor = 0.08f;

        /// <summary>The darkest twentieth of the frame must still be above this, or the shadows have crushed to black.</summary>
        public const float DarkFloor = 0.015f;

        /// <summary>Above this mean the frame is washed out (fog or exposure too strong).</summary>
        public const float FrameCeiling = 0.62f;

        /// <summary>The leader's chest should differ from the ground beside them by at least this, or figures sink into the floor.</summary>
        public const float FigureStandsOut = 0.03f;

        private const int Width = 480;
        private const int Height = 270;
        private static readonly float[] Zooms = { 8f, 20f };

        [MenuItem("CRPG/Art/Check Area Looks (brightness)")]
        public static void Check()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var previous = EditorSceneManager.GetActiveScene().path;
            ShaderUtil.allowAsyncCompilation = false;
            Directory.CreateDirectory(PictureFolder);
            var report = new StringBuilder();
            report.AppendLine($"Area look check {DateTime.Now:yyyy-MM-dd HH:mm}  (Rec. 709 luma of the finished picture, 0 to 1)");
            report.AppendLine(FormattableString.Invariant($"Floors: ground beside the party >= {GroundFloor}, frame mean >= {FrameFloor}, darkest 5% >= {DarkFloor}, frame mean <= {FrameCeiling}, |chest - ground| >= {FigureStandsOut}"));
            report.AppendLine();
            report.AppendLine("scene                look        time   zoom  dimmed  frame   p5      ground  chest   flags");
            var flagged = 0;
            var rows = 0;
            foreach (var scene in AreaLookNumbers.Scenes)
            {
                var path = scene.Path ?? GreyboxBuilder.ScenePath(scene.Scene);
                if (!File.Exists(path))
                {
                    report.AppendLine($"{scene.Scene,-20} SKIPPED: no scene file at {path}");
                    continue;
                }

                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var director = Object.FindAnyObjectByType<AreaLookDirector>();
                if (director == null || director.Set == null)
                {
                    report.AppendLine($"{scene.Scene,-20} SKIPPED: no Area Look in the scene (rebuild the scenes after CRPG > Art > Build Area Looks)");
                    continue;
                }

                try
                {
                    foreach (var entry in director.Set.Entries)
                    {
                        var look = entry.Look;
                        // A second look in a scene covers an area the party walks into: measure it where that area is.
                        var spot = PartySpot(entry, director.Set.Entries[0] == entry);
                        var times = look.FollowsClock ? new[] { LookTime.Day, LookTime.Dusk, LookTime.Night } : new[] { look.FixedTime };
                        foreach (var time in times)
                        {
                            foreach (var zoom in Zooms)
                            {
                                if (spot == null && zoom != Zooms[0])
                                {
                                    continue; // a menu scene: its own fixed camera, one picture
                                }

                                director.Hold(time, look.LookId);
                                Dim(scene.Dimmed);
                                DynamicGI.UpdateEnvironment();
                                var result = Measure(spot, zoom, $"{scene.Scene}-{look.LookId}-{time}-{(spot == null ? "cam" : zoom.ToString("0", CultureInfo.InvariantCulture))}".ToLowerInvariant());
                                var flags = Flags(result, spot != null);
                                flagged += flags.Length > 0 ? 1 : 0;
                                rows++;
                                report.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,-20} {1,-11} {2,-6} {3,-5} {4,-7:0.00} {5,-7:0.000} {6,-7:0.000} {7,-7} {8,-7} {9}",
                                    scene.Scene, look.LookId, time, spot == null ? "own" : zoom.ToString("0", CultureInfo.InvariantCulture), scene.Dimmed, result.Mean, result.Dark,
                                    Number(result.Ground), Number(result.Chest), flags));
                            }
                        }
                    }
                }
                finally
                {
                    // The director's volumes are not part of the scene: take them away before the next scene opens.
                    director.Stop();
                }
            }

            report.AppendLine();
            report.AppendLine($"{rows} pictures measured, {flagged} flagged. Pictures: {PictureFolder}/");
            Directory.CreateDirectory("Logs");
            File.WriteAllText(ReportPath, report.ToString());
            Debug.Log($"CC-2 area look check: {rows} pictures, {flagged} flagged. Report: {ReportPath}");
            if (!Application.isBatchMode && !string.IsNullOrEmpty(previous))
            {
                EditorSceneManager.OpenScene(previous);
            }
        }

        public static void CheckFromCommandLine()
        {
            try
            {
                Check();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static string Number(float? value) => value.HasValue ? value.Value.ToString("0.000", CultureInfo.InvariantCulture) : "-";

        private static string Flags(Result result, bool hasParty)
        {
            var flags = new List<string>();
            if (result.Mean < FrameFloor)
            {
                flags.Add("FRAME DARK");
            }

            if (result.Mean > FrameCeiling)
            {
                flags.Add("WASHED OUT");
            }

            if (result.Dark < DarkFloor)
            {
                flags.Add("BLACKS CRUSHED");
            }

            if (hasParty && result.Ground.HasValue && result.Ground.Value < GroundFloor)
            {
                flags.Add("GROUND DARK");
            }

            if (hasParty && result.Ground.HasValue && result.Chest.HasValue && Mathf.Abs(result.Chest.Value - result.Ground.Value) < FigureStandsOut)
            {
                flags.Add("figure close to ground");
            }

            return string.Join(", ", flags);
        }

        // ---- Where to look ----

        /// <summary>
        /// Where the party stands for a look: the first party member's place for the scene's first look; the middle of
        /// the first area zone the look covers for the others (the Diggings in Silverdell). Null in a scene with no
        /// party (the menus), which is photographed through its own camera as it stands.
        /// </summary>
        private static Vector3? PartySpot(AreaLookSet.Entry entry, bool first)
        {
            var party = Object.FindAnyObjectByType<PartyController>();
            if (party == null)
            {
                return null;
            }

            var members = new SerializedObject(party).FindProperty("members");
            var leader = members != null && members.arraySize > 0 ? members.GetArrayElementAtIndex(0).objectReferenceValue as Component : null;
            var spot = leader != null ? leader.transform.position : party.transform.position;
            if (first)
            {
                return spot;
            }

            foreach (var zone in Object.FindObjectsByType<Crpg.Unity.Exploration.AreaZone>(FindObjectsInactive.Exclude))
            {
                if (!zone.CoversEverything && Array.IndexOf(entry.AreaIds, zone.AreaId) >= 0)
                {
                    var centre = zone.transform.position;
                    return new Vector3(centre.x, spot.y, centre.z);
                }
            }

            return spot;
        }

        /// <summary>The darkening the exploration controller would lay over a dim or dark place in play.</summary>
        private static void Dim(float factor)
        {
            if (Mathf.Approximately(factor, 1f))
            {
                return;
            }

            var key = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.type == LightType.Directional).OrderByDescending(l => l.intensity).FirstOrDefault();
            if (key != null)
            {
                key.intensity *= factor;
            }

            RenderSettings.ambientSkyColor *= factor;
            RenderSettings.ambientEquatorColor *= factor;
            RenderSettings.ambientGroundColor *= factor;
        }

        // ---- Measuring ----

        private struct Result
        {
            public float Mean, Dark;
            public float? Ground, Chest;
        }

        private static Result Measure(Vector3? spot, float zoom, string pictureName)
        {
            var camera = Camera.main;
            if (camera == null)
            {
                throw new InvalidOperationException("The scene has no main camera.");
            }

            var oldPosition = camera.transform.position;
            var oldRotation = camera.transform.rotation;
            var oldTarget = camera.targetTexture;
            var target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var active = RenderTexture.active;
            Texture2D picture = null;
            try
            {
                if (spot.HasValue)
                {
                    // As IsometricCameraRig places it: looking at the party's feet from its fixed angle.
                    var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
                    var data = rig != null ? new SerializedObject(rig) : null;
                    var rotation = Quaternion.Euler(data?.FindProperty("pitch")?.floatValue ?? 50f, data?.FindProperty("yaw")?.floatValue ?? 45f, 0f);
                    camera.transform.SetPositionAndRotation(spot.Value - (rotation * Vector3.forward * zoom), rotation);
                }

                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                picture.Apply();
                File.WriteAllBytes($"{PictureFolder}/{pictureName}.png", picture.EncodeToPNG());

                var pixels = picture.GetPixels32();
                var luma = new float[pixels.Length];
                var sum = 0.0;
                for (var i = 0; i < pixels.Length; i++)
                {
                    luma[i] = Luma(pixels[i]);
                    sum += luma[i];
                }

                var result = new Result { Mean = (float)(sum / luma.Length) };
                var sorted = (float[])luma.Clone();
                Array.Sort(sorted);
                result.Dark = sorted[(int)(sorted.Length * 0.05f)];
                if (spot.HasValue)
                {
                    // The ground one and a half and two and a half metres out on eight sides: the middle value, so a
                    // companion, a prop or a lamp's pool standing on one of them doesn't decide the number.
                    var samples = new List<float>();
                    foreach (var reach in new[] { 1.5f, 2.5f })
                    {
                        for (var angle = 0; angle < 360; angle += 45)
                        {
                            var offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * reach;
                            var value = Block(luma, camera, spot.Value + offset + (Vector3.up * 0.02f));
                            if (value.HasValue)
                            {
                                samples.Add(value.Value);
                            }
                        }
                    }

                    samples.Sort();
                    result.Ground = samples.Count > 0 ? samples[samples.Count / 2] : (float?)null;
                    result.Chest = Block(luma, camera, spot.Value + (Vector3.up * 1.2f));
                }

                return result;
            }
            finally
            {
                camera.targetTexture = oldTarget;
                camera.transform.SetPositionAndRotation(oldPosition, oldRotation);
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                if (picture != null)
                {
                    Object.DestroyImmediate(picture);
                }
            }
        }

        private static float Luma(Color32 p) => ((0.2126f * p.r) + (0.7152f * p.g) + (0.0722f * p.b)) / 255f;

        /// <summary>Mean brightness of the 5 by 5 pixels around a world point, or null when it is off the picture.</summary>
        private static float? Block(float[] luma, Camera camera, Vector3 world)
        {
            var view = camera.WorldToViewportPoint(world);
            if (view.z <= 0f || view.x < 0.02f || view.x > 0.98f || view.y < 0.02f || view.y > 0.98f)
            {
                return null;
            }

            var cx = Mathf.Clamp((int)(view.x * Width), 2, Width - 3);
            var cy = Mathf.Clamp((int)(view.y * Height), 2, Height - 3);
            var sum = 0f;
            for (var y = cy - 2; y <= cy + 2; y++)
            {
                for (var x = cx - 2; x <= cx + 2; x++)
                {
                    sum += luma[(y * Width) + x];
                }
            }

            return sum / 25f;
        }
    }
}
