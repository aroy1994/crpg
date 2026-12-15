using System.Collections.Generic;
using System.Linq;
using Crpg.Unity.Art;
using Crpg.Unity.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Editor
{
    /// <summary>
    /// U-4: bodies for the creatures that were capsules. The Vigil's wardens and works and the Touched use the Blender
    /// figures (Tools/Blender/build_figures.py) with the ghost, frost or slime shaders; human foes are Polytope figures in
    /// their faction's colors (heraldry-and-symbols.md). Creatures with no body yet (the animals) keep their capsule,
    /// frosted if they're Touched, and are listed in docs/art/needs.md.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        public const string FigureFolder = KitLibrary.GeneratedFolder + "/Figures";
        public const string FigureMaterialFolder = KitLibrary.MaterialFolder + "/Figures";

        private enum FigureSkin
        {
            Painted,
            Ghost,
            Slime,
        }

        private sealed class FigureLook
        {
            public string Model;
            public FigureSkin Skin;
            public bool Frost;
            public bool Drift;
            public float Spin;
            public float Scale = 1f;

            /// <summary>BB-4: meters of frost, shadow and stolen ward-light knotted around it (0 for none).</summary>
            public float Knot;

            /// <summary>BB-4: loose bands of ward-light that turn about it and drop when it falls apart.</summary>
            public bool Bands;
        }

        /// <summary>Creature ID (without "creature.") to its Blender figure.</summary>
        private static readonly Dictionary<string, FigureLook> FigureLooks = new Dictionary<string, FigureLook>
        {
            ["vigil-warden"] = new FigureLook { Model = "vigil_warden", Skin = FigureSkin.Ghost, Drift = true },
            ["vigil-phantom-knight"] = new FigureLook { Model = "vigil_sentinel", Skin = FigureSkin.Ghost, Drift = true },
            ["vigil-armor"] = new FigureLook { Model = "ward_frame", Spin = 12f, Bands = true },
            ["vigil-stone-guardian"] = new FigureLook { Model = "vigil_hands", Scale = 0.9f },
            ["touched-wretch"] = new FigureLook { Model = "stood_up", Frost = true },
            ["touched-horror"] = new FigureLook { Model = "touched_horror", Frost = true, Knot = 1.5f },
            ["ward-wraith"] = new FigureLook { Model = "ward_wraith", Skin = FigureSkin.Ghost, Drift = true, Scale = 1.2f },
            ["sump-ooze"] = new FigureLook { Model = "sump_slime", Skin = FigureSkin.Slime, Scale = 0.75f },
        };

        /// <summary>
        /// Human foes and allies: Polytope parts and cloth colors by faction (heraldry-and-symbols.md). A property, not a
        /// field: the part lists live in another file of this partial class, and static fields there may not be set yet.
        /// </summary>
        private static Dictionary<string, (bool female, string[] parts, Color cloth, Color trim, Color metal)> PeopleLooks =>
            new Dictionary<string, (bool, string[], Color, Color, Color)>
            {
                // The Hollow Banners: faded soldiers' coats, browns and dull red, scraps of their cut-out banners.
                ["hollow-banner-thug"] = (false, PlainClothes, Hex("5a4632"), Hex("6e2a22"), Hex("6a6a6e")),
                ["hollow-banner-cutthroat"] = (false, CleanShaven, Hex("3e3a34"), Hex("6e2a22"), Hex("5d5d62")),
                ["hollow-banner-sergeant"] = (true, Armored, Hex("4b4136"), Hex("7a2e26"), Hex("7a7a80")),
                ["mags-vettel"] = (true, Armored, Hex("4b4540"), Hex("7a2e26"), Hex("80807f")),
                // House Blackwood: black with silver and a thin red border.
                ["blackwood-man-at-arms"] = (false, Armored, Hex("151515"), Hex("8b1e1e"), Hex("c0c4c8")),
                ["blackwood-knight"] = (false, Armored, Hex("151515"), Hex("8b1e1e"), Hex("c0c4c8")),
                // The Grey Company (Captain Hale's men): grey with steel.
                ["grey-company-veteran"] = (false, Armored, Hex("5e6166"), Hex("3c3f44"), Hex("8a8c90")),
                ["edwin-harrow"] = (false, Armored, Hex("5e6166"), Hex("2f5233"), Hex("8a8c90")),
                // BB-2: the night before the council. Hirelings in plain brown and grey, no raven anywhere on them;
                // the watch in Thorne green, the Compact's miners in work clothes.
                ["hired-sword"] = (false, Armored, Hex("5a4632"), Hex("4a4a4e"), Hex("6a6a6e")),
                ["hired-captain"] = (false, Armored, Hex("4a4a4e"), Hex("5a4632"), Hex("7a7a80")),
                ["town-watchman"] = (false, Armored, Hex("2f5233"), Hex("3c3f44"), Hex("8a8c90")),
                ["ada-moss"] = (true, Armored, Hex("2f5233"), Hex("3c3f44"), Hex("8a8c90")),
                ["compact-miner"] = (false, PlainClothes, Hex("6a5a42"), Hex("4a3c2c"), Hex("6a6a6e")),
            };

        /// <summary>
        /// Creatures that are Touched but keep a capsule: frosted only. BB-4 gave all three a stand-in body
        /// (GreyboxBuilder.Vermin.cs), so this is now only the fallback if one of those is taken out.
        /// </summary>
        private static readonly HashSet<string> FrostedPlaceholders = new HashSet<string> { "touched-rat", "touched-hollowling", "touched-sluggard" };

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.magenta;

        /// <summary>Puts the creature's figure on a combatant; leaves the capsule when there's no body for it yet.</summary>
        private static void DressCreature(GameObject figure, GameObject capsule, string creatureId)
        {
            var key = creatureId.Replace("creature.", string.Empty);
            if (FigureLooks.TryGetValue(key, out var look))
            {
                var model = FigureModel(look.Model, out var rebuilt);
                if (model == null)
                {
                    Debug.LogWarning($"No figure {look.Model}: run Tools/Blender/build_figures.py.");
                    return;
                }

                var body = (GameObject)Object.Instantiate(model);
                body.name = "Figure";
                foreach (var renderer in body.GetComponentsInChildren<Renderer>())
                {
                    renderer.sharedMaterials = SkinFor(look, renderer.sharedMaterials, rebuilt);
                    renderer.shadowCastingMode = look.Skin == FigureSkin.Painted ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                }

                Attach(body, capsule, look.Scale);
                if (look.Drift)
                {
                    body.AddComponent<GhostDrift>();
                }

                if (look.Spin > 0f)
                {
                    var spin = body.AddComponent<SlowSpin>();
                    var data = new SerializedObject(spin);
                    data.FindProperty("axis").vector3Value = Vector3.up;
                    data.FindProperty("speed").floatValue = look.Spin;
                    data.ApplyModifiedPropertiesWithoutUndo();
                }

                if (look.Knot > 0f)
                {
                    body.AddComponent<Crpg.Unity.Combat.TouchedKnot>().Radius = look.Knot;
                }

                if (look.Bands)
                {
                    AddBands(body);
                }

                return;
            }

            // BB-4: the animals and vermin wear stand-in bodies whose legs, wings and segments move by code.
            if (DressVermin(capsule, key))
            {
                return;
            }

            // AA-1: a human foe with a Meshy model wears it (when it's built on this computer).
            if (DressCreatureMeshy(capsule, creatureId))
            {
                return;
            }

            if (PeopleLooks.TryGetValue(key, out var person))
            {
                var colors = new Dictionary<string, Color>
                {
                    ["_CLOTH1COLOR"] = person.cloth, ["_CLOTH2COLOR"] = person.trim, ["_CLOTH3COLOR"] = person.trim * 0.8f,
                    ["_METAL1COLOR"] = person.metal, ["_LEATHER1COLOR"] = new Color(0.3f, 0.21f, 0.14f),
                    ["_HAIRCOLOR"] = Color.Lerp(new Color(0.1f, 0.08f, 0.06f), new Color(0.5f, 0.45f, 0.4f), Hash(person.cloth.r, person.trim.g)),
                };
                var body = ArtLookTestBuilder.BuildTownsperson("Foe " + key, person.female, person.parts, colors, figure.transform.position, 0f);
                if (body == null)
                {
                    return; // the free character pack isn't in this project: keep the capsule
                }

                Object.DestroyImmediate(body.GetComponent<LookTestWalker>());
                Object.DestroyImmediate(body.GetComponent<NavMeshAgent>());
                body.name = "Figure";
                body.AddComponent<FigureAnimator>(); // Z-6: walks, runs, strikes, flinches and falls with its creature
                if (key.Contains("hollow-banner-sergeant") || key == "mags-vettel")
                {
                    BackBanner(body);
                }

                Attach(body, capsule, 1f);
                return;
            }

            if (FrostedPlaceholders.Contains(key))
            {
                var renderer = capsule.GetComponent<Renderer>();
                renderer.sharedMaterials = renderer.sharedMaterials.Concat(new[] { FrostMaterial() }).ToArray();
            }
        }

        /// <summary>
        /// The figure goes under the capsule (so it lies down with it when the creature drops), its feet on the ground,
        /// undoing the capsule's scale; the capsule stays for clicks and tints but isn't drawn.
        /// </summary>
        private static void Attach(GameObject body, GameObject capsule, float scale)
        {
            var standingHeight = capsule.transform.localPosition.y; // the body's center above the creature's feet
            body.transform.SetParent(capsule.transform, false);
            var s = capsule.transform.localScale;
            body.transform.localScale = new Vector3(scale / s.x, scale / s.y, scale / s.z);
            body.transform.localPosition = new Vector3(0f, -standingHeight / s.y, 0f);
            body.transform.localRotation = Quaternion.identity;
            capsule.GetComponent<Renderer>().enabled = false;
        }

        /// <summary>A Hollow Banner's cut-out war banner on a pole across the back (heraldry-and-symbols.md).</summary>
        private static void BackBanner(GameObject person)
        {
            var model = FigureModel("hollow_banner_back", out var rebuilt);
            if (model == null)
            {
                return;
            }

            var banner = (GameObject)Object.Instantiate(model, person.transform);
            banner.name = "Hollow Banner";
            banner.transform.localPosition = new Vector3(-0.12f, 0f, -0.2f);
            banner.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            banner.transform.localScale = Vector3.one;
            foreach (var renderer in banner.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials = SkinFor(new FigureLook(), renderer.sharedMaterials, rebuilt);
            }
        }

        /// <summary>
        /// CC-0b: a figure's model: the Blender 2 rebuild of the same name when it is on this computer and the importer
        /// has given it its materials (<paramref name="rebuilt"/>), otherwise the old flat-colour figure.
        /// </summary>
        private static GameObject FigureModel(string name, out bool rebuilt)
        {
            var path = KitLibrary.UseBlender2 ? Blender2Names.FindModel(name, System.IO.File.Exists) : null;
            var model = path != null && Blender2Importer.IsRemapped(path) ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
            rebuilt = model != null;
            return rebuilt ? model : AssetDatabase.LoadAssetAtPath<GameObject>($"{FigureFolder}/{name}.fbx");
        }

        /// <summary>U-4: an unnamed miner (the trapped miners): a Polytope figure in work clothes in place of the capsule.</summary>
        private static void DressMiner(GameObject capsule, bool female, float yaw)
        {
            if (DressMinerMeshy(capsule, yaw))
            {
                return; // AA-1
            }

            var colors = new Dictionary<string, Color> { ["_CLOTH1COLOR"] = Hex("54493c"), ["_CLOTH2COLOR"] = Hex("38332d"), ["_HAIRCOLOR"] = Hex("1f1812"), ["_LEATHER1COLOR"] = Hex("4a3424") };
            var bottom = capsule.transform.position - new Vector3(0f, capsule.transform.localScale.y, 0f);
            var person = ArtLookTestBuilder.BuildTownsperson("Miner", female, female ? WomanTravelling : PlainClothes, colors, bottom, yaw);
            if (person == null)
            {
                return;
            }

            Object.DestroyImmediate(person.GetComponent<LookTestWalker>());
            Object.DestroyImmediate(person.GetComponent<NavMeshAgent>());
            person.name = "Figure";
            person.transform.SetParent(capsule.transform, true);
            capsule.GetComponent<Renderer>().enabled = false;
        }

        private static Material[] SkinFor(FigureLook look, Material[] slots, bool rebuilt = false)
        {
            // CC-0b: a rebuilt figure comes with its own baked materials (its glow and frost are slots of the model),
            // so a painted one keeps them; ghosts and slimes are still all effect.
            if (rebuilt && look.Skin != FigureSkin.Ghost && look.Skin != FigureSkin.Slime)
            {
                return slots;
            }

            switch (look.Skin)
            {
                case FigureSkin.Ghost:
                    return slots.Select(_ => GhostMaterial()).ToArray();
                case FigureSkin.Slime:
                    return slots.Select(_ => SlimeMaterial()).ToArray();
                default:
                    var kit = new Dictionary<string, string> { ["Paint"] = "Kit Paint", ["Glow"] = "Kit Glow", ["Rune"] = "Kit Rune", ["Ward"] = "Kit Ward" };
                    var painted = slots.Select(m => AssetDatabase.LoadAssetAtPath<Material>(
                        $"{KitLibrary.MaterialFolder}/{(m != null && kit.TryGetValue(m.name.Replace(" (Instance)", string.Empty), out var n) ? n : "Kit Paint")}.mat")).ToArray();
                    return look.Frost ? painted.Concat(new[] { FrostMaterial() }).ToArray() : painted;
            }
        }

        private static Material GhostMaterial() => FigureMaterial("Vigil Ghost", "Crpg/Effects/Ghost", m =>
        {
            m.SetColor("_Color", new Color(0.5f, 0.68f, 1f) * 1.3f); // the ward-light #BFD8FF, deepened so it reads blue, not cream
            m.SetFloat("_Alpha", 0.5f);
        });

        private static Material FrostMaterial() => FigureMaterial("Touched Frost", "Crpg/Effects/FrostOverlay", m =>
        {
            m.SetColor("_Color", new Color(0.48f, 0.31f, 0.69f) * 1.6f); // violet #7A4FB0, lifted to glow
        });

        private static Material SlimeMaterial() => FigureMaterial("Sump Slime", "Crpg/Effects/SumpSlime", _ => { });

        private static Material FigureMaterial(string name, string shaderName, System.Action<Material> setup)
        {
            if (!AssetDatabase.IsValidFolder(FigureMaterialFolder))
            {
                AssetDatabase.CreateFolder(KitLibrary.MaterialFolder, "Figures");
            }

            var path = $"{FigureMaterialFolder}/{name}.mat";
            var shader = Shader.Find(shaderName) ?? throw new System.InvalidOperationException($"Missing shader {shaderName}.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            setup(material);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
