using System;
using System.Collections.Generic;
using Crpg.Data;
using UnityEngine.UIElements;

namespace Crpg.UI.Common
{
    /// <summary>
    /// The pick under a chosen feat that asks for one (Skill Training's skill, Canny Acumen's save, General Training's
    /// feat): a grid of buttons, toggled up to the number of picks needed.
    /// </summary>
    public static class FeatChoiceView
    {
        public static VisualElement Render(FeatData feat, IReadOnlyList<string> options, int required, List<string> picks, ContentRegistry registry, HoverTip tip, Action<Action> change)
        {
            var box = UiKit.Box("feat-choice");
            var noun = Crpg.Game.Characters.FeatChoiceRules.Noun(feat.Choice.Kind);
            box.Add(UiKit.Label($"{feat.Name}: choose {required} {noun}{(required > 1 ? "s" : string.Empty)} ({picks.Count}/{required})", "step-title"));
            if (options.Count == 0 && picks.Count == 0)
            {
                box.Add(UiKit.Label("Nothing to choose from right now.", "muted"));
                return box;
            }

            var grid = UiKit.Box("choice-grid");
            foreach (var option in options)
            {
                var value = option;
                var button = UiKit.Button(Names.Of(registry, value), () => change(() =>
                {
                    if (picks.Remove(value))
                    {
                        return;
                    }

                    if (required == 1)
                    {
                        picks.Clear();
                    }

                    if (picks.Count < required)
                    {
                        picks.Add(value);
                    }
                }), "choice");
                button.EnableInClassList("choice--selected", picks.Contains(value));
                if (registry.TryGet<FeatData>(value, out var offered))
                {
                    tip.Attach(button, () => $"<b>{offered.Name}</b> (level {offered.Level})\n{offered.Description}");
                }

                grid.Add(button);
            }

            box.Add(grid);
            return box;
        }
    }
}
