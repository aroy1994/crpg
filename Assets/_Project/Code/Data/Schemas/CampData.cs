using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// FF-12: the rest becomes a short scene (settings.camp): the party sits at a fire (or the inn's hearth, or the Grey
    /// Company's fire), cooks what it has, picks the watch and whether to tend wounds, and talks before it sleeps.
    /// </summary>
    public sealed class CampSettingsData
    {
        /// <summary>The scene's Yarn node.</summary>
        public string Node { get; set; } = "Camp_Scene";

        /// <summary>The kinds of rest spot, by area; anywhere else is "outdoors".</summary>
        public List<CampPlaceData> Places { get; set; } = new List<CampPlaceData>();

        /// <summary>A fire (a light named "Fire" or a hearth) this near is the party's; otherwise they light one.</summary>
        public double FireRange { get; set; } = 14;

        /// <summary>How far from the fire the party sits (meters).</summary>
        public double RingRadius { get; set; } = 2.2;

        /// <summary>Approval for the companion trusted with the first watch.</summary>
        public int WatchApproval { get; set; } = 1;

        public CampPlaceData PlaceFor(string areaId) =>
            Places.FirstOrDefault(p => p.AreaIds.Contains(areaId)) ?? Places.FirstOrDefault(p => p.AreaIds.Count == 0) ?? new CampPlaceData { Kind = "outdoors" };

        public IEnumerable<string> Check()
        {
            if (Places.Count(p => p.AreaIds.Count == 0) != 1)
            {
                yield return "camp: exactly one place with no areas (the outdoors)";
            }

            if (RingRadius <= 0 || FireRange <= 0)
            {
                yield return "camp: fireRange and ringRadius must be more than 0";
            }
        }
    }

    public sealed class CampPlaceData
    {
        /// <summary>"outdoors", "company" or "inn" (the Yarn scene words it by kind).</summary>
        public string Kind { get; set; }

        public List<string> AreaIds { get; set; } = new List<string>();

        /// <summary>The party lights its own fire here when there's none near.</summary>
        public bool LightsFire { get; set; }
    }
}
