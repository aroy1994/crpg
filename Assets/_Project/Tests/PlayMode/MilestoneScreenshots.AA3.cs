#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Crpg.Unity.Art;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// AA-3 (first look test): the same Silverdell corner in the current look (Scenes/Dev/LookTest_A) and the target
    /// look (LookTest_B), photographed at day, dusk and night from the game camera at zoom 8 and 20 (12 pictures in
    /// docs/screenshots), put side by side in one contact sheet (AA-3-compare.jpg), and timed (Logs/aa3-fps.txt).
    /// Build the two scenes first: CRPG > Art > Build Look Test Scenes A and B (AA-3).
    /// </summary>
    public partial class MilestoneScreenshots
    {
        private const string Aa3SceneA = "Assets/_Project/Scenes/Dev/LookTest_A.unity";
        private const string Aa3SceneB = "Assets/_Project/Scenes/Dev/LookTest_B.unity";

        // The scene builder's names (GreyboxBuilder.LookTestNearTarget and LookTestFarTarget; this assembly does not reference the editor tools).
        private const string Aa3NearTarget = "Look Target 8";
        private const string Aa3FarTarget = "Look Target 20";

        private const float Aa3FpsDistance = 20f;
        private const float Aa3FpsWarmUpSeconds = 2f;
        private const float Aa3FpsMeasureSeconds = 5f;
        private const string Aa3FpsQualityLevel = "Medium";
        private const int Aa3CellWidth = 960;
        private const int Aa3CellHeight = 540;

        private static readonly (LookTestTime time, string name)[] Aa3Times =
        {
            (LookTestTime.Day, "day"), (LookTestTime.Dusk, "dusk"), (LookTestTime.Night, "night"),
        };

        private static readonly int[] Aa3Distances = { 8, 20 };

        private static string Aa3FpsFile => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "aa3-fps.txt"));

        private static string Aa3ShotName(string look, string time, int distance) => $"AA-3-{look}-{time}-{distance}";

        private sealed class Aa3Fps
        {
            public string Look;
            public float Average;
            public float WorstFrameMs;
            public int Frames;
            public string Pipeline;
        }

        [UnityTest]
        public IEnumerator AA3_LookTest_AandB()
        {
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            GameSession.Clear();
            if (!File.Exists(Aa3SceneA) || !File.Exists(Aa3SceneB))
            {
                Assert.Ignore("The look test scenes aren't built: CRPG > Art > Build Look Test Scenes A and B (AA-3).");
            }

            yield return Aa3Shoot("A", Aa3SceneA);
            yield return Aa3Shoot("B", Aa3SceneB);
            Aa3ContactSheet();

            // The timing changes vsync, the frame cap and perhaps the quality level: everything is put back after it.
            var vSync = QualitySettings.vSyncCount;
            var frameRate = Application.targetFrameRate;
            var level = QualitySettings.GetQualityLevel();
            var results = new List<Aa3Fps>();
            try
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                var medium = Array.IndexOf(QualitySettings.names, Aa3FpsQualityLevel);
                if (medium >= 0)
                {
                    QualitySettings.SetQualityLevel(medium, true);
                }

                yield return Aa3MeasureFps("A", Aa3SceneA, results);
                yield return Aa3MeasureFps("B", Aa3SceneB, results);
                Aa3WriteFps(results, medium >= 0);
            }
            finally
            {
                // Scene B's pipeline switch must hand the game's pipeline back before the quality level changes under it.
                foreach (var swap in Object.FindObjectsByType<LookTestPipeline>(FindObjectsInactive.Include))
                {
                    swap.enabled = false;
                }

                if (QualitySettings.GetQualityLevel() != level)
                {
                    QualitySettings.SetQualityLevel(level, true);
                }

                QualitySettings.vSyncCount = vSync;
                Application.targetFrameRate = frameRate;
            }

            foreach (var (_, name) in Aa3Times)
            {
                foreach (var distance in Aa3Distances)
                {
                    Assert.IsTrue(File.Exists(Path.Combine(Folder, Aa3ShotName("A", name, distance) + ".jpg")), $"A {name} {distance} was saved");
                    Assert.IsTrue(File.Exists(Path.Combine(Folder, Aa3ShotName("B", name, distance) + ".jpg")), $"B {name} {distance} was saved");
                }
            }
        }

        /// <summary>Loads one look-test scene and waits for its pipeline, shaders and idle poses to settle.</summary>
        private static IEnumerator Aa3Load(string path)
        {
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
            // Scene B switches the render pipeline when it loads: the new one draws from the next frame on.
            yield return new WaitForSeconds(1f);
            yield return ShadersReady();
            // Parked well inside the screen, so no pointer at an edge can pan the camera.
            yield return VirtualInput.Point(new Vector2(Screen.width * 0.25f, Screen.height * 0.75f));
        }

        private static IEnumerator Aa3Shoot(string look, string path)
        {
            yield return Aa3Load(path);
            var light = Object.FindAnyObjectByType<LookTestLight>();
            Assert.IsNotNull(light, $"{path} has a LookTestLight");
            foreach (var (time, name) in Aa3Times)
            {
                light.Apply(time);
                foreach (var distance in Aa3Distances)
                {
                    Aa3Frame(distance);
                    yield return new WaitForSeconds(0.7f);
                    yield return ShadersReady();
                    yield return CaptureJpg(Aa3ShotName(look, name, distance));
                }
            }
        }

        /// <summary>The game camera at a zoom: close on the party, or wide on the whole corner. Nothing is followed (there is no party controller).</summary>
        private static void Aa3Frame(float distance)
        {
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            Assert.IsNotNull(rig, "the look test scene has the game's camera rig");
            rig.SetFollowTarget(null);
            var target = GameObject.Find(distance < 12f ? Aa3NearTarget : Aa3FarTarget);
            rig.Distance = distance;
            rig.LookAt(target != null ? target.transform.position : Vector3.zero);
        }

        // ---- The contact sheet ----

        /// <summary>A on the left, B on the right; one row per time and zoom (day 8, day 20, dusk 8, ...), each picture at 960 x 540.</summary>
        private static void Aa3ContactSheet()
        {
            var rows = Aa3Times.Length * Aa3Distances.Length;
            var width = Aa3CellWidth * 2;
            var height = Aa3CellHeight * rows;
            var sheet = new Color32[width * height];
            // An sRGB target: the pictures go through the GPU and come back with the values they went in with.
            var scaled = new RenderTexture(Aa3CellWidth, Aa3CellHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var cell = new Texture2D(Aa3CellWidth, Aa3CellHeight, TextureFormat.RGB24, false);
            var shot = new Texture2D(2, 2, TextureFormat.RGB24, false);
            var row = 0;
            foreach (var (_, name) in Aa3Times)
            {
                foreach (var distance in Aa3Distances)
                {
                    for (var column = 0; column < 2; column++)
                    {
                        var look = column == 0 ? "A" : "B";
                        var file = Path.Combine(Folder, Aa3ShotName(look, name, distance) + ".jpg");
                        if (File.Exists(file))
                        {
                            shot.LoadImage(File.ReadAllBytes(file));
                            Aa3Paste(shot, scaled, cell, sheet, width, height, column * Aa3CellWidth, row * Aa3CellHeight);
                        }

                        Aa3Label(sheet, width, height, (column * Aa3CellWidth) + 12, (row * Aa3CellHeight) + 12, $"{look} {name} {distance}".ToUpperInvariant());
                    }

                    row++;
                }
            }

            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.SetPixels32(sheet);
            image.Apply();
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, "AA-3-compare.jpg"), image.EncodeToJPG(85));
            Debug.Log("Saved AA-3-compare.jpg");
            scaled.Release();
            Object.Destroy(scaled);
            Object.Destroy(cell);
            Object.Destroy(shot);
            Object.Destroy(image);
        }

        /// <summary>Scales a picture to one cell and copies it into the sheet; (left, top) is the cell's corner counted from the sheet's top left.</summary>
        private static void Aa3Paste(Texture2D shot, RenderTexture scaled, Texture2D cell, Color32[] sheet, int width, int height, int left, int top)
        {
            Graphics.Blit(shot, scaled);
            var active = RenderTexture.active;
            RenderTexture.active = scaled;
            cell.ReadPixels(new Rect(0, 0, Aa3CellWidth, Aa3CellHeight), 0, 0);
            cell.Apply();
            RenderTexture.active = active;

            // Texture rows run bottom to top.
            var pixels = cell.GetPixels32();
            var bottom = height - top - Aa3CellHeight;
            for (var y = 0; y < Aa3CellHeight; y++)
            {
                Array.Copy(pixels, y * Aa3CellWidth, sheet, ((bottom + y) * width) + left, Aa3CellWidth);
            }
        }

        /// <summary>A 3 x 5 dot face for the few characters the labels use (rows top to bottom, three bits each).</summary>
        private static readonly Dictionary<char, string> Aa3Glyphs = new Dictionary<char, string>
        {
            ['A'] = "010101111101101", ['B'] = "110101110101110", ['D'] = "110101101101110", ['Y'] = "101101010010010",
            ['U'] = "101101101101111", ['S'] = "011100010001110", ['K'] = "101101110101101", ['N'] = "111101101101101",
            ['I'] = "111010010010111", ['G'] = "011100101101011", ['H'] = "101101111101101", ['T'] = "111010010010010",
            ['0'] = "111101101101111", ['2'] = "110001010100111", ['8'] = "111101111101111", ['-'] = "000000111000000",
        };

        /// <summary>Burns a small white label on a dark plate into the sheet; (left, top) is counted from the sheet's top left.</summary>
        private static void Aa3Label(Color32[] sheet, int width, int height, int left, int top, string text)
        {
            const int dot = 4;
            const int pad = 6;
            void Fill(int x, int y, int w, int h, Color32 colour)
            {
                for (var j = y; j < y + h; j++)
                {
                    for (var i = x; i < x + w; i++)
                    {
                        if (i >= 0 && i < width && j >= 0 && j < height)
                        {
                            sheet[((height - 1 - j) * width) + i] = colour;
                        }
                    }
                }
            }

            Fill(left, top, (text.Length * 4 * dot) + (pad * 2) - dot, (5 * dot) + (pad * 2), new Color32(16, 16, 20, 255));
            for (var c = 0; c < text.Length; c++)
            {
                if (!Aa3Glyphs.TryGetValue(text[c], out var glyph))
                {
                    continue; // a space
                }

                for (var bit = 0; bit < glyph.Length; bit++)
                {
                    if (glyph[bit] == '1')
                    {
                        Fill(left + pad + (c * 4 * dot) + ((bit % 3) * dot), top + pad + ((bit / 3) * dot), dot, dot, new Color32(240, 240, 235, 255));
                    }
                }
            }
        }

        // ---- Frame rate ----

        /// <summary>Dusk (lamps lit, long shadows), zoom 20: skips the first seconds, then counts frames over unscaled time.</summary>
        private static IEnumerator Aa3MeasureFps(string look, string path, List<Aa3Fps> results)
        {
            yield return Aa3Load(path);
            var light = Object.FindAnyObjectByType<LookTestLight>();
            Assert.IsNotNull(light, $"{path} has a LookTestLight");
            light.Apply(LookTestTime.Dusk);
            Aa3Frame(Aa3FpsDistance);

            var warmUntil = Time.unscaledTime + Aa3FpsWarmUpSeconds;
            while (Time.unscaledTime < warmUntil)
            {
                yield return null;
            }

            var frames = 0;
            var worst = 0f;
            var start = Time.unscaledTime;
            while (Time.unscaledTime - start < Aa3FpsMeasureSeconds)
            {
                yield return null;
                frames++;
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            }

            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            results.Add(new Aa3Fps
            {
                Look = look,
                Frames = frames,
                Average = frames / Mathf.Max(0.001f, Time.unscaledTime - start),
                WorstFrameMs = worst * 1000f,
                Pipeline = pipeline != null ? pipeline.name : "none",
            });
        }

        private static void Aa3WriteFps(List<Aa3Fps> results, bool mediumLevel)
        {
            var text = new StringBuilder();
            text.AppendLine("AA-3 first look test: frame rate of scene A (current look) and scene B (target look).");
            text.AppendLine($"Measured in the Unity editor's Game view at {Screen.width}x{Screen.height}, dusk, camera distance {Aa3FpsDistance:0}, vsync off, no frame cap:");
            text.AppendLine($"{Aa3FpsWarmUpSeconds:0} s skipped, then averaged over {Aa3FpsMeasureSeconds:0} s. These are EDITOR numbers: a built player is faster, so use them to compare A with B, not as the game's frame rate.");
            var levelName = QualitySettings.names[QualitySettings.GetQualityLevel()];
            text.AppendLine(mediumLevel
                ? $"Quality level: {levelName}."
                : $"Quality level: {levelName} (the project has no Unity quality level named \"{Aa3FpsQualityLevel}\"; the game's own Medium option, GraphicsQuality, trims shadows only in a built player and does nothing in the editor).");
            text.AppendLine();
            foreach (var result in results)
            {
                text.AppendLine($"{result.Look}: average {result.Average:0.0} fps, worst frame {result.WorstFrameMs:0.0} ms ({result.Frames} frames, pipeline asset {result.Pipeline})");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Aa3FpsFile));
            File.WriteAllText(Aa3FpsFile, text.ToString());
            Debug.Log(text.ToString());
        }
    }
}

#endif
