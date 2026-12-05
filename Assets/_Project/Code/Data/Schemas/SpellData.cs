using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    public sealed class SpellData : ContentItem
    {
        /// <summary>Spell rank 1–10; 0 for a cantrip.</summary>
        [JsonProperty(Required = Required.Always)]
        public int Rank { get; set; }

        /// <summary>Traditions that can cast it: arcane, divine, occult, primal. Empty for focus spells.</summary>
        public List<string> Traditions { get; set; } = new List<string>();

        /// <summary>Focus spell (cast with Focus Points, granted by a class feature or feat).</summary>
        public bool IsFocus { get; set; }

        /// <summary>Action counts it can be cast with, e.g. [1, 2, 3] for a spell with variable actions.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<int> CastActions { get; set; }

        public string Range { get; set; }

        public string Area { get; set; }

        public string Targets { get; set; }

        /// <summary>Save or defense, e.g. "basic fortitude", "will", "ac".</summary>
        public string Defense { get; set; }

        public string Duration { get; set; }

        public List<HeightenData> Heightened { get; set; } = new List<HeightenData>();

        public bool IsCantrip => Rank == 0;

        public override IEnumerable<string> CheckFields()
        {
            if (Rank < 0 || Rank > 10)
            {
                yield return "rank must be 0 (cantrip) to 10";
            }

            if (CastActions.Count == 0)
            {
                yield return "castActions needs at least one action count";
            }

            foreach (var m in Checks.Each(CastActions, a => a >= 1 && a <= 3, a => $"castActions: {a} must be 1 to 3"))
            {
                yield return m;
            }

            foreach (var m in Checks.Each(Traditions, Known.Traditions.Contains, t => $"traditions: unknown tradition \"{t}\""))
            {
                yield return m;
            }

            if (!IsFocus && Traditions.Count == 0)
            {
                yield return "a spell that isn't a focus spell needs at least one tradition";
            }
        }
    }

    public sealed class HeightenData
    {
        /// <summary>"+1" for every rank above the base, or a specific rank such as "3".</summary>
        [JsonProperty(Required = Required.Always)]
        public string Step { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Description { get; set; }
    }
}
