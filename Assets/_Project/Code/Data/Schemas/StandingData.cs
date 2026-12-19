using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// A person the player can win or lose standing with (Lady Thorne, Bishop Anselm...). Their standing is separate
    /// from their faction's: content changes both when a choice should touch both.
    /// </summary>
    public sealed class IndividualData : ContentItem
    {
        /// <summary>Name used in notes ("Lady Thorne disapproves"); the full name when empty.</summary>
        public string ShortName { get; set; }

        public string FactionId { get; set; }

        /// <summary>Standing before the player has done anything (−100 to +100).</summary>
        public int StartingStanding { get; set; }

        /// <summary>DD-12: optional; how they do on a holding's council (added only in the release-2 pack).</summary>
        public SeatCandidateData SeatCandidate { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            if (StartingStanding < -100 || StartingStanding > 100)
            {
                yield return "startingStanding must be −100 to +100";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            if (FactionId != null)
            {
                yield return new ContentReference("factionId", FactionId, typeof(FactionData));
            }

            foreach (var r in SeatCandidate?.References() ?? Enumerable.Empty<ContentReference>())
            {
                yield return r;
            }
        }
    }

    /// <summary>
    /// Tunable numbers for one game system, one section per file (settings.standing...), so the owner can change them
    /// without engine changes.
    /// </summary>
    public sealed class SettingsData : ContentItem
    {
        public StandingSettingsData Standing { get; set; }

        public SaveSettingsData Saves { get; set; }

        public HeroPointSettingsData HeroPoints { get; set; }

        public ExplorationSettingsData Exploration { get; set; }

        /// <summary>BB-1: the end screen's lines that depend on who got the proof, and its last card.</summary>
        public EndingSettingsData Ending { get; set; }

        /// <summary>BB-1: papers that turn up in the pack after a rest (the unsigned note).</summary>
        public RestNotesSettingsData RestNotes { get; set; }

        /// <summary>BB-2: "The Night Before": the raid on the evidence and the witnesses before the council.</summary>
        public NightBeforeSettingsData NightBefore { get; set; }

        /// <summary>DD-1: the names the player sees for each language (data IDs unchanged).</summary>
        public LanguageSettingsData Languages { get; set; }

        /// <summary>Batch 12 sections (looting, theft, weather, ambient life), kept in their own file.</summary>
        public WorldLifeSettingsData WorldLife { get; set; }

        /// <summary>FF-4: gathering, hunting, fishing, the tavern, the job board, shrines and the memorial.</summary>
        public ActivitySettingsData Activities { get; set; }

        /// <summary>DD-12: every number of the holdings engine (settings.holdings, in the release-2 pack).</summary>
        public HoldingsSettingsData Holdings { get; set; }

        /// <summary>FF-5: meals, beds, rain gear, shop hours and night locks (settings.comfort).</summary>
        public ComfortSettingsData Comfort { get; set; }

        /// <summary>FF-9: night hours, quiet music at night, the crowd's murmur and how far sound sits under talk (settings.soundscape).</summary>
        public SoundscapeSettingsData Soundscape { get; set; }

        /// <summary>FF-11: companions' days in the valley when not in the party (settings.companion-lives).</summary>
        public CompanionLivesSettingsData CompanionLives { get; set; }

        /// <summary>FF-12: the camp scene before a rest (settings.camp).</summary>
        public CampSettingsData Camp { get; set; }

        /// <summary>FF-16: weather and things in a fight.</summary>
        public CombatWorldSettingsData CombatWorld { get; set; }

        /// <summary>GG-0 to GG-4: what watchers see and hear, and sneaking (settings.stealth).</summary>
        public StealthSettingsData Stealth { get; set; }

        /// <summary>GG-5 to GG-7: prices, stock, haggling, costs of living and the bank (settings.economy).</summary>
        public EconomySettingsData Economy { get; set; }

        /// <summary>HH-7: firearms and the gunslinger, off until the firearms lore is approved (settings.firearms).</summary>
        public FirearmsSettingsData Firearms { get; set; }

        /// <summary>Every section, so the "exactly one" rule doesn't need a new term for each section added.</summary>
        private object[] Sections => new object[] { Standing, Saves, HeroPoints, Exploration, Ending, RestNotes, NightBefore, Languages, WorldLife, Holdings, Activities, Comfort, Soundscape, CompanionLives, Camp, CombatWorld, Stealth, Economy, Firearms };

        public override IEnumerable<string> CheckFields()
        {
            if (Sections.Count(s => s != null) != 1)
            {
                yield return "a settings file needs exactly one section (standing, saves, heroPoints, exploration, ending, restNotes, nightBefore, languages, worldLife, holdings, activities, comfort, soundscape, companionLives, camp, combatWorld, stealth, economy or firearms)";
            }

            foreach (var problem in Languages?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in Activities?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in Soundscape?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in CompanionLives?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in Stealth?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in Economy?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in CombatWorld?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in Camp?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in Comfort?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in WorldLife?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in Holdings?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in (Ending?.Check() ?? Enumerable.Empty<string>()).Concat(RestNotes?.Check() ?? Enumerable.Empty<string>()).Concat(NightBefore?.Check() ?? Enumerable.Empty<string>()))
            {
                yield return problem;
            }

            if (Exploration != null && Exploration.Locks.Any(l => l.Dc <= 0 || l.Successes < 1))
            {
                yield return "every exploration lock grade needs a dc above 0 and at least 1 success";
            }

            if (HeroPoints != null && (HeroPoints.Max < 1 || HeroPoints.Starting < 0 || HeroPoints.Starting > HeroPoints.Max || HeroPoints.AfterRest < 0 || HeroPoints.AfterRest > HeroPoints.Max || HeroPoints.Milestone < 0))
            {
                yield return "heroPoints needs max of at least 1, and starting and afterRest between 0 and max";
            }

            if (Saves != null && (Saves.AutosaveSlots < 1 || Saves.AutosaveMinSeconds < 0))
            {
                yield return "saves needs at least one autosave slot and a minimum gap of 0 seconds or more";
            }

            foreach (var problem in Standing?.Check() ?? Enumerable.Empty<string>())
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

            foreach (var patron in Ending?.Patrons.Where(p => p?.ProofFlag != null) ?? Enumerable.Empty<EndingPatronData>())
            {
                yield return new ContentReference("ending.patrons.proofFlag", patron.ProofFlag, typeof(FlagData));
            }

            if (Ending?.LastCard != null)
            {
                yield return new ContentReference("ending.lastCard", Ending.LastCard, typeof(ReadableData));
            }

            foreach (var area in Camp?.Places.SelectMany(c => c.AreaIds) ?? Enumerable.Empty<string>())
            {
                yield return new ContentReference("camp.places", area, typeof(AreaData));
            }

            foreach (var life in CompanionLives?.Companions ?? new List<CompanionLifeData>())
            {
                yield return new ContentReference("companionLives.companion", life.Companion, typeof(CompanionData));
                foreach (var flag in life.Hides.SelectMany(h => h.WhenFlags.Concat(h.UnlessFlags)))
                {
                    yield return new ContentReference("companionLives.hides", flag, typeof(FlagData));
                }
            }

            if (!string.IsNullOrEmpty(Soundscape?.CrowdCue))
            {
                yield return new ContentReference("soundscape.crowdCue", Soundscape.CrowdCue, typeof(AudioCueData));
            }

            // QB-9: the walker profiles name ancestries, and the leaf-litter rule names areas.
            foreach (var size in Soundscape?.Footsteps?.Sizes ?? Enumerable.Empty<WalkerSizeData>())
            {
                yield return new ContentReference("soundscape.footsteps.sizes", size.Ancestry, typeof(AncestryData));
            }

            foreach (var area in Soundscape?.Footsteps?.AreaGrass?.Keys ?? Enumerable.Empty<string>())
            {
                yield return new ContentReference("soundscape.footsteps.areaGrass", area, typeof(AreaData));
            }

            foreach (var r in NightBefore?.References() ?? Enumerable.Empty<ContentReference>())
            {
                yield return r;
            }

            foreach (var r in Holdings?.References() ?? Enumerable.Empty<ContentReference>())
            {
                yield return r;
            }

            foreach (var note in RestNotes?.Notes.Where(n => n != null) ?? Enumerable.Empty<RestNoteData>())
            {
                if (note.Readable != null)
                {
                    yield return new ContentReference("restNotes.readable", note.Readable, typeof(ReadableData));
                }

                if (note.Item != null)
                {
                    yield return new ContentReference("restNotes.item", note.Item, typeof(ItemData));
                }

                if (note.OnceFlag != null)
                {
                    yield return new ContentReference("restNotes.onceFlag", note.OnceFlag, typeof(FlagData));
                }

                foreach (var flag in note.RequiresFlags)
                {
                    yield return new ContentReference("restNotes.requiresFlags", flag, typeof(FlagData));
                }

                foreach (var area in note.Areas)
                {
                    yield return new ContentReference("restNotes.areas", area, typeof(AreaData));
                }
            }
        }
    }

    /// <summary>Hero point numbers (task 4-9). Defaults are the Player Core rules and the PM's choices.</summary>
    public sealed class HeroPointSettingsData
    {
        /// <summary>Most a character can hold (Player Core: 3).</summary>
        public int Max { get; set; } = 3;

        /// <summary>What each character starts a new game with (or joins the party with).</summary>
        public int Starting { get; set; } = 1;

        /// <summary>After a full rest, anyone below this goes up to it.</summary>
        public int AfterRest { get; set; } = 1;

        /// <summary>Given to every party member at a story milestone (the Yarn command and quest rewards).</summary>
        public int Milestone { get; set; } = 1;
    }

    /// <summary>Save system numbers (system doc 4-4, SV-2 and SV-3).</summary>
    public sealed class SaveSettingsData
    {
        /// <summary>Rotating autosave files.</summary>
        public int AutosaveSlots { get; set; } = 3;

        /// <summary>An autosave is skipped if the last one was this recent (seconds).</summary>
        public double AutosaveMinSeconds { get; set; } = 30;
    }

    /// <summary>Player standing numbers (system doc 4-6, S-1 to S-8).</summary>
    public sealed class StandingSettingsData
    {
        /// <summary>A morality axis reads Good / Lawful at this or above, and Evil / Chaotic at minus this or below (S-1).</summary>
        public int MoralityThreshold { get; set; } = 30;

        /// <summary>Score bands for the words, highest first; a score gets the first band whose minimum it reaches (S-2).</summary>
        public List<StandingWordData> Words { get; set; } = new List<StandingWordData>();

        /// <summary>A rival's change is the faction's change times this, rounded toward zero, and negated (S-3).</summary>
        public double RivalRatio { get; set; } = 0.5;

        /// <summary>Mark stages, lowest first; a score is in the last stage whose minimum it reaches (S-5).</summary>
        public List<MarkStageData> MarkStages { get; set; } = new List<MarkStageData>();

        /// <summary>Named Mark changes (favor, gift, rite), so scripts don't repeat numbers.</summary>
        public Dictionary<string, int> MarkAmounts { get; set; } = new Dictionary<string, int>();

        /// <summary>Approval change when the player's morality label moves toward or away from a companion's values (S-8).</summary>
        public int DriftAmount { get; set; } = 5;

        /// <summary>M5: the inquisitor's suspicion stages (Unaware, Curious, Suspicious, Hunting) by minimum value.</summary>
        public List<MarkStageData> SuspicionStages { get; set; } = new List<MarkStageData>();

        /// <summary>M5: how much suspicion rises for each day in town with the Mark visible.</summary>
        public int SuspicionPerDay { get; set; } = 2;

        /// <summary>Defaults each companion can override (S-6, S-7).</summary>
        public CompanionStandingData Companion { get; set; } = new CompanionStandingData();

        public IEnumerable<string> Check()
        {
            if (Words.Count == 0)
            {
                yield return "standing needs words";
            }

            for (var i = 1; i < Words.Count; i++)
            {
                if (Words[i].Min >= Words[i - 1].Min)
                {
                    yield return "standing words must be listed highest first";
                }
            }

            if (Words.Count > 0 && Words[Words.Count - 1].Min > -100)
            {
                yield return "the last standing word must start at −100";
            }

            if (MarkStages.Count == 0 || MarkStages[0].Min != 0)
            {
                yield return "the first Mark stage must start at 0";
            }

            for (var i = 1; i < MarkStages.Count; i++)
            {
                if (MarkStages[i].Min <= MarkStages[i - 1].Min)
                {
                    yield return "Mark stages must be listed lowest first";
                }
            }

            if (MoralityThreshold <= 0 || MoralityThreshold > 100)
            {
                yield return "moralityThreshold must be 1 to 100";
            }

            if (RivalRatio < 0 || RivalRatio > 1)
            {
                yield return "rivalRatio must be 0 to 1";
            }
        }
    }

    public sealed class StandingWordData
    {
        public int Min { get; set; }

        /// <summary>Word for factions and individuals.</summary>
        public string Reputation { get; set; }

        /// <summary>Word for companion approval.</summary>
        public string Approval { get; set; }
    }

    public sealed class MarkStageData
    {
        /// <summary>Stage ID content checks (mark-stage.spreading...).</summary>
        public string Id { get; set; }

        public int Min { get; set; }

        /// <summary>
        /// Where the Mark shows at this stage, so worn items must cover all of these to hide it (B-7): "hands" (hand
        /// and wrist) and, once it has spread up the arm, "neck". Empty: nothing shows.
        /// </summary>
        public List<string> MustCover { get; set; } = new List<string>();
    }

    public sealed class CompanionStandingData
    {
        /// <summary>Approval at or below this raises a warning (once per drop).</summary>
        public int WarningAt { get; set; } = -30;

        /// <summary>Approval at or below this raises a confrontation (once per drop).</summary>
        public int ConfrontAt { get; set; } = -60;

        /// <summary>Approval at or above this gives the loyalty bonus while in the party.</summary>
        public int LoyalAt { get; set; } = 30;

        /// <summary>Approval at or above this unlocks the companion's devoted ability.</summary>
        public int DevotedAt { get; set; } = 60;

        /// <summary>Status bonus to initiative and Will saves while Loyal.</summary>
        public int LoyaltyBonus { get; set; } = 1;
    }
    /// <summary>HH-7: whether firearms content (trait.firearms-gated: guns, rounds, the gunslinger) can be picked or found.</summary>
    public sealed class FirearmsSettingsData
    {
        public bool Enabled { get; set; }
    }
}
