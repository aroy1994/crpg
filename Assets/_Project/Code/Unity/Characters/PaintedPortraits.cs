using System.Collections.Generic;
using UnityEngine;

namespace Crpg.Unity.Characters
{
    /// <summary>
    /// X-2: the owner's painted portraits. A PNG or JPG in <c>Art/Portraits/Painted/</c> named for a portrait ID
    /// (<c>portrait.brunna-ironvein.png</c>) replaces the rendered portrait everywhere. The editor keeps this list (in
    /// Resources, so builds can find it) in step with the folder; see docs/art/portraits.md.
    /// </summary>
    public sealed class PaintedPortraits : ScriptableObject
    {
        public const string ResourcePath = "PaintedPortraits";

        [SerializeField, Tooltip("Filled by the editor from Art/Portraits/Painted; each texture is named for its portrait ID.")]
        private List<Texture2D> portraits = new List<Texture2D>();

        private static PaintedPortraits _loaded;
        private static bool _looked;

        public IReadOnlyList<Texture2D> Portraits => portraits;

        /// <summary>The painted portrait for this ID, or null if the owner hasn't added one.</summary>
        public static Texture2D For(string portraitId)
        {
            if (!_looked)
            {
                _loaded = Resources.Load<PaintedPortraits>(ResourcePath);
                _looked = true;
            }

            if (_loaded == null || string.IsNullOrEmpty(portraitId))
            {
                return null;
            }

            foreach (var texture in _loaded.portraits)
            {
                if (texture != null && texture.name == portraitId)
                {
                    return texture;
                }
            }

            return null;
        }

        /// <summary>The editor sets the list (and tests clear the cache).</summary>
        public void Set(IEnumerable<Texture2D> textures)
        {
            portraits = new List<Texture2D>(textures);
            _looked = false;
        }
    }
}
