using System;
using System.Collections.Generic;
using Crpg.Data;
using Crpg.Unity.Characters;
using Crpg.Unity.Combat;
using UnityEngine;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// AA-1: the companions' own models, for when they walk in the party. The scene builder puts one of these in each
    /// story scene with a ready-made figure per companion (the Meshy model, its animation driver and the weapons from
    /// the companion's build), kept switched off as a template. When a party slot shows a companion who has one, the
    /// slot's capsule is hidden and a copy of the template stands in its place; the main character, and any companion
    /// without a model, keep the creation figure (<see cref="AppearanceView"/>). A scene with no library, or a library
    /// with no entries (a fresh clone without the model files), changes nothing.
    /// BB-5: it also holds the bodies the player can pick for their own character (<see cref="HeroBodyData"/>), each
    /// with its clothes-tint materials. The creation scene has a library too, for the preview and the portraits; the
    /// main character wears the chosen body in play exactly as a companion wears theirs.
    /// </summary>
    public sealed class PartyFigures : MonoBehaviour
    {
        /// <summary>The name every figure under a combatant's body has (CombatantView.Undress looks for it).</summary>
        public const string FigureName = "Figure";

        [Serializable]
        public sealed class Entry
        {
            [Tooltip("companion.* this figure is for.")]
            public string companionId;

            [Tooltip("The dressed figure, switched off; a copy is made for the party slot.")]
            public GameObject figure;
        }

        /// <summary>BB-5: one clothes tint of a hero body: the model's material with the shader's cloth tint switched on.</summary>
        [Serializable]
        public sealed class TintEntry
        {
            public string id;
            public Material material;
        }

        /// <summary>BB-5: a body the player's own character can wear.</summary>
        [Serializable]
        public sealed class BodyEntry
        {
            [Tooltip("body.model.* this figure is for.")]
            public string bodyId;

            [Tooltip("The figure, switched off; a copy is made for the party slot, the creation preview or a portrait.")]
            public GameObject figure;

            [Tooltip("The model's height in meters (a portrait is framed by it).")]
            public float height = 1.75f;

            public List<TintEntry> tints = new List<TintEntry>();
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        [SerializeField] private List<BodyEntry> bodies = new List<BodyEntry>();

        private static PartyFigures _instance;

        public IReadOnlyList<Entry> Entries => entries;

        /// <summary>Used by the scene builder: replaces any earlier figure for the same companion.</summary>
        public void Set(string companionId, GameObject figure)
        {
            entries.RemoveAll(e => e.companionId == companionId);
            entries.Add(new Entry { companionId = companionId, figure = figure });
        }

        public GameObject TemplateFor(string companionId)
        {
            foreach (var entry in entries)
            {
                if (entry.companionId == companionId && entry.figure != null)
                {
                    return entry.figure;
                }
            }

            return null;
        }

        public IReadOnlyList<BodyEntry> Bodies => bodies;

        /// <summary>Used by the scene builder: replaces any earlier figure for the same body.</summary>
        public void SetBody(string bodyId, GameObject figure, float height, IEnumerable<TintEntry> tints)
        {
            bodies.RemoveAll(b => b.bodyId == bodyId);
            bodies.Add(new BodyEntry { bodyId = bodyId, figure = figure, height = height, tints = new List<TintEntry>(tints ?? new TintEntry[0]) });
        }

        public BodyEntry BodyFor(string bodyId)
        {
            foreach (var body in bodies)
            {
                if (body.bodyId == bodyId && body.figure != null)
                {
                    return body;
                }
            }

            return null;
        }

        /// <summary>
        /// BB-5: true when the open scene can show this body as a real model. Character creation offers a body only
        /// then, and everything that draws the hero asks here before falling back to the stand-in figure.
        /// </summary>
        public static bool CanShow(string bodyId) => !string.IsNullOrEmpty(bodyId) && Library != null && Library.BodyFor(bodyId) != null;

        /// <summary>The body's height in meters, or 0 when the scene can't show it.</summary>
        public static float HeightOf(string bodyId) => CanShow(bodyId) ? Library.BodyFor(bodyId).height : 0f;

        /// <summary>What a figure for this appearance is a copy of (<see cref="PartyFigure.Wears"/>): body and tint.</summary>
        public static string WearKey(BuildAppearanceData appearance) => $"{appearance?.Body}|{appearance?.ClothingTint}";

        /// <summary>
        /// BB-5: a copy of the appearance's body under <paramref name="parent"/>, feet at the parent's origin, in the
        /// chosen clothes tint, switched on. With <paramref name="driven"/> false the walk-and-fight driver is taken
        /// off, so the copy only stands and breathes (the creation preview, a portrait). Null when the scene can't
        /// show this body.
        /// </summary>
        public static GameObject SpawnBody(BuildAppearanceData appearance, Transform parent, bool driven)
        {
            var body = appearance != null && CanShow(appearance.Body) ? Library.BodyFor(appearance.Body) : null;
            if (body == null)
            {
                return null;
            }

            // The template is switched off, so the copy is too: nothing on it has woken up yet and the driver can
            // still be removed without it ever having run.
            var figure = Instantiate(body.figure, parent);
            figure.name = FigureName;
            figure.transform.localPosition = Vector3.zero;
            figure.transform.localRotation = Quaternion.identity;
            if (!driven)
            {
                var driver = figure.GetComponent<FigureAnimator>();
                if (driver != null)
                {
                    DestroyImmediate(driver);
                }

                // The driver would have said so: whoever shows the copy places it, the clips play on the spot.
                var animator = figure.GetComponent<Animator>();
                if (animator != null)
                {
                    animator.applyRootMotion = false;
                }
            }

            var tint = TintOf(body, appearance.ClothingTint);
            if (tint != null)
            {
                foreach (var renderer in figure.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var materials = new Material[renderer.sharedMaterials.Length];
                    for (var i = 0; i < materials.Length; i++)
                    {
                        materials[i] = tint;
                    }

                    renderer.sharedMaterials = materials;
                }
            }

            figure.AddComponent<PartyFigure>().Wears = WearKey(appearance);
            figure.SetActive(true);
            return figure;
        }

        private static Material TintOf(BodyEntry body, string tintId)
        {
            if (string.IsNullOrEmpty(tintId))
            {
                return null;
            }

            foreach (var tint in body.tints)
            {
                if (tint.id == tintId)
                {
                    return tint.material; // may be null (the material wasn't built): the model's own colors then
                }
            }

            return null;
        }

        /// <summary>FF-11: the companion's model to copy (a companion met in the valley), or null.</summary>
        public static GameObject TemplateOf(string companionId) => Library != null ? Library.TemplateFor(companionId) : null;

        private static PartyFigures Library
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<PartyFigures>();
                }

                return _instance;
            }
        }

        /// <summary>
        /// Puts the member's own model on a party slot: a companion's, or (BB-5) the body the player chose for the main
        /// character. False when this build has no model here (the caller then shows the creation figure); any model
        /// left on the slot by an earlier member is taken off first.
        /// </summary>
        public static bool Dress(CombatantView view, BuildData build)
        {
            if (view == null || view.Body == null || build == null)
            {
                return false;
            }

            var worn = view.Body.GetComponentInChildren<PartyFigure>(true);
            var isCompanion = !string.IsNullOrEmpty(build.CompanionId);
            var template = isCompanion && Library != null ? Library.TemplateFor(build.CompanionId) : null;
            // HH-13: a hero with a generated look wears that body (in their equipped armour's outfit).
            var generated = isCompanion ? null : GeneratedBodies.RecipeOf(build);
            var heroBody = !isCompanion && generated == null && build.Appearance != null && CanShow(build.Appearance.Body);
            if (template == null && !heroBody && generated == null)
            {
                Undress(view, worn);
                return false;
            }

            var wears = isCompanion ? build.CompanionId : generated != null ? GeneratedBodies.WearKey(generated) : WearKey(build.Appearance);
            if (worn != null && worn.Wears == wears)
            {
                return true; // already wearing it (this runs again after every level-up and equipment change)
            }

            Undress(view, worn);
            var creation = view.GetComponent<AppearanceView>();
            if (creation != null)
            {
                creation.Clear();
            }

            // Under the capsule, like the foes' figures: feet on the ground, the capsule's own scale undone.
            var body = view.Body;
            GameObject figure;
            if (isCompanion)
            {
                figure = Instantiate(template, body);
                figure.name = FigureName;
                var mark = figure.AddComponent<PartyFigure>();
                mark.CompanionId = build.CompanionId;
                mark.Wears = wears;
            }
            else if (generated != null)
            {
                figure = GeneratedBodies.Spawn(generated, body, true);
                if (figure == null)
                {
                    return false; // the body couldn't be built here: the creation figure shows
                }

                figure.name = FigureName;
                figure.AddComponent<PartyFigure>().Wears = wears;
            }
            else
            {
                figure = SpawnBody(build.Appearance, body, true);
            }

            var scale = body.localScale;
            figure.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            figure.transform.localPosition = new Vector3(0f, -body.localPosition.y / scale.y, 0f);
            figure.transform.localRotation = Quaternion.identity;
            figure.SetActive(true);
            if (view.BodyRenderer != null)
            {
                view.BodyRenderer.enabled = false; // CombatantView.Dressed: tints now show on the ring
            }

            return true;
        }

        private static void Undress(CombatantView view, PartyFigure worn)
        {
            if (worn == null)
            {
                return;
            }

            // Renamed and unparented now: Destroy waits for the end of the frame, and a new figure may arrive first.
            worn.gameObject.name = "Old Figure";
            worn.gameObject.SetActive(false);
            worn.transform.SetParent(null, false);
            Destroy(worn.gameObject);
            if (view.BodyRenderer != null)
            {
                view.BodyRenderer.enabled = true;
            }
        }
    }
}
