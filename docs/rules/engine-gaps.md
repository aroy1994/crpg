# Engine gaps for Batch 15 (HH-1)

An audit of what the engine already does for class mechanics, what the new classes need, and the order the gaps are built in. Paths are under `Assets/_Project/Code/`.

## What exists
- **Class data** (`Data/Schemas/ClassData.cs`):
  - progression by level: proficiencies, features, feat slots, boosts and skill increases;
  - subclasses (`SubclassData`);
  - prepared and spontaneous casting in any of the four traditions, with repertoires, signature spells, font and curriculum slots, and spellbooks;
  - focus spells and the focus pool (`Rules/Spells/FocusPool.cs`).
- **Feat effects as data** (`Data/FeatEffects.cs`): passive modifiers, proficiencies, HP, speed and the like. Strike feats with riders (`FeatDataStrikeAction`: press, grab, shove or off-guard on a hit).
- **Everything else is C# per feat ID**:
  - action feats (`Game/Combat/Actions/CombatActions.cs` `FeatActionsFor`);
  - reactions (`Game/Combat/Reactions/CombatReactions.cs`, a fixed table);
  - Bravery and Sorcerous Potency.
- **Temporary combat states:** `CombatEffect` (bonuses, conditions, speed, fortune, resistance, zones), with durations to the end of the turn, for some rounds, to the next turn, or sustained. Spells reach it from data; feats can't.
- **One stance per fight** (`Combatant.Stance`, only Point Blank Stance) and one once-per-turn flag (`UsedFlourish`).
- **Daily uses:** yes/no sets (`DailyUses`, `FightUses`), cleared on rest.
- **Summons:** allied and AI-run (`Game/Combat/Ai/Minions.cs`). There are no player-controlled extra creatures.
- **Senses and size:** vision from the ancestry or heritage feeds sneaking and light. Size sets space and the limits on maneuvers. Player weapons all have 5-ft reach.
- **Weapons:**
  - built: range, reload, ammunition, deadly, agile, finesse, hands, nonlethal, volley, and the trip, grapple and shove traits;
  - missing: fatal, forceful, sweep, backstabber, two-hand, versatile, propulsive, thrown (in rules), misfire, kickback, concussive, scatter, capacity.
- **Built vs unbuilt:** `NeedsEngineSupport` on feats and spells hides what isn't built.

## Gaps, by the classes that need them

