using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.Story
{
    /// <summary>
    /// T-6: the end screen of the first release ("The story continues…"): a short list of what the player chose, read
    /// from the story flags. Yarn's <c>end_screen</c> calls <see cref="Show"/>; the end panel listens to
    /// <see cref="Shown"/> and calls <see cref="Close"/>. The world stays open afterwards.
    /// </summary>
    public static class StoryEnding
    {
        public static event Action<IReadOnlyList<string>> Shown;

        /// <summary>The lines on screen, or null.</summary>
        public static IReadOnlyList<string> Showing { get; private set; }

        /// <summary>Is anything listening (an end panel exists)? Yarn only waits for the player when it is.</summary>
        public static bool HasViewer => Shown != null;

        /// <summary>T-9: the Mark score and stage when the story's first part ends, kept for later releases to read.</summary>
        public const string EndMarkScoreFlag = "flag.end-mark-score";

        public const string EndMarkStageFlag = "flag.end-mark-stage";

        /// <summary>
        /// BB-1: the end screen's last card (Blackwood's note, the same for every ending), ready for the panel; null when
        /// the content names none. Set by <see cref="Show"/> before <see cref="Shown"/> is raised.
        /// </summary>
        public static ReadableData LastCard { get; private set; }

        public static void Show(PartyState party)
        {
            party.Flags.Set(EndMarkScoreFlag, party.Standing.Get(StandingIds.Mark));
            party.Flags.Set(EndMarkStageFlag, party.Standing.GetMarkStage());
            LastCard = TakeLastCard(party);
            Showing = Summarize(party);
            Shown?.Invoke(Showing);
        }

        public static void Close()
        {
            Showing = null;
            LastCard = null;
        }

        /// <summary>BB-1: the ending's data (settings.ending), or null in content without one.</summary>
        public static EndingSettingsData Settings(PartyState party) =>
            party.Registry.OfType<SettingsData>().Select(s => s.Ending).FirstOrDefault(e => e != null);

        /// <summary>BB-1: the holder of the proof, by the ending's data, or null before the proof is given.</summary>
        public static EndingPatronData Patron(PartyState party) =>
            Settings(party)?.Patrons.FirstOrDefault(p => party.Flags.GetBool(p.ProofFlag));

        /// <summary>The last card as the reading panel shows it. The note goes into the Library, to reread later.</summary>
        private static ReadableData TakeLastCard(PartyState party)
        {
            var id = Settings(party)?.LastCard;
            if (string.IsNullOrEmpty(id) || !party.Library.IsText(id))
            {
                return null;
            }

            return Library.View(party.Library.Read(id).Entry);
        }

        /// <summary>One line per big choice, in story order. Lines for choices the player never met are left out.</summary>
        public static IReadOnlyList<string> Summarize(PartyState party)
        {
            var flags = party.Flags;
            bool F(string id) => flags.GetBool(id);
            var lines = new List<string>();

            if (F("flag.m5-tobs-forgiven"))
            {
                lines.Add("You forgave Tobs for the fuse.");
            }
            else if (F("flag.m5-tobs-turned-in"))
            {
                lines.Add("You turned Tobs in for the fuse.");
            }
            else if (F("flag.m5-tobs-witness"))
            {
                lines.Add(F("flag.m5-tobs-witness-forced") ? "You made Tobs testify." : "Tobs testified, because you asked.");
            }
            else if (F("flag.m5-tobs-leverage"))
            {
                lines.Add("You kept Tobs's secret over his head.");
            }

            if (F("flag.night-before-lost-vettel"))
            {
                // BB-2: taken from Lady Thorne's door the night before the council.
                lines.Add("Mags Vettel was taken in the night before she could talk.");
            }
            else if (F("flag.m5-vettel-custody"))
            {
                lines.Add("Mags Vettel lived to talk.");
            }
            else if (F("flag.m5-vettel-fled"))
            {
                lines.Add("Mags Vettel got away.");
            }

            if (F("flag.m6-vigil-reasoned"))
            {
                lines.Add("The Vigil's wardens understood you, and let you pass.");
            }
            else if (F("flag.m6-vigil-fought"))
            {
                lines.Add("You fought the Vigil's wardens to the last.");
            }

            if (F("flag.ward-fragment-taken"))
            {
                lines.Add("A fragment of a ward stone left the Breach with you.");
            }

            if (F("flag.m6-ward-mended"))
            {
                lines.Add("You mended the broken ward.");
            }
            else if (F("flag.m6-ward-broken"))
            {
                lines.Add("You broke the ward, and took what was inside.");
            }

            if (F("flag.m7-proof-thorne"))
            {
                lines.Add("The proof went to Lady Thorne. The Free Lords are rallying; war is coming.");
            }
            else if (F("flag.m7-proof-church"))
            {
                lines.Add("The proof went to Bishop Anselm. The Church's hand, and the Ashen Order's, grows stronger.");
            }
            else if (F("flag.m7-proof-bank"))
            {
                lines.Add("The proof went to House Fennimore. The bank owns the vale's future.");
            }
            else if (F("flag.m7-proof-blackwood"))
            {
                lines.Add("You sold the proof to Blackwood. The Free Lords won't forget it.");
            }

            // BB-1: the grant of Lowmere and Lady Thorne's debts, by who holds the proof. The words are data.
            var patron = Patron(party);
            if (patron != null)
            {
                lines.Add(patron.Lowmere);
                lines.Add(patron.Debts);
            }

            if (F("flag.m7-vane-arrested"))
            {
                lines.Add("Vane and Harrow are in Lady Thorne's cells.");
            }
            else if (F("flag.m7-vane-fled"))
            {
                lines.Add("Vane and Harrow ran before they could be taken.");
            }
            else if (F("flag.m7-vane-church-court"))
            {
                lines.Add("Vane and Harrow wait for a Church court.");
            }
            else if (F("flag.m7-vane-left"))
            {
                lines.Add("Vane and Harrow left the vale quietly.");
            }
            else if (F("flag.m7-vane-stays"))
            {
                lines.Add("Vane and Harrow are still in Silverdell, smiling.");
            }

            if (F("flag.m7-wren-fought"))
            {
                lines.Add("Wren drew on you, and walked away beaten.");
            }
            else if (F("flag.m7-wren-left"))
            {
                lines.Add("Wren left. She says you'll meet again.");
            }

            if (F("flag.m7-rook-cleared"))
            {
                lines.Add("Inquisitor Rook found no cause, and left. He kept his notes.");
            }
            else if (F("flag.m7-rook-watched"))
            {
                lines.Add("Inquisitor Rook stayed in the vale, to watch you.");
            }
            else if (F("flag.m7-rook-denounced"))
            {
                lines.Add("Inquisitor Rook named you touched. You are free only under another's protection.");
            }

            lines.Add($"The vale knows you as {party.Standing.GetMoralityLabel()}.");
            return lines;
        }
    }
}
