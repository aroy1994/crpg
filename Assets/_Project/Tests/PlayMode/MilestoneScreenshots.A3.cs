#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Movement;
using Crpg.Unity.Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>A-3: a Stride preview across difficult terrain, and a party member Delaying.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator A3_DifficultTerrainAndDelay()
        {
            var combat = (CombatController)null;
            yield return VanceTurnNearEnemies(c => combat = c);
            var vance = combat.ActiveCombatant;
            var view = combat.ViewOf(vance);
            var foe = combat.Encounter.FoesOf(vance).Where(f => f.InTheFight).OrderBy(f => CombatGeometry.Distance(vance, f)).First();

            // A patch of rubble behind Vance (away from the foe), shown as a flat brown slab for the picture.
            var away = view.transform.position - combat.ViewOf(foe).transform.position;
            away.y = 0f;
            away.Normalize();
            var middle = view.transform.position + (away * 3f);
            var target = view.transform.position + (away * 6f);
            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(slab.GetComponent<Collider>());
            slab.transform.position = new Vector3(middle.x, 0.02f, middle.z);
            slab.transform.rotation = Quaternion.LookRotation(away);
            slab.transform.localScale = new Vector3(4f, 0.04f, 2.5f);
            slab.GetComponent<Renderer>().material.color = new Color(0.45f, 0.33f, 0.2f);
            var zone = slab.AddComponent<DifficultTerrainZone>();
            zone.Size = new Vector2(4f, 2.5f);
            combat.Encounter.TerrainAreas.Add(zone.ToArea(combat.Feet));

            var start = combat.Encounter.Terrain.PathLengthFeet(vance.Position, new GroundPoint(combat.Feet.ToFeet(target.x), combat.Feet.ToFeet(target.z)));
            Assert.Greater(DifficultTerrain.ExtraFeet(combat.Encounter, vance, vance.Position, new GroundPoint(combat.Feet.ToFeet(target.x), combat.Feet.ToFeet(target.z))), 0f, $"the path ({start} ft) crosses the rubble");

            combat.ChooseAction(CombatActions.Stride);
            for (var i = 0; i < 20; i++)
            {
                PointMouseAt(Camera.main.WorldToScreenPoint(target));
                yield return null;
            }

            yield return new WaitForSeconds(0.3f);
            StringAssert.Contains("difficult terrain", combat.HoverText);
            yield return CaptureWithUi("A-3-1");

            // Vance Delays: out of the order until the player clicks the tile to bring him back.
            combat.CancelPendingAction();
            PointMouseAt(new Vector2(10f, 10f));
            Assert.IsNull(combat.WhyCantDelay);
            combat.DelayPlayerTurn();
            yield return WaitUntil(() => !combat.IsBusy && combat.IsPlayerTurn && combat.ActiveCombatant != vance, 20f);
            Assert.IsTrue(vance.IsDelaying);
            combat.ToggleReturnFromDelay(vance);
            yield return new WaitForSeconds(0.4f);
            yield return CaptureWithUi("A-3-2");
        }
    }
}

#endif
