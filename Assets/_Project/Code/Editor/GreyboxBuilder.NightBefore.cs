using Crpg.Game.Combat;
using Crpg.Unity.Combat;
using Crpg.Unity.Story;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Editor
{
    /// <summary>
    /// BB-2: "The Night Before" in Silverdell. The fight is in Lady Thorne's manor yard: the open ground between the
    /// main street and the manor's front door, walled west and east (about 85 x 75 ft), with the witnesses and the
    /// evidence chest in a line at the door. The raiders come in off the street by the mill; each ally group has its
    /// own corner. Everything here is hidden until the night comes (<see cref="NightBeforeDirector"/>).
    /// </summary>
    public static partial class GreyboxBuilder
    {
        public const string NightBeforeEncounter = "encounter.night-before";
        public const string NightBeforeSpawn = "night-before.yard";
        public const string NightBeforeStage = "night-before";

        /// <summary>The allies' holder: the morning after, the script sends them home (<c>hide night-before.allies</c>).</summary>
        public const string NightBeforeAllies = "night-before.allies";

        /// <summary>The encounter's figures and where each stands: raiders at the street, allies in the yard's corners.</summary>
        private static readonly (string creature, Vector3 at, bool ally)[] NightBeforeFigures =
        {
            ("creature.edwin-harrow", new Vector3(-45.5f, 0f, -0.5f), false),
            ("creature.hired-captain", new Vector3(-45.5f, 0f, -0.5f), false), // leads only if C1 dealt with Harrow: never both
            // Close round Harrow: a first try at x -48.5 put the hired sword by the mill, cut off from the yard.
            ("creature.hired-sword", new Vector3(-44.2f, 0f, -1f), false),
            ("creature.hollow-banner-thug", new Vector3(-46.8f, 0f, -1f), false),
            ("creature.hollow-banner-archer", new Vector3(-45.5f, 0f, -2.2f), false),
            ("creature.grey-company-veteran", new Vector3(-50f, 0f, 9f), true),
            ("creature.compact-miner", new Vector3(-52f, 0f, 12f), true),
            ("creature.compact-miner", new Vector3(-51f, 0f, 13.5f), true),
            ("creature.ada-moss", new Vector3(-42f, 0f, 9f), true),
            ("creature.town-watchman", new Vector3(-40.5f, 0f, 10.5f), true),
            ("creature.hollow-banner-cutthroat", new Vector3(-39f, 0f, 13f), true),
            ("creature.hollow-banner-cutthroat", new Vector3(-40f, 0f, 14.5f), true),
        };

        /// <summary>The witnesses at the manor door (target id, the name shown, the person they are dressed as, where).</summary>
        private static readonly (string target, string label, string dressedAs, Vector3 at)[] NightBeforeWitnesses =
        {
            ("vettel", "Mags Vettel", "Mags Vettel", new Vector3(-51f, 0f, 16.5f)),
            ("tarrow", "Jem Tarrow", "Jem Tarrow", new Vector3(-49.5f, 0f, 16.5f)),
            ("miner", "Rescued miner", "Gil Haddow", new Vector3(-48f, 0f, 16.5f)),
            ("holloway", "Bea Holloway", "Sergeant Bea Holloway", new Vector3(-41.8f, 0f, 16.5f)),
            ("tobs", "Tobs", "Tobs", new Vector3(-40.3f, 0f, 16.5f)),
        };

        private static readonly Vector3 NightBeforeChestAt = new Vector3(-44.6f, 0f, 15.2f);

        private static void SilverdellNightBefore(GameObject spawns)
        {
            var creatures = new string[NightBeforeFigures.Length];
            for (var i = 0; i < creatures.Length; i++)
            {
                creatures[i] = NightBeforeFigures[i].creature;
            }

            var marker = Encounter(NightBeforeEncounter, new Vector3(-46f, 0f, 8f), true, creatures);
            var views = marker.GetComponentsInChildren<CombatantView>();
            // Still under the marker, so the encounter's plan finds them.
            var allies = new GameObject("Allies");
            allies.transform.SetParent(marker.transform, false);
            allies.AddComponent<StageMarker>().Id = NightBeforeAllies;
            for (var i = 0; i < views.Length && i < NightBeforeFigures.Length; i++)
            {
                views[i].transform.position = NightBeforeFigures[i].at;
                // Raiders face up the yard, allies face the street.
                views[i].transform.rotation = Quaternion.Euler(0f, NightBeforeFigures[i].ally ? 180f : 0f, 0f);
                if (NightBeforeFigures[i].ally)
                {
                    views[i].transform.SetParent(allies.transform, true);
                    var data = new SerializedObject(views[i]);
                    data.FindProperty("side").enumValueIndex = (int)CombatSide.Allies;
                    data.FindProperty("color").colorValue = new Color(0.4f, 0.42f, 0.46f);
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            var spots = Root("Night Before Witnesses");
            foreach (var witness in NightBeforeWitnesses)
            {
                NightBeforeWitness(spots, witness.target, witness.label, witness.dressedAs, witness.at);
            }

            // The chest has no collider: it is hidden most of the game and must not leave a hole in the baked NavMesh.
            var chest = Box(spots, "Evidence Chest", NightBeforeChestAt + new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.6f, 0.6f), Mat("Evidence Chest", new Color(0.3f, 0.2f, 0.12f)));
            Object.DestroyImmediate(chest.GetComponent<Collider>());
            // CC-0b: the strongbox the evidence was found in (shut: it is what the riders came for), in place of the box.
            PropFor(chest, "strongbox", NightBeforeChestAt, 200f);
            Obstacle(chest, 0.5f, 0.6f);
            chest.AddComponent<NightBeforeSpot>().TargetId = "chest";
            chest.SetActive(false);

            Spawn(spawns, NightBeforeSpawn, new Vector3(-46f, 0f, 12.5f), 180f);
            var stage = new GameObject("Night Before Stage");
            stage.transform.position = new Vector3(-46f, 0f, 9f);
            stage.AddComponent<StageMarker>().Id = NightBeforeStage;

            var director = new GameObject("Night Before").AddComponent<NightBeforeDirector>();
            director.Marker = marker;
            director.Spots = spots.transform;
            director.Dressing = NightBeforeDressing();
            EditorUtility.SetDirty(director);
        }

        /// <summary>
        /// CC-0b: the yard made ready for the night (Blender 2 props): barricades either side of the drive, a cart
        /// thrown over by the west wall, torches on the ground. Dressing only: none of it has a collider or carves the
        /// NavMesh, and the drive from the footbridge (x -47.5 to -44.5) to the manor door is left open, so the
        /// riders' way in is what it was. Hidden until the night; null where the props aren't on the computer.
        /// </summary>
        private static GameObject NightBeforeDressing()
        {
            var dressing = Root("Night Before Dressing");
            // A barricade's front faces -z at yaw 0: toward the street the riders come from.
            DecorIfHere(dressing, "barricade_trestle", "Barricade West", new Vector3(-48.9f, 0f, 7.8f), 4f);
            DecorIfHere(dressing, "barricade_heap", "Barricade East", new Vector3(-42.6f, 0f, 7.6f), -6f);
            DecorIfHere(dressing, "cart_overturned", "Overturned Cart", new Vector3(-52f, 0f, 7.9f), 8f);
            DecorIfHere(dressing, "torches_scattered", "Dropped Torches", new Vector3(-44f, 0f, 1.6f), 30f);
            DecorIfHere(dressing, "torch_dropped_lit", "Dropped Torch", new Vector3(-47.3f, 0f, 6.9f), 70f);
            DecorIfHere(dressing, "torch_dropped_out", "Dead Torch", new Vector3(-43.6f, 0f, 10.4f), 200f);
            if (dressing.transform.childCount == 0)
            {
                Object.DestroyImmediate(dressing);
                return null;
            }

            dressing.SetActive(false);
            return dressing;
        }

        /// <summary>A witness who stands and doesn't fight: a dressed figure nobody talks to, hidden until the night.</summary>
        private static void NightBeforeWitness(GameObject parent, string targetId, string label, string dressedAs, Vector3 at)
        {
            var color = new Color(0.45f, 0.4f, 0.33f);
            var figure = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            TestMovementSceneBuilder.Place(figure, parent, label, at + new Vector3(0f, 1f, 0f), new Vector3(0.8f, 1f, 0.8f), Mat("Person " + dressedAs, color));
            Object.DestroyImmediate(figure.GetComponent<Collider>());
            Label(figure, label, at + new Vector3(0f, 2.8f, 0f), 0.7f);
            DressPerson(figure, dressedAs, color);
            Obstacle(figure, 0.45f, 2f);
            figure.AddComponent<NightBeforeSpot>().TargetId = targetId;
            figure.SetActive(false);
        }

        /// <summary>Raiders and defenders walk round it while it stands there (carved only when shown).</summary>
        private static void Obstacle(GameObject go, float radius, float height)
        {
            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Capsule;
            obstacle.radius = radius;
            obstacle.height = height;
            obstacle.center = Vector3.zero;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
        }
    }
}
