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

        [SerializeField] private List<Entry> entries = new List<Entry>();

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
        /// Puts the companion's own model on a party slot. False when this build has no model here (the caller then
        /// shows the creation figure); any model left on the slot by an earlier member is taken off first.
        /// </summary>
        public static bool Dress(CombatantView view, BuildData build)
        {
            if (view == null || view.Body == null || build == null)
            {
                return false;
            }

            var worn = view.Body.GetComponentInChildren<PartyFigure>(true);
            var template = build.CompanionId != null && Library != null ? Library.TemplateFor(build.CompanionId) : null;
            if (template == null)
            {
                Undress(view, worn);
                return false;
            }

            if (worn != null && worn.CompanionId == build.CompanionId)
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
            var figure = Instantiate(template, body);
            figure.name = FigureName;
            var scale = body.localScale;
            figure.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            figure.transform.localPosition = new Vector3(0f, -body.localPosition.y / scale.y, 0f);
            figure.transform.localRotation = Quaternion.identity;
            figure.AddComponent<PartyFigure>().CompanionId = build.CompanionId;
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
