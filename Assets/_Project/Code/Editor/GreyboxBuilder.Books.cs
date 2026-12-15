using Crpg.Unity.World;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// Z-5: the lore books in the world (docs/world/lore-books.md). Each is a small clickable object (a book on a
    /// stand, a paper on a wall or in a bedroll, a carving) whose Yarn node (Dialogue/Town/Library.yarn, Book_*) reads
    /// it into the Journal's Library. Pointing at one shows its name, as for any interactable.
    /// They sit under their own "Library" root, outside Environment, so the NavMesh bake never sees them.
    /// Where a building has no inside yet (Thorne Manor, the counting-house, the Lucky Strike's bar, Captain Hale's
    /// tent) the text is by its door, as the lore-books doc allows.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        private enum BookLook
        {
            /// <summary>A closed book; on a stand when it is above the ground.</summary>
            Book,

            /// <summary>A sheet of paper: a letter, or a notice on a wall.</summary>
            Paper,

            /// <summary>Cut or burned into stone or wood.</summary>
            Carving,
        }

        /// <summary>Old Dell, the Diggings and the Grey Company camp: seven texts.</summary>
        private static void SilverdellBooks()
        {
            var library = Root("Library");
            BookSpot(library, "Of the Crowning and the Seven Who Choose", new Vector3(-43.4f, 0.9f, 16.2f), "Book_FoundingAndElectors", BookLook.Book);
            BookSpot(library, "Wendel's Day Notice", new Vector3(-22.6f, 1.4f, 19.9f), "Book_WendelDayNotice", BookLook.Paper);
            BookSpot(library, "How the Dell Became Silverdell", new Vector3(13.6f, 1.4f, 4.4f), "Book_SilverdellFounding", BookLook.Paper);
            // The Collegium's notice goes up beside the board when Magister Vance comes to town.
            BookSpot(Gate(library, "Collegium Notice (from Vance's arrival)", "flag.vance-arrived", true), "Collegium Licence Notice", new Vector3(20.3f, 1.4f, 4.4f), "Book_CollegiumLicence", BookLook.Paper);
            BookSpot(library, "The Seven Rules of the House", new Vector3(3.2f, 0.9f, 20.4f), "Book_FennimoreRules", BookLook.Book);
            BookSpot(library, "The Hedge-Rhyme", new Vector3(7.1f, 1.3f, -8.9f), "Book_HedgeRhyme", BookLook.Carving);
            BookSpot(library, "Twelve Winters in the Foot", new Vector3(24.7f, 0.8f, -20.1f), "Book_SoldiersMemoir", BookLook.Book);
            BookSpot(library, "Articles of the Grey Company", new Vector3(21.4f, 1.4f, -22.6f), "Book_GreyCompanyArticles", BookLook.Paper, 40f);
        }

        /// <summary>The chapel: the primer by the altar, Father Tobin's page on his desk, and Rook's sermon on the bench once he has come.</summary>
        private static void ChapelBooks()
        {
            var library = Root("Library");
            BookSpot(library, "A Little Primer of the Seven Saints", new Vector3(1.9f, 1.1f, 7.2f), "Book_SaintsPrimer", BookLook.Book);
            BookSpot(library, "Father Tobin's Commonplace Book", new Vector3(3.3f, 0.95f, 6.4f), "Book_RingPeopleRhyme", BookLook.Book, 20f);
            BookSpot(Gate(library, "Ashen Sermon (from Rook's arrival)", "flag.rook-arrived", true), "Sermon on Honest Ash", new Vector3(0.7f, 0.75f, 4.6f), "Book_AshenSermon", BookLook.Paper, 0f, true);
        }

        private static void UpperWorkingsBooks()
        {
            var library = Root("Library");
            BookSpot(library, "Rules of the Deep", new Vector3(6.6f, 0.8f, -5.2f), "Book_CompactHandbook", BookLook.Book);
            BookSpot(library, "A Note in a Pasty Tin", new Vector3(47.6f, 0.3f, 33.4f), "Book_MinersNote", BookLook.Paper, 30f, true);
        }

        private static void DeepWorksBooks()
        {
            var library = Root("Library");
            BookSpot(library, "A Letter in a Bedroll", new Vector3(68.5f, 0.3f, -7.3f), "Book_BannerGrievance", BookLook.Paper, 10f, true);
            BookSpot(library, "A Broken Tablet", new Vector3(66.9f, 0.45f, 4.2f), "Book_ElderTablet", BookLook.Carving, 25f, true);
        }

        private static void BreachBooks()
        {
            var library = Root("Library");
            BookSpot(library, "The Floor Ring", new Vector3(20f, 0.12f, 0f), "Book_ElderFloorRing", BookLook.Carving, 0f, true);
            BookSpot(library, "Words at the Warden's Alcove", new Vector3(15.6f, 0.6f, -12.6f), "Book_ElderWatchers", BookLook.Carving);
        }

        /// <summary>
        /// One text to click. <paramref name="flat"/> lays a paper or carving down (on a pew, in a bedroll, in the floor)
        /// rather than standing it against a wall. A book above the ground gets a plain stand under it.
        /// </summary>
        private static GameObject BookSpot(GameObject parent, string name, Vector3 at, string yarnNode, BookLook look, float yaw = 0f, bool flat = false)
        {
            Vector3 size;
            Material material;
            switch (look)
            {
                case BookLook.Book:
                    size = new Vector3(0.5f, 0.12f, 0.36f);
                    material = Mat("Book Leather", new Color(0.36f, 0.18f, 0.14f));
                    if (at.y > 0.3f)
                    {
                        var height = at.y - (size.y / 2f);
                        Box(parent, "Stand " + name, new Vector3(at.x, height / 2f, at.z), new Vector3(0.6f, height, 0.5f), Mat("Book Stand", new Color(0.34f, 0.25f, 0.17f)), yaw);
                    }

                    break;
                case BookLook.Paper:
                    size = flat ? new Vector3(0.5f, 0.04f, 0.65f) : new Vector3(0.6f, 0.8f, 0.06f);
                    material = Mat("Notice Paper", new Color(0.82f, 0.76f, 0.6f));
                    break;
                default:
                    size = flat ? new Vector3(1.3f, 0.06f, 1.3f) : new Vector3(0.7f, 0.5f, 0.08f);
                    material = Mat("Carved Words", new Color(0.3f, 0.36f, 0.34f), 0.5f);
                    break;
            }

            var spot = Box(parent, "Book " + name, at, size, material, yaw);
            // CC-0b: the Blender 2 lore props in place of the box (the box stays: it is what is clicked). An open book;
            // a scribbled sheet lying down, or a pinned notice standing. The sheets are a hand's width in life, so they
            // are scaled up to the box they replace or nobody would find them from the game camera. Carvings stay.
            var foot = new Vector3(at.x, at.y - (size.y / 2f), at.z);
            if (look == BookLook.Book)
            {
                PropFor(spot, "lore_book_open", foot, yaw);
            }
            else if (look == BookLook.Paper)
            {
                PropFor(spot, flat ? "note_loose" : "notice_sheet", foot, yaw, flat ? 3f : 2.8f);
            }

            // Small things are hard to hit with the pointer: the click box is never smaller than a hand's reach.
            var box = spot.GetComponent<BoxCollider>();
            if (box != null)
            {
                box.size = new Vector3(Mathf.Max(1f, 0.7f / size.x), Mathf.Max(1f, 0.5f / size.y), Mathf.Max(1f, 0.6f / size.z));
            }

            TestMovementSceneBuilder.Interactable(spot, InteractableKind.Talk, name, new string[0], yarnNode);
            Label(spot, name, at + new Vector3(0f, 1f, 0f), 0.5f);
            return spot;
        }
    }
}
