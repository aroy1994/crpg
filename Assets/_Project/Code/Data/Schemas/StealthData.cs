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

        /// <summary>GG-4: the stealth routes through the story (each with its own consequence in the Yarn it opens).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<StealthRouteData> Routes { get; set; } = new List<StealthRouteData>();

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
            foreach (var problem in Routes.SelectMany(r => r.Check()))
            {
                yield return problem;
            }

            if (Routes.Select(r => r.Id).Distinct().Count() != Routes.Count)
            {
                yield return "stealth: route ids are unique";
            }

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

    /// <summary>
    /// GG-4: one stealth route through the story. Kinds: "listen" puts a spot to click (a window, a tent) by a routine
    /// spot during the hours; "follow" is earned by keeping near a person, sneaking and unnoticed, while they walk;
    /// "unseen" by getting close to an encounter's figures while none of them has noticed; "avoid" starts a scene when a
    /// person catches the party out (in the hours, when the Mark shows).
    /// </summary>
    public sealed class StealthRouteData
    {
        public const string Listen = "listen";
        public const string Follow = "follow";
        public const string Unseen = "unseen";
        public const string Avoid = "avoid";

        public static readonly IReadOnlyCollection<string> Kinds = new[] { Listen, Follow, Unseen, Avoid };

        public string Id { get; set; }

        public string Kind { get; set; }

        public string Scene { get; set; }

        /// <summary>follow and avoid: the person's id (person.*).</summary>
        public string Person { get; set; }

        /// <summary>unseen: the encounter's id.</summary>
        public string Encounter { get; set; }

        /// <summary>listen: the routine spot it stands by, and an offset from it [x, y, z] in metres.</summary>
        public string Spot { get; set; }

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<float> Offset { get; set; } = new List<float>();

        /// <summary>listen: what the spot is called under the pointer.</summary>
        public string Name { get; set; }

        /// <summary>listen and avoid: the Yarn node it opens.</summary>
        public string Node { get; set; }

        /// <summary>The hours it's open (wrapping past midnight); equal: always.</summary>
        public int From { get; set; }

        public int To { get; set; }

        /// <summary>Flags that must all be set first, and flags that must not be.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Requires { get; set; } = new List<string>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> RequiresNot { get; set; } = new List<string>();

        /// <summary>follow and unseen: the flag set when it's done; avoid: the flag set once it fires (once only).</summary>
        public string Flag { get; set; }

        /// <summary>follow and unseen: how near (feet).</summary>
        public float Feet { get; set; } = 30f;

        /// <summary>follow: how long the party must keep after them (seconds).</summary>
        public float Seconds { get; set; } = 15f;

        /// <summary>A journal note added to this quest when the route is first open (the alternative, shown).</summary>
        public string Quest { get; set; }

        public string Journal { get; set; }

        public IEnumerable<string> Check()
        {
            if (string.IsNullOrEmpty(Id) || !((IList<string>)Kinds).Contains(Kind) || string.IsNullOrEmpty(Scene))
            {
                yield return $"route {Id}: needs an id, a kind ({string.Join(", ", Kinds)}) and a scene";
            }

            if ((Kind == Listen || Kind == Avoid) && string.IsNullOrEmpty(Node))
            {
                yield return $"route {Id}: a {Kind} route opens a Yarn node";
            }

            if ((Kind == Follow || Kind == Avoid) && string.IsNullOrEmpty(Person))
            {
                yield return $"route {Id}: a {Kind} route names a person";
            }

            if (Kind == Unseen && string.IsNullOrEmpty(Encounter))
            {
                yield return $"route {Id}: an unseen route names an encounter";
            }

            if (Kind == Listen && string.IsNullOrEmpty(Spot))
            {
                yield return $"route {Id}: a listen route stands by a routine spot";
            }

            if ((Kind == Follow || Kind == Unseen || Kind == Avoid) && string.IsNullOrEmpty(Flag))
            {
                yield return $"route {Id}: needs a flag";
            }
        }
    }
}
