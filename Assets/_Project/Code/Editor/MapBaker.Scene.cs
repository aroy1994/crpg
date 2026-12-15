using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Unity.Combat;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// BB-6: reads a scene's named things into a map. IDs are made from what each thing already is in the scene (a
    /// place's hover name, a person's name, an encounter's ID, a trigger's Yarn node, a spawn point's ID), so a map
    /// file's objective links keep working across rebuilds as long as the scene's own names don't change.
    /// </summary>
    public static partial class MapBaker
    {
        private static void ScanScene(MapData map)
        {
            map.Places = Named(All<PlaceName>().Select(p => ("place", p.DisplayName, p.transform.position)));

            var points = new List<(string kind, string name, Vector3 at)>();
            foreach (var thing in All<Interactable>().Where(i => i.Kind != InteractableKind.Exit))
            {
                points.Add((KindWord(thing.Kind), thing.DisplayName, thing.transform.position));
            }

            // An encounter's content ID is already "encounter.something", unique and permanent: it is the point's ID as is.
            points.AddRange(All<EncounterMarker>().Select(e => (string.Empty, e.EncounterId, e.transform.position)));
            points.AddRange(All<StoryTrigger>().Select(t => ("trigger", t.Node, t.transform.position)));
            points.AddRange(All<SpawnPoint>().Select(s => ("spawn", s.Id, s.transform.position)));
            points.AddRange(All<StageMarker>().Select(m => ("marker", m.Id, m.transform.position)));
            map.Points = Named(points);

            var exits = All<Interactable>().Where(i => i.Kind == InteractableKind.Exit).ToList();
            var spots = Named(exits.Select(e => ("exit", e.DisplayName, e.transform.position)), out var order);
            map.Exits = spots.Select((spot, i) => new MapExitData { Id = spot.Id, Name = spot.Name, X = spot.X, Z = spot.Z, ToScene = exits[order[i]].TargetScene }).ToList();
        }

        /// <summary>Everything of a type in the open scene, switched-off objects too (people who arrive later in the story).</summary>
        private static T[] All<T>() where T : Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        private static string KindWord(InteractableKind kind)
        {
            switch (kind)
            {
                case InteractableKind.Talk: return "person";
                case InteractableKind.Merchant: return "merchant";
                case InteractableKind.Camp: return "camp";
                case InteractableKind.Stash: return "stash";
                case InteractableKind.Sign: return "sign";
                default: return "walk";
            }
        }

        private static List<MapSpotData> Named(IEnumerable<(string kind, string name, Vector3 at)> things) => Named(things, out _);

        /// <summary>
        /// Gives each thing an ID ("place.thorne-manor") and its shown name. Things are taken west to east, then south
        /// to north, so two with the same name get the same "-2", "-3" endings on every bake. <paramref name="order"/>
        /// says which input each result came from.
        /// </summary>
        private static List<MapSpotData> Named(IEnumerable<(string kind, string name, Vector3 at)> things, out List<int> order)
        {
            var sorted = things.Select((thing, index) => (thing, index))
                .Where(t => !string.IsNullOrWhiteSpace(t.thing.name))
                .OrderBy(t => Round(t.thing.at.x)).ThenBy(t => Round(t.thing.at.z)).ThenBy(t => t.thing.name, StringComparer.Ordinal)
                .ToList();
            var used = new Dictionary<string, int>();
            var spots = new List<MapSpotData>();
            order = new List<int>();
            foreach (var ((kind, name, at), index) in sorted)
            {
                var shown = ShownName(name);
                var id = kind.Length == 0 ? name : kind + "." + Slug(shown);
                used[id] = used.TryGetValue(id, out var count) ? count + 1 : 1;
                spots.Add(new MapSpotData { Id = used[id] == 1 ? id : id + "-" + used[id], Name = shown, X = Round(at.x), Z = Round(at.z) });
                order.Add(index);
            }

            return spots;
        }

        /// <summary>The name without a builder's note in brackets ("The Lucky Strike (rest here)" is "The Lucky Strike").</summary>
        private static string ShownName(string name)
        {
            var cut = name.IndexOf(" (", StringComparison.Ordinal);
            return (cut > 0 ? name.Substring(0, cut) : name).Trim();
        }

        /// <summary>"Reed's Hollow" becomes "reeds-hollow", "M3_TrappedMiners" becomes "m3-trappedminers".</summary>
        public static string Slug(string name)
        {
            var slug = new StringBuilder();
            foreach (var c in name.ToLowerInvariant())
            {
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                {
                    slug.Append(c);
                }
                else if (c != '\'' && c != '’' && slug.Length > 0 && slug[slug.Length - 1] != '-')
                {
                    slug.Append('-');
                }
            }

            return slug.ToString().Trim('-');
        }
    }
}
