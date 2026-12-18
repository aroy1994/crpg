using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// FF-11: where companions who aren't in the active party spend their days in the valley (settings.companion-lives):
    /// a schedule each, as the townsfolk have (FF-2), and what changes it: low approval keeps one away from the party,
    /// a story flag sends one into hiding. The party can find them, talk, and bring them back on the spot.
    /// </summary>
    public sealed class CompanionLivesSettingsData
    {
        /// <summary>The scene they live in.</summary>
        public string Scene { get; set; } = "Silverdell";

        /// <summary>A companion this near (meters) sees what the party does in town and reacts as if in the party.</summary>
        public double SeeRange { get; set; } = 20;

        /// <summary>
        /// At or below this approval a companion keeps away: of the hour's places, they take the one furthest from the party,
        /// and greet the party coldly.
        /// </summary>
        public int KeepAwayAt { get; set; } = -10;

        public List<CompanionLifeData> Companions { get; set; } = new List<CompanionLifeData>();

        public CompanionLifeData For(string companionId) => Companions.FirstOrDefault(c => c.Companion == companionId);

        public IEnumerable<string> Check()
        {
            if (SeeRange <= 0)
            {
                yield return "companion lives: seeRange must be more than 0";
            }

            foreach (var life in Companions)
            {
                if (string.IsNullOrWhiteSpace(life.Companion) || string.IsNullOrWhiteSpace(life.Node))
                {
                    yield return "companion lives: each needs a companion and a node";
                }

                // Every hour of the day is covered, so a companion is always somewhere.
                for (var hour = 0; hour < 24; hour++)
                {
                    if (!life.Slots.Any(s => Covers(s, hour)))
                    {
                        yield return $"companion lives: {life.Companion} has nowhere to be at {hour}:00";
                        break;
                    }
                }

                foreach (var slot in life.Slots.Concat(life.Hides.SelectMany(h => h.Slots)).Where(s => s.Spots.Count == 0 && !s.Indoors))
                {
                    yield return $"companion lives: {life.Companion} {slot.From}-{slot.To} needs a spot";
                }
            }
        }

        public static bool Covers(CompanionSlotData slot, int hour) =>
            slot.From <= slot.To ? hour >= slot.From && hour < slot.To : hour >= slot.From || hour < slot.To;
    }

    public sealed class CompanionLifeData
    {
        public string Companion { get; set; }

        /// <summary>The Yarn node clicking them opens (World_...).</summary>
        public string Node { get; set; }

        /// <summary>
        /// The scene's own figure of them from before they joined (a townsperson under "People"), hidden once they have
        /// joined, so there are never two of them.
        /// </summary>
        public string TownFigure { get; set; }

        public List<CompanionSlotData> Slots { get; set; } = new List<CompanionSlotData>();

        /// <summary>Times the story sends them somewhere else (the first that applies wins).</summary>
        public List<CompanionHideData> Hides { get; set; } = new List<CompanionHideData>();
    }

    public sealed class CompanionSlotData
    {
        public int From { get; set; }

        public int To { get; set; }

        /// <summary>Scene spots (RoutineSpot IDs); more than one is a choice (and room to keep away).</summary>
        public List<string> Spots { get; set; } = new List<string>();

        /// <summary>Asleep or out of sight: no figure.</summary>
        public bool Indoors { get; set; }

        /// <summary>Words for where they are ("drilling at the Company's yard"; draft).</summary>
        public string Where { get; set; }
    }

    public sealed class CompanionHideData
    {
        /// <summary>All of these set...</summary>
        public List<string> WhenFlags { get; set; } = new List<string>();

        /// <summary>...and none of these.</summary>
        public List<string> UnlessFlags { get; set; } = new List<string>();

        public string Why { get; set; }

        public List<CompanionSlotData> Slots { get; set; } = new List<CompanionSlotData>();
    }
}
