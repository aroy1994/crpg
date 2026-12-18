using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Unity.Art;
using Crpg.Unity.Characters;
using UnityEngine;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// MQ-13: puts an animal companion's own Meshy model on its combatant, in place of the copy of its master's figure
    /// it starts with (the summoned-creature fallback). Which model comes from the companion type's data
    /// (<see cref="AnimalCompanionData.Model"/>). A rigged one gets a <see cref="FigureAnimator"/>, which plays its idle,
    /// walk, attack and hit from the fight just as it does for people; a static one (hawk, snake, scorpion,
    /// dromaeosaur, bat) has no animator, so <see cref="CreatureMotion"/> breathes it while it stands, slides it when
    /// it moves and lunges and flinches it in the fight.
    /// </summary>
    public static class AnimalCompanionFigure
    {
        /// <summary>The model the combatant's companion type asks for, or null (not a companion, no model, not imported yet).</summary>
        public static GameObject ModelFor(Combatant combatant, ContentRegistry registry)
        {
            var typeId = combatant?.CompanionOf?.CompanionTypeId;
            if (typeId == null || registry == null || !registry.TryGet<AnimalCompanionData>(typeId, out var type))
            {
                return null;
            }

            return MeshyAnimalLibrary.Find(type.Model);
        }

        /// <summary>
        /// Swaps the figure under the view's body for a copy of <paramref name="model"/>: feet on the ground, at the
        /// model's own size (a young wolf is 1.1 m long, a riding drake 3.6 m), the capsule kept for clicks but hidden.
        /// </summary>
        public static GameObject Dress(CombatantView view, GameObject model)
        {
            var body = view != null ? view.Body : null;
            if (body == null || model == null)
            {
                return null;
            }

            // Whatever the master wore (its figure, hand props, the creation figure's head and hair) came along with
            // the copy: none of it is this animal's.
            for (var i = body.childCount - 1; i >= 0; i--)
            {
                Remove(body.GetChild(i).gameObject);
            }

            foreach (var appearance in view.GetComponentsInChildren<AppearanceView>(true))
            {
                foreach (Transform child in appearance.transform)
                {
                    if (child != body && (child.name == "Appearance" || child.name == PartyFigures.FigureName))
                    {
                        Remove(child.gameObject);
                    }
                }

                Object.Destroy(appearance);
            }

            foreach (var worn in view.GetComponentsInChildren<PartyFigure>(true))
            {
                if (worn.gameObject != view.gameObject)
                {
                    Remove(worn.gameObject);
                }
            }

            view.transform.localScale = Vector3.one;
            var standing = view.StandingBodyHeight;
            var figure = Object.Instantiate(model, body, false);
            figure.name = PartyFigures.FigureName;
            var s = body.lossyScale;
            figure.transform.localScale = new Vector3(1f / Mathf.Max(0.0001f, s.x), 1f / Mathf.Max(0.0001f, s.y), 1f / Mathf.Max(0.0001f, s.z));
            figure.transform.localPosition = new Vector3(0f, -standing / Mathf.Max(0.0001f, body.localScale.y), 0f);
            figure.transform.localRotation = Quaternion.identity;
            foreach (var collider in figure.GetComponentsInChildren<Collider>(true))
            {
                Object.Destroy(collider); // the capsule takes the clicks
            }

            if (view.BodyRenderer != null)
            {
                view.BodyRenderer.enabled = false;
            }

            var animator = figure.GetComponentInChildren<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                var driver = figure.GetComponent<FigureAnimator>();
                if (driver == null)
                {
                    driver = figure.AddComponent<FigureAnimator>();
                }

                // The walk clips were made for figures about 1.8 m tall: a small animal takes quicker steps.
                driver.StrideScale = Mathf.Clamp(Size(figure) / 1.8f, 0.2f, 2f);
            }

            return figure;
        }

        private static void Remove(GameObject go)
        {
            go.SetActive(false); // at once: Destroy waits for the end of the frame
            Object.Destroy(go);
        }

        /// <summary>The model's longest side in metres (a quadruped's length, the ape's height).</summary>
        private static float Size(GameObject figure)
        {
            var renderers = figure.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return 1f;
            }

            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        }
    }
}
