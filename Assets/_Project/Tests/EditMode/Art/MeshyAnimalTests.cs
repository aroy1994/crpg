using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Editor;
using Crpg.Editor.Dressing;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crpg.Tests.EditMode.Art
{
    /// <summary>
    /// MQ-1, MQ-7 and MQ-13: the Meshy animals' import covers all 27 pieces of the r3 art pass, and every place the
    /// data names one ("meshy-animals/&lt;name&gt;": an animal companion's figure, a town dog or cat, a vignette's
    /// hen or lying dog) names a prefab the import makes. Once the import has run (CRPG > Art > Meshy > Import
    /// Animals), the prefabs, the files they come from and the runtime library are checked too.
    /// </summary>
    public class MeshyAnimalTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static bool Imported => AssetDatabase.LoadAssetAtPath<ScriptableObject>(MeshyAnimalImport.LibraryPath) != null;

        [Test]
        public void TheImportCoversAll27Pieces_5ForMq7_14ForMq13_8ForMq1()
        {
            var pieces = MeshyAnimalImport.Pieces;
            Assert.That(pieces.Length, Is.EqualTo(27));
            Assert.That(pieces.Select(p => p.Name).Distinct().Count(), Is.EqualTo(27), "names are unique");
            Assert.That(pieces.Count(p => p.Queue == "MQ-7"), Is.EqualTo(5));
            Assert.That(pieces.Count(p => p.Queue == "MQ-13"), Is.EqualTo(14));
            Assert.That(pieces.Count(p => p.Queue == "MQ-1"), Is.EqualTo(8));
            Assert.That(pieces.Where(p => p.Rig == MeshyAnimalImport.Rig.Wildlife).All(p => p.Queue == "MQ-1"), Is.True);
            foreach (var rigged in pieces.Where(p => p.Rigged))
            {
                Assert.That(rigged.Clips, Does.Contain("idle").And.Contain("walk"), rigged.Name);
                if (rigged.Name != "dog")
                {
                    Assert.That(rigged.Clips, Does.Contain("attack").And.Contain("hit"), rigged.Name);
                }
            }

            Assert.That(MeshyAnimalImport.Find("dog").Clips, Does.Contain("lie").And.Contain("wag"));
            Assert.That(MeshyAnimalImport.Find("ape").Rig, Is.EqualTo(MeshyAnimalImport.Rig.Biped), "the ape alone is Humanoid");
            Assert.That(MeshyAnimalImport.PrefabNames, Does.Contain(MeshyAnimalImport.DogLying));
        }

        [Test]
        public void ClipsAreNamedFromTheTakes_AndOnlyStandingAndWalkingLoop()
        {
            Assert.That(MeshyAnimalImport.ClipName("dog_Rig|dog|idle"), Is.EqualTo("idle"));
            Assert.That(MeshyAnimalImport.ClipName("walk"), Is.EqualTo("walk"));
            Assert.That(MeshyAnimalImport.Loops("idle") && MeshyAnimalImport.Loops("walk") && MeshyAnimalImport.Loops("wag"), Is.True);
            Assert.That(MeshyAnimalImport.Loops("attack") || MeshyAnimalImport.Loops("hit") || MeshyAnimalImport.Loops("lie"), Is.False);
        }

        [Test]
        public void EveryAnimalCompanionType_WearsAMeshyAnimalTheImportMakes()
        {
            var types = Registry.OfType<AnimalCompanionData>().ToList();
            Assert.That(types.Count, Is.EqualTo(14));
            foreach (var type in types)
            {
                AssertMakes(type.Model, type.Id);
            }

            // The rigged ones fight with clips; the static ones are moved by code.
            Assert.That(Registry.Get<AnimalCompanionData>("animal-companion.wolf").Model, Is.EqualTo("meshy-animals/wolf"));
            Assert.That(Registry.Get<AnimalCompanionData>("animal-companion.cat").Model, Is.EqualTo("meshy-animals/lynx"));
            Assert.That(Registry.Get<AnimalCompanionData>("animal-companion.bird").Model, Is.EqualTo("meshy-animals/hawk"));
            Assert.That(Registry.Get<AnimalCompanionData>("animal-companion.riding-drake").Model, Is.EqualTo("meshy-animals/drake"));
        }

        [Test]
        public void TownAnimalsAndVignettes_NameOnlyPrefabsTheImportMakes()
        {
            var groups = Registry.OfType<AnimalSetData>().SelectMany(s => s.Groups).Where(g => IsMeshy(g.Model)).ToList();
            Assert.That(groups.Count(g => g.Kind == "dog"), Is.EqualTo(3), "the three town dogs");
            Assert.That(groups.Count(g => g.Kind == "cat"), Is.EqualTo(2), "the two town cats");
            foreach (var group in groups)
            {
                AssertMakes(group.Model, group.Id);
            }

            // A cat model sits or sleeps: it must never be walked about.
            Assert.That(groups.Where(g => g.Kind == "cat").All(g => g.Tethered), Is.True);

            var pieces = Registry.OfType<DressingSetData>().SelectMany(s => s.Vignettes)
                .Concat(Registry.OfType<TownStateData>().SelectMany(s => s.Vignettes))
                .SelectMany(v => v.Pieces.Select(p => (v.Id, p.Model))).Where(p => IsMeshy(p.Model)).ToList();
            foreach (var (id, model) in pieces)
            {
                AssertMakes(model, id);
                Assert.That(DressingPlacer.ModelPath(model), Is.EqualTo(MeshyAnimalImport.PrefabPath(model.Split('/')[1])), id);
            }

            Assert.That(pieces.Select(p => p.Model), Does.Contain("meshy-animals/dog_lying").And.Contain("meshy-animals/hen").And.Contain("meshy-animals/hen_pecking").And.Contain("meshy-animals/cat_asleep"));
            Assert.That(Registry.Get<FoundStoryData>("found.lost-dog").Vignettes.SelectMany(v => v.Pieces).Select(p => p.Model), Does.Contain("meshy-animals/dog_lying"), "Tinker is a dog now, not a sack");
            Assert.That(DressingPlacer.ModelPath("clutter/barrel"), Is.EqualTo("Assets/_Project/Art/Generated/Blender/clutter/Models/barrel.fbx"), "Blender pieces resolve as before");
        }

        [Test]
        public void OnceImported_EveryPieceHasItsFiles_AndEveryPrefabExists()
        {
            if (!Imported)
            {
                Assert.Inconclusive("Run CRPG > Art > Meshy > Import Animals (Crpg.Editor.MeshyAnimalImport.ImportFromCommandLine) first.");
            }

            foreach (var piece in MeshyAnimalImport.Pieces)
            {
                Assert.That(File.Exists(piece.ModelPath), Is.True, piece.ModelPath);
            }

            foreach (var name in MeshyAnimalImport.PrefabNames)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MeshyAnimalImport.PrefabPath(name));
                Assert.That(prefab, Is.Not.Null, MeshyAnimalImport.PrefabPath(name));
                Assert.That(prefab.GetComponentsInChildren<Collider>(true), Is.Empty, name + ": the combatant's capsule takes the clicks");
                var piece = MeshyAnimalImport.Find(name == MeshyAnimalImport.DogLying ? "dog" : name);
                var animator = prefab.GetComponent<Animator>();
                if (piece.Rigged)
                {
                    Assert.That(animator != null && animator.runtimeAnimatorController != null, Is.True, name + " has its controller");
                    Assert.That(animator.applyRootMotion, Is.False, name + ": no root motion");
                    Assert.That(animator.avatar != null && animator.avatar.isValid, Is.True, name + " has a valid avatar");
                    Assert.That(animator.avatar.isHuman, Is.EqualTo(piece.Rig == MeshyAnimalImport.Rig.Biped), name);
                }
                else
                {
                    Assert.That(animator == null || animator.runtimeAnimatorController == null, Is.True, name + " is static");
                }

                if (name != "bat")
                {
                    Assert.That(prefab.GetComponent<LODGroup>(), Is.Not.Null, name + " has LOD0 and LOD1");
                    Assert.That(prefab.GetComponent<LODGroup>().lodCount, Is.EqualTo(2), name);
                }
            }
        }

        private static bool IsMeshy(string model) => model != null && model.StartsWith(MeshyAnimalImport.Set + "/");

        private static void AssertMakes(string model, string owner)
        {
            Assert.That(IsMeshy(model), Is.True, $"{owner}: \"{model}\" is a meshy-animals/<name> key");
            var name = model.Split('/')[1];
            Assert.That(MeshyAnimalImport.PrefabNames, Does.Contain(name), $"{owner}: the import makes {name}");
            if (Imported)
            {
                Assert.That(File.Exists(MeshyAnimalImport.PrefabPath(name)), Is.True, $"{owner}: {MeshyAnimalImport.PrefabPath(name)}");
            }
        }
    }
}
