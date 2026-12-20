using System;
using UnityEngine;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// CC-2: the looks of one scene. Most scenes have one. Silverdell has two (Old Dell and the Diggings share the
    /// scene): each lists the areas it covers, and the picture fades from one to the other as the party crosses.
    /// </summary>
    public sealed class AreaLookSet : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public AreaLook Look;

            [Tooltip("The area IDs (area.silverdell-old-dell, ...) this look covers. An area nobody lists keeps the look that shows.")]
            public string[] AreaIds = new string[0];
        }

        [SerializeField, Tooltip("The first is the look the scene starts in.")]
        private Entry[] entries = new Entry[0];

        [SerializeField, Tooltip("Seconds a change of area takes to fade.")]
        private float blendSeconds = 2.5f;

        [SerializeField, Tooltip("QB-5: the grades of the air laid over the looks, in Atmosphere.Layers order: morning mist, overcast, rain. Empty: no grade for that layer (its fog still shows).")]
        private UnityEngine.Rendering.VolumeProfile[] layerProfiles = new UnityEngine.Rendering.VolumeProfile[0];

        public UnityEngine.Rendering.VolumeProfile[] LayerProfiles
        {
            get => layerProfiles;
            set => layerProfiles = value ?? new UnityEngine.Rendering.VolumeProfile[0];
        }

        public Entry[] Entries
        {
            get => entries;
            set => entries = value ?? new Entry[0];
        }

        public float BlendSeconds
        {
            get => blendSeconds;
            set => blendSeconds = value;
        }

        /// <summary>The look that covers an area, or -1 when none lists it.</summary>
        public int IndexForArea(string areaId)
        {
            if (string.IsNullOrEmpty(areaId))
            {
                return -1;
            }

            for (var i = 0; i < entries.Length; i++)
            {
                if (entries[i] != null && Array.IndexOf(entries[i].AreaIds, areaId) >= 0)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>The look with a short name, or -1.</summary>
        public int IndexForLook(string lookId)
        {
            for (var i = 0; i < entries.Length; i++)
            {
                if (entries[i]?.Look != null && entries[i].Look.LookId == lookId)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
