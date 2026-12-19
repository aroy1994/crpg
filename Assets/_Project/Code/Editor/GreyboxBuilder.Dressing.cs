using System;
using System.IO;
using Crpg.Unity.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// X-3 (Batch 7): a less bare world. Places pieces from the bot computer's world kits (Art/Generated/Bot/World/), lays
    /// script-painted cobbles, and lays figures down where a person is hurt and lying.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        private const string BotWorld = KitLibrary.GeneratedFolder + "/Bot/World";
        private const string GroundTextures = KitLibrary.GeneratedFolder + "/Textures/Ground";

        /// <summary>The bot kits' FBX are laptop-only (docs/storage.md): on a machine without them, pieces are skipped.</summary>
        private static GameObject BotModel(string kit, string piece)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>($"{BotWorld}/{kit}/Models/{piece}.fbx");
        }

        /// <summary>
        /// Places one bot kit piece. Solid pieces (on walkable ground, big enough to bump into) get a box collider from
        /// their bounds, so the NavMesh bake keeps the party out of them; the rest are decoration only. The bot will add
        /// proper colliders and LODs later: replace these then.
        /// </summary>
        private static GameObject Bot(GameObject parent, string kit, string piece, Vector3 at, float yaw = 0f, float scale = 1f, bool solid = false)
        {
            var model = BotModel(kit, piece);
            if (model == null)
            {
                return null;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent.transform);
            go.name = piece;
            // Keep the FBX root's own import rotation and scale (Blender's axis fix), and turn it about the vertical.
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f) * model.transform.localRotation);
            go.transform.localScale = model.transform.localScale * scale;
            foreach (var renderer in go.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }

            if (solid)
            {
                var bounds = new Bounds(at, Vector3.zero);
                foreach (var renderer in go.GetComponentsInChildren<Renderer>())
                {
                    bounds.Encapsulate(renderer.bounds);
                }

                var box = go.AddComponent<BoxCollider>();
                box.center = go.transform.InverseTransformPoint(bounds.center);
                var size = go.transform.InverseTransformVector(bounds.size);
                box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            }

            return go;
        }

        /// <summary>Like Scatter, with bot kit pieces: small things on open ground, never where anything blocks.</summary>
        private static void BotScatter(GameObject parent, Rect area, float spacing, float chance, (string kit, string piece)[] pieces, Func<float, float, bool> allowed, float clearance = 1f, float scaleMin = 0.85f, float scaleMax = 1.2f)
        {
            Physics.SyncTransforms();
            for (var x = area.xMin; x < area.xMax; x += spacing)
            {
                for (var z = area.yMin; z < area.yMax; z += spacing)
                {
                    var jx = x + ((Hash(x * 1.3f, z) - 0.5f) * spacing);
                    var jz = z + ((Hash(z, x * 1.3f) - 0.5f) * spacing);
                    if (Hash(jx * 0.9f, jz * 1.9f) > chance || !allowed(jx, jz))
                    {
                        continue;
                    }

                    if (Physics.OverlapBox(new Vector3(jx, 1f, jz), new Vector3(clearance, 0.9f, clearance), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Length > 0)
                    {
                        continue;
                    }

                    var (kit, piece) = pieces[(int)(Hash(jz * 1.1f, jx * 2.7f) * pieces.Length) % pieces.Length];
                    Bot(parent, kit, piece, new Vector3(jx, 0f, jz), Hash(jx, jz * 3f) * 360f, Mathf.Lerp(scaleMin, scaleMax, Hash(jx * 0.3f, jz * 2.1f)));
                }
            }
        }

        // ---- Cobbles ----

        /// <summary>
        /// A strip of cobbles laid over the painted ground. The texture runs 5 m a tile along the strip and spans its
        /// width once; stones go missing toward the sides, so the edge is ragged rather than ruled.
        /// </summary>
        private static GameObject Cobbles(GameObject parent, string name, Rect rect, bool alongX = true)
        {
            var mesh = new Mesh { name = name };
            var y = 0.012f;
            var length = alongX ? rect.width : rect.height;
            var a = new Vector3(rect.xMin, y, rect.yMin);
            var b = new Vector3(rect.xMax, y, rect.yMin);
            var c = new Vector3(rect.xMax, y, rect.yMax);
            var d = new Vector3(rect.xMin, y, rect.yMax);
            mesh.vertices = new[] { a, b, c, d };
            // CC-1.3: the library's cobbles when they are on this computer. The ground shader lays them in world
            // metres and cuts the ragged edge itself: it wants each corner's distance into the strip (UV0, metres)
            // and the strip's size (UV1).
            var library = Blender2Ground.Surface(Blender2Surfaces.Cobbles);
            if (library != null)
            {
                var size = new Vector2(rect.width, rect.height);
                mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(rect.width, 0f), new Vector2(rect.width, rect.height), new Vector2(0f, rect.height) };
                mesh.uv2 = new[] { size, size, size, size };
            }
            else
            {
                mesh.uv = alongX
                    ? new[] { new Vector2(0f, 0f), new Vector2(length / 5f, 0f), new Vector2(length / 5f, 1f), new Vector2(0f, 1f) }
                    : new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(length / 5f, 1f), new Vector2(length / 5f, 0f) };
            }

            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            KitLibrary.EnsureFolder(GeneratedMeshes);
            var path = $"{GeneratedMeshes}/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);

            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = library != null ? library : CobbleMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private static Material CobbleMaterial()
        {
            var path = $"{KitLibrary.MaterialFolder}/Old Dell Cobbles.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", CobbleTexture());
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetFloat("_Smoothness", 0.12f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// Painted-style cobbles made by script: rounded stones (cells around jittered points), lit from the top left,
        /// each a slightly different warm grey, in dark earth. Wraps along u; stones thin out toward v = 0 and v = 1.
        /// </summary>
        private static Texture2D CobbleTexture()
        {
            var path = $"{GroundTextures}/old-dell-cobbles.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                return existing;
            }

            const int size = 512;
            const int cells = 26;
            var points = new Vector2[cells, cells];
            var rng = new System.Random(1207);
            for (var i = 0; i < cells; i++)
            {
                for (var j = 0; j < cells; j++)
                {
                    // Rows offset like laid setts, with some wander.
                    points[i, j] = new Vector2(i + 0.5f + ((j % 2) * 0.35f) + ((float)rng.NextDouble() - 0.5f) * 0.45f, j + 0.5f + ((float)rng.NextDouble() - 0.5f) * 0.4f);
                }
            }

            var pixels = new Color32[size * size];
            for (var py = 0; py < size; py++)
            {
                for (var px = 0; px < size; px++)
                {
                    var p = new Vector2(px * cells / (float)size, py * cells / (float)size);
                    var cx = (int)p.x;
                    var cy = (int)p.y;
                    var best = float.MaxValue;
                    var second = float.MaxValue;
                    var bestCell = Vector2Int.zero;
                    var bestPoint = Vector2.zero;
                    for (var dx = -2; dx <= 2; dx++)
                    {
                        for (var dy = -1; dy <= 1; dy++)
                        {
                            var ix = cx + dx;
                            var iy = cy + dy;
                            if (iy < 0 || iy >= cells)
                            {
                                continue;
                            }

                            // Wrap along u only, so the strip tiles along its length.
                            var wrapped = ((ix % cells) + cells) % cells;
                            var point = points[wrapped, iy] + new Vector2(ix - wrapped, 0f);
                            var dist = Vector2.Distance(p, point);
                            if (dist < best)
                            {
                                second = best;
                                best = dist;
                                bestCell = new Vector2Int(wrapped, iy);
                                bestPoint = point;
                            }
                            else if (dist < second)
                            {
                                second = dist;
                            }
                        }
                    }

                    var edge = second - best;
                    var seed = Hash(bestCell.x * 3.1f, bestCell.y * 7.7f);
                    var v = (bestCell.y + 0.5f) / cells;
                    var missing = Mathf.Min(v, 1f - v) < 0.06f + (0.14f * Hash(bestCell.y * 1.9f, bestCell.x * 0.7f));
                    Color color;
                    var alpha = 1f;
                    if (edge < 0.09f)
                    {
                        // Dark earth between the stones.
                        color = new Color(0.2f, 0.17f, 0.13f) * (0.85f + (0.3f * Mathf.PerlinNoise(px * 0.05f, py * 0.05f)));
                        alpha = missing ? 0f : 1f;
                    }
                    else if (missing)
                    {
                        color = new Color(0.2f, 0.17f, 0.13f);
                        alpha = 0f;
                    }
                    else
                    {
                        var stone = Color.Lerp(new Color(0.46f, 0.43f, 0.39f), new Color(0.56f, 0.5f, 0.42f), seed);
                        stone = Color.Lerp(stone, new Color(0.38f, 0.4f, 0.36f), Hash(seed * 9f, 1f) * 0.35f); // a little moss
                        // Rounded: darker toward the joints, lighter on the side facing the top-left light.
                        var dome = Mathf.Clamp01((edge - 0.09f) / 0.35f);
                        var toward = (p - bestPoint).normalized;
                        var lit = Vector2.Dot(toward, new Vector2(-0.6f, 0.8f)) * 0.12f * (1f - dome);
                        color = stone * (0.72f + (0.28f * dome) + lit + ((Mathf.PerlinNoise(px * 0.15f, py * 0.15f) - 0.5f) * 0.08f));
                    }

                    pixels[(py * size) + px] = new Color(color.r, color.g, color.b, alpha);
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.SetPixels32(pixels);
            texture.Apply();
            KitLibrary.EnsureFolder(GroundTextures);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---- People lying down ----

        /// <summary>
        /// X-3: a hurt person lying on their back, in place of a capsule on its side. The capsule stays, unseen, for the
        /// click and the dialogue; the figure is dressed from the person's portrait.
        /// </summary>
        private static void DressLying(GameObject capsule, string name, Vector3 feet, float headYaw)
        {
            var portrait = PortraitFor(name);
            if (portrait == null)
            {
                return;
            }

            var look = LookOf(portrait.Figure);
            var figure = ArtLookTestBuilder.BuildTownsperson("NPC " + name, look.female, look.parts, look.colors, feet, 0f);
            if (figure == null)
            {
                return;
            }

            Object.DestroyImmediate(figure.GetComponent<LookTestWalker>());
            Object.DestroyImmediate(figure.GetComponent<NavMeshAgent>());
            // On the back, face up, head toward headYaw.
            figure.transform.SetPositionAndRotation(feet + new Vector3(0f, 0.14f, 0f), Quaternion.Euler(0f, headYaw, 0f) * Quaternion.Euler(-90f, 0f, 0f));
            figure.transform.SetParent(capsule.transform.parent, true);
            figure.transform.localScale = Vector3.one * look.scale;
            figure.name = "Figure " + name;
            Object.DestroyImmediate(capsule.GetComponent<MeshRenderer>());
        }
        // ---- Silverdell ----

        /// <summary>
        /// X-3: the bot's village, road and craft kits around Silverdell. Solid pieces go under the environment (they
        /// block, and the NavMesh bake goes round them); small things go under the dressing, with no collider.
        /// Everything stays off the roads and out of doorways.
        /// </summary>
        private static void SilverdellClutter(GameObject env, GameObject dressing)
        {
            const string Village = "world-village-and-road-clutter";
            const string Craft = "world-town-tavern-craft";
            const string Home = "world-tavern-and-home-furniture";
            const string Camp = "world-camp-ruins-study";

            // Old Dell: the well's bucket, a signpost where the Ravensmoor road leaves the street, lamp posts, firewood.
            Bot(dressing, Village, "wooden-bucket", new Vector3(-28.4f, 0f, -11.6f), 30f);
            // CC-0b: the Blender 2 fingerpost where it is on this computer (Sign() gives it the same click box).
            var crossroads = new Vector3(-4.4f, 0f, 3.6f);
            Sign(KitLibrary.Has("signpost_fingerpost") ? Decor(env, "signpost_fingerpost", "Signpost", crossroads, 200f) : Bot(env, Village, "road-signpost", crossroads, 200f, 1f, true), "Signpost",
                "West: Old Dell, the chapel and Thorne Manor. East: the Diggings and the mine gate. South: the market, then the Outskirts and the Ravensmoor road.");
            foreach (var x in new[] { -44f, -26f, -8f, 9f, 30f })
            {
                Bot(env, Craft, "lantern-post-standing", new Vector3(x, 0f, 3.4f), 180f, 1f, true);
            }

            Bot(env, Home, "grain-sack-cluster", new Vector3(-48.5f, 0f, -5.4f), 60f, 1f, true);
            Bot(dressing, Village, "coiled-rope", new Vector3(-26.4f, 0f, 10.4f), 15f);
            // The bot gate stands in until MQ-12's wicket is imported; R3Placer.OldDellWicket swaps it when the town is built.
            Bot(env, Craft, "wood-fence-gate", new Vector3(-36f, 0f, 13f), 0f, 1f, true);

            // The market: produce crates, sacks and a barrow beside the stalls.
            Bot(env, Craft, "crate-slatted-produce", new Vector3(-8.4f, 0f, -11.6f), 12f, 1f, true);
            Bot(env, Craft, "sack-leaning-pair", new Vector3(10.6f, 0f, -11.4f), 200f, 1f, true);
            Bot(env, Craft, "crate-stack-pair", new Vector3(-8.5f, 0f, -13.2f), 80f, 1f, true);
            Bot(env, Craft, "wooden-wheelbarrow", new Vector3(13.8f, 0f, -11f), 120f, 1f, true);
            Bot(dressing, Village, "wooden-cartwheel", new Vector3(11.4f, 0f, -14.6f), 70f);

            // The Diggings: the smith's forge and anvil behind Durgan Ironvein, barrels, a hand cart, planks for the shacks.
            Bot(env, Craft, "stone-forge-hearth", new Vector3(39.5f, 0f, -6.6f), 180f, 1f, true);
            Bot(env, Craft, "blacksmith-anvil", new Vector3(36.4f, 0f, -5f), 20f, 1f, true);
            Bot(env, Craft, "quench-trough", new Vector3(42.4f, 0f, -5f), 90f, 1f, true);
            Bot(dressing, Craft, "forge-bellows", new Vector3(41.4f, 0f, -7.4f), 180f);
            Bot(env, Craft, "barrel-cluster-three", new Vector3(9.4f, 0f, 7.6f), 40f, 1f, true);
            Bot(env, Craft, "plank-stack-lumber", new Vector3(27f, 0f, -16f), 90f, 1f, true);
            Bot(env, Craft, "two-wheel-handcart", new Vector3(44f, 0f, -17f), 200f, 1f, true);
            Bot(env, Craft, "hay-bale-stacked", new Vector3(49.5f, 0f, -7f), 10f, 1f, true);
            Bot(dressing, Village, "travel-chest", new Vector3(20.4f, 0f, -13.2f), 190f);
            Bot(env, Village, "hitching-post", new Vector3(40f, 0f, 3.6f), 0f, 1f, true);

            // The Grey Company camp: bedrolls and a pot on a tripod by the fire, a lean-to by the wagon.
            Bot(dressing, Camp, "camp-bedroll-unrolled", new Vector3(30.5f, 0f, -32.4f), 40f);
            Bot(dressing, Camp, "camp-bedroll-rolled", new Vector3(25.6f, 0f, -32.2f), 120f);
            Bot(dressing, Camp, "camp-cooking-pot-tripod", new Vector3(29.6f, 0f, -29f), 0f);
            Bot(env, Camp, "camp-lean-to-shelter", new Vector3(33.5f, 0f, -35f), 200f, 1f, true);
            Bot(dressing, Camp, "camp-backpack-satchel", new Vector3(26.2f, 0f, -28.4f), 60f);
            Bot(env, Village, "road-milestone", new Vector3(4.2f, 0f, -36f), 180f, 1f, true);
        }
        /// <summary>X-3: the bot's clutter in the Upper Workings: a miners' store by the entrance, a rope and buckets,
        /// fallen stone in the collapse, and the saboteurs' bedding and packs by the shaft.</summary>
        private static void UpperWorkingsClutter(GameObject env, GameObject props)
        {
            const string Village = "world-village-and-road-clutter";
            const string Dungeon = "world-dungeon-and-ruins-clutter";
            const string Home = "world-tavern-and-home-furniture";
            const string Camp = "world-camp-ruins-study";
            Bot(props, Village, "wooden-bucket", new Vector3(2.8f, 0f, 4.6f), 20f);
            Bot(props, Village, "coiled-rope", new Vector3(9.2f, 0f, 5.2f), 70f);
            Bot(env, Home, "wooden-barrel", new Vector3(2.6f, 0f, 5.2f), 0f, 1f, true);
            Bot(env, Home, "grain-sack-cluster", new Vector3(1.6f, 0f, -4.8f), 90f, 1f, true);
            Bot(props, Dungeon, "stone-rubble-pile", new Vector3(45f, 0f, 8f), 40f);
            Bot(props, Dungeon, "stone-rubble-pile", new Vector3(35.6f, 0f, 26.2f), 160f, 0.8f);
            Bot(props, Dungeon, "clay-jars-cluster", new Vector3(50.6f, 0f, 34.6f), 210f);
            Bot(props, Village, "wooden-bucket", new Vector3(46.6f, 0f, -26f), 0f);
            Bot(props, Camp, "camp-bedroll-unrolled", new Vector3(68.5f, 0f, 5.6f), 90f);
            Bot(props, Camp, "camp-bedroll-rolled", new Vector3(67.4f, 0f, -6.6f), 20f);
            Bot(props, Camp, "camp-backpack-satchel", new Vector3(69.6f, 0f, -6.8f), 150f);
            Bot(env, Home, "wooden-crate", new Vector3(79.2f, 0f, -0.6f), 25f, 1f, true);
        }
    }
}
