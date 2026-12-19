using Crpg.Game.Movement;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>Playtest 2026-12-19 #10: a press on a dialogue option (or any panel) never becomes a selection box.</summary>
    public class WorldPressTests
    {
        private const float Threshold = 8f;

        [Test]
        public void PressInTheWorld_DraggedFar_IsABoxSelect()
        {
            var press = new WorldPress(Threshold);

            Assert.AreEqual(WorldPressResult.None, press.Tick(false, false, true, false, 100f, 100f));
            Assert.AreEqual(WorldPressResult.None, press.Tick(false, false, false, false, 200f, 160f));
            Assert.IsTrue(press.BoxSelecting);
            Assert.AreEqual(WorldPressResult.BoxSelect, press.Tick(false, false, false, true, 200f, 160f));
            Assert.AreEqual(100f, press.StartX);
            Assert.IsFalse(press.Held);
        }

        [Test]
        public void PressInTheWorld_LetGoInPlace_IsAClick()
        {
            var press = new WorldPress(Threshold);

            press.Tick(false, false, true, false, 100f, 100f);
            Assert.AreEqual(WorldPressResult.Click, press.Tick(false, false, false, true, 103f, 101f));
        }

        [Test]
        public void PressOverDialogueUi_DraggedOutOverTheWorld_StartsNoSelection()
        {
            var press = new WorldPress(Threshold);

            // The press lands on a dialogue option; the option closes the conversation at once, so from the next frame
            // nothing is under the pointer and nothing holds the world, while the button is still down.
            Assert.AreEqual(WorldPressResult.None, press.Tick(false, true, true, false, 400f, 120f));
            Assert.IsFalse(press.Held);
            Assert.AreEqual(WorldPressResult.None, press.Tick(false, false, false, false, 520f, 300f));
            Assert.IsFalse(press.BoxSelecting, "no selection box from a press that began on the dialogue");
            Assert.AreEqual(WorldPressResult.None, press.Tick(false, false, false, true, 520f, 300f), "and no click or box on release");
        }

        [Test]
        public void PressWhileConversationHoldsTheWorld_StartsNoSelection()
        {
            var press = new WorldPress(Threshold);

            Assert.AreEqual(WorldPressResult.None, press.Tick(true, false, true, false, 400f, 120f));
            Assert.AreEqual(WorldPressResult.None, press.Tick(false, false, false, false, 520f, 300f));
            Assert.IsFalse(press.BoxSelecting);
            Assert.AreEqual(WorldPressResult.None, press.Tick(false, false, false, true, 520f, 300f));
        }

        [Test]
        public void PressThatOpenedAConversation_IsDroppedWhenItCloses()
        {
            var press = new WorldPress(Threshold);

            // A press on a townsperson starts the talk at once (the world took it before the conversation opened)...
            press.Tick(false, false, true, false, 300f, 200f);
            Assert.IsTrue(press.Held);

            // ...the conversation holds the world for a while...
            press.Tick(true, false, false, false, 300f, 200f);

            // ...and its last option, pressed somewhere else, closes it: the old press mustn't come back as a box.
            Assert.AreEqual(WorldPressResult.None, press.Tick(false, true, true, false, 600f, 80f));
            Assert.AreEqual(WorldPressResult.None, press.Tick(false, false, false, false, 640f, 120f));
            Assert.IsFalse(press.BoxSelecting);
            Assert.AreEqual(WorldPressResult.None, press.Tick(false, false, false, true, 640f, 120f));
        }

        [Test]
        public void PressInTheWorld_ReleasedOverAPanel_StillSelects()
        {
            var press = new WorldPress(Threshold);

            // The world owns a press that began on it; where it ends doesn't change that.
            press.Tick(false, false, true, false, 100f, 100f);
            press.Tick(false, true, false, false, 300f, 300f);
            Assert.AreEqual(WorldPressResult.BoxSelect, press.Tick(false, true, false, true, 300f, 300f));
        }
    }
}
