using Crpg.Unity.Art;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// CC-2: the one call a scene builder makes to give its scene the area looks: <c>AreaLookSetup.Attach(name)</c>,
    /// just before the scene is saved. It adds the "Area Look" object (an <see cref="AreaLookDirector"/> pointing at
    /// the scene's look set) and saves the scene in its starting look. The scene's older lights, volumes and
    /// TimeOfDayLighting are left in place: the director takes over from them while it is switched on. To go back to
    /// the old lighting, set <see cref="Enabled"/> to false and rebuild the scenes.
    /// </summary>
    public static class AreaLookSetup
    {
        public const string ObjectName = "Area Look";

        /// <summary>Set to false to build scenes with the old lighting only (rollback).</summary>
        public static bool Enabled = true;

        /// <summary>Returns the director, or null for a scene that has no looks in the table (dev and test scenes).</summary>
        public static AreaLookDirector Attach(string sceneName)
        {
            if (!Enabled)
            {
                return null;
            }

            var set = AreaLookBuilder.SetFor(sceneName);
            if (set == null)
            {
                Debug.Log($"CC-2: no area looks for the scene '{sceneName}' (AreaLookNumbers.Scenes): it keeps the lighting it was built with.");
                return null;
            }

            var existing = Object.FindAnyObjectByType<AreaLookDirector>();
            var director = existing != null ? existing : new GameObject(ObjectName).AddComponent<AreaLookDirector>();
            director.Set = set;
            EditorUtility.SetDirty(director);

            // The scene is saved lit as its first look, so it opens right in the editor and on the first frame, and
            // saved with linear fog on, so a build keeps the linear-fog shader variants (URP strips fog kinds no scene uses).
            director.ApplyNow();
            director.Stop();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            DynamicGI.UpdateEnvironment();
            return director;
        }
    }
}
