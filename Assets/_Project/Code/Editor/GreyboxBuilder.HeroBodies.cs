using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Art;
using Crpg.Unity.Content;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// BB-5: the bodies the player can pick for their own character (Data/Bodies, <see cref="HeroBodyData"/>), put into
    /// a scene's figure library: one ready figure per body with the animation driver, switched off, and a material per
    /// clothes tint. Every story scene gets them (the main character wears the chosen one as a companion wears
    /// theirs), and so does the creation scene (the preview and the portraits). A body whose model isn't built on this
    /// computer is left out, so creation doesn't offer it and a saved hero who has it shows the stand-in figure.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        /// <summary>Adds every hero body that can be built here to <paramref name="library"/>; returns how many.</summary>
        public static int HeroBodyLibrary(PartyFigures library)
        {
            var added = 0;
            var missing = new List<string>();
            foreach (var body in ContentSource.Registry.OfType<HeroBodyData>().OrderBy(b => b.Id, System.StringComparer.Ordinal))
            {
                var character = MeshyCast.Find(body.Model);
                if (character != null && IsStoryCharacter(character))
                {
                    Debug.LogWarning($"MESHY {body.Id}: \"{body.Model}\" is a story character's model and isn't offered as a hero body.");
                    continue;
                }

                var figure = character != null ? MeshyCast.Spawn(character.slug) : null;
                if (figure == null)
                {
                    missing.Add(body.Id);
                    continue;
                }

                figure.name = "Body " + character.slug;
                figure.transform.SetParent(library.transform, false);
                Drive(figure, character);
                var tints = new List<PartyFigures.TintEntry>();
                foreach (var tint in body.Tints)
                {
                    var material = MeshyCharacterPipeline.TintMaterial(character, tint.Id);
                    if (material != null)
                    {
                        tints.Add(new PartyFigures.TintEntry { id = tint.Id, material = material });
                    }
                }

                figure.SetActive(false);
                library.SetBody(body.Id, figure, character.height, tints);
                added++;
            }

            if (missing.Count > 0)
            {
                Debug.Log($"MESHY hero bodies: {added} built; no model here for {string.Join(", ", missing)} (they aren't offered in creation).");
            }

            UnityEditor.EditorUtility.SetDirty(library);
            return added;
        }

        /// <summary>A model that plays someone the story names (a companion, a portrait's owner, a named foe) is never a hero body.</summary>
        public static bool IsStoryCharacter(MeshyCast.Character character) =>
            !string.IsNullOrEmpty(character.companion) || !string.IsNullOrEmpty(character.portrait)
            || (character.creatures != null && character.creatures.Length > 0);
    }
}
