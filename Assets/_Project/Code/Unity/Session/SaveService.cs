using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Interface;
using Crpg.Unity.Movement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Crpg.Unity.Session
{
    /// <summary>
    /// Connects the save system to Unity: what's on screen (scene, positions, camera, a thumbnail), the F5/F9 keys,
    /// play time, and the autosave moments (arriving in a scene, after a fight, after resting, and before story
    /// choices through <see cref="RequestAutosave"/>). The rules for slots and files live in Crpg.Game.Saves.
    /// </summary>
    public sealed class SaveService : MonoBehaviour
    {
        /// <summary>
        /// The scene a loaded save opens in. QB-13: a save that names none (the oldest test saves) opened the test grounds
        /// even in a release build; the test grounds are a developer tool, so with the switch off it opens Silverdell.
        /// </summary>
        public static string SceneFor(string saved) =>
            !string.IsNullOrEmpty(saved) ? saved : DeveloperMode.IsOn ? SceneNames.TestMovement : SceneNames.Silverdell;

        /// <summary>Location names for the slot list, by scene.</summary>
        public static readonly IReadOnlyDictionary<string, string> LocationNames = new Dictionary<string, string>
        {
            [SceneNames.TestMovement] = "Test grounds",
        };

        /// <summary>Scenes that hold the party and can be saved in.</summary>
        public static readonly IReadOnlyCollection<string> PlayScenes = new[]
        {
            SceneNames.TestMovement, SceneNames.Silverdell, SceneNames.MineUpperWorkings, SceneNames.MineDeepWorks, SceneNames.MineBreach,

            // P-1 (playtest fix 2): the story scenes were missing, so nothing could be saved in the opening, the chapel or
            // at the Burnt Mill (and play time didn't count there).
            SceneNames.Opening, SceneNames.Chapel, SceneNames.BurntMill,
        };

        private const int ThumbnailWidth = 320;
        private const int ThumbnailHeight = 180;

        private static SaveService _instance;
        private SaveSlots _slots;
        private CombatController _combat;
        private PartyState _watchedParty;
        private bool _saving;

        /// <summary>Tests point saves at a temporary folder so they never touch the player's own.</summary>
        public static string FolderOverride { get; set; }

        /// <summary>The service if it exists (never creates one, for clean-up during shutdown).</summary>
        public static SaveService Current => _instance;

        public static SaveService Instance
        {
            get
            {
                if (_instance == null)
                {
                    var host = new GameObject("Save Service");
                    DontDestroyOnLoad(host);
                    _instance = host.AddComponent<SaveService>();
                }

                return _instance;
            }
        }

        public SaveSlots Slots
        {
            get
            {
                var folder = FolderOverride ?? SaveSlots.DefaultFolder;
                if (_slots == null || _slots.Folder != folder)
                {
                    _slots = new SaveSlots(folder, ContentSource.Registry.Get<SettingsData>("settings.saves").Saves) { InCombat = () => InCombat };
                }

                return _slots;
            }
        }

        /// <summary>Raised with a short line for the player ("Saved (quicksave).", "You can't save during combat.").</summary>
        public event Action<string> Message;

        public string LastMessage { get; private set; }

        private string _loadMessage;

        /// <summary>The message from the last load, once (the new scene's screens show it, with any missing content).</summary>
        public string TakeLoadMessage()
        {
            var line = _loadMessage;
            _loadMessage = null;
            return line;
        }

        /// <summary>What the last load couldn't find (missing packs and IDs), for the warning.</summary>
        public IReadOnlyList<string> LastMissing { get; private set; } = new List<string>();

        public const string ConversationMessage = "You can't save during a conversation.";

        public bool InCombat => _combat != null && _combat.InCombat;

        private readonly PlayTime _playTime = new PlayTime();
        private Crpg.Game.Party.PartyState _savedParty;
        private double? _savedAtPlaySeconds;
        private Vector2 _lastPointer;

        /// <summary>
        /// Z-4 (R5-26): true when quitting now would lose something: a fight is on, or there's been play since this
        /// game was last saved or loaded. The Esc menu's Quit asks first.
        /// </summary>
        public bool QuitNeedsConfirm
        {
            get
            {
                var party = GameSession.Party;
                if (party == null || !InPlayScene)
                {
                    return false;
                }

                return PlayTime.QuitNeedsConfirm(InCombat, party.PlaySeconds, party == _savedParty ? _savedAtPlaySeconds : null);
            }
        }

        private void MarkSaved()
        {
            _savedParty = GameSession.Party;
            _savedAtPlaySeconds = _savedParty?.PlaySeconds;
        }

        /// <summary>Any key held, any mouse button, wheel or movement this frame (for the idle rule).</summary>
        private bool AnyInput()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.anyKey.isPressed)
            {
                return true;
            }

            if (mouse == null)
            {
                return false;
            }

            var pointer = mouse.position.ReadValue();
            var moved = (pointer - _lastPointer).sqrMagnitude > 1f;
            _lastPointer = pointer;
            return moved || mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed || mouse.scroll.ReadValue().sqrMagnitude > 0f;
        }

        public static bool InPlayScene => PlayScenes.Contains(SceneManager.GetActiveScene().name);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() => _ = Instance;

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void Update()
        {
            if (!InPlayScene || GameSession.Party == null)
            {
                return;
            }

            // Z-4 (R5-26): time in the Esc menu, in the background, or idle for over five minutes isn't time played.
            var paused = UiPointer.IsMenuOpen() || !Application.isFocused || Time.timeScale == 0f;
            GameSession.Party.PlaySeconds += _playTime.Tick(Time.unscaledDeltaTime, paused, AnyInput());
            WatchArea();
            if (_pendingAutosave != null && !_saving && Time.unscaledTime >= _nextPendingTry && !InCombat && !Dialogue.DialogueController.IsAnyOpen)
            {
                var reason = _pendingAutosave;
                _pendingAutosave = null;
                _nextPendingTry = Time.unscaledTime + 5f;
                RequestAutosave(reason);
            }
            if (GameSession.Party != _watchedParty)
            {
                Watch(GameSession.Party);
            }

            var keyboard = Keyboard.current;
            if (keyboard == null || UiPointer.IsTyping() || Dialogue.DialogueController.IsAnyOpen)
            {
                return;
            }

            if (Crpg.Unity.Settings.GameInput.Pressed(Crpg.Unity.Settings.GameInput.QuickSave))
            {
                QuickSave();
            }
            else if (Crpg.Unity.Settings.GameInput.Pressed(Crpg.Unity.Settings.GameInput.QuickLoad))
            {
                var quick = Slots.Quicksave();
                if (quick == null)
                {
                    Say("There's no quicksave yet.");
                }
                else
                {
                    Load(quick);
                }
            }
        }

        public void QuickSave() => StartSave(SaveKind.Quick, null, null, null);

        public void SaveManual(string name, SaveSlotInfo overwrite = null, Action<SaveResult> done = null) => StartSave(SaveKind.Manual, name, overwrite, done);

        /// <summary>
        /// BB-1: an autosave that isn't skipped for coming soon after the last one (the end of the chapter must be on
        /// disk before the end screen offers the main menu). The other reasons to skip still apply.
        /// </summary>
        public void RequestAutosaveNow(string reason)
        {
            Slots.ResetAutosaveGap();
            RequestAutosave(reason);
        }

        /// <summary>An autosave now (skipped in combat, for the stand-in test party, or if one was made moments ago).</summary>
        public void RequestAutosave(string reason)
        {
            var skip = GameSession.Party == null ? "no game" : GameSession.IsTestParty ? "the test party" : !InPlayScene ? "not a play scene" : InCombat ? "in combat" : _defeated ? "the party is defeated"
                : !Crpg.Game.Settings.GameplayOptions.Autosave ? "autosave is off" : null;
            if (skip != null)
            {
                // P-1: Player.log says why an autosave didn't happen.
                Debug.Log($"Autosave ({reason}) skipped: {skip}.");
                if (InCombat)
                {
                    _pendingAutosave = reason;
                }

                return;
            }

            StartSave(SaveKind.Auto, reason, null, null);
        }

        /// <summary>Loads a save: the party and story state at once, then its scene. Returns a problem in words, or null.</summary>
        public string Load(SaveSlotInfo slot)
        {
            if (slot.Problem != null)
            {
                Say(slot.Problem);
                return slot.Problem;
            }

            LoadedGame loaded;
            try
            {
                loaded = SaveReader.Read(Slots.Read(slot), ContentSource.Registry);
            }
            catch (Exception e)
            {
                var problem = e is SaveTooNewException ? e.Message : "This save can't be loaded: " + e.Message;
                Say(problem);
                return problem;
            }

            LastMissing = loaded.Missing;
            GameSession.LoadGame(loaded);
            MarkSaved();
            var scene = SceneFor(loaded.Scene?.Scene);
            GameSession.RaiseSceneLoading(scene);
            SceneManager.LoadScene(scene);
            _loadMessage = loaded.Missing.Count == 0 ? $"Loaded \"{slot.Label}\"." : $"Loaded \"{slot.Label}\", but some content is missing: {string.Join(", ", loaded.Missing.Take(6))}{(loaded.Missing.Count > 6 ? "…" : string.Empty)}. Its data is kept.";
            Say(_loadMessage);
            return null;
        }

        /// <summary>The saved scene state for the current scene: positions by party slot, and the camera.</summary>
        public static SceneState CaptureScene()
        {
            var scene = SceneManager.GetActiveScene().name;
            var area = CurrentArea();
            var state = new SceneState { Scene = scene, Location = area?.Name ?? (LocationNames.TryGetValue(scene, out var name) ? name : scene) };
            var party = GameSession.Party;
            var controller = FindAnyObjectByType<PartyController>();
            if (controller != null && party != null)
            {
                foreach (var view in controller.Members.Where(v => v != null && v.Slot < party.Members.Count))
                {
                    var p = view.transform.position;
                    state.Positions.Add(new PositionState { BuildId = party.Members[view.Slot].Build.Id, X = p.x, Y = p.y, Z = p.z, Yaw = view.transform.eulerAngles.y });
                }
            }

            var rig = FindAnyObjectByType<IsometricCameraRig>();
            if (rig != null)
            {
                var p = rig.transform.position;
                state.Camera = new CameraState { X = p.x, Y = p.y, Z = p.z, Zoom = rig.Distance };
            }

            // DD-3: the bodies lying here, with what's left on them.
            state.Bodies = SaveWriter.WriteBodies(GameSession.Bodies);
            return state;
        }

        /// <summary>
        /// FF-1: Silverdell's four home rooms were built off to the east at x 86 to 110, where FF-0's valley now has Mine
        /// Hill; they moved 80 m further east. A save made inside one (0.1.6 and the first 0.1.7) still finds its room.
        /// </summary>
        public static Vector3 MovedRoom(Vector3 at)
        {
            if (SceneManager.GetActiveScene().name != SceneNames.Silverdell)
            {
                return at;
            }

            foreach (var x in new[] { 90f, 106f })
            {
                foreach (var z in new[] { 14f, 30f })
                {
                    if (Mathf.Abs(at.x - x) <= 3.6f && Mathf.Abs(at.z - z) <= 2.6f && at.y < 1.5f)
                    {
                        return at + new Vector3(80f, 0f, 0f);
                    }
                }
            }

            return at;
        }

        /// <summary>Puts the party and camera where a loaded save had them (called as the play scene starts).</summary>
        public static void ApplyScene(SceneState state, PartyController controller, IsometricCameraRig rig)
        {
            var party = GameSession.Party;
            if (state == null || controller == null || party == null)
            {
                return;
            }

            foreach (var view in controller.Members.Where(v => v != null && v.Slot < party.Members.Count))
            {
                var saved = state.Positions.FirstOrDefault(p => p.BuildId == party.Members[view.Slot].Build.Id);
                if (saved != null)
                {
                    view.Agent.Warp(MovedRoom(new Vector3(saved.X, saved.Y, saved.Z)));
                    view.transform.rotation = Quaternion.Euler(0f, saved.Yaw, 0f);
                }
            }

            if (rig != null && state.Camera != null)
            {
                rig.LookAt(MovedRoom(new Vector3(state.Camera.X, state.Camera.Y, state.Camera.Z)));
                rig.Distance = state.Camera.Zoom;
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // A new scene has its own autosave on arrival; area changes count from here.
            _area = null;
            _pendingAutosave = null;
            _defeated = false;

            if (_combat != null)
            {
                _combat.CombatEnded -= OnCombatEnded;
            }

            _combat = FindAnyObjectByType<CombatController>();
            if (_combat != null)
            {
                _combat.CombatEnded += OnCombatEnded;
            }

            if (PlayScenes.Contains(scene.name) && !GameSession.IsRestoringScene)
            {
                StartCoroutine(AutosaveOnArrival());
            }
        }

        /// <summary>Waits for the scene to settle (the party placed), then autosaves for arriving.</summary>
        private IEnumerator AutosaveOnArrival()
        {
            yield return null;
            yield return null;
            MarkVisited(CurrentArea());
            RequestAutosave("arrived");
        }

        private void OnCombatEnded(Crpg.Game.Combat.EncounterState state)
        {
            // Z-1 (R5-7): a lost fight is never autosaved: "Load last save" must lead back to before it.
            if (state == Crpg.Game.Combat.EncounterState.Defeat)
            {
                // An autosave held back earlier (one was made moments before) must not be written now either.
                _defeated = true;
                _pendingAutosave = null;
            }

            if (ShouldAutosaveAfter(state))
            {
                StartCoroutine(AutosaveAfterFight());
            }
        }

        public static bool ShouldAutosaveAfter(Crpg.Game.Combat.EncounterState state) => state == Crpg.Game.Combat.EncounterState.Victory;

        private IEnumerator AutosaveAfterFight()
        {
            // The fight's own clean-up (loot, leaving the fight) finishes this frame.
            yield return null;
            RequestAutosave("after a fight");
        }

        private void Watch(PartyState party)
        {
            if (_watchedParty != null)
            {
                _watchedParty.Rested -= OnRested;
            }

            _watchedParty = party;
            _watchedParty.Rested += OnRested;
        }

        private void OnRested() => RequestAutosave("after resting");

        private void StartSave(SaveKind kind, string name, SaveSlotInfo overwrite, Action<SaveResult> done)
        {
            if (GameSession.Party == null || !InPlayScene)
            {
                var result = new SaveResult { Message = NothingToSave };
                Say(result.Message);
                done?.Invoke(result);
                return;
            }

            // A save can't hold a conversation's place, so only the conversation's own <<autosave>> saves during one
            // (loading that puts the party back before they started talking).
            if (kind != SaveKind.Auto && Dialogue.DialogueController.IsAnyOpen)
            {
                var result = new SaveResult { Message = ConversationMessage };
                Say(result.Message);
                done?.Invoke(result);
                return;
            }

            if (InCombat)
            {
                var result = new SaveResult { Message = SaveSlots.CombatMessage };
                Say(result.Message);
                done?.Invoke(result);
                return;
            }

            if (!_saving)
            {
                StartCoroutine(SaveRoutine(kind, name, overwrite, done));
            }
            else if (kind != SaveKind.Auto)
            {
                // Z-1: a save the player asked for waits its turn (an autosave may be waiting for its picture); it is
                // never dropped without a word. An autosave asked for during another save isn't needed.
                StartCoroutine(SaveAfterTheCurrentOne(kind, name, overwrite, done));
            }
            else
            {
                done?.Invoke(new SaveResult { Message = "Autosave skipped: a save is being written." });
            }
        }

        private IEnumerator SaveAfterTheCurrentOne(SaveKind kind, string name, SaveSlotInfo overwrite, Action<SaveResult> done)
        {
            while (_saving)
            {
                yield return null;
            }

            // Through the front door again: the party may have started a fight or a conversation meanwhile.
            StartSave(kind, name, overwrite, done);
        }

        private IEnumerator SaveRoutine(SaveKind kind, string name, SaveSlotInfo overwrite, Action<SaveResult> done)
        {
            _saving = true;

            // Let menus that closed for the save disappear before the thumbnail is taken.
            yield return null;

            // P-4 fix 27: an arrival autosave waits (up to 3 s) for the loading screen to go, so its picture shows the
            // place. Only with a screen: without graphics there's no picture, and the loading screen may never finish.
            if (kind == SaveKind.Auto && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                // Z-1: wait for the card to finish fading too (the old wait ended as the fade began: a black picture),
                // then two more frames so the area itself has been drawn.
                var waitUntil = Time.unscaledTime + 6f;
                while ((Interface.HudLayout.Loading || Interface.HudLayout.LoadingCardShown) && Time.unscaledTime < waitUntil)
                {
                    yield return null;
                }

                yield return null;
                yield return null;
            }
            byte[] thumbnail = null;

            // Without graphics (batch-mode tests) frames never finish rendering, so there's no picture to take.
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                yield return new WaitForEndOfFrame();
                try
                {
                    thumbnail = Thumbnail();
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Save thumbnail failed: " + e.Message);
                }
            }

            // The game can end while the save waits for its picture (back to the menu, a test tearing down).
            if (GameSession.Party == null)
            {
                _saving = false;
                done?.Invoke(new SaveResult { Message = NothingToSave });
                yield break;
            }

            SaveResult result;
            try
            {
                var save = SaveWriter.Write(GameSession.Party, GameSession.LooseLoot, new SaveHeader(), CaptureScene(), Application.version);
                result = kind == SaveKind.Quick ? Slots.SaveQuick(save, thumbnail)
                    : kind == SaveKind.Auto ? Slots.SaveAuto(save, thumbnail)
                    : Slots.SaveManual(save, name, thumbnail, overwrite);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                result = new SaveResult { Message = "Saving failed: " + e.Message };
            }

            _saving = false;
            if (result.Saved)
            {
                MarkSaved();
            }

            if (kind == SaveKind.Auto)
            {
                Debug.Log($"Autosave ({name}): {result.Message}");

                // P-1: an autosave held back because one was made moments ago (a quick fight right after arriving) is
                // made a little later, so every fight and area change ends up saved.
                _pendingAutosave = result.Saved ? null : name;
                _nextPendingTry = Time.unscaledTime + 5f;
            }

            if (kind != SaveKind.Auto || result.Saved)
            {
                Say(result.Message);
            }

            done?.Invoke(result);
        }

        /// <summary>
        /// A small PNG of the screen. Scaled down on the CPU (averaging blocks of pixels) so the colours stay exactly as
        /// captured; a GPU blit between colour spaces washed them out.
        /// </summary>
        private static byte[] Thumbnail()
        {
            var screen = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                var source = screen.GetPixels32();
                int sw = screen.width, sh = screen.height;
                var pixels = new Color32[ThumbnailWidth * ThumbnailHeight];
                for (var y = 0; y < ThumbnailHeight; y++)
                {
                    int y0 = y * sh / ThumbnailHeight, y1 = Math.Max(y0 + 1, (y + 1) * sh / ThumbnailHeight);
                    for (var x = 0; x < ThumbnailWidth; x++)
                    {
                        int x0 = x * sw / ThumbnailWidth, x1 = Math.Max(x0 + 1, (x + 1) * sw / ThumbnailWidth);
                        int r = 0, g = 0, b = 0, n = 0;
                        for (var sy = y0; sy < y1; sy++)
                        {
                            var row = sy * sw;
                            for (var sx = x0; sx < x1; sx++)
                            {
                                var c = source[row + sx];
                                r += c.r;
                                g += c.g;
                                b += c.b;
                                n++;
                            }
                        }

                        pixels[(y * ThumbnailWidth) + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
                    }
                }

                var small = new Texture2D(ThumbnailWidth, ThumbnailHeight, TextureFormat.RGB24, false);
                small.SetPixels32(pixels);
                small.Apply();
                var png = small.EncodeToPNG();
                Destroy(small);
                return png;
            }
            finally
            {
                Destroy(screen);
            }
        }

        // ---- P-1: an autosave on walking into a new area ----

        private const string NothingToSave = "There's no game to save here.";

        private string _pendingAutosave;

        // Z-1: set when a fight is lost, until another scene (or a loaded save) replaces this one.
        private bool _defeated;
        private float _nextPendingTry;
        private string _area;
        private float _nextAreaCheck;

        private void WatchArea()
        {
            if (Time.unscaledTime < _nextAreaCheck)
            {
                return;
            }

            _nextAreaCheck = Time.unscaledTime + 1f;
            var area = CurrentArea();
            MarkVisited(area);
            if (area == null || area.Id == _area)
            {
                return;
            }

            var first = _area == null;
            _area = area.Id;
            if (!first && !GameSession.IsRestoringScene)
            {
                RequestAutosave("entered " + area.Name);
            }
        }

        /// <summary>EE-1: free travel goes only to areas the party has stood in.</summary>
        private static void MarkVisited(Crpg.Data.AreaData area)
        {
            if (area != null && GameSession.Party != null)
            {
                GameSession.Party.VisitedAreas.Add(area.Id);
            }
        }

        /// <summary>The area (data) the party's leader stands in, or null.</summary>
        private static Crpg.Data.AreaData CurrentArea()
        {
            var exploration = Crpg.Unity.Exploration.ExplorationController.Instance;
            var leader = FindAnyObjectByType<PartyController>()?.Leader;
            return exploration != null && leader != null ? exploration.AreaAt(leader.transform.position) : null;
        }

        private void Say(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return;
            }

            LastMessage = line;
            Message?.Invoke(line);
        }
    }
}
