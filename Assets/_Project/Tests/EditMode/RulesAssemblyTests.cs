using System.Linq;
using Crpg.Rules;
using NUnit.Framework;

namespace Crpg.Tests.EditMode
{
    public class RulesAssemblyTests
    {
        [Test]
        public void RulesAssembly_IsLoadedUnderExpectedName()
        {
            Assert.AreEqual(RulesAssembly.Name, typeof(RulesAssembly).Assembly.GetName().Name);
        }

        // Architecture rule 1: the rules engine must run without Unity, so it may not reference UnityEngine.
        [Test]
        public void RulesAssembly_DoesNotReferenceUnityEngine()
        {
            var unityReferences = typeof(RulesAssembly).Assembly
                .GetReferencedAssemblies()
                .Where(a => a.Name.StartsWith("UnityEngine") || a.Name.StartsWith("UnityEditor"))
                .Select(a => a.Name)
                .ToList();

            Assert.IsEmpty(unityReferences, "Crpg.Rules references: " + string.Join(", ", unityReferences));
        }
    }
}
