using System;
using System.Collections.Generic;
using Crpg.Game.Story;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    public class StoryFlagsTests
    {
        private const string Opened = "flag.test-gate-opened";
        private const string Visits = "flag.test-gate-visits";

        private static StoryFlags NewFlags() => new StoryFlags(TestContent.Loaded.Registry);

        [Test]
        public void Flags_StartAtTheirDefaults()
        {
            var flags = NewFlags();
            Assert.IsFalse(flags.GetBool(Opened));
            Assert.AreEqual(0, flags.GetInt(Visits));
            Assert.AreEqual(0, flags.GetInt("flag.proof-given-to"));
            Assert.IsFalse(flags.IsSet(Opened));
            Assert.IsFalse(flags.IsSet(Visits));
        }

        [Test]
        public void SetAndIncrement_ChangeValues_AndRaiseEvents()
        {
            var flags = NewFlags();
            var changes = new List<FlagChange>();
            flags.Changed += changes.Add;

            flags.Set(Opened, true);
            flags.Increment(Visits);
            flags.Increment(Visits, 2);
            flags.Set("flag.proof-given-to", 2);

            Assert.IsTrue(flags.GetBool(Opened));
            Assert.AreEqual(3, flags.GetInt(Visits));
            Assert.AreEqual(2, flags.GetInt("flag.proof-given-to"));
            Assert.IsTrue(flags.IsSet(Opened));
            Assert.AreEqual(4, changes.Count);
            Assert.AreEqual(1, changes[2].OldValue);
            Assert.AreEqual(3, changes[2].NewValue);

            flags.Set(Visits, 0);
            Assert.IsFalse(flags.IsSet(Visits), "back at the default counts as not set");
            flags.Set(Opened, true);
            Assert.AreEqual(5, changes.Count, "setting the same value raises nothing");
        }

        [Test]
        public void TypeMismatch_Throws()
        {
            var flags = NewFlags();
            Assert.Throws<InvalidOperationException>(() => flags.GetInt(Opened));
            Assert.Throws<InvalidOperationException>(() => flags.GetBool(Visits));
            Assert.Throws<InvalidOperationException>(() => flags.Set(Opened, 1));
            Assert.Throws<InvalidOperationException>(() => flags.Set(Visits, true));
            Assert.Throws<InvalidOperationException>(() => flags.Increment(Opened));
        }

        [Test]
        public void UnknownIds_Throw()
        {
            var flags = NewFlags();
            Assert.Throws<ArgumentException>(() => flags.GetBool("flag.test-gate-opend"));
            Assert.Throws<ArgumentException>(() => flags.Set("flag.nope", 1));
            Assert.Throws<ArgumentException>(() => flags.IsSet("companion.wren-ashby"));
            Assert.IsFalse(flags.IsDeclared("flag.nope"));
            Assert.IsTrue(flags.IsDeclared(Opened));
        }

        [Test]
        public void ExportImport_RoundTrips_AndKeepsFlagsFromPacksThatArentLoaded()
        {
            var flags = NewFlags();
            flags.Set(Opened, true);
            flags.Set(Visits, 4);
            var saved = flags.Export();
            saved["flag.dlc-ferry-burned"] = true;
            saved["flag.dlc-toll-paid"] = 3L;

            var loaded = NewFlags();
            loaded.Import(saved);

            Assert.IsTrue(loaded.GetBool(Opened));
            Assert.AreEqual(4, loaded.GetInt(Visits));
            Assert.Throws<ArgumentException>(() => loaded.GetBool("flag.dlc-ferry-burned"), "still not declared here");
            var again = loaded.Export();
            Assert.AreEqual(true, again["flag.dlc-ferry-burned"]);
            Assert.AreEqual(3L, again["flag.dlc-toll-paid"]);
            Assert.AreEqual(true, again[Opened]);
            Assert.AreEqual(4, again[Visits]);
            Assert.IsFalse(again.ContainsKey("flag.harwick-spared"), "defaults aren't written");
        }

        [Test]
        public void Import_RejectsAValueOfTheWrongType()
        {
            var flags = NewFlags();
            Assert.Throws<InvalidOperationException>(() => flags.Import(new Dictionary<string, object> { [Opened] = 2L }));
        }

        [Test]
        public void EveryDeclaredFlag_NamesWhatSetsIt()
        {
            foreach (var flag in NewFlags().Declared)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(flag.SetBy), flag.Id);
                StringAssert.StartsWith("flag.", flag.Id);
            }
        }
    }
}
