using Crpg.Unity.Combat;
using UnityEngine;

namespace Crpg.UI.Combat
{
    /// <summary>
    /// Puts the combat HUD on screen for a scene's combat controller. The HUD itself is UI Toolkit
    /// (<see cref="CombatHudView"/>, B-9) and sits in the party screens' document behind their windows; this
    /// component keeps the scene's settings (the hint line) and ticks it. It only reads the controller and calls its
    /// methods.
    /// </summary>
    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] private CombatController controller;

        [SerializeField, Tooltip("Seconds floating text stays up.")]
        private float floatingSeconds = 1.8f;

        [SerializeField, TextArea, Tooltip("B-1: this scene's own hint line above the controls (empty: none).")]
        private string sceneHint;

        /// <summary>The test scene's hint line.</summary>
        public const string TestSceneHint = "Combat: walk through the doorway into the north room, or click an enemy, to start a fight.";

        /// <summary>This scene's hint line above the controls; empty for none.</summary>
        public string SceneHint { get => sceneHint; set => sceneHint = value; }

        private CombatHudView _view;
        private bool _spellsOpen;
        private bool _moreOpen;

        /// <summary>The HUD (null until the party screens' document is ready).</summary>
        public CombatHudView View => _view;

        /// <summary>The Spells panel above the action bar (the Spells button toggles it).</summary>
        public bool SpellListOpen
        {
            get => _view != null ? _view.SpellListOpen : _spellsOpen;
            set
            {
                _spellsOpen = value;
                if (_view != null)
                {
                    _view.SpellListOpen = value;
                }
            }
        }

        /// <summary>The More row above the action bar (actions that don't fit on it).</summary>
        public bool MoreOpen
        {
            get => _view != null ? _view.MoreOpen : _moreOpen;
            set
            {
                _moreOpen = value;
                if (_view != null)
                {
                    _view.MoreOpen = value;
                }
            }
        }

        private void OnDisable()
        {
            _view?.Detach();
            _view = null;
        }

        private void Update()
        {
            if (controller == null)
            {
                return;
            }

            if (_view == null)
            {
                var root = FindAnyObjectByType<Crpg.UI.Party.PartyScreens>()?.Root;
                if (root == null)
                {
                    return;
                }

                // T-3: a scripted scene's hint (Stage.Hint) wins over the scene's own while it shows.
                _view = new CombatHudView(root, controller, () => string.IsNullOrEmpty(Crpg.Unity.Story.Stage.Hint) ? sceneHint : Crpg.Unity.Story.Stage.Hint, floatingSeconds)
                {
                    SpellListOpen = _spellsOpen,
                    MoreOpen = _moreOpen,
                };
            }

            _view.Tick();
        }
    }
}
