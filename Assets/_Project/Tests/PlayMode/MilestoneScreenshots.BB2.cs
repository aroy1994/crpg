#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Unity.Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>BB-2: "The Night Before". The raid as it starts in Lady Thorne's manor yard, with every ally and witness earned.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator BB2_TheNightBefore()
        {
            UseFixedGameViewSize(1920, 1080);
            var party = NightBeforeSceneTests.BeforeTheCouncil("flag.m5-vettel-custody", "flag.s4-recruited", "flag.s1-tarrow-confessed");
            party.Flags.Set("flag.m3-miners-saved", 2);
            yield return NightBeforeSceneTests.RestAtTheLuckyStrike();
            yield return OpeningSceneTests.Talk("the riders", OpeningSceneTests.Prefer("Hold the yard"));
            var combat = Object.FindAnyObjectByType<CombatController>();
            yield return OpeningSceneTests.WaitFor(() => combat.InCombat, "the raid to start");
            yield return ShadersReady();
            yield return new WaitForSeconds(2f);

            // A checking line for the log: is every fighter standing on walkable ground, and can the raiders reach the door?
            var door = new Vector3(-44.6f, 0f, 15.2f);
            foreach (var view in Object.FindObjectsByType<CombatantView>(FindObjectsInactive.Exclude))
            {
                var at = view.transform.position;
                var on = NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas);
                var path = new NavMeshPath();
                var reach = on && NavMesh.SamplePosition(door, out var doorHit, 3f, NavMesh.AllAreas) && NavMesh.CalculatePath(hit.position, doorHit.position, NavMesh.AllAreas, path);
                Debug.Log($"BB2 footing {view.name} at {at} onMesh {on} off by {(on ? Vector3.Distance(at, hit.position) : -1f):0.00} path to door {(reach ? path.status.ToString() : "none")}");
            }

            yield return CaptureJpg("BB-2-1");
        }
    }
}
#endif
