using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.World;
using Crpg.Unity.Content;
using Crpg.Unity.Session;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-2: finds a townsperson's <see cref="PersonData"/> from their figure (or the name a conversation shows), and
    /// notes whom the party has met. The People tab lists those.
    /// </summary>
    public static class PeopleBook
    {
        private static ContentRegistry _for;
        private static Dictionary<string, PersonData> _byName;

        public static PeopleSettingsData Settings => Week.Settings(ContentSource.Registry);

        public static PersonData Find(string figureOrName)
        {
            if (string.IsNullOrEmpty(figureOrName))
            {
                return null;
            }

            var registry = ContentSource.Registry;
            if (registry == null)
            {
                return null;
            }

            if (_for != registry || _byName == null)
            {
                _for = registry;
                _byName = new Dictionary<string, PersonData>();
                foreach (var person in registry.OfType<PersonData>())
                {
                    _byName[person.FigureName] = person;
                    _byName.TryAdd(person.Name, person);

                    // FF-3: a keeper's figure is named for their shop ("Nell Hesketh (Hesketh's Wares)").
                    var open = person.FigureName.IndexOf('(');
                    if (open > 0 && person.FigureName.EndsWith(")"))
                    {
                        _byName.TryAdd(person.FigureName.Substring(open + 1, person.FigureName.Length - open - 2), person);
                    }
                }
            }

            return _byName.TryGetValue(figureOrName, out var found) ? found : null;
        }

        /// <summary>A conversation began with this figure: the party has met them.</summary>
        public static void Meet(string figureOrName)
        {
            var person = Find(figureOrName);
            if (person != null)
            {
                GameSession.PartyForScene()?.People.Meet(person.Id);
            }
        }

        public static IEnumerable<PersonData> All() => ContentSource.Registry?.OfType<PersonData>() ?? Enumerable.Empty<PersonData>();
    }
}
