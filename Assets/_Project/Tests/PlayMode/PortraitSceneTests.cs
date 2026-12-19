using System.Collections;
using Crpg.Data;
using Crpg.Unity.Characters;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>V-2: cast portraits load in play, and portraits of the player's appearance are painted on the spot.</summary>
    public class PortraitSceneTests
    {
        [UnityTest]
        public IEnumerator CastPortraits_LoadInPlay_ForSpeakersAndCompanions()
        {
            GameSession.Clear();
            yield return null;
            var registry = ContentSource.Registry;
            Assert.IsNotNull(PortraitLibrary.ForSpeaker("Inquisitor Rook", registry));
            Assert.IsNotNull(PortraitLibrary.ForSpeaker("Rook", registry));
            Assert.IsNotNull(PortraitLibrary.ForSpeaker("Townsperson", registry), "X-2: townsfolk share one portrait");
            Assert.IsNull(PortraitLibrary.ForSpeaker("Sergeant Marsh", registry), "a test-scene speaker has none: the letter stays");
            var wren = PortraitLibrary.For(registry.Get<BuildData>("build.wren-ashby"));
            Assert.AreEqual("portrait.wren-ashby", wren.name);
            Assert.AreEqual(PortraitStudio.ShotHeight, wren.height);
        }

        [UnityTest]
        public IEnumerator AnAppearancePortrait_ShowsTheFigure_OverItsBackground()
        {
            GameSession.Clear();
            yield return null;
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("Needs a graphics device (run with the editor window, not -nographics).");
            }

            var build = ContentSource.Registry.Get<BuildData>("build.quickstart-fighter").Clone();
            build.Appearance.ClothingColor = "#3a5a3a";
            build.Portrait = "appearance:dusk";
            var picture = PortraitLibrary.For(build);
            Assert.IsNotNull(picture);
            Assert.AreEqual(PortraitStudio.ShotWidth, picture.width);
            var corner = picture.GetPixel(4, picture.height - 4);
            var middle = picture.GetPixel(picture.width / 2, picture.height / 2);
            Assert.Greater(Mathf.Abs(middle.r - corner.r) + Mathf.Abs(middle.g - corner.g) + Mathf.Abs(middle.b - corner.b), 0.1f, "a face in the middle, not just background");
            Assert.AreSame(picture, PortraitLibrary.For(build), "kept until the appearance changes");
            // HH-14: the quick-start heroes have a generated look, which is what the portrait shows (and keys on).
            if (build.Appearance.Look != null)
            {
                build.Appearance.Look.HairColor = build.Appearance.Look.HairColor == "#d0c080" ? "#202020" : "#d0c080";
            }
            else
            {
                build.Appearance.HairColor = "#d0c080";
            }

            Assert.AreNotSame(picture, PortraitLibrary.For(build));
        }
    }
}
