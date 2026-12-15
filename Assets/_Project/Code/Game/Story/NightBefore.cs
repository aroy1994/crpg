using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Party;
using Crpg.Rules.Encounters;

namespace Crpg.Game.Story
{
    /// <summary>Who turns up on the night: the raiders, the party's allies, and what the raiders are after.</summary>
    public sealed class NightBeforeRoster
    {
        /// <summary>The raid's captain this time: Harrow, or his stand-in if C1 already dealt with Harrow.</summary>
        public string LeaderId { get; internal set; }

        /// <summary>Every enemy in the fight (creature IDs; one entry per creature).</summary>
        public IReadOnlyList<string> Enemies { get; internal set; }

        /// <summary>Encounter enemies who stay away tonight (creature IDs; one entry per creature).</summary>
        public IReadOnlyList<string> AbsentEnemies { get; internal set; }

        public IReadOnlyList<NightBeforeAllyGroupData> AllyGroups { get; internal set; }

        public IReadOnlyList<NightBeforeTargetData> Targets { get; internal set; }

        /// <summary>The enemies' XP cost against the level the encounter is written for (GM Core).</summary>
        public int Xp { get; internal set; }

        /// <summary>The GM Core threat that XP is for a party of four.</summary>
        public Threat Threat => EncounterBudget.ThreatOf(Xp, EncounterBudget.StandardPartySize);

        public bool HasAllyGroup(string id) => AllyGroups.Any(g => g.Id == id);

        public bool HasTarget(string id) => Targets.Any(t => t.Id == id);
    }

    /// <summary>
    /// BB-2, "The Night Before" (settings.night-before; docs/systems/batch-10.md): the night before the council Captain
    /// Harrow's unbadged hirelings come for the evidence and the witnesses. This is the story's side of it, all plain
    /// rules over flags and standing: when the night comes, who stands with the party (only those earned), which
    /// witnesses there are to lose, what the losses cost the proof, and the door opened to the raiders instead.
    /// Nothing here is saved on its own: every result is a story flag.
    /// </summary>
    public static class NightBefore
    {
        /// <summary>
        /// The riders have come (set by the rest that brings them). Until <see cref="DoneFlag"/> the scene is owed: a
        /// save loaded in between, or a lost fight reloaded, plays it again.
        /// </summary>
        public const string StartedFlag = "flag.night-before-started";

        /// <summary>The night is over (the fight won, or the door opened); it never comes twice.</summary>
        public const string DoneFlag = "flag.night-before-done";

        /// <summary>The fight was fought and won (the encounter's victory flag).</summary>
        public const string FoughtFlag = "flag.night-before-fought";

        /// <summary>How many witnesses the raiders took (the chest isn't a witness).</summary>
        public const string WitnessesLostFlag = "flag.night-before-witnesses-lost";

        /// <summary>The player opened the door to Harrow's men: the proof is sold already, witnesses and all.</summary>
        public const string SoldFlag = "flag.night-before-sold";

        /// <summary>The player went to the door to sell, and changed their mind there.</summary>
        public const string SaleOffFlag = "flag.night-before-sale-off";

        public static NightBeforeSettingsData Settings(PartyState party) => Settings(party?.Registry);

        public static NightBeforeSettingsData Settings(ContentRegistry registry) =>
            registry?.OfType<SettingsData>().Select(s => s.NightBefore).FirstOrDefault(s => s != null);

        // ---- When ----

        /// <summary>
        /// Does the night come with this rest? Once only, after the council is called and before it begins, and only
        /// for a rest in one of the settings' areas (<paramref name="areaId"/> null: an area nobody named).
        /// </summary>
        public static bool IsDue(PartyState party, string areaId)
        {
            var settings = Settings(party);
            return settings != null
                && !party.Flags.GetBool(StartedFlag)
                && !party.Flags.GetBool(DoneFlag)
                && settings.RequiresFlags.All(party.Flags.GetBool)
                && !settings.RequiresNotFlags.Any(party.Flags.GetBool)
                && (settings.Areas.Count == 0 || (areaId != null && settings.Areas.Contains(areaId)));
        }

        /// <summary>The riders have come and the night isn't settled yet: the scene is owed (again, after a load).</summary>
        public static bool IsPending(PartyState party) =>
            Settings(party) != null && party.Flags.GetBool(StartedFlag) && !party.Flags.GetBool(DoneFlag);

