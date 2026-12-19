using System;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Settings;
using Crpg.UI.Common;
using Crpg.Unity.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Menu
{
    /// <summary>
    /// B-8: the Options screen (Esc menu and main menu): Graphics, Audio, Controls and Gameplay tabs. Every change
    /// applies at once and is saved to the player's options file, outside the save files.
    /// </summary>
    public sealed class OptionsView
    {
        public enum Tab
        {
            Graphics,
            Audio,
            Controls,
            Gameplay,
        }

        private readonly VisualElement _panel;
        private readonly Action _back;
        private readonly Func<PartyStateAccess> _party;
        private Tab _tab = Tab.Graphics;
        private string _rebinding;

        /// <param name="party">The game in progress, so difficulty changes it too; null on the main menu.</param>
        public OptionsView(VisualElement parent, Action back, Func<PartyStateAccess> party = null)
        {
            _back = back;
            _party = party;
            _panel = UiFrame.Apply(UiKit.Box("options-screen"), UiFrame.Wood); // QB-8
            parent.Add(_panel);
            Draw();
        }

        public VisualElement Panel => _panel;

        public Tab Current => _tab;

        private static PlayerOptions Options => OptionsService.Current;

        public void ShowTab(Tab tab)
        {
            _tab = tab;
            Draw();
        }

        public void Close() => _panel.RemoveFromHierarchy();

        private void Draw()
        {
            _panel.Clear();
            _panel.Add(UiFrame.AsTitle(UiKit.Label("Options", "screen-title")));
            var tabs = UiKit.Box("journal-tabs");
            foreach (Tab tab in Enum.GetValues(typeof(Tab)))
            {
                var button = UiKit.Button(tab.ToString(), () => ShowTab(tab), "journal-tab");
                button.EnableInClassList("journal-tab--selected", tab == _tab);
                tabs.Add(button);
            }

            _panel.Add(tabs);
            var body = UiKit.Box("options-body");
            _panel.Add(body);
            switch (_tab)
            {
                case Tab.Graphics: DrawGraphics(body); break;
                case Tab.Audio: DrawAudio(body); break;
                case Tab.Controls: DrawControls(body); break;
                default: DrawGameplay(body); break;
            }

            _panel.Add(UiKit.Button("Back", _back, "menu-button"));
        }

        // ---- Graphics ----

        private void DrawGraphics(VisualElement body)
        {
            var g = Options.Graphics;
            var sizes = OptionsService.Resolutions();
            var labels = new[] { "Screen's own" }.Concat(sizes.Select(r => $"{r.Width} × {r.Height}")).ToList();
            var chosen = g.Width <= 0 ? 0 : Math.Max(0, Array.FindIndex(sizes, r => r.Width == g.Width && r.Height == g.Height) + 1);
            body.Add(Choice("Resolution", labels, chosen, i =>
            {
                g.Width = i == 0 ? 0 : sizes[i - 1].Width;
                g.Height = i == 0 ? 0 : sizes[i - 1].Height;
                ChangedGraphics();
            }));

            var modes = new System.Collections.Generic.List<string> { "Fullscreen", "Borderless window", "Windowed" };
            body.Add(Choice("Display", modes, Math.Max(0, GraphicsOptionsData.Modes.ToList().IndexOf(g.Mode)), i =>
            {
                g.Mode = GraphicsOptionsData.Modes[i];
                ChangedGraphics();
            }));

            // V-5: Low / Medium / High (GraphicsQuality), each with a line on what it gives up.
            var levels = Crpg.Unity.Settings.GraphicsQuality.Levels;
            var quality = Choice("Quality", levels.Select(Crpg.Unity.Settings.GraphicsQuality.Label).ToList(), Math.Max(0, Array.IndexOf(levels, g.QualityLevel)), i =>
            {
                g.QualityLevel = levels[i];
                ChangedGraphics();
            });
            body.Add(quality);
            body.Add(UiKit.Label(Crpg.Unity.Settings.GraphicsQuality.Description(g.QualityLevel), "muted"));

            body.Add(Check("Vertical sync", g.VSync, on =>
            {
                g.VSync = on;
                ChangedGraphics();
            }));

            var caps = GraphicsOptionsData.FrameCaps.Select(c => c == 0 ? "No limit" : c + " fps").ToList();
            var cap = Choice("Frame cap (vsync off)", caps, Math.Max(0, GraphicsOptionsData.FrameCaps.ToList().IndexOf(g.FrameCap)), i =>
            {
                g.FrameCap = GraphicsOptionsData.FrameCaps[i];
                ChangedGraphics();
            });
            cap.SetEnabled(!g.VSync);
            body.Add(cap);

            // U-3 (owner): an exposure offset on top of each scene's grade; 0 is the game as designed.
            var brightness = new Slider("Brightness", GraphicsOptionsData.MinBrightness, GraphicsOptionsData.MaxBrightness) { value = g.Brightness };
            brightness.AddToClassList("options-slider");
            var shown = UiKit.Label(BrightnessText(g.Brightness), "options-value");
            brightness.RegisterValueChangedCallback(e =>
            {
                g.Brightness = Mathf.Round(e.newValue * 20f) / 20f;
                shown.text = BrightnessText(g.Brightness);
                OptionsService.ApplyBrightness();
            });
            brightness.RegisterCallback<PointerCaptureOutEvent>(_ => OptionsService.Save());
            brightness.RegisterCallback<FocusOutEvent>(_ => OptionsService.Save());
            body.Add(UiKit.Row(brightness, shown));

            // X-5 (V-3): the size of the interface. It changes when the slider is let go (not while it moves, or the
            // slider would slide away under the pointer).
            var uiScale = new Slider("UI scale", GraphicsOptionsData.MinUiScale, GraphicsOptionsData.MaxUiScale) { value = g.UiScale };
            uiScale.AddToClassList("options-slider");
            var scaleShown = UiKit.Label(Mathf.RoundToInt(g.UiScale * 100f) + "%", "options-value");
            uiScale.RegisterValueChangedCallback(e =>
            {
                g.UiScale = Mathf.Round(e.newValue * 20f) / 20f;
                scaleShown.text = Mathf.RoundToInt(g.UiScale * 100f) + "%";
            });
            void CommitScale()
            {
                OptionsService.Save();
                Crpg.Unity.Settings.UiScaling.Apply(g.UiScale);
            }

            uiScale.RegisterCallback<PointerCaptureOutEvent>(_ => CommitScale());
            uiScale.RegisterCallback<FocusOutEvent>(_ => CommitScale());
            body.Add(UiKit.Row(uiScale, scaleShown));
            if (Application.isEditor)
            {
                body.Add(UiKit.Label("In the editor, resolution and display mode take effect in a built game.", "muted"));
            }
        }

        private void ChangedGraphics()
        {
            OptionsService.ApplyGraphics();
            OptionsService.Save();
            Draw();
        }

        // ---- Audio ----

        public const string VoicedLinesLabel = "Voiced lines (experimental)";

        private void DrawAudio(VisualElement body)
        {
            var a = Options.Audio;
            body.Add(Volume("Master", a.Master, v => a.Master = v));
            body.Add(Volume("Music", a.Music, v => a.Music = v));
            body.Add(Volume("Effects", a.Effects, v => a.Effects = v));
            body.Add(Volume("Voice", a.Voice, v => a.Voice = v));
            body.Add(Volume("Ambient", a.Ambient, v => a.Ambient = v));
            // BB-3: the voice test. Off unless the player turns it on; only a handful of lines have a voice.
            body.Add(Check(VoicedLinesLabel, a.VoicedLines, v =>
            {
                a.VoicedLines = v;
                if (!v)
                {
                    Crpg.Unity.Audio.AudioDirector.StopVoice();
                }

                OptionsService.Save();
            }));
            body.Add(UiKit.Label("A test of computer-made voices on five lines. Everything else stays unvoiced.", "muted"));
            if (AudioVolumes.Mixer == null)
            {
                body.Add(UiKit.Label("There's no game audio yet; these settings are kept for when there is.", "muted"));
            }
        }

        private VisualElement Volume(string name, float value, Action<float> set)
        {
            var slider = new Slider(name, 0f, 1f) { value = value };
            slider.AddToClassList("options-slider");
            var percent = UiKit.Label(Percent(value), "options-value");
            slider.RegisterValueChangedCallback(e =>
            {
                set(e.newValue);
                percent.text = Percent(e.newValue);
                AudioVolumes.Apply(Options.Audio);
            });

            // Saving on every drag step would write the file dozens of times; save when the pointer lets go.
            slider.RegisterCallback<PointerCaptureOutEvent>(_ => OptionsService.Save());
            slider.RegisterCallback<FocusOutEvent>(_ => OptionsService.Save());
            return UiKit.Row(slider, percent);
        }

        private static string BrightnessText(float v) => Mathf.Approximately(v, 0f) ? "Default" : (v > 0f ? "+" : "") + v.ToString("0.00");

        private static string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";

        // ---- Controls ----

        private void DrawControls(VisualElement body)
        {
            body.Add(UiKit.Label("Click a key to change it, then press the new key (Esc cancels).", "muted"));
            var list = new ScrollView(ScrollViewMode.Vertical);
            list.AddToClassList("options-key-list");
            body.Add(list);
            foreach (var action in GameInput.Rebindable.ToList())
            {
                var waiting = _rebinding == action.name;
                var key = UiKit.Button(waiting ? "Press a key…" : GameInput.Keys(action), () => StartRebind(action), "options-key");
                key.SetEnabled(_rebinding == null || waiting);
                list.Add(UiKit.Row(UiKit.Label(action.name, "options-label"), key, UiKit.Label(Crpg.Game.Settings.ControlsGuide.Describe(action.name), "muted", "controls-does")));
            }

            // PT-3 (playtest #8): the mouse and the fixed keys too, so this is the whole list of controls in one place.
            foreach (var group in GameInput.ControlsList().Where(l => l.Group != Crpg.Game.Settings.ControlsGuide.KeysGroup).GroupBy(l => l.Group))
            {
                // QB-8 (PT-3's controls screen): each group headed in the title serif over a brass rule.
                list.Add(UiFrame.AsTitle(UiKit.Label(group.Key, "controls-group")));
                list.Add(UiFrame.NewRule());
                foreach (var line in group)
                {
                    list.Add(UiKit.Row(UiKit.Label(line.Input, "options-label", "controls-input"), UiKit.Label(line.Does, "controls-does")));
                }
            }

            body.Add(UiKit.Button("Reset to defaults", () =>
            {
                GameInput.ResetToDefaults();
                OptionsService.Save();
                Draw();
            }, "menu-button"));
        }

        private void StartRebind(UnityEngine.InputSystem.InputAction action)
        {
            if (_rebinding != null)
            {
                return;
            }

            _rebinding = action.name;
            Draw();
            GameInput.Rebind(action, () =>
            {
                _rebinding = null;
                OptionsService.Save();
                Draw();
            });
        }

        // ---- Gameplay ----

        private void DrawGameplay(VisualElement body)
        {
            var p = Options.Gameplay;
            var game = _party?.Invoke();
            var difficulties = new[] { Difficulty.Story, Difficulty.Normal, Difficulty.Hard };
            var current = game != null ? game.Difficulty : p.Difficulty;
            body.Add(Choice(game != null ? "Difficulty (this game)" : "Difficulty (new games)", difficulties.Select(d => d.ToString()).ToList(),
                Array.IndexOf(difficulties, current), i =>
                {
                    p.Difficulty = difficulties[i];
                    game?.SetDifficulty(difficulties[i]);
                    ChangedGameplay();
                }));
            body.Add(UiKit.Label(GameMenuView.DifficultyText(current), "muted"));

            body.Add(Check("Ask before using hero points (new characters)", p.HeroPointPrompts, on => { p.HeroPointPrompts = on; ChangedGameplay(); }));
            body.Add(Check("Offer a hero point reroll after a plain success", p.HeroPointRerollOnSuccess, on => { p.HeroPointRerollOnSuccess = on; ChangedGameplay(); }));

            var paces = GameplayOptionsData.Paces;
            var pace = Math.Max(0, paces.ToList().FindIndex(x => Math.Abs(x.Pace - p.EnemyTurnPace) < 0.01f));
            body.Add(Choice("Enemy turn speed", paces.Select(x => x.Name).ToList(), pace, i => { p.EnemyTurnPace = paces[i].Pace; ChangedGameplay(); }));

            body.Add(Check("Confirm moves with a second click", p.ConfirmMoves, on => { p.ConfirmMoves = on; ChangedGameplay(); }));
            body.Add(Check("Open each new roll's breakdown in the combat log", p.ShowRollBreakdowns, on => { p.ShowRollBreakdowns = on; ChangedGameplay(); }));
            body.Add(Check("Autosave", p.Autosave, on => { p.Autosave = on; ChangedGameplay(); }));
            body.Add(Check("Tutorial hints", p.Hints, on => { p.Hints = on; ChangedGameplay(); }));
            body.Add(Check("Camera shake on critical hits", p.CameraShake, on => { p.CameraShake = on; ChangedGameplay(); }));

            // BB-6: the followed objective on the compass and at the screen edge.
            body.Add(Check("Objective markers", p.ObjectiveMarkers, on => { p.ObjectiveMarkers = on; ChangedGameplay(); }));
            body.Add(Check("Weather", p.Weather, on => { p.Weather = on; ChangedGameplay(); }));

            body.Add(UiKit.Button("Show all hints again", () => { OptionsService.Hints.Reset(); OptionsService.Save(); Draw(); }, "menu-button"));
        }

        private void ChangedGameplay()
        {
            GameplayOptions.Apply(Options.Gameplay);
            OptionsService.Save();
            Draw();
        }

        // ---- Building blocks ----

        private static VisualElement Choice(string label, System.Collections.Generic.List<string> choices, int index, Action<int> chosen)
        {
            var field = new DropdownField(label, choices, Mathf.Clamp(index, 0, choices.Count - 1));
            field.AddToClassList("options-choice");
            field.RegisterValueChangedCallback(_ => chosen(field.index));
            return field;
        }

        private static VisualElement Check(string label, bool value, Action<bool> changed)
        {
            var toggle = new Toggle(label) { value = value };
            toggle.AddToClassList("options-toggle");
            toggle.RegisterValueChangedCallback(e => changed(e.newValue));
            return toggle;
        }
    }

    /// <summary>What the Options screen needs from a game in progress (its difficulty).</summary>
    public sealed class PartyStateAccess
    {
        public PartyStateAccess(Func<Difficulty> get, Action<Difficulty> set)
        {
            _get = get;
            _set = set;
        }

        private readonly Func<Difficulty> _get;
        private readonly Action<Difficulty> _set;

        public Difficulty Difficulty => _get();

        public void SetDifficulty(Difficulty difficulty) => _set(difficulty);
    }
}
