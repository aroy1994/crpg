using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>FF-14: every shop and key building has a room to walk into, with hours, a keeper and its dressing.</summary>
    public class InteriorTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static InteriorSetData Silverdell => Registry.Get<InteriorSetData>("interiors.silverdell");

        private static void At(PartyState party, int hour) =>
            party.Clock.Advance((((hour * 60) - (int)(party.Clock.Minutes % PartyClock.MinutesPerDay)) + PartyClock.MinutesPerDay) % PartyClock.MinutesPerDay);

        [Test]
        public void EveryListedBuilding_HasItsRoom_Dressed()
        {
            Assert.That(Silverdell.CheckFields(), Is.Empty);
            var listed = new[]
            {
                "room.smithy", "room.hesketh", "room.pratt", "room.assay", "room.pike", "room.bakery", "room.compact-hall", "room.guardhouse",
                "room.vestry", "room.chapel-stores", "room.manor-hall", "room.manor-study", "room.manor-kitchen", "room.lucky-upstairs",
                "room.larch-home", "room.thatcher-home",
            };
            foreach (var id in listed)
            {
                var room = Silverdell.Room(id);
                Assert.IsNotNull(room, id);
                Assert.That(room.Things.Count, Is.GreaterThanOrEqualTo(6), id + " is dressed");
                Assert.IsNotNull(room.Keeper ?? room.Parent, id + " has a keeper (or belongs to a house that has)");
            }

            // Rooms don't overlap each other or DD-10's homes.
            var places = Silverdell.Rooms.Where(r => r.At != null).Select(r => (r.At[0], r.At[1])).ToList();
            places.AddRange(new[] { (170f, 30f), (186f, 30f), (170f, 14f), (186f, 14f) });
            Assert.AreEqual(places.Count, places.Distinct().Count());
        }

        [Test]
        public void Doors_KeepHours_AndPrivateRoomsStayLocked()
        {
            var party = YarnRun.NewParty();
            At(party, 12);
            Assert.IsNull(Interiors.WhyShut(party, "room.smithy"), "the smithy at noon");
            Assert.IsNull(Interiors.WhyShut(party, "room.guardhouse"), "the guardhouse never shuts");
            StringAssert.Contains("Locked", Interiors.WhyShut(party, "room.manor-private"));
            At(party, 23);
            StringAssert.Contains("07:00", Interiors.WhyShut(party, "room.smithy"), "the forge is banked at night");
            Assert.IsNull(Interiors.WhyShut(party, "room.guardhouse"));
            Assert.IsNull(Interiors.WhyShut(party, "room.lucky-upstairs"), "the inn's rooms are always open");
        }

        [Test]
        public void OwnedThings_InTheRooms_HaveOwners()
        {
            var objects = Registry.OfType<WorldObjectSetData>().SelectMany(s => s.Objects).Where(o => o.Why != null && o.Why.StartsWith("FF-14")).ToList();
            Assert.That(objects.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(objects.All(o => !string.IsNullOrEmpty(o.Owner)), Is.True);
        }
    }
}
