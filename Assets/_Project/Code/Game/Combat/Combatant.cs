using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Movement;
using Crpg.Rules.Checks;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;

namespace Crpg.Game.Combat
{
    public enum CombatSide
    {
        Party,
        Enemies,

        /// <summary>B-1: creatures fighting beside the party on their own AI turns (not party members, no XP).</summary>
        Allies,

        /// <summary>B-1: creatures that stay out of fights (an encounter's onlookers).</summary>
        Neutral,
    }

    /// <summary>
    /// One creature in a fight: its engine creature, side, gear and per-fight state. Positions are in feet on the
    /// ground plane; the Unity side converts from world units.
    /// </summary>
    public sealed class Combatant
    {
        public Combatant(string id, Creature creature, CombatSide side, IEnumerable<CombatWeapon> weapons, int order = 0)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Creature = creature ?? throw new ArgumentNullException(nameof(creature));
            Side = side;
            Weapons = (weapons ?? Enumerable.Empty<CombatWeapon>()).ToList();
            Order = order;
        }

        public string Id { get; }

        /// <summary>
        /// Z-2 (R5-12): the one short name shown everywhere (turn-order tile, log, tooltips); numbered when several of
        /// one creature fight ("Tunnel Rat 1"). See <see cref="TurnOrderNames.Display"/>.
        /// </summary>
        public string DisplayName { get; set; }

        public string Name => DisplayName ?? Creature.Name;

        /// <summary>X-5 (W-3): "Brood-mother", not "the brood-mother": a tile's name stands alone, so it starts with a capital.</summary>
        public string TileName => Crpg.Game.Text.Sentences.Label(Name);

        /// <summary>Z-2 (R5-12): "Elite" or "Weak" for an adjusted creature, shown as a small tag beside the name; null for none.</summary>
        public string AdjustmentTag { get; set; }

        public Creature Creature { get; }

        public CombatSide Side { get; }

        public IReadOnlyList<CombatWeapon> Weapons { get; }

        /// <summary>Stable order within a side (party slot, enemy number): the last initiative tie-breaker.</summary>
        public int Order { get; }

        private int _shieldBonus;

        /// <summary>
        /// Circumstance bonus to AC from Raise a Shield; 0 without a shield or with a broken one. Set directly only for
        /// creatures without a <see cref="Shield"/>.
        /// </summary>
        public int ShieldBonus
        {
            get => Shield != null ? (Shield.IsBroken ? 0 : Shield.AcBonus) : _shieldBonus;
            set => _shieldBonus = value;
        }

        /// <summary>The shield carried, with its Hardness and HP for Shield Block; null if none.</summary>
        public CombatShield Shield { get; set; }

        /// <summary>Class feature IDs (Reactive Strike is a fighter feature, not a feat).</summary>
        public ISet<string> Features { get; } = new HashSet<string>();

        /// <summary>Reactions the player has switched off for this character (by reaction ID).</summary>
        public ISet<string> DisabledReactions { get; set; } = new HashSet<string>();

        /// <summary>Short-lived effects on this combatant (off-guard to someone, a parry bonus...).</summary>
        public List<CombatEffect> Effects { get; } = new List<CombatEffect>();

        /// <summary>The stance this combatant is in (a feat ID such as Point Blank Stance), or null. Lasts the fight.</summary>
        public string Stance { get; set; }

        /// <summary>
        /// IDs of the weapons in hand; the others are carried (there's no draw action yet, so they can still Strike).
        /// Null when unknown (monsters): hand requirements are then taken as met.
        /// </summary>
        public IList<string> HeldWeaponIds { get; set; }

        /// <summary>Weapons in hand (all of them when that's unknown).</summary>
        public IEnumerable<CombatWeapon> HeldWeapons => HeldWeaponIds == null ? Weapons : Weapons.Where(w => HeldWeaponIds.Contains(w.Id));

        /// <summary>Hands taken by held weapons and a shield (a shield counts as held whenever there is one).</summary>
        public int HandsInUse => HeldWeaponIds == null ? 0 : HeldWeapons.Sum(w => w.Hands) + (Shield != null ? 1 : 0);

        public bool HasFreeHand => HandsInUse < 2;

        /// <summary>Elixirs working on this combatant (a party member's own, shared, so they outlast the fight).</summary>
        public Characters.TimedBuffs Buffs { get; set; }

