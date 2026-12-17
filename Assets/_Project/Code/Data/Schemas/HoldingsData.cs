using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    // DD-12 (H-A): the holdings system's content types. The engine that uses them is Crpg.Game.Holdings; every number it
    // needs is in settings.holdings. The design is "Design - Holdings Management" (H1-H20), copied into
    // docs/systems/holdings-ha.md.

    /// <summary>The four holding stats (all 0 to 10; the Manor caps them lower).</summary>
    public enum HoldingStat
    {
        Hearth,
        Purse,
        Wall,
        Word,
    }

    /// <summary>The holding's two tiers.</summary>
    public enum HoldingTier
    {
        Manor,
        Barony,
    }

    /// <summary>What a tenure owes its patron each Reckoning.</summary>
    public enum DuesKind
    {
        /// <summary>A flag or quest request; never coin.</summary>
        Service,

        /// <summary>A share of the Reckoning's income (the share is in settings.holdings).</summary>
        Tithe,

        /// <summary>A fixed payment on the bank's note; a missed one brings a lien.</summary>
        Note,

        /// <summary>A fixed payment in silver to Blackwood.</summary>
        RavensDue,
    }

    /// <summary>How a barony site came under the player's banner.</summary>
    public enum SiteTerms
    {
        Sworn,
        Bought,
        Protected,
        Taken,
    }

    /// <summary>A number for each holding stat (gains, starting values, caps).</summary>
    public sealed class HoldingStatsData
    {
        public int Hearth { get; set; }

        public int Purse { get; set; }

        public int Wall { get; set; }

        public int Word { get; set; }

        public int Get(HoldingStat stat)
        {
            switch (stat)
            {
                case HoldingStat.Hearth: return Hearth;
                case HoldingStat.Purse: return Purse;
                case HoldingStat.Wall: return Wall;
                default: return Word;
            }
        }
    }

    /// <summary>Crowns (the holding's treasury), Stores (food and material) and Labour (working hands).</summary>
    public sealed class HoldingResourcesData
    {
        public int Crowns { get; set; }

        public int Stores { get; set; }

        public int Labour { get; set; }
    }

    /// <summary>A standing change written through PlayerStanding (morality, faction, individual or companion).</summary>
    public sealed class HoldingStandingChangeData
    {
        [JsonProperty(Required = Required.Always)]
        public string Id { get; set; }

        public int Amount { get; set; }
    }

    /// <summary>A flag write through the story-flag store: a bool set, or an int set or added to.</summary>
    public sealed class HoldingFlagChangeData
    {
        [JsonProperty(Required = Required.Always)]
        public string Id { get; set; }

        /// <summary>For bool flags.</summary>
        public bool? Set { get; set; }

        /// <summary>For int flags: the value to set.</summary>
        public int? Value { get; set; }

        /// <summary>For int flags: added to the current value.</summary>
        public int? Add { get; set; }

        public IEnumerable<string> Check(string where)
        {
            if ((Set.HasValue ? 1 : 0) + (Value.HasValue ? 1 : 0) + (Add.HasValue ? 1 : 0) != 1)
            {
                yield return $"{where}: a flag change needs exactly one of set, value or add";
            }
        }
    }

    /// <summary>What a ruling, project, errand or "leave it" does to the holding and the story.</summary>
    public sealed class HoldingResultsData
    {
        public HoldingStatsData Stats { get; set; } = new HoldingStatsData();

        public HoldingResourcesData Resources { get; set; } = new HoldingResourcesData();

        public int Strain { get; set; }

        public List<HoldingStandingChangeData> Standing { get; set; } = new List<HoldingStandingChangeData>();

        public List<HoldingFlagChangeData> Flags { get; set; } = new List<HoldingFlagChangeData>();

        public IEnumerable<string> Check(string where)
        {
            foreach (var flag in Flags)
            {
                foreach (var problem in flag.Check(where))
                {
                    yield return problem;
                }
            }

            foreach (var change in Standing.Where(s => s.Amount == 0))
            {
                yield return $"{where}: the standing change for {change.Id} has no amount";
            }
        }

        public IEnumerable<ContentReference> References(string field)
        {
            foreach (var flag in Flags)
            {
                yield return new ContentReference(field + ".flags", flag.Id, typeof(FlagData));
            }

            // Morality axes and the Mark aren't content items, so only faction, individual and companion IDs are checked.
            foreach (var change in Standing.Where(s => s.Id != null && s.Id.Contains(".")))
            {
                yield return new ContentReference(field + ".standing", change.Id, typeof(ContentItem));
            }
        }
    }

    /// <summary>A holding check: the seat whose holder rolls, and the step on the level-based DC (a name from settings.holdings).</summary>
    public sealed class HoldingCheckData
    {
        [JsonProperty(Required = Required.Always)]
        public string Seat { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string DcStep { get; set; }
    }

    /// <summary>
    /// A holding (holding.*): its plots by tier, its stat caps, its hall, and its scene (a name only until H-B).
    /// </summary>
    public sealed class HoldingData : ContentItem
    {
        /// <summary>Plots at each tier (the Manor's 12...).</summary>
        [JsonProperty(Required = Required.Always)]
        public Dictionary<string, int> Plots { get; set; } = new Dictionary<string, int>();

        /// <summary>A thin case: the plots open until the hall's first upgrade (0: no thin case).</summary>
        public int PlotsBeforeHallUpgrade { get; set; }

        /// <summary>Stat caps by tier; a tier left out uses settings.holdings.</summary>
        public Dictionary<string, int> StatCaps { get; set; } = new Dictionary<string, int>();

        /// <summary>The hall: always on plot 0, from the start.</summary>
        [JsonProperty(Required = Required.Always)]
        public string HallStructure { get; set; }

        /// <summary>Unity scene name. No scene exists yet (H-B).</summary>
        public string Scene { get; set; }

        public int PlotsAt(HoldingTier tier) => Plots.TryGetValue(TierKey(tier), out var plots) ? plots : 0;

        public static string TierKey(HoldingTier tier) => tier == HoldingTier.Manor ? "manor" : "barony";

        public override IEnumerable<string> CheckFields()
        {
            foreach (var key in Plots.Keys.Concat(StatCaps.Keys).Where(k => k != "manor" && k != "barony"))
            {
                yield return $"\"{key}\" isn't a tier (manor or barony)";
            }

            if (PlotsAt(HoldingTier.Manor) < 1)
            {
                yield return "plots needs a manor count of at least 1";
            }

            if (PlotsAt(HoldingTier.Barony) < PlotsAt(HoldingTier.Manor))
            {
                yield return "the barony can't have fewer plots than the manor";
            }

            if (PlotsBeforeHallUpgrade < 0 || PlotsBeforeHallUpgrade > PlotsAt(HoldingTier.Manor))
            {
                yield return "plotsBeforeHallUpgrade must be 0 to the manor's plots";
            }

            if (StatCaps.Values.Any(v => v < 0))
            {
                yield return "stat caps can't be negative";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            yield return new ContentReference("hallStructure", HallStructure, typeof(StructureData));
        }
    }

    /// <summary>What a tenure owes.</summary>
    public sealed class DuesData
    {
        [JsonProperty(Required = Required.Always)]
        public DuesKind Kind { get; set; }

        /// <summary>Crowns for the note and the Raven's due. Unused for service and tithe.</summary>
        public int Amount { get; set; }

        /// <summary>Service: the int flag a request is added to each Reckoning.</summary>
        public string ServiceFlag { get; set; }
    }

    /// <summary>A structure already on a plot when the tenure starts (derelict: standing empty at level 0, to be rebuilt).</summary>
    public sealed class StartingStructureData
    {
        public int Plot { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Structure { get; set; }

        public int Level { get; set; }

        public bool Derelict { get; set; }
    }

    /// <summary>
    /// Terms under a patron (tenure.*): who grants the holding, what it owes, where it starts and who watches.
    /// </summary>
    public sealed class TenureData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public string Holding { get; set; }

        /// <summary>An individual or faction ID.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Patron { get; set; }

        [JsonProperty(Required = Required.Always)]
        public DuesData Dues { get; set; }

        public HoldingStatsData StartingStats { get; set; } = new HoldingStatsData();

        public HoldingResourcesData StartingResources { get; set; } = new HoldingResourcesData();

        public int StartingStrain { get; set; }

        public List<StartingStructureData> StartingStructures { get; set; } = new List<StartingStructureData>();

        /// <summary>The patron's watcher on the council (an individual ID), or none.</summary>
        public string Watcher { get; set; }

        /// <summary>The clerk who takes a seat after the second missed payment (note dues).</summary>
        public string LienClerk { get; set; }

        /// <summary>Whether this tenure keeps the Raven's shadow (Blackwood's).</summary>
        public bool RavensShadow { get; set; }

        /// <summary>Matters only this tenure brings to court.</summary>
        public List<string> UnlocksMatters { get; set; } = new List<string>();

        public override IEnumerable<string> CheckFields()
        {
            if (Dues == null)
            {
                yield break;
            }

            if ((Dues.Kind == DuesKind.Note || Dues.Kind == DuesKind.RavensDue) && Dues.Amount <= 0)
            {
                yield return "note and Raven's due dues need an amount above 0";
            }

            if (Dues.Kind == DuesKind.Service && Dues.ServiceFlag == null)
            {
                yield return "service dues need a serviceFlag (service is never coin)";
            }

            if (Dues.Kind == DuesKind.Note && LienClerk == null)
            {
                yield return "a note tenure needs a lienClerk";
            }

            if (StartingStrain < 0)
            {
                yield return "startingStrain can't be negative";
            }

            foreach (var s in StartingStructures.Where(s => s.Plot < 1))
            {
                yield return $"starting structure {s.Structure} must be on plot 1 or later (plot 0 is the hall)";
            }

            foreach (var problem in Checks.Duplicates(StartingStructures.Select(s => s.Plot.ToString()), "starting structure plot"))
            {
                yield return problem;
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            yield return new ContentReference("holding", Holding, typeof(HoldingData));
            yield return new ContentReference("patron", Patron, typeof(ContentItem));
            if (Dues?.ServiceFlag != null)
            {
                yield return new ContentReference("dues.serviceFlag", Dues.ServiceFlag, typeof(FlagData));
            }

            if (Watcher != null)
            {
                yield return new ContentReference("watcher", Watcher, typeof(IndividualData));
            }

            if (LienClerk != null)
            {
                yield return new ContentReference("lienClerk", LienClerk, typeof(IndividualData));
            }

            foreach (var s in StartingStructures)
            {
                yield return new ContentReference("startingStructures", s.Structure, typeof(StructureData));
            }

            foreach (var m in UnlocksMatters)
            {
                yield return new ContentReference("unlocksMatters", m, typeof(MatterData));
            }
        }
    }

    /// <summary>A council seat (seat.*): the stat it serves, the skills that count, and the tier it opens at.</summary>
    public sealed class SeatData : ContentItem
    {
        /// <summary>The stat whose ÷3 bonus its checks get; none for a seat that serves no stat.</summary>
        public HoldingStat? Stat { get; set; }

        /// <summary>Skill statistic IDs (skill.diplomacy...); the holder uses their best.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> Skills { get; set; } = new List<string>();

        public HoldingTier Tier { get; set; } = HoldingTier.Manor;

        public override IEnumerable<string> CheckFields()
        {
            if (Skills.Count == 0)
            {
                yield return "a seat needs at least one skill";
            }

            foreach (var problem in Checks.Each(Skills, Known.IsSkill, s => $"\"{s}\" isn't a skill"))
            {
                yield return problem;
            }
        }
    }

    /// <summary>A tagged adventure effect of a structure level. The engine reads only the tags in H-A.</summary>
    public sealed class StructureEffectData
    {
        [JsonProperty(Required = Required.Always)]
        public string Tag { get; set; }

        public int Value { get; set; }

        /// <summary>Kept during a wardship (the hall, rest and the stash).</summary>
        public bool KeptInWardship { get; set; }
    }

    /// <summary>One level of a structure: what it costs, how long it takes and what it gives.</summary>
    public sealed class StructureLevelData
    {
        public int Crowns { get; set; }

        public int Stores { get; set; }

        public int Labour { get; set; }

        /// <summary>Reckonings to finish (at least 1). Time is never counted in days.</summary>
        public int Reckonings { get; set; } = 1;

        /// <summary>Added to the stats once, when the level is finished.</summary>
        public HoldingStatsData StatGains { get; set; } = new HoldingStatsData();

        /// <summary>Crowns and Stores it brings in each Reckoning while open.</summary>
        public HoldingResourcesData Income { get; set; } = new HoldingResourcesData();

        /// <summary>Strain it adds (positive) or eases (negative) each Reckoning while open.</summary>
        public int StrainPerReckoning { get; set; }

        public List<StructureEffectData> Effects { get; set; } = new List<StructureEffectData>();
    }

    /// <summary>A structure (structure.*): three levels. Never "build.*" (that prefix is character builds).</summary>
    public sealed class StructureData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public List<StructureLevelData> Levels { get; set; } = new List<StructureLevelData>();

        /// <summary>The lowest tier that can build it.</summary>
        public HoldingTier Tier { get; set; } = HoldingTier.Manor;

        /// <summary>Structures that can't stand on the same holding (H19: the chapel or the old stones).</summary>
        public List<string> Excludes { get; set; } = new List<string>();

        public override IEnumerable<string> CheckFields()
        {
            if (Levels.Count != 3)
            {
                yield return "a structure has exactly three levels";
            }

            for (var i = 0; i < Levels.Count; i++)
            {
                var level = Levels[i];
                if (level.Reckonings < 1)
                {
                    yield return $"level {i + 1} needs at least 1 Reckoning";
                }

                if (level.Crowns < 0 || level.Stores < 0 || level.Labour < 0)
                {
                    yield return $"level {i + 1} has a negative cost";
                }

                foreach (var e in level.Effects.Where(e => !Known.IsId("tag." + e.Tag)))
                {
                    yield return $"level {i + 1}: effect tag \"{e.Tag}\" must be lowercase-hyphenated";
                }
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var other in Excludes)
            {
                yield return new ContentReference("excludes", other, typeof(StructureData));
            }
        }
    }

    /// <summary>A barony site (site.*): its plots, its bonus each Reckoning, and the terms it can come under.</summary>
    public sealed class SiteData : ContentItem
    {
        public int Plots { get; set; } = 3;

        /// <summary>Crowns and Stores it adds each Reckoning.</summary>
        public HoldingResourcesData Bonus { get; set; } = new HoldingResourcesData();

        [JsonProperty(Required = Required.Always)]
        public List<SiteTerms> Terms { get; set; } = new List<SiteTerms>();

        public override IEnumerable<string> CheckFields()
        {
            if (Plots < 0)
            {
                yield return "plots can't be negative";
            }

            if (Terms.Count == 0)
            {
                yield return "a site needs at least one way to come under the banner (terms)";
            }
        }
    }

    /// <summary>One ruling on a matter.</summary>
    public sealed class RulingData
    {
        [JsonProperty(Required = Required.Always)]
        public string Id { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        /// <summary>
        /// Tags the engine reads: "safe" (steward mode picks it), "harsh" (rule by fear), "fair", "generous". Content
        /// rule for writers: no ruling shows an execution, torture or a pyre.
        /// </summary>
        public List<string> Tags { get; set; } = new List<string>();

        /// <summary>Always applied.</summary>
        public HoldingResultsData Results { get; set; } = new HoldingResultsData();

        /// <summary>Whether the matter's check is rolled for this ruling.</summary>
        public bool Rolls { get; set; }

        public HoldingResultsData OnCriticalSuccess { get; set; }

        public HoldingResultsData OnSuccess { get; set; }

        public HoldingResultsData OnFailure { get; set; }

        public HoldingResultsData OnCriticalFailure { get; set; }

        public IEnumerable<HoldingResultsData> AllResults() => new[] { Results, OnCriticalSuccess, OnSuccess, OnFailure, OnCriticalFailure }.Where(r => r != null);
    }

    /// <summary>"Leave it": what an explicit choice to leave a heard matter does, and how the matter worsens for it.</summary>
    public sealed class LeaveItData
    {
        /// <summary>Applied each time it's left, times the number of times it has been left.</summary>
        public HoldingResultsData Results { get; set; } = new HoldingResultsData();

        /// <summary>Added to the matter's DC for each time it has been left.</summary>
        public int DcPerTimeLeft { get; set; }
    }

    /// <summary>When a matter can come to court.</summary>
    public sealed class MatterConditionsData
    {
        public List<string> RequiresFlags { get; set; } = new List<string>();

        public HoldingTier? Tier { get; set; }

        /// <summary>Each stat must be at least this (0: no minimum).</summary>
        public HoldingStatsData MinStats { get; set; } = new HoldingStatsData();

        /// <summary>Strain at least this.</summary>
        public int MinStrain { get; set; }
    }

    /// <summary>
    /// A court matter (matter.*): when it comes, the Yarn node that plays it (H-C), its check, its rulings and its
    /// "leave it". A matter never expires; it worsens only when heard and left (H5).
    /// </summary>
    public sealed class MatterData : ContentItem
    {
        public MatterConditionsData Conditions { get; set; } = new MatterConditionsData();

        /// <summary>Only tenures that list it in unlocksMatters bring it.</summary>
        public bool TenureOnly { get; set; }

        /// <summary>A story matter: steward mode never rules it ("needs the lord").</summary>
        public bool Story { get; set; }

        /// <summary>Comes back to the queue after it's ruled.</summary>
        public bool Repeatable { get; set; }

        /// <summary>Yarn node name; no node exists yet.</summary>
        public string YarnNode { get; set; }

        public HoldingCheckData Check { get; set; }

        [JsonProperty(Required = Required.Always)]
        public List<RulingData> Rulings { get; set; } = new List<RulingData>();

        public LeaveItData LeaveIt { get; set; } = new LeaveItData();

        public override IEnumerable<string> CheckFields()
        {
            if (Rulings.Count == 0)
            {
                yield return "a matter needs at least one ruling";
            }

            foreach (var problem in Checks.Duplicates(Rulings.Select(r => r.Id), "ruling"))
            {
                yield return problem;
            }

            if (!Story && !Rulings.Any(r => r.Tags.Contains("safe")))
            {
                yield return "a matter that isn't a story matter needs a ruling tagged \"safe\" for steward mode";
            }

            if (Rulings.Any(r => r.Rolls) && Check == null)
            {
                yield return "a ruling rolls, but the matter has no check";
            }

            foreach (var ruling in Rulings)
            {
                foreach (var problem in ruling.AllResults().SelectMany(r => r.Check($"ruling {ruling.Id}")))
                {
                    yield return problem;
                }
            }

            foreach (var problem in LeaveIt.Results.Check("leaveIt"))
            {
                yield return problem;
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            if (Check != null)
            {
                yield return new ContentReference("check.seat", Check.Seat, typeof(SeatData));
            }

            foreach (var flag in Conditions.RequiresFlags)
            {
                yield return new ContentReference("conditions.requiresFlags", flag, typeof(FlagData));
            }

            foreach (var ruling in Rulings)
            {
                foreach (var r in ruling.AllResults().SelectMany(x => x.References($"rulings.{ruling.Id}")))
                {
                    yield return r;
                }
            }

            foreach (var r in LeaveIt.Results.References("leaveIt"))
            {
                yield return r;
            }
        }
    }

    /// <summary>A multi-Reckoning work (project.*): paid at the start, its results applied when it's finished.</summary>
    public sealed class ProjectData : ContentItem
    {
        public int Reckonings { get; set; } = 2;

        public HoldingResourcesData Costs { get; set; } = new HoldingResourcesData();

        public HoldingResultsData Results { get; set; } = new HoldingResultsData();

        public HoldingTier Tier { get; set; } = HoldingTier.Manor;

        public override IEnumerable<string> CheckFields()
        {
            if (Reckonings < 2 || Reckonings > 4)
            {
                yield return "a project takes 2 to 4 Reckonings";
            }

            foreach (var problem in Results.Check("results"))
            {
                yield return problem;
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var r in Results.References("results"))
            {
                yield return r;
            }
        }
    }

    /// <summary>
    /// An errand (errand.*): a follower goes, and comes back with results by degree. On a failure they come back
    /// empty-handed; on a critical failure they rest one Reckoning. No one dies on an errand.
    /// </summary>
    public sealed class ErrandData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public string Skill { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string DcStep { get; set; }

        /// <summary>Reckonings away before it's resolved.</summary>
        public int Reckonings { get; set; } = 1;

        public HoldingResourcesData Costs { get; set; } = new HoldingResourcesData();

        public HoldingResultsData OnCriticalSuccess { get; set; } = new HoldingResultsData();

        public HoldingResultsData OnSuccess { get; set; } = new HoldingResultsData();

        public override IEnumerable<string> CheckFields()
        {
            if (!Known.IsSkill(Skill))
            {
                yield return $"\"{Skill}\" isn't a skill";
            }

            if (Reckonings < 1)
            {
                yield return "an errand takes at least 1 Reckoning";
            }

            foreach (var problem in OnCriticalSuccess.Check("onCriticalSuccess").Concat(OnSuccess.Check("onSuccess")))
            {
                yield return problem;
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var r in OnCriticalSuccess.References("onCriticalSuccess").Concat(OnSuccess.References("onSuccess")))
            {
                yield return r;
            }
        }
    }

    /// <summary>
    /// Optional on companion.* and individual.* data: how this person does on the council. Added only in the
    /// release-2 pack's overrides, never to base data.
    /// </summary>
    public sealed class SeatCandidateData
    {
        /// <summary>The seats they suit best.</summary>
        public List<string> BestSeats { get; set; } = new List<string>();

        /// <summary>A perk tag while seated (the engine reads tags only).</summary>
        public string PerkTag { get; set; }

        /// <summary>A trouble tag while seated.</summary>
        public string TroubleTag { get; set; }

        /// <summary>For an individual: the build their skill modifiers come from (companions use their own).</summary>
        public string SeatBuild { get; set; }

        public IEnumerable<ContentReference> References()
        {
            foreach (var seat in BestSeats)
            {
                yield return new ContentReference("seatCandidate.bestSeats", seat, typeof(SeatData));
            }

            if (SeatBuild != null)
            {
                yield return new ContentReference("seatCandidate.seatBuild", SeatBuild, typeof(BuildData));
            }
        }
    }

    /// <summary>One Strain band (Settled, Grumbling, Troubled, Crisis) and what it does.</summary>
    public sealed class StrainBandData
    {
        [JsonProperty(Required = Required.Always)]
        public string Id { get; set; }

        public int Min { get; set; }

        /// <summary>Added to every holding check (Grumbling: −1).</summary>
        public int CheckModifier { get; set; }

        public bool AdvisorWarning { get; set; }

        /// <summary>One structure closes until Strain drops below this band.</summary>
        public bool ClosesStructure { get; set; }

        /// <summary>Sets the confrontation scene flag.</summary>
        public bool Confrontation { get; set; }

        /// <summary>A crisis: the crisis quest flag is set and Strain resets.</summary>
        public bool Crisis { get; set; }
    }

    /// <summary>An approval word and what it does to an advisor's holding checks.</summary>
    public sealed class ApprovalModifierData
    {
        [JsonProperty(Required = Required.Always)]
        public string Word { get; set; }

        public int Modifier { get; set; }

        /// <summary>Gives up the seat after one warning.</summary>
        public bool GivesUpSeat { get; set; }
    }

    /// <summary>Lien rules for a missed note payment (never the whole holding).</summary>
    public sealed class LienSettingsData
    {
        /// <summary>Plots a missed payment puts under lien.</summary>
        public int PlotsPerMissedPayment { get; set; }

        /// <summary>Most plots ever under lien (always fewer than the holding's plots).</summary>
        public int MaxPlots { get; set; }

        /// <summary>The missed payment that seats the bank's clerk (the second).</summary>
        public int ClerkAfterMissedPayments { get; set; }

        /// <summary>The seat the clerk takes.</summary>
        public string ClerkSeat { get; set; }
    }

    /// <summary>The worst crisis outcome: the patron runs part of the holding until the recovery flag is set.</summary>
    public sealed class WardshipSettingsData
    {
        /// <summary>The share of income the player keeps during a wardship.</summary>
        public double IncomeShare { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string RecoveryFlag { get; set; }
    }

    /// <summary>Income and upkeep. Not in the design's defaults: Claude Code's placeholders (see docs/holdings-ha-summary.md).</summary>
    public sealed class HoldingIncomeSettingsData
    {
        public int CrownsBase { get; set; }

        public int CrownsPerPurse { get; set; }

        /// <summary>Stores the village grows each Reckoning before any farm is built.</summary>
        public int StoresBase { get; set; }

        public int LabourBase { get; set; }

        public int LabourPerHearth { get; set; }

        public int StoresPerHearthUpkeep { get; set; }

        /// <summary>Strain when the Stores run out.</summary>
        public int ShortageStrain { get; set; }

        /// <summary>Strain when a coin due (note or the Raven's due) can't be paid.</summary>
        public int MissedDuesStrain { get; set; }
    }

    /// <summary>
    /// settings.holdings: every number the holdings engine uses. The defaults come from the design; Claude Code may
    /// report them but not change them.
    /// </summary>
    public sealed class HoldingsSettingsData
    {
        public int StatMin { get; set; }

        public int StatMax { get; set; }

        /// <summary>Stat caps by tier (manor 5, barony 10).</summary>
        public Dictionary<string, int> TierCaps { get; set; } = new Dictionary<string, int>();

        public int ReckoningGapDays { get; set; }

        /// <summary>Most Reckonings' income banked while away.</summary>
        public int MaxBankedReckonings { get; set; }

        /// <summary>Holding check bonus: the matching stat divided by this, rounded down.</summary>
        public int StatBonusDivisor { get; set; }

        public List<ApprovalModifierData> ApprovalModifiers { get; set; } = new List<ApprovalModifierData>();

        /// <summary>The player's own skill, at this, for an empty seat.</summary>
        public int EmptySeatModifier { get; set; }

        /// <summary>Steps on the level-based DC, by name.</summary>
        public Dictionary<string, int> DcSteps { get; set; } = new Dictionary<string, int>();

        /// <summary>Matters heard at one Reckoning.</summary>
        public int CourtMin { get; set; }

        public int CourtMax { get; set; }

        public int StrainMax { get; set; }

        /// <summary>Bands, lowest first.</summary>
        public List<StrainBandData> StrainBands { get; set; } = new List<StrainBandData>();

        /// <summary>Strain after a crisis.</summary>
        public int StrainAfterCrisis { get; set; }

        /// <summary>Ruling by fear: while Wall is at least Strain, no crisis fires.</summary>
        public bool WallMasksCrisis { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string CrisisFlag { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string ConfrontationFlag { get; set; }

        /// <summary>Tier 2: every stat at least this...</summary>
        public int BaronyMinStats { get; set; }

        /// <summary>...plus a main-story flag and a recognition flag (the PM picks them later).</summary>
        [JsonProperty(Required = Required.Always)]
        public string BaronyStoryFlag { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string BaronyRecognitionFlag { get; set; }

        public int BaronyMaxSites { get; set; }

        public int BaronySeats { get; set; }

        public int RavensShadowMax { get; set; }

        /// <summary>Main-story flags; each one set advances the Raven's shadow by one (never time).</summary>
        public List<string> RavensShadowFlags { get; set; } = new List<string>();

        /// <summary>The lord's share of each Reckoning's income.</summary>
        public double LordsShare { get; set; }

        /// <summary>The tithe: this share of each Reckoning's income.</summary>
        public double TitheShare { get; set; }

        public LienSettingsData Liens { get; set; } = new LienSettingsData();

        public WardshipSettingsData Wardship { get; set; }

        public HoldingIncomeSettingsData Income { get; set; } = new HoldingIncomeSettingsData();

        public int CapFor(HoldingTier tier) => TierCaps.TryGetValue(HoldingData.TierKey(tier), out var cap) ? cap : StatMax;

        public IEnumerable<string> Check()
        {
            if (StatMax <= StatMin || TierCaps.Values.Any(c => c < StatMin || c > StatMax) || !TierCaps.ContainsKey("manor") || !TierCaps.ContainsKey("barony"))
            {
                yield return "holdings needs statMin below statMax and manor and barony caps between them";
            }

            if (ReckoningGapDays < 1 || MaxBankedReckonings < 1 || StatBonusDivisor < 1)
            {
                yield return "holdings needs reckoningGapDays, maxBankedReckonings and statBonusDivisor of at least 1";
            }

            if (CourtMin < 1 || CourtMax < CourtMin)
            {
                yield return "holdings needs courtMin of at least 1 and courtMax at least courtMin";
            }

            if (StrainBands.Count == 0 || StrainBands[0].Min != 0)
            {
                yield return "the first Strain band must start at 0";
            }

            for (var i = 1; i < StrainBands.Count; i++)
            {
                if (StrainBands[i].Min <= StrainBands[i - 1].Min)
                {
                    yield return "Strain bands must be listed lowest first";
                }
            }

            if (StrainMax < 1 || StrainAfterCrisis < 0 || StrainAfterCrisis > StrainMax || StrainBands.Any(b => b.Min > StrainMax))
            {
                yield return "holdings needs strainMax above 0 and every band and strainAfterCrisis within it";
            }

            if (LordsShare < 0 || LordsShare > 1 || TitheShare < 0 || TitheShare > 1)
            {
                yield return "lordsShare and titheShare must be 0 to 1";
            }

            if (Wardship == null || Wardship.IncomeShare < 0 || Wardship.IncomeShare > 1)
            {
                yield return "holdings needs a wardship section with incomeShare 0 to 1";
            }

            if (Liens.MaxPlots < 0 || Liens.PlotsPerMissedPayment < 0 || Liens.ClerkAfterMissedPayments < 1 || Liens.ClerkSeat == null)
            {
                yield return "holdings needs liens with maxPlots, plotsPerMissedPayment, clerkAfterMissedPayments and clerkSeat";
            }

            foreach (var problem in Checks.Duplicates(ApprovalModifiers.Select(a => a.Word), "approval word"))
            {
                yield return problem;
            }

            if (!DcSteps.ContainsKey("standard"))
            {
                yield return "dcSteps needs a \"standard\" step";
            }
        }

        public IEnumerable<ContentReference> References()
        {
            foreach (var flag in new[] { CrisisFlag, ConfrontationFlag, BaronyStoryFlag, BaronyRecognitionFlag, Wardship?.RecoveryFlag }.Concat(RavensShadowFlags).Where(f => f != null))
            {
                yield return new ContentReference("holdings flags", flag, typeof(FlagData));
            }

            if (Liens?.ClerkSeat != null)
            {
                yield return new ContentReference("holdings.liens.clerkSeat", Liens.ClerkSeat, typeof(SeatData));
            }
        }
    }
}
