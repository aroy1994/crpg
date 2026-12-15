using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Unity.Combat;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// BB-4: stand-in bodies for the animals and vermin, which have no models yet (no rigged rat, bat, crawler or
    /// spider is in the project; see docs/art/needs.md). Each is put together from primitives with its moving pieces
    /// on named pivots ("Leg FL", "Wing R", "Segment 3", "Tail"), which <see cref="CreatureParts"/> turns by code. They
    /// read as a rat, a crawler, a bat and a spider from the game camera, which a capsule doesn't; a real model replaces
    /// one by being added to <c>FigureLooks</c> with the same part names (or its own rig and clips). The Touched ones
    /// are the same bodies under the frost overlay.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        /// <summary>Creature ID (without "creature.") to the stand-in body it wears and whether it's frosted.</summary>
        private static readonly Dictionary<string, (Func<GameObject> Build, bool Frost)> VerminLooks = new Dictionary<string, (Func<GameObject>, bool)>
        {
            ["giant-rat"] = (() => RatBody(1f), false),
            ["touched-rat"] = (() => RatBody(1f), true),
            ["giant-centipede"] = (() => CrawlerBody(1.3f, 7, 1f, new Color(0.72f, 0.66f, 0.55f)), false),
            ["touched-crawler"] = (() => CrawlerBody(1.3f, 7, 1f, new Color(0.6f, 0.58f, 0.56f)), true),
            // "A crawler gone heavy and frost-rimed": shorter, fatter, grey.
            ["touched-sluggard"] = (() => CrawlerBody(0.95f, 5, 1.5f, new Color(0.5f, 0.5f, 0.52f)), true),
            ["giant-bat"] = (() => BatBody(1.6f, false), false),
            // "A cave bat hollowed out by the cold", with the sting its stat block has.
            ["touched-hollowling"] = (() => BatBody(0.5f, true), true),
            ["hunting-spider"] = (SpiderBody, false),
        };

        /// <summary>The creature's stand-in body under its capsule; false when it has none.</summary>
        private static bool DressVermin(GameObject capsule, string key)
        {
            if (!VerminLooks.TryGetValue(key, out var look))
            {
                return false;
            }

            var body = look.Build();
            body.name = "Figure";
            foreach (var renderer in body.GetComponentsInChildren<Renderer>())
            {
                if (look.Frost)
                {
                    renderer.sharedMaterials = renderer.sharedMaterials.Concat(new[] { FrostMaterial() }).ToArray();
                }
            }

            Attach(body, capsule, 1f);
            return true;
        }

        /// <summary>Loose bands of ward-light around a Ward-Frame: they turn against each other, flare on a strike and drop when it falls apart.</summary>
        private static void AddBands(GameObject figure)
        {
            var ward = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>($"{KitLibrary.MaterialFolder}/Kit Ward.mat");
            if (ward == null)
            {
                return;
            }

            var bands = new[] { (Name: "Band A", Height: 1.05f, Radius: 0.5f, Tilt: 18f), (Name: "Band B", Height: 1.5f, Radius: 0.46f, Tilt: -14f), (Name: "Band C", Height: 0.6f, Radius: 0.36f, Tilt: 9f) };
            foreach (var band in bands)
            {
                var pivot = Pivot(figure.transform, band.Name, new Vector3(0f, band.Height, 0f), new Vector3(band.Tilt, 0f, band.Tilt * 0.5f));
                const int pieces = 10;
                for (var i = 0; i < pieces; i++)
                {
                    // Two gaps in each band, so it reads as broken light rather than a hoop.
                    if (i % 5 == 4)
                    {
                        continue;
                    }

                    var angle = i * Mathf.PI * 2f / pieces;
                    var at = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * band.Radius;
                    Lump(pivot, PrimitiveType.Cube, "Piece", at, new Vector3(0.03f, 0.05f, band.Radius * 0.5f), new Vector3(0f, -angle * Mathf.Rad2Deg, 0f), ward, false);
                }
            }
        }

        // ---- Bodies (feet on y = 0, facing +Z, in meters) ----

        private static GameObject RatBody(float k)
        {
            var fur = Mat("Creature Rat Fur", new Color(0.36f, 0.33f, 0.3f));
            var skin = Mat("Creature Rat Skin", new Color(0.52f, 0.4f, 0.37f));
            var dark = Mat("Creature Eye", new Color(0.05f, 0.05f, 0.06f), 0.6f);
            var root = new GameObject("Rat").transform;
            Lump(root, PrimitiveType.Sphere, "Torso", new Vector3(0f, 0.17f, -0.02f) * k, new Vector3(0.24f, 0.22f, 0.46f) * k, Vector3.zero, fur);
            Lump(root, PrimitiveType.Sphere, "Haunch", new Vector3(0f, 0.18f, -0.16f) * k, new Vector3(0.28f, 0.25f, 0.3f) * k, Vector3.zero, fur);
            Lump(root, PrimitiveType.Sphere, "Head", new Vector3(0f, 0.19f, 0.26f) * k, new Vector3(0.15f, 0.14f, 0.22f) * k, Vector3.zero, fur);
            Lump(root, PrimitiveType.Sphere, "Snout", new Vector3(0f, 0.17f, 0.38f) * k, new Vector3(0.07f, 0.07f, 0.1f) * k, Vector3.zero, skin);
            foreach (var side in new[] { -1f, 1f })
            {
                var s = side < 0f ? "L" : "R";
                Lump(root, PrimitiveType.Sphere, "Ear " + s, new Vector3(side * 0.06f, 0.27f, 0.22f) * k, new Vector3(0.07f, 0.07f, 0.02f) * k, new Vector3(0f, side * 20f, 0f), skin);
                Lump(root, PrimitiveType.Sphere, "Eye " + s, new Vector3(side * 0.05f, 0.215f, 0.33f) * k, Vector3.one * 0.025f * k, Vector3.zero, dark, false);
                foreach (var (name, z) in new[] { ("F", 0.14f), ("B", -0.17f) })
                {
                    var hip = Pivot(root, $"Leg {name}{s}", new Vector3(side * 0.08f, 0.1f, z) * k, Vector3.zero);
                    Stick(hip, Vector3.zero, new Vector3(0f, -0.1f, 0.01f) * k, 0.045f * k, fur);
                    Lump(hip, PrimitiveType.Sphere, "Paw", new Vector3(0f, -0.09f, 0.03f) * k, new Vector3(0.05f, 0.025f, 0.08f) * k, Vector3.zero, skin, false);
                }
            }

            var tail = Pivot(root, "Tail", new Vector3(0f, 0.14f, -0.3f) * k, Vector3.zero);
            Stick(tail, Vector3.zero, new Vector3(0f, -0.06f, -0.22f) * k, 0.03f * k, skin);
            Stick(tail, new Vector3(0f, -0.06f, -0.22f) * k, new Vector3(0f, -0.1f, -0.42f) * k, 0.018f * k, skin);
            return root.gameObject;
        }

        /// <summary>A many-legged crawler: a row of plates, a pair of legs on each, mandibles and feelers on the first.</summary>
        private static GameObject CrawlerBody(float length, int segments, float fat, Color plate)
        {
            var light = Mat($"Creature Crawler Plate {ColorUtility.ToHtmlStringRGB(plate)}", plate);
            var shade = Mat($"Creature Crawler Plate Dark {ColorUtility.ToHtmlStringRGB(plate)}", plate * 0.78f);
            var leg = Mat($"Creature Crawler Leg {ColorUtility.ToHtmlStringRGB(plate)}", Color.Lerp(plate, new Color(0.8f, 0.7f, 0.45f), 0.4f));
            var jaw = Mat("Creature Crawler Jaw", new Color(0.3f, 0.16f, 0.1f));
            var root = new GameObject("Crawler").transform;
            var spacing = length / (segments - 1);
            var height = 0.13f * fat;
            for (var i = 0; i < segments; i++)
            {
                var z = (length * 0.5f) - (i * spacing);
                // Thickest in the middle, tapering to the head and the tail.
                var girth = 0.75f + (0.25f * Mathf.Sin(Mathf.PI * i / (segments - 1)));
                var segment = Pivot(root, "Segment " + i, new Vector3(0f, height, z), Vector3.zero);
                Lump(segment, PrimitiveType.Sphere, "Plate", Vector3.zero, new Vector3(0.28f * fat * girth, 0.16f * fat * girth, spacing * 1.3f), Vector3.zero, i % 2 == 0 ? light : shade);
                foreach (var side in new[] { -1f, 1f })
                {
                    var hip = Pivot(segment, $"SideLeg {i}{(side < 0f ? "L" : "R")}", new Vector3(side * 0.1f * fat, 0f, 0f), Vector3.zero);
                    Stick(hip, Vector3.zero, new Vector3(side * 0.12f, 0.02f, 0f), 0.022f * fat, leg);
                    Stick(hip, new Vector3(side * 0.12f, 0.02f, 0f), new Vector3(side * 0.2f, -height, 0f), 0.016f * fat, leg);
                }

                if (i != 0)
                {
                    continue;
                }

                foreach (var side in new[] { -1f, 1f })
                {
                    var s = side < 0f ? "L" : "R";
                    var mandible = Pivot(segment, "Mandible " + s, new Vector3(side * 0.05f * fat, -0.02f, spacing * 0.5f), Vector3.zero);
                    Stick(mandible, Vector3.zero, new Vector3(-side * 0.02f, -0.02f, 0.13f * fat), 0.03f * fat, jaw);
                    Stick(segment, new Vector3(side * 0.04f, 0.05f * fat, spacing * 0.4f), new Vector3(side * 0.16f, 0.16f * fat, spacing * 0.4f + 0.22f), 0.012f, leg).name = "Feeler " + s;
                }
            }

            return root.gameObject;
        }

        /// <summary>A bat, wings out; <paramref name="k"/> is its size (1 is a body the length of a forearm). The Hollowling carries a sting.</summary>
        private static GameObject BatBody(float k, bool sting)
        {
            var fur = Mat("Creature Bat Fur", new Color(0.24f, 0.2f, 0.18f));
            var wing = Mat("Creature Bat Wing", new Color(0.31f, 0.24f, 0.22f));
            var dark = Mat("Creature Eye", new Color(0.05f, 0.05f, 0.06f), 0.6f);
            var root = new GameObject("Bat").transform;
            var h = 0.3f * k;
            Lump(root, PrimitiveType.Sphere, "Torso", new Vector3(0f, h, 0f), new Vector3(0.24f, 0.22f, 0.4f) * k, new Vector3(-15f, 0f, 0f), fur);
            Lump(root, PrimitiveType.Sphere, "Head", new Vector3(0f, h + (0.07f * k), 0.22f * k), Vector3.one * 0.17f * k, Vector3.zero, fur);
            foreach (var side in new[] { -1f, 1f })
            {
                var s = side < 0f ? "L" : "R";
                Lump(root, PrimitiveType.Sphere, "Ear " + s, new Vector3(side * 0.06f, 0.2f, 0.2f) * k + new Vector3(0f, h, 0f), new Vector3(0.06f, 0.16f, 0.03f) * k, new Vector3(0f, 0f, -side * 15f), fur);
                Lump(root, PrimitiveType.Sphere, "Eye " + s, new Vector3(side * 0.05f, 0.1f, 0.29f) * k + new Vector3(0f, h, 0f), Vector3.one * 0.03f * k, Vector3.zero, dark, false);
                var shoulder = Pivot(root, "Wing " + s, new Vector3(side * 0.1f * k, h + (0.04f * k), 0.02f * k), Vector3.zero);
                Stick(shoulder, Vector3.zero, new Vector3(side * 1.05f, 0.03f, 0.05f) * k, 0.03f * k, fur);
                Lump(shoulder, PrimitiveType.Cube, "Membrane Inner", new Vector3(side * 0.32f, 0f, -0.12f) * k, new Vector3(0.6f, 0.012f, 0.42f) * k, Vector3.zero, wing);
                Lump(shoulder, PrimitiveType.Cube, "Membrane Outer", new Vector3(side * 0.8f, 0.01f, -0.07f) * k, new Vector3(0.44f, 0.01f, 0.28f) * k, new Vector3(0f, side * 12f, 0f), wing);
                Stick(root, new Vector3(side * 0.05f * k, h - (0.08f * k), -0.1f * k), new Vector3(side * 0.07f * k, h - (0.22f * k), -0.12f * k), 0.025f * k, fur).name = "Foot " + s;
            }

            if (sting)
            {
                var tail = Pivot(root, "Tail", new Vector3(0f, h - (0.03f * k), -0.2f * k), Vector3.zero);
                Stick(tail, Vector3.zero, new Vector3(0f, -0.08f, -0.3f) * k, 0.035f * k, fur);
                Lump(tail, PrimitiveType.Sphere, "Sting", new Vector3(0f, -0.11f, -0.36f) * k, new Vector3(0.05f, 0.05f, 0.14f) * k, new Vector3(25f, 0f, 0f), dark, false);
            }

            return root.gameObject;
        }

        /// <summary>A hound-sized spider: a low front, a heavy abdomen, eight jointed legs and a pair of fangs.</summary>
        private static GameObject SpiderBody()
        {
            var shell = Mat("Creature Spider Shell", new Color(0.2f, 0.18f, 0.17f));
            var joint = Mat("Creature Spider Leg", new Color(0.3f, 0.26f, 0.22f));
            var jaw = Mat("Creature Crawler Jaw", new Color(0.3f, 0.16f, 0.1f));
            var root = new GameObject("Spider").transform;
            Lump(root, PrimitiveType.Sphere, "Abdomen", new Vector3(0f, 0.36f, -0.3f), new Vector3(0.48f, 0.4f, 0.58f), new Vector3(-10f, 0f, 0f), shell);
            Lump(root, PrimitiveType.Sphere, "Front", new Vector3(0f, 0.3f, 0.1f), new Vector3(0.32f, 0.22f, 0.36f), Vector3.zero, shell);
            var angles = new[] { 52f, 18f, -16f, -48f };
            for (var i = 0; i < angles.Length; i++)
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    var away = Quaternion.Euler(0f, -angles[i] * side, 0f) * new Vector3(side, 0f, 0f);
                    var hip = Pivot(root, $"SideLeg {i}{(side < 0f ? "L" : "R")}", new Vector3(side * 0.12f, 0.3f, 0.2f - (i * 0.08f)), Vector3.zero);
                    var knee = (away * 0.3f) + (Vector3.up * 0.2f);
                    var foot = (away * 0.62f) - (Vector3.up * 0.3f);
                    Stick(hip, Vector3.zero, knee, 0.04f, joint);
                    Stick(hip, knee, foot, 0.028f, shell);
                }
            }

            foreach (var side in new[] { -1f, 1f })
            {
                var fang = Pivot(root, "Mandible " + (side < 0f ? "L" : "R"), new Vector3(side * 0.05f, 0.26f, 0.26f), Vector3.zero);
                Stick(fang, Vector3.zero, new Vector3(-side * 0.01f, -0.1f, 0.06f), 0.04f, jaw);
            }

            return root.gameObject;
        }

        // ---- Pieces ----

        /// <summary>An empty joint that the creature's motion code turns; what hangs from it moves with it.</summary>
        private static Transform Pivot(Transform parent, string name, Vector3 at, Vector3 euler)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = at;
            pivot.localRotation = Quaternion.Euler(euler);
            return pivot;
        }

        /// <summary>One primitive of a body: no collider (the capsule takes the clicks), painted, casting a shadow unless it's a speck.</summary>
        private static GameObject Lump(Transform parent, PrimitiveType type, string name, Vector3 at, Vector3 scale, Vector3 euler, Material material, bool shadow = true)
        {
            var lump = GameObject.CreatePrimitive(type);
            UnityEngine.Object.DestroyImmediate(lump.GetComponent<Collider>());
            lump.name = name;
            lump.transform.SetParent(parent, false);
            lump.transform.localPosition = at;
            lump.transform.localRotation = Quaternion.Euler(euler);
            lump.transform.localScale = scale;
            var renderer = lump.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return lump;
        }

        /// <summary>A thin limb from one point to another (in the parent's space).</summary>
        private static GameObject Stick(Transform parent, Vector3 from, Vector3 to, float thickness, Material material)
        {
            var along = to - from;
            var stick = Lump(parent, PrimitiveType.Cylinder, "Limb", (from + to) * 0.5f, new Vector3(thickness, along.magnitude * 0.5f, thickness), Vector3.zero, material);
            stick.transform.localRotation = Quaternion.FromToRotation(Vector3.up, along.normalized);
            return stick;
        }
    }
}
