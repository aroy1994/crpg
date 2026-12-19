using System;
using System.Collections;
using System.IO;
using System.Linq;
using Crpg.Game.Dev;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Unity.Collections;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-0: the recorded walk. The game runs at a fixed 30 frames a second of game time (Time.captureFramerate), so
    /// however slowly the editor renders, the film plays at the right speed. Each frame the game camera is drawn into
    /// the 1920x1080 target and handed to the editor's own movie encoder (UnityEditor.Media.MediaEncoder, the H.264
    /// encoder Unity Recorder uses underneath), with the game's mixed sound from AudioRenderer. If the encoder can't
    /// start, or -qbFrames png|jpg asks for it, the frames are written as numbered pictures instead. The party walks the
    /// waypoints of <c>Data/Dev/camera-run.json</c> scene by scene; the camera follows the leader. Loading screens are
    /// not filmed.
    /// </summary>
    internal static class QualityBarRun
    {
        private static MediaEncoder _encoder;
        private static Texture2D _frame;
        private static NativeArray<float> _silence;
        private static bool _audio;
        private static bool _recording;
        private static int _frames;
        private static int _channels;
        private static string _frameFolder;
        private static string _frameFormat;

        public static IEnumerator Run(QualityBarJob job, QualityBarLog log)
        {
            var run = CameraRunFile.Load(job.runPath);
            var rate = Math.Max(1, run.FrameRate);
            var name = job.RunName;
            StartRecorder(job, log, rate, name);
            Time.captureFramerate = rate;
            QualityBarDriver.PerFrame = () => RecordFrame(log);
            var given = 0;
            var party = (Crpg.Game.Party.PartyState)null;
            try
            {
                foreach (var leg in run.Legs)
                {
                    if (party == null)
                    {
                        party = QualityBarGame.NewGameAt(leg.Time);
                    }
                    else
                    {
                        QualityBarGame.MoveClockTo(party, leg.Time);
                    }

                    if (leg.Scene != SceneNames.Opening)
                    {
                        QualityBarGame.PastTheOpening(party);
                    }

                    _recording = false;
                    var arrived = false;
                    yield return QualityBarGame.Travel(leg.Scene, leg.Spawn, log, ok => arrived = ok);
                    if (!arrived)
                    {
                        QualityBarDriver.ExitCode = QualityBar.ExitShotsFailed;
                        continue;
                    }

                    QualityBarGame.ApplyTimeAndWeather(leg.Time, leg.Weather);
                    var rig = QualityBarGame.Rig;
                    var controller = UnityEngine.Object.FindAnyObjectByType<PartyController>();
                    var zoom = leg.Zoom;
                    if (rig != null)
                    {
                        rig.Distance = zoom;
                        rig.IsFollowing = true;
                    }

                    // A moment for the arrival to settle before filming (people placed, the grass drawn).
                    for (var i = 0; i < rate; i++)
                    {
                        QualityBarGame.StopTalk();
                        yield return null;
                    }

                    yield return QualityBarGame.ShadersReady();
                    _recording = true;
                    log.Line($"Filming {leg.Scene} at {leg.Time} from frame {_frames}.");
                    foreach (var point in leg.Waypoints)
                    {
                        var label = string.IsNullOrEmpty(point.Label) ? $"({point.X:0}, {point.Z:0})" : point.Label;
                        if (!NavMesh.SamplePosition(new Vector3(point.X, 0f, point.Z), out var hit, 3f, NavMesh.AllAreas))
                        {
                            log.Line($"  waypoint {label}: no walkable ground within 3 m; skipped.");
                            continue;
                        }

                        var target = point.Zoom ?? zoom;
                        controller?.OrderMove(hit.position);
                        var leader = controller?.Leader;
                        var started = Time.time;
                        while (leader != null && Time.time - started < run.LegTimeoutSeconds
                            && (leader.IsMoving || Flat(leader.transform.position, hit.position) > 1.5f))
                        {
                            Keep(rig, target);
                            yield return null;
                        }

                        if (leader != null && Flat(leader.transform.position, hit.position) > 1.5f)
                        {
                            log.Line($"  waypoint {label}: not reached in {run.LegTimeoutSeconds:0} s; going on.");
                            given++;
                        }

                        var held = Time.time;
                        while (Time.time - held < point.Hold)
                        {
                            Keep(rig, target);
                            yield return null;
                        }

                        zoom = target;
                    }
                }
            }
            finally
            {
                _recording = false;
            }

            Stop(log);
            var seconds = _frames / (float)rate;
            log.Line($"Summary: {_frames} frames ({seconds / 60f:0}:{seconds % 60f:00} at {rate} fps), {given} waypoint(s) given up; {(_frameFolder != null ? "frames in " + _frameFolder : "film " + Path.Combine(job.outDir, name + ".mp4"))}{(_frameFolder == null ? (_audio ? " with sound" : " without sound") : string.Empty)}.");
            if (_frames == 0)
            {
                QualityBarDriver.ExitCode = QualityBar.ExitShotsFailed;
            }
        }

        /// <summary>Ends a recording early (the watchdog, an error, play mode stopped), keeping what was filmed.</summary>
        public static void Abort() => Stop(null);

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        /// <summary>Talk closes, the camera follows the leader and eases toward the waypoint's zoom.</summary>
        private static void Keep(IsometricCameraRig rig, float zoom)
        {
            QualityBarGame.StopTalk();
            if (rig == null)
            {
                return;
            }

            rig.IsFollowing = true;
            rig.Distance = Mathf.MoveTowards(rig.Distance, zoom, 3f * Time.deltaTime);
        }

        private static void StartRecorder(QualityBarJob job, QualityBarLog log, int rate, string name)
        {
            _frames = 0;
            _frameFolder = null;
            _frameFormat = job.frames == "jpg" ? "jpg" : "png";
            _frame = new Texture2D(job.width, job.height, TextureFormat.RGBA32, false);
            if (job.frames == "png" || job.frames == "jpg")
            {
                StartFrames(job, log, name);
                return;
            }

            var path = Path.Combine(job.outDir, name + ".mp4");
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                var video = new VideoTrackAttributes
                {
                    frameRate = new MediaRational(rate),
                    width = (uint)job.width,
                    height = (uint)job.height,
                    includeAlpha = false,
                };

                _audio = !job.noAudio && StartAudio(rate, log);
                if (_audio)
                {
                    var audio = new AudioTrackAttributes
                    {
                        sampleRate = new MediaRational(AudioSettings.outputSampleRate),
                        channelCount = (ushort)_channels,
                        language = "en",
                    };

                    _encoder = new MediaEncoder(path, video, audio);
                }
                else
                {
                    _encoder = new MediaEncoder(path, video);
                }

                log.Line($"Recording {path} at {job.width}x{job.height}, {rate} fps{(_audio ? $", sound {AudioSettings.outputSampleRate} Hz x{_channels}" : ", no sound")}.");
            }
            catch (Exception e)
            {
                log.Line($"The movie encoder couldn't start ({e.Message}); writing a PNG frame sequence instead.");
                _encoder?.Dispose();
                _encoder = null;
                StopAudio();
                StartFrames(job, log, name);
            }
        }

        private static void StartFrames(QualityBarJob job, QualityBarLog log, string name)
        {
            _frameFolder = Path.Combine(job.outDir, name + "-frames");
            Directory.CreateDirectory(_frameFolder);
            log.Line($"Writing {_frameFormat.ToUpperInvariant()} frames to {_frameFolder} (join them with any video tool at the run's frame rate).");
        }

        private static bool StartAudio(int rate, QualityBarLog log)
        {
            try
            {
                var mode = AudioSettings.speakerMode;
                _channels = mode == AudioSpeakerMode.Mono ? 1 : mode == AudioSpeakerMode.Stereo || mode == AudioSpeakerMode.Prologic ? 2 : 0;
                if (_channels == 0 || AudioSettings.outputSampleRate <= 0 || !AudioRenderer.Start())
                {
                    log.Line($"No sound in the film (speaker mode {mode}, {AudioSettings.outputSampleRate} Hz).");
                    return false;
                }

                _silence = new NativeArray<float>(Mathf.CeilToInt(AudioSettings.outputSampleRate / (float)rate) * _channels, Allocator.Persistent);
                return true;
            }
            catch (Exception e)
            {
                log.Line("No sound in the film: " + e.Message);
                return false;
            }
        }

        private static void StopAudio()
        {
            if (_audio)
            {
                AudioRenderer.Stop();
            }

            _audio = false;
            if (_silence.IsCreated)
            {
                _silence.Dispose();
            }
        }

        /// <summary>Once a frame (from the driver's hook, after LateUpdate): sound always drains; a picture only while filming.</summary>
        private static void RecordFrame(QualityBarLog log)
        {
            if (_frame == null)
            {
                return;
            }

            var filming = _recording && QualityBarGame.Camera != null && QualityBarGame.Target != null;
            if (_audio && _encoder != null)
            {
                var count = AudioRenderer.GetSampleCountForCaptureFrame() * _channels;
                if (count > 0)
                {
                    var samples = new NativeArray<float>(count, Allocator.Temp);
                    AudioRenderer.Render(samples);
                    if (filming)
                    {
                        _encoder.AddSamples(samples);
                    }

                    samples.Dispose();
                }
                else if (filming)
                {
                    _encoder.AddSamples(_silence);
                }
            }

            if (!filming)
            {
                return;
            }

            QualityBarImages.Grab(QualityBarGame.Camera, QualityBarGame.Target, _frame, hideUi: false);
            if (_encoder != null)
            {
                _encoder.AddFrame(_frame);
            }
            else if (_frameFolder != null)
            {
                var bytes = _frameFormat == "jpg" ? _frame.EncodeToJPG(92) : _frame.EncodeToPNG();
                File.WriteAllBytes(Path.Combine(_frameFolder, $"frame-{_frames:00000}.{_frameFormat}"), bytes);
            }

            _frames++;
            if (_frames % 300 == 0)
            {
                log?.Line($"  {_frames} frames filmed.");
            }
        }

        private static void Stop(QualityBarLog log)
        {
            _recording = false;
            if (_encoder != null)
            {
                _encoder.Dispose();
                _encoder = null;
            }

            StopAudio();
            if (_frame != null)
            {
                UnityEngine.Object.DestroyImmediate(_frame);
                _frame = null;
            }
        }
    }
}
