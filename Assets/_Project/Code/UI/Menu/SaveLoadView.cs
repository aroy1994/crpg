using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Game.Saves;
using Crpg.UI.Common;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Menu
{
    public enum SaveLoadMode
    {
        Save,
        Load,
    }

    /// <summary>
    /// The Save and Load screens (SV-2), used from the Esc menu and the main menu: every save with its thumbnail,
    /// name, location, party level, date and play time; autosaves and the quicksave labelled. Save mode adds a name
    /// field and Overwrite; both modes can delete, after a confirmation.
    /// </summary>
    public sealed class SaveLoadView
    {
        private readonly VisualElement _root;
        private readonly SaveLoadMode _mode;
        private readonly Action _close;
        private readonly List<Texture2D> _thumbnails = new List<Texture2D>();
        private readonly VisualElement _list;
        private readonly Label _status;
        private TextField _name;

        public SaveLoadView(VisualElement parent, SaveLoadMode mode, Action close)
        {
            _mode = mode;
            _close = close;
            _root = UiFrame.Apply(UiKit.Box("save-screen"), UiFrame.Wood); // QB-8
            var header = UiFrame.AsHeader(UiKit.Box("creation-header"));
            header.Add(UiFrame.AsTitle(UiKit.Label(mode == SaveLoadMode.Save ? "Save Game" : "Load Game", "screen-title")));
            header.Add(UiKit.Button("Back", Close, "crpg-button--quiet"));
            _root.Add(header);

            if (mode == SaveLoadMode.Save)
            {
                _name = new TextField("Name") { value = string.Empty };
                _name.AddToClassList("wide-field");
                // Z-4 (R5-26): the box selected "everything" a moment after it got the focus, which by then was the
                // first letter typed; the second letter replaced it. Nothing to select in an empty box anyway.
                _name.selectAllOnFocus = false;
                _name.selectAllOnMouseUp = false;
                // P-4 fix 27: a hint for an empty name, and Esc in the box closes the screen (the box would keep it).
                _name.textEdition.placeholder = "Leave empty for the place and time";
                _name.RegisterCallback<KeyDownEvent>(e =>
                {
                    if (e.keyCode == KeyCode.Escape)
                    {
                        e.StopPropagation();
                        _name.Blur();
                        Close();
                    }
                    else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                    {
                        e.StopPropagation();
                        Save(null);
                    }
                }, TrickleDown.TrickleDown);
                var row = UiKit.Row(_name, UiKit.Button("Save as new", () => Save(null), "crpg-button--primary"));
                row.AddToClassList("save-new-row");
                _root.Add(row);
            }

            _status = UiKit.Label(string.Empty, "muted");
            _root.Add(_status);
            var scroll = new ScrollView();
            scroll.AddToClassList("save-list");
            _list = scroll.contentContainer;
            _root.Add(scroll);
            parent.Add(_root);
            Refresh();
        }

        public VisualElement Root => _root;

        /// <summary>Rows on screen, newest first (tests read these).</summary>
        public IReadOnlyList<SaveSlotInfo> Slots { get; private set; } = new List<SaveSlotInfo>();

        public void Refresh()
        {
            FreeThumbnails();
            _list.Clear();
            Slots = SaveService.Instance.Slots.List();
            if (_mode == SaveLoadMode.Save && SaveService.Instance.InCombat)
            {
                _status.text = SaveSlots.CombatMessage;
            }

            if (Slots.Count == 0)
            {
                _list.Add(UiKit.Label("No saves yet.", "muted"));
            }

            foreach (var slot in Slots)
            {
                _list.Add(Row(slot));
            }
        }

        public void Close()
        {
            FreeThumbnails();
            _root.RemoveFromHierarchy();
            _close?.Invoke();
        }

        private VisualElement Row(SaveSlotInfo slot)
        {
            var row = UiKit.Box("save-row");
            var image = new Image { scaleMode = ScaleMode.ScaleAndCrop };
            image.AddToClassList("save-thumbnail");
            var texture = LoadThumbnail(slot.ThumbnailPath);
            if (texture != null)
            {
                image.image = texture;
            }

            row.Add(image);
            var text = UiKit.Box("save-text");
            var title = UiKit.Row(UiKit.Label(slot.Label, "save-name"));
            if (slot.Kind != SaveKind.Manual)
            {
                title.Add(UiKit.Label(slot.Kind == SaveKind.Auto ? "Autosave" : "Quicksave", "save-badge"));
            }

            text.Add(title);
            if (slot.Problem != null)
            {
                text.Add(UiKit.Label(slot.Problem, "bad"));
            }
            else
            {
                var h = slot.Header;
                text.Add(UiKit.Label($"{h.Location ?? "Unknown place"} · Party level {h.PartyLevel}", "muted"));
                text.Add(UiKit.Label($"{h.SavedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm} · Played {PlayTime(h.PlaySeconds)}", "muted"));
            }

            row.Add(text);
            var buttons = UiKit.Box("save-buttons");
            if (_mode == SaveLoadMode.Load)
            {
                var load = UiKit.Button("Load", () => Load(slot), "crpg-button--primary");
                load.SetEnabled(slot.Problem == null);
                buttons.Add(load);
            }
            else if (slot.Kind == SaveKind.Manual && slot.Problem == null)
            {
                buttons.Add(UiKit.Button("Overwrite", () => Confirm(row, $"Overwrite \"{slot.Label}\"?", "Overwrite", () => Save(slot))));
            }

            buttons.Add(UiKit.Button("Delete", () => Confirm(row, $"Delete \"{slot.Label}\"? This can't be undone.", "Delete", () =>
            {
                SaveService.Instance.Slots.Delete(slot);
                Refresh();
            }), "crpg-button--quiet"));
            row.Add(buttons);
            return row;
        }

        /// <summary>P-4 fix 27: play time in words ("1 h 05 min", "12 min"), so it can't be read as a clock time.</summary>
        public static string PlayTime(double seconds)
        {
            var span = TimeSpan.FromSeconds(Math.Max(0, seconds));
            return span.TotalHours >= 1 ? $"{(int)span.TotalHours} h {span.Minutes:00} min" : $"{Math.Max(1, span.Minutes)} min";
        }

        private void Confirm(VisualElement row, string question, string action, Action yes)
        {
            var bar = UiKit.Box("confirm-bar");
            bar.Add(UiKit.Label(question, "sheet-line"));
            bar.Add(UiKit.Button(action, () =>
            {
                bar.RemoveFromHierarchy();
                yes();
            }, "crpg-button--primary"));
            bar.Add(UiKit.Button("Cancel", () => bar.RemoveFromHierarchy(), "crpg-button--quiet"));
            row.parent.Insert(row.parent.IndexOf(row) + 1, bar);
        }

        private void Save(SaveSlotInfo overwrite)
        {
            var name = overwrite != null && string.IsNullOrWhiteSpace(_name?.value) ? overwrite.Label : _name?.value;
            _status.text = "Saving…";

            // The menus hide for a moment so the thumbnail shows the game, not this screen.
            var panel = _root.parent;
            while (panel != null && panel.parent != null && !panel.ClassListContains("game-menu"))
            {
                panel = panel.parent;
            }

            if (panel != null)
            {
                panel.style.visibility = Visibility.Hidden;
            }

            SaveService.Instance.SaveManual(name, overwrite, result =>
            {
                if (panel != null)
                {
                    panel.style.visibility = Visibility.Visible;
                }

                _status.text = result.Message;
                if (result.Saved && _name != null)
                {
                    _name.value = string.Empty;
                }

                Refresh();
            });
        }

        private void Load(SaveSlotInfo slot)
        {
            var problem = SaveService.Instance.Load(slot);
            _status.text = problem ?? "Loading…";
        }

        private Texture2D LoadThumbnail(string path)
        {
            if (path == null || !File.Exists(path))
            {
                return null;
            }

            var texture = new Texture2D(2, 2);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                UnityEngine.Object.Destroy(texture);
                return null;
            }

            _thumbnails.Add(texture);
            return texture;
        }

        private void FreeThumbnails()
        {
            foreach (var texture in _thumbnails.Where(t => t != null))
            {
                UnityEngine.Object.Destroy(texture);
            }

            _thumbnails.Clear();
        }
    }
}