        /// <summary>
        /// Whether shots use up ammunition from the pack. On for party members; creature stat blocks and test builds
        /// are assumed to carry what they need.
        /// </summary>
        public bool TracksAmmunition { get; set; }

        /// <summary>Consumables at hand in this fight (potions, elixirs, bombs).</summary>
        public CombatPack Pack { get; set; } = new CombatPack();

        /// <summary>Healers whose Battle Medicine this one has had today (immune to it for a day).</summary>
        public ISet<string> BattleMedicineFrom { get; } = new HashSet<string>();

        /// <summary>Combatants whose Demoralize this one has already faced (it's immune to them for the fight).</summary>
        public ISet<string> DemoralizedBy { get; } = new HashSet<string>();

        /// <summary>Who has tried Recall Knowledge on this creature this fight.</summary>
        public ISet<string> RecalledBy { get; } = new HashSet<string>();

        /// <summary>Who has used Combat Assessment on this creature this fight.</summary>
        public ISet<string> AssessedBy { get; } = new HashSet<string>();

        /// <summary>What the party believes about this creature from Recall Knowledge (a critical failure adds a false fact).</summary>
        public IList<string> KnownFacts { get; } = new List<string>();

        /// <summary>Skills picked for feats with a choice, by feat ID (Assurance's skills).</summary>
        public IDictionary<string, List<string>> FeatChoices { get; } = new Dictionary<string, List<string>>();

        /// <summary>Once-a-day abilities already used today (shared with the party member, so it lasts past the fight).</summary>
        public ISet<string> DailyUses { get; set; } = new HashSet<string>();

        /// <summary>U-1: once-a-fight abilities already used in this fight (a combatant lasts one fight).</summary>
        public ISet<string> FightUses { get; } = new HashSet<string>();

        /// <summary>HH-1: once-a-turn abilities already used this turn (cleared when its turn begins).</summary>
        public ISet<string> TurnUses { get; } = new HashSet<string>();

        /// <summary>HH-4: the character's subclasses (a swashbuckler's style, an alchemist's research field).</summary>
        public ISet<string> SubclassIds { get; } = new HashSet<string>();

        /// <summary>HH-4: the swashbuckler's panache, and the round after which it lapses (from a failed bravado), if any.</summary>
        public bool Panache { get; set; }

        public int? PanacheEndsAfterRound { get; set; }

        /// <summary>HH-4: the investigator's stratagem: the foe, the d20 already rolled (0 once used) and the round.</summary>
        public Combatant StratagemTarget { get; set; }

        /// <summary>HH-5: the thaumaturge's personal antithesis (Exploit Vulnerability), for the fight.</summary>
        public Combatant AntithesisTarget { get; set; }

        public int StratagemRoll { get; set; }

        public int StratagemRound { get; set; } = -1;

        /// <summary>HH-1 (G5): reactions from feat and feature data.</summary>
        public List<Reactions.IReaction> DataReactions { get; } = new List<Reactions.IReaction>();

        /// <summary>HH-1 (G2): counted resources by ID: how many uses, and whether they come back each day or each fight.</summary>
        public Dictionary<string, int> ResourceMax { get; } = new Dictionary<string, int>();

        public Dictionary<string, string> ResourceRefill { get; } = new Dictionary<string, string>();

        /// <summary>HH-1: this turn's Strikes (weapon and target), for the sweep trait.</summary>
        public List<(string WeaponId, Combatant Target)> TurnStrikes { get; } = new List<(string, Combatant)>();

        /// <summary>HH-1: the round each feat or feature state last ended, for actions that can't be used again at once.</summary>
        public IDictionary<string, int> StateEndedRound { get; } = new Dictionary<string, int>();

        /// <summary>HH-1: actions whose rules are in feat or feature data (stances, rage-like states).</summary>
        public List<Actions.FeatDataStateAction> StateActions { get; } = new List<Actions.FeatDataStateAction>();

        /// <summary>Sneak attack dice against off-guard targets, or null.</summary>
        public DiceExpression PrecisionDiceVsOffGuard { get; set; }

        public bool HasHealersToolkit { get; set; }

        /// <summary>This combatant's spellcasting (a party member's own, shared, so slots spent stay spent); null if none.</summary>
        public Crpg.Game.Spells.Spellcaster Caster { get; set; }

