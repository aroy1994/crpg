using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crpg.Tests.EditMode.Art
{
    /// <summary>
    /// AA-1: the cast table (who wears which Meshy model) is sound, and every character built on this computer is a
    /// valid Humanoid at its table height with the right controller. The models are laptop-only (D29), so on a
    /// computer without them the prefab checks are skipped, not failed.
    /// </summary>
    public class MeshyCharacterTests
    {
        // The same paths and names as MeshyCast and MeshyCharacterBuilder (this assembly does not reference the editor tools).
        private const string TablePath = "Assets/_Project/Art/Generated/Characters/meshy-characters.json";
        private const string SharedController = "Assets/_Project/Art/Generated/Characters/Humanoid.controller";
        private const string WomenController = "Assets/_Project/Art/Generated/Characters/Humanoid_Female.overrideController";
        private const string ApiRookFolder = "Assets/_Project/Art/Generated/Characters/matthias-rook";
        private const string TintShader = "Crpg/Art/MaskTint";
        private const int TownExtras = 42; // 2026-12-18: extras 36 to 42 (DD-9, DD-10) got Meshy looks too
        private const int ChildExtras = 5;

        [Serializable]
        private sealed class Character
        {
            public string slug;
            public float height;
            public bool female;
            public string folder;
            public string asset;
            public string controller;
            public string[] people = new string[0];
            public string[] creatures = new string[0];
            public string portrait;
            public string companion;
            public bool placed;
        }

        [Serializable]
        private sealed class Tint
        {
            public string name;
            public string color;
        }

        [Serializable]
        private sealed class Look
        {
            public string creature;
            public string name;
            public string model;
            public string tint;
        }

        [Serializable]
        private sealed class Extra
        {
            public int extra;
            public string role;
            public string model;
            public string tint;
        }

        [Serializable]
        private sealed class Table
        {
            public Character[] characters = new Character[0];
            public Tint[] tints = new Tint[0];
            public Look[] creatures = new Look[0];
            public Look[] miners = new Look[0];
            public Look[] tavernStaff = new Look[0];
            public Extra[] townsfolk = new Extra[0];
        }

        private static Table Load()
        {
            Assert.IsTrue(File.Exists(TablePath), TablePath + " is missing");
            return JsonUtility.FromJson<Table>(File.ReadAllText(TablePath));
        }

        private static string ModelPath(Character c) => $"{c.folder}/{c.asset}.fbx";

        private static string PrefabPath(Character c) => $"{c.folder}/{c.asset}.prefab";

        /// <summary>Built here: the prefab and the model it's made of are both on this computer.</summary>
        private static bool BuiltHere(Character c) => File.Exists(PrefabPath(c)) && File.Exists(ModelPath(c));

        // ---- The table ----

        [Test]
        public void TheCastTable_IsWhole()
        {
            var table = Load();
            Assert.GreaterOrEqual(table.characters.Length, 31, "the 31 characters of AA-1");
            CollectionAssert.AllItemsAreUnique(table.characters.Select(c => c.slug).ToList(), "slugs");
            CollectionAssert.AllItemsAreUnique(table.characters.Select(c => c.folder + "/" + c.asset).ToList(), "asset paths");
            CollectionAssert.AllItemsAreUnique(table.tints.Select(t => t.name).ToList(), "tint names");
            foreach (var c in table.characters)
            {
                Assert.That(c.height, Is.InRange(0.8f, 3f), c.slug + " height");
                Assert.That(c.controller, Is.EqualTo("shared").Or.EqualTo("idle"), c.slug + " controller");
                StringAssert.StartsWith("Assets/_Project/Art/Generated/", c.folder, c.slug);
                Assert.AreNotEqual(ApiRookFolder, c.folder, "the web-made Rook must not land on the API-built one");
            }

            foreach (var tint in table.tints)
            {
                Assert.IsTrue(ColorUtility.TryParseHtmlString(tint.color, out _), $"tint {tint.name}: {tint.color} is not a color");
            }

            // Every look anywhere in the table names a model and a tint that exist.
            var models = new HashSet<string>(table.characters.Select(c => c.slug));
            var tints = new HashSet<string>(table.tints.Select(t => t.name));
            var looks = table.creatures.Select(l => (who: l.creature, l.model, l.tint))
                .Concat(table.miners.Select((l, i) => (who: "miner " + i, l.model, l.tint)))
                .Concat(table.tavernStaff.Select(l => (who: l.name, l.model, l.tint)))
                .Concat(table.townsfolk.Where(e => !string.IsNullOrEmpty(e.model)).Select(e => (who: "extra " + e.extra, e.model, e.tint)));
            foreach (var (who, model, tint) in looks)
            {
                Assert.IsTrue(models.Contains(model), $"{who}: no character \"{model}\"");
                Assert.IsTrue(string.IsNullOrEmpty(tint) || tints.Contains(tint), $"{who}: no tint \"{tint}\"");
            }

            // A person, a creature or a companion is claimed by one character only, or the scene would depend on row order.
            CollectionAssert.AllItemsAreUnique(table.characters.SelectMany(c => c.people).ToList(), "people");
            CollectionAssert.AllItemsAreUnique(table.creatures.Select(l => l.creature).ToList(), "creatures");
            CollectionAssert.AllItemsAreUnique(table.characters.Select(c => c.companion).Where(id => !string.IsNullOrEmpty(id)).ToList(), "companions");
            Assert.AreEqual(3, table.characters.Count(c => !string.IsNullOrEmpty(c.companion)), "Wren, Tobs and Vance");

            // The howe-guard is built and kept, and stands in no scene.
            var unplaced = table.characters.Where(c => !c.placed).ToList();
            foreach (var c in unplaced)
            {
                Assert.IsFalse(looks.Any(l => l.model == c.slug) || c.people.Length > 0 || c.creatures.Length > 0, c.slug + " is marked as not placed, but something wears it");
            }
        }

        [Test]
        public void Townsfolk_EveryExtraHasALook_AndNoTwoShareModelAndTint()
        {
            var table = Load();
            CollectionAssert.AreEqual(Enumerable.Range(1, TownExtras).ToList(), table.townsfolk.Select(e => e.extra).OrderBy(n => n).ToList(),
                "one row for each of the town's extras, in the order GreyboxBuilder.SilverdellExtras makes them");

            // No child model was made: the children keep their Polytope figures. Everyone else has a model.
            var without = table.townsfolk.Where(e => string.IsNullOrEmpty(e.model)).ToList();
            Assert.LessOrEqual(without.Count, ChildExtras);
            Assert.IsTrue(without.All(e => e.role == "Child"), "only children go without a model: " + string.Join(", ", without.Select(e => e.extra)));

            // Stronger than "never side by side": the same model in the same clothes appears once in the whole town.
            var twice = table.townsfolk.Where(e => !string.IsNullOrEmpty(e.model)).GroupBy(e => e.model + "/" + e.tint).Where(g => g.Count() > 1)
                .Select(g => $"{g.Key} (extras {string.Join(", ", g.Select(e => e.extra))})").ToList();
            Assert.IsEmpty(twice, "same model and tint twice: " + string.Join("; ", twice));

            // A model with a portrait is one person's face: it isn't reused for the crowd.
            var named = new HashSet<string>(table.characters.Where(c => !string.IsNullOrEmpty(c.portrait)).Select(c => c.slug));
            var borrowed = table.townsfolk.Where(e => named.Contains(e.model)).Select(e => $"extra {e.extra} wears {e.model}").ToList();
            Assert.IsEmpty(borrowed, string.Join("; ", borrowed));
        }

        [Test]
        public void Townsfolk_RecastExtras_MatchThePeopleTheyBecame()
        {
            // Owner, 2026-12-18 (Batch 13 question 7): extras recast from the existing Meshy set to fit their person
            // (docs/world/dell-valley.md). Women wear a woman's model, men a man's, halflings a halfling-sized one.
            var table = Load();
            var models = table.characters.ToDictionary(c => c.slug);
            Character Of(int extra) => models[table.townsfolk.Single(e => e.extra == extra).model];

            var women = new[] { 13, 15, 37, 40 }; // Lettice Ashworth, Faith Thatcher, Ada Moss, Wenna Hollis
            var men = new[] { 6, 11, 32, 35, 39, 42 }; // Fenwick Tully, Rab Grieve, Nicolas Coldwell, Master Quill, Dunstan Pole, Ezra Coyle
            var halflings = new[] { 7, 8, 25, 34, 36 }; // Quince Hayward, Dewberry, Barnaby, the Hobb twins, Wilber Tumblebank
            foreach (var extra in women)
            {
                Assert.IsTrue(Of(extra).female, $"extra {extra} is a woman");
            }

            foreach (var extra in men)
            {
                Assert.IsFalse(Of(extra).female, $"extra {extra} is a man");
            }

            foreach (var extra in halflings)
            {
                Assert.Less(Of(extra).height, 1.2f, $"extra {extra} is a halfling");
            }

            Assert.AreEqual("elder", Of(32).slug, "the miller, as dell-valley.md casts him");
        }

        // ---- The built prefabs ----

        [Test]
        public void EveryBuiltCharacter_IsAValidHumanoid_WithItsController_AtItsHeight()
        {
            var table = Load();
            var built = table.characters.Where(BuiltHere).ToList();
            if (built.Count == 0)
            {
                Assert.Ignore("No Meshy character is built on this computer (CRPG > Art > Meshy > Import Built Characters, then Build All Characters).");
            }

            var problems = new List<string>();
            foreach (var c in built)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(c));
                var animator = prefab != null ? prefab.GetComponent<Animator>() : null;
                if (animator == null)
                {
                    problems.Add($"{c.slug}: the prefab has no Animator");
                    continue;
                }

                if (animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                {
                    problems.Add($"{c.slug}: the avatar is not a valid Humanoid");
                }

                if (animator.applyRootMotion)
                {
                    problems.Add($"{c.slug}: root motion is on (the NavMeshAgent moves it)");
                }

                var expected = ExpectedController(c);
                var actual = AssetDatabase.GetAssetPath(animator.runtimeAnimatorController);
                if (actual != expected)
                {
                    problems.Add($"{c.slug}: controller is \"{actual}\", expected \"{expected}\"");
                }

                var height = Height(prefab);
                if (Mathf.Abs(height - c.height) > c.height * 0.05f)
                {
                    problems.Add($"{c.slug}: {height:0.00} m tall, the table says {c.height:0.00} m (more than 5 % off)");
                }

                if (prefab.GetComponentInChildren<LODGroup>(true) == null)
                {
                    problems.Add($"{c.slug}: no LOD group");
                }

                var names = new HashSet<string>(prefab.GetComponentsInChildren<Transform>(true).Select(t => t.name));
                foreach (var socket in new[] { "Hand_R", "Hand_L", "Back" })
                {
                    if (!names.Contains(socket))
                    {
                        problems.Add($"{c.slug}: no {socket} socket");
                    }
                }
            }

            Debug.Log($"AA-1: {built.Count} of {table.characters.Length} Meshy characters are built here: {string.Join(", ", built.Select(c => c.slug))}");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>The shared controller; for a woman its override when that was built (it needs the free animation pack's female clips); the idle-only one beside the model.</summary>
        private static string ExpectedController(Character c)
        {
            if (c.controller == "idle")
            {
                return $"{c.folder}/{c.asset}_Idle.controller";
            }

            return c.female && File.Exists(WomenController) ? WomenController : SharedController;
        }

        /// <summary>From the most detailed mesh's own bounds, through its renderer's transform (a skinned renderer's world bounds are padded).</summary>
        private static float Height(GameObject prefab)
        {
            var renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh != null).ToList();
            if (renderers.Count == 0)
            {
                return 0f;
            }

            var best = renderers.OrderByDescending(r => r.sharedMesh.vertexCount).First();
            var bounds = best.sharedMesh.bounds;
            var low = float.MaxValue;
            var high = float.MinValue;
            for (var corner = 0; corner < 8; corner++)
            {
                var local = new Vector3((corner & 1) == 0 ? bounds.min.x : bounds.max.x, (corner & 2) == 0 ? bounds.min.y : bounds.max.y, (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                var y = prefab.transform.InverseTransformPoint(best.transform.TransformPoint(local)).y;
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }

            return high - low;
        }

        // ---- The clothes tint ----

        [Test]
        public void TheClothesTint_Compiles()
        {
            var shader = Shader.Find(TintShader);
            Assert.IsNotNull(shader, TintShader);
            foreach (var fog in new[] { "FOG_EXP2", "FOG_LINEAR" })
            {
                var material = new Material(shader);
                material.EnableKeyword("_BASE_ONLY");
                material.EnableKeyword("_PAINTED");
                material.EnableKeyword("_CLOTH_TINT");
                material.EnableKeyword(fog);
                for (var pass = 0; pass < shader.passCount; pass++)
                {
                    ShaderUtil.CompilePass(material, pass, true);
                }

                UnityEngine.Object.DestroyImmediate(material);
            }

            var errors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                .Select(m => $"{m.message} (line {m.line}, {m.platform})").ToList();
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }
    }
}
