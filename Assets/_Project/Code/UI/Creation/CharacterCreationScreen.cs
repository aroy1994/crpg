using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.UI.Common;
using Crpg.Unity.Characters;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Crpg.UI.Creation
{
    /// <summary>
    /// The character creation scene: the creation flow over a turning 3D figure that shows the appearance choices.
    /// Finishing starts a new game with the character and opens the test scene.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class CharacterCreationScreen : MonoBehaviour
    {
        [SerializeField, Tooltip("The placeholder figure that shows the appearance choices.")]
        private AppearanceView previewFigure;

        [SerializeField] private float turnSpeed = 18f;

        public CreationView View { get; private set; }

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.AddToClassList("crpg-root");
            var tip = new HoverTip(root);
            View = new CreationView(ContentSource.Registry, root, new CharacterDraft(ContentSource.Registry), "Create Your Character", "Begin", tip);
            View.Changed += _ => ShowFigure();
            View.Finished += Finish;
            View.Cancelled += () => SceneManager.LoadScene(SceneNames.MainMenu);
            ShowFigure();
        }

        private void Update()
        {
            if (previewFigure != null)
            {
                previewFigure.transform.Rotate(0f, turnSpeed * Time.deltaTime, 0f, Space.World);
            }
        }

        private void ShowFigure()
        {
            if (previewFigure != null && View != null)
            {
                previewFigure.Apply(View.Draft.Appearance, AppearanceView.HeightFor(View.Draft.Ancestry));
            }
        }

        private static void Finish(CharacterDraft draft)
        {
            GameSession.NewGame(draft.ToBuild(GameSession.PlayerBuildId));
            SceneManager.LoadScene(SceneNames.TestMovement);
        }
    }
}
