using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Story;

namespace Crpg.Game.Maps
{
    /// <summary>An objective's spot on one map.</summary>
    public sealed class MapPin
    {
        public MapData Map { get; set; }

        public MapSpotData Spot { get; set; }

        public QuestData Quest { get; set; }

        public string StageId { get; set; }

        public QuestObjectiveData Objective { get; set; }

        public float X => Spot.X;

        public float Z => Spot.Z;
    }

    /// <summary>Where to head for the followed objective from where the party stands.</summary>
    public sealed class GuideSpot
    {
        public float X { get; set; }

        public float Z { get; set; }

        /// <summary>What it is, for the marker's tooltip ("Thorne Manor", or the way out's name).</summary>
        public string Name { get; set; }

        /// <summary>True when the objective is in another scene and this is the way out that leads towards it.</summary>
        public bool IsExit { get; set; }
    }

    /// <summary>
    /// BB-6: every map in the loaded content, and the lookups the map screen and the objective marker share: a scene's
    /// map, an objective's spots, and the way out to take when the objective is somewhere else. Which objective is
    /// where comes only from the maps' data; nothing here knows a quest by name.
    /// </summary>
    public sealed class MapAtlas
    {
        private readonly List<MapData> _maps;

        public MapAtlas(ContentRegistry registry)
            : this(registry.OfType<MapData>())
        {
        }

        public MapAtlas(IEnumerable<MapData> maps)
        {
            _maps = maps.OrderBy(m => m.Id, StringComparer.Ordinal).ToList();
        }

        public IReadOnlyList<MapData> Maps => _maps;

        /// <summary>The scene's map, or null if nothing describes that scene.</summary>
        public MapData ForScene(string scene) => _maps.FirstOrDefault(m => m.Scene == scene);

        /// <summary>
        /// Every spot linked to this objective, on any map. A link whose target the bake didn't find is left out.
        /// </summary>
        public IReadOnlyList<MapPin> Pins(QuestData quest, string stageId, QuestObjectiveData objective)
        {
            var pins = new List<MapPin>();
            if (quest == null || objective == null)
            {
                return pins;
            }

            foreach (var map in _maps)
            {
                foreach (var link in map.Objectives)
                {
                    if (link.Quest != quest.Id || link.Objective != objective.Id || (!string.IsNullOrEmpty(link.Stage) && link.Stage != stageId))
                    {
                        continue;
                    }

                    var spot = map.Spot(link.Target);
                    if (spot != null)
                    {
                        pins.Add(new MapPin { Map = map, Spot = spot, Quest = quest, StageId = stageId, Objective = objective });
                    }
                }
            }

            return pins;
        }

        /// <summary>The spots of every open objective of every active quest (the map's pins).</summary>
        public IReadOnlyList<MapPin> OpenPins(QuestLog log, ContentRegistry registry)
        {
            var pins = new List<MapPin>();
            foreach (var progress in log.WithStatus(QuestStatus.Active).OrderBy(q => q.QuestId, StringComparer.Ordinal))
            {
                if (!registry.TryGet<QuestData>(progress.QuestId, out var quest))
                {
                    continue;
                }

                foreach (var (objective, done) in log.Objectives(progress.QuestId))
                {
                    if (!done)
                    {
                        pins.AddRange(Pins(quest, progress.Stage, objective));
                    }
                }
            }

            return pins;
        }

        /// <summary>
        /// Where to head for the followed objective, standing at (<paramref name="fromX"/>, <paramref name="fromZ"/>)
        /// in <paramref name="scene"/>: its nearest spot in this scene; otherwise the way out that starts the shortest
        /// trip to a scene that has one. Null when the data can't say (no link, or no way there).
        /// </summary>
        public GuideSpot Guide(string scene, TrackedGoal goal, float fromX, float fromZ)
        {
            if (goal == null || goal.Objective == null)
            {
                return null;
            }

            var pins = Pins(goal.Quest, goal.StageId, goal.Objective);
            var here = pins.Where(p => p.Map.Scene == scene)
                .OrderBy(p => ((p.X - fromX) * (p.X - fromX)) + ((p.Z - fromZ) * (p.Z - fromZ)))
                .FirstOrDefault();
            if (here != null)
            {
                return new GuideSpot { X = here.X, Z = here.Z, Name = here.Spot.Name };
            }

            var exit = ExitToward(scene, new HashSet<string>(pins.Select(p => p.Map.Scene)));
            return exit == null ? null : new GuideSpot { X = exit.X, Z = exit.Z, Name = exit.Name, IsExit = true };
        }

        /// <summary>
        /// The way out of <paramref name="fromScene"/> that begins the shortest chain of exits to any of
        /// <paramref name="toScenes"/> (fewest scene changes), or null if no chain of baked exits gets there.
        /// </summary>
        public MapExitData ExitToward(string fromScene, ICollection<string> toScenes)
        {
            if (toScenes == null || toScenes.Count == 0 || toScenes.Contains(fromScene))
            {
                return null;
            }

            // Breadth first over scenes; each scene reached remembers the first exit taken out of the start scene.
            var firstExit = new Dictionary<string, MapExitData>();
            var queue = new Queue<string>();
            var seen = new HashSet<string> { fromScene };
            queue.Enqueue(fromScene);
            while (queue.Count > 0)
            {
                var scene = queue.Dequeue();
                var map = ForScene(scene);
                if (map == null)
                {
                    continue;
                }

                foreach (var exit in map.Exits.Where(e => !string.IsNullOrEmpty(e.ToScene)))
                {
                    if (!seen.Add(exit.ToScene))
                    {
                        continue;
                    }

                    var start = scene == fromScene ? exit : firstExit[scene];
                    if (toScenes.Contains(exit.ToScene))
                    {
                        return start;
                    }

                    firstExit[exit.ToScene] = start;
                    queue.Enqueue(exit.ToScene);
                }
            }

            return null;
        }
    }
}
