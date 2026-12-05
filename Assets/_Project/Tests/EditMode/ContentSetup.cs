using System.IO;
using System.Linq;
using Crpg.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode
{
    /// <summary>Where the game's content lives, for tests.</summary>
    public static class TestContent
    {
        public static string DataRoot => Path.Combine(UnityEngine.Application.dataPath, "_Project", "Data");

        private static ContentLoadResult _loaded;

        /// <summary>The project's content, loaded once per test run.</summary>
        public static ContentLoadResult Loaded => _loaded ?? (_loaded = ContentLoader.LoadFolder(DataRoot));
    }

    /// <summary>
    /// Runs once before every test in this namespace (and below): conditions are content now, so the engine's
    /// condition catalog is filled from Data/Conditions just as the game will do at startup.
    /// </summary>
    [SetUpFixture]
    public class ContentSetup
    {
        [OneTimeSetUp]
        public void LoadConditions()
        {
            var result = TestContent.Loaded;
            Assert.IsTrue(result.Registry.OfType<ConditionData>().Any(), "No conditions loaded from " + TestContent.DataRoot);
            ConditionContent.LoadIntoCatalog(result.Registry);
        }
    }
}