        /// <summary>Sustained spells this combatant has going (each needs a Sustain action every turn).</summary>
        public List<Spells.ActiveSpell> ActiveSpells { get; } = new List<Spells.ActiveSpell>();

        public ISet<string> Feats { get; } = new HashSet<string>();

        /// <summary>BB-7: rules its feats add to its castings of certain spells (Healing Hands, Sap Life, Panic the Dead).</summary>
        public List<Crpg.Data.FeatSpellRuleData> SpellRules { get; } = new List<Crpg.Data.FeatSpellRuleData>();

        /// <summary>BB-7: the Strikes its feats add to the action bar (Combat Grab, Brutish Shove), by feat.</summary>
        public List<Crpg.Data.FeatData> StrikeFeats { get; } = new List<Crpg.Data.FeatData>();

        /// <summary>A-3: ways this creature ignores difficult terrain (feats, heritage, worn items, its stat block).</summary>
        public List<Crpg.Data.TerrainIgnoreData> TerrainIgnores { get; } = new List<Crpg.Data.TerrainIgnoreData>();

        /// <summary>A-4: rules from feats for saves against effects with certain traits (Forlorn, Unwavering Mien).</summary>
        public List<Crpg.Data.SaveRuleData> SaveRules { get; } = new List<Crpg.Data.SaveRuleData>();

        /// <summary>How it sees in the dark (darkvision sees through magical darkness).</summary>
        public Exploration.Vision Vision { get; set; }

        /// <summary>No physical form (ghosts): no Grapple, Shove or Trip against it, or by it against the corporeal.</summary>
        public bool IsIncorporeal => StatBlock != null && StatBlock.Traits.Contains(IncorporealTrait);

        public const string IncorporealTrait = "trait.incorporeal";

        /// <summary>The stat block a creature came from (null for party members).</summary>
        public CreatureData StatBlock { get; set; }

        /// <summary>A stat-block creature's abilities in play: auras, active abilities, spells, uses left (null for party members).</summary>
        public CreatureAbilities Abilities { get; set; }

        public GroundPoint Position { get; set; }

        public CheckResult InitiativeRoll { get; internal set; }

        public int Initiative => InitiativeRoll?.Total ?? 0;

        /// <summary>The statistic rolled for initiative instead of Perception (Avoid Notice: Stealth), or null.</summary>
        public string InitiativeStatistic { get; set; }

        /// <summary>Extra modifiers to the initiative roll (Scout's +1, Follow the Expert).</summary>
        public System.Collections.Generic.List<Crpg.Rules.Modifiers.Modifier> InitiativeModifiers { get; } = new System.Collections.Generic.List<Crpg.Rules.Modifiers.Modifier>();

        public bool ShieldRaised { get; set; }

        public bool TakingCover { get; internal set; }

        /// <summary>H-9: the enemy brain may use Take Cover for it (its encounter's data can say no).</summary>
        public bool TakesCover { get; set; } = true;

        /// <summary>A flourish action was used this turn (only one per turn).</summary>
        public bool UsedFlourish { get; internal set; }

        /// <summary>Critically failed an Escape this turn: no more tries until the next turn.</summary>
        public bool EscapeFumbled { get; internal set; }

        /// <summary>A free Stride the last action granted (Shove's follow-up, Escape's 5 feet); gone once anything else is done.</summary>
        public Actions.FreeStride PendingStride { get; internal set; }

        /// <summary>A player character's hero points (shared with its party member); null for creatures.</summary>
        public Party.HeroPoints HeroPoints { get; set; }

        /// <summary>The level an enemy counts as for XP when it differs from its stat block (the difficulty setting changes the one, not the other).</summary>
        public int? ExperienceLevel { get; set; }

        /// <summary>Has decided to run (enemy morale); escapes at the end of its turn.</summary>
        public bool IsFleeing { get; internal set; }

        /// <summary>A-3: Delaying: out of the initiative order (no reactions) until it returns or a round goes by.</summary>
        public bool IsDelaying { get; internal set; }

        public bool HasFled { get; internal set; }

