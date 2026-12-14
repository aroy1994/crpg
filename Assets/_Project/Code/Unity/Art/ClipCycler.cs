using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// Art test scenes for AI-made characters (Art_RookTest): not gameplay. Plays every state of the characters'
    /// controller in turn on all of them at once, and switches the lighting preset after each full round.
    /// Keys: 1 = dungeon, 2 = town at dusk, Space = next clip now.
    /// </summary>
    public sealed class ClipCycler : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Preset
        {
            public string name;
            [Tooltip("The preset's Volume and lights.")]
            public GameObject root;
            public Color ambientSky;
            public Color ambientEquator;
            public Color ambientGround;
            public Color background;
        }

        [SerializeField] private Animator[] animators = new Animator[0];
        [SerializeField, Tooltip("Animator state names, played in this order.")]
        private string[] states = new string[0];
        [SerializeField, Tooltip("Seconds each state shows; 0 = its clip's length (two loops for looping clips) plus a beat.")]
        private float[] holds = new float[0];
        [SerializeField] private Preset[] presets = new Preset[0];
        [SerializeField] private Camera viewCamera;

        private int preset;
        private bool skip;

        /// <summary>The state playing now (for the on-screen label).</summary>
        public string Current { get; private set; }

        /// <summary>
        /// The kneel states are held by the Kneel and Pray bools: with them false the controller leaves at once (to
        /// Idle or the stand-up), so set them to match the state about to be shown.
        /// </summary>
        public static void HoldBools(Animator animator, string state)
        {
            bool pray = state == "Pray_Kneeling";
            bool kneel = pray || state == "Kneel_Down" || state == "Kneel_Idle";
            foreach (var parameter in animator.parameters)
            {
                if (parameter.type != AnimatorControllerParameterType.Bool)
                {
                    continue;
                }

                if (parameter.name == "Kneel")
                {
                    animator.SetBool("Kneel", kneel);
                }
                else if (parameter.name == "Pray")
                {
                    animator.SetBool("Pray", pray);
                }
            }
        }

        public void ApplyPreset(int index)
        {
            preset = index;
            for (var i = 0; i < presets.Length; i++)
            {
                presets[i].root.SetActive(i == index);
            }

            var p = presets[index];
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = p.ambientSky;
            RenderSettings.ambientEquatorColor = p.ambientEquator;
            RenderSettings.ambientGroundColor = p.ambientGround;
            if (viewCamera != null)
            {
                viewCamera.backgroundColor = p.background;
            }
        }

        private IEnumerator Start()
        {
            if (presets.Length > 0)
            {
                ApplyPreset(0);
            }

            while (true)
            {
                for (var i = 0; i < states.Length; i++)
                {
                    Current = states[i];
                    float length = 0f;
                    foreach (var animator in animators)
                    {
                        if (animator == null || !animator.isActiveAndEnabled)
                        {
                            continue;
                        }

                        HoldBools(animator, states[i]);
                        animator.CrossFadeInFixedTime(states[i], 0.15f, 0);
                    }

                    yield return null;
                    foreach (var animator in animators)
                    {
                        if (animator != null && animator.isActiveAndEnabled)
                        {
                            var info = animator.GetNextAnimatorStateInfo(0);
                            var clip = info.length > 0f ? info : animator.GetCurrentAnimatorStateInfo(0);
                            length = Mathf.Max(length, clip.length * (clip.loop ? 2f : 1f));
                        }
                    }

                    var hold = i < holds.Length && holds[i] > 0f ? holds[i] : length + 0.8f;
                    for (var t = 0f; t < hold && !skip; t += Time.deltaTime)
                    {
                        yield return null;
                    }

                    skip = false;
                }

                if (presets.Length > 1)
                {
                    ApplyPreset((preset + 1) % presets.Length);
                }
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame && presets.Length > 0)
            {
                ApplyPreset(0);
            }

            if (keyboard.digit2Key.wasPressedThisFrame && presets.Length > 1)
            {
                ApplyPreset(1);
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                skip = true;
            }
        }

        private void OnGUI()
        {
            if (Current != null)
            {
                GUI.Label(new Rect(12, 12, 600, 24), $"{Current}   ({(presets.Length > 0 ? presets[preset].name : string.Empty)}; 1/2 = lighting, Space = next)");
            }
        }
    }
}
