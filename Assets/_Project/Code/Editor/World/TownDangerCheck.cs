using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Unity.Combat;
using Crpg.Unity.World;
using UnityEngine;

namespace Crpg.Editor.World
{
    /// <summary>
    /// H-16: which encounters in the open scene would tell a new game's party "This area is dangerous for your level":
    /// those it could walk into at the start (shown, not asleep, no story flag needed) that are planned above its level.
    /// The rule itself is <see cref="EncounterPlanner.WarnsNow"/>; this only reads the scene as a new game finds it.
    /// </summary>
    public static class TownDangerCheck
    {
        public static List<string> Warnings(ContentRegistry registry, int level)
        {
            var found = new List<string>();
            foreach (var marker in Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!registry.TryGet<EncounterData>(marker.EncounterId, out var encounter) || encounter.RequiresFlags.Count > 0)
                {
                    continue;
                }

                var plan = EncounterPlanner.Plan(encounter, registry, level, 1, Difficulty.Normal);
                var shown = ShownAtStart(marker.gameObject) && marker.GetComponentsInChildren<CombatantView>(true).Any();
                if (EncounterPlanner.WarnsNow(plan, marker.Dormant, shown))
                {
                    found.Add($"{marker.EncounterId} (level {encounter.MinLevel}+) at {marker.transform.position}");
                }
            }

            return found;
        }

        /// <summary>Active in the scene, and every flag gate above it shows its children while its flag is still unset.</summary>
        private static bool ShownAtStart(GameObject go)
        {
            if (!go.activeInHierarchy)
            {
                return false;
            }

            return go.GetComponentsInParent<FlagGate>(true).All(g => !g.ShowWhen);
        }
    }
}
