using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Crpg.Unity.Dialogue
{
    /// <summary>
    /// QB-7: in a conversation the background softens, so the eye goes to the faces. A global volume of its own (above
    /// every area look, which are per-area and blended by <see cref="Art.AreaLookDirector"/>) carries a Gaussian depth of
    /// field: URP's Gaussian mode blurs only what's beyond its start, so the people in the shot stay sharp. Its weight
    /// follows the camera's conversation blend, so it fades in and out with the push-in and is off the rest of the time.
    /// Gaussian is the cheap mode (half resolution), within the Medium budget; on Low there is none.
    /// </summary>
    public sealed class DialogueDepthOfField : MonoBehaviour
    {
        /// <summary>Above the area looks (20 to 80) and the brightness option (1000), which touch no depth of field.</summary>
        public const float Priority = 1100f;

        /// <summary>The blur starts this far behind the point the camera looks at (meters) ...</summary>
        public const float StartBehind = 3f;

        /// <summary>... and is full this much further on.</summary>
        public const float Ramp = 9f;

        /// <summary>How soft the far background gets (URP's Gaussian max radius, 0.5 to 1.5).</summary>
        public const float MaxRadius = 1.1f;

        /// <summary>Fading in, the blur starts this much further out and draws in (meters).</summary>
        private const float FadeFrom = 120f;

        private static DialogueDepthOfField _instance;
        private Volume _volume;
        private DepthOfField _dof;
        private float _shown;

        /// <summary>For tests: how much of the blur shows now (0 out of a conversation).</summary>
        public static float Weight => _instance != null && _instance._volume != null && _instance._volume.enabled ? _instance._shown : 0f;

        /// <summary>Where the blur starts now (meters from the camera); for tests.</summary>
        public static float Start => _instance != null && _instance._dof != null ? _instance._dof.gaussianStart.value : 0f;

        /// <summary>Called by the camera rig every frame it moves the view.</summary>
        public static void Follow(Camera camera, float blend, Vector3 lookPoint, float lookDistance)
        {
            if (!Application.isPlaying || camera == null)
            {
                return;
            }

            var on = blend > 0f && Settings.GraphicsQuality.Current != Settings.GraphicsQuality.Low;
            if (!on && _instance == null)
            {
                return;
            }

            if (_instance == null)
            {
                _instance = new GameObject("Dialogue Depth of Field").AddComponent<DialogueDepthOfField>();
                _instance.Build();
            }

            _instance.Apply(on ? blend : 0f, lookDistance);
        }

        private void Build()
        {
            _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = Priority;
            _volume.weight = 0f;
            _volume.enabled = false;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Dialogue Depth of Field (runtime)";
            profile.hideFlags = HideFlags.DontSave;
            _dof = profile.Add<DepthOfField>(false);
            _dof.mode.Override(DepthOfFieldMode.Gaussian);
            _dof.gaussianMaxRadius.Override(MaxRadius);
            _dof.highQualitySampling.Override(false);
            _dof.gaussianStart.Override(20f);
            _dof.gaussianEnd.Override(30f);
            _volume.sharedProfile = profile;
        }

        private void Apply(float blend, float lookDistance)
        {
            var weight = blend * blend * (3f - (2f * blend));
            _shown = weight;
            // The volume stays at full weight and the blur fades by drawing in from far away: a part-weight volume would
            // blend the start toward URP's default (10 m) and could blur the speaker for a moment on the way in.
            _volume.weight = 1f;
            _volume.enabled = weight > 0.001f;
            if (_volume.enabled)
            {
                var start = Mathf.Max(1f, lookDistance + StartBehind) + ((1f - weight) * FadeFrom);
                _dof.gaussianStart.Override(start);
                _dof.gaussianEnd.Override(start + Ramp + ((1f - weight) * FadeFrom));
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }

            if (_volume != null && _volume.sharedProfile != null)
            {
                Destroy(_volume.sharedProfile);
            }
        }
    }
}
