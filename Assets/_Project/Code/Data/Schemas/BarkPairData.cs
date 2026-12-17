using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// DD-9: a short exchange between two townsfolk, overheard when the party passes two people standing near each
    /// other. Lines alternate between speaker A and B (or follow each line's Speaker). Flags choose when it can play,
    /// like a bark set.
    /// </summary>
    public sealed class BarkPairData : ContentItem
    {
        /// <summary>Where it can be heard (an area ID); empty for anywhere in a town.</summary>
        public string AreaId { get; set; }

        public List<BarkPairLineData> Lines { get; set; } = new List<BarkPairLineData>();

        public List<string> RequiresFlags { get; set; } = new List<string>();

        public List<string> RequiresNotFlags { get; set; } = new List<string>();

        public override IEnumerable<string> CheckFields()
        {
            if (Lines.Count < 2)
            {
                yield return "a pair needs at least two lines";
            }

            foreach (var line in Lines)
            {
                if (line.Speaker != "A" && line.Speaker != "B")
                {
                    yield return $"\"{line.Text}\": speaker must be A or B";
                }

                if (string.IsNullOrWhiteSpace(line.Text) || line.Text.Split(' ').Length > 20)
                {
                    yield return $"\"{line.Text}\": a line is 1 to 20 words";
                }
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var id in RequiresFlags.Concat(RequiresNotFlags))
            {
                yield return new ContentReference("requiresFlags", id, typeof(FlagData));
            }

            if (!string.IsNullOrEmpty(AreaId))
            {
                yield return new ContentReference("areaId", AreaId, typeof(AreaData));
            }
        }
    }

    public sealed class BarkPairLineData
    {
        /// <summary>"A" or "B".</summary>
        public string Speaker { get; set; } = "A";

        public string Text { get; set; }
    }
}
