using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Characters.Looks;
using Crpg.UI.Common;
using Crpg.Unity.Characters;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Creation.Appearance
{
    /// <summary>
    /// HH-12 (appearance step), HH-10, HH-11: the character generator. Body type, face and body sliders by group,
    /// skin, hair and eye colors, hair, beard, brows, marks and age, all inside the chosen ancestry's ranges (data),
    /// with Randomise (all or one group), Undo, saved presets, turn/zoom/face close-up on the lit preview figure and a
    /// portrait taken under the portrait lights. Used by character creation and by the mirror (<see cref="Render"/>
    /// needs only somewhere to draw, the look's holder and a way to redraw).
    /// </summary>
    public static class AppearanceGeneratorView
    {
        /// <summary>Slider moves closer together than this (seconds) are one drag: one Undo takes back all of it.</summary>
        private const float DragGap = 0.6f;

        /// <summary>The preview is rebuilt at most this often during a drag (milliseconds).</summary>
        private const int PreviewEveryMs = 90;

        private static readonly ConditionalWeakTable<BuildAppearanceData, State> States = new ConditionalWeakTable<BuildAppearanceData, State>();

        private static readonly Dictionary<string, string> GroupTitles = new Dictionary<string, string>
        {
            ["head"] = "Head",
            ["eyes"] = "Eyes",
            ["nose"] = "Nose",
            ["mouth"] = "Mouth",
            ["jaw"] = "Jaw and cheeks",
            ["ears"] = "Ears",
            ["body"] = "Body",
        };

        /// <summary>The folder the player's saved looks go in (beside the options, so -saveRoot moves it too).</summary>
        public static string PresetFolder => System.IO.Path.Combine(Crpg.Game.Saves.DataFolder.Persistent(Application.persistentDataPath), "Looks");

        /// <summary>
        /// The hook for <see cref="CreationView"/>'s appearance step: draws the generator for the draft and returns
        /// true, or returns false (and draws nothing) when this computer can't build generated bodies or the ancestry
        /// has no appearance profile, so the older stand-in choices are drawn instead.
        /// </summary>
        public static bool Render(VisualElement options, CharacterDraft draft, ContentRegistry registry, Action<Action> change)
        {
            if (draft == null || !GeneratedBodies.Ready || !GeneratedBodies.Book.HasProfile(draft.AncestryId))
            {
                return false;
            }

            // A ready-made model body would win over the look in play; the generator replaces that choice.
            if (draft.HasModelBody)
            {
                draft.SetBody(HeroBodies.DefaultPreset);
            }

            Render(options, draft.Appearance, draft.AncestryId, change, portrait => draft.Portrait = portrait);
            return true;
        }

        /// <summary>
        /// Draws the generator for a look held by <paramref name="appearance"/> (made or refitted for the ancestry
        /// first). <paramref name="usePortrait"/> is called with a portrait ID when the player keeps the portrait; null
        /// hides that button. <paramref name="preview"/> shows the look somewhere else than the scene's preview figure
        /// (the mirror shows its portrait); the turn and close-up buttons only come with the scene's figure.
        /// </summary>
        public static void Render(VisualElement options, BuildAppearanceData appearance, string ancestryId, Action<Action> change, Action<string> usePortrait, Action<BuildAppearanceData> preview = null)
        {
            var show = preview ?? Preview;
            var book = GeneratedBodies.Book;
            var profile = book.ProfileFor(ancestryId);
            var state = States.GetValue(appearance, _ => new State());
            if (appearance.Look == null)
            {
                appearance.Look = LookGenerator.Complete(book, LookGenerator.Default(book, ancestryId, Environment.TickCount & 0x7fffffff));
            }
            else if (LookGenerator.Fit(book, appearance.Look, ancestryId) || appearance.Look.Sliders.Count < book.Sliders.Count)
            {
                appearance.Look = LookGenerator.Complete(book, appearance.Look);
            }

            var look = appearance.Look;
            var body = profile.BodyType(look.BodyType) ?? profile.BodyTypes[0];
            var root = new VisualElement();
            root.AddToClassList("look-generator");
            options.Add(root);
            var stage = preview == null ? Stage() : null;
            root.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                if (stage != null)
                {
                    stage.enabled = false;
                }
            });

            if (stage != null)
            {
                // QA H-4: the face view frames the head in the free gap between the panels, never under the sliders.
                root.RegisterCallback<GeometryChangedEvent>(_ => FitStage(stage, options));
            }

            void Edit(Action edit) => change(() =>
            {
                state.History.Push(look);
                edit();
            });

            // ---- tools ----
            var tools = UiKit.Row(
                UiKit.Button("Randomise", () => Edit(() => LookGenerator.Randomise(book, look, state.Random)), "crpg-button--primary"),
                UiKit.Button("Undo", () => change(() => Undo(appearance, state)), state.History.CanUndo ? "crpg-button" : "crpg-button--quiet"));
            if (stage != null)
            {
                tools.Add(UiKit.Button("◀ Turn", () => stage.Turn(-30f)));
                tools.Add(UiKit.Button("Turn ▶", () => stage.Turn(30f)));
                tools.Add(UiKit.Button(stage.Zoom > 0.5f ? "Whole figure" : "Face", () => change(() => stage.Zoom = stage.Zoom > 0.5f ? 0f : 1f)));
            }

            root.Add(tools);

            // ---- body type ----
            root.Add(UiKit.Section("Body type"));
            var bodies = UiKit.Box("choice-grid");
            foreach (var type in profile.BodyTypes)
            {
                var id = type.Id;
                var button = UiKit.Button(type.Name, () => Edit(() =>
                {
                    look.BodyType = id;
                    LookGenerator.Fit(book, look, ancestryId);
                    CopyFull(book, look);
                }), "choice");
                button.EnableInClassList("choice--selected", body.Id == id);
                bodies.Add(button);
            }

            root.Add(bodies);

            // ---- sliders by group ----
            foreach (var group in LookData.SliderGroups)
            {
                var sliders = book.SlidersIn(group).ToList();
                if (sliders.Count == 0)
                {
                    continue;
                }

                var g = group;
                root.Add(UiKit.Row(
                    UiKit.Section(GroupTitles.TryGetValue(group, out var title) ? title : group),
                    UiKit.Button("Randomise", () => Edit(() => LookGenerator.Randomise(book, look, state.Random, g)), "crpg-button--quiet")));
                foreach (var slider in sliders)
                {
                    root.Add(SliderFor(book, profile, slider, appearance, state, show));
                }
            }

            // ---- colors ----
            root.Add(UiKit.Row(UiKit.Section("Colors"), UiKit.Button("Randomise", () => Edit(() => LookGenerator.Randomise(book, look, state.Random, LookGenerator.ColorsGroup)), "crpg-button--quiet")));
            AddSwatches(root, profile.SkinLabel ?? "Skin", profile.SkinTones, () => look.Skin, v => Edit(() => look.Skin = v));
            AddSwatches(root, "Hair", profile.HairColors, () => look.HairColor, v => Edit(() => look.HairColor = v));
            AddSwatches(root, "Eyes", profile.EyeColors, () => look.EyeColor, v => Edit(() => look.EyeColor = v));

            // ---- hair, beard, brows ----
            root.Add(UiKit.Row(UiKit.Section("Hair and brows"), UiKit.Button("Randomise", () => Edit(() => LookGenerator.Randomise(book, look, state.Random, LookGenerator.HairGroup)), "crpg-button--quiet")));
            AddPieces(root, "Hairstyle", book.Options(profile, LookData.Hair, body.Id), "Bald", () => look.Hair, v => Edit(() => look.Hair = v));
            AddPieces(root, "Beard", book.Options(profile, LookData.Beard, body.Id), "Clean-shaven", () => look.Beard, v => Edit(() => look.Beard = v));
            AddPieces(root, "Brows", book.Options(profile, LookData.Brows, body.Id), "None", () => look.Brows, v => Edit(() => look.Brows = v));

            // ---- marks and age ----
            var marks = book.Options(profile, LookData.Mark, body.Id);
            if (marks.Count > 0)
            {
                root.Add(UiKit.Row(UiKit.Section("Scars, freckles and markings"), UiKit.Button("Randomise", () => Edit(() => LookGenerator.Randomise(book, look, state.Random, LookGenerator.MarksGroup)), "crpg-button--quiet")));
                var grid = UiKit.Box("choice-grid");
                foreach (var mark in marks)
                {
                    var m = mark;
                    var on = look.Marks.Contains(m.Id);
                    var button = UiKit.Button(m.Name, () => Edit(() => ToggleMark(book, look, m)), "choice");
                    button.EnableInClassList("choice--selected", on);
                    grid.Add(button);
                }

                root.Add(grid);
            }

            var ages = book.Options(profile, LookData.Age, body.Id);
            AddPieces(root, "Age", ages, null, () => look.Age, v => Edit(() => look.Age = v));

            // ---- presets ----
            root.Add(UiKit.Section("Saved looks"));
            var presets = new LookPresets(PresetFolder);
            var name = new TextField { value = state.PresetName ?? string.Empty };
            name.AddToClassList("wide-field");
            name.RegisterValueChangedCallback(e => state.PresetName = e.newValue);
            root.Add(UiKit.Row(name, UiKit.Button("Save look", () => change(() =>
            {
                presets.Save(string.IsNullOrWhiteSpace(state.PresetName) ? DefaultPresetName(ancestryId) : state.PresetName, look);
            }))));
            var saved = UiKit.Box("choice-grid");
            foreach (var preset in presets.Names())
            {
                var p = preset;
                saved.Add(UiKit.Button(p, () => Edit(() =>
                {
                    var loaded = presets.Load(p);
                    if (loaded != null)
                    {
                        // A look saved for another ancestry starts from this ancestry's default (same seed and body type).
                        LookGenerator.Fit(book, loaded, ancestryId);
                        LookGenerator.CopyFrom(LookGenerator.Complete(book, loaded), look);
                    }
                }), "choice"));
            }

            root.Add(saved);

            // ---- portrait ----
            if (usePortrait != null)
            {
                root.Add(UiKit.Section("Portrait"));
                var shot = AppearancePortraits.Get(CreationCatalog.AppearancePortraits[0].Id, appearance);
                if (shot != null)
                {
                    var image = new Image { image = shot };
                    image.AddToClassList("portrait-large");
                    root.Add(image);
                }

                root.Add(UiKit.Button("Use this portrait", () => change(() => usePortrait(CreationCatalog.AppearancePortraits[0].Id))));
            }

            // ---- what the figure can't show yet (developer switch: building notes, not player text) ----
            if (DeveloperMode.IsOn && profile.NotYetShown.Count > 0)
            {
                root.Add(UiKit.Label("Not on the figure yet: " + string.Join(", ", profile.NotYetShown), "muted"));
            }

            show(appearance);
        }

        /// <summary>Takes back the last change; false when there is nothing to undo.</summary>
        public static bool Undo(BuildAppearanceData appearance, State state)
        {
            var before = state.History.Undo();
            if (before == null || appearance.Look == null)
            {
                return false;
            }

            LookGenerator.CopyFrom(before, appearance.Look);
            return true;
        }

        private static VisualElement SliderFor(LookBook book, AppearanceProfileData profile, LookData slider, BuildAppearanceData appearance, State state, Action<BuildAppearanceData> show)
        {
            var range = book.Range(profile, slider);
            var look = appearance.Look;
            var value = look.Sliders.TryGetValue(slider.Id, out var v) ? v : range.Default;
            var control = new Slider(slider.Name, range.Min, range.Max) { value = value };
            control.AddToClassList("look-slider");
            control.RegisterValueChangedCallback(e =>
            {
                var now = Time.realtimeSinceStartup;
                if (now - state.LastSlide > DragGap)
                {
                    state.History.Push(look);
                }

                state.LastSlide = now;
                look.Sliders[slider.Id] = Mathf.Clamp(e.newValue, range.Min, range.Max);
                SchedulePreview(control, appearance, state, show);
            });
            return control;
        }

        private static void SchedulePreview(VisualElement element, BuildAppearanceData appearance, State state, Action<BuildAppearanceData> show)
        {
            if (state.PreviewQueued)
            {
                return;
            }

            state.PreviewQueued = true;
            element.schedule.Execute(() =>
            {
                state.PreviewQueued = false;
                show(appearance);
            }).StartingIn(PreviewEveryMs);
        }

        /// <summary>Shows the look on the scene's preview figure (the creation screen's, or the mirror's).</summary>
        public static void Preview(BuildAppearanceData appearance)
        {
            var figure = UnityEngine.Object.FindAnyObjectByType<AppearanceView>();
            if (figure != null)
            {
                figure.Apply(appearance);
            }
        }

        private static LookStage Stage()
        {
            var figure = UnityEngine.Object.FindAnyObjectByType<AppearanceView>();
            return figure != null ? LookStage.On(figure.gameObject) : null;
        }

        /// <summary>QA H-4: tells the stage where on screen the creation page leaves the figure uncovered.</summary>
        private static void FitStage(LookStage stage, VisualElement options)
        {
            var area = options.parent?.Q(className: "stage");
            var screen = options.panel?.visualTree;
            var viewport = area != null && screen != null ? Viewport(area.worldBound, screen.worldBound) : null;
            if (viewport.HasValue)
            {
                stage.ScreenArea = viewport.Value;
            }
        }

        /// <summary>
        /// A panel rectangle as viewport coordinates (0 to 1, from the bottom left, as cameras use), or null before the
        /// panel has a size.
        /// </summary>
        public static Rect? Viewport(Rect area, Rect screen)
        {
            if (screen.width < 1f || screen.height < 1f || area.width < 1f || area.height < 1f || float.IsNaN(area.width))
            {
                return null;
            }

            return new Rect((area.xMin - screen.xMin) / screen.width, 1f - ((area.yMax - screen.yMin) / screen.height), area.width / screen.width, area.height / screen.height);
        }

        private static void AddSwatches(VisualElement root, string title, List<SwatchData> palette, Func<string> current, Action<string> choose)
        {
            if (palette == null || palette.Count == 0)
            {
                return;
            }

            root.Add(UiKit.Label(title, "option-facts"));
            var row = UiKit.Box("choice-grid");
            foreach (var swatch in palette)
            {
                var hex = swatch.Color;
                var button = UiKit.Swatch(hex, string.Equals(current(), hex, StringComparison.OrdinalIgnoreCase), () => choose(hex));
                var name = swatch.Name;
                UiKit.Tip(button, () => name); // QB-13: tooltip only shows in the Editor
                row.Add(button);
            }

            root.Add(row);
        }

        private static void AddPieces(VisualElement root, string title, IReadOnlyList<LookData> pieces, string noneLabel, Func<string> current, Action<string> choose)
        {
            if (pieces.Count == 0)
            {
                return;
            }

            root.Add(UiKit.Label(title, "option-facts"));
            var grid = UiKit.Box("choice-grid");
            if (noneLabel != null)
            {
                var none = UiKit.Button(noneLabel, () => choose(AppearanceLookData.None), "choice");
                none.EnableInClassList("choice--selected", current() == AppearanceLookData.None);
                grid.Add(none);
            }

            foreach (var piece in pieces)
            {
                var id = piece.Id;
                var button = UiKit.Button(piece.Name, () => choose(id), "choice");
                button.EnableInClassList("choice--selected", current() == id);
                grid.Add(button);
            }

            root.Add(grid);
        }

        /// <summary>Turns a mark on or off; a scar or freckles replaces the other face mark, and inks are capped.</summary>
        private static void ToggleMark(LookBook book, AppearanceLookData look, LookData mark)
        {
            if (look.Marks.Remove(mark.Id))
            {
                return;
            }

            if (LookGenerator.IsFaceMark(mark))
            {
                look.Marks.RemoveAll(id => LookGenerator.IsFaceMark(book.Look(id)));
            }
            else
            {
                var inks = look.Marks.Where(id => !LookGenerator.IsFaceMark(book.Look(id))).ToList();
                if (inks.Count >= LookGenerator.MaxInks)
                {
                    look.Marks.Remove(inks[0]);
                }
            }

            look.Marks.Add(mark.Id);
        }

        private static void CopyFull(LookBook book, AppearanceLookData look) => LookGenerator.CopyFrom(LookGenerator.Complete(book, look), look);

        private static string DefaultPresetName(string ancestryId) =>
            (ancestryId ?? "look").Replace("ancestry.", string.Empty) + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm");

        /// <summary>One look's generator state: its Undo history, its dice and the preset name being typed.</summary>
        public sealed class State
        {
            public LookHistory History { get; } = new LookHistory();

            public System.Random Random { get; } = new System.Random();

            public string PresetName { get; set; }

            public float LastSlide { get; set; } = -10f;

            public bool PreviewQueued { get; set; }
        }
    }
}
