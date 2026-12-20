using System.Linq;
using Crpg.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;

namespace Crpg.Tests.EditMode.Art
{
    /// <summary>
    /// QB-10: the shared humanoid controller has no state that would show the bind pose (no clip), no one-off that
    /// freezes on its last frame, no cut without a blend, and a stagger for critical hits that ends in the fighting stance.
    /// </summary>
    public class HumanoidControllerAuditTests
    {
        private static AnimatorController Controller()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(HumanoidControllerBuilder.ControllerPath);
            if (controller == null)
            {
                Assert.Ignore("The humanoid controller isn't built here (the free Kevin Iglesias pack isn't imported).");
            }

            return controller;
        }

        [Test]
        public void SharedController_HasNoPopsOrBindPoses()
        {
            Assert.That(HumanoidControllerBuilder.Audit(Controller()), Is.Empty);
        }

        [Test]
        public void Stagger_PlaysOnCriticals_AndReturnsToTheStanceInAFight()
        {
            var controller = Controller();
            var machine = controller.layers[0].stateMachine;
            var stagger = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Stagger");
            if (stagger == null)
            {
                Assert.Ignore("Built before QB-10 (or with no flinch clips on this machine): rebuild with CRPG > Art > Build Humanoid Controller.");
            }

            Assert.IsNotNull(stagger.motion, "a clip plays");
            var toStance = stagger.transitions.FirstOrDefault(t => t.destinationState != null && t.destinationState.name == "Combat_Idle");
            Assert.IsNotNull(toStance, "back to the fighting stance directly, not through plain standing");
            Assert.IsTrue(toStance.hasExitTime);
            Assert.That(toStance.conditions.Select(c => c.parameter), Has.Member("Combat"));
            Assert.IsTrue(stagger.transitions.Any(t => t.destinationState != null && t.destinationState.name == "Locomotion" && t.conditions.Length == 0), "and to standing outside a fight");
            Assert.IsTrue(machine.anyStateTransitions.Any(t => t.destinationState == stagger && t.conditions.Any(c => c.parameter == "Stagger")));
        }
    }
}
