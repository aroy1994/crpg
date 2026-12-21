using System;
using System.IO;
using Crpg.Game.Dev;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Crpg.Unity.Dev
{
    /// <summary>
    /// QB-0, developer switch only: F7 jumps the game camera to the next fixed camera spot in this scene
    /// (<c>Data/Dev/camera-spots.json</c>, then QB-13's <c>camera-spots-areas.json</c>), Shift+F7 to the previous one, and a toast names the spot. Off in a release
    /// build unless it was started with -dev. The spots file is developer data and isn't in any content pack: the
    /// editor reads it from the project; a development player looks for <c>Dev/camera-spots.json</c> beside its
    /// data folder.
    /// </summary>
    public sealed class CameraSpotKeys : MonoBehaviour
    {
        private const float ToastSeconds = 3f;

        private static CameraSpotKeys _instance;
        private static CameraSpotFile _file;
        private static DateTime _fileTime;
        private static DateTime _areasFileTime;
        private static string _currentId;
        private static string _toast;
        private static float _toastUntil;
        private GUIStyle _style;

        /// <summary>The spot the camera last jumped to (null before the first press).</summary>
        public static string CurrentId => _currentId;

        /// <summary>What the toast says now (tests read it), or null.</summary>
        public static string Toast => Time.unscaledTime < _toastUntil ? _toast : null;

        public static string FilePath =>
#if UNITY_EDITOR
            Path.Combine(Application.dataPath, CameraSpots.RelativePath);
#else
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Dev", "camera-spots.json"));
#endif

        /// <summary>QB-13: the other story areas' spots, beside the slice's (optional).</summary>
        public static string AreasFilePath =>
#if UNITY_EDITOR
            Path.Combine(Application.dataPath, CameraSpots.AreasRelativePath);
#else
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Dev", "camera-spots-areas.json"));
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            if (_instance == null)
            {
                var go = new GameObject("Camera Spot Keys (developer)");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<CameraSpotKeys>();
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.f7Key.wasPressedThisFrame)
            {
                return;
            }

            var back = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            TryStep(SceneManager.GetActiveScene().name, back ? -1 : 1);
        }

        /// <summary>
        /// The key's whole job, callable from tests: with the developer switch on, moves the camera to the next (+1) or
        /// previous (-1) spot in <paramref name="scene"/> and shows its label. Returns the spot, or null when the switch
        /// is off, there's no spots file, or the scene has no spots.
        /// </summary>
        public static CameraSpot TryStep(string scene, int direction)
        {
            if (!DeveloperMode.IsOn)
            {
                return null;
            }

            var file = LoadFile();
            var spot = CameraSpots.Step(file, scene, _currentId, direction, DeveloperMode.IsOn);
            if (spot == null)
            {
                Show(file == null ? "No camera spots file (" + CameraSpots.RelativePath + ")" : "No camera spots in " + scene);
                return null;
            }

            _currentId = spot.Id;
            var rig = FindAnyObjectByType<IsometricCameraRig>();
            if (rig != null)
            {
                rig.JumpTo(new Vector3(spot.Focus.X, spot.Focus.Y, spot.Focus.Z), spot.Zoom);
            }

            var inScene = CameraSpots.InScene(file, scene);
            var index = 1;
            while (index <= inScene.Count && inScene[index - 1] != spot)
            {
                index++;
            }

            Show($"{spot.Label}  ({index}/{inScene.Count} · {spot.Id})");
            return spot;
        }

        /// <summary>Reads the file once, and again whenever it changes on disk (so edits show without a restart).</summary>
        private static CameraSpotFile LoadFile()
        {
            var path = FilePath;
            if (!File.Exists(path))
            {
                return null;
            }

            var written = File.GetLastWriteTimeUtc(path);
            var areasPath = AreasFilePath;
            var areasWritten = File.Exists(areasPath) ? File.GetLastWriteTimeUtc(areasPath) : DateTime.MinValue;
            if (_file == null || written != _fileTime || areasWritten != _areasFileTime)
            {
                try
                {
                    var slice = CameraSpots.Load(path);
                    _file = File.Exists(areasPath) ? CameraSpots.Merge(new[] { slice, CameraSpots.Load(areasPath) }) : slice;
                    _fileTime = written;
                    _areasFileTime = areasWritten;
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"QB-0: couldn't read {path}: {e.Message}");
                    return _file;
                }
            }

            return _file;
        }

        private static void Show(string text)
        {
            _toast = text;
            _toastUntil = Time.unscaledTime + ToastSeconds;
            Debug.Log("QB-0 camera spot: " + text);
        }

        private void OnGUI()
        {
            var toast = Toast;
            if (toast == null || !DeveloperMode.IsOn)
            {
                return;
            }

            _style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 16, wordWrap = false };
            Interface.HudLayout.BeginGui();
            const float width = 640f;
            GUI.Box(new Rect((Interface.HudLayout.Width - width) / 2f, 70f, width, 32f), toast, _style);
        }
    }
}
