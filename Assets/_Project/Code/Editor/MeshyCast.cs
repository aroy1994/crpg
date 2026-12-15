using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// AA-1: who is played by which Meshy model. The table is data
    /// (Art/Generated/Characters/meshy-characters.json): the 31 characters with their height, sex (for the women's
    /// idle and walk) and folder; which scene people, creatures, portraits and companions each one stands for; the
    /// clothes tints; and the town extras' assignment. The scene builders ask here and get a figure, or null when that
    /// character's prefab hasn't been built on this computer (a fresh clone, a half-finished import): they then keep
    /// today's Polytope figure or capsule.
    /// </summary>
    public static class MeshyCast
    {
        public const string TablePath = MeshyCharacterImporter.Folder + "meshy-characters.json";

        /// <summary>The height the shared clips' stride was measured on (FigureAnimator's clip speeds are for this figure).</summary>
        public const float ClipFigureHeight = 1.8f;

        public const string RookSlug = "matthias-rook";

        /// <summary>The Rook built through the Meshy API in the first pipeline run (docs/art/meshy-pipeline.md).</summary>
        public const string ApiRookAsset = "matthias-rook";

        /// <summary>
        /// Which Rook the game uses: true is the web-made one from Batch 9 (Characters/matthias-rook-web), false the
        /// API-built one (Characters/matthias-rook). Both can be imported side by side to compare. Not a const, so
        /// changing it doesn't leave unreachable code behind.
        /// </summary>
        public static readonly bool UseWebRook = true;

        [Serializable]
        public sealed class Character
        {
            public string slug;
            public string meshyName;
            public string use;
            public float height;
            public bool female;
            public string folder;
            public string asset;
            public string controller;
            public string[] people;
            public string[] creatures;
            public string portrait;
            public string companion;
            public bool placed;

            public bool IdleOnly => controller == "idle";
        }

        [Serializable]
        public sealed class Tint
        {
            public string name;
            public string color;
            public float strength;
            public float greyKeep;
        }

        [Serializable]
        public sealed class Look
        {
            public string creature;
            public string name;
            public string model;
            public string tint;
        }

        [Serializable]
        public sealed class Extra
        {
            public int extra;
            public string role;
            public string routine;
            public string model;
            public string tint;
        }

        [Serializable]
        public sealed class Table
        {
            public Character[] characters = new Character[0];
            public Tint[] tints = new Tint[0];
            public Look[] creatures = new Look[0];
            public Look[] miners = new Look[0];
            public Look[] tavernStaff = new Look[0];
            public Extra[] townsfolk = new Extra[0];
        }

        private static Table _table;

        /// <summary>The table, read once a session; <see cref="Reload"/> reads it again after an edit.</summary>
        public static Table Data
        {
            get
            {
                if (_table == null)
                {
                    Reload();
                }

                return _table;
            }
        }

        public static void Reload()
        {
            // Read from disk, not through the asset database: this also runs before the first import of a fresh clone.
            _table = File.Exists(TablePath) ? JsonUtility.FromJson<Table>(File.ReadAllText(TablePath)) : new Table();
            if (_table.characters.Length == 0)
            {
                Debug.LogWarning($"MESHY no characters in {TablePath}: every figure keeps its stand-in.");
            }
        }

        public static Character Find(string slug) => string.IsNullOrEmpty(slug) ? null : Data.characters.FirstOrDefault(c => c.slug == slug);

        /// <summary>The file name the character's FBX, material and prefab carry (Rook has two: see <see cref="UseWebRook"/>).</summary>
        public static string AssetOf(Character character) =>
            character.slug == RookSlug && !UseWebRook ? ApiRookAsset : character.asset;

        public static string FolderOf(Character character) =>
            character.slug == RookSlug && !UseWebRook ? MeshyCharacterImporter.Folder + ApiRookAsset : character.folder;

        /// <summary>The folder of a character by its asset name, or null when the table doesn't list it (the builder then uses Characters/&lt;name&gt;).</summary>
        public static string FolderOfAsset(string asset) => Data.characters.FirstOrDefault(c => c.asset == asset)?.folder;

        public static string ModelPath(Character character) => $"{FolderOf(character)}/{AssetOf(character)}.fbx";

        public static string PrefabPath(Character character) => $"{FolderOf(character)}/{AssetOf(character)}.prefab";

        public static string MaterialPath(Character character, string tint = null) =>
            $"{FolderOf(character)}/{AssetOf(character)}_{(string.IsNullOrEmpty(tint) ? "Painted" : "Tint_" + tint)}.mat";

        /// <summary>Short legs take quicker steps: the figure's size against the one the clips were measured on.</summary>
        public static float StrideScale(Character character) => Mathf.Max(0.3f, character.height / ClipFigureHeight);

        public static Character ForPerson(string sceneName) => Data.characters.FirstOrDefault(c => c.placed && c.people != null && c.people.Contains(sceneName));

        public static Character ForPortrait(string portraitId) => Data.characters.FirstOrDefault(c => c.placed && c.portrait == portraitId);

        public static Character ForCompanion(string companionId) => Data.characters.FirstOrDefault(c => c.placed && c.companion == companionId);

        public static IEnumerable<Character> Companions => Data.characters.Where(c => c.placed && !string.IsNullOrEmpty(c.companion));

        /// <summary>The model and tint a creature wears: its row in "creatures", else the character that lists it; null for anything else.</summary>
        public static Look ForCreature(string creatureId)
        {
            var look = Data.creatures.FirstOrDefault(l => l.creature == creatureId);
            if (look != null)
            {
                return look;
            }

            var own = Data.characters.FirstOrDefault(c => c.placed && c.creatures != null && c.creatures.Contains(creatureId));
            return own == null ? null : new Look { creature = creatureId, model = own.slug, tint = string.Empty };
        }

        /// <summary>The town extra with this number (1 is the first), or null when the table gives it no model (the children).</summary>
        public static Extra ForExtra(int number)
        {
            var extra = Data.townsfolk.FirstOrDefault(e => e.extra == number);
            return extra == null || string.IsNullOrEmpty(extra.model) ? null : extra;
        }

        /// <summary>Every tint a model is given anywhere in the table (the build makes one material for each).</summary>
        public static IEnumerable<string> TintsOf(string slug) =>
            Data.creatures.Concat(Data.miners).Concat(Data.tavernStaff).Where(l => l.model == slug).Select(l => l.tint)
                .Concat(Data.townsfolk.Where(e => e.model == slug).Select(e => e.tint))
                .Where(t => !string.IsNullOrEmpty(t)).Distinct();

        public static GameObject Prefab(Character character)
        {
            // The prefab is committed but its model is not (D29): without the model file it is an empty shell, and
            // the old figure must be made instead.
            if (character == null || !character.placed || !File.Exists(ModelPath(character)))
            {
                return null;
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(character));
        }

        /// <summary>
        /// A copy of the character's prefab in the open scene, in the tint's material when one is asked for. A plain
        /// copy, as every other figure the scene builders make: the builder changes it freely (material, props in its
        /// hands, drivers), and the scenes are rebuilt after the characters are. Null when the prefab isn't built here.
        /// </summary>
        public static GameObject Spawn(string slug, string tint = null)
        {
            var character = Find(slug);
            var prefab = Prefab(character);
            if (prefab == null)
            {
                return null;
            }

            var figure = UnityEngine.Object.Instantiate(prefab);
            figure.name = Crpg.Unity.Art.PartyFigures.FigureName;
            // The prefab's own capsule is for looking at it alone (the test scene). In a story scene whatever the
            // figure stands for (an NPC's capsule, a combatant, a town extra) already takes the clicks.
            UnityEngine.Object.DestroyImmediate(figure.GetComponent<CapsuleCollider>());
            if (!string.IsNullOrEmpty(tint))
            {
                var material = MeshyCharacterPipeline.TintMaterial(character, tint);
                if (material != null)
                {
                    foreach (var renderer in figure.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                    }
                }
            }

            return figure;
        }

        /// <summary>The named socket the prefab build put on the figure (Hand_R, Hand_L, Back); null on anything else.</summary>
        public static Transform Socket(GameObject figure, string socket) =>
            figure.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == socket);
    }
}
