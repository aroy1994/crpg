using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;

namespace Crpg.Game.Story
{
    /// <summary>
    /// BB-1: papers that turn up in the pack after a completed rest (settings.rest-notes): the unsigned note with the
    /// upside-down crown, left after the first rest in Silverdell once the Breach is done. Which paper, where and
    /// after what is all data; each is left once, remembered by its flag (so a save keeps it).
    /// </summary>
    public static class RestNotes
    {
        public static IEnumerable<RestNoteData> All(PartyState party) =>
            party.Registry.OfType<SettingsData>().Where(s => s.RestNotes != null).SelectMany(s => s.RestNotes.Notes);

        /// <summary>Is this note due after a rest in the area (null: an area nobody named)?</summary>
        public static bool IsDue(RestNoteData note, PartyState party, string areaId)
        {
            return !party.Flags.GetBool(note.OnceFlag)
                && note.RequiresFlags.All(f => party.Flags.GetBool(f))
                && (note.Areas.Count == 0 || (areaId != null && note.Areas.Contains(areaId)));
        }

        /// <summary>
        /// Call after a completed rest. Leaves every note that is due: its flag is set, its item goes into the main
        /// character's pack (or a companion's, if theirs is full), and it joins the Library so it can't be lost.
        /// Returns the notes left, for the toast.
        /// </summary>
        public static IReadOnlyList<RestNoteData> AfterRest(PartyState party, string areaId)
        {
            var left = new List<RestNoteData>();
            foreach (var note in All(party).Where(n => IsDue(n, party, areaId)).ToList())
            {
                party.Flags.Set(note.OnceFlag, true);
                if (!string.IsNullOrEmpty(note.Item) && party.Registry.TryGet<ItemData>(note.Item, out var item))
                {
                    var paper = new InventoryItem(item);
                    party.Members.OrderBy(m => m == party.MainCharacter ? 0 : 1).Any(m => m.Inventory.Grid.TryAdd(paper));
                }

                if (party.Library.IsText(note.Readable))
                {
                    party.Library.Read(note.Readable);
                }

                left.Add(note);
            }

            return left;
        }
    }
}
