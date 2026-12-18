using Crpg.Unity.Movement;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-0: draws the parts of the Dell valley near where the camera looks and leaves the rest undrawn, so the whole
    /// valley is one walk with no loading screen and the frame only pays for what can be seen. Checked a few times a
    /// second; a little slack between showing and hiding keeps a section from flickering at its edge.
    /// </summary>
    public sealed class ValleyStreamer : MonoBehaviour
    {
        /// <summary>How far past what the camera can see a section is still drawn, in metres.</summary>
        public const float Margin = 30f;

        /// <summary>Extra distance before a shown section is hidden again.</summary>
        public const float Slack = 10f;

        private const float CheckEvery = 0.25f;

        private ValleySection[] _sections;
        private IsometricCameraRig _rig;
        private float _nextCheck;

        public static ValleyStreamer Instance { get; private set; }

        /// <summary>How many sections are drawn now (for tests and the developer readout).</summary>
        public int ShownCount { get; private set; }

        public ValleySection[] Sections => _sections ??= GetComponentsInChildren<ValleySection>(true);

        private void OnEnable() => Instance = this;

        private void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start() => Refresh();

        private void Update()
        {
            if (Time.unscaledTime >= _nextCheck)
            {
                _nextCheck = Time.unscaledTime + CheckEvery;
                Refresh();
            }
        }

        /// <summary>Shows and hides sections for where the camera looks now.</summary>
        public void Refresh()
        {
            if (_rig == null)
            {
                _rig = FindAnyObjectByType<IsometricCameraRig>();
            }

            if (_rig == null)
            {
                return;
            }

            var focus = _rig.transform.position;
            // At the widest zoom the camera sees about one and a half times its distance from the ground point.
            var reach = (_rig.Distance * 1.5f) + Margin;
            var shown = 0;
            foreach (var section in Sections)
            {
                var distance = section.DistanceTo(focus);
                var show = section.Shown ? distance < reach + Slack : distance < reach;
                section.Show(show);
                shown += show ? 1 : 0;
            }

            ShownCount = shown;
        }
    }
}
