using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// FF-16: weather, light and things in combat. The GM Core weather rules give effects without exact numbers
    /// (fog and downpours conceal distant creatures; wind gives physical ranged attacks a circumstance penalty, -1 to
    /// -4 by severity; wet weather and wind put out handheld flames), so the numbers here are rulings, for the owner.
    /// </summary>
    public sealed class CombatWorldSettingsData
    {
        /// <summary>In fog, creatures farther than this (feet) are concealed (DC 5 flat check).</summary>
        public int FogConcealedBeyondFeet { get; set; } = 30;

        /// <summary>In rain, creatures farther than this (feet) are concealed.</summary>
        public int RainConcealedBeyondFeet { get; set; } = 60;

        /// <summary>The circumstance penalty strong wind gives physical ranged attacks (a positive number).</summary>
        public int WindRangedPenalty { get; set; } = 2;

        /// <summary>Wind this strong (0 to 1, the nature settings' scale) counts as strong wind in a fight.</summary>
        public double StrongWindFrom { get; set; } = 0.7;

        /// <summary>Rain puts out handheld flames (a torch); a lantern is shielded.</summary>
        public bool RainDousesTorches { get; set; } = true;

        public bool WindSnuffsTorches { get; set; } = true;

        /// <summary>Scene areas that have no weather (inside the mine, interiors).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> ShelteredAreas { get; set; } = new List<string>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<CombatPropKindData> Kinds { get; set; } = new List<CombatPropKindData>();

        public CombatPropKindData Kind(string id) => Kinds.FirstOrDefault(k => k.Id == id);

        public IEnumerable<string> Check()
        {
            if (FogConcealedBeyondFeet < 0 || RainConcealedBeyondFeet < 0 || WindRangedPenalty < 0 || WindRangedPenalty > 4)
            {
                yield return "combatWorld: distances are 0 or more; wind penalty 0 to 4 (GM Core: -1 to -4)";
            }

            foreach (var kind in Kinds)
            {
                if (string.IsNullOrWhiteSpace(kind.Id) || string.IsNullOrWhiteSpace(kind.Action) || kind.Actions < 1 || kind.Actions > 3)
                {
                    yield return $"prop kind {kind.Id}: needs an id, an action name and 1-3 actions";
                }

                if (!CombatPropKindData.Checks.Contains(kind.Check))
                {
                    yield return $"prop kind {kind.Id}: check is {string.Join(", ", CombatPropKindData.Checks)}";
                }

                if (kind.Check == CombatPropKindData.AthleticsFortitude && string.IsNullOrWhiteSpace(kind.Damage))
                {
                    yield return $"prop kind {kind.Id}: a push into a foe needs its damage";
                }

                if (kind.Check != CombatPropKindData.AthleticsFortitude && kind.Effect == null && !kind.Cover)
                {
                    yield return $"prop kind {kind.Id}: needs an area effect or cover";
                }
            }
        }
    }

    /// <summary>
    /// A kind of thing in a fight: a barrel to roll, a cart to shove, a lamp to cut down, a stall to topple, a brazier
    /// to kick, a sluice to open. What action it takes, what check, what it does.
    /// </summary>
    public sealed class CombatPropKindData
    {
        /// <summary>Athletics against a foe's Fortitude DC (a Shove-like push of the thing into them).</summary>
        public const string AthleticsFortitude = "athletics-fortitude";

        /// <summary>Athletics against the kind's DC.</summary>
        public const string AthleticsDc = "athletics-dc";

        /// <summary>No check: an Interact.</summary>
        public const string Interact = "interact";

        public static readonly IReadOnlyCollection<string> Checks = new[] { AthleticsFortitude, AthleticsDc, Interact };

        public string Id { get; set; }

        /// <summary>The action's name ("Roll the barrel").</summary>
        public string Action { get; set; }

        public int Actions { get; set; } = 1;

        public string Check { get; set; } = Interact;

        /// <summary>The DC for an Athletics check against the thing, and for the save against its effect.</summary>
        public int Dc { get; set; } = 15;

        /// <summary>How near the user must stand to the thing (feet).</summary>
        public float ReachFeet { get; set; } = 5;

        /// <summary>For a push: how far from the thing the foe may stand (feet).</summary>
        public float RangeFeet { get; set; } = 15;

        /// <summary>For a push: damage on a hit (doubled on a critical success).</summary>
        public string Damage { get; set; }

        public string DamageType { get; set; } = "bludgeoning";

        public float PushFeet { get; set; } = 5;

        public float CriticalPushFeet { get; set; } = 10;

        public bool CriticalProne { get; set; }

        /// <summary>For an area: a burst this size (feet) around the thing.</summary>
        public float BurstFeet { get; set; } = 5;

        /// <summary>The save against the burst, as a spell's defense ("basic reflex").</summary>
        public string Defense { get; set; }

        /// <summary>What the burst does (damage, save, a lingering zone), as a spell effect.</summary>
        public SpellEffectData Effect { get; set; }

        /// <summary>How long a lingering zone lasts (rounds).</summary>
        public int Rounds { get; set; } = 3;

        /// <summary>The thing becomes cover once used (a toppled stall): the scene blocks lines through it.</summary>
        public bool Cover { get; set; }

        /// <summary>The burst puts out fire zones it touches (a sluice).</summary>
        public bool Douses { get; set; }

        /// <summary>Feet the burst's centre moves away from whoever uses it (a brazier kicked over spills on the far side).</summary>
        public float SpillFeet { get; set; }

        /// <summary>Enemies may use it too.</summary>
        public bool Ai { get; set; }

        /// <summary>The effect's trait for the log and preview ("fire", "water").</summary>
        public string Trait { get; set; }
    }

    /// <summary>FF-16: the things in one scene that can be used in a fight, placed where they make sense.</summary>
    public sealed class CombatPropSetData : ContentItem
    {
        public string Scene { get; set; }

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<CombatPropData> Props { get; set; } = new List<CombatPropData>();

        public override IEnumerable<string> CheckFields()
        {
            if (string.IsNullOrWhiteSpace(Scene))
            {
                yield return "a prop set needs its scene";
            }

            foreach (var prop in Props.Where(p => string.IsNullOrWhiteSpace(p.Id) || string.IsNullOrWhiteSpace(p.Kind) || p.At == null || p.At.Count != 2))
            {
                yield return $"prop {prop.Id}: needs an id, a kind and at [x, z]";
            }

            foreach (var twice in Props.GroupBy(p => p.Id).Where(g => g.Count() > 1))
            {
                yield return $"{twice.Key}: listed twice";
            }
        }
    }

    public sealed class CombatPropData
    {
        /// <summary>prop.* (permanent).</summary>
        public string Id { get; set; }

        public string Kind { get; set; }

        public string Name { get; set; }

        /// <summary>Where it stands (metres, scene x and z).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<float> At { get; set; }

        public float Yaw { get; set; }

        /// <summary>The model ("set/piece") the editor places; empty uses the scene object named <see cref="SceneObject"/>.</summary>
        public string Model { get; set; }

        /// <summary>An object already in the scene that is the thing (a hanging lamp, a stall).</summary>
        public string SceneObject { get; set; }

        /// <summary>Lift above the ground (a hanging lamp), metres.</summary>
        public float Lift { get; set; }

        /// <summary>Why it is here (DD-7).</summary>
        public string Why { get; set; }
    }
}
