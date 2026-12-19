using Crpg.Data;
using UnityEngine;

namespace Crpg.Unity.Characters
{
    /// <summary>
    /// Shows a character's appearance choices on the placeholder figure: body width, head shape, hair style and the
    /// four colors. Primitive shapes only until real character models exist (CG-2: presets, no sliders).
    /// </summary>
    public sealed class AppearanceView : MonoBehaviour
    {
        [SerializeField, Tooltip("The capsule body; tinted with the clothing color.")]
        private Transform body;

        [SerializeField] private Renderer bodyRenderer;

        private Transform _rig;
        private MaterialPropertyBlock _block;
        private GameObject _model;
        private string _modelKey;
        private bool _hidBody;
        private bool _generatedModel;

        /// <summary>BB-5: the real model standing in for the capsule, when the chosen body is one this scene can show.</summary>
        public GameObject Model => _model;

        public Transform Body
        {
            get => body;
            set => body = value;
        }

        public Renderer BodyRenderer
        {
            get => bodyRenderer;
            set => bodyRenderer = value;
        }

        public void Apply(BuildAppearanceData appearance, float heightScale = 1f)
        {
            if (appearance == null || body == null)
            {
                return;
            }

            if (ShowGenerated(appearance) || ShowModel(appearance))
            {
                return;
            }

            Clear();
            _rig = new GameObject("Appearance").transform;
            _rig.SetParent(transform, false);

            var width = appearance.Body == "body.slender" ? 0.62f : appearance.Body == "body.broad" ? 0.92f : 0.76f;
            body.localScale = new Vector3(width, 0.75f * heightScale, width);
            Tint(bodyRenderer, Parse(appearance.ClothingColor, Color.grey));

            var top = body.localPosition.y + body.localScale.y;
            var skin = Parse(appearance.SkinColor, new Color(0.85f, 0.7f, 0.55f));
            var hair = Parse(appearance.HairColor, new Color(0.3f, 0.2f, 0.1f));
            var eyes = Parse(appearance.EyeColor, Color.black);

            var headShape = HeadShape(appearance.Head);
            var head = Part(PrimitiveType.Sphere, "Head", new Vector3(0f, top + 0.18f, 0f), 0.42f * headShape, skin);
            var headRadius = 0.21f * headShape.y;
            for (var side = -1; side <= 1; side += 2)
            {
                Part(PrimitiveType.Sphere, "Eye", head.localPosition + new Vector3(0.08f * side, 0.03f, 0.19f * headShape.z), new Vector3(0.06f, 0.06f, 0.04f), eyes);
            }

            AddHair(appearance.Hair, head.localPosition, headRadius, hair);
        }

        /// <summary>AA-1: takes the head and hair off again (a companion with a model of their own takes this slot).</summary>
        public void Clear()
        {
            ClearRig();
            if (_model != null)
            {
                // Switched off at once: Destroy waits for the end of the frame, and a portrait may be taken before then.
                _model.SetActive(false);
                Destroy(_model);
            }

            _model = null;
            _modelKey = null;
            _generatedModel = false;
            if (_hidBody && bodyRenderer != null)
            {
                bodyRenderer.enabled = true;
            }

            _hidBody = false;
        }

        private void ClearRig()
        {
            if (_rig != null)
            {
                Destroy(_rig.gameObject);
                _rig = null;
            }
        }

        /// <summary>
        /// BB-5: a model body ("body.model.*") the scene's figure library holds is shown as that model, standing where
        /// the capsule stood, in the chosen clothes tint; the capsule, head and hair are put away. False for a stand-in
        /// preset, or when the model isn't on this computer: the capsule figure is built as before.
        /// </summary>
        private bool ShowModel(BuildAppearanceData appearance)
        {
            if (!Crpg.Unity.Art.PartyFigures.CanShow(appearance.Body))
            {
                return false;
            }

            var key = Crpg.Unity.Art.PartyFigures.WearKey(appearance);
            if (_model != null && _modelKey == key)
            {
                return true; // the same look: left standing, so its idle doesn't start again on every click
            }

            Clear();
            _model = Crpg.Unity.Art.PartyFigures.SpawnBody(appearance, transform, false);
            if (_model == null)
            {
                return false;
            }

            _modelKey = key;
            if (bodyRenderer != null && bodyRenderer.enabled)
            {
                bodyRenderer.enabled = false;
                _hidBody = true;
            }

            return true;
        }

