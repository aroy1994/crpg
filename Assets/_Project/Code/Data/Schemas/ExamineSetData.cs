using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// DD-6: short examine lines for one scene's key objects (the chapel altar, the burned cart, the ward-marks).
    /// Right-clicking the object shows its line in the hint box. Each line has its own permanent examine.* id, so the
    /// world-building chat can review them one by one.
    /// </summary>
    public sealed class ExamineSetData : ContentItem
    {
        /// <summary>The scene the objects stand in.</summary>
        public string Scene { get; set; }

        public List<ExamineData> Lines { get; set; } = new List<ExamineData>();

        public override IEnumerable<string> CheckFields()
        {
            if (string.IsNullOrWhiteSpace(Scene))
            {
                yield return "Scene: needed.";
            }

            foreach (var line in Lines ?? new List<ExamineData>())
            {
                if (string.IsNullOrWhiteSpace(line.Id) || !line.Id.StartsWith("examine."))
                {
                    yield return $"\"{line.Id}\": an examine line id starts with \"examine.\".";
                }

                if (string.IsNullOrWhiteSpace(line.Target) || string.IsNullOrWhiteSpace(line.Text))
                {
                    yield return $"{line.Id}: needs a target object and its text.";
                }
            }

            foreach (var twice in (Lines ?? new List<ExamineData>()).GroupBy(l => l.Id).Where(g => g.Count() > 1))
            {
                yield return $"\"{twice.Key}\" is listed twice.";
            }
        }
    }

    /// <summary>DD-6: one examine line.</summary>
    public sealed class ExamineData
    {
        /// <summary>Permanent: "examine.chapel-altar".</summary>
        public string Id { get; set; }

        /// <summary>The scene object it belongs to, by name (the first match; a path "Parent/Child" for a repeated name).</summary>
        public string Target { get; set; }

        /// <summary>What the object is called (shown before the line).</summary>
        public string Name { get; set; }

        /// <summary>One to three sentences in the setting's voice.</summary>
        public string Text { get; set; }

        /// <summary>GG-5: a live board read after the line ("silver": the assayer's price for ore); null for none.</summary>
        public string Board { get; set; }
    }
}
