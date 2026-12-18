using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// DD-1: what the player sees for each language. The data IDs ("common", "dwarven"...) never change; only the name
    /// shown does (W20: Westerish, Holdspeech, Elvish, Homespeech, Sanctic).
    /// </summary>
    public sealed class LanguageSettingsData
    {
        public List<LanguageNameData> Languages { get; set; } = new List<LanguageNameData>();

        public IEnumerable<string> Check()
        {
            foreach (var language in Languages)
            {
                if (language == null || string.IsNullOrWhiteSpace(language.Id) || string.IsNullOrWhiteSpace(language.Name))
                {
                    yield return "every language needs an id and a name";
                }
            }

            foreach (var twice in Languages.Where(l => l?.Id != null).GroupBy(l => l.Id).Where(g => g.Count() > 1))
            {
                yield return $"language {twice.Key} is listed twice";
            }
        }
    }

    public sealed class LanguageNameData
    {
        /// <summary>The data ID used in ancestry and creature files ("common").</summary>
        public string Id { get; set; }

        /// <summary>The in-world name the player sees ("Westerish").</summary>
        public string Name { get; set; }

        /// <summary>A short line for the tooltip ("the common tongue").</summary>
        public string Note { get; set; }
    }

    /// <summary>
    /// Batch 12 ("A lived-in world"): every number for looting bodies, pickups and containers, theft, weather and
    /// townsfolk life, in one settings file (settings.world-life) so the owner can tune them without code.
    /// </summary>
    public sealed class WorldLifeSettingsData
    {
        /// <summary>DD-8: weather and its chances.</summary>
        public WeatherSettingsData Weather { get; set; } = new WeatherSettingsData();

        /// <summary>DD-5: taking things that belong to someone.</summary>
        public TheftSettingsData Theft { get; set; } = new TheftSettingsData();

        /// <summary>FF-1: sun and moon, wind, cloud shadows, mist, frost, autumn leaves and wildlife hours.</summary>
        public NatureSettingsData Nature { get; set; } = new NatureSettingsData();

        /// <summary>FF-2: the week, the townsfolk's needs, meetings, reactions and memory.</summary>
        public PeopleSettingsData People { get; set; } = new PeopleSettingsData();

        /// <summary>FF-A: the clips at each kind of use spot, and the life clip list (stand-ins until Mixamo's arrive).</summary>
        public AnimationLifeData Animation { get; set; } = new AnimationLifeData();

        /// <summary>FF-3: what unlocks Ask-about topics, opinions, rumours and companions' asides.</summary>
        public TalkSettingsData Talk { get; set; } = new TalkSettingsData();

        public IEnumerable<string> Check()
        {
            foreach (var problem in Talk?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in Animation?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in People?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in Nature?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in Theft?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }
        }
    }

    /// <summary>DD-8: how the weather turns. Chances are weights (they needn't add to 100).</summary>
    public sealed class WeatherSettingsData
    {
        /// <summary>The weather holds this long before it may turn.</summary>
        public int ChangeEveryHours { get; set; } = 3;

        /// <summary>Scenes under open sky (rain and fog only there).</summary>
        public List<string> OutdoorScenes { get; set; } = new List<string>();

        /// <summary>Areas under a roof inside outdoor scenes (the Lucky Strike): clear while the party is in one.</summary>
        public List<string> IndoorAreas { get; set; } = new List<string>();

        public List<WeatherChancesData> Regions { get; set; } = new List<WeatherChancesData>();

        /// <summary>Seconds a change takes to blend in on screen.</summary>
        public float BlendSeconds { get; set; } = 40f;

        /// <summary>Rain drops near the camera at full quality (Low uses a third).</summary>
        public int RainDrops { get; set; } = 900;
    }

    /// <summary>DD-8: one region's weather weights.</summary>
    public sealed class WeatherChancesData
    {
        public string Id { get; set; }

        public List<string> Scenes { get; set; } = new List<string>();

        public int Clear { get; set; } = 40;

        public int Overcast { get; set; } = 30;

        public int Rain { get; set; } = 20;

        public int Fog { get; set; } = 10;

        /// <summary>Extra fog weight for weather that starts in the morning (4 to 9 o'clock).</summary>
        public int MorningFog { get; set; } = 20;
    }

    /// <summary>DD-5: the numbers for stealing. Standing is on the -100..100 scale.</summary>
    public sealed class TheftSettingsData
    {
        /// <summary>Standing lost with the owner when a theft is seen.</summary>
        public int SeenOwnerLoss { get; set; } = 5;

        /// <summary>Standing lost with the owner's faction when a theft is seen.</summary>
        public int SeenFactionLoss { get; set; } = 3;

        /// <summary>Standing lost with the owner when an unseen theft is noticed later.</summary>
        public int NoticedLaterLoss { get; set; } = 2;

        /// <summary>How far (meters) an awake person or guard can see a theft, with a clear line between.</summary>
        public float WitnessRadius { get; set; } = 12f;

        /// <summary>The scene where a second seen theft brings the watch sergeant.</summary>
        public string ConfrontScene { get; set; } = "Silverdell";

        /// <summary>Seen thefts there before the sergeant comes.</summary>
        public int ConfrontAfter { get; set; } = 2;

        /// <summary>The fine she asks, in copper.</summary>
        public int FineCopper { get; set; } = 500;

        /// <summary>Owners whose things are always missed later, seen or not (the manor, the chapel, the Grey Company camp).</summary>
        public List<string> AlwaysNoticed { get; set; } = new List<string>();

        /// <summary>What a witness calls out (draft text: bark.theft-seen).</summary>
        public List<string> SeenLines { get; set; } = new List<string>();

        /// <summary>How companions in the party feel about a theft (approval change each time).</summary>
        public List<TheftReactionData> Reactions { get; set; } = new List<TheftReactionData>();

        public IEnumerable<string> Check()
        {
            if (SeenOwnerLoss < 0 || SeenFactionLoss < 0 || NoticedLaterLoss < 0)
            {
                yield return "theft losses are written as positive numbers";
            }

            if (ConfrontAfter < 1 || WitnessRadius <= 0f || FineCopper < 0)
            {
                yield return "theft: confrontAfter ≥ 1, witnessRadius > 0, fineCopper ≥ 0";
            }
        }
    }

    public sealed class TheftReactionData
    {
        public string Companion { get; set; }

        public int Amount { get; set; }
    }
}
