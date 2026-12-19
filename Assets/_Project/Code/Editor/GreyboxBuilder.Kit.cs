using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Unity.Movement;
using Crpg.Unity.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// T-2: dressing the greybox scenes with the Blender prop kit (see KitLibrary and docs/art/prop-kit.md).
    /// The rule that keeps gameplay and tests stable: every greybox piece that blocks movement keeps its collider,
    /// name and place. Kit art either replaces a piece outright (whole buildings, which carry their own colliders) or
    /// "dresses" it: the kit model sits where the box was, the box's renderer is switched off, and the box keeps
    /// blocking. Scattered dressing (grass, rocks, crates on the edges) never blocks anything.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        private const string GeneratedTextures = KitLibrary.GeneratedFolder + "/Textures";
        private const string GeneratedMeshes = KitLibrary.GeneratedFolder + "/Meshes";

        /// <summary>Places a kit prefab (with its own collider, if it has one).</summary>
        private static GameObject Kit(GameObject parent, string kitName, string name, Vector3 at, float yaw = 0f, float scale = 1f)
        {
            return Kit(parent, kitName, name, at, yaw, Vector3.one * scale);
        }

        private static GameObject Kit(GameObject parent, string kitName, string name, Vector3 at, float yaw, Vector3 scale)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(KitLibrary.Find(kitName), parent.transform);
            go.name = name;
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = scale;
            return go;
        }

        /// <summary>
        /// Z-4 (R5-25): makes sure nobody walks into a kit piece (a tent). Its collider already keeps the baked NavMesh
        /// off it; this adds a carving obstacle a little wider than the piece, so the walkable ground stops short of the
        /// canvas whatever the bake made of it, and characters don't brush through the sloping sides.
        /// </summary>
        private static GameObject KeepOut(GameObject piece, float margin = 0.3f)
        {
            var box = piece.GetComponent<BoxCollider>();
            if (box == null || piece.GetComponent<UnityEngine.AI.NavMeshObstacle>() != null)
            {
                return piece;
            }

            var obstacle = piece.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.center = box.center;
            obstacle.size = box.size + new Vector3(margin * 2f, 0f, margin * 2f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
            return piece;
        }

        /// <summary>Places a kit prefab as pure decoration: no collider, so it never changes where anyone can walk.</summary>
        private static GameObject Decor(GameObject parent, string kitName, string name, Vector3 at, float yaw = 0f, float scale = 1f)
        {
            return Decor(parent, kitName, name, at, yaw, Vector3.one * scale);
        }

        private static GameObject Decor(GameObject parent, string kitName, string name, Vector3 at, float yaw, Vector3 scale)
        {
            var go = Kit(parent, kitName, name, at, yaw, scale);
            foreach (var collider in go.GetComponentsInChildren<Collider>())
            {
                Object.DestroyImmediate(collider);
            }

            // P-2 fix 7: tall walk-through pieces (timber frames, ladders) fade like rocks and walls when they hide someone.
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (go.GetComponent<Fadeable>() == null && renderers.Length > 0 && renderers.Max(r => r.bounds.max.y) - at.y >= FadeableHeight)
            {
                go.AddComponent<Fadeable>();
            }

            return go;
        }

        /// <summary>
        /// Swaps a greybox piece's look for a kit model: the piece keeps its collider (and its name and place), loses its
        /// renderer and its Fadeable; the kit model stands beside it in the same parent and fades on its own.
        /// </summary>
        private static GameObject Dress(GameObject host, string kitName, Vector3 at, float yaw, Vector3 scale)
        {
            var art = Decor(host.transform.parent.gameObject, kitName, host.name + " (art)", at, yaw, scale);
            HideRenderer(host);
            return art;
        }

        /// <summary>
        /// CC-0b: gives a placeholder box the look of a kit piece without changing what it is: the box keeps its
        /// name, collider, interactable and place; only its own mesh goes. The art hangs under the box (so it lights
        /// up under the pointer and shows and hides with it), inside a holder that undoes the box's stretch.
        /// Returns null, and leaves the box alone, when the piece isn't on this computer.
        /// </summary>
        private static GameObject PropFor(GameObject box, string kitName, Vector3 at, float yaw, float scale = 1f)
        {
            if (!KitLibrary.Has(kitName))
            {
                return null;
            }

            var holder = new GameObject("Art");
            holder.transform.SetParent(box.transform, false);
            var stretch = box.transform.localScale;
            holder.transform.localScale = new Vector3(1f / stretch.x, 1f / stretch.y, 1f / stretch.z);
            var art = Decor(holder, kitName, kitName, at, yaw, scale);
            HideRenderer(box);
            return art;
        }

        /// <summary>CC-0b: a kit piece as dressing, only where it exists (the Blender 2 props have no old piece to fall back to).</summary>
        private static GameObject DecorIfHere(GameObject parent, string kitName, string name, Vector3 at, float yaw = 0f, float scale = 1f)
        {
            return KitLibrary.Has(kitName) ? Decor(parent, kitName, name, at, yaw, scale) : null;
        }

        private static void HideRenderer(GameObject host)
        {
            var renderer = host.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                Object.DestroyImmediate(renderer);
            }

            var fadeable = host.GetComponent<Fadeable>();
            if (fadeable != null)
            {
                Object.DestroyImmediate(fadeable);
            }
        }

        private static float Hash(float x, float z) => Mathf.Abs(Mathf.Sin((x * 12.9898f) + (z * 78.233f)) * 43758.547f) % 1f;

        // ---- Ground ----

        /// <summary>
        /// A painted ground mesh over a playable rectangle (flat, at y = 0, where everyone walks) that rises into hills
        /// beyond it, colored per vertex by <paramref name="paint"/>. Pure decoration: the flat greybox floor under it
        /// still carries the collider and the NavMesh.
        /// </summary>
        private static GameObject PaintedGround(GameObject parent, string name, Rect play, float margin, Func<float, float, Color> paint, Func<float, float, float> lift = null, float step = 1f,
            Func<float, float, float> leaf = null)
        {
            var xCount = Mathf.CeilToInt((play.width + (2f * margin)) / step) + 1;
            var zCount = Mathf.CeilToInt((play.height + (2f * margin)) / step) + 1;
            var vertices = new Vector3[xCount * zCount];
            var colors = new Color[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            // QB-1: the heights first, so each point knows how steep the ground round it is (steep banks show bare rock).
            var heights = new float[vertices.Length];
            for (var iz = 0; iz < zCount; iz++)
            {
                for (var ix = 0; ix < xCount; ix++)
                {
                    var x = play.xMin - margin + (ix * step);
                    var z = play.yMin - margin + (iz * step);
                    var outside = Mathf.Max(Mathf.Max(play.xMin - x, x - play.xMax), Mathf.Max(play.yMin - z, z - play.yMax), 0f);
                    var h = outside > 0f ? Mathf.Pow(outside, 1.5f) * 0.12f * (0.6f + (0.8f * Mathf.PerlinNoise(x * 0.05f, z * 0.05f))) : 0f;
                    heights[(iz * xCount) + ix] = h + (lift?.Invoke(x, z) ?? 0f);
                }
            }

            // CC-1.3: with the Blender 2 library on this computer the ground is textured: the painted colour picks
            // the mix of grass, packed mud, wet mud and gravel at each vertex (and tints it), so the paint functions
            // stay the one description of the layout. Without it, the flat painted ground as before.
            var textured = Blender2Ground.TownGround();
            var means = textured != null ? Blender2Ground.LayerMeans() : null;
            var tints = new Vector4[vertices.Length];
            for (var iz = 0; iz < zCount; iz++)
            {
                for (var ix = 0; ix < xCount; ix++)
                {
                    var x = play.xMin - margin + (ix * step);
                    var z = play.yMin - margin + (iz * step);
                    var i = (iz * xCount) + ix;
                    var height = heights[i];
                    // A hair below the floor's top inside the playable area, so nothing flickers against the floor.
                    vertices[i] = new Vector3(x, height - 0.005f, z);
                    var color = paint(x, z);
                    var bare = Mathf.Clamp01((height - 1.5f) / 8f);
                    if (textured != null)
                    {
                        // QB-1: steep banks and the high hillsides show bare rock (layer 5), the rest of the climb gravel;
                        // leaf litter (layer 4) where the scene says trees drop it.
                        var west = heights[(iz * xCount) + Mathf.Max(ix - 1, 0)];
                        var east = heights[(iz * xCount) + Mathf.Min(ix + 1, xCount - 1)];
                        var south = heights[(Mathf.Max(iz - 1, 0) * xCount) + ix];
                        var north = heights[(Mathf.Min(iz + 1, zCount - 1) * xCount) + ix];
                        var slope = new Vector2((east - west) / (2f * step), (north - south) / (2f * step)).magnitude;
                        var crag = Mathf.PerlinNoise((x * 0.21f) + 9f, (z * 0.21f) + 4f);
                        var stone = Mathf.Clamp01((GroundShape.Step(0.45f, 1.1f, slope) * (0.6f + (0.6f * crag))) + (bare * 0.55f * crag));
                        var fallen = Mathf.Clamp01(leaf?.Invoke(x, z) ?? 0f);
                        var mix = Blender2GroundMix.FromPaint(color.r, color.g, color.b, bare * 0.6f, means, fallen, stone);
                        colors[i] = new Color(mix.Mud, mix.WetMud, mix.Gravel, 1f - mix.Leaf);
                        tints[i] = new Vector4(mix.TintRed, mix.TintGreen, mix.TintBlue, 1f - mix.Stone);
                        uvs[i] = new Vector2(x, z) * 0.1f;
                        continue;
                    }

                    if (height > 1.5f)
                    {
                        // Hillsides go from turf to bare rock as they climb.
                        var rock = new Color(0.36f, 0.34f, 0.31f) * (0.85f + (0.3f * Mathf.PerlinNoise(x * 0.3f, z * 0.3f)));
                        color = Color.Lerp(color, rock, bare);
                    }

                    // Vertex colors reach the shader as they are (material colors get converted for us): the palette is
                    // picked in sRGB, like the Blender kit's, so convert it to linear here.
                    colors[i] = color.linear;
                    uvs[i] = new Vector2(x, z) * 0.1f;
                }
            }

            var triangles = new int[(xCount - 1) * (zCount - 1) * 6];
            var t = 0;
            for (var iz = 0; iz < zCount - 1; iz++)
            {
                for (var ix = 0; ix < xCount - 1; ix++)
                {
                    var a = (iz * xCount) + ix;
                    triangles[t++] = a;
                    triangles[t++] = a + xCount;
                    triangles[t++] = a + 1;
                    triangles[t++] = a + 1;
                    triangles[t++] = a + xCount;
                    triangles[t++] = a + xCount + 1;
                }
            }

            KitLibrary.EnsureFolder(GeneratedMeshes);
            var path = $"{GeneratedMeshes}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.uv = uvs;
            if (textured != null)
            {
                mesh.SetUVs(1, tints);
            }

            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = textured != null ? textured : AssetDatabase.LoadAssetAtPath<Material>($"{KitLibrary.MaterialFolder}/Kit Paint.mat");
            return go;
        }

        /// <summary>How strongly a point lies on a rectangle, with a soft, slightly ragged edge (for painting roads).</summary>
        private static float Coverage(Rect rect, float x, float z, float feather)
        {
            var dx = Mathf.Max(rect.xMin - x, x - rect.xMax, 0f);
            var dz = Mathf.Max(rect.yMin - z, z - rect.yMax, 0f);
            var distance = Mathf.Sqrt((dx * dx) + (dz * dz)) + ((Mathf.PerlinNoise(x * 0.4f, z * 0.4f) - 0.5f) * feather);
            return 1f - Mathf.Clamp01(distance / feather);
        }

        /// <summary>
        /// Scatters decoration (grass, flowers, small rocks, bushes) over open ground: a spot is used only if nothing
        /// with a collider (other than the floor) is near it, so paths, buildings and doors stay clear.
        /// </summary>
        private static void Scatter(GameObject parent, Rect area, float spacing, float chance, string[] kitNames, Func<float, float, bool> allowed, float clearance = 1.5f, float scaleMin = 0.8f, float scaleMax = 1.3f)
        {
            Physics.SyncTransforms();
            var count = 0;
            for (var x = area.xMin; x < area.xMax; x += spacing)
            {
                for (var z = area.yMin; z < area.yMax; z += spacing)
                {
                    var jx = x + ((Hash(x, z) - 0.5f) * spacing);
                    var jz = z + ((Hash(z, x) - 0.5f) * spacing);
                    if (Hash(jx * 1.7f, jz * 0.3f) > chance || !allowed(jx, jz))
                    {
                        continue;
                    }

                    // Lifted off the floor, so the floor itself never counts; trigger zones (areas, light) don't either.
                    var blocked = Physics.OverlapBox(new Vector3(jx, 1f, jz), new Vector3(clearance, 0.9f, clearance), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Length > 0;
                    if (blocked)
                    {
                        continue;
                    }

                    var kitName = kitNames[(int)(Hash(jz, jx * 2.3f) * kitNames.Length) % kitNames.Length];
                    var scale = Mathf.Lerp(scaleMin, scaleMax, Hash(jx * 0.7f, jz * 3.1f));
                    Decor(parent, kitName, $"{kitName} {count++}", new Vector3(jx, 0f, jz), Hash(jx, jz * 5f) * 360f, scale);
                }
            }
        }

        // ---- Light and life ----

        /// <summary>A post-processing Volume with one of the A-1 lighting presets, and post-processing on the camera.</summary>
        private static void Grade(GameObject parent, string profilePath)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                Debug.LogWarning($"No lighting preset at {profilePath}: run CRPG > Art > Build Art Look Test Scene.");
                return;
            }

            var volume = new GameObject("Grade").AddComponent<Volume>();
            volume.transform.SetParent(parent.transform, false);
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            var camera = Object.FindAnyObjectByType<IsometricCameraRig>().GetComponentInChildren<Camera>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        private enum ParticleLook
        {
            Smoke,
            Fire,
            Dust,
            Embers,
            Birds,
            Leaves,
        }

        /// <summary>A simple particle effect (chimney smoke, campfire flames, drifting mine dust, ward sparks).</summary>
        private static ParticleSystem Particles(GameObject parent, string name, Vector3 at, ParticleLook look, float scale = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.position = at;
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            var emission = system.emission;
            var shape = system.shape;
            var color = system.colorOverLifetime;
            var size = system.sizeOverLifetime;
            var noise = system.noise;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            color.enabled = true;
            size.enabled = true;
            noise.enabled = true;
            switch (look)
            {
                case ParticleLook.Smoke:
                    main.startLifetime = 6f;
                    main.startSpeed = 0.6f * scale;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.8f * scale, 1.5f * scale);
                    main.startColor = new Color(0.45f, 0.43f, 0.42f, 0.35f);
                    main.gravityModifier = -0.02f;
                    emission.rateOverTime = 3f;
                    shape.shapeType = ParticleSystemShapeType.Cone;
                    shape.angle = 8f;
                    shape.radius = 0.2f * scale;
                    shape.rotation = new Vector3(-90f, 0f, 0f);
                    noise.strength = 0.3f;
                    noise.frequency = 0.2f;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.6f));
                    color.color = Fade(new Color(0.5f, 0.48f, 0.47f), 0.35f);
                    renderer.sharedMaterial = ParticleMaterial("Kit Smoke", additive: false);
                    break;
                case ParticleLook.Fire:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f * scale, 1.4f * scale);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.35f * scale, 0.6f * scale);
                    main.startColor = new Color(1f, 0.55f, 0.2f, 0.8f);
                    emission.rateOverTime = 26f;
                    shape.shapeType = ParticleSystemShapeType.Circle;
                    shape.radius = 0.35f * scale;
                    shape.rotation = new Vector3(-90f, 0f, 0f);
                    noise.strength = 0.4f;
                    noise.frequency = 1.2f;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
                    color.color = Fade(new Color(1f, 0.6f, 0.25f), 0.9f);
                    renderer.sharedMaterial = ParticleMaterial("Kit Fire", additive: true);
                    break;
                case ParticleLook.Embers:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 4f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.05f * scale, 0.12f * scale);
                    main.startColor = new Color(0.75f, 0.5f, 1f, 1f);
                    main.gravityModifier = -0.03f;
                    emission.rateOverTime = 8f * scale;
                    shape.shapeType = ParticleSystemShapeType.Sphere;
                    shape.radius = 1.2f * scale;
                    noise.strength = 0.5f;
                    noise.frequency = 0.5f;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
                    color.color = Fade(new Color(0.8f, 0.55f, 1f), 1f);
                    renderer.sharedMaterial = ParticleMaterial("Kit Fire", additive: true);
                    break;
                case ParticleLook.Birds:
                    // V-1: a few dark birds wheeling high over the town.
                    main.startLifetime = 40f;
                    main.startSpeed = 0f;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.4f);
                    main.startColor = new Color(0.12f, 0.11f, 0.12f, 1f);
                    main.maxParticles = 7;
                    emission.rateOverTime = 0.2f;
                    shape.shapeType = ParticleSystemShapeType.Circle;
                    shape.radius = 14f;
                    shape.rotation = new Vector3(-90f, 0f, 0f);
                    var orbit = system.velocityOverLifetime;
                    orbit.enabled = true;
                    orbit.space = ParticleSystemSimulationSpace.Local;
                    orbit.orbitalY = 0.25f;
                    noise.strength = 0.6f;
                    noise.frequency = 0.15f;
                    main.simulationSpace = ParticleSystemSimulationSpace.Local;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 1f));
                    color.color = Fade(new Color(0.12f, 0.11f, 0.12f), 1f);
                    renderer.sharedMaterial = ParticleMaterial("Kit Smoke", additive: false);
                    break;
                case ParticleLook.Leaves:
                    // V-1: leaves drifting down from the trees.
                    main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
                    main.startSpeed = 0.1f;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.42f, 0.18f, 1f), new Color(0.38f, 0.45f, 0.2f, 1f));
                    main.gravityModifier = 0.015f;
                    main.maxParticles = 60;
                    emission.rateOverTime = 2f * scale;
                    shape.shapeType = ParticleSystemShapeType.Box;
                    shape.scale = new Vector3(10f, 1f, 8f) * scale;
                    noise.strength = 0.8f;
                    noise.frequency = 0.4f;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 1f));
                    color.color = Fade(new Color(0.6f, 0.5f, 0.25f), 1f);
                    renderer.sharedMaterial = ParticleMaterial("Kit Smoke", additive: false);
                    break;
                default:
                    main.startLifetime = 10f;
                    main.startSpeed = 0.05f;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
                    main.startColor = new Color(0.85f, 0.8f, 0.7f, 0.5f);
                    main.maxParticles = 200;
                    emission.rateOverTime = 14f * scale;
                    shape.shapeType = ParticleSystemShapeType.Box;
                    shape.scale = new Vector3(14f, 3f, 14f) * scale;
                    noise.strength = 0.15f;
                    noise.frequency = 0.3f;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 1f));
                    color.color = Fade(new Color(0.85f, 0.8f, 0.7f), 0.5f);
                    renderer.sharedMaterial = ParticleMaterial("Kit Smoke", additive: false);
                    break;
            }

            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        /// <summary>Fades in quickly, holds, and fades out: the usual shape of a puff.</summary>
        private static ParticleSystem.MinMaxGradient Fade(Color color, float alpha)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, 0.15f), new GradientAlphaKey(alpha * 0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            return new ParticleSystem.MinMaxGradient(gradient);
        }

        private static Material ParticleMaterial(string name, bool additive, Texture2D texture = null)
        {
            KitLibrary.EnsureFolder(KitLibrary.MaterialFolder);
            var path = $"{KitLibrary.MaterialFolder}/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", texture != null ? texture : SoftDot());
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A soft round puff, generated (so no texture comes from a pack).</summary>
        private static Texture2D SoftDot()
        {
            KitLibrary.EnsureFolder(GeneratedTextures);
            var path = $"{GeneratedTextures}/SoftDot.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                return existing;
            }

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                    var a = Mathf.Clamp01(1f - d);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - (2f * a))));
                }
            }

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Smoke from every chimney the kit marked (each building prefab has "Smoke Point" children).</summary>
        private static void ChimneySmoke(GameObject root, GameObject parent)
        {
            var i = 0;
            foreach (var point in root.GetComponentsInChildren<Transform>().Where(t => t.name == KitLibrary.SmokePoint).ToList())
            {
                Particles(parent, $"Chimney Smoke {++i}", point.position, ParticleLook.Smoke);
            }
        }

        /// <summary>
        /// Ambient townsfolk: Polytope figures with the Kevin Iglesias walk (the A-1 look test's characters), walking a
        /// round of stops. Needs those two free packs in the project (they're not in the repository): without them the
        /// town is simply quieter.
        /// </summary>
        private static void Townsfolk(GameObject parent, string name, bool female, string[] parts, Dictionary<string, Color> colors, params Vector3[] stops)
        {
            var person = ArtLookTestBuilder.BuildTownsperson(name, female, parts, colors, stops[0], 0f);
            if (person == null)
            {
                return;
            }

            person.transform.SetParent(parent.transform, true);

            // T-4: click a townsperson for a one-line bark (Silverdell_Townsfolk). A trigger collider: clickable, and it
            // never blocks the party or the NavMesh bake.
            var body = person.AddComponent<CapsuleCollider>();
            body.isTrigger = true;
            body.center = new Vector3(0f, 0.9f, 0f);
            body.height = 1.8f;
            body.radius = 0.4f;
            TestMovementSceneBuilder.Interactable(person, InteractableKind.Talk, "Townsperson", new string[0], "Silverdell_Townsfolk");
            var walker = person.AddComponent<TownsfolkRound>();
            var data = new SerializedObject(walker);
            var array = data.FindProperty("stops");
            array.arraySize = stops.Length;
            for (var i = 0; i < stops.Length; i++)
            {
                array.GetArrayElementAtIndex(i).vector3Value = stops[i];
            }

            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
