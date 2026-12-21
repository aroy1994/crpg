using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Game.Dev;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-0: the before/after stills. For each time of day: a new game with the clock at that time, then scene by
    /// scene (in the spots file's order, the opening first, so it still stands as it was before the blast): travel
    /// there the normal way, and for each spot set the weather, hold the light at the time, put the camera rig on the
    /// spot, wait for the scene to settle (people placed, grass drawn, shaders compiled), render, check it isn't blank
    /// and save it. A log line per shot; a contact sheet per time; a summary at the end.
    /// </summary>
    internal static class QualityBarCapture
    {
        public static IEnumerator Run(QualityBarJob job, QualityBarLog log)
        {
            var file = CameraSpots.Load(job.spotsPath);
            var problems = CameraSpots.Check(file).ToList();
            foreach (var problem in problems)
            {
                log.Line("Spots file: " + problem);
            }

            var spots = file.Spots.Where(s => job.only == null || job.only.Length == 0 || job.only.Contains(s.Id) || job.only.Contains(s.Slug)).ToList();
            var scenes = spots.Select(s => s.Scene).Distinct().ToList();
            log.Line($"{spots.Count} spots in {scenes.Count} scenes: {string.Join(", ", scenes)}.");
            var failed = new List<string>();
            var shot = 0;
            var texture = new Texture2D(job.width, job.height, TextureFormat.RGB24, false);
            try
            {
                foreach (var time in job.times)
                {
                    var party = QualityBarGame.NewGameAt(time);
                    log.Line($"--- {time}: a new game, clock at {Crpg.Game.Exploration.TimeOfDay.HourOfDay(party.Clock.Minutes):0.00} h.");
                    foreach (var scene in scenes)
                    {
                        if (scene != SceneNames.Opening)
                        {
                            QualityBarGame.PastTheOpening(party);
                        }

                        var spawn = file.Scenes.FirstOrDefault(s => s.Scene == scene)?.Spawn;
                        var arrived = false;
                        yield return QualityBarGame.Travel(scene, spawn, log, ok => arrived = ok);
                        var inScene = spots.Where(s => s.Scene == scene).ToList();
                        if (!arrived)
                        {
                            failed.AddRange(inScene.Select(s => $"{s.Id} {time} (scene didn't load)"));
                            continue;
                        }

                        foreach (var spot in inScene)
                        {
                            shot++;
                            var ok = false;
                            yield return Shoot(job, log, spot, time, texture, $"{shot}/{spots.Count * job.times.Length}", result => ok = result);
                            if (!ok)
                            {
                                failed.Add($"{spot.Id} {time}");
                            }
                        }
                    }

                    if (job.sheets)
                    {
                        var sheets = QualityBarImages.ContactSheets(file, job, time, out var missing);
                        log.Line($"Contact sheet{(sheets.Count > 1 ? "s" : string.Empty)} {string.Join(", ", sheets)} ({missing} missing).");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }

            log.Line($"Summary: {shot - failed.Count} of {shot} shots good, {failed.Count} failed or blank{(failed.Count > 0 ? ": " + string.Join("; ", failed) : ".")} PNGs in {job.outDir}.");
            File.WriteAllLines(Path.Combine(job.outDir, $"qb-{job.task}-{job.SetTag}capture-{job.phase}-summary.txt"), new[]
            {
                $"QB-{job.task} {job.phase} capture ({job.set ?? CameraSpots.SetSlice} set), {System.DateTime.Now:yyyy-MM-dd HH:mm}",
                $"{shot - failed.Count}/{shot} good",
            }.Concat(failed.Select(f => "FAILED " + f)));
            QualityBarDriver.ExitCode = failed.Count > 0 || problems.Count > 0 ? QualityBar.ExitShotsFailed : QualityBar.ExitOk;
        }

        /// <summary>The party clock runs on while shooting (people keep to it; the light is held at the time).</summary>
        private static string ClockHour()
        {
            var party = GameSession.Party;
            if (party == null)
            {
                return "?";
            }

            var minute = Crpg.Game.Exploration.TimeOfDay.MinuteOfDay(party.Clock.Minutes);
            return $"{minute / 60:00}:{minute % 60:00}";
        }

        private static IEnumerator Shoot(QualityBarJob job, QualityBarLog log, CameraSpot spot, string time, Texture2D texture, string count, System.Action<bool> done)
        {
            QualityBarGame.StopTalk();
            QualityBarGame.ApplyTimeAndWeather(time, spot.Weather);
            var stood = spot.Party == null || QualityBarGame.WarpParty(new Vector3(spot.Party.X, 0f, spot.Party.Z));
            var rig = QualityBarGame.Rig;
            var focus = new Vector3(spot.Focus.X, spot.Focus.Y, spot.Focus.Z);

            // Settle: people walk to their places, the grass and the valley's sections stream in around the camera,
            // lamps and the weather blend in. Anything that opens a conversation meanwhile is closed (it would frame the
            // camera on the speaker), and the camera is put back each frame in case something moved it.
            var start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < job.settleSeconds)
            {
                QualityBarGame.StopTalk();
                if (rig == null)
                {
                    QualityBarGame.TakeCamera();
                    rig = QualityBarGame.Rig;
                }

                rig?.JumpTo(focus, spot.Zoom);
                yield return null;
            }

            yield return QualityBarGame.ShadersReady();
            QualityBarGame.StopTalk();
            rig?.JumpTo(focus, spot.Zoom);
            yield return null;

            var camera = QualityBarGame.Camera;
            var name = job.ShotName(spot.Slug, time);
            if (camera == null || rig == null)
            {
                log.Line($"{count} FAIL {name}: no game camera in {spot.Scene}.");
                done(false);
                yield break;
            }

            // The rig keeps its point on the ground (y 0) and clamps it to the scene's pan bounds; log where it ended up.
            var at = rig.transform.position;
            QualityBarImages.Grab(camera, QualityBarGame.Target, texture, hideUi: true);
            var blank = QualityBarImages.IsBlank(texture, out var stats);
            var path = Path.Combine(job.outDir, name);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            var notes = new List<string>();
            if (!stood)
            {
                notes.Add("party not moved (no walkable ground near)");
            }

            if (Vector2.Distance(new Vector2(at.x, at.z), new Vector2(focus.x, focus.z)) > 0.5f)
            {
                notes.Add($"rig clamped to ({at.x:0.0}, {at.z:0.0})");
            }

            if (QualityBarGame.InCombat())
            {
                notes.Add("a fight is on");
            }

            log.Line($"{count} {(blank ? "BLANK" : "ok")} {name}: {spot.Label}; focus ({focus.x:0.0}, {focus.z:0.0}) zoom {spot.Zoom:0}; clock {ClockHour()}; {stats}{(notes.Count > 0 ? "; " + string.Join("; ", notes) : string.Empty)}.");
            done(!blank);
        }
    }
}