        /// <summary>
        /// HH-12/HH-13: an appearance with a generated look is shown as that body, in travelling clothes. A body
        /// already standing is rebuilt in place (a slider drag must not respawn it every step); false when no body can
        /// be generated here, so the model body or the capsule figure is shown instead.
        /// </summary>
        private bool ShowGenerated(BuildAppearanceData appearance)
        {
            var recipe = GeneratedBodies.RecipeOf(appearance);
            if (recipe == null)
            {
                return false;
            }

            var key = GeneratedBodies.WearKey(recipe);
            if (_model != null && _modelKey == key)
            {
                return true;
            }

            if (_model != null && _generatedModel && GeneratedBodies.Apply(_model, recipe))
            {
                // Rebuilt in place: the figure's mark must name what it wears now, or PartyFigures.Dress (and anything
                // else comparing wear keys) would take the old look for the current one.
                _modelKey = key;
                var mark = _model.GetComponent<Crpg.Unity.Art.PartyFigure>();
                if (mark != null)
                {
                    mark.Wears = key;
                }

                return true;
            }

            Clear();
            ClearRig();
            _model = GeneratedBodies.Spawn(recipe, transform, false);
            if (_model == null)
            {
                return false;
            }

            _model.name = Crpg.Unity.Art.PartyFigures.FigureName;
            _model.AddComponent<Crpg.Unity.Art.PartyFigure>().Wears = key;
            _modelKey = key;
            _generatedModel = true;
            if (bodyRenderer != null && bodyRenderer.enabled)
            {
                bodyRenderer.enabled = false;
                _hidBody = true;
            }

            return true;
        }

        private void AddHair(string style, Vector3 head, float radius, Color color)
        {
            switch (style)
            {
                case "hair.none":
                    return;
                case "hair.long":
                    Part(PrimitiveType.Sphere, "Hair", head + new Vector3(0f, 0.06f, -0.03f), new Vector3(0.46f, 0.4f, 0.46f), color);
                    Part(PrimitiveType.Cube, "Hair Back", head + new Vector3(0f, -0.2f, -0.17f), new Vector3(0.4f, 0.45f, 0.1f), color);
                    return;
                case "hair.braided":
                    Part(PrimitiveType.Sphere, "Hair", head + new Vector3(0f, 0.07f, -0.03f), new Vector3(0.45f, 0.36f, 0.45f), color);
                    Part(PrimitiveType.Capsule, "Braid", head + new Vector3(0f, -0.3f, -0.2f), new Vector3(0.09f, 0.25f, 0.09f), color);
                    return;
                case "hair.tied":
                    Part(PrimitiveType.Sphere, "Hair", head + new Vector3(0f, 0.07f, -0.03f), new Vector3(0.45f, 0.36f, 0.45f), color);
                    Part(PrimitiveType.Sphere, "Bun", head + new Vector3(0f, 0.12f, -0.24f), new Vector3(0.18f, 0.18f, 0.18f), color);
                    return;
                case "hair.wild":
                    for (var i = 0; i < 6; i++)
                    {
                        var angle = i * Mathf.PI / 3f;
                        Part(PrimitiveType.Sphere, "Tuft", head + new Vector3(Mathf.Cos(angle) * 0.13f, radius + 0.02f, Mathf.Sin(angle) * 0.13f - 0.03f), Vector3.one * 0.17f, color);
                    }

                    return;
                default: // hair.short
                    Part(PrimitiveType.Sphere, "Hair", head + new Vector3(0f, 0.08f, -0.03f), new Vector3(0.44f, 0.32f, 0.44f), color);
                    return;
            }
        }

        private static Vector3 HeadShape(string head)
        {
            switch (head)
            {
                case "head.2": return new Vector3(0.92f, 1.08f, 0.95f);
                case "head.3": return new Vector3(0.88f, 1f, 0.9f);
                case "head.4": return new Vector3(1.08f, 0.95f, 1f);
                case "head.5": return new Vector3(1.12f, 1.04f, 1.05f);
                case "head.6": return new Vector3(0.95f, 0.92f, 1.05f);
                default: return Vector3.one;
            }
        }

        private Transform Part(PrimitiveType type, string partName, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = partName;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_rig, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            if (bodyRenderer != null)
            {
                renderer.sharedMaterial = bodyRenderer.sharedMaterial;
            }

            Tint(renderer, color);
            return go.transform;
        }

        private Transform Part(PrimitiveType type, string partName, Vector3 position, float size, Color color) =>
            Part(type, partName, position, Vector3.one * size, color);

        private void Tint(Renderer renderer, Color color)
        {
            if (renderer == null)
            {
                return;
            }

            _block = _block ?? new MaterialPropertyBlock();
            renderer.GetPropertyBlock(_block);
            _block.SetColor("_BaseColor", color);
            _block.SetColor("_Color", color);
            renderer.SetPropertyBlock(_block);
        }

        /// <summary>Small ancestries stand shorter on the placeholder figure.</summary>
        public static float HeightFor(AncestryData ancestry) => ancestry != null && ancestry.Size == "small" ? 0.7f : 1f;

        public static Color Parse(string hex, Color fallback) => ColorUtility.TryParseHtmlString(hex, out var color) ? color : fallback;
    }
}
