using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using Crpg.Game.Audio;
using Crpg.Unity.Audio;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// BB-3: the sounds that belong to places. Every scene gets them as it is finished (<see cref="FinishScene"/>), in
    /// two ways. Things the builders already make are found by what they are: each lamp's flickering light hisses like
    /// a torch (a campfire's crackles like a fire), and each ward stone hums. The rest are listed here by scene: the
    /// forge, the market, the Lucky Strike's door, running water, and the fires that are particles rather than lamps.
    /// QB-9: the soundscape in layers. Each zone of the slice has its own (birdsong on the green and the strips by day,
    /// crickets and frogs by night, wind and gusts on the mine hill, creaking trees in the Dellwood, crows over the
    /// fields, the miners' picks before the blast), fading in and out by the hour and by how near the camera is. Water
    /// is found by what it is: every river ribbon the valley builder marks (WaterSurface) gets a sound that follows it,
    /// river or quick stream by its name; still water (the tailings ponds) gets none. Positions come from the builders'
    /// own layout (the bridges, the strips, the spoil heaps), never from copies of their numbers.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        private const string PlaceSoundsRoot = "Place Sounds";

        /// <summary>A sound at a fixed spot: the cue, where, how near it is at full volume and how far it carries, and its hours.</summary>
        private readonly struct FixedSound
        {
            public FixedSound(string name, string cue, Vector3 at, float full, float gone, int fromHour = -1, int toHour = -1, int fade = 0, int clip = 0, float everyMin = 0f, float everyMax = 0f)
            {
                Name = name;
                Cue = cue;
                At = at;
                Full = full;
                Gone = gone;
                FromHour = fromHour;
                ToHour = toHour;
                Fade = fade;
                Clip = clip;
                EveryMin = everyMin;
                EveryMax = everyMax;
            }

            public readonly string Name;
            public readonly string Cue;
            public readonly Vector3 At;
            public readonly float Full;
            public readonly float Gone;
            public readonly int FromHour;
            public readonly int ToHour;

            /// <summary>QB-9: minutes to fade in and out at its hours (0: on the hour).</summary>
            public readonly int Fade;

            /// <summary>QB-9: which of the cue's clips it plays.</summary>
            public readonly int Clip;

            /// <summary>QB-9: seconds between one-shots (0: a loop).</summary>
            public readonly float EveryMin;

            public readonly float EveryMax;
        }

        /// <summary>QB-9: one sound of a scene's fixed layout, for the tests (name, cue, where, full and gone radii, hours).</summary>
        public readonly struct SoundSpot
        {
            public SoundSpot(string name, string cue, Vector3 at, float full, float gone, int fromHour, int toHour)
            {
                Name = name;
                Cue = cue;
                At = at;
                Full = full;
                Gone = gone;
                FromHour = fromHour;
                ToHour = toHour;
            }

            public readonly string Name;
            public readonly string Cue;
            public readonly Vector3 At;
            public readonly float Full;
            public readonly float Gone;
            public readonly int FromHour;
            public readonly int ToHour;
        }

        /// <summary>QB-9: a scene's fixed sounds and layers, as the builder places them (tests read it; water lines are found in the scene).</summary>
        public static IReadOnlyList<SoundSpot> SoundLayout(string scene) =>
            FixedSoundsFor(scene).Select(f => new SoundSpot(f.Name, f.Cue, f.At, f.Full, f.Gone, f.FromHour, f.ToHour)).ToList();

        /// <summary>QB-9: the tailings ponds (x, z), for the test that keeps them silent.</summary>
        public static IReadOnlyList<Rect> TailingsPondAreas => TailingsPonds;

        /// <summary>QB-9: the graveyard's walls (x, z), for the test that keeps it silent.</summary>
        public static Rect GraveyardArea => GraveyardWalls;

        /// <summary>QB-9: dawn chorus to dusk, and the night's crickets and frogs, each fading over this many minutes.</summary>
        private const int DayLayerFrom = 5;

        private const int DayLayerTo = 20;

        private const int NightLayerFrom = 21;

        private const int NightLayerTo = 5;

        private const int LayerFade = 90;

        /// <summary>The working day: the smith's hammer and the market are heard from six in the morning to seven at night.</summary>
        private const int WorkFrom = 6;

        private const int WorkTo = 19;

        private static IEnumerable<FixedSound> FixedSoundsFor(string scene)
        {
            if (scene == SceneNames.Silverdell)
            {
                // The smithy's hearth and anvil (TownForge), the market lane, the Lucky Strike's open front, the
                // Grey Company's campfire, and the mill race at the wheel (PT-3 #4: the mill moved to its own race).
                yield return new FixedSound("Forge", AudioIds.PlaceForge, new Vector3(39.4f, 1f, -5.4f), 4f, 22f, WorkFrom, WorkTo);
                yield return new FixedSound("Market", AudioIds.PlaceMarket, MarketLane + new Vector3(0f, 1f, 0f), 6f, 22f, WorkFrom, WorkTo);
                yield return new FixedSound("Lucky Strike Door", AudioIds.PlaceTavernDoor, new Vector3(17f, 1.5f, 5.5f), 2.5f, 13f);
                yield return new FixedSound("Campfire", AudioIds.PlaceFire, new Vector3(28f, 0.4f, -30f), 3f, 16f);
                yield return new FixedSound("Mill Race", AudioIds.PlaceRiver, new Vector3(MillWheelAt.x, MillRaceSurface + 0.3f, MillWheelAt.y), 5f, 20f);
                // DD-11: dogs about the Diggings and Old Dell, the mill oven (the baker), wind from the fells at the edges.
                yield return new FixedSound("Dogs Diggings", AudioIds.PlaceDogs, new Vector3(24f, 1f, -20f), 6f, 26f);
                yield return new FixedSound("Dogs Old Dell", AudioIds.PlaceDogs, new Vector3(-26f, 1f, -2f), 5f, 22f, WorkFrom, 22);
                yield return new FixedSound("Chickens", AudioIds.PlaceChickens, new Vector3(-20f, 0.5f, -9f), 4f, 15f, 5, 20);
                yield return new FixedSound("Bakery Oven", AudioIds.PlaceBakery, MillOvenSound, 3f, 14f, 4, 15);
                yield return new FixedSound("Wind North", AudioIds.PlaceWind, new Vector3(0f, 2f, 36f), 10f, 34f);
                yield return new FixedSound("Wind West", AudioIds.PlaceWind, new Vector3(-58f, 2f, 0f), 10f, 34f, clip: 2);

                // QB-9, the zones. The strips of Old Dell: larks by day, crickets by night, crows now and then.
                var strips = new Vector3(FieldStrips.center.x, 1f, FieldStrips.center.y);
                yield return new FixedSound("Fields Birds (day)", AudioIds.PlaceBirds, strips, 22f, 46f, DayLayerFrom, DayLayerTo, LayerFade);
                yield return new FixedSound("Fields Insects (night)", AudioIds.PlaceNightInsects, strips, 22f, 46f, NightLayerFrom, NightLayerTo, LayerFade);
                yield return new FixedSound("Fields Crows", AudioIds.PlaceCrows, strips + new Vector3(10f, 0f, -4f), 14f, 40f, 6, 19, LayerFade, everyMin: 25f, everyMax: 70f);

                // Wind on the mine hill: the long recorded wind over the spoil heaps, and gusts now and then. Neither
                // carries down to the tailings ponds, which the Dell Valley doc keeps utterly still.
                var hill = SpoilHeaps[1][1];
                yield return new FixedSound("Wind on the Hill", AudioIds.PlaceWind, new Vector3(hill.x, 3f, hill.y), 12f, StillAt(hill, 30f), clip: 1);
                yield return new FixedSound("Hill Gusts", AudioIds.PlaceWindGust, new Vector3(hill.x, 3f, hill.y), 12f, StillAt(hill, 30f), everyMin: 14f, everyMax: 40f);

                // The Dellwood: trees creaking in the wind about the Hoar Stone and the charcoal hearth.
                yield return new FixedSound("Dellwood Creak (Hoar Stone)", AudioIds.PlaceTreeCreak, new Vector3(HoarStone.x, 3f, HoarStone.y), 6f, 24f, everyMin: 12f, everyMax: 35f);
                yield return new FixedSound("Dellwood Creak (hearth)", AudioIds.PlaceTreeCreak, new Vector3(CharcoalHearth.x, 3f, CharcoalHearth.y), 6f, 24f, everyMin: 12f, everyMax: 35f);

                // The Silverrun runs quick and light over the shallows at each crossing; frogs there at night.
                foreach (var (at, _, name) in Bridges)
                {
                    yield return new FixedSound("Riffles at " + name, AudioIds.PlaceStream, new Vector3(at.x, 0.5f, at.y), 4f, 18f);
                    // No frogs at the crossing below the graveyard: it keeps its silence.
                    if (Outside(GraveyardWalls, at.x, at.y) > 24f)
                    {
                        yield return new FixedSound("Frogs at " + name, AudioIds.PlaceNightInsects, new Vector3(at.x, 0.5f, at.y), 6f, 22f, NightLayerFrom, NightLayerTo, LayerFade);
                    }
                }
            }
            else if (scene == SceneNames.Opening)
            {
                yield return new FixedSound("Camp Fire", AudioIds.PlaceFire, new Vector3(-22f, 0.4f, 2f), 3f, 16f);
            }
            else if (scene == SceneNames.BurntMill)
            {
                // The mill stream runs north to south along x 12 to 15: one voice at the bridge, one each way along it.
                yield return new FixedSound("Mill Stream", AudioIds.PlaceRiver, new Vector3(13.5f, 0.2f, -4.5f), 5f, 20f);
                yield return new FixedSound("Mill Stream North", AudioIds.PlaceRiver, new Vector3(13.5f, 0.2f, 10f), 5f, 18f);
                yield return new FixedSound("Mill Stream South", AudioIds.PlaceRiver, new Vector3(13.5f, 0.2f, -14f), 5f, 18f);
                yield return new FixedSound("Wind on the Road", AudioIds.PlaceWind, new Vector3(-6f, 2f, 0f), 14f, 40f);
            }
            else if (scene == SceneNames.MineUpperWorkings || scene == SceneNames.MineDeepWorks || scene == SceneNames.MineBreach)
            {
                // DD-11: water dripping somewhere in the dark, two places in each level of the mine.
                yield return new FixedSound("Drip A", AudioIds.PlaceMineDrip, new Vector3(8f, 1f, 2f), 6f, 22f);
                yield return new FixedSound("Drip B", AudioIds.PlaceMineDrip, new Vector3(36f, 1f, -6f), 6f, 22f);
            }
        }

        /// <summary>QB-9: how far a sound at this spot may carry without reaching the still tailings ponds (at most <paramref name="most"/>).</summary>
        private static float StillAt(Vector2 at, float most)
        {
            var reach = most;
            foreach (var pond in TailingsPonds)
            {
                reach = Mathf.Min(reach, Outside(pond, at.x, at.y) - 1f);
            }

            return Mathf.Max(4f, reach);
        }

        /// <summary>
        /// QB-9: puts the place sounds back in the outdoor scenes that have them (Silverdell and the Opening) without
        /// rebuilding the scenes, so a sound change doesn't redo the ground, the dressing or anything else. Runs after
        /// the scene is built, so it finds the water ribbons and markers the builders made.
        /// </summary>
        public static void PlaceSoundsOnly()
        {
            foreach (var name in new[] { SceneNames.Silverdell, SceneNames.Opening })
            {
                var scene = EditorSceneManager.OpenScene(ScenePath(name), OpenSceneMode.Single);
                PlaceSounds(name);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        public static void PlaceSoundsFromCommandLine()
        {
            try
            {
                PlaceSoundsOnly();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Adds the scene's place sounds under one root (and clears any from a build before).</summary>
        private static void PlaceSounds(string scene)
        {
            var old = GameObject.Find(PlaceSoundsRoot);
            if (old != null)
            {
                UnityEngine.Object.DestroyImmediate(old);
            }

            var root = new GameObject(PlaceSoundsRoot);
            var placed = new List<(string cue, Vector3 at)>();

            foreach (var sound in FixedSoundsFor(scene))
            {
                AddPlaceSound(root.transform, sound.Name, sound.Cue, sound.At, sound.Full, sound.Gone, sound.FromHour, sound.ToHour)
                    .SetLayer(sound.Fade, null, sound.Clip, sound.EveryMin, sound.EveryMax);
                placed.Add((sound.Cue, sound.At));
            }

            // QB-9: the layers found by what they are (the green, the water, the working face before the blast).
            foreach (var (cue, at) in Layers(scene, root.transform))
            {
                placed.Add((cue, at));
            }

            // Ward stones hum (the Breach): the kit pieces named "... Ward Stone". Each carries its own sound, so the
            // broken stone's goes with it when the flag gate swaps it for the mended one.
            foreach (var stone in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                         .Where(t => t.name.EndsWith("Ward Stone", StringComparison.OrdinalIgnoreCase) && t.GetComponentInChildren<Renderer>(true) != null)
                         .OrderBy(t => t.position.x).ThenBy(t => t.position.z))
            {
                var at = stone.position + new Vector3(0f, 1f, 0f);
                AddPlaceSound(stone, "Ward Stone Hum", AudioIds.PlaceWardStone, at, 2.5f, 14f);
                placed.Add((AudioIds.PlaceWardStone, at));
            }

            // Every lamp, torch and campfire the builders lit (Lamp gives each a flickering light).
            foreach (var flicker in UnityEngine.Object.FindObjectsByType<LightFlicker>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                         .OrderBy(f => f.transform.position.x).ThenBy(f => f.transform.position.z))
            {
                var name = flicker.name;
                var fire = new[] { "fire", "hearth", "forge", "brazier" }.Any(word => name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
                var cue = fire ? AudioIds.PlaceFire : AudioIds.PlaceTorch;
                var at = flicker.transform.position;
                // One fire, one sound: a campfire listed above already has its own.
                if (placed.Any(p => (p.cue == AudioIds.PlaceFire || p.cue == cue) && (p.at - at).sqrMagnitude < 9f))
                {
                    continue;
                }

                AddPlaceSound(flicker.transform, fire ? "Fire Sound" : "Torch Sound", cue, at, fire ? 3f : 1.5f, fire ? 16f : 8f);
                placed.Add((cue, at));
            }

            Debug.Log($"Place sounds in {scene}: {placed.Count} ({string.Join(", ", placed.GroupBy(p => p.cue).Select(g => $"{g.Count()} {g.Key}"))}).");
        }

        /// <summary>
        /// QB-9: the layers placed from what the builders made: birdsong and crickets on the village green (its own
        /// strip's bounds), a sound along every river ribbon by its kind, and the picks at the working face until the
        /// blast (a flag gate shows it only while flag.m1-blast is unset).
        /// </summary>
        private static IEnumerable<(string cue, Vector3 at)> Layers(string scene, Transform root)
        {
            var placed = new List<(string, Vector3)>();
            var green = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(t => t.name == "Village Green");
            if (green != null)
            {
                var at = green.position + new Vector3(0f, 1f, 0f);
                AddPlaceSound(root, "Green Birds (day)", AudioIds.PlaceBirds, at, 12f, 30f, DayLayerFrom, DayLayerTo).SetLayer(LayerFade);
                AddPlaceSound(root, "Green Insects (night)", AudioIds.PlaceNightInsects, at, 12f, 30f, NightLayerFrom, NightLayerTo).SetLayer(LayerFade);
                placed.Add((AudioIds.PlaceBirds, at));
                placed.Add((AudioIds.PlaceNightInsects, at));
            }

            var index = 0;
            foreach (var water in UnityEngine.Object.FindObjectsByType<WaterSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(w => w.name))
            {
                var cue = WaterSounds.CueFor(water.name);
                var mesh = water.GetComponent<MeshFilter>()?.sharedMesh;
                if (cue == null || mesh == null || mesh.vertexCount == 0)
                {
                    continue; // still water is silent
                }

                var local = mesh.vertices;
                var stride = Mathf.Max(1, local.Length / 600);
                var line = new List<Vector3>();
                for (var i = 0; i < local.Length; i += stride)
                {
                    line.Add(water.transform.TransformPoint(local[i]));
                }

                var quick = cue == AudioIds.PlaceStream;
                var sound = AddPlaceSound(root, water.name + " Sound", cue, line[0], quick ? 3f : 4f, quick ? 16f : 24f);
                sound.SetLayer(along: line.ToArray(), clip: index++);
                placed.Add((cue, line[0]));
            }

            var blast = UnityEngine.Object.FindObjectsByType<Crpg.Unity.Story.StageMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(m => m.Id == "blast");
            if (scene == SceneNames.Opening && blast != null)
            {
                var gate = new GameObject("Before the Blast").AddComponent<FlagGate>();
                gate.transform.SetParent(root, false);
                gate.FlagId = "flag.m1-blast";
                gate.ShowWhen = false;
                var at = blast.transform.position + new Vector3(-6f, 0f, 0f);
                AddPlaceSound(gate.transform, "Picks at the Face", AudioIds.PlaceMineWork, at, 6f, 30f);
                placed.Add((AudioIds.PlaceMineWork, at));
            }

            return placed;
        }

        private static PlaceSound AddPlaceSound(Transform parent, string name, string cue, Vector3 at, float full, float gone, int fromHour = -1, int toHour = -1)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.position = at;
            var sound = go.AddComponent<PlaceSound>();
            sound.Set(cue, full, gone, fromHour, toHour);
            return sound;
        }
    }
}
