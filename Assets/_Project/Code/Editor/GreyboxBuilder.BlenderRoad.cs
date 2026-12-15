using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// AA-2 (town): the Burnt Mill road dressed with the Blender sets (see GreyboxBuilder.BlenderTown.cs for the
    /// helpers and the rules). The mill's greybox walls keep their colliders and places; house-kit walls, tinted with
    /// soot, are what you see. A log bridge and a rowboat on the stream, rail fences, a wayside Sun shrine and the
    /// deserters' takings by the fire.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        private static void BurntMillBlenderRoad(GameObject env, GameObject dressing, Vector3 mill, Vector3 camp)
        {
            if (TownModel(TownFences, "fence_post_round") == null || TownModel(TownHouseKit, "house_wall_plain") == null)
            {
                Debug.LogWarning("AA-2: the Blender models aren't in this checkout (Art/Generated/Blender): the Burnt Mill keeps its old dressing.");
                return;
            }

            _townMissing = 0;
            TownBurntShell(env, mill);

            // Rail fences along the road: the east verge from the Silverdell end, and on from the bot's broken fence on
            // the west. The road itself (x -3 to 3) and the way into the mill yard stay open.
            TownFence(env, "Road east", new Vector3(4.2f, 0f, -15f), new Vector3(4.2f, 0f, -9f), "fence_rail_panel", "fence_post_round");
            TownFence(env, "Road west", new Vector3(-5.5f, 0f, 9.5f), new Vector3(-5.5f, 0f, 13.5f), "fence_rail_panel", "fence_post_round");

            // The mill stream (x 12 to 15): a log footbridge to the far bank, and a rowboat with its mooring post
            // north of the mill. For the eye: the ground is flat and the stream is walked through, as before.
            TownPiece(dressing, TownBridges, "bridge_log", new Vector3(13.5f, 0.05f, -4.5f));
            TownPiece(dressing, TownDocks, "dock_rowboat", new Vector3(13.4f, 0.15f, 11.6f), 80f);
            TownPiece(dressing, TownDocks, "dock_bollard", new Vector3(11.5f, 0f, 11.4f));

            // A wayside Sun shrine on the west verge, facing the road.
            TownBlock(env, TownSun, "sun_shrine_small", new Vector3(-5.6f, 0f, -11.5f), 90f);

            TownLoose(dressing, TownClutter,
                ("candle_dish_clay", -4.75f, 0f, -11.3f, 0f), ("bowl_clay", -4.8f, 0f, -11.75f, 0f),
                // The tolls Holloway's band takes, by the crate and the chest at the fire (the kit crate's top is 0.92 m).
                ("strongbox_iron", camp.x + 4f, 0f, camp.z + 1.4f, 15f), ("barrel", camp.x + 4.6f, 0f, camp.z + 0.8f, 0f), ("barrel", camp.x + 4.25f, 0f, camp.z + 0.45f, 30f),
                ("sack_tied", camp.x + 2.1f, 0f, camp.z + 0.1f, 0f), ("sack_slumped", camp.x + 2.55f, 0f, camp.z - 0.5f, 40f),
                ("coin_pile_mixed", camp.x + 2.8f, 0.93f, camp.z + 1.2f, 0f), ("purse_open", camp.x + 2.6f, 0.93f, camp.z + 1.35f, 0f),
                ("waterskin", camp.x - 1.7f, 0f, camp.z + 0.9f, 0f), ("pan_iron", camp.x + 0.9f, 0f, camp.z - 0.7f, 30f), ("tankard_wood", camp.x - 0.8f, 0f, camp.z + 0.8f, 0f),
                ("axe_felling", camp.x + 2.4f, 0f, camp.z - 1.9f, 20f),
                // By the taken cart, off the road.
                ("hay_bale", -8f, 0f, -7.4f, 20f), ("crate_open", -5.3f, 0f, -7.2f, 10f), ("sack_tied", -5.6f, 0f, -6.5f, 0f),
                // Left in the ruin, on the footing (its top is 0.5 m).
                ("bucket", mill.x - 3f, 0.5f, mill.z - 2f, 0f), ("sack_slumped", mill.x - 1.8f, 0.5f, mill.z + 1.6f, 0f), ("barrel", mill.x + 2.8f, 0.5f, mill.z + 2.4f, 0f),
                ("crate_small", mill.x + 2.6f, 0.5f, mill.z + 1.6f, 30f));

            if (_townMissing > 0)
            {
                Debug.LogWarning($"AA-2: {_townMissing} Blender pieces were not found at the Burnt Mill (see the names in GreyboxBuilder.BlenderRoad.cs).");
            }
        }

        /// <summary>
        /// The mill as a burnt shell: house-kit walls on the stone footing along the three greybox walls (which lose
        /// their renderers and keep blocking), full height at the north corners and down to 0.9 m stumps toward the
        /// yard, with the hearth and its chimney stack still standing inside the north wall.
        /// </summary>
        private static void TownBurntShell(GameObject env, Vector3 mill)
        {
            foreach (var wall in new[] { "Mill Wall North", "Mill Wall East", "Mill Wall West Stub" })
            {
                var box = env.transform.Find(wall);
                if (box != null)
                {
                    HideRenderer(box.gameObject);
                }
            }

            // One group, so the whole shell fades together when it hides the party. The footing's top is 0.5 m.
            var shell = TownGroup(env, "Burnt Mill Shell", mill + new Vector3(0f, 0.5f, 0f), 0f, true);
            GameObject Part(string piece, float x, float y, float z, float turn, float soot)
            {
                var part = TownPiece(shell, TownHouseKit, piece, new Vector3(x, y, z), turn, true);
                TownChar(part, soot);
                return part;
            }

            // North wall (the greybox wall is at z +3.3, x -4 to 4): outer face north.
            Part("house_wall_plain", -3f, 0f, 3.3f, 0f, 0.34f);
            Part("house_wall_window", -1f, 0f, 3.3f, 0f, 0.3f);
            Part("house_wall_plain_low", 1f, 0f, 3.3f, 0f, 0.3f);
            Part("house_wall_brick", 3f, 0f, 3.3f, 0f, 0.36f);
            // East wall (x +3.8, z -3.5 to 3.5): outer face east, falling to stumps toward the yard.
            Part("house_wall_wattle", 3.8f, 0f, 2.3f, 90f, 0.32f);
            Part("house_wall_plain_low", 3.8f, 0f, 0.3f, 90f, 0.3f);
            Part("house_wall_doorway_low", 3.8f, 0f, -1.7f, 90f, 0.3f);
            // West stub (x -3.8, z 0.5 to 3.5): outer face west.
            Part("house_wall_plain_low", -3.8f, 0f, 2.3f, 270f, 0.3f);
            Part("house_corner_post", -3.8f, 0f, 3.3f, 0f, 0.26f);
            Part("house_corner_post", 3.8f, 0f, 3.3f, 0f, 0.26f);
            Part("house_corner_post_low", 3.8f, 0f, -2.7f, 0f, 0.26f);
            Part("house_corner_post_low", -3.8f, 0f, 1.3f, 0f, 0.26f);
            // The hearth against the north wall, mouth to the yard, and two lengths of chimney on it (stone: less soot).
            var hearth = Part("house_hearth", 0f, 0f, 2.5f, 180f, 0.5f);
            Part("house_chimney", 0f, 1.2f, 2.5f, 0f, 0.5f);
            Part("house_chimney", 0f, 2.8f, 2.5f, 0f, 0.45f);
            if (hearth != null)
            {
                // It stands on the footing: this only shapes the NavMesh up there.
                var bounds = TownBounds(hearth);
                var box = hearth.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
            }
        }

        /// <summary>
        /// Soot: a darker copy of the piece's own material (same baked maps, tinted and greyed). The textures and
        /// Y-1's materials are not changed; the copies live with the greybox materials.
        /// </summary>
        private static void TownChar(GameObject piece, float soot)
        {
            if (piece == null)
            {
                return;
            }

            foreach (var renderer in piece.GetComponentsInChildren<Renderer>())
            {
                var source = renderer.sharedMaterial;
                if (source == null)
                {
                    continue;
                }

                var name = $"Charred {Mathf.RoundToInt(soot * 100f)} {source.name}";
                var path = $"{AssetFolder}/Materials/{name}.mat";
                var charred = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (charred == null)
                {
                    charred = new Material(source);
                    AssetDatabase.CreateAsset(charred, path);
                }
                else
                {
                    charred.shader = source.shader;
                    charred.CopyPropertiesFromMaterial(source);
                }

                charred.SetColor("_BaseColor", new Color(soot, soot * 0.94f, soot * 0.88f));
                charred.SetFloat("_Saturation", 0.55f);
                EditorUtility.SetDirty(charred);
                renderer.sharedMaterial = charred;
            }
        }
    }
}
