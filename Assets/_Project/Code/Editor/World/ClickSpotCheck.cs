using System.Collections.Generic;
using System.Linq;
using Crpg.Unity.Movement;
using Crpg.Unity.World;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor.World
{
    /// <summary>
    /// H-15: in the open scene, every activity spot (and, where the town's touch boxes go on, every seat the party can
    /// use) can be pointed at from the game camera: it has a click box the hover ray sees, a name to show beside the
    /// pointer, and nothing solid or clickable stands over it. The chapel's altar, candles and tithe box once gave no
    /// tip at all. The camera never turns, so a spot hidden from its one angle is hidden for good.
    /// </summary>
    public static class ClickSpotCheck
    {
        public const float DefaultPitch = 50f;
        public const float DefaultYaw = 45f;

        /// <summary>The problems found (empty: every spot can be pointed at).</summary>
        public static List<string> Check(ICollection<string> seatKinds)
        {
            Physics.SyncTransforms();
            var look = LookDirection();
            var problems = new List<string>();
            foreach (var spot in Object.FindObjectsByType<ActivitySpot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                problems.AddRange(CheckOne(spot.gameObject, spot.Id, look));
            }

            // The touch boxes go on at run time, wherever the party explores (its controller brings the weather, and
            // with it the touch director).
            if (seatKinds == null || Object.FindAnyObjectByType<Crpg.Unity.Exploration.ExplorationController>(FindObjectsInactive.Include) == null)
            {
                return problems;
            }

            foreach (var use in Object.FindObjectsByType<UseSpot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(u => seatKinds.Contains(u.Kind) && !TouchDirector.AtAnActivity(u)))
            {
                // As TouchDirector.Install does it, taken off again after the look (the scene isn't saved).
                var added = new List<Component>();
                if (use.GetComponent<Collider>() == null)
                {
                    var box = use.gameObject.AddComponent<BoxCollider>();
                    box.isTrigger = true;
                    box.center = TouchDirector.SeatBoxCenter;
                    box.size = TouchDirector.SeatBoxSize;
                    added.Add(box);
                }

                var interactable = use.GetComponent<Interactable>();
                if (interactable == null)
                {
                    interactable = use.gameObject.AddComponent<Interactable>();
                    added.Add(interactable);
                }

                interactable.MakeTouch(TouchDirector.SeatName(use.Kind));
                Physics.SyncTransforms();
                problems.AddRange(CheckOne(use.gameObject, use.Id, look));
                for (var i = added.Count - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(added[i]);
                }
            }

            return problems;
        }

        /// <summary>The ids of the activity spots placed in the open scene.</summary>
        public static IEnumerable<string> PlacedActivityIds() =>
            Object.FindObjectsByType<ActivitySpot>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(s => s.Id);

        /// <summary>The way the scene's camera looks (its rig's pitch and yaw).</summary>
        public static Vector3 LookDirection()
        {
            var pitch = DefaultPitch;
            var yaw = DefaultYaw;
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>(FindObjectsInactive.Include);
            if (rig != null)
            {
                var data = new SerializedObject(rig);
                pitch = data.FindProperty("pitch")?.floatValue ?? pitch;
                yaw = data.FindProperty("yaw")?.floatValue ?? yaw;
            }

            return Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
        }

        private static IEnumerable<string> CheckOne(GameObject go, string id, Vector3 look)
        {
            var interactable = go.GetComponent<Interactable>();
            if (interactable == null)
            {
                yield return $"{id}: no Interactable, so nothing happens under the pointer";
                yield break;
            }

            if (string.IsNullOrWhiteSpace(interactable.HoverText))
            {
                yield return $"{id}: no name to show beside the pointer";
            }

            var colliders = go.GetComponentsInChildren<Collider>().Where(c => c.enabled).ToList();
            if (colliders.Count == 0)
            {
                yield return $"{id}: no click box";
                yield break;
            }

            foreach (var collider in colliders.Where(c => (Physics.DefaultRaycastLayers & (1 << c.gameObject.layer)) == 0))
            {
                yield return $"{id}: {collider.name} is on layer {LayerMask.LayerToName(collider.gameObject.layer)}, which the hover ray skips";
            }

            var main = go.GetComponent<Collider>() ?? colliders[0];
            var bounds = main.bounds;
            // Inside something else to click, the pointer finds that one first. (Inside plain scenery is the rays' business:
            // the hover ray passes scenery that isn't near the ground.)
            var inside = Physics.OverlapSphere(bounds.center, 0.05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
                .FirstOrDefault(c => !c.transform.IsChildOf(go.transform) && WorldPick.IsActor(c) && !Moves(c));
            if (inside != null)
            {
                yield return $"{id}: its click box sits inside the click box of {Path(inside.transform)}";
            }

            // The middle, higher up, and near the top: one of them is enough for the player to find it.
            var aims = new[] { bounds.center, bounds.center + new Vector3(0f, bounds.extents.y * 0.5f, 0f), bounds.center + new Vector3(0f, bounds.extents.y * 0.9f, 0f) };
            string blocked = null;
            foreach (var aim in aims)
            {
                blocked = Blocker(new Ray(aim - (look * 40f), look), go);
                if (blocked == null)
                {
                    break;
                }
            }

            if (blocked != null)
            {
                yield return $"{id}: the camera can't point at it ({blocked})";
            }
        }

        /// <summary>
        /// Walks the hover ray as WorldPick does: null when it reaches the spot, otherwise what stops it first. Scenery
        /// that fades and the party (WorldPick looks past them) don't count.
        /// </summary>
        private static string Blocker(Ray ray, GameObject target)
        {
            foreach (var hit in Physics.RaycastAll(ray, 500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide).OrderBy(h => h.distance))
            {
                var collider = hit.collider;
                if (collider.transform.IsChildOf(target.transform))
                {
                    return null;
                }

                if (collider.GetComponentInParent<Fadeable>() != null || Moves(collider))
                {
                    continue;
                }

                if (WorldPick.IsActor(collider))
                {
                    return "covered by " + Path(collider.transform);
                }

                if (!collider.isTrigger && WorldPick.NearGround(hit.point))
                {
                    return "hidden behind " + Path(collider.transform);
                }
            }

            return "the ray never reaches it";
        }

        /// <summary>
        /// Someone who walks about (the party, townsfolk, a creature): where the editor left them isn't where they'll
        /// stand, and the hover ray looks past the party anyway.
        /// </summary>
        private static bool Moves(Collider collider) =>
            collider.GetComponentInParent<PartyMember>() != null || collider.GetComponentInParent<NamedLife>() != null
            || collider.GetComponentInParent<Crpg.Unity.Combat.CombatantView>() != null;

        private static string Path(Transform t)
        {
            var parts = new List<string>();
            for (var i = 0; i < 3 && t != null; i++, t = t.parent)
            {
                parts.Insert(0, t.name);
            }

            return string.Join("/", parts);
        }
    }
}
