using Crpg.Unity.World;
using UMA.CharacterSystem;
using UMA.PoseTools;
using UnityEngine;

namespace Crpg.Uma
{
    /// <summary>
    /// QB-7: the generated (UMA) bodies blink, and their eyes move in small flicks as eyes do. The character meshes have no
    /// blend shapes; UMA's own expression player poses the eyelids and eyes with bones from the race's expression set, so
    /// that is used, with the head and neck left to the clip and the idle life (which turn them to look at people). In a
    /// conversation the face listens: UMA blinks and moves the eyes as a listener does. Bodies a race has no expression
    /// set for are left as they are (<see cref="Missing"/> counts them for the owner's checks).
    /// </summary>
    public sealed class UmaFaceLife : MonoBehaviour
    {
        private DynamicCharacterAvatar _avatar;
        private UMAExpressionPlayer _player;
        private float _nextTry;
        private bool _counted;
        private Crpg.Unity.Art.FigureAnimator _figure;
        private bool _figureLooked;

        /// <summary>Bodies whose race had no expression set (so no blinks): for the owner's checks.</summary>
        public static int Missing { get; private set; }

        /// <summary>True once this body's face is alive (for tests).</summary>
        public bool Blinks => _player != null && _player.enableBlinking;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Missing = 0;

        private void Update()
        {
            if (_player == null)
            {
                if (Time.time >= _nextTry)
                {
                    _nextTry = Time.time + 1f;
                    SetUp();
                }

                return;
            }

            // QB-10: a body that's down lies still: no blinks, no flicking eyes.
            if (!_figureLooked)
            {
                _figureLooked = true;
                _figure = GetComponentInParent<Crpg.Unity.Art.FigureAnimator>();
            }

            var still = _figure != null && _figure.ShowsDown;
            _player.enableBlinking = !still;
            _player.enableSaccades = !still;

            var life = IdleLifeDirector.Instance;
            var animator = _avatar != null && _avatar.umaData != null ? _avatar.umaData.animator : null;
            _player.gazeMode = life != null && life.InConversation(animator) ? ExpressionPlayer.GazeMode.Listening : ExpressionPlayer.GazeMode.None;
        }

        private void SetUp()
        {
            _avatar ??= GetComponent<DynamicCharacterAvatar>();
            if (_avatar == null || _avatar.umaData == null || _avatar.umaData.skeleton == null)
            {
                return; // not built yet
            }

            var set = _avatar.activeRace?.racedata != null ? _avatar.activeRace.racedata.expressionSet : null;
            if (set == null)
            {
                if (!_counted)
                {
                    _counted = true;
                    Missing++;
                }

                enabled = false;
                return;
            }

            _player = gameObject.AddComponent<UMAExpressionPlayer>();
            _player.expressionSet = set;
            _player.umaData = _avatar.umaData;
            _player.enableBlinking = true;
            _player.enableSaccades = true;
            _player.minBlinkDelay = 2.5f;
            _player.maxBlinkDelay = 7f;
            // The head and neck belong to the clip and the idle life's looks; the jaw to the clip.
            _player.overrideMecanimHead = false;
            _player.overrideMecanimNeck = false;
            _player.overrideMecanimJaw = false;
            _player.overrideMecanimHands = false;
            _player.overrideMecanimEyes = true;
            // Faces too far off to see blink cost nothing.
            _player.useDisableDistance = true;
            _player.disableDistance = 30f;
            _player.Initialize();
        }
    }
}
