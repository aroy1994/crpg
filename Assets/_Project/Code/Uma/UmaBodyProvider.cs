using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Characters.Looks;
using Crpg.Unity.Art;
using Crpg.Unity.Characters;
using UMA;
using UMA.CharacterSystem;
using UnityEngine;

namespace Crpg.Uma
{
    /// <summary>
    /// HH-9/HH-13: builds generated hero bodies with UMA. Each body is an unscaled holder (callers scale and place it
    /// freely) with the UMA avatar on a child, scaled to the look's height. Bodies are built at once
    /// (<see cref="Build"/>), so a party slot, the creation preview and a portrait all get a finished, posed body in
    /// the same frame, in edit mode (tests) as in play.
    /// Teen rating: a body is only shown if its underclothes made it onto it; otherwise nothing is shown and the
    /// caller's stand-in is used.
    /// </summary>
    public sealed class UmaBodyProvider : IGeneratedBodyProvider
    {
        public const string AvatarName = "UMA Body";

        /// <summary>The height the clips were measured on (see FigureAnimator.StrideScale).</summary>
        private const float ClipHeight = 1.8f;

        private readonly Dictionary<string, bool> _hasRecipe = new Dictionary<string, bool>(StringComparer.Ordinal);

        private static bool? _ignoreTagDefined;

        /// <summary>Registers this provider when the game starts (and again after a domain reload in the editor).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Register()
        {
            if (!(GeneratedBodies.Provider is UmaBodyProvider))
            {
                GeneratedBodies.Provider = new UmaBodyProvider();
                GeneratedBodies.Reset();
            }
        }

        /// <summary>
        /// A scene is loaded (UMA puts its generator in the active scene and refuses, with an error, between scenes)
        /// and UMA's ignore tag exists (every skeleton build checks it and logs an error without it).
        /// </summary>
        public bool CanBuildNow => SceneReady() && IgnoreTagDefined();

        /// <summary>The active scene is loaded (in the editor outside play, any loaded scene will do, as for UMA).</summary>
        public static bool SceneReady()
        {
            var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (active.IsValid() && active.isLoaded)
            {
                return true;
            }

            if (Application.isPlaying)
            {
                return false;
            }

            for (var i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (scene.IsValid() && scene.isLoaded)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether UMA's ignore tag ("UMAIgnore" unless UMA's settings say otherwise) is in the project's tags. UMA
        /// validates it on every skeleton build, so without it every body would log an error; the stand-ins are
        /// shown instead, with one warning. Checked once (tags can't change while the game runs).
        /// </summary>
        public static bool IgnoreTagDefined()
        {
            if (_ignoreTagDefined.HasValue)
            {
                return _ignoreTagDefined.Value;
            }

            var tag = UMASettings.GetIgnoreTag();
            bool defined;
#if UNITY_EDITOR
            defined = UnityEditorInternal.InternalEditorUtility.tags.Contains(tag);
#else
            // Setting an unknown tag throws (caught here) rather than logging, unlike CompareTag.
            var probe = new GameObject("UMA tag probe") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                probe.tag = tag;
                defined = true;
            }
            catch (UnityException)
            {
                defined = false;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(probe);
            }
#endif
            if (!defined)
            {
                Debug.LogWarning($"Generated bodies are off: UMA needs the tag \"{tag}\" in Project Settings > Tags and Layers. The stand-in figures are shown.");
            }

            _ignoreTagDefined = defined;
            return defined;
        }

        public bool HasRecipe(string recipeName)
        {
            if (string.IsNullOrEmpty(recipeName))
            {
                return false;
            }

            if (!_hasRecipe.TryGetValue(recipeName, out var has))
            {
                var indexer = UMAAssetIndexer.Instance;
                has = indexer != null && indexer.GetRecipe(recipeName, false) != null;
                _hasRecipe[recipeName] = has;
            }

            return has;
        }

        public GameObject Spawn(LookRecipe recipe, Transform parent, bool driven)
        {
            if (recipe == null || !CanBuildNow || UMAAssetIndexer.Instance == null || UMAAssetIndexer.Instance.GetRace(recipe.Race) == null)
            {
                return null;
            }

            var holder = new GameObject(PartyFigures.FigureName);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = Vector3.zero;
            holder.transform.localRotation = Quaternion.identity;

            // Switched off while it is set up, so the avatar's own start-up doesn't build it a second time.
            var avatarObject = new GameObject(AvatarName);
            avatarObject.SetActive(false);
            avatarObject.transform.SetParent(holder.transform, false);
            var avatar = avatarObject.AddComponent<DynamicCharacterAvatar>();
#if UNITY_EDITOR
            // An editor-only field in UMA: it does not exist in the built game.
            avatar.editorTimeGeneration = false;
#endif
            avatar.activeRace.name = recipe.Race;
            avatar.BuildCharacterEnabled = false;
            avatarObject.SetActive(true);

            if (!Build(avatar, recipe))
            {
                UnityEngine.Object.DestroyImmediate(holder);
                return null;
            }

            if (driven)
            {
                var driver = holder.AddComponent<FigureAnimator>();
                driver.StrideScale = recipe.Height / ClipHeight;
                if (Application.isPlaying)
                {
                    // QB-7: a body in the world blinks (portraits and the creation preview stay still).
                    avatarObject.AddComponent<UmaFaceLife>();
                }
            }

            holder.AddComponent<UmaBodyMark>().Look = recipe.Look.Key();
            return holder;
        }

