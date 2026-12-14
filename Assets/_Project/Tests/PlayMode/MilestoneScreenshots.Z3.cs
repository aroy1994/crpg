#if UNITY_EDITOR

using System.Collections;
using System.Linq;
using Crpg.Game.Characters;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>Z-3: the Review page of character creation, listing the spells a sorcerer chose.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator Z3_ReviewPage_ListsTheSpells()
        {
            UseFixedGameViewSize(1920, 1080);
            GameSession.Clear();
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(CreationScenePath, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return new WaitForSeconds(0.3f);
            var screen = Object.FindAnyObjectByType<Crpg.UI.Creation.CharacterCreationScreen>();
            var draft = screen.View.Draft;
            draft.SetAncestry("ancestry.human");
            draft.HeritageId = draft.HeritageOptions.First().Id;
            draft.SetBackground("background.guard");
            draft.SetClass("class.sorcerer");
            foreach (var choice in draft.SubclassChoices.ToList())
            {
                draft.Subclasses[choice.Key] = "subclass.sorcerer.angelic";
            }

            draft.Name = "Maren Vale";
            draft.Spells.Clear();
            draft.Spells.AddRange(draft.SpellOptions(true).Take(draft.SpellsToChoose(true)).Select(s => s.Id));
            draft.Spells.AddRange(draft.SpellOptions(false).Take(draft.SpellsToChoose(false)).Select(s => s.Id));
            Assert.IsNotEmpty(draft.Spells, "the sorcerer chose spells");
            screen.View.Go(CreationStep.Review);
            yield return new WaitForSeconds(1.2f);
            yield return CaptureJpg("Z-3-1");
        }
    }
}

#endif
