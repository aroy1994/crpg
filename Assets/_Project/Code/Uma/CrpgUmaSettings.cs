using UnityEngine;

namespace Crpg.Uma
{
    /// <summary>
    /// HH-9: what the generated bodies need from the project's own assets: the shared humanoid controllers (the same
    /// ones every Meshy figure uses, so <see cref="Crpg.Unity.Art.FigureAnimator"/> drives a generated body exactly
    /// as it drives the others). Made by the UMA library builder into a Resources folder so the game finds it by name.
    /// </summary>
    [CreateAssetMenu(menuName = "CRPG/UMA Settings")]
    public sealed class CrpgUmaSettings : ScriptableObject
    {
        public const string ResourceName = "CrpgUmaSettings";

        [Tooltip("Humanoid.controller: the first body type's clips.")]
        public RuntimeAnimatorController controller;

        [Tooltip("Humanoid_Female.overrideController: the second body type's clips.")]
        public RuntimeAnimatorController femaleController;

        private static CrpgUmaSettings _loaded;

        public static CrpgUmaSettings Load()
        {
            if (_loaded == null)
            {
                _loaded = Resources.Load<CrpgUmaSettings>(ResourceName);
            }

            return _loaded;
        }

        public RuntimeAnimatorController For(bool femaleClips) => femaleClips && femaleController != null ? femaleController : controller;
    }
}
