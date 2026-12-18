using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// GG-0: what watchers (enemies and townsfolk) can see and hear outside a fight, and how their awareness rises and
    /// falls. The Player Core gives the checks (Stealth against Perception DCs; light, concealment and hidden) but no
    /// view cones or hearing distances, so the distances, angles and times here are rulings, for the owner.
    /// </summary>
    public sealed class StealthSettingsData
    {
        /// <summary>How far a watcher can see a figure in bright light, in feet.</summary>
        public double SightFeet { get; set; } = 60;

        /// <summary>Half the width of an unaware watcher's view, in degrees either side of where it faces.</summary>
        public double ViewHalfAngle { get; set; } = 60;

        /// <summary>Half the width of the view of a watcher that is searching or alert (it looks about).</summary>
        public double AlertViewHalfAngle { get; set; } = 100;

        /// <summary>Anyone this close who isn't sneaking is noticed whichever way the watcher faces (feet).</summary>
        public double CloseFeet { get; set; } = 10;

        /// <summary>Sight is cut to this share in dim light (concealed figures are harder to pick out at range).</summary>
        public double DimSightScale { get; set; } = 0.75;

        public double RainSightScale { get; set; } = 0.6;

        public double FogSightScale { get; set; } = 0.4;

        /// <summary>How far a walker's steps carry on each ground (feet), by the footstep surfaces of Batch 12.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<SurfaceNoiseData> Surfaces { get; set; } = new List<SurfaceNoiseData>();

        /// <summary>Steps on a ground not listed carry this far.</summary>
        public double DefaultHearingFeet { get; set; } = 20;

        public double RainHearingScale { get; set; } = 0.6;

        /// <summary>A sneaking figure's steps carry this share of the usual distance.</summary>
        public double SneakHearingScale { get; set; } = 0.25;

        public double RunHearingScale { get; set; } = 1.5;

        /// <summary>A suspicious watcher calms down after this long without another sign (seconds).</summary>
        public double SuspiciousSeconds { get; set; } = 6;

        /// <summary>A second sign within this long of the first sends a suspicious watcher searching.</summary>
        public double SecondSignSeconds { get; set; } = 6;

        /// <summary>A searching watcher gives up after this long without finding anyone.</summary>
        public double SearchSeconds { get; set; } = 15;

        /// <summary>After giving up a search, the watcher stays wary (wider view) for this long.</summary>
        public double WarySeconds { get; set; } = 90;

        /// <summary>GG-3, Steal: a purse in a pocket or on a belt is closely kept, +5 to the DC (Player Core).</summary>
        public int PickpocketPocketBonus { get; set; } = 5;

        /// <summary>GG-3: the coins a picked pocket holds, in copper (a draft range; a townsperson's purse).</summary>
        public int PurseCopperMin { get; set; } = 8;

        public int PurseCopperMax { get; set; } = 60;

        /// <summary>GG-3: the grade of a home's door lock (Player Core lock grades in the exploration settings).</summary>
        public string HomeLockGrade { get; set; } = "simple";

        /// <summary>GG-3: what a woken household calls out.</summary>
        public List<string> WokenHouseholdLines { get; set; } = new List<string>();

        /// <summary>GG-3: what someone whose pocket was nearly picked says.</summary>
        public List<string> CaughtPickpocketLines { get; set; } = new List<string>();

        /// <summary>Player Core, Unconscious: a sleeper takes a -4 status penalty to Perception.</summary>
        public int SleepPerceptionPenalty { get; set; } = -4;

        /// <summary>Ruling: the DC to wake to someone walking (not trying to be quiet) within hearing.</summary>
        public int WalkNoiseDc { get; set; } = 10;

        /// <summary>Ruling: the DC to wake to someone running within hearing.</summary>
        public int RunNoiseDc { get; set; } = 5;

        /// <summary>A watcher that keeps getting signs this long into a search has pinned someone down: it is alert.</summary>
        public double PinDownSeconds { get; set; } = 3;

        /// <summary>When a fight ends, watchers this close (feet) heard it and come to look.</summary>
        public double FightHeardFeet { get; set; } = 60;

        /// <summary>An alert watcher that loses everyone (outside a fight) searches again after this long.</summary>
        public double AlertSeconds { get; set; } = 10;

        /// <summary>Sneaking moves at this share of the usual speed (Player Core: Sneak and Avoid Notice move at half speed).</summary>
        public double SneakSpeedScale { get; set; } = 0.5;

        /// <summary>When one of an encounter's figures grows suspicious or alert, its fellows this close (feet) hear it call.</summary>
        public double CallFriendsFeet { get; set; } = 40;

        /// <summary>Townsfolk have no statistics: their Perception modifier for these checks (a ruling, about an ordinary adult's).</summary>
        public int TownsfolkPerception { get; set; } = 4;

        /// <summary>How often a watcher looks about, in seconds (spread out, so they don't all look on one frame).</summary>
        public double LookSeconds { get; set; } = 0.3;

        /// <summary>Townsfolk farther than this from the party don't look at all (feet).</summary>
        public double TownsfolkWatchFeet { get; set; } = 90;

        /// <summary>The soft sound when a watcher grows suspicious, and the sharper one when it is alerted.</summary>
        public string SuspiciousCue { get; set; } = "audio.sfx.notice-suspicious";

        public string AlertCue { get; set; } = "audio.sfx.notice-alert";

        /// <summary>Lines a watcher says as it changes state (draft). Enemies and townsfolk share them.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> SuspiciousLines { get; set; } = new List<string>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> SearchingLines { get; set; } = new List<string>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> GiveUpLines { get; set; } = new List<string>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> AlertLines { get; set; } = new List<string>();

        public double HearingFeet(string surface)
        {
            var match = Surfaces.FirstOrDefault(s => s.Surface == surface);
            return match != null ? match.HearingFeet : DefaultHearingFeet;
        }

        public IEnumerable<string> Check()
        {
            if (SightFeet <= 0 || CloseFeet < 0 || DefaultHearingFeet < 0 || Surfaces.Any(s => s.HearingFeet < 0 || string.IsNullOrWhiteSpace(s.Surface)))
            {
                yield return "stealth: distances are above 0, and every surface needs a name";
            }

            if (ViewHalfAngle <= 0 || ViewHalfAngle > 180 || AlertViewHalfAngle < ViewHalfAngle || AlertViewHalfAngle > 180)
            {
                yield return "stealth: view angles are 1-180, the alert one at least as wide as the unaware one";
            }

            foreach (var scale in new[] { DimSightScale, RainSightScale, FogSightScale, RainHearingScale, SneakHearingScale })
            {
                if (scale < 0 || scale > 1)
                {
                    yield return "stealth: sight and hearing scales are 0-1";
                }
            }

            if (PinDownSeconds <= 0 || FightHeardFeet < 0 || SuspiciousSeconds <= 0 || SecondSignSeconds <= 0 || SearchSeconds <= 0 || WarySeconds < 0 || AlertSeconds <= 0)
            {
                yield return "stealth: the times are above 0";
            }

            foreach (var line in SuspiciousLines.Concat(SearchingLines).Concat(GiveUpLines).Concat(AlertLines))
            {
                if (line.Contains(": "))
                {
                    yield return $"stealth: bark lines can't contain \": \" ({line})";
                }
            }
        }
    }

    /// <summary>How far steps carry on one ground.</summary>
    public sealed class SurfaceNoiseData
    {
        public string Surface { get; set; }

        public double HearingFeet { get; set; }
    }
}
