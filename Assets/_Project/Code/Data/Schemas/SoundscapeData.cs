using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// FF-9: how the sound changes with the hour and the company: when night falls for the ambience and music, how much
    /// quieter night music is, the crowd murmur that swells with the people near, and how far music and ambience sit
    /// under a conversation.
    /// </summary>
    public sealed class SoundscapeSettingsData
    {
        /// <summary>Night runs from this hour to <see cref="NightEndsHour"/> (night ambience and music).</summary>
        public int NightStartsHour { get; set; } = 21;

        public int NightEndsHour { get; set; } = 5;

        /// <summary>Music at night plays at this share of its volume.</summary>
        public double NightMusicVolume { get; set; } = 0.6;

        /// <summary>The crowd murmur's cue (audio.place.*).</summary>
        public string CrowdCue { get; set; }

        /// <summary>People within this many meters of the party count toward the crowd.</summary>
        public double CrowdRange { get; set; } = 14;

        /// <summary>Fewer people than this make no murmur; this many and more make it full.</summary>
        public int CrowdFrom { get; set; } = 3;

        public int CrowdFull { get; set; } = 10;

        /// <summary>The murmur's volume when full (before the cue's own volume).</summary>
        public double CrowdVolume { get; set; } = 1;

        /// <summary>The murmur is quieter at night (fewer out, voices lower).</summary>
        public double CrowdNightVolume { get; set; } = 0.5;

        /// <summary>While someone is speaking in a conversation, music, ambience and the crowd play at this share.</summary>
        public double DialogueDuck { get; set; } = 0.5;

        /// <summary>QB-9: effects (footsteps, doors, the world) play at this share while someone speaks in a conversation.</summary>
        public double EffectsDuck { get; set; } = 0.8;

        /// <summary>QB-9: while a voiced line is playing, music, ambience and place sounds go down to this share (talk on top).</summary>
        public double VoiceDuck { get; set; } = 0.35;

        /// <summary>QB-9: seconds the tension music holds after the last foe stops looking for the party.</summary>
        public double TensionHoldSeconds { get; set; } = 10;

        /// <summary>QB-9: the same stinger never plays again within this many seconds (a fight that ends and restarts).</summary>
        public double StingGapSeconds { get; set; } = 30;

        /// <summary>QB-9: what the ground sounds like underfoot and how each walker steps (see FootstepSettingsData).</summary>
        public FootstepSettingsData Footsteps { get; set; } = new FootstepSettingsData();

        public IEnumerable<string> Check()
        {
            if (NightStartsHour < 0 || NightStartsHour > 23 || NightEndsHour < 0 || NightEndsHour > 23)
            {
                yield return "soundscape: night hours must be 0 to 23";
            }

            if (CrowdFull <= CrowdFrom)
            {
                yield return "soundscape: crowdFull must be more than crowdFrom";
            }

            foreach (var (name, value) in new[] { ("nightMusicVolume", NightMusicVolume), ("crowdVolume", CrowdVolume), ("crowdNightVolume", CrowdNightVolume), ("dialogueDuck", DialogueDuck), ("effectsDuck", EffectsDuck), ("voiceDuck", VoiceDuck) })
            {
                if (value < 0 || value > 1)
                {
                    yield return $"soundscape: {name} must be 0 to 1";
                }
            }

            if (TensionHoldSeconds < 0 || StingGapSeconds < 0)
            {
                yield return "soundscape: tensionHoldSeconds and stingGapSeconds can't be negative";
            }

            foreach (var problem in Footsteps?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }
        }

        /// <summary>Is this hour night (the range may wrap past midnight)?</summary>
        public bool IsNight(int hour) =>
            NightStartsHour <= NightEndsHour ? hour >= NightStartsHour && hour < NightEndsHour : hour >= NightStartsHour || hour < NightEndsHour;

        /// <summary>The crowd murmur's share (0 to 1) for this many people near.</summary>
        public double CrowdShare(int people) =>
            people < CrowdFrom ? 0 : people >= CrowdFull ? 1 : (double)(people - CrowdFrom + 1) / (CrowdFull - CrowdFrom + 1);
    }
    /// <summary>
    /// QB-9: how the ground under a foot is found and how each kind of walker steps. Ground: named pieces of the scene
    /// (a bridge deck, a cobbled street) first, then the painted ground's layers (grass, trodden earth, wet mud, gravel),
    /// then the area's own surface. Walkers: one profile per ancestry for pitch, loudness and stride, so a halfling
    /// patters and a dwarf thumps.
    /// </summary>
    public sealed class FootstepSettingsData
    {
        /// <summary>Scene pieces whose name holds <see cref="GroundObjectRule.Match"/> are walked on as that surface.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<GroundObjectRule> GroundObjects { get; set; } = new List<GroundObjectRule>();

        /// <summary>The painted ground meshes' names start with this (the scene builders' "Ground-Silverdell").</summary>
        public string PaintedGround { get; set; } = "Ground-";

        /// <summary>
        /// A painted ground whose material is named this carries its layer mix in its vertex colours (red packed earth,
        /// green wet mud, blue gravel, the rest grass); any other painted ground carries the painted colour itself.
        /// </summary>
        public string PaintedMixMaterial { get; set; } = "Town Ground";

        /// <summary>The surface each painted layer sounds like: grass, mud (trodden earth), wetMud and gravel.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public Dictionary<string, string> PaintedLayers { get; set; } = new Dictionary<string, string>();

        /// <summary>Areas where the painted grass is something else underfoot (the Dellwood's leaf litter): area ID to surface.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public Dictionary<string, string> AreaGrass { get; set; } = new Dictionary<string, string>();

        /// <summary>A foot within this many metres above a river's surface (or below it) is wading.</summary>
        public double WaterDepth { get; set; } = 0.35;

        /// <summary>Walker profiles by ancestry. A walker whose ancestry isn't known takes the profile nearest its figure's size.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<WalkerSizeData> Sizes { get; set; } = new List<WalkerSizeData>();

        /// <summary>The step layer of what the walker wears (cloth, leather, armour, boots), against the surface step.</summary>
        public double WearVolume { get; set; } = 0.5;

        /// <summary>A rustle, creak or jingle of the walker's gear every this many steps.</summary>
        public int FoleyEvery { get; set; } = 3;

        /// <summary>The gear sound's volume against the surface step.</summary>
        public double FoleyVolume { get; set; } = 0.45;

        public IEnumerable<string> Check()
        {
            foreach (var rule in GroundObjects)
            {
                if (string.IsNullOrWhiteSpace(rule.Match) || !AreaData.Surfaces.Contains(rule.Surface))
                {
                    yield return $"footsteps.groundObjects: \"{rule.Match}\" needs a match and a known surface, not \"{rule.Surface}\"";
                }
            }

            foreach (var pair in PaintedLayers.Concat(AreaGrass))
            {
                if (!AreaData.Surfaces.Contains(pair.Value))
                {
                    yield return $"footsteps: \"{pair.Key}\" names an unknown surface \"{pair.Value}\"";
                }
            }

            foreach (var size in Sizes)
            {
                if (size.Pitch < 0.5 || size.Pitch > 2 || size.Volume < 0 || size.Volume > 2 || size.Stride <= 0 || size.Scale <= 0)
                {
                    yield return $"footsteps.sizes: {size.Ancestry} needs pitch 0.5 to 2, volume 0 to 2, and a stride and scale above 0";
                }
            }

            if (WearVolume < 0 || WearVolume > 1 || FoleyVolume < 0 || FoleyVolume > 1)
            {
                yield return "footsteps: wearVolume and foleyVolume must be 0 to 1";
            }

            if (FoleyEvery < 1 || WaterDepth <= 0)
            {
                yield return "footsteps: foleyEvery must be at least 1 and waterDepth above 0";
            }
        }
    }

    /// <summary>QB-9: a scene piece walked on as a surface, found by a part of its name ("bridge Deck" is wood).</summary>
    public sealed class GroundObjectRule
    {
        public string Match { get; set; }

        public string Surface { get; set; }
    }

    /// <summary>QB-9: how one kind of walker steps: its pitch, loudness and stride against a human's, and whether it is always booted.</summary>
    public sealed class WalkerSizeData
    {
        /// <summary>The ancestry ID ("ancestry.halfling").</summary>
        public string Ancestry { get; set; }

        /// <summary>The figure's usual size against a human's (a halfling is about 0.6), for walkers with no known ancestry.</summary>
        public double Scale { get; set; } = 1;

        public double Pitch { get; set; } = 1;

        public double Volume { get; set; } = 1;

        /// <summary>On top of the figure's size: below 1 a quicker, shorter step for its height (a dwarf's stumping gait).</summary>
        public double Stride { get; set; } = 1;

        /// <summary>Heavy boots under every step, whatever the walker wears (dwarves).</summary>
        public bool Boots { get; set; }
    }
}