| # | Gap | Needed by | Stage | Plan |
|---|---|---|---|---|
| G1 | **Feats that grant states**: an action feat (or feature) that puts a `CombatEffect` or condition on its user or a target for a duration, set in data. This includes stances (one at a time, ended by another) and once-per-turn states | barbarian rage, swashbuckler panache, monk stances and Flurry, ranger Hunt Prey, champion, investigator Devise a Stratagem, commander tactics | 2–4 | `FeatActionData` in feat or feature data: actions, traits, target (self, ally, foe), effects (the `CombatEffect` kinds), conditions, duration, stance and once-per-turn flags. Run by one generic `FeatDataAction`. |
| G2 | **Counted resources**: uses per day or per fight with a number (versatile vials, reagents, Lay on Hands-style pools), refilled on rest or at the start of a fight | alchemist, champion, investigator, thaumaturge | 3 | `ResourcePool` (id, max by level, refill on rest / fight / turn) on `PartyMember` and `Combatant`, saved additively. Feat actions spend from it. |
| G3 | **Player-controlled companions**: an animal companion, familiar or eidolon that fights on the party's side, controlled by the player. Command an Animal (one action gives it two). Familiars with abilities chosen daily. The eidolon shares HP and acts with its summoner | druid (animal order), ranger, witch (familiar), wizard (familiar thesis), summoner | 2 | A `Companion` party slot owned by a member: its own stat block grown by level from data (`CompanionData`: type, size, attacks, support benefit). In a fight it takes turns only when commanded (or acts on its own when the master can't). Familiars stay out of fights and give their abilities. The eidolon is a companion with a shared HP pool and shared actions. |
| G4 | **Battle forms**: swap a creature's AC, attacks, Speed and size for a form's while it lasts; it can't cast; it ends on demand | druid (Untamed Form), spells (animal form and others) | 2 | `FormData` (AC, attacks, temp HP, speeds, size, senses) applied by a `CombatEffect` kind `Form`. The creature's own stats come back when it ends. |
| G5 | **Reactions from data**: a feat that gives a reaction with a trigger (from the existing `ReactionTrigger` kinds) and an effect (a strike, a damage reduction, a bonus, a step) | champion (Retributive Strike and its kin), guardian, monk, swashbuckler (Opportune Riposte), bard (Counter Performance) | 2–4 | `FeatReactionData` (trigger, range, requirement, effect). One `DataReaction` class added to the reaction table for each feat that has it. |
| G6 | **Weapon traits**: fatal, forceful, sweep, backstabber, two-hand, versatile, propulsive, thrown (rules) | every martial class, mostly the new ones | 2 | In `CombatWeapon` and `StrikeAction`, checked on AoN. |
| G7 | **Firearms**: misfire, kickback, concussive, scatter, capacity, reload with the Gunslinger's ways; all behind `settings.firearms` | gunslinger, inventor | 4 (HH-7) | Built with HH-7. |
| G8 | **Kineticist impulses**: actions with the impulse trait, the gate and overflow (an impulse with overflow closes the aura until it's reopened), impulse DC from Con | kineticist | 4 | A small `KineticGate` state plus G1 actions with an impulse attack and save. |
| G9 | **Thaumaturge implements**: Exploit Vulnerability (a check against a foe's weakness), implement benefits | thaumaturge | 4 | G1 plus a target mark. |
| G10 | **Psychic amps and unleash**; **magus Spellstrike and Arcane Cascade**; **commander tactics** with folio and Drilled Reactions; **exemplar ikons** and their transcendence; **animist apparitions** with dual casting; **inventor overdrive and innovation** | one class each | 4 | One at a time in HH-5's order, each on G1. |
| G11 | **Flexible slots and other casting**: the bard and witch use the existing types. The animist needs prepared plus apparition repertoire; the psychic needs spontaneous with amps; the summoner has a few slots that grow | animist, psychic, summoner | 4 | Extend `SpellcastingData` as each class is built. |
| G12 | **Hard-coded class checks**: `CharacterDraft.IsCleric` (the saint picker), the cleric shrine blessing, the cleric anathema note and the four quick-start IDs | champion and oracle (saints), any divine class | 3 | `ClassData.ChoosesSaint` and `ClassData.Anathema` in data, replacing the ID checks. |
| G13 | **Reach from weapons**: player weapons with the reach trait get 10 ft | every class with polearms, druid forms | 2 | `CombatWeapon.From` reads `trait.reach`. |

## Built in HH-1 (for stage 2)
- **G1, feat and feature states (done).** A feat or class feature can carry `actionRules` (FeatActionData): self, ally or foe target with a range; a stance; a duration (end of turn, start of next turn, rounds, a minute, the fight); once a turn or once a fight; a cooldown; states it needs first; conditions that block it; status, circumstance or untyped bonuses; conditions it gives; temporary HP (fixed, per level, plus an attribute); and extra Strike damage (melee only if asked). The engine builds a `FeatDataStateAction` for each and puts it on the action bar. A new stance ends the old one. This covers Rage, the monk and other stances, Hunt Prey-style marks, Panache-style states and most one-turn boosts. Tests: FeatStateActionTests (levels 1 and 20).
- **G6, weapon traits (done for Player Core melee and ranged).** Fatal (critical dice become the fatal size plus one extra die), forceful (+dice count on the second attack, double after), sweep (+1 after attacking another target with the same weapon this turn), backstabber (+1 precision vs off-guard, +2 on a +3 weapon), propulsive (half positive Strength, full negative). Deadly was already built. Two-hand, versatile and thrown are still to do (they need a grip or damage-type choice in the UI). Tests: WeaponTraitTests.
- **G13, reach (done).** A weapon with the reach trait attacks foes up to 10 feet away. Tests: WeaponTraitTests.
- **For HH-2:** heritages can now set HP, Speed, size and a swim Speed (recorded for later water areas), and a skill-choice feat can limit its options (Lizardfolk Lore: Nature or Occultism).
- **G12, class checks (done).** `choosesSaint` on the class data now drives the saint step in creation, the saint's anathema (the Mark's bargains), shrine blessings and dialogue, instead of the cleric's ID. Bravery and sorcerous potency already key on feature IDs, which any class can share. The Quick Start list stays a list of builds. Tests: ClassFlagTests.
- **G3, animal companions (done for young companions).** Fourteen Player Core companion types are data (AnimalCompanions/), picked through a feat choice of kind `animalCompanion` (feat.animal-companion, for druids of the animal order and rangers). The engine builds the young companion's stat block at the master's level (trained = level + 2 in Perception, saves, unarmed attacks and unarmored defense; HP = type HP + (6 + Con) per level), brings it into each fight beside its master on the party's side, and gives the master Command an Animal (1 action, once a turn): the companion takes 2 actions chosen by the companion AI. It has the minion trait, so it doesn't act otherwise. Dispelling can't send it away. Still to do: support benefits and advanced maneuvers, mature and later companions, HP carried between fights, companion models (Model queue). Tests: AnimalCompanionTests.
- **Hunt Prey and the hunter's edges (done at 1-3).** One prey at a time; no penalty in the 2nd range increment; flurry −3/−6 (agile −2/−4); precision 1d8 on the first hit each round (2d8 at 11, 3d8 at 19); outwit +1 AC against the prey. The skill bonuses and Masterful Hunter come later. Tests: HuntPreyTests.
- **Familiars (not yet).** The witch needs one (spell store, refocus, patron's familiar power); the stat rules are recorded from AoN. Until it lands, the witch's familiar parts are marked needsEngineSupport.
- **Still open for stage 2:** G2 counted resources, G4 battle forms, G5 data reactions, focus cantrips (compositions, hex cantrips) and the one-composition / one-hex rules, feats or features that grant a named focus spell, and a lesson choice. Each class in HH-3 to HH-5 marks the feats that need one of these as needsEngineSupport until it lands.
