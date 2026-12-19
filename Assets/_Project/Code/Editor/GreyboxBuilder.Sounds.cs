using System;
using System.Collections.Generic;
using System.Linq;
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
    /// </summary>
    public static partial class GreyboxBuilder
    {
        private const string PlaceSoundsRoot = "Place Sounds";

        /// <summary>A sound at a fixed spot: the cue, where, how near it is at full volume and how far it carries, and its hours.</summary>
        private readonly struct FixedSound
        {
            public FixedSound(string name, string cue, Vector3 at, float full, float gone, int fromHour = -1, int toHour = -1)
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
                yield return new FixedSound("Wind West", AudioIds.PlaceWind, new Vector3(-58f, 2f, 0f), 10f, 34f);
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
                AddPlaceSound(root.transform, sound.Name, sound.Cue, sound.At, sound.Full, sound.Gone, sound.FromHour, sound.ToHour);
                placed.Add((sound.Cue, sound.At));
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