        /// <summary>
        /// BB-2: the story needs this creature alive (Captain Harrow on the night before the council): damage that
        /// would drop it to 0 Hit Points drives it off instead. It leaves the fight with 1 Hit Point, and counts as beaten.
        /// </summary>
        public bool EscapesDeath
        {
            get => Creature.NeverKilledOutright;
            set => Creature.NeverKilledOutright = value;
        }

        /// <summary>Gone from the fight for good: dead or fled.</summary>
        public bool IsRemoved => Creature.IsDead || HasFled || IsBanished;

        /// <summary>HH-3: the ranger's hunted prey (null for none).</summary>
        public Combatant Prey { get; set; }

        /// <summary>HH-3: the ranger's hunter's edge subclass ID (null for none).</summary>
        public string HuntersEdge { get; set; }

        /// <summary>HH-3: the round the precision edge last added its dice.</summary>
        public int PreyPrecisionRound { get; set; } = -1;

        /// <summary>HH-1 (G3): the hero's animal companion type, brought into each fight (null for none).</summary>
        public string CompanionTypeId { get; set; }

        /// <summary>The name the player gave the companion (null: the type's name).</summary>
        public string CompanionName { get; set; }

        /// <summary>For an animal companion: its master.</summary>
        public Combatant CompanionOf { get; set; }

        /// <summary>The creature whose spell summoned this one (null for everyone else).</summary>
        public Combatant SummonedBy { get; set; }

        /// <summary>The effect on the summoner that keeps this creature here.</summary>
        public CombatEffect SummonHolder { get; set; }

        /// <summary>A summoned creature sent away (its spell ended, or it dropped).</summary>
        public bool IsBanished { get; set; }

        /// <summary>Able to take part: not removed, conscious and not stunned out of acting.</summary>
        public bool CanFight => !HasFled && Creature.CanAct;

        /// <summary>
        /// Q-8 (owner, 2026-12-19): still a threat, so the fight goes on. A creature that is only asleep, stunned or
        /// paralysed is still in it; one at 0 Hit Points, fled or gone is out. (Nobody surrenders yet; when someone
        /// can, that belongs here too.)
        /// </summary>
        public bool InTheFight => !IsRemoved && Creature.HitPoints > 0;

        public bool IsDying => !Creature.IsDead && Creature.IsDying;

        public CombatWeapon MeleeWeapon => Weapons.FirstOrDefault(w => !w.IsRanged);

        public CombatWeapon RangedWeapon => Weapons.FirstOrDefault(w => w.IsRanged);

        public float HitPointFraction => Creature.MaxHitPoints == 0 ? 0f : (float)Creature.HitPoints / Creature.MaxHitPoints;

        /// <summary>Clears per-fight state (raised shield, cover, flourish, initiative, loaded weapons) before a new fight.</summary>
        public void PrepareForNewFight()
        {
            ShieldRaised = false;
            TakingCover = false;
            UsedFlourish = false;
            TurnUses.Clear();
            TurnStrikes.Clear();
            Prey = null;
            Panache = false;
            PanacheEndsAfterRound = null;
            StratagemTarget = null;
            AntithesisTarget = null;
            StratagemRoll = 0;
            StratagemRound = -1;
            PreyPrecisionRound = -1;
            StateEndedRound.Clear();
            EscapeFumbled = false;
            PendingStride = null;
            InitiativeRoll = null;
            DemoralizedBy.Clear();
            RecalledBy.Clear();
            AssessedBy.Clear();
            KnownFacts.Clear();
            foreach (var effect in Effects.ToList())
            {
                CombatEffects.Remove(this, effect);
            }

            ActiveSpells.Clear();
            Creature.StatusSpeedPenalty = 0;
            Stance = null;
            foreach (var weapon in Weapons)
            {
                weapon.Loaded = true;
            }
        }

        /// <summary>Which team the combatant fights for: allies fight for the party's.</summary>
        public CombatSide Team => TeamOf(Side);

        public static CombatSide TeamOf(CombatSide side) => side == CombatSide.Allies ? CombatSide.Party : side;

        /// <summary>True for player-controlled characters (party members, not allies or enemies).</summary>
        public bool IsPlayerControlled => Side == CombatSide.Party;

        public bool IsFoeOf(Combatant other) => other != null && other.Team != Team;

        public bool IsOnTeamOf(Combatant other) => other != null && other.Team == Team;

        public override string ToString() => Name;
    }
}
