using System.Collections.Generic;

namespace Crpg.UI.Menu
{
    /// <summary>
    /// V-7: who made the game and whose work it uses, with each licence. Keep this in step with
    /// docs/third-party-assets.md: a pack added there gets a line here.
    /// </summary>
    public static class Credits
    {
        public static IReadOnlyList<(string Heading, string[] Lines)> Sections() => new[]
        {
            (Crpg.Unity.Session.GameTitle.Series, new[]
            {
                Crpg.Unity.Session.GameTitle.Release + ", version " + UnityEngine.Application.version + ".",
            }),
            ("Made by", new[]
            {
                "Anthony Roy: design, story and direction.",
                "Claude (Anthropic): programming, writing help, art tools and tests.",
            }),
            ("Art", new[]
            {
                "Low Poly Modular Armors (Free) by Polytope Studio. Standard Unity Asset Store EULA.",
                "Human Basic Motions FREE by Kevin Iglesias. Standard Unity Asset Store EULA.",
                "Magic Effects FREE by Hovl Studio. Standard Unity Asset Store EULA.",
                "Stylized Hand Painted Dungeon (Free) by L2S ARTS. Standard Unity Asset Store EULA.",
                "Props, stonework and the interface skin made for this game in Blender and by script.",
            }),
            ("Music", new[]
            {
                "Fantasy Tavern Music Pack by Chris Gruchacz. Standard Unity Asset Store EULA.",
                "FREE Adventure Music Pack. Standard Unity Asset Store EULA.",
            }),
            ("Fonts", new[]
            {
                "Alegreya by Juan Pablo del Peral, Huerta Tipográfica. SIL Open Font License 1.1.",
                "Cinzel by Natanael Gama. SIL Open Font License 1.1.",
                "Noto Sans Math by the Noto Project Authors. SIL Open Font License 1.1.",
                "The licence texts are in the game folder, under Licenses.",
            }),
            ("Built with", new[]
            {
                "Unity and the Universal Render Pipeline, Addressables and the Input System (Unity Technologies).",
                "Yarn Spinner (Secret Lab), MIT License.",
                "Json.NET (Newtonsoft), MIT License.",
            }),
            ("Rules", new[]
            {
                "Game mechanics used under the ORC License. ORC-NOTICE.md in the Licenses folder gives the attribution.",
                "This game is not published, endorsed or approved by Paizo Inc.",
                "The setting, characters, story and all written text are original to this game.",
            }),
        };
    }
}