        /// <summary>The rest that brings the riders: from here the scene is owed until it is settled.</summary>
        public static void Start(PartyState party) => party.Flags.Set(StartedFlag, true);

        /// <summary>Minutes to move the clock on so the scene plays at night: none if it is night already.</summary>
        public static int MinutesToNight(long clockMinutes, int nightHour)
        {
            return TimeOfDay.Phase(clockMinutes) == DayPhase.Night ? 0 : TimeOfDay.MinutesUntilHour(clockMinutes, nightHour);
        }

        // ---- Conditions ----

        public static bool Holds(StoryConditionData condition, PartyState party)
        {
            if (!string.IsNullOrEmpty(condition.Flag))
            {
                return party.Flags.GetBool(condition.Flag) != condition.Not;
            }

            if (!string.IsNullOrEmpty(condition.IntFlag))
            {
                return party.Flags.GetInt(condition.IntFlag) >= condition.AtLeast;
            }

            var words = party.Standing.Settings.Words;
            var band = words.FindIndex(w => string.Equals(w.Reputation, condition.Word, StringComparison.OrdinalIgnoreCase));
            if (band < 0)
            {
                throw new ArgumentException($"\"{condition.Word}\" isn't a reputation word.");
            }

            return party.Standing.Get(condition.Standing) >= words[band].Min;
        }

        private static bool AnyHolds(IEnumerable<StoryConditionData> conditions, PartyState party) => conditions.Any(c => Holds(c, party));

        // ---- Who comes ----

        /// <summary>The ally groups the player has earned, in the settings' order.</summary>
        public static IReadOnlyList<NightBeforeAllyGroupData> EarnedAllies(PartyState party) =>
            Settings(party).AllyGroups.Where(g => AnyHolds(g.EarnedByAny, party)).ToList();

        /// <summary>
        /// The witnesses the player has secured, and the evidence chest. A witness who is a companion stands here only
        /// while waiting at camp: in the party they fight, and one who left for good isn't in town.
        /// </summary>
        public static IReadOnlyList<NightBeforeTargetData> PresentTargets(PartyState party) =>
            Settings(party).Targets.Where(t => IsPresent(t, party)).ToList();

        private static bool IsPresent(NightBeforeTargetData target, PartyState party)
        {
            if (target.PresentIfAny.Count > 0 && !AnyHolds(target.PresentIfAny, party))
            {
                return false;
            }

            return target.WaitingCompanionId == null || party.Camp.Any(m => m.Build.CompanionId == target.WaitingCompanionId);
        }

        /// <summary>Who is in the fight for this party, by the game so far. Changes nothing.</summary>
        public static NightBeforeRoster Roster(PartyState party)
        {
            var settings = Settings(party);
            var encounter = party.Registry.Get<EncounterData>(settings.EncounterId);
            var allies = EarnedAllies(party);
            var leaderGone = settings.LeaderGoneIfAny.Count > 0 && AnyHolds(settings.LeaderGoneIfAny, party);
            var roster = EnemyRoster(settings, encounter, allies.Count, leaderGone);
            roster.AllyGroups = allies;
            roster.Targets = PresentTargets(party);
            roster.Xp = Xp(party.Registry, encounter, roster.Enemies);
            return roster;
        }

        /// <summary>
        /// The raiders for a number of ally groups: the encounter's enemies, less one of the leader and his stand-in,
        /// less one raider from <see cref="NightBeforeSettingsData.WithdrawnPerAllyGroup"/> for each group (while the
        /// list lasts).
        /// </summary>
        public static NightBeforeRoster EnemyRoster(NightBeforeSettingsData settings, EncounterData encounter, int allyGroups, bool leaderGone = false)
        {
            var enemies = encounter.Creatures.Where(c => c.IsEnemy).SelectMany(c => Enumerable.Repeat(c.CreatureId, c.Count)).ToList();
            var absent = new List<string>();
            var leader = leaderGone && settings.StandInId != null ? settings.StandInId : settings.LeaderId;
            foreach (var other in new[] { settings.LeaderId, settings.StandInId }.Where(id => id != null && id != leader))
            {
                if (enemies.Remove(other))
                {
                    absent.Add(other);
                }
            }

            foreach (var withdrawn in settings.WithdrawnPerAllyGroup.Take(Math.Max(0, allyGroups)))
            {
                if (enemies.Remove(withdrawn))
                {
                    absent.Add(withdrawn);
                }
            }

            return new NightBeforeRoster
            {
                LeaderId = leader,
                Enemies = enemies,
                AbsentEnemies = absent,
                AllyGroups = new List<NightBeforeAllyGroupData>(),
                Targets = new List<NightBeforeTargetData>(),
            };
        }

