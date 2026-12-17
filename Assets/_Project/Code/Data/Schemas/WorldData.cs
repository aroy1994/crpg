using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>A trait (agile, fire, healing…): just a name and what it means.</summary>
    public sealed class TraitData : ContentItem
    {
    }

    /// <summary>A saint of the setting, used as a deity for divine characters.</summary>
    public sealed class SaintData : ContentItem
    {
        /// <summary>Who or what the saint watches over.</summary>
        public List<string> PatronOf { get; set; } = new List<string>();

        /// <summary>T-4: true when the saint's anathema forbids the Mark's bargains (a pact, or trading with a spirit for
        /// power): the saint's clerics see a warning on every Mark offer, and accepting one breaks anathema.</summary>
        public bool ForbidsMarkBargains { get; set; }

        /// <summary>Domain IDs (domain.protection...).</summary>
        public List<string> Domains { get; set; } = new List<string>();

        /// <summary>Cleric spells the saint adds to its clerics' spell list, each at a rank.</summary>
        public List<RankedSpellData> GrantedSpells { get; set; } = new List<RankedSpellData>();

        /// <summary>"heal", "harm" or "either".</summary>
        [JsonProperty(Required = Required.Always)]
        public string DivineFont { get; set; }

        /// <summary>"holy", "unholy", "none", or "holy-or-none" / "unholy-or-none" when followers choose.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Sanctification { get; set; }

        /// <summary>Skill statistic ID, e.g. "skill.athletics".</summary>
        [JsonProperty(Required = Required.Always)]
        public string DivineSkill { get; set; }

        /// <summary>Weapon item ID.</summary>
        [JsonProperty(Required = Required.Always)]
        public string FavoredWeapon { get; set; }

        [JsonProperty(Required = Required.Always)]
        public List<string> Edicts { get; set; }

        [JsonProperty(Required = Required.Always)]
        public List<string> Anathema { get; set; }

        /// <summary>True while edicts and anathema are still drafts awaiting the owner.</summary>
        public bool Draft { get; set; }

        private static readonly string[] Fonts = { "heal", "harm", "either" };
        private static readonly string[] Sanctifications = { "holy", "unholy", "none", "holy-or-none", "unholy-or-none" };

        public override IEnumerable<string> CheckFields()
        {
            if (System.Array.IndexOf(Fonts, DivineFont) < 0)
            {
                yield return $"divineFont \"{DivineFont}\" must be heal, harm or either";
            }

            if (System.Array.IndexOf(Sanctifications, Sanctification) < 0)
            {
                yield return $"unknown sanctification \"{Sanctification}\"";
            }

            if (!Known.IsSkill(DivineSkill))
            {
                yield return $"divineSkill \"{DivineSkill}\" is not a skill";
            }

            if (Edicts.Count == 0 || Anathema.Count == 0)
            {
                yield return "a saint needs at least one edict and one anathema";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            yield return new ContentReference("favoredWeapon", FavoredWeapon, typeof(WeaponData));
            foreach (var domain in Domains)
            {
                yield return new ContentReference("domains", domain, typeof(DomainData));
            }

            foreach (var spell in GrantedSpells)
            {
                yield return new ContentReference("grantedSpells", spell.Spell, typeof(SpellData));
            }
        }
    }

    public sealed class FactionData : ContentItem
    {
        /// <summary>Name used in notes; the full name when empty.</summary>
        public string ShortName { get; set; }

        /// <summary>Reputation before the player has done anything (−100 to +100).</summary>
        public int StartingReputation { get; set; }

        public List<string> Wants { get; set; } = new List<string>();

        /// <summary>Main leaning: "good", "neutral" or "evil", or "lawful" / "chaotic" when that's what defines them.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Leaning { get; set; }

        public List<string> Rivals { get; set; } = new List<string>();

        public List<string> Allies { get; set; } = new List<string>();

        public override IEnumerable<string> CheckFields()
        {
            if (!Known.GoodEvil.Contains(Leaning) && !Known.LawChaos.Contains(Leaning))
            {
                yield return $"leaning \"{Leaning}\" must be good, neutral, evil, lawful or chaotic";
            }

            if (StartingReputation < -100 || StartingReputation > 100)
            {
                yield return "startingReputation must be −100 to +100";
            }

            if (Rivals.Contains(Id) || Allies.Contains(Id))
            {
                yield return "a faction can't be its own rival or ally";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var rival in Rivals)
            {
                yield return new ContentReference("rivals", rival, typeof(FactionData));
            }

            foreach (var ally in Allies)
            {
                yield return new ContentReference("allies", ally, typeof(FactionData));
            }
        }
    }

    public sealed class CompanionData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public string AncestryId { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string ClassId { get; set; }

        public string FactionId { get; set; }

        /// <summary>Starting point on the Law/Chaos axis: "lawful", "neutral" or "chaotic".</summary>
        [JsonProperty(Required = Required.Always)]
        public string LawChaos { get; set; }

        /// <summary>Starting point on the Good/Evil axis: "good", "neutral" or "evil".</summary>
        [JsonProperty(Required = Required.Always)]
        public string GoodEvil { get; set; }

        public string Personality { get; set; }

        public string Backstory { get; set; }

        /// <summary>Kinds of player choices that raise approval (player standing, task 4-6, turns these into rules).</summary>
        public List<string> Approves { get; set; } = new List<string>();

        public List<string> Disapproves { get; set; } = new List<string>();

        /// <summary>Where the party meets them.</summary>
        public string JoinsAt { get; set; }

        public int StartingLevel { get; set; } = 1;

        /// <summary>Name used in notes ("Wren approves"); the full name when empty.</summary>
        public string ShortName { get; set; }

        /// <summary>Approval when they join (−100 to +100).</summary>
        public int ApprovalStart { get; set; }

        /// <summary>Overrides the standing settings' warning threshold for this companion.</summary>
        public int? WarningAt { get; set; }

        /// <summary>Overrides the standing settings' confrontation threshold for this companion.</summary>
        public int? ConfrontAt { get; set; }

        /// <summary>U-1: the move unlocked at Devoted (a feat ID; the feat says how often it can be used).</summary>
        public string DevotedAbilityId { get; set; }

        /// <summary>U-1: the Yarn node "Talk" opens for this companion while they're in the party (empty: no Talk).</summary>
        public string TalkNode { get; set; }

        /// <summary>DD-12: optional; how they do on a holding's council (added only in the release-2 pack's overrides).</summary>
        public SeatCandidateData SeatCandidate { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            if (!Known.LawChaos.Contains(LawChaos))
            {
                yield return $"lawChaos \"{LawChaos}\" must be lawful, neutral or chaotic";
            }

            if (!Known.GoodEvil.Contains(GoodEvil))
            {
                yield return $"goodEvil \"{GoodEvil}\" must be good, neutral or evil";
            }

            if (ApprovalStart < -100 || ApprovalStart > 100)
            {
                yield return "approvalStart must be −100 to +100";
            }

            if (StartingLevel < 1 || StartingLevel > 20)
            {
                yield return "startingLevel must be 1 to 20";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            yield return new ContentReference("ancestryId", AncestryId, typeof(AncestryData));
            yield return new ContentReference("classId", ClassId, typeof(ClassData));
            if (FactionId != null)
            {
                yield return new ContentReference("factionId", FactionId, typeof(FactionData));
            }

            foreach (var r in SeatCandidate?.References() ?? Enumerable.Empty<ContentReference>())
            {
                yield return r;
            }

            if (!string.IsNullOrEmpty(DevotedAbilityId))
            {
                yield return new ContentReference("devotedAbilityId", DevotedAbilityId, typeof(FeatData));
            }
        }
    }
}
