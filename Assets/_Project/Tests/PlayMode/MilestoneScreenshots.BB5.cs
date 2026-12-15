#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Game.Characters;
using Crpg.UI.Creation;
using Crpg.Unity.Art;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// BB-5: the hero's look. BB-5-1 is character creation with a model body chosen (a dwarf, in a clothes tint);
    /// BB-5-2 is a hero of each first-release ancestry standing in Silverdell in the body chosen for them. Both need the
    /// character models on this computer and the scenes rebuilt after BB-5.
    /// </summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator BB5_TheHerosLook()
        {
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            GameSession.Clear();
            StoryDirector.BanterOn = false;
            Crpg.Unity.Settings.OptionsService.Current.Gameplay.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Hints = false;
            // Pictures as the player sees them: no area names or other developer labels in the world.
            DeveloperMode.Override = false;
            try
            {
                // BB-5-1: the Appearance step with a model body and a clothes tint chosen.
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(HeroBodySceneTests.CreationScenePath, new LoadSceneParameters(LoadSceneMode.Single));
                yield return OpeningSceneTests.WaitFor(() => Object.FindAnyObjectByType<CharacterCreationScreen>()?.View != null, "character creation");
                if (!HeroBodySceneTests.EveryAncestryHasAModelHere)
                {
                    Assert.Ignore("The hero bodies aren't in the creation scene: the character models aren't on this computer, or CRPG > Build Menu Scenes wasn't run after BB-5.");
                }

                var screen = Object.FindAnyObjectByType<CharacterCreationScreen>();
                var draft = screen.View.Draft;
                draft.SetAncestry("ancestry.dwarf");
                draft.HeritageId = "heritage.rock-dwarf";
                draft.SetBackground("background.guard");
                draft.SetClass("class.fighter");
                draft.SetBody(draft.OfferedBodies.Last().Id);
                draft.Appearance.ClothingTint = draft.OfferedClothingTints.Select(t => t.Id).FirstOrDefault();
                draft.Name = "Bram Stoneward";
                screen.View.Go(CreationStep.Appearance);
                Assert.IsNotNull(screen.PreviewFigure.Model, "the preview shows the model");
                // Turned to face the camera, and long enough for the idle to settle.
                screen.PreviewFigure.transform.rotation = Quaternion.Euler(0f, 160f, 0f);
                yield return new WaitForSeconds(1.2f);
                screen.PreviewFigure.transform.rotation = Quaternion.Euler(0f, 160f, 0f);
                yield return ShadersReady();
                screen.PreviewFigure.transform.rotation = Quaternion.Euler(0f, 160f, 0f);
                yield return CaptureJpg("BB-5-1");

                // BB-5-2: four heroes, one of each ancestry, in a line on the Ravensmoor road in daylight.
                GameSession.Clear();
                var party = HeroBodySceneTests.FourHeroes();
                party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, 12));
                yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
                if (!party.Members.All(m => PartyFigures.CanShow(m.Build.Appearance.Body)))
                {
                    Assert.Ignore("The hero bodies aren't in Silverdell: rebuild the story scenes after BB-5.");
                }

                var centre = new Vector3(0f, 0f, -34f);
                Look(centre + new Vector3(0f, 0f, 0.5f), 9f);
                yield return null;
                var cameraAt = Camera.main.transform.position;
                var across = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(cameraAt - centre, Vector3.up).normalized);
                var views = Object.FindAnyObjectByType<ExplorationController>().PartyViews.ToArray();
                for (var i = 0; i < views.Length; i++)
                {
                    views[i].Agent.Warp(Aa1OnGround(centre + (across * ((i - ((views.Length - 1) * 0.5f)) * 1.3f))));
                    Face(views[i].transform, cameraAt);
                }

                Debug.Log("BB5 line-up: " + string.Join(", ", party.Members.Select(m => $"{m.Build.AncestryId} in {PartyFigures.WearKey(m.Build.Appearance)}")));
                yield return VirtualInput.Point(new Vector2(Screen.width * 0.25f, Screen.height * 0.75f));
                // Long enough for the arrival toasts to go.
                yield return new WaitForSeconds(5f);
                for (var i = 0; i < views.Length; i++)
                {
                    Face(views[i].transform, cameraAt);
                }

                yield return ShadersReady();
                // The camera follows the party after the warp: aim it at the line again for the picture.
                Look(centre + new Vector3(0f, 0f, 0.5f), 9f);
                yield return null;
                yield return null;
                yield return CaptureJpg("BB-5-2");
            }
            finally
            {
                DeveloperMode.Override = null;
                StoryDirector.BanterOn = true;
                GameSession.Clear();
            }
        }
    }
}
#endif