        /// <summary>
        /// The GM Core XP cost of some of the encounter's enemies (creature IDs) against the level it is written for,
        /// each at the adjustment (weak, elite) the encounter writes it with.
        /// </summary>
        public static int Xp(ContentRegistry registry, EncounterData encounter, IEnumerable<string> enemies)
        {
            return enemies.Sum(id =>
            {
                var written = encounter.Creatures.First(c => c.IsEnemy && c.CreatureId == id);
                var level = CreatureAdjustment.Level(registry.Get<CreatureData>(id).Level, Combat.EncounterPlanner.Written(written));
                return EncounterBudget.CreatureCost(level, encounter.MinLevel);
            });
        }

        // ---- The night itself ----

        /// <summary>
        /// The scene begins: the clock moves on to night if the rest ended by day, and each ally group that comes sets
        /// its flag (the script's lines read them). Safe to run again after a load. Returns who is there.
        /// </summary>
        public static NightBeforeRoster Begin(PartyState party)
        {
            var settings = Settings(party);
            party.Flags.Set(StartedFlag, true);
            var wait = MinutesToNight(party.Clock.Minutes, settings.NightHour);
            if (wait > 0)
            {
                party.Clock.Advance(wait);
            }

            var roster = Roster(party);
            foreach (var group in settings.AllyGroups)
            {
                party.Flags.Set(group.PresentFlag, roster.HasAllyGroup(group.Id));
            }

            return roster;
        }

        /// <summary>
        /// After the fight is won: the night is over, every target the raiders took sets its flag, and each witness
        /// among them counts in <see cref="WitnessesLostFlag"/>. Returns the targets recorded.
        /// </summary>
        public static IReadOnlyList<NightBeforeTargetData> Record(PartyState party, IEnumerable<string> takenIds)
        {
            party.Flags.Set(DoneFlag, true);
            var taken = new HashSet<string>(takenIds ?? Enumerable.Empty<string>());
            var lost = Settings(party).Targets.Where(t => taken.Contains(t.Id) && !party.Flags.GetBool(t.LostFlag)).ToList();
            foreach (var target in lost)
            {
                party.Flags.Set(target.LostFlag, true);
                if (target.IsWitness)
                {
                    party.Flags.Increment(WitnessesLostFlag);
                }
            }

            return lost;
        }

        /// <summary>
        /// The door opened to Harrow's men: no fight. Every witness there is taken and the chest goes with them, and the
        /// proof is sold (<see cref="SoldFlag"/>): the council can only confirm it.
        /// </summary>
        public static IReadOnlyList<NightBeforeTargetData> OpenTheDoor(PartyState party)
        {
            party.Flags.Set(SoldFlag, true);
            return Record(party, PresentTargets(party).Select(t => t.Id));
        }

        // ---- What it costs ----

        /// <summary>
        /// Points of proof strength lost on the night: one for each taken witness (and for Penn's ledger, if the chest
        /// went) whose point would otherwise still count. Nothing is lost by a sale at the door: Blackwood was handed
        /// everything, so what he pays for is the proof as it stood.
        /// </summary>
        public static int ProofLost(PartyState party)
        {
            var settings = Settings(party);
            if (settings == null || party.Flags.GetBool(SoldFlag))
            {
                return 0;
            }

            return settings.Targets.Count(t => party.Flags.GetBool(t.LostFlag) && CountsAsProof(t, party));
        }

        /// <summary>Was this witness (or the chest) taken on the night? False for an ID the settings don't know.</summary>
        public static bool WasTaken(PartyState party, string targetId)
        {
            var target = Settings(party)?.Targets.FirstOrDefault(t => t.Id == targetId);
            return target != null && party.Flags.GetBool(target.LostFlag);
        }

        private static bool CountsAsProof(NightBeforeTargetData target, PartyState party)
        {
            var conditions = target.ProofIfAny.Count > 0 ? target.ProofIfAny : target.PresentIfAny;
            return conditions.Count == 0 || AnyHolds(conditions, party);
        }
    }
}
