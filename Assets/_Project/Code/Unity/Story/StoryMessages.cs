using System;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// Lines from story systems (quest rewards, companions joining) for the UI to show as toasts. A static bus so the
    /// plain C# side and Unity scripts can post without knowing who listens.
    /// </summary>
    public static class StoryMessages
    {
        public static event Action<string> Posted;

        public static void Post(string line)
        {
            if (!string.IsNullOrEmpty(line))
            {
                Posted?.Invoke(line);
            }
        }
    }
}