        public bool Apply(GameObject body, LookRecipe recipe)
        {
            var avatar = body != null ? body.GetComponentInChildren<DynamicCharacterAvatar>(true) : null;
            if (avatar == null || recipe == null || !CanBuildNow)
            {
                return false;
            }

            if (!Build(avatar, recipe))
            {
                return false;
            }

            var driver = body.GetComponent<FigureAnimator>();
            if (driver != null)
            {
                driver.StrideScale = recipe.Height / ClipHeight;
            }

            var mark = body.GetComponent<UmaBodyMark>();
            if (mark != null)
            {
                mark.Look = recipe.Look.Key();
            }

            return true;
        }

        /// <summary>The avatar definition for a recipe: race, wardrobe (underclothes first) and DNA.</summary>
        public static AvatarDefinition DefinitionOf(LookRecipe recipe)
        {
            return new AvatarDefinition
            {
                RaceName = recipe.Race,
                Wardrobe = recipe.Wardrobe.ToArray(),
                Dna = recipe.Dna.Select(d => new DnaDef(d.Key, d.Value)).ToArray(),
            };
        }

        /// <summary>
        /// Loads the recipe onto the avatar and generates it at once. False (and the body hidden) if it didn't build or
        /// the underclothes are missing.
        /// </summary>
        public static bool Build(DynamicCharacterAvatar avatar, LookRecipe recipe)
        {
            if (!SceneReady() || !IgnoreTagDefined())
            {
                return false; // never makes UMA create its generator between scenes
            }

            var indexer = UMAAssetIndexer.Instance;
            var generator = indexer != null ? indexer.Generator : null;
            if (generator == null)
            {
                Debug.LogError("UMA has no generator: is UMA set up (UMA Settings, the asset index)?");
                return false;
            }

            var settings = CrpgUmaSettings.Load();
            var controller = settings != null ? settings.For(recipe.FemaleClips) : null;
            if (controller != null)
            {
                avatar.raceAnimationControllers.defaultAnimationController = controller;
            }

            avatar.LoadAvatarDefinition(DefinitionOf(recipe));
            foreach (var color in recipe.Colors)
            {
                if (ColorUtility.TryParseHtmlString(color.Value, out var albedo))
                {
                    var data = new OverlayColorData(3) { name = color.Key };
                    data.channelMask[0] = albedo;
                    avatar.SetRawColor(color.Key, data, false);
                }
            }

            // Generated at once with the DNA just loaded kept (DynamicCharacterAvatar.GenerateNow resets it).
            avatar.activeRace.SetRaceData();
            if (avatar.activeRace.racedata == null)
            {
                return false;
            }

            avatar.BuildCharacter(true, true);
            generator.GenerateSingleUMA(avatar, true);
            generator.Clear();

            if (!WearsUnderclothes(avatar, recipe))
            {
                Debug.LogError($"Generated body for {recipe.Race} is missing its underclothes ({string.Join(", ", recipe.Underclothes)}): not shown.");
                Hide(avatar);
                return false;
            }

            FitHeight(avatar, recipe.Height);
            SetUpAnimator(avatar, controller);
            StripPhysics(avatar.gameObject);
            return true;
        }

        /// <summary>Every underclothes recipe is on the body (teen rating).</summary>
        public static bool WearsUnderclothes(DynamicCharacterAvatar avatar, LookRecipe recipe)
        {
            if (recipe.Underclothes == null || recipe.Underclothes.Count == 0)
            {
                return false;
            }

            var worn = new HashSet<string>(avatar.WardrobeRecipes.Values.Where(r => r != null).Select(r => r.name), StringComparer.Ordinal);
            return recipe.Underclothes.All(worn.Contains);
        }

        /// <summary>
        /// Scales the avatar to the look's height. UMA works out the built body's height from its DNA; ancestries are
        /// sized here rather than by cloning races, so a dwarf or halfling is a smaller, differently proportioned body.
        /// </summary>
        private static void FitHeight(DynamicCharacterAvatar avatar, float height)
        {
            var built = avatar.umaData != null ? avatar.umaData.characterHeight : avatar.characterHeight;
            if (built < 0.5f || built > 3f)
            {
                built = ClipHeight;
            }

            avatar.transform.localScale = Vector3.one * (height / built);
        }

        private static void SetUpAnimator(DynamicCharacterAvatar avatar, RuntimeAnimatorController controller)
        {
            var animator = avatar.GetComponent<Animator>();
            if (animator == null)
            {
                return;
            }

            if (controller != null && animator.runtimeAnimatorController != controller)
            {
                animator.runtimeAnimatorController = controller;
            }

            animator.applyRootMotion = false; // the game moves characters; the clips play in place
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        }

        /// <summary>The party slot moves and is clicked through its own capsule; a body with its own physics would fight it.</summary>
        private static void StripPhysics(GameObject avatarObject)
        {
            foreach (var body in avatarObject.GetComponents<Rigidbody>())
            {
                UnityEngine.Object.DestroyImmediate(body);
            }

            foreach (var collider in avatarObject.GetComponents<Collider>())
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }
        }

        private static void Hide(DynamicCharacterAvatar avatar)
        {
            foreach (var renderer in avatar.GetComponentsInChildren<Renderer>(true))
            {
                renderer.enabled = false;
            }
        }
    }
}
