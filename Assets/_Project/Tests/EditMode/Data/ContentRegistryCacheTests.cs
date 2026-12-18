using System.Linq;
using Crpg.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Data
{
    /// <summary>FF-17: the registry keeps its by-type lists, and forgets them when content is added.</summary>
    public class ContentRegistryCacheTests
    {
        [Test]
        public void OfType_SeesWhatIsAddedAfterItWasAsked_AndStaysSortedById()
        {
            var registry = new ContentRegistry();
            Assert.IsNull(registry.TryAdd(new FlagData { Id = "flag.b-test", Name = "B" }));
            Assert.AreEqual(new[] { "flag.b-test" }, registry.OfType<FlagData>().Select(f => f.Id).ToArray());
            Assert.IsNull(registry.TryAdd(new FlagData { Id = "flag.a-test", Name = "A" }));
            Assert.AreEqual(new[] { "flag.a-test", "flag.b-test" }, registry.OfType<FlagData>().Select(f => f.Id).ToArray());
            Assert.AreSame(registry.OfType<FlagData>(), registry.OfType<FlagData>(), "kept between calls");
        }
    }
}
