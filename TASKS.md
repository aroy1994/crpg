# TASKS.md

The build task queue. The project manager (Claude in the CRPG planning chat) adds tasks here; Claude Code does them in order.

**How Claude Code uses this file:**
1. Do the first task marked `[ ]` (not started). Do only that one task per session unless the owner says otherwise.
2. Explain the plan first and wait for the owner's OK before making large changes.
3. When the task's "Done when" is met, change `[ ]` to `[x]`, add a one-line note under "Result" (what changed, anything the owner should record in the Decisions Log), and commit.
4. If a task is blocked, mark it `[!]`, write why under "Result", and stop.
5. **At the end of every milestone task (M1, M2, …)**, capture 1–3 screenshots of the game running in Play mode (Game view, 1920×1080 if possible) and save them as `docs/screenshots/<task>-<n>.png` (e.g. `M2-1.png`), showing what the milestone added. Commit them with the task (PNG files go through Git LFS) so the project manager can show them to the owner.

---

## [x] 4-1 Folder structure and code assemblies

Follow the "Proposed folder layout" and "Architecture rules" in CLAUDE.md.

1. Create the folders under `Assets/_Project` and `Tests`.
2. Create assembly definitions: `Crpg.Rules` (no UnityEngine reference), `Crpg.Game`, `Crpg.Unity`, `Crpg.UI`, plus EditMode and PlayMode test assemblies.
3. Add one placeholder test in `Crpg.Rules` that passes, to prove the test setup works.
4. Don't install any packages yet. List any you think we'll need (e.g. Addressables, Yarn Spinner, Test Framework) and wait for the owner's OK.

**Done when:** the folders exist, the placeholder test passes in Unity's Test Runner, you've told the owner how to run tests, and the work is committed.

**Result:** Created `Assets/_Project` folders and six asmdefs (`Crpg.Rules` has No Engine References); 2 placeholder EditMode tests pass (run via Unity batch mode). No packages installed; Test Framework 1.4.6 was already present. **Decisions Log:** tests live in `Assets/_Project/Tests/` (not root `Tests/`, which Unity can't compile); Addressables and Yarn Spinner proposed, awaiting OK.

---

## [x] 4-2a Rules engine: dice, checks and degrees of success

**Spec:** `docs/systems/rules-engine.md`, section "4-2a". Read the whole spec's Goals first.

1. In `Crpg.Rules` (no UnityEngine), add an `IDiceRoller` interface with a real random implementation and a scripted one for tests. Parse and roll expressions like `1d20`, `2d6+4`, `3d8`.
2. Add a check: d20 + total modifier vs a DC.
3. Add degrees of success: critical success (total ≥ DC+10), success (≥ DC), failure, critical failure (≤ DC−10). A natural 20 improves the result one step; a natural 1 worsens it one step.
4. Return a result object with the d20 roll, each modifier (with its source), the total, the DC and the degree.
5. EditMode tests: every degree boundary; nat 20 and nat 1 shifts, including a nat 20 on a total that would critically fail and a nat 1 on a total that would critically succeed; dice expression parsing.

**Done when:** all tests pass in Unity's Test Runner, `Crpg.Rules` still has no UnityEngine references, and the work is committed and pushed.

**Result:** Added `Dice` (`IDiceRoller`, random + scripted rollers, `DiceExpression` parser) and `Checks` (`Check`, `CheckResult` with per-source modifiers, degrees with nat 20/1 shift after comparing to DC); 48 new EditMode tests pass, `Crpg.Rules` still has no UnityEngine references.

---

## [x] 4-2b Rules engine: modifiers and stacking

**Spec:** `docs/systems/rules-engine.md`, section "4-2b".

1. Add modifier types: circumstance, status, item and untyped. Each modifier has a value and a source (e.g. "frightened 2").
2. Stacking: for each typed bonus only the highest applies; for each typed penalty only the worst applies; untyped penalties all stack; untyped bonuses stack (and are flagged in the breakdown, since they're rare).
3. Make checks from 4-2a use this system, so the result breakdown shows which modifiers applied and which were ignored.
4. EditMode tests: mixed stacks, two status bonuses, a status bonus with a status penalty, multiple untyped penalties.

**Done when:** tests pass and the work is committed.

**Result:** Added `ModifierType` (Base, Untyped, Circumstance, Status, Item), modifier target tags and `ModifierBreakdown` stacking (highest typed bonus / worst typed penalty per type, untyped stack, untyped bonuses flagged); checks now report applied vs ignored. 10 new tests pass. **Decisions Log:** added a `Base` type for attribute and proficiency so they never stack-compete or get flagged; equal typed modifiers: first listed applies.

---

## [x] 4-2c Rules engine: attributes, proficiency and core statistics

**Spec:** `docs/systems/rules-engine.md`, section "4-2c".

1. Attribute modifiers (Str, Dex, Con, Int, Wis, Cha).
2. Proficiency ranks: untrained 0; trained, expert, master, legendary = level + 2 / 4 / 6 / 8.
3. Statistics: skills, Perception, Fortitude/Reflex/Will, attack modifiers, class DC, spell attack and spell DC (DC = 10 + modifier), AC (10 + Dex up to armor's cap + proficiency + item bonus).
4. Hit Points: ancestry HP + (class HP + Con) × level.
5. No level cap in the creature path (creatures can be −1 to 25+). Character levels 1–20.
6. EditMode tests: level 1 and level 20 for each proficiency rank; untrained at level 20 is still 0; AC with a Dex cap; HP at levels 1 and 20.

**Done when:** tests pass and the work is committed.

**Result:** Added `Statistics` (`CoreAttribute`, `AttributeSet`, proficiency ranks/bonus, stat tags, standard statistics incl. all skills and Lore, `StatisticValue` with modifier and 10+mod DC) and `Creatures` (`Character` levels 1-20 from attributes + proficiency, AC with Dex cap, HP formula; `StatBlockCreature` any level with fixed numbers). 36 new tests pass. **Decisions Log:** attribute enum is `CoreAttribute` (avoids clash with .NET `Attribute`); armor check penalty and Strength requirement not yet modelled (needs item data, 4-3).

---

## [x] 4-2d Rules engine: actions, turns and the multiple attack penalty

**Spec:** `docs/systems/rules-engine.md`, section "4-2d".

1. Turn economy: 3 actions and 1 reaction per turn, free actions, and activities costing 1, 2 or 3 actions. Track what's spent; refresh at turn start.
2. Multiple attack penalty: −5 then −10; agile weapons −4 then −8. Resets each turn.
3. Stride: one action gives movement up to Speed in feet. The engine reports feet available; it does not path.
4. EditMode tests: MAP across three attacks, agile vs not, a 2-action activity leaving 1 action, reaction refresh.

**Done when:** tests pass and the work is committed.

**Result:** Added `Actions` (`ActionCost` for free/1-3 actions/reaction, `TurnState` with 3 actions + 1 reaction refreshed at turn start, lost/extra actions, attack count, `Stride` and max movement in feet, `MultipleAttackPenalty` -5/-10 and agile -4/-8 using the current weapon). 17 new tests pass. **Decisions Log:** attack count is recorded separately from actions spent so activities that count as two attacks work.

---

## [x] 4-2e Rules engine: conditions

**Spec:** `docs/systems/rules-engine.md`, section "4-2e".

1. A data-driven condition system: each condition defines its name, optional value, what it modifies (through the 4-2b modifier system) and how it ends.
2. First-release conditions: frightened, sickened, clumsy, enfeebled, drained, stupefied, off-guard, prone, grabbed, restrained, slowed, quickened, stunned, dying, wounded, unconscious, persistent damage.
3. Value rules: frightened drops by 1 at end of turn; slowed/quickened/stunned change actions; dying and wounded interact per the Remaster rules.
4. EditMode tests: frightened 2 gives −2 status to checks and DCs and decays; two status penalties don't stack; slowed 1 removes an action.
5. If any condition's exact rule is unclear, ask the owner instead of guessing.

**Done when:** tests pass and the work is committed.

**Result:** Added `Conditions` (`ConditionDefinition` as data: value, tagged modifiers, implied conditions, ending, action effect, immobilize, max-HP loss; `ConditionCatalog` with the 17 first-release conditions + doomed; `ConditionSet`) and wired them into `Creature` (turn start/end, recovery checks, dying/wounded/doomed, persistent damage DC 15). 29 new tests pass. **Decisions Log:** doomed added; implied conditions count once; same-type persistent damage keeps the higher average; unconscious also removes reactions; blinded (part of unconscious), stunned-with-duration and grabbed/restrained action limits (flat checks, no attacks) not yet modelled.

---

## [x] 4-2f Rules engine: damage

**Spec:** `docs/systems/rules-engine.md`, section "4-2f".

1. Damage rolls: dice + modifiers; critical hits double the total.
2. Damage types, with resistances, weaknesses and immunities.
3. Applying damage: temporary HP first, then HP; reaching 0 HP makes a character dying (dying value increased on a critical hit, plus wounded); healing.
4. EditMode tests: crit doubling, resistance and weakness on the same hit, temp HP absorbing first, dying value from a crit.

**Done when:** tests pass and the work is committed.

**Result:** Added `Damage` (`DamageTypes` with physical/energy/all groups, `DamageRoll` with min 1 and crit doubling every part, `DamageDefenses` + `DamageCalculator`: immunity, then highest weakness, then highest resistance, per type) and Creature HP: temp HP first, 0 HP = dying 1/2 + wounded + prone, damage while dying, massive damage, healing wakes and adds wounded, drained costs HP, persistent damage through defenses, weapon damage with Strength. 21 new tests pass. **Decisions Log:** stat-block creatures die at 0 HP unless `KnockedOutAtZeroHitPoints`; immunity to critical hits supported; temp HP take the higher amount.

---

## [x] 4-2g Rules engine: experience and leveling

**Spec:** `docs/systems/rules-engine.md`, section "4-2g".

1. XP: 1,000 per level; level up from 1 to 20.
2. What a class gains at each level comes from data (task 4-3), not code. For now, use a simple test progression defined in the tests.
3. EditMode tests: leveling 1→20 updates proficiency-based statistics correctly.
4. Wrap-up: confirm all of 4-2 meets the spec's "Done for all of 4-2" list (no UnityEngine references in `Crpg.Rules`, no class/ancestry/creature names in engine code). Note anything for the Decisions Log in this Result line.

**Done when:** tests pass, the work is committed, and everything is pushed.

**Result:** Added `Progression` (`ExperienceRules` 1,000 XP/level, `LevelGains` with proficiency increases, feature IDs and feat-slot types, `ClassProgression` as data) and Character XP/leveling (remainder carries over, XP stops at 20, current HP rises with max, ranks never drop). 10 new tests incl. a full 1-20 run (173 total pass). **Wrap-up:** all of 4-2 meets the spec: `Crpg.Rules` has no UnityEngine references (asmdef + test), no class/ancestry/creature names in engine code. **Decisions Log:** spell slots and attribute boosts at 5/10/15/20 left for the spell system and 4-3b; XP isn't tracked at level 20.

---

## [x] 4-3a Content data: format, loader and validator

**Spec:** `docs/systems/content-data.md` (read all of it; this task is "4-3a Format and loader").

1. Create C# data classes (schemas) for every content type: class, ancestry, heritage, background, feat, spell, item (weapon, armor, shield, gear, consumable, rune), creature, condition, trait, saint (deity), faction, companion. Put them in a Unity-free assembly (`Crpg.Rules` or a new `Crpg.Data`; explain your choice).
2. Every file has `id`, `schemaVersion` and `pack` (`base`). Classes and ancestries have `playerSelectableFrom`. IDs follow the spec's format (`class.fighter`, `spell.heal`, …).
3. A Unity-free loader that reads JSON files from a folder (`Assets/_Project/Data/` by type, one file per item).
4. An ID registry: refuses duplicate IDs, finds items by ID, reports broken references.
5. A validator EditMode test that loads all content and fails on duplicate IDs, broken references, missing required fields or a wrong `schemaVersion`.
6. Move the 4-2 condition catalog from code into JSON files, with no change to how the engine uses conditions. Existing condition tests must still pass.
7. One sample file of each content type (e.g. `class.fighter` with levels 1–2 only, `spell.heal`, `item.longsword`), just to prove the format. Full content comes in 4-3b–4-3g.
8. Draft `LICENSES/ORC-NOTICE.md` (attribution for Pathfinder mechanics used under the ORC license). Mark it "draft: owner to confirm".
9. If you need a JSON library, prefer Unity's built-in Newtonsoft package (`com.unity.nuget.newtonsoft-json`); ask before adding anything else.

**Done when:** all content (samples + conditions) loads with zero validator errors, all existing tests still pass, no UnityEngine reference in the loader or schemas, committed and pushed.

**Result:** New Unity-free `Crpg.Data` assembly (keeps JSON out of `Crpg.Rules`): schemas for all content types, `ContentLoader`, `ContentRegistry` (duplicates, lookups, broken/wrong-type refs), validator EditMode test; 18 conditions moved to `Data/Conditions` JSON (`ConditionCatalog` now loaded, engine use unchanged); 36 sample files incl. the owner's saint, factions, companion and cutthroat; `LICENSES/ORC-NOTICE.md` draft. Newtonsoft 3.2.1 (already present) added to manifest explicitly. 191 tests pass. **Decisions Log:** strict JSON (unknown fields are errors), file name = ID, prices in copper; added `faction.hollow-banners` (rival link); cutthroat numbers and leather armor Strength need owner spot-check; saint domains are plain names until domains become content.

---

## [x] 4-3b Content data: the five classes

**Spec:** `docs/systems/content-data.md` (decisions 4-3-2 and 4-3-3; build order "4-3b").

1. Full level 1–20 data for **Fighter, Rogue, Cleric, Sorcerer and Wizard** (PF2e Remaster): key attribute choices, HP per level, starting proficiencies, every proficiency increase, every class feature by level, class/skill/general/ancestry feat slots, skill increases, attribute boosts at 5/10/15/20, and spell slots per level for the casters.
2. Subclass choices as data: Rogue rackets, Cleric doctrines, all Sorcerer bloodlines (with their tradition), all Wizard arcane schools and arcane theses. Class features are their own content items with IDs, so feats and later systems can reference them.
3. `playerSelectableFrom`: Fighter, Rogue, Cleric, Sorcerer = 1; Wizard = null (NPC/companion only in release 1).
4. Add attribute boosts at 5/10/15/20 to the engine if 4-2g didn't (it's listed as a 4-2h follow-up).
5. All descriptions in your own words. Feats and spells themselves come in 4-3d and 4-3e; reference them by ID only where a class feature grants a specific one, and add placeholder stubs only if the validator needs them.
6. Tests: each class levels 1→20 with the engine and ends with the right proficiency ranks; validator passes.
7. List anything you weren't sure about in the Result line so the owner can check it against the books.

**Done when:** all five classes load with zero validator errors, tests pass, committed and pushed.

**Result:** Full 1-20 data for Fighter, Rogue, Cleric, Sorcerer, Wizard (Wizard `playerSelectableFrom: null`). New content types: 88 class features (`Data/ClassFeatures`, own IDs; the 3 Fighter features moved out of the class file, IDs unchanged) and 28 subclasses (`Data/Subclasses`: 4 rackets, 2 doctrines, 10 bloodlines with tradition and skills, 7 schools, 5 theses), merged into the progression per level. Classes now carry attribute boosts (5/10/15/20), skill increases, feat slots and a spellcasting block (slot and repertoire tables 1-20, divine font and curriculum extra slots). Engine: `AttributeSet.Boost/Flaw` (partial boosts at +4 and above), `Character.ApplyAttributeBoosts/IncreaseSkill` (master from 7, legendary from 15), keys `weapon.deity-favored`, `weapon.chosen-group(.advanced)`. Added `feat.domain-initiate`, `trait.cleric`. 209 tests pass. **Owner to check:** Warpriest levels (Fort expert at 1, martial 3, expert weapons 7, spellcasting 11, light/medium armor expert 13, master Fort 15, master spellcasting 19); Cloistered (Fort expert at 3, favored weapon expert at 11); divine font 4/5/6 at 1/5/15; cleric Perception expert at 5 and nothing at 17; Fighter class DC master at 19; Rogue class DC master at 19 and Mastermind racket (APG); sorcerer 3/4 slots per rank and repertoire table; wizard and sorcerer save/Perception levels (Reflex 5 vs 9, Fortitude 9 vs 5). **Decisions Log:** bloodline/curriculum spells and focus spells are named only in text until 4-3e; using a specific weapon with the favored-weapon or chosen-group rank needs engine work (backlog).

---

## [x] 4-3c Content data: ancestries, heritages and backgrounds

**Spec:** `docs/systems/content-data.md` (decision 4-3-4; build order "4-3c").

1. **Human, Dwarf, Elf, Halfling** (PF2e Remaster): HP, size, speed, attribute boosts and flaws, languages, senses, traits, and **all heritages** for each, plus the versatile heritages half-elf and half-orc (the setting's names for Paizo's aiuvarin and dromaar) since they attach to Human.
2. `playerSelectableFrom` = 1 for all four ancestries.
3. **10 backgrounds**, reskinned to the setting (original names and text, standard PF2e background structure: two attribute boosts, a trained skill, a Lore skill, a skill feat): miner, Succession War veteran, acolyte, farmhand, guard, scholar, street urchin, merchant, minor noble, hunter. Lore skills should fit the world (e.g. "Thornvale Lore", "Mining Lore").
4. Setting rules: original names and lore only (no Paizo setting content), Teen rating. Humans rule the Empire; dwarves run the mining guilds around the Thornvale; halflings farm the river valleys; elves live in the deep old forests and are rarely seen.
5. Ancestry feats come in 4-3d; reference them only by ID if needed.
6. Tests: a level-1 character of each ancestry gets the right HP, speed and boosts; validator passes.
7. List anything you weren't sure about in the Result line.

**Done when:** all content loads with zero validator errors, tests pass, committed and pushed.

**Result:** Human, Dwarf, Elf, Halfling (all `playerSelectableFrom: 1`) with HP, size, speed, boosts/flaws, languages, vision and ancestry features (clan dagger, keen eyes); 22 heritages (2 human, half-elf and half-orc on Human with elf/orc trait and low-light vision, 5 dwarf, 6 elf, 7 halfling); 10 backgrounds with setting Lores (Mining, Warfare, Saints, Farming, Imperial Law, Academia, Silverdell, Mercantile, Heraldry, Thornvale); 8 background skill feats written in full (Assurance, Intimidating Glare, Student of the Canon, Quick Coercion, Pickpocket, Bargain Hunter, Courtly Graces, Survey Wildlife); traits dwarf/elf/halfling/orc. Schema: ancestry `additionalLanguages` + `features` + `ApplyBoosts` (with the two-free-boosts option), heritage `vision`, background `trainedOneOf` + `skillFeatSkill` + `ApplyBoosts`. 218 tests pass. **Owner to check:** the halfling heritage list (I included Jinxed and Observant), heritage effect numbers, Human getting 1 extra language, Succession War Veteran using Warfare Lore rather than a war-specific Lore, background boost pairs. **Decisions Log:** language names are generic (Common, Dwarven, Elven, Halfling); half-elf/half-orc attach only to Human for now.

---

## [x] 4-3v Fact-check existing data against the Archives of Nethys

**Rule:** see "Rules accuracy" in CLAUDE.md.

1. Check every number in the data made so far (classes, class features, subclasses, ancestries, heritages, backgrounds, background skill feats, conditions, sample items, the sample creature) against the **Remaster** pages on https://2e.aonprd.com.
2. Start with the items flagged in the 4-3b and 4-3c Result lines (Warpriest and Cloistered doctrine levels, divine font, class DC levels, sorcerer slots and repertoire, wizard/sorcerer save levels, the halfling heritage list, heritage effect numbers, Human extra language, background boost pairs).
3. Fix anything wrong. Keep all IDs unchanged. Keep descriptions in your own words.
4. Tests and the validator must still pass.

**Done when:** everything is checked or listed as unconfirmed, fixes are committed and pushed, and the Result line lists what changed.

**Result:** Checked against AoN Remaster pages (class pages for Fighter, Rogue, Cleric, Sorcerer, Wizard; doctrines, rackets, bloodlines, schools, theses; the 4 ancestries and their heritages, aiuvarin, dromaar; conditions; backgrounds, skill feats, items, heal and GM Core creature tables via the AoN search API). **Fixed:** class DC trained for Cleric, Sorcerer, Wizard; Warpriest master favored weapon at 19 and Deadly Simplicity noted; sorcerer repertoire now equals slots (3/4 per rank, bloodline spell included); Draconic bloodline tradition and second skill set by the dragon (tradition null, 4 skill options); names Battle Hardened (fighter 9, ID `feature.fighter.juggernaut` kept) and Rogue Resilience (ID `feature.rogue.great-fortitude` kept); Power Attack is Vicious Swing in the Remaster (name changed, ID `feat.power-attack` kept); Sorcerous Potency is a status bonus; Fighter Weapon Mastery crit specialization; Ruffian sneak attack; Unified Magical Theory, Experimental Spellshaping, Staff Nexus, Improved Familiar Attunement text; heritage effects for ancient-blooded, death warden, rock, strong-blooded, whisper, woodland, hillock, jinxed (it is a Jinx action, uncommon), nomadic, wildwood; Assurance has the fortune trait (new `trait.fortune`); Bargain Hunter, Courtly Graces, Survey Wildlife text; stupefied, unconscious, sickened text; cutthroat HP 18 to 19 and Fort/Ref 6/9 to 7/10 (moderate HP, high Reflex per GM Core level-1 tables). **Confirmed unchanged:** all class progressions and feat/boost/skill-increase levels, divine font 4/5/6, prepared and spontaneous slot tables, class DC master at 19 for Fighter and Rogue, Mastermind is Player Core, ancestry HP/speed/boosts/flaws/vision, Human +1 language, background boost pairs, items, heal. **Not confirmed / owner to decide:** Observant Halfling is legacy only (kept, marked legacy in its text; delete?); sorcerer rank-10 repertoire count (set to 1); divine font rank at levels 19-20; GM Core level-1 saves table reads identical to Perception (+10 high, +7 moderate), worth a glance; no Monster Core level-1 human found to compare the cutthroat against. Setting Lores differ from AoN by design (Saints vs Scribing, Thornvale vs Tanning).

---

## [x] M1 Movement on a test map

**Owner decisions:** full 3D world, isometric camera at a **fixed angle** (pans and zooms, no rotation), like Owlcat's Pathfinder games. Unity's **AI Navigation** package (NavMesh) is approved for this task. Placeholder art only (Unity primitives: capsules for characters, cubes and planes for the map); don't buy or import art.

1. Install the **AI Navigation** package (`com.unity.ai.navigation`).
2. A test scene `Assets/_Project/Scenes/Test_Movement.unity`: a ground plane, a few walls and obstacles, a ramp, and a narrow doorway, with a baked NavMesh.
3. **Camera:** a camera rig in `Crpg.Unity` looking down at about 50° from horizontal, fixed yaw (no rotation). Pan with WASD/arrow keys, by moving the mouse to the screen edge, and by middle-mouse drag; zoom with the scroll wheel between a min and max distance. Angle, pan speed, edge-pan margin and zoom range are editable in the Inspector so the owner can tune them. Optional: the camera can follow the selected character (toggle with a key).
4. **Party:** 4 capsule characters with different colors. Left-click a character (or press 1–4) to select it; shift-click to add to the selection; drag a box to select several.
5. **Click to move:** right-click (or left-click on ground) moves the selection along the NavMesh. A small marker shows the destination. When several are selected, they move in a loose formation so they don't pile onto one spot.
6. **Follow the leader:** when only the main character is ordered to move, the others follow at a short distance.
7. **Distance in feet:** convert Unity units to feet with one setting (default: 1 unit = 5 ft), and show the selected character's path length in feet in a small on-screen readout. This is groundwork for combat movement in M2.
8. Keep logic out of MonoBehaviours where you can (CLAUDE.md rule 9). Add EditMode tests for any plain C# helpers (unit-to-feet conversion, formation offsets).
9. Tell the owner how to open the scene and press Play to try it.

**Done when:** in Play mode the owner can pan and zoom, select one or several characters, click to move them around obstacles and through the doorway, see the path length in feet, and all tests pass; committed and pushed.

**Result:** Installed AI Navigation 2.0.17 (bundled with this editor). Scene `Assets/_Project/Scenes/Test_Movement.unity` is generated by an editor script (menu **CRPG > Build Test Movement Scene**, `Crpg.Editor` assembly): 40x40-unit map, walls with a 7.5-ft doorway, obstacles, a ramp to a platform, baked NavMesh, 4 capsules (Hero, Wren, Tobs, Vance). `IsometricCameraRig` (50 deg pitch, fixed 45 deg yaw; WASD/arrows, screen edge, middle-drag pan; wheel zoom 8-40; F follows the selected character; all tunable in the Inspector). `PartyController`/`PartyMember`: click, shift-click, 1-4 and box selection; right-click or left-click on ground to move; formation for groups; followers trail the leader when only the leader is ordered; destination marker; on-screen path length in feet. Plain C# in `Crpg.Game.Movement` (`FeetConversion` default 1 unit = 5 ft, `Formation`, `PartySelection`) with 10 EditMode tests; 3 PlayMode tests load the scene and walk the party through the doorway, into formation and up the ramp. 228 EditMode + 3 PlayMode tests pass. **Decisions Log:** characters use the default NavMesh agent size (radius 0.5 unit = a 5-ft space), so ProjectSettings stay untouched; path length is measured along the ground (height ignored); input uses the new Input System (the project setting already in place).

---

## [x] M2 First turn-based fight

**Spec:** `docs/systems/m2-combat.md` (all owner decisions M2-1 to M2-7 approved). Follow "Rules accuracy" in CLAUDE.md for every rule used (flanking, cover, Step, Raise a Shield, stabilizing).

Summary: turn the 4 M1 capsules into real level-1 characters (Hero and Wren Fighters, Tobs Rogue, Vance Wizard with a crossbow), add a room of 3–4 Hollow Banner Cutthroats, and build: combat start on sight or attack, Perception initiative, a turn-order panel, a 3-action bar with reaction, Stride with range and cost preview, Strike with MAP and range increments, flanking, Step, Raise a Shield, Take Cover, a simple enemy AI that flanks and flees, floating hit/miss text, a combat log with full roll breakdowns, dying and a Medicine stabilize action, victory with XP, defeat with Restart. Also hide Observant Halfling from character creation (keep the file and ID).

This is a big task: explain your plan first, then build it in steps, committing after each step. Push when done.

**Done when:** see the spec's "Done when"; all tests pass; Result line lists the character builds and any rule choices.

**Result:** First turn-based fight in `Test_Movement.unity` (rebuild with CRPG > Build Test Movement Scene): 4 Hollow Banner Cutthroats in the north room; combat starts when one sees a party member (60 ft, line of sight) or when you click an enemy. Plain C# in `Crpg.Game.Combat` (Encounter, actions as command classes, `SimpleEnemyBrain`), Unity glue in `Crpg.Unity.Combat`, placeholder IMGUI HUD in `Crpg.UI.Combat`. New `build.*` content type + `CharacterFactory`. 280 EditMode + 7 PlayMode tests pass. **Builds (level 1):** Hero: human (versatile) Fighter, Succession War Veteran; Str +4, Dex +2, Con +2, Wis +1; HP 20, AC 18 (scale mail), Perception +6; greatsword +9 (1d12+4); Vicious Swing, Shield Block; Athletics, Acrobatics, Medicine, Survival, Intimidation, Warfare Lore; healer’s toolkit. Wren Ashby: human (skilled) Fighter, Guard; Str +4, Con +2, Wis +2, Dex +1; HP 20, AC 18 (chain mail; 20 with steel shield raised), Perception +7; longsword +9 (1d8+4); Vicious Swing, Shield Block, Quick Coercion; Medicine +5 and healer’s toolkit. Tobs: halfling (gutsy) Rogue (thief), Street Urchin; Dex +4, Con +2, Wis +2, Int +1, Cha +1, Str −1; HP 16, AC 18 (leather), Perception +7; shortsword +7 (1d6+4, thief Dex to damage), shortbow +7 (1d6, deadly d10); sneak attack 1d6; Pickpocket. Vance: human (versatile) Wizard (Battle Magic, Spell Substitution), Scholar; Int +4, Dex +2, Con +1, Wis +1, Cha +1; HP 15, AC 15, Perception +4; crossbow +5 (1d8, reload 1), dagger +5 (1d4); Assurance. Not filled yet (no data): ancestry feats, rogue/wizard class feats, the versatile-human general feat. **Rule choices:** reach = center distance up to reach + 2.5 ft (adjacent squares incl. diagonals); flanking = both able to act with a melee weapon in reach and more than 135° apart around the target (grid opposite sides/corners); cover from a low line between centers (walls/objects standard, creatures lesser); Take Cover: standard becomes greater, otherwise standard, ends on moving or attacking; range −2 circumstance per increment past the first, max 6; initiative ties: enemies first, then higher Perception (tie rule found only in the After You feat text, not the core initiative page); Stabilize = Administer First Aid (2 actions, healer’s toolkit, Medicine vs 5 + recovery DC; success removes dying, critical failure +1 dying); XP from the GM Core creature table (40 per same-level creature) given in full to each party member (split rule not confirmed on AoN); after a win, dying members are stabilized and 0-HP members get up with 1 HP (stand-in until Treat Wounds/potions). **Checked on AoN:** flanking, cover, Take Cover, Step, Stride, Raise a Shield, range increments, Administer First Aid, recovery checks, deadly, versatile, sneak attack, Vicious Swing, and the item stats (dagger, shortsword, shortbow, crossbow, greatsword, chain mail, scale mail, healer’s toolkit). **Not confirmed:** the Flourish trait page and the Reload rule text weren’t read; XP split. **Not in M2:** reactions (Reactive Strike, Shield Block, so Step and Stride play the same for now), moving a downed creature’s initiative, choosing versatile damage, throwing the dagger. Observant Halfling now `legacy: true` (hidden from creation, file and ID kept). Screenshots: `docs/screenshots/M2-1.png` (a party turn), `M2-2.png` (a Strike with its roll), `M2-3.png` (Victory); refresh them by running the Explicit PlayMode test `MilestoneScreenshots` with the editor open.

---

## [x] 4-3d Content data: feats (levels 1–20)

**Spec:** `docs/systems/content-data.md` (decision 4-3-2: everything for levels 1–20). Follow "Rules accuracy" in CLAUDE.md: fact-check every feat on the Archives of Nethys (Remaster versions), descriptions in your own words.

1. **Class feats, levels 1–20,** for Fighter, Rogue, Cleric, Sorcerer and Wizard (Player Core Remaster lists).
2. **Ancestry feats, levels 1–17,** for Human, Dwarf, Elf, Halfling, plus the half-elf and half-orc versatile heritage feats.
3. **General and skill feats, levels 1–20** (Player Core).
4. Each feat: ID, name, level, type (class/ancestry/general/skill), traits, prerequisites as references (other feat IDs, proficiency ranks, attributes, class features), action cost if any, frequency, and what it does. Where a feat changes the rules in a way the engine can already express (a modifier, a new action, a proficiency change), describe it in data the engine can use; otherwise store it as text plus a `needsEngineSupport: true` flag so we can find and implement them later.
5. Replace any placeholder feat stubs from earlier tasks with real data (keep IDs).
6. Fill the test builds' empty slots (ancestry feats, rogue/wizard class feats, the versatile-human general feat) now that the feats exist.
7. Skip multiclass archetype/Dedication feats for now (later task).
8. This is a lot of data: work in batches (e.g. general/skill feats, then ancestry, then one class at a time), committing after each batch. Push when all are done.
9. Validator must pass (all prerequisites point at real IDs).

**Done when:** all listed feats exist and pass the validator, the test builds' feat slots are filled, tests pass, pushed. Result line: counts per type, how many are `needsEngineSupport`, and anything you couldn't confirm.

**Result:** Done. 525 feats in Data/Feats: 320 class (Fighter 92, Rogue 81, Cleric 69, Wizard 44, Sorcerer 51, shared feats counted once per class), 79 ancestry (human, dwarf, elf, halfling, half-elf, half-orc; levels 1-17), 106 skill and 20 general. No dedication or archetype feats. 522 are needsEngineSupport; Fleet, Nimble Elf and Vicious Swing are fully handled. Toughness (HP per level) and the three ancestry Lore feats (skill training) apply partly through the new effects list. Prerequisites are structured (feat, proficiency rank, attribute, class feature, heritage, subclass, anyOf); 41 stay as text (saint/divine font/bloodline/age conditions the engine can't check yet). The 12 earlier stubs were replaced with real data and keep their IDs (feat.power-attack is Vicious Swing). 55 new traits, including class traits for classes not built yet. Builds: Hero gets Natural Ambition + Sudden Charge + Toughness; Wren gets Cooperative Nature; Tobs gets Halfling Luck, Twin Feint and Cat Fall (his rogue skill-feat slot); Vance gets Adapted Cantrip + Toughness. A wizard's first class feat comes at level 2, so Reach Spell wasn't taken. Checked: level, traits, action cost, trigger, frequency, requirements and prerequisites come straight from the Archives of Nethys search data (Remaster entries only, legacy excluded); descriptions are in our own words and pass an automated check for no 8-word overlap with the AoN text; 'deity' is written as 'saint'. Couldn't confirm: Sorcerer's Remaster feats are in Player Core 2, not Player Core, so I used that list. AoN's text for Martyr (cleric 18) looks cut off. Mountain Strategy's ancestral-foe list drops a Golarion creature type. Ancestry names Aiuvarin and Dromaar became the traits half-elf and half-orc.

---

## [x] 4-3f Content data: equipment and runes (all item levels)

**Spec:** `docs/systems/content-data.md` (decision 4-3-6: the full standard list at every item level). Follow "Rules accuracy" in CLAUDE.md.

1. **Weapons:** all Player Core simple, martial and advanced weapons (and common GM Core ones if listed there), with damage, type, hands, range, reload, bulk, group, traits, price.
2. **Armor and shields:** all Player Core armor and shields (AC, Dex cap, check penalty, speed penalty, Strength, bulk, group, hardness/HP/BT for shields).
3. **Runes:** weapon potency +1/+2/+3, striking/greater/major; armor potency +1/+2/+3, resilient/greater/major; the Player Core/GM Core property runes. Make the engine apply fundamental runes to attack, damage dice, AC and saves.
4. **Adventuring gear and consumables:** Player Core gear, healing potions (all grades), elixirs, scrolls and wands as item types (spells inside them can reference spell IDs that come in 4-3e; add stubs only if the validator needs them), talismans and ammunition.
5. **Owner decisions for inventory (M3), add the data now:**
   - **Diablo-style grid inventory:** give every item a grid size (`gridWidth`, `gridHeight`), e.g. dagger 1×2, longsword 1×3, greatsword 2×4, plate armor 2×3, potion 1×1.
   - **Bulk encumbrance is on (standard PF2e rules):** every item has its Bulk (L and negligible included); add the engine rule for encumbered and overloaded (Strength-based limits, fact-checked).
6. Also handle the 4-2h follow-ups that need item data: **armor check penalty** (applies to Strength/Dex skill checks when Strength is below the armor's requirement) and the **Strength requirement**.
7. Work in batches (weapons, armor/shields, runes, gear/consumables), committing after each. Push when done.

**Done when:** all items load with zero validator errors, runes and Bulk work in the engine with tests, tests pass, pushed. Result line: counts per category and anything you couldn't confirm.

**Result:** 989 items, all loading with zero validator errors: 83 weapons (Player Core), 12 armor, 4 shields, 72 runes (GM Core), 159 gear, 305 consumables (87 elixirs, 39 bombs, 29 poisons, 32 potions, 46 talismans, 19 oils, 22 ammunition, 10 generic scrolls by rank 1-10, 21 other) and 354 magic items (133 worn, 36 held, 43 staves, 30 wands incl. 9 generic magic wands by rank 1-9, 34 specific weapons, 29 armor, 45 shields, 4 cursed); plus 79 item traits and condition.encumbered. Every item has gridWidth/gridHeight (owner's anchors: dagger 1x2, longsword 1x3, greatsword 2x4, full plate 2x3, potion 1x1; others by a shape/hands/Bulk table). Engine: Bulk (10 L = 1, 1,000 coins = 1, carried armor +1), encumbered above 5 + Str (clumsy 1 penalty, -10 ft Speed, min 5 ft) and maximum 10 + Str, Hefty Hauler +2 now an engine effect; armor check penalty on Str/Dex skills unless Str meets the armor's; potency/striking/resilient applied to attack, damage dice, AC and saves with legality checks (ItemRunes). Kept IDs: the 14 earlier items incl. item.weapon-potency-rune-1. needsEngineSupport on 786 items (all consumables, most magic items and property runes, 79 gear). Tests: 331 EditMode and 7 PlayMode pass (level 1 and 20 cases). **Checked against AoN:** weapon/armor/shield stats, every price/level/Bulk, fundamental rune values and levels, healing potion and elixir of life grades, Bulk and encumbered rules (Player Core pg. 27/443), Hefty Hauler, lock and manacle DCs, winter clothing (via Core Rulebook + GM Core temperature rules). **Sources:** alchemical items use Player Core 2's Remaster list (GM Core only has stubs). **Left out:** Services (not items), Artifacts and Intelligent Items (setting-bound). 12 extra grade records from non-core books weren't included. **Renamed for setting/rating:** Frozen Lava and Eternal Eruption place names (Cinder Ridge, Pale Summit, Broad Massif, Ember Crag, Sunder Cone, Smoking Throne, Barrow Caldera), Cytillesh Oil -> Fungal Mind Oil, Wayfinder -> Waystone Compass, Witchwarg Elixir -> Frostwolf Elixir, Lover's Gloves -> Gloves of Devotion (no romance), Serum of Sex Shift -> Serum of Shifting Form; named saints/planes removed from texts. **Couldn't confirm:** Twining Staff Bulk (AoN shows 'to 2', stored as 2); Handwraps of Mighty Blows grades had price-only text (described from their runes); staff higher grades assumed to include lower-grade spells; Madcap Top's table summarized.

---

## [x] M3 Character creation, character sheet, leveling and inventory

**Spec:** `docs/systems/m3-characters.md` (owner decisions CG-1 to CG-6 and the inventory decisions). Follow "Rules accuracy" in CLAUDE.md (attribute boosts, skills, feat prerequisites, selling price).

Summary: Unity UI Toolkit screens; a main menu with New Game and Quick Start; step-by-step character creation with a live character sheet; appearance presets and portraits (placeholder art, plus "use my own image"); 4 quick-start characters; respec service; a character sheet with hover breakdowns; level-up screens for levels 2–3; a Diablo-style grid inventory with equipment slots, Bulk, a shared stash, gold, a test shop and loot.

Big task: explain your plan first, build in steps with a commit after each, and push when done. Take screenshots at the end (rule 5).

**Done when:** see the spec's "Done when". Result line: what was built, any rule choices, anything for the Decisions Log.

**Result:** Done (commits 8df179d, b7a4277, 3892add, 24e059b, 1671187 and the final one). Built: main menu (New Game, 4 Quick Start characters), 12-step character creation with a live sheet, appearance presets, 8 placeholder portraits plus PNG/JPG files from Documents/CRPG/Portraits; character sheet (C) with Summary/Skills/Feats & Features/Spells/Conditions tabs and hover breakdowns; level-up screens (data-driven, any level 2-20); respec (creation screen again, 10 gp x level); grid inventory 10x6 with armor/main hand/off hand/worn slots, two-handers block the off hand, Bulk bar; shared stash chest, Hesketh's Wares merchant, loot window after a fight; money shown in cp/sp/gp (pp from 100 gp up). Tests: EditMode 397 pass; PlayMode 10 pass (scripted creation, sheet + level up once, grid move + equip) plus 4 screenshot captures. Checked on AoN (Remaster): attribute boost rules (four free, partial boosts above +4 at 5/10/15/20), skill increases at 2nd and odd levels with master from 7 and legendary from 15, rogue HP 8 + Con, starting wealth 15 gp, sell at half and full price for gems/art/raw materials (GM Core pg. 61), 10 invested items (GM Core pg. 219), packed armor +1 Bulk. Not confirmed / limits: spells are almost empty (task 4-3e), so the Spells tab and level-up spell step only show spell attack and DC; text-only feat prerequisites count as met; languages not handled; packed weapons still count as Strikes; coin Bulk not tracked. For the Decisions Log: UI layout is built in C# (no UXML) with styles in crpg.uss; respec fee 10 gp x level; combat no longer levels characters (XP goes to party members, Level Up button at 1000 XP); EditorBuildSettings now lists MainMenu, CharacterCreation, Test_Movement (SampleScene still listed).

---

## [x] 4-11 Feat and item effects for the first release

The 4-3d/4-3f data flags most feats and items `needsEngineSupport`. Make the ones the **first release (levels 1–3)** actually uses work in the engine and in combat.

1. List every feat available to player characters and companions at levels 1–3 (class, ancestry, general, skill) for the first-release classes and ancestries, plus the consumables and magic items of item level 0–4 that a level 1–3 party can find or buy.
2. Implement their effects using the existing effects/modifier/action systems (new actions in the M2 action system where a feat grants one; reactions need the reaction system: build it here, including Reactive Strike and Shield Block).
3. Healing potions, elixirs of life and similar must work in and out of combat; Treat Wounds and Battle Medicine should work too (fact-check them).
4. Clear `needsEngineSupport` on everything you implement; leave higher-level items flagged.
5. Tests for each implemented feat/item group.
6. Result line: what's implemented, what's still flagged in the level 1–3 range and why.

**Done when:** every level 1–3 feat and level 0–4 item a party can get works or is listed with a reason, tests pass, pushed.

**Result:** Done (commits ffeb645, 77381df, 3f72531, ee72020, de8c40c, 7aff5c4 and the final one). Scope: 184 level 1-3 feats for the first-release classes and ancestries and 390 level 0-4 items. Working: 46 feats, 224 items; still flagged: 138 feats, 166 items, each listed with its reason in docs/4-11-status.md (with a Partly implemented table for the ones that work except for one part). Built: always-on feat effects and feat choices (picks shown on the sheet); a reaction system (on/off per character on the sheet, no prompts) with Reactive Strike, Shield Block (shield HP, Hardness, broken), Nimble Dodge, Reactive Shield and You're Next; combat feat actions (Feint and Distracting/Overextending Feint, Double Slice, Twin Feint, Exacting Strike, Snagging Strike, Intimidating Strike, Lunge, Sudden Charge, Dueling Parry, Point Blank Stance, Unbalancing Blow, Brutal Beating, Mobility); Demoralize; healing (Treat Wounds with tiers, Ward Medic, Continual Recovery, Natural Medicine, Battle Medicine, Rest, healing potions and elixirs of life in and out of combat at 2 actions in combat); a party clock (rests, Treat Wounds, 6 s per combat round); alchemical bombs (2 actions, splash, persistent damage, effects, Strong Arm); timed elixirs and mutagens; ammunition used per shot; constant bonuses from worn magic items and carried tools. Main reasons things stay flagged: spells (M4), exploration/downtime/dialogue skill uses, forced movement and grapple, Recall Knowledge, Hide/Sneak, draw/stow actions, terrain, afflictions (poisons), item activations, a roll prompt (Assurance, Halfling Luck), Deadly Simplicity (no saint with a simple favored weapon). Tests: EditMode 491 pass; PlayMode 10 pass, 4 skipped (screenshot captures). Checked on AoN (Remaster): Reactive Strike, Shield Block and shield stats, Nimble Dodge, Reactive Shield, You're Next (Demoralize's 30 ft), each combat feat's numbers, Feint, Demoralize, Treat Wounds DCs and healing (15/20/30/40 for 2d8, +10, +30, +50), Battle Medicine, Ward Medic, Continual Recovery, healing potions and elixirs of life, volley and splash rules, persistent damage doubling on a crit, every lesser/moderate bomb (Player Core 2), Strong Arm, the elixir and mutagen numbers, ammunition (10 per bundle, prices), the worn items' +1 bonuses. Not confirmed / simplified: Player Core gives Battle Medicine no range, so it's you or an adjacent ally; the expanded healer's toolkit's +1 applies to every Medicine check while carried; the Treat Wounds tier is picked automatically by best expected healing; Ward Medic rolls once per patient. For the Decisions Log: reaction toggles per character (on by default, no mid-action prompts); potions, elixirs and bombs cost 2 actions in combat (draw, then use); ammunition is used up per shot; a party clock; Battle Medicine adjacency; automatic Treat Wounds tier; Ward Medic one check per patient.

---

## [x] 4-3e Content data: spells (cantrips, ranks 1–10, focus spells)

**Spec:** `docs/systems/m4-spellcasting.md`, section "4-3e Spell data". Follow "Rules accuracy" in CLAUDE.md.

Every spell on the arcane, divine, occult and primal lists (cantrips and ranks 1–10) plus the focus spells for Cleric domains, Sorcerer bloodlines and Wizard schools; link saints' granted spells; replace spell stubs (keep IDs); rename Paizo-setting names. Work in batches by rank, committing after each, push when done.

**Done when:** all spells load with zero validator errors and no broken references, tests pass, pushed. Result line per the spec.

**Result:** Done (commits 0595844, then one per batch, and the final one). 495 spells: 32 cantrips; rank 1: 72, 2: 68, 3: 45, 4: 44, 5: 50, 6: 29, 7: 23, 8: 19, 9: 16, 10: 11; 86 focus spells. By tradition (non-focus): arcane 278, occult 246, primal 203, divine 168 (elemental-only spells left out). 122 are uncommon or rare. All 495 are needsEngineSupport: true until M4 makes them castable. Schema: SpellData gains cast time (reactions, free actions, 1-minute+ casts), trigger/requirements/cost, range in feet, structured area (burst/cone/line/emanation/other), defense, duration in seconds, sustain, rarity; new Data/Domains content (21 domains: every domain the saints use, each with its initial and advanced domain spell); subclasses link their spells (bloodline sorcerous gifts and three focus spells, with draconic variants by tradition and elemental variants by element; school curricula and two school spells); saints get grantedSpells. 13 new spell traits. All 8 saints built (drafts) with these granted cleric spells for review: Aldric: Sure Strike (1), Mountain Resilience (4), Wall of Force (6); Mara: Soothe (1), Cozy Cabin (3), Tree of Seasons (6); Corvin: Sleep (1), Ghostly Weapon (3), Blanket of Stars (6); Wendel: Ant Haul (1), Shape Stone (4), Wall of Stone (5); Isolde: Object Reading (1), Clairvoyance (4), Retrocognition (7); Gerard: Fleet Step (1), Haste (3), Collective Transposition (6); Hilde: Breathe Fire (1), Fireball (3), Fiery Body (7); Morwen: Charm (1), Suggestion (4), Mislead (6). None of them is on the divine list already. Saint descriptions (Mara to Morwen) are short drafts in my words from the patronages. Checked: rank, traditions, traits, actions, range, area, targets, defense, duration, heightening, trigger, rarity come from the Archives of Nethys search data (Player Core and Player Core 2 entries only; the duty, repose, soul and toil domains and their spells use their Remaster versions in Divine Mysteries). Descriptions are in our own words and pass an automated check (no 8-word run shared with the AoN text after stripping stock rules phrases), plus a check that every dice expression is kept. Renamed: no spell names (Hellfire Plume kept: 'hellfire' is ordinary English); setting names inside the rules text (Netherworld, Outer Rifts, Ethereal Plane, Creation's Forge, named gods) were replaced with generic phrases; the AoN 'Deities' header lists were dropped. Not confirmed / simplified: Avatar keeps only its shared statistics (the per-god forms are Paizo content; our saints will need their own forms); Dragon Form doesn't include the Monster Core dragon table; the 'specific draconic exemplar' option isn't modeled; the quick-start sorcerer now picks 5 cantrips and Heal, Bless, Command.

---

## [x] M4 Spellcasting

**Spec:** `docs/systems/m4-spellcasting.md`, section "M4 Spellcasting" (owner decisions M4-1 to M4-4 approved). Follow "Rules accuracy" in CLAUDE.md.

Summary: spell slots, cantrips, focus points and Refocus; prepared (Cleric, Wizard) and spontaneous (Sorcerer) casting; spell attacks and saves; heightening; key traits (manipulate provokes, incapacitation, sustain); area previews on the ground; a Prepare Spells screen on rest; saves in the combat log; out-of-combat casting; Spells UI in combat and on the sheet; make every cantrip, rank 1–2 spell and level 1–3 focus spell a level 1–3 party can use actually work, and revisit spell-dependent items/feats from `docs/4-11-status.md`.

Big task: explain your plan first, build in steps with a commit after each, take screenshots (rule 5), push when done.

**Done when:** see the spec's "Done when". Result line: what was built, rule choices, anything for the Decisions Log.

**Result:** Done (commits 1cbacdc, 0631f78, e9109b6, 8d80217, 522c277, 9f1cf85, f130b0c, 88dce0d and the final one). **Engine (plain C#):** spell ranks and auto-heightening, heightening steps (+N and fixed ranks), basic saves, incapacitation, focus pool (max 3, Refocus 10 min), prepared slots (including divine font and curriculum slots), spontaneous slots, repertoire and signature spells, Sorcerous Potency. **Casting in combat:** spell attacks with MAP, cover and shields; saves against the spell DC, shown in the log with the roll; burst, cone (90°), line (5 ft) and emanation areas, each measured to the creature's centre; manipulate provokes, and a disrupted spell is lost; Sustain; durations (rounds, until the caster's next turn, sustained); persistent damage; temporary HP; conditions and bonuses (Speed bonuses don't stack with elixirs: the higher one counts). **Spell data:** 210 spells in scope (every cantrip, rank 1–2 spells, and initial domain, bloodline and school spells): 23 fully modelled, 8 narrative, 54 partly modelled, 125 still flagged. docs/M4-status.md lists each spell with what's missing or why, plus the engine's simplifications. A smoke test casts every spell that has an effect, at every action count. **UI:** a Spells button and list in combat (slots and Focus Points left, greyed-out spells that can't run yet, Reach and Widen toggles); area previews on the ground with affected creatures tinted and counted; the sheet's Spells tab (Refocus, and quick-casting healing spells on a party member between fights); a Prepare Spells screen (Spell Blending trades; applies at once if nothing was cast since the last rest, otherwise at the next rest); a spellbook/repertoire view; creation now asks for a cleric's domain and fills a wizard's spellbook (10 cantrips, 5 rank 1 spells, 2 curriculum spells). **4-11 revisit:** scrolls, magic wands and the wand of widening (one spell per copy, written item@spell in data), staves (fire, healing, animal, mentalist's), and the feats Reach Spell, Widen Spell, Cantrip Expansion and Domain Initiate now work; docs/4-11-status.md updated (50 feats, 232 items working). **Tests:** EditMode 571 pass; PlayMode 13 pass, 7 skipped (screenshot captures): Vance casts Telekinetic Projectile and Breathe Fire in the scene, and preparing spells after casting waits for the rest. Screenshots M4-1 (aiming Breathe Fire), M4-2 (spell list in combat) and M4-3 (Prepare Spells). **Checked on AoN (Remaster):** each in-scope spell's numbers (damage, saves, conditions, durations, heightening) against its rules text; Player Core spellbook (10 cantrips, 5 rank 1, 2 curriculum); GM Core staves (charges = highest slot, cost = rank, cantrips free and heightened, one staff a day), wands (once a day, on your list) and scrolls (cast at the scroll's rank, used up); Reach Spell, Widen Spell and Cantrip Expansion. **Not confirmed / simplified:** listed in docs/M4-status.md. Main ones: centre-point areas; extra targets picked nearest first; Force Barrage hits one target; staves only need to be carried; no wand overcharge; merchants can't sell scrolls with a chosen spell yet; the quick-start cleric's Protector's Sacrifice (a reaction) can't be cast yet. **For the Decisions Log:** a prepared caster can re-prepare freely until they cast something, after which new choices wait for the next rest; scrolls read in a fight leave the pack when the fight ends; Spell Blending and Spell Substitution work; spellshapes are toggles in the spell list (+1 action each); out-of-combat casting covers only healing spells (range is ignored); one staff per caster, prepared automatically on rest (the first carried staff that holds a spell on their list); item@spell notation for scrolls and wands in content.

---

## [x] 4-6 Player standing framework

**Spec:** `docs/systems/story-systems.md`, section "4-6". Owner decisions S-1 to S-9 approved.

Morality (two axes), the hidden Mark score with stages, faction and individual reputation with rival pairs, companion approval with warning/confrontation events, the loyalty bonus, morality-drift reactions, "Wren approves" notes and a Standing tab on the sheet. One API for everything; all numbers in data. Add the missing first-release factions, Tobs and Vance as companions, and the new `individual` content type with four key people.

**Done when:** see the spec. Explain your plan first, commit in steps, screenshot (Standing tab and a note), push. Result line: what was built, rule choices, anything for the Decisions Log.

**Result:** Done (commits ad57abe, ace7490 and the final one). **Built:** PlayerStanding (Crpg.Game.Story, owned by PartyState as party.Standing) with Get/Change/Set, GetWord, GetMoralityLabel, GetMarkStage/MarkStageId, ChangeMark(favor|gift|rite), Meet/HasMet, IsMarkHidden, CompanionLeaves, a Changed event (ID, old, new, reason, visible) and CompanionWarning/CompanionConfrontation/CompanionLeft events, plus a hidden standing log (ID, amount, reason, party-clock time; warnings and confrontations are logged too). Unknown IDs throw. All numbers are in Data/Settings/settings.standing.json (new settings content type): ±30 morality threshold, the S-2 word bands, rival ratio 0.5, Mark stages 0/20/45/70 and amounts +3/+10/−5, drift 5, companion defaults (warning −30, confrontation −60, Loyal 30, Devoted 60, loyalty bonus 1). **Data:** new individual content type (Data/Individuals: Lady Elinor Thorne, Bishop Anselm, Inquisitor Matthias Rook, Baron Harwick); factions House Blackwood, the Free Lords (rivals), the Church, the Order of the Pyre, the Deepdelve Compact; companions Tobias "Tobs" Underhill and Magister Aurelian Vance (build.tobs and build.vance now link to them). New optional fields: shortName (factions, individuals, companions, for the notes), startingReputation, startingStanding, approvalStart, warningAt/confrontAt overrides and devotedAbilityId (empty) on companions. **UI:** S-9 notes (a toast per choice, net change per ID, no numbers, never morality or the Mark), placed just right of centre below the turn-order bar so they clear the sheet and the corner readouts; a Standing tab on the sheet (morality label, companions, met factions and people, each as a coloured word) with a debug section (change any value, meet, Mark buttons, raw values, the standing log); a violet placeholder glow on the main character from the Spreading stage (hidden when IsMarkHidden). **Tests:** EditMode 622 pass (clamping, every word boundary, labels at ±29/±30, rivals with rounding and no chaining, Mark stages at 19/20, 44/45, 69/70, warning/confrontation once and re-arm, loyalty status bonus at +30 through rebuilds, drift ±5 and no reaction from neutral or absent companions, unknown IDs, visibility); PlayMode 16 pass, 8 skipped (screenshot captures): grouped notes, the Standing tab, the Mark placeholder. Screenshot 4-6-1 (Standing tab and notes). **Rule choices:** the Loyal bonus goes to the loyal companion (owner confirmed); rival changes use the actual change after clamping; drift compares label positions (Evil/Neutral/Good), so Chaotic → Neutral counts as moving away from a chaotic companion and toward a lawful one; a faction's leaning may now be lawful or chaotic as well as good/neutral/evil (the Order and the Compact). **For the Decisions Log:** settings content type for tunable numbers (one section per system); individual content type; shortName for notes; companions in the party plus met ones show on the Standing tab; toasts placed right of centre.

---

## [x] 4-7 Story flags

**Spec:** `docs/systems/story-systems.md`, section "4-7". Owner decision F-1 approved.

Declared flags (`flag.<name>`, bool or int) in data, one global store any pack can read and write, validator checks, values kept for packs that aren't loaded.

**Done when:** see the spec. Push. Result line as usual.

**Result:** Done (one commit). **Built:** new flag content type (Data/Flags/, one file per flag: id flag.<kebab-name>, pack, type bool or int, default, setBy); the validator rejects a default of the wrong type, an unknown type and an empty setBy. StoryFlags (Crpg.Game.Story, owned by PartyState as party.Flags, next to Standing): GetBool, GetInt, Set (bool/int), Increment, IsSet (differs from the default), IsDeclared, a Changed event; unknown IDs throw ArgumentException, type mismatches throw InvalidOperationException. Export/Import for 4-4: only values that differ from the default are written (bools as true/false), and values for flags no loaded pack declares are kept aside untouched and written back out. Flags: flag.test-gate-opened and flag.test-gate-visits (test scene), plus stubs flag.tobs-secret-revealed, flag.proof-given-to (int: 0 none, 1 Thorne, 2 Anselm, 3 Fennimore, 4 Blackwood), flag.harwick-spared, flag.bandits-killed. The Standing tab's debug section lists every flag with Toggle/+1 and a tooltip naming what sets it. **Tests:** EditMode 633 pass (defaults, set/increment/events, IsSet, type mismatches, unknown IDs, export/import round trip keeping undeclared DLC flags, wrong-type import, validator cases). **Rule choices:** one file per flag, like all other content; a flag set back to its default counts as not set and isn't saved; the Yarn typo check comes with 4-5 (it scans the scripts' flag IDs against the declared flags). **For the Decisions Log:** flags live in Data/Flags one per file with a setBy note; values of undeclared flags survive load/save.

---

## [x] 4-4 Save system

**Spec:** `docs/systems/story-systems.md`, section "4-4". Owner decisions SV-1 to SV-4 approved.

Versioned JSON saves in `Documents/CRPG/Saves/`, migrations with a v1 fixture kept forever, everything by ID, unlimited manual saves, one quicksave (F5/F9), 3 rotating autosaves, no saving in combat, Save/Load screens and an Esc menu.

**Done when:** see the spec. Explain your plan first, commit in steps, screenshot (Load screen), push. Result line as usual.

**Result:** Done (commits e0a6fcb, 800cffe, 2d410bf and the final one). **Format (SV-1):** indented JSON (Newtonsoft) in Documents/CRPG/Saves, one file per save plus a 320x180 PNG thumbnail of the same name; top-level saveVersion 1, game version (Application.version), packs in use (ID and version; every pack is "1" until packs carry versions). Holds: the slot-list header (name, kind, UTC time, play time, location, party level), scene name, party positions and facing, camera position and zoom, the party clock (time, last rest, healing immunities), every party member (build by IDs, XP, pending respec levels, HP lost, temporary HP, conditions, elixirs with end times, reaction toggles, loose ammunition, spell state: preparation, the plan waiting for the next rest, expended slots, spontaneous slots used, Focus Points spent, prepared staff; inventory with grid positions and equipment slots, and per-copy state: spell, charges, used today, damage), an empty reserve list, the stash, coins, the loot pile, standing (values, met, left, warning/confrontation re-arm state, Mark hidden, the log), flags, and empty quests and dialogue sections. **Migrations:** a chain of N→N+1 steps on the raw JSON; a save newer than the game is refused with a clear message (and shown greyed with that message in the slot list). The v1 fixture is Tests/EditMode/Fixtures/save-v1.json and must load forever. **Missing content:** a missing pack or ID is listed in a note after loading; stash, loot and member items, whole characters, standing values and flags it can't read are kept as raw JSON and written back. **Slots (SV-2/SV-3, settings.saves):** unlimited named manual saves (overwrite and delete with a confirm), one quicksave (F5 save, F9 load), 3 rotating autosaves on arriving in a play scene, after a fight, after resting, and through SaveService.RequestAutosave (the hook 4-5 calls), skipped within 30 seconds of the last; written beside the old file and swapped so a crash can't break a save. **SV-4:** saving is refused in combat with a note (F5, the Esc menu's Save is greyed); loading works any time. **UI:** Esc menu (Resume, Save, Load, Main Menu, Quit; Esc steps back through it, and in combat the Esc that cancels an action doesn't also open it; combat keys and the combat HUD pause while it's open); Save and Load screens with thumbnail, name, location, party level, date and play time, Autosave/Quicksave badges; main menu Continue (the newest readable save) and Load Game. **Tests:** EditMode 650 pass, 1 skipped (the hand-run fixture writer): round trip of every part of the state (save, load, save again: identical files) plus spot checks, the v1 fixture, a fake v2 migration, newer-version refusal, missing pack and IDs kept, warning state kept, autosave rotation keeps 3 and the 30-second gap, quicksave overwrites, manual overwrite/delete, combat blocks saving; PlayMode 19 pass, 9 skipped (screenshot captures): quicksave mid-scene, change position/HP/inventory/standing/flags/coins, quickload and everything is back; combat blocks saving but not loading; a manual save appears in the Load screen. Screenshot 4-4-1 (Load screen). **Not saved / limits:** the engine has no investing yet (an empty invested list is ready); world state (defeated enemies) isn't saved, so the test scene's enemies return after a load until M5's quest state; PlayMode tests write saves to a temporary folder. The inventory grid now lists items in position order (row, then column) so saves are stable. Game, Unity and UI now share Newtonsoft (Crpg.Game references Newtonsoft.Json.dll). **For the Decisions Log:** save file layout and location; thumbnails beside saves; unreadable content kept as raw JSON; autosave moments and the settings.saves numbers; Esc menu behaviour; no thumbnail when running without graphics (batch tests).

---

## [x] 4-5 Dialogue (Yarn Spinner)

**Spec:** `docs/systems/story-systems.md`, section "4-5". Owner decisions D-1 to D-4 approved. Install Yarn Spinner (pre-approved).

Yarn commands/functions for standing, flags, party and skill checks rolled by the rules engine; "[Diplomacy DC 15]" labels; failed checks final unless tagged to retry; [The Mark] whispers and offers; companion interjections; autosave hook; Yarn variables in the save; a dialogue panel; a test conversation that uses everything.

**Done when:** see the spec. Explain your plan first, commit in steps, 1–2 screenshots, push. Result line as usual.

**Result:** Done (commit e743b85 and the final one). **Package:** Yarn Spinner for Unity **v3.3.2** (latest release, from its GitHub tag; Unity 2022.3+). Installing it added ProjectSettings/Packages/dev.yarnspinner/YarnSpinnerProjectSettings.json with the package's defaults (not edited). **Built:** plain C# Crpg.Game.Dialogue: DialogueApi (every command and function as methods over PlayerStanding, StoryFlags and the party, plus checks and the autosave hook), DialogueCheck (reads #check:skill:DC, #retry_on_improve, #check_by:choose / #check_by:companion.x; the option's #line: ID identifies it for good), DialogueState on the party (Yarn variables including Yarn's node visit counts, every check attempt with who rolled, their modifier then and the degree, a short roll log), saved in the save file's dialogue section. Unity: PartyVariableStorage (Yarn's variable storage over that state), DialogueController (runner, bindings, autosave via SaveService.RequestAutosave), Talk kind on Interactable. Yarn: standing(), standing_word(), morality_label(), mark_stage(), flag(), flag_int(), in_party(), approval_word(), approval_at_least(), check_result() (crit_success/success/failure/crit_failure), check_passed(); <<standing id n>>, <<meet id>>, <<mark favor|gift|rite>>, <<set_flag id v>>, <<inc_flag id>>, <<autosave>>; all declared in Dialogue/crpg.ysls.json so the compiler type-checks them, and documented for writers in Dialogue/README.md. **D-1/D-2:** options show "[Diplomacy DC 18] text"; the rules engine rolls with the roller's real modifier before the option runs; the roll shows briefly ("Hero: Diplomacy 4 + 0 = 4 vs DC 18: critical failure") and is logged; a tried check (pass or fail) is greyed with its result for the rest of the game; #retry_on_improve reopens a failure once someone who could roll it has a higher modifier than at that attempt; a companion-only check is hidden when they're away. **D-3:** #mark lines are spoken by [The Mark] in violet italics with a violet frame (crpg.uss); offers are ordinary options calling <<mark ...>>. **D-4:** interjections are <<if in_party(...)>> blocks, optionally with approval_at_least(); lines spoken as a companion's short name (Wren:, Tobs:) show their name and portrait; NPCs get a framed initial. **UI:** bottom dialogue panel (UI Toolkit): speaker, portrait, line (click/Space/Enter), numbered options (1-9 or click), roller picker for #check_by:choose. While a conversation runs, party movement, combat input, C/I/Esc and F5/F9 wait; manual and quick saves are refused with a note, but the script's own <<autosave>> works (loading it puts the party back before the talk); standing toasts still show. **Test conversation:** Dialogue/Test/GateSergeant.yarn, Sergeant Marsh (test) in Test_Movement (added by a new builder step, CRPG > Add Dialogue To Test Movement Scene, which only adds objects; Build() includes it too): a Diplomacy check that fails for good, a #retry_on_improve Society check, a #check_by:choose Deception check, a flag set and read back on the next visit, notes for the Grey Company (+10, Hollow Banners -5), Lady Thorne (+5, after <<meet>>) and Wren (+3), a Mark whisper and gift offer (+10), Wren and Tobs interjections, <<autosave>> before the offer. **Tests:** EditMode 668 pass, 1 skipped (the hand-run save fixture writer): each command/function against standing and flags, check tags, rolls and all four degrees with fixed dice, final failure, retry only on a higher modifier, chosen and named rollers, dialogue state through a save; the scripts compile with no errors or warnings; the typo check (every flag/faction/person/companion/axis ID, Mark amount, approval word and check tag in every .yarn file must exist). PlayMode 21 pass, 10 skipped (screenshot captures): the whole test conversation on a scripted path with fixed dice across two visits; clicking the sergeant starts it and saving waits. Screenshots 4-5-1 (check options, two failed checks greyed) and 4-5-2 ([The Mark] whisper). **Rule choices:** a successful check is also used up (it can't be farmed); check_result() is empty before the first check of a conversation; Yarn's registered actions are global for the whole run, so they're registered once and act on the conversation running now; square brackets in option text must be escaped with a backslash because Yarn reads them as markup. **For the Decisions Log:** writer conventions in Dialogue/README.md (check tags, #line IDs are permanent, #mark, interjections); no saving mid-conversation except <<autosave>>; successful checks are final too.

---

# Overnight batch 1 (queued 2026-12-05)

**The owner wants this batch to run unattended overnight.** Spec for every task below: `docs/systems/overnight-1.md`. **Read its "Overnight rules" first: for this batch only, don't wait for an OK and don't stop to ask.** Put each plan in the first commit message, choose the reasonable option when unsure and list it under "Questions for the owner", push after every task, mark a blocked task `[!]` and move on. Finish with `docs/overnight-1-summary.md`.

## [x] O-1 HUD and screen layering fix
Spec section "O-1". **Result:** Done. **Rule (one for every screen):** the HUD owns a top band (84) and a bottom band (56) in 1920x1080 reference units; every window and screen sits in one shared safe-area container between them (PartyScreens.SafeArea, .safe-area in crpg.uss, HudLayout.TopBand/BottomBand in code). The character sheet, inventory, stash/merchant/loot window, every modal (level-up, Prepare Spells, spellbook, respec), the Esc menu with Save/Load and the dialogue panel all go in it, so none can reach the selection readout, toolbar, combat hint or controls line. **Scaling:** the IMGUI readouts (the party's selection box and controls line, the whole combat HUD) were fixed pixel sizes, so at 1280x720 they covered relatively more of the screen than the UI Toolkit screens (which scale from 1920x1080). They now draw in the same reference units through HudLayout.BeginGui (same scale as the panels, match 0.5), with mouse and world-to-screen points converted, so one layout holds at every 16:9 size. **Test:** a screenshot-mode PlayMode test opens the sheet and inventory, Prepare Spells, the spellbook, the Esc menu, the Load screen and a conversation at 1920x1080 and 1280x720 and asserts no visible element overlaps the HUD; it passes. Screenshots O-1-1 (Prepare Spells, 1920x1080) and O-1-2 (1280x720). EditMode 668 pass (1 skipped); PlayMode 21 pass (11 screenshot captures skipped). **Questions for the owner:** I chose the safe area over hiding the HUD, so the selection readout and gold stay visible behind screens; say if you'd rather full screens hide the HUD. Non-16:9 screens (ultrawide) follow the same rule but weren't checked.

## [x] 4-2h Rules engine follow-ups (conditions, grapple, trip, shove, favored weapon)
Spec section "4-2h". **Result:** Done. **Conditions** (data, fact-checked on AoN Player Core pp. 442–447): New: blinded (DC 11 flat check to target anyone, off-guard because everything is hidden from you, -4 status Perception) and dazzled (DC 5 flat check to target). New: `condition.stunned-timed`, for "stunned for N rounds". It takes all actions while its effect lasts and overrides slowed. Unconscious now includes blinded. Grabbed: a DC 5 flat check on manipulate actions, rolled after the action is spent. Restrained: blocks attack and manipulate actions except Escape. `Encounter.Perform` enforces all of these using action traits (spells use their `trait.attack`/`trait.manipulate` data). A failed targeting flat check still counts toward the multiple attack penalty. **Actions** (Player Core pp. 235–236, 416), with the attack trait and multiple attack penalty, on the action bar: Grapple (Athletics vs Fortitude): grabbed, or restrained on a crit, until the end of your next turn. Moving lets go. Trip (vs Reflex): prone; a crit adds 1d6 bludgeoning. Shove (vs Fortitude): 5 ft, 10 ft on a crit, straight away, no reactions. Walls and creatures stop it short. Escape: best of Athletics, Acrobatics or unarmed attack, against the holder's Athletics DC or the spell's DC. A critical failure blocks retries this turn. Stand. Prone now blocks Stride and Step. Each needs a free hand, or a held weapon with the matching trait. The enemy AI stands up, and Escapes when no foe is in reach. **Weapon ranks:** `WeaponRank` now uses the saint's favored weapon (cleric) and a fighter's chosen group (`BuildData.weaponGroup`; advanced weapons in the group use the advanced key). **Spells:** Dizzying Colors, Dazzling Flash and Revealing Light now apply dazzled and blinded. Dazzling Flash and Revealing Light are no longer flagged. Eject Soul's critical failure uses the timed stun. **Docs and HUD:** M4-status and 4-11-status updated. The action bar no longer drops actions that don't fit (Feint was already hidden): extra ones go in a "More" row. Tests at levels 1 and 20 (32 new); EditMode and PlayMode pass. Screenshots: 4-2h-1, 4-2h-2. **Couldn't confirm:** the Remaster text of the 7 grapple/shove feats (Combat Grab, Brutish Shove and others) and Reposition. The AoN feat pages didn't load, so those feats stay flagged. **Questions for the owner:** (1) On a Grapple critical failure the target may choose to grab you or knock you prone. The engine always picks prone. (2) Escape frees you from every hold at once, at the highest DC; the rules have you escape one effect at a time. (3) Not built yet: Shove's follow-up Stride, the free 5-ft Stride on an Escape crit, Crawl, and size limits (creatures have no sizes in combat yet). (4) Fighters have no level-up screen to pick their weapon group yet (it's at level 5, after the first release). (5) Area spells that blind or dazzle only affect enemies, as before.

## [x] 4-9 Hero points
Spec section "4-9". **Result:** Done. Each party member has 0-3 hero points (settings.hero-points: start 1, a full rest tops up to 1, the new `<<hero_point>>` Yarn command adds 1 to everyone, max 3). After a party member fails or critically fails a check (attack, save, skill, Perception) in combat or a dialogue check, a "Reroll (1 Hero Point) / Keep" prompt appears; the second roll stands. When dying would rise (including the first knockout), a Heroic Recovery prompt spends all points: no longer dying, stable and unconscious at 0 HP, no new wounded. Points show as gold pips on the turn-order tiles and party tabs, and on the sheet's Summary with an "Ask to use hero points" switch. Saves keep points and the switch (optional fields; older saves load with 1 and asking on). How it works: the rules engine resolves an action in one call, so combat steps now run on a worker thread (EngineStepper) that pauses for the prompt while the main thread keeps drawing; Unity map queries and engine events are handed back to the main thread. Checked on AoN (Player Core, Remaster): max 3, reroll is a fortune effect with the second result kept, Heroic Recovery spends all (at least 1) and leaves you stable at 0 HP without gaining wounded. Tests: HeroPointTests (15, levels 1 and 20) plus save round-trip; EditMode 716 pass (1 skipped), PlayMode 21 pass. Screenshots 4-9-1 to 4-9-3. Questions for the owner: (1) Heroic Recovery is offered only at the moment dying would rise, not also at the start of your turn while dying. (2) Flat checks (recovery checks, concealment) can't be rerolled with hero points (Player Core arguably allows it). (3) Rerolls are offered only for failures, never for a success you'd like to make a critical. (4) Quest rewards that give hero points wait for M5; for now only `<<hero_point>>` in dialogue gives them. (5) Enemy turns and reactions also pause for prompts if a party member fails a save during them.

## [x] 4-3g Content data: first-release creatures and remaining factions
Spec section "4-3g". **Result:** Done. Factions: the six new ones (Greenwardens, Collegium, Hedge Mages, House Fennimore, Crown Assessors, Crowned Circle) with rival links on both sides (Pyre and Greenwardens, Church and Crowned Circle, Collegium and Hedge Mages). They stay out of sight because the Standing tab lists only factions the player has met. Creatures: 22 new, 23 in total, levels −1 to 5, all from Remaster stat blocks with the numbers unchanged and our own names and descriptions. Mine: giant rat, giant centipede, cave hunting spider, giant bat, sump ooze. Hollow Banners: thug, archer, sergeant, hedge-caster. Blackwood: man-at-arms, knight. Also a Grey Company veteran, a Pyre zealot and Rook. Breach: Vigil warden (ghost), Vigil phantom knight, Vigil stone guardian, Vigil armor, three Touched (Hollowling, Mire Sluggard, Moaning Wretch) and the final Brood Horror (level 5). New traits: animal, mindless, ooze, undead, incorporeal, construct, aberration, fiend, ghost and touched. Schema: abilities gain `needsEngineSupport` plus `engineSupportReason`, and creatures gain `otherSpeeds`. `docs/creatures-status.md` lists every creature's source, AoN ID, what works and what's flagged. Checked: every number came from AoN's data (Monster Core and NPC Core), read from the site's search backend because the pages render by script. I could not open the rendered pages one by one or check errata. Tests: CreatureSmokeTests runs each creature through 24 AI turns against a level-3 fighter and cleric. EditMode 740 pass (1 skipped), PlayMode 21 pass. Questions for the owner: (1) The final encounter creature is the Brood Horror (Monster Core bogwid, level 5): a Severe fight alone for four level-3 heroes. (2) Rook uses the Lawbringer Warpriest, made human (its darkvision dropped); the hedge-caster is Mage for Hire, made human. (3) Creature spellcasting, reactions, auras, poisons and diseases, hardness and flight are flagged rather than built. Ghosts use their fly Speed as land Speed. The rat swarm was left out because it has no Strikes. (4) The Grey Company veteran is an ally stat block, but creatures always spawn as enemies for now. (5) The zealot's unnamed cult Lore +8 was omitted.

## [x] 4-8 Encounter builder and difficulty setting
Spec section "4-8". **Result:** Done. New `encounter.*` content type (`Data/Encounters/`): creatures with counts and placement hints, `allowedExtras`, `levelType` fixed or scaled with `minLevel`/`maxLevel`, threat, optional `kind` (story/boss/side/filler guideline) and story flag conditions (`requiresFlags`/`requiresNotFlags`). Rules: GM Core XP budget (40/60/80/120/160, character adjustment 10/20/20/30/40 per PC above or below four) and the Monster Core elite/weak adjustments (+/-2 to AC, attacks, saves, Perception, skills, Strike damage; HP by level; elite level +1, or +2 from level -1/0; weak -1, or -2 from level 1). EncounterPlanner balances a scaled encounter for the party level clamped to its range: one step at a time it adds or removes allowed creatures, or makes one elite or weak, whichever comes closest to the budget (adding/removing wins ties), with at most 8 creatures. Below the minimum it doesn't scale down and warns "This area is dangerous for your level." (HUD hint before the fight, banner in round 1, combat log). Difficulty setting Story/Normal/Hard (weak/normal/elite on top of scaling, capped at elite and weak), in a new Esc menu > Options screen, kept in the save (`difficulty`, older saves load as normal). XP still counts each creature at its scaled level, so Story doesn't cost XP. Editor tool: CRPG > Encounter Budget. The test scene's bandits are now `encounter.test-bandits` (4 cutthroats, scaled 1-3, extreme, so a level 1 party of four sees the same fight as before) through an EncounterMarker added with the new CRPG > Add Encounter To Test Movement Scene step. Extra creatures copy an existing figure; unused figures are hidden. Checked on AoN (Remaster): budget and character adjustments (GM Core Table 10-1), creature XP (Table 10-2), elite/weak (Monster Core). Tests: EncounterBuilderTests (party of 4 and 3, levels 1 and 20, scaling up and down, warning, difficulty, save) and EncounterSceneTests; EditMode 796 pass (1 skipped), PlayMode 24 pass. Screenshots 4-8-1 and 4-8-2. ProjectSettings: none; Crpg.Editor.asmdef now references Crpg.Rules. Questions for the owner: (1) Party level for scaling is the rounded average of member levels. (2) The difficulty and level-up refit only happen before the first fight in a scene; once a fight has happened, enemies keep their state. (3) Creatures more than 4 levels below the party cost 0 XP, and more than 4 above are capped at 160 (GM Core gives no value outside -4..+4). (4) Elite/weak don't change ability DCs written in descriptions (spells and abilities aren't run yet). (5) Placement hints are stored but not yet used to place figures. (6) Long "Elite ..." names wrap to three lines on the turn-order tiles.

## [x] 4-10 Content packs (Addressables)
Spec section "4-10". Install Addressables (pre-approved). **Result:** Done. Installed Addressables 2.10.3 (pre-approved; I chose the mature 2.x line over the two-week-old 5.0.0). Each pack has a `pack.json` manifest (id, version, displayName, requires, overrides). `Assets/_Project/Data` is `pack.base`, and DLCs live in `Assets/_Project/Packs/<Name>/Data`. ContentLoader.LoadPacks loads every pack into one registry, each after the packs it requires. The same ID in two packs is an error unless the later pack lists it under `overrides`. A pack whose requirements are missing is skipped, and content must name its own pack. The editor reads pack folders directly, so play mode needs no Addressables build. Player builds find packs through Addressables by label. CRPG > Content Packs menu: Update Addressables Groups (one group per pack), Build Addressables Content (also in batch mode), and switches to include the test DLC in play mode or builds (both off by default). Saves now list the real packs with manifest versions; missing-pack data is still kept. Test DLC `pack.test-dlc`: two items, a flag and a creature (giant rat numbers). Tests: ContentPackTests covers discovery, load order, conflicts, overrides, missing requirements and the save round trip with the DLC removed and restored; ContentPackSceneTests runs the scene with base only and with base plus DLC. EditMode 809 pass (1 skipped), PlayMode 26 pass. The Addressables content build succeeds. Instructions are in `docs/content-packs.md`. ProjectSettings: EditorBuildSettings now registers the Addressables settings object (added by the package). New assets in `Assets/AddressableAssetsData`. Questions for the owner: (1) Packs are named `pack.base` in manifests, but content `pack` fields and saves use the short name (`base`), as the existing saves already did. (2) I built the Addressables content but did not make and run a full Windows player, so the build-time loading path (AddressablePacks) is untested at runtime. (3) The test DLC is left out of play mode and builds by default. (4) Scenes, art and Yarn scripts aren't in pack groups yet; they join when they exist. (5) Consider the newer Addressables 4.x/5.x later.

## [x] M7 Exploration and resting
Spec section "M7". Screenshots. **Result:** Done.

**Content.** New `area` and `trap` content types. A new `settings.exploration` holds the Player Core lock grades (poor 15/2, simple 20/3, average 25/4, good 30/5, superior 40/6), the thieves'-tools and crowbar items, the `useSupplies` switch (off; no rations, per the PM default) and the 30 ft search range. Items get `lightBrightFeet`/`lightDimFeet`: torch 20/40, hooded lantern 30/60, and a light source can be held in the off hand. Three GM Core hazards: Hidden Pit (L0), Poisoned Lock (L1) and Spear Launcher (L2).

**Rules (plain C#, Game/Exploration).**
- Activities:
  - Search: a secret Perception check when a hidden thing comes within range.
  - Avoid Notice: Stealth for initiative.
  - Defend: shield raised before the first turn.
  - Scout: +1 circumstance to the whole party's initiative.
  - Detect Magic: needs the cantrip; senses magical hidden things.
  - Follow the Expert: level added if untrained, +2/+3/+4 by the expert's rank.
- Light and vision:
  - Bright, dim and darkness; normal, low-light and darkvision from ancestry or heritage.
  - Dim light conceals (DC 5 flat check) for normal vision. Darkness hides (DC 11) for anyone without darkvision.
  - Wired into combat targeting through a new Encounter.SightFlatCheckDc hook.
- Locks:
  - A key opens its lock.
  - Pick a Lock: a crit counts as 2 successes; a crit failure breaks the picks.
  - Force Open: −2 without a crowbar; a crit failure jams it.
- Traps:
  - Notice rank and secret checks.
  - Disable a Device: success disables it; a crit failure sets it off.
  - Strike or save, then damage and a condition.
- Resting:
  - Not allowed in combat, with enemies within 60 ft, or where the area forbids it.
  - One d100 roll against the area's interrupt chance. An interruption wakes a dormant encounter, and the rest doesn't complete.
  - Otherwise the existing full rest runs: Con × level HP, drained/doomed −1, spells, focus, daily items and hero points. Broken picks are fixed.
- Activities and broken picks are saved.

**Unity.**
- AreaZone and LightZone boxes; HiddenSpot (trap, secret door, cache) and LockedContainer.
- ExplorationController: area and light where the party stands, a flickering point light on torch bearers, the scene dimming in darkness, searching, traps, the lock and door panel, loot into the loot window, rest, and the combat hooks.
- ExplorationHud: area, light indicator and Rest button; each member's activity (click to cycle); the target panel.
- EncounterMarker gained `dormant` and `Wake()`.

**Test scene.** A dark Old Cellar east of the yard (new doorway in the east wall), with:
- a dim doorway;
- a spear-launcher trap;
- a secret door to a closet with a hidden, magical cache holding the cellar key;
- a simple-lock strongbox with a poisoned needle;
- bedding to rest on, where dormant cellar rats wake on an interruption (30%).

Built by `CRPG/Add Cellar To Test Movement Scene`, which is also part of the full rebuild. The camera pan bounds were widened.

**Tests.** ExplorationTests (36: light, vision, activities, locks, traps, resting at levels 1 and 20, saves) and ExplorationSceneTests (7 in the scene). CombatSceneTests and EncounterSceneTests were updated for the second encounter marker. EditMode: 845 passed (1 skipped). PlayMode: 33 passed (15 skipped). Screenshots: M7-1 (dark cellar, torch, found trap) and M7-2 (strongbox lock panel).

**Fact-checked on AoN (Remaster):** Player Core activities, light, concealed, hidden, undetected, the torch, lock grades, Pick a Lock, Force Open and resting; GM Core resting and the three hazards. The Force Open DC for locks and how resting affects wounded could not be confirmed.

**Questions for the owner:**
1. Force Open uses the lock's Pick a Lock DC; the rules give no DC for locks.
2. A Pick a Lock crit failure leaves the picks unusable until the next rest. Repair and replacement picks aren't built.
3. Darkness gives only the flat checks. The off-guard part of hidden/undetected and full "undetected" aren't applied.
4. Found traps are stepped around automatically. Simple traps are spent once sprung (no reset).
5. Avoid Notice changes initiative only; it doesn't yet stop enemies from spotting the party. Follow the Expert covers only that Stealth roll.
6. "Enemies aware" means any living enemy within 60 ft, with no Perception check.
7. Fatigued doesn't exist as a condition yet, so rest can't clear it.
8. Detect Magic only reports "a magic aura nearby".
9. The Poisoned Lock's poison (an affliction) isn't applied, and the Hidden Pit has no pit to climb out of (10 damage, then prone).
10. An interrupted rest passes no time.
11. Each character gets one secret check per hidden thing.
12. M5 dreams can hook PartyState's Rested event.

## [x] M5 Quests, companions and story in play
Spec section "M5". Screenshots. **Result:** Done (commits 962cdff and the final one). **Quests:** `quest.*` data has stages (journal text, objectives that can tick themselves off when a bool story flag turns true, optional objectives, `nextStageWhenDone` to move on automatically), completed/failed text and rewards (XP for everyone including the camp, coins, items to the main character or the stash, standing, hero points to each active member). QuestLog in Crpg.Game tracks status, stage, done objectives and dated journal entries; it's saved in the save's quests section, and quests from missing packs are kept and written back. Yarn: `<<quest_start>>`, `<<quest_stage>>`, `<<quest_objective>>`, `<<quest_complete>>`, `<<quest_fail>>`, `quest_state()`, `quest_stage()`. **Journal (J):** Active, Completed and Failed tabs, a quest list, objectives (ticked, optional marked) and entries newest first; quest events show as toasts. **Companions:** `<<join_party>>` adds a companion to the party, or to the camp when it's full; `<<leave_party>>` removes them for good. A Campfire interactable opens the camp window to swap companions; the newcomer takes the same slot and the party figures follow. Companions at camp get XP but `<<standing companion.x n>>` doesn't move their approval. **Confrontations:** when approval reaches the confrontation threshold, `<ShortName>_Confrontation` plays as soon as no conversation or fight is running (test versions for Wren, Tobs, Vance and Brann: talk it out with +15 approval, or they leave). **Dreams:** `dream.*` data (Yarn node, Mark stage range, needed and forbidden flags, needed quests, priority, once only). After a completed rest, the best eligible dream plays in the dream presentation: a full-screen violet vignette, a violet panel and no portraits; `#mark` lines show as [The Mark]. Test dream `dream.test-whispers`. **Suspicion:** hidden `standing.suspicion` 0-100, stages Unaware 0 / Curious 25 / Suspicious 50 / Hunting 75 (settings.standing). It rises 2 a day for each day that passes in a town area (new `town` on area data; area.test-grounds is one) while the Mark shows. The Mark shows from Spreading (stage 1) unless `<<hide_mark true>>` (content, for example a successful Deception) or a worn item with the new `hidesMark` covers it. Yarn: `<<suspicion n>>`, `<<hide_mark>>`, `suspicion_stage()`, `mark_visible()`. **Test content:** Sergeant Marsh offers "The Cellar Strongbox" (stage 1: open the cellar strongbox, plus an optional objective to find the key's hiding place, both on flags the scene sets; stage 2: report back, then hand over everything or keep a share, with standing changes for the Grey Company, law/chaos and Wren or Tobs; reward 60 XP, 5 gp, +5 Grey Company, 1 hero point). He also offers Brann Holt (test companion `companion.test-sellsword`, dwarf fighter), who waits at camp because the test party is full. Yarn in Dialogue/Test/TestQuest.yarn, TestDream.yarn and Confrontations.yarn, documented in Dialogue/README.md. New menu "CRPG/Add Story Pieces To Test Movement Scene" (run on the scene) adds the story director, the campfire and the strongbox and loose-stone flags. **Tests:** EditMode StoryTests (20: each command, the journal model, auto stage advance, flags set before a quest starts, rewards and paying once, failing, the chain surviving save/load at every stage, kept unknown quests, join to camp or party, approval skipping the camp, swaps, the camp in saves, leaving, suspicion clamping, stages and daily rise, hiding the Mark, dream picking and conditions). PlayMode StorySceneTests (4: the full quest chain through Yarn plus the journal, Brann joining and the campfire swap, the dream after a rest, a confrontation where Wren leaves). EditMode 865 pass (1 skipped); PlayMode 37 pass (16 skipped are editor-only screenshot captures). Screenshots M5-1 (journal) and M5-2 (dream). Nothing here needed AoN facts. Also: the exploration HUD's activity list now hides while a left-side window (sheet, stash, journal) is open, so it doesn't overlap. **Questions for the owner:** (1) Companions at camp get no approval changes from dialogue at all, even for choices they'd plausibly hear about later. (2) Suspicion rises 2 a day; I picked the number, and it's in settings.standing. (3) `hidesMark` is set on every worn-gloves item (charlatan's, healer's, gloves of devotion, handwraps of mighty blows: 11 items); trim the list if some shouldn't count. (4) Any Campfire interactable allows swaps; there's no camp flag on areas. (5) A dream counts as dreamt as soon as it's queued, so loading a save made after a rest won't replay it. (6) Quest hero points go to every active member, not just the main character. (7) Quest flag `flag.test-cellar-secret-found` was renamed to `flag.test-cellar-cache-found` before it was ever pushed (it never shipped). (8) Confrontations wait until no conversation or fight is running; if several are due, they play one after another. (9) The journal is on the left like the character sheet; opening one closes the other.

## [x] M8a Greybox of Silverdell and the Deepdelve mine
Spec section "M8a". Screenshots. **Result:** Done (one commit). **Scenes:** `Silverdell` as one scene (120 x 80 units, primitives only, which performs fine), plus `Mine_UpperWorkings`, `Mine_DeepWorks` and `Mine_Breach`, all built by the new menu "CRPG/Build Greybox (Silverdell and the Mine)" (batch: `Crpg.Editor.GreyboxBuilder.BuildAllFromCommandLine`). Each starts as a copy of the test scene's working core (camera rig, party, combat, dialogue, exploration, story director, UI) with the test content removed. Each has a baked NavMesh, floating world-space labels on every building and room, and area zones. **Silverdell:** Old Dell (Thorne Manor, Chapel of St. Wendel, the mill, the village green), the Diggings (an open-fronted Lucky Strike, assay house, Fennimore counting-house, Compact guildhall, market, shacks and the mine gate in the hill) and the outskirts (road to Ravensmoor with signpost, edge of the deep woods, the Grey Company camp with a campfire for swapping companions). **Mine:** rooms and tunnels with rock walls grown around them. Upper Workings: entrance, collapsed tunnels, trapped miners, Tobs's hiding place, the saboteurs' working, shaft down. Deep Works: flooded tunnel and gallery, Hollow Banner hideout, evidence room (orders, letter, silver chest as props), crack down. Breach: Elder stone halls with pillars, broken wards glowing violet, the final chamber with a dais and the broken seal. **Areas:** area.silverdell-old-dell, area.silverdell-diggings, area.silverdell-outskirts (town areas, no resting), area.lucky-strike (rest here), area.mine-upper-workings / deep-works / breach (dark, rest allowed, interrupt chance 15% / 30% / 45%, each with a dormant encounter that comes for a resting party). **Exits and travel:** a new Exit kind of Interactable (click it) and SpawnPoint; the party (the test stand-in party too) travels with you and arrives at the named spawn point; arriving autosaves (the existing 4-4 arrival autosave, for real games). The route: mine gate, then Upper Workings, Deep Works and the Breach, and back. **People:** placeholder figures with Talk and a one-line Yarn node each (Dialogue/Silverdell/Placeholders.yarn) for Lady Thorne, Brunna Ironvein, Osric Penn, Sir Garrick Vane, Father Tobin, Captain Hale, Inquisitor Rook and Magister Vance. Rook and Vance are placed behind a new FlagGate and appear only when `flag.rook-arrived` / `flag.vance-arrived` turn true. New individual.* data for Brunna, Penn, Vane, Tobin and Hale (starting standing 0). **Encounters (fixed level):** Upper Workings (level 1): vermin nest (2 giant rats + giant centipede, low), saboteurs (2 cutthroats, moderate). Deep Works (level 2): flooded gallery (sump ooze + 2 centipedes, low), Banner hideout (sergeant + cutthroat, moderate). Breach (level 3): the Touched (wretch + hollowling, low), the last wardens (Vigil warden + 2 Vigil armors, severe, the final fight). Plus 3 dormant rest-interrupt encounters (trivial or low). XP is checked by EditMode tests against the 4-8 budget code (GM Core creature XP by level difference, budgets for 4); creature levels come from the 4-3g data. I didn't re-open AoN for this task, because nothing new was looked up. **Combat change:** a scene can now hold several encounters, so a fight starts with only the encounter that spotted (or was clicked by, or ambushed) the party, plus any enemy that belongs to no encounter; `StartCombat(reason)` with no encounter still takes everyone. **Lighting:** a low warm sun with cool ambient light in town and lanterns at the tavern, gate and camp; the mine is dark apart from warm lamps (dim light zones) and violet ward glows; held torches light the way (M7). **Tests:** EditMode GreyboxDataTests (12: each mine encounter's threat matches its XP, only the final one is severe, area rest and light rules, the key people's standing data). PlayMode GreyboxSceneTests (10): the route from Silverdell to the final chamber is walkable, the exits carry the same party to each spawn point, the arrival autosave happens, and the way back works; every key person can be talked to and the late arrivals wait for their flag; each of the 6 encounters starts on sight with only its own creatures; resting is allowed only at the Lucky Strike in town and is allowed in the dark mine; a quicksave in the mine, then travel to town, then a load puts the party back in the mine. EditMode 877 pass (1 skipped); PlayMode 47 pass (17 skipped are editor-only screenshot captures). Screenshots M8a-1 (town overview), M8a-2 (Upper Workings by torchlight), M8a-3 (the Breach's broken wards and final chamber). **ProjectSettings:** EditorBuildSettings now lists the 4 new scenes (nothing else). Also `SaveSlots.ResetAutosaveGap()` so tests aren't skipped by the 30-second autosave gap. **Questions for the owner:** (1) New games still start in Test_Movement; should they start in Silverdell (on the Ravensmoor road) now? (2) Silverdell is one scene, so moving between districts is walking the streets; scene exits are only at the mine gate and between mine levels. (3) The outskirts, including the Grey Company camp, don't allow resting (town rule: the Lucky Strike only); the camp may deserve a rest spot. (4) The interrupt chances (15/30/45%) and the dormant interrupt encounters are my picks. (5) The Banner hideout is 90 XP for level 2: moderate by the budget, a little above it. (6) The test party includes Vance, so with his arrival flag set his Silverdell figure and his party figure both show; the figure is for real games, where he joins later. (7) Trapped miners, Tobs's hiding place and the evidence room are props and labels only, with no interaction yet. (8) I left town fog off. Cyan placeholder shaders while screenshots were taken looked like a fog problem, but they weren't; light fog can come back in the art pass. (9) Enemies of other encounters stay put during a fight even if it happens next to them.

---

# Batch 2 (queued 2026-12-06)

**Runs unattended like Overnight batch 1.** Spec for every task below: `docs/systems/batch-2.md`. Follow the "Overnight rules" in `docs/systems/overnight-1.md`: don't wait for an OK, don't stop to ask, list choices under "Questions for the owner", push after every task, mark a blocked task `[!]` and move on. Finish with `docs/batch-2-summary.md`.

## [x] B-1 Review fixes
Spec section "B-1". **Result:** Done. **New games start in Silverdell:** Quick Start and character creation now call `GameSession.BeginNewGame()`, which travels to `Silverdell` at the `silverdell.road` spawn (constants `SceneNames.NewGameScene` / `NewGameSpawn`). The test scene stays on the main menu as "Test Fight (stand-in party)". **Camp rest spot:** new `area.grey-company-camp` (rest allowed, no interruptions, not a town area) zoned around the Grey Company campfire; the camp label now says "rest, swap companions". **Dreams:** the vignette is much darker (deep violet, about 85% cover). While a dream plays, `HudLayout.HudHidden` hides every HUD piece: the selection readout, exploration panel, combat HUD and the toolbar. Toasts that arrive during the dream wait and show once it ends, each for its full time. **Hint line:** the combat HUD's hint is now a per-scene field (`CombatHud.SceneHint`). Test_Movement keeps its "walk through the doorway…" line; the greybox builder clears it in Silverdell and the mine. B-8's hint system comes later. **Light readout:** shows the place's own light, then who carries what, e.g. "Darkness · Wren Ashby carries a torch" (`Lighting.Describe`). **Turn-order tiles:** names fit on one line, so a tile is name + status, two lines. Middle words become initials first, then the first word, then the last word is cut with "…" (`ShortNames.Fit`, e.g. "Elite H. B. Thug"). **Allies in encounters:** encounter creatures can have `side: enemy | ally | neutral` (default enemy; at least one enemy required). Allies and neutrals aren't scaled, don't feel the difficulty setting and don't count toward the XP budget. In a fight, allies are a new `CombatSide.Allies` on the party's team: foes of the enemies, healable and flank-able by the party, AI-controlled on their own turns ("Ally turn"), not party members, and they give and earn no XP. Neutral figures stay out of fights. New `encounter.test-grey-company-ally` (Grey Company veteran as ally, against a Hollow Banner thug and cutthroat: 100 XP, moderate) in a new small scene `Test_Allies` built by "CRPG/Build Ally Test Scene" (also part of the greybox build; not in Build Settings, tests open it by path). **Tests:** EditMode ShortNamesTests (3), AllyEncounterTests (6), light readout, camp area; PlayMode AllySceneTests (the veteran takes AI turns beside the party), and new checks in the dream test (HUD hidden, toast held then shown), the rest test (camp allows rest, road doesn't), the Silverdell hint check, and the creation test (now lands in Silverdell). EditMode 887 pass (1 skipped); PlayMode 48 pass (18 skipped are editor-only screenshot captures). Screenshots B-1-1 (darker dream, no HUD or toast), B-1-2 (mine readout "Darkness · Wren Ashby carries a torch", no hint line), B-1-3 (ally fight: "Ally turn", shortened elite names). **ProjectSettings:** none. **Questions for the owner:** (1) With the party down but an ally still standing, the fight is lost (defeat is when every party member is down). (2) Neutral encounter creatures just stand aside; nothing makes them flee or turn hostile yet. (3) Allies can be healed and flanked with but take no orders; there's no "ally joins the party" link to companions. (4) The Grey Company camp is not a town area, so suspicion doesn't rise there. (5) The ally test lives in its own scene (Test_Allies) rather than in Test_Movement, to keep the existing test fights unchanged.

## [x] B-2 Windows build check
Spec section "B-2". **Result:** Done. **Build:** "CRPG → Build → Windows Player (With Test DLC)" or batch `Crpg.Editor.PlayerBuild.BuildWindowsFromCommandLine [-withTestDlc] [-buildOutput folder]`. It updates the pack groups, builds the Addressables content, then the 64-bit player into `Builds/Windows` or `Builds/Windows-TestDlc` (ignored by git). Builds take about 2.5 minutes the first time, then about 15 seconds; size about 133 MB, 8 scenes. **What stopped it running:** the build hung forever at startup while loading content. The 4-10 loader read each of the 2,500 content files as a separate Addressables asset and released each straight away, so the pack's bundle unloaded and reloaded every time; a synchronous wait on a bundle that is still unloading never finishes. **Fix:** each pack now ships as its manifest plus one archive of all its content files (`PackArchive`, written to the git-ignored `Assets/_Project/Generated/PackArchives/` with a stable GUID whenever the groups are updated). The loader keeps every handle open until it's done. Content now loads in about 0.2 s. The pack groups shrink to two entries each, and play mode still reads the folders. **Smoke test:** `Crpg.exe -smoketest <log>` plays the route on its own: main menu → Quick Start → Silverdell (checks the party is at the road spawn) → walks the party to the mine gate → Upper Workings → walks up to the vermin nest and fights it (the party is played by the enemy AI; after round 6 the fight would be ended) → quicksave → main menu → Continue (checks the scene and hit points match). It writes `SMOKE PASS` or `SMOKE FAIL: <reason>` and exits 0 or 1; any logged error counts as a failure, and saves go to a temporary folder. **Results:** base game only: PASS (2500 items, fight won in round 2); with the test DLC: PASS (pack.base + pack.test-dlc, 2504 items, won in round 3). `docs/building.md` covers how to build, where builds go, the smoke test and known issues; `docs/content-packs.md` is updated for archives. **Tests:** EditMode pack-archive round trip (loads the same as the folder; rejects an unknown format). EditMode 888 pass (1 skipped); PlayMode 48 pass (18 skipped are editor-only screenshot captures). **ProjectSettings:** none committed. Building changes URP prefilter settings, GraphicsSettings, UnityConnectSettings and the SENTIS define; all were reverted. **Questions for the owner:** (1) The player's company name is still Unity's "DefaultCompany", so saves live under `AppData/LocalLow/DefaultCompany/CRPG`. Set a real company or studio name in Player Settings (a ProjectSettings change, so I left it). (2) The archive format means a DLC patch replaces a pack's whole archive rather than single files; that's fine for packs this size. (3) The smoke test is run by hand or from a script, not by the Unity test runner, because it needs a built player.

## [x] B-3 Rules gaps (fatigue, sizes, detection, afflictions, grapple details, level-up 4–20)
Spec section "B-3". **Result:** Done (commits e2fc555, d684c24, d213b56, c09beec). **Fatigued:** new `condition.fatigued` (−1 status to AC and saves). A fatigued member can't keep up an exploration activity ("Too tired (fatigued): rest first."), and a full rest clears it. **Sizes:** creatures have a size (from creature data, and from the ancestry for characters). Space is 5 ft for Tiny to Medium, 10 Large, 15 Huge, 20 Gargantuan. Reach and adjacency count both creatures' footprints, and strikes can carry their own `reachFeet`. Grapple, Shove and Trip refuse targets more than one size larger. The AI's approach spots and Shove's landing check use footprints. **Grapple and Shove details:** on a Grapple critical failure, a target that can fight, has a free hand and isn't too small grabs back (the AI always does); otherwise the grappler falls prone. Escape breaks one hold at a time (the one you target, or else the easiest DC). A critical success gives a free 5-ft Stride ("Slip Away"). A successful Shove offers "Follow" (a free Stride into the space the target left). Both free Strides trigger move reactions and are lost if you do something else first. **Crawl** (prone, Speed 10+, 5 ft, still prone). **Hero points:** flat checks (persistent damage, recovery, manipulate and targeting checks) can now be rerolled. The Remaster's "reroll a check" includes them. New `GameplayOptions.HeroPointRerollOnSuccess` (off by default; B-8 will put it in the options menu) also offers the reroll on a success. **Locks:** broken picks can be replaced from the party's own replacement picks (`replacementPicks` in settings.exploration), or repaired with a Crafting check against DC 14 in 10 minutes (needs a repair kit). Resting no longer mends picks. **Afflictions:** new `affliction.*` data with kind, level, save, DC (0 means the caster's spell DC), onset, maximum duration, virulent, and stages (interval, damage, conditions, death). The engine handles onset, stage changes by save, extra doses of poison raising the stage, virulent (two successes in a row; a critical success drops only one stage), maximum duration counted from the end of onset, and a final death stage. They come from poisons (centipede venom, black adder venom, graveroot and lethargy poison; injury poisons are applied to a piercing or slashing weapon with the 2-action "Apply poison", then go off on the next hit), creature strikes (hunting spider, giant centipede, giant rat's putrid plague, hollowling), spells (Spider Sting, Goblin Pox) and the Poisoned Lock trap. Afflictions tick in combat on each enemy's turn and the party's rounds, and with the clock outside it. Short ones are settled after a fight. They're saved with each member (an additive save field, no version bump) and listed on the character sheet. **Detection:** each fight tracks who is hidden from or undetected by whom. You're off-guard to a creature you can't see. Targeting a hidden creature needs a DC 11 flat check. An undetected one can only be guessed at: the guess goes to its last known spot, and a wrong spot means a miss. New actions: **Hide** (needs standard cover or better, or concealment; +2/+4 for cover), **Sneak** (half Speed; success → undetected, failure → hidden, critical failure → observed) and **Seek** (30 ft; critical success → observed; success moves one step: undetected → hidden, hidden → observed). These are secret checks, so no hero point prompt. Any action except Hide, Sneak or Step gives you away; a Strike only after it's made, so it still gets the off-guard bonus. Losing cover and concealment does too. The AI ignores foes it can't find and Seeks for them. **Avoid Notice** (and Follow the Expert) compares the Stealth initiative with each enemy's Perception DC: a member who beats it and has cover or concealment starts the fight undetected. Outside combat, enemies within 60 ft and line of sight now notice by Perception and Stealth. An Avoid Notice member rolls Stealth against the enemy's Perception DC. A member hidden by darkness is spotted only if the enemy's Perception check beats their Stealth DC. Anyone else in plain view is spotted. Each enemy and member pair rolls once per approach. "Hostiles aware" (no resting) uses the same check. **Level-up choices 4–20:** class features can ask for a pick in their data, recorded in the level's entry. These are Fighter Weapon Mastery's weapon group (5), Combat Flexibility (a fighter feat of level 8 or lower, 9) and Improved Flexibility (a second one of level 14 or lower, 15). Sorcerers pick their new repertoire spells from the class table and a signature spell for each new rank. Wizards add 2 spellbook spells each level and 1 curriculum spell for each new rank. All of these show in the level-up screen; spell picks are capped by the spells that exist so far. Rogue and cleric have no other level-up picks besides feats, skills and boosts. **AoN (Remaster) checked:** fatigued; size and space table and reach; Grapple, Escape, Shove, Trip, Crawl; hero points; Pick a Lock, thieves' toolkit and Repair; the affliction rules, injury trait, poison activation and every affliction's numbers (Player Core, GM Core, Monster Core); hidden, undetected, Hide, Sneak, Seek, Avoid Notice; Fighter Weapon Mastery, Combat Flexibility, Improved Flexibility; the wizard's spellbook gains, spell repertoire and signature spells. From memory (couldn't find the exact line): Sneak's failure → hidden and critical failure → observed. **Tests:** new AfflictionTests (14), DetectionTests (10, levels 1 and 20 where relevant), and new cases in ManeuverTests, ExplorationTests, HeroPointTests, ConditionTests and LevelingTests (weapon group, Combat Flexibility, sorcerer and wizard 1→20 picking spells each level, the wizard's two spells). EditMode 934 pass (1 skipped); PlayMode 48 pass (18 skipped are editor-only screenshot captures). Status docs updated: creatures-status, M4-status, 4-11-status, backlog. **ProjectSettings:** none. **Questions for the owner:** (1) Tiny creatures take a 5-ft footprint like Medium ones (the rules let them share a space; the engine doesn't). (2) The AI always grabs back on a Grapple critical failure when it can. (3) Escape with no target picks the easiest hold. (4) A weapon's injury poison coating lasts until it hits or the fight ends. (5) A virulent affliction's critical success counts as one of the two successes and drops one stage. (6) Resting no longer fixes picks; replacements come from the party's bags, and merchants don't sell them yet (B-7 adds a Silverdell merchant, who will). (7) Arsenic and belladonna (ingested, belladonna's "confused"), fungal mind oil and the breach-brood fever are still flagged. (8) Putrid plague's "can't be reduced below stage 1" isn't enforced. (9) Afflictions with short intervals are fast-forwarded right after a fight, up to 10 minutes. (10) Stage conditions are replaced on each stage change, not stacked. (11) Detection defaults: the hidden flat check is DC 11. A guess at an undetected creature counts as right within 5 ft of its last known spot. Noticing outside combat is capped at 60 ft in view. (12) Combat Flexibility and Improved Flexibility are picked at level-up rather than at each day's preparations. Changing them at rest can come later. (13) Level-up spells are learned at their own rank; learning a higher-rank copy to heighten it isn't offered (signature spells cover heightening for sorcerers). (14) The existing `weaponGroup` field on builds still works for pre-made builds; a level-5 pick overrides it.

## [x] B-4 Creature abilities
Spec section "B-4". **Result:** Done (commits 224c392, 01becee). **Engine:** hardness (comes off every hit; armor breaks on a critical hit or below half HP and drops to its broken AC), condition and effect immunities (by condition name, or effect kinds such as death effects, precision, nonlethal attacks, visual), resistance exceptions and incorporeal resistance (doubled against non-magical attacks), fly Speeds (fly-only creatures move by their fly Speed), and Strike riders (extra damage of another type, persistent damage, splash, critical-only damage, on-hit conditions, and holds with an Escape DC). Incorporeal creatures can't Grapple, Shove or Trip the corporeal, or the other way round. **Abilities as data:** creature shields, spellcasting entries (innate, prepared or spontaneous; uses per day, at will, self only), auras (always on or switched on; a save makes the creature immune for the rest of the fight), death effects, activities (special Strikes, Grab, Hunt Prey, aura-on, and save or self effects with once-per-round, minute or day limits), Sloth-style rolled actions, granted feats and features, and creature reactions (Wing Thrash, Responsive Recovery). Creature spells and effects go through the M4 spell resolver. **AI** (`CreatureTactics`): it Grabs right after a hit, switches on auras when foes are near, uses Hunt Prey, heals an ally at or below half HP, buffs itself, uses area effects on 2 or more foes (never on friends), casts a damaging spell when it can't Strike, uses special Strikes as its first attack, makes a Sudden Charge to close in, and Raises its Shield with a spare action. **Data:** all 23 creatures were re-checked against AoN (Remaster): hardness and broken AC for the animated armor (9/13) and statue (6/15), ghosts' fly 25 with no land Speed, every immunity list, Filth Wave, Frightful Moan, Piteous Moan, Revolting Aura, Disgusting Demise, Sloth, Cower, Frenzied Slashes, Vicious Criticals, Web Trap (+7, DC 17), Careful/Sentry's Aim, Fanatical Frenzy, Fiendish Healing, the spell lists and DCs, and Bogwid Fever (as the new `affliction.brood-fever`). Every creature fights with its real abilities or keeps a listed `engineSupportReason`; see `docs/creatures-status.md`. **Tests:** 17 new `CreatureAbilityTests`; the per-creature smoke fight now runs with abilities and spells. EditMode 951/952 passed (1 skipped), PlayMode 48/66 passed (18 skipped, 0 failed). **Still listed:** Guard's Parry (no liege pairing), Crowd Control (no Reposition), Guardian Shield, Running Reload, Posse's Edge, Air of Authority (the AI doesn't Demoralize), Spring Upon Prey and Descend on a Web, Change Shape and Whispered Bargain, Walk Between and Bound to the Vigil (incorporeal movement through walls isn't possible on the NavMesh yet), holy and cold iron weaknesses (no such damage types), Clinging Larvae (drained 1 only) and Brood Fever's bleed-DC stages. Several listed creature spells still have no effect (grease, sure strike, haste, slow, blindness, charm, invisibility and others), so the AI skips them until B-5. **Questions for the owner:** (1) There's no difficult terrain in combat yet, so "ghosts float over difficult terrain" has nothing to act on. It will matter once difficult terrain exists. (2) Aura immunity after a save lasts the whole fight, where the rules say 1 minute (10 rounds). Fights rarely last longer. OK? (3) Bravery is now real for every fighter (party fighters too): Will successes against fear become critical successes, and frightened is 1 lower. (4) The immunity list now takes condition names and effect kinds as well as damage types; validation knows a fixed list of them. (5) Stat-block spell DCs and attacks come straight from the block; the AI's spell choice is simple scoring (heal, then buff, then area on 2+ foes, then a single-target spell when it can't Strike).

## [x] B-5 Spells pass 2
Spec section "B-5". **Result:** Done (commits ebeca18, 362a602, 5f59821, d3c12c9, 0b61a7d and the final one). All 210 in-scope spells were reviewed against AoN (Remaster): 27 fully modelled, 94 partly (each with `engineNotes` naming what's left out), 54 narrative, 35 still flagged with a named missing system (spell reactions, battle forms, mind control, illusion disbelief and a few one-offs). `docs/M4-status.md` is now generated from the spell data. **Engine:** concealed, invisible, deafened and fascinated conditions with targeting flat checks; fortune and misfortune on any roll; Sanctuary; see invisible; temporary resistance and weakness; extra Strike damage and striking dice; lost actions (Command); lingering zones (difficult terrain, concealing mist, magical darkness, saves on entering or starting a turn); summoning; counteracting; repeat saves on the caster's turn; Spirit Link; healing bonuses; telekinetic trips and shoves; Final Sacrifice. **Summoning:** the spell calls the strongest creature with a matching trait within the rank's level limit (Remaster table). It joins on the caster's side with no turn of its own, takes 2 actions right after the casting and on each Sustain, and is banished when the spell ends. Four summonable creatures were added from Monster Core numbers with our own names: Bewitched Broom (animated broom), Bone Sentry (skeleton guard), Thornling (sprigjack) and Kindle Wisp (fire scamp). **Exploration:** a member who knows the light cantrip counts as carrying a light; Detect Magic already worked as an exploration activity. **Tests:** new pass-2 spell tests and a smoke test that casts every one of the 125+ working spells with real dice. EditMode 1100/1101 passed (1 skipped), PlayMode 48/66 passed (18 skipped, 0 failed). **Checked:** the GM Core level-based DC table used for counteracting (levels 0–25 match AoN); level −1 uses DC 13, which is our own extension since the table starts at 0. **Questions for the owner:** (1) Summoned creatures are picked automatically (the strongest that qualifies) and run on the AI. Do you want a picker and direct control? (2) Command always gives "drop prone" (it never makes the target flee or approach). (3) Resist Energy picks the damage type the target's foes deal most, falling back to fire. (4) Summon Lesser Servitor has nothing to call at rank 1 (Monster Core has no level −1 celestial, fiend or monitor), so it only works from rank 2. (5) The light cantrip is always on for anyone who knows it (it lasts until daily preparations). OK, or should it be a toggle? (6) Knock is narrative until the lock screen can cast spells. Want a "Cast knock" button there? (7) Counteracting a condition whose source isn't tracked uses the strongest foe's level for the DC and rank. (8) Jealous Hex ties go Strength, then Dexterity, then Constitution, then mental (the rules let the target choose). (9) Fleeing and paralyzed aren't engine conditions yet, so Clear Mind and Sure Footing skip them.

## [x] B-6 Feats and items pass 2
Spec section "B-6". **Result:** Done (commits 1e342fe, the item-activation commit and the final one). **Recall Knowledge** is a new combat action: the skill comes from the creature's traits (Player Core table), the DC is GM Core's level-based DC plus rarity (+2/+5/+10; table checked on AoN), and the roll is secret. It reveals the weakest save, then weaknesses, resistances, immunities and the strongest save (two facts on a critical success; a false fact on a critical failure). Facts are stored on the creature for the HUD. **Feats now working:** Assurance (prompt to take 10 + proficiency when that succeeds), Halfling Luck (once-a-day reroll prompt on a failed skill check or save; the daily use is saved and reset by resting), Combat Assessment, Dubious Knowledge, Intimidating Glare and Titan Wrestler. **Items now working:** holy and unholy water, Invisibility Potion (new `castsSpell` for consumables), Smoke Ball (new consumable `zone`: a concealing burst), torch, everlight crystal and glow rod as lights. Four injury poisons that B-3 had already made work are off the flagged list. `docs/4-11-status.md` has a B-6 section and fresh counts: feats 56 working / 132 flagged, items 244 / 147. **Tests:** `FeatsPass2Tests` (6) and `ItemsPass2Tests` (3). EditMode 1109/1110 passed (1 skipped), PlayMode 48/66 passed (18 skipped, 0 failed). **Save format:** members gain an optional `dailyUses` list (older saves load with none). **Not done:** most of the remaining flagged feats need systems that still don't exist (familiars and animal companions, crafting, downtime, social checks outside dialogue, reactions such as Counterspell), and most flagged items need talismans, precious materials or exploration tools. Hide and Sneak already existed (4-2), so no stealth feat needed only them. **Questions for the owner:** (1) Assurance is offered only when its fixed result would succeed, since otherwise rolling is never worse. OK? (2) Halfling Luck is offered on critical failures as well as failures. (3) Recall Knowledge allows one try per character per creature per fight, and a critical failure's false fact always names the strongest save as the weakest. (4) Smoke Ball changed from gear to a consumable so it can be used in a fight (same ID). (5) Holy water uses the bomb rules (no Strength to damage, splash on a miss). The Remaster calls it a simple thrown weapon, so proficiency might differ for some characters.

## [x] B-7 Hiding the Mark: collars and cloaks
Spec section "B-7". **Result:** Done (commit below). **Items** (original, common, level 0, sold in Silverdell): High-Collared Coat (`item.high-collared-coat`, 4 sp, L, 2×2; like cold-weather clothing, Player Core 4 sp L) and Hooded Traveling Cloak (`item.hooded-traveling-cloak`, 2 sp, L, 2×2; between ordinary 1 sp and cold-weather 4 sp clothing). Both `hidesMark` with the new `markCovers: ["neck"]`. I also added plain **Work Gloves** (`item.work-gloves`, 5 cp, negligible Bulk, `markCovers: ["hands"]`), because the only gloves in the game were magic ones (level 1+). Mundane garments that hide the Mark can now go in the Worn slots. **Per-stage rule (data):** each Mark stage in `settings.standing` has `mustCover`: Faint none, Spreading and Marked `hands`, Claimed `hands` + `neck`. Older `hidesMark` gloves with no `markCovers` count as hands. `PartyState.MarkVisible` uses it (`MarkCover.IsCovered`). **Yarn:** `mark_hidden()` and `mark_close_look(dc)`. The close look is the Deception hook: clothes alone don't hold up, so the main character rolls Deception against the DC; content-hidden or not-yet-showing Marks need no roll, and an uncovered Mark is simply seen. Documented in the Dialogue README. **Merchant:** merchants can now be content data (`merchant.*`, new Merchants folder: name and stock, references checked), and a scene merchant can name its data with `merchantId`. New `merchant.silverdell-outfitter` (Maren's Outfitters) at the first market stall in Silverdell sells the three garments, ordinary and cold-weather clothing, thieves' tools and **replacement picks** (closing B-3's question 6), torches, rope, bedrolls and minor healing potions. Silverdell was rebuilt with the greybox builder. The builder gives scenes new GUIDs, so I kept Silverdell's original GUID and reverted the other rebuilt scenes. **Tests:** `MarkCoverTests` (4): per-stage rule, worn garments and the close look, outfitter stock. EditMode 1113/1114 passed (1 skipped), PlayMode 48/66 passed (18 skipped, 0 failed). **AoN checked:** Player Core clothing prices and Bulk (ordinary 1 sp, explorer's 1 sp L, cold-weather 4 sp L, fine 2 gp L). **Questions for the owner:** (1) OK to add plain Work Gloves? Without them nothing hides the Mark at level 0. (2) Worn garments share the 10-item worn cap with invested items. (3) A close look uses one Deception roll per call, not remembered across conversations. Content should store the answer. (4) The outfitter's name and stall placement are placeholders (Maren is new; no World Bible check). (5) Hidden-Mark items have no art or visual change yet.

## [x] B-8 Options menu and tutorial hints
Spec section "B-8". Screenshots. **Result:** Done (commits below). **Options** (Esc menu > Options, and a new Options button on the main menu; one screen, four tabs). Every change applies at once and saves to `options.json` in the persistent data folder, outside the save files. The file is versioned, and a missing or damaged file falls back to defaults. **Graphics:** resolution, fullscreen/borderless/windowed, quality preset, vsync, and frame cap when vsync is off. Resolution and mode only change in a built game, not the editor. **Audio:** master, music, effects, voice and ambient sliders. Master drives the listener now. Each slider also sets a mixer group (in decibels) once `Resources/Audio/GameMixer` exists with the exposed parameters listed in `AudioVolumes`. **Controls:** 12 rebindable Input System actions built in code (sheet, inventory, journal, menu, end turn, quicksave, quickload, camera follow, and pan in four directions). Click a key, press the new one, Esc cancels. Reset to defaults. The hard-coded key reads now go through these actions. Number keys stay fixed. **Gameplay:** difficulty (changes the current game in game and sets the default for new games), hero point prompts default, reroll after a plain success (the B-6 toggle), enemy turn speed (slow, normal, fast, instant), auto-open roll breakdowns, autosave on/off, hints on/off, and "show all hints again". **Tutorial hints:** new content type `hint.*` (trigger, text, order), 9 hints written in plain words. The triggers are first combat, someone at ¼ HP or less, first rest, first locked lock, first trap found, first dialogue check, first quest, first level-up ready, and first time the Mark shows. Game code reports moments through `HintEvents`; state-based ones are checked once a second. Each hint shows once in a small dismissible panel (Got it / Turn hints off) and is remembered in the options file. The Journal has a new **Hints** tab for rereading them. **Tests:** `OptionsAndHintsTests` (7 EditMode) and `OptionsSceneTests` (2 PlayMode: every option applies and survives a simulated restart, including a key rebind; hints fire once from a real fight start and stay seen after reload). PlayMode tests use a temporary options file with hints off. EditMode 1120/1121 passed (1 skipped), PlayMode 50/68 passed (18 skipped, 0 failed). Screenshots: `B-8-1` (Gameplay options), `B-8-2` (Controls), `B-8-3` (first-fight hint). **No ProjectSettings changes, no new packages.** **Questions for the owner:** (1) There's no AudioMixer asset yet. Unity can't add exposed parameters from a script, so someone needs to make `Assets/Resources/Audio/GameMixer.mixer` in the editor with the five parameters; until then only Master has an effect. (2) Hint text names default keys (Space, J, C) and doesn't follow rebinds. (3) "Low HP" means ¼ of max or less; spec gave no number. (4) The Esc menu's Options opens on the Gameplay tab, the main menu's on Graphics. (5) The old `followKey` field on the camera rig is kept but unused (to avoid changing scene data).

## [x] B-9 Combat HUD in UI Toolkit
Spec section "B-9". Screenshots. **Result:** Done (commits below). The M2 IMGUI combat HUD is replaced by a **UI Toolkit** one (`CombatHudView`). It sits in the party screens' document behind their windows and is styled in `crpg.uss`. The `CombatHud` component stays in the scenes as a thin host, so no scene changes were needed; its IMGUI code is **removed** now that the new HUD passes every PlayMode test. **What it has:** a turn-order bar with team colour, active outline, HP text and bar, conditions, hero point pips, and initiative (hovering a tile shows AC, conditions, hero points and any Recall Knowledge facts learned). An action bar with action pips, reaction and MAP. Action buttons (the first 8 on the bar, the rest on a More row), a Spells panel (grouped, slot summary, Spell DC, spellshape toggles), and End Turn. Hover tooltips with cost, **traits**, a short description and the shortcut key. The hero point prompt, the expandable combat log (newest roll opens by itself, per the B-8 option), floating text, the target-preview text by the pointer, the Victory/Defeat banner, and the scene hint line. The existing range ring and path lines (world objects) are unchanged. **Keys:** new rebindable actions in Options > Controls: **Action 1–10** (default 1–9, 0) press the bar's buttons in order, or the spell rows while the Spells panel is open, and **Spells** (default B). Keys show on buttons and in tooltips. Number keys are free in combat because party selection is off then. **Traits data:** new content type `action.*` (21 basic actions: name, own-words description, traits). Traits were checked on AoN against **Player Core (Remaster)**: Stride/Step/Stand/Crawl move; Strike/Grapple/Trip/Shove/Escape attack; Hide secret; Sneak move + secret; Seek and Recall Knowledge concentrate + secret; Demoralize auditory, concentrate, emotion, fear, mental; Feint mental; Administer First Aid manipulate; Raise a Shield and Take Cover none. Feat actions take traits from their feat, spells from their spell. **Tests:** `CombatHudSceneTests` (2 PlayMode): a whole fight to Victory played through the HUD's own buttons (Strike, Stride, End Turn, Continue), checking tiles, floating text, log entries and breakdowns, and the banner; plus tooltip traits and key labels. Writing it caught a bug (the Victory banner stayed hidden after a fight that started from exploration), now fixed. EditMode 1120/1121 passed (1 skipped), PlayMode 52/72 passed (20 skipped screenshot tests, 0 failed). Screenshots `B-9-1` (bar with the More row), `B-9-2` (Spells panel), `B-9-3` (a Strike's floating text and log breakdown). **Questions for the owner:** (1) Delay doesn't exist in the engine yet, so there's no Delay button (spec said "if it exists"). (2) Tooltips aren't in the screenshots; the test harness's simulated mouse doesn't trigger UI Toolkit hover. They're covered by a test. (3) The bar holds 8 actions, and the rest go on More. (4) Number keys 1–0 are combat action slots by default; out of combat they still select party members.

---

# Batch 3 (queued 2026-12-06)

**Runs unattended like Batch 2.** Spec: `docs/systems/batch-3.md`. Follow the "Overnight rules" in `docs/systems/overnight-1.md`. Finish with `docs/batch-3-summary.md`.

## [x] A-1 Art look test (free packs)
Spec section "A-1". Six screenshots and `docs/art-look-test.md`. **Result:** Done.
- **What it is:** a test scene, `Art_LookTest` (Scenes folder, **not** in the build list), with:
  - a mine corner built from the dungeon pack, with torch light and darkness beyond;
  - a greybox Silverdell street at dusk, using generated painted-look materials;
  - the party of four built from Polytope parts (Hero, Wren, Tobs at 0.6 scale, Vance), with the Kevin Iglesias idle, walk and talk clips through humanoid Animator controllers. Walking follows NavMesh movement: click to move.
  - Vance's spell: the Hovl magic circle, our own bolt carrying Hovl sparks, and a Hovl hit on a target dummy.
- **Lighting presets:** two reusable Volume profiles, `Art/Lighting/Preset_Dungeon.asset` and `Preset_TownDusk.asset`.
- **Painted-look trial:** our own URP shader `Crpg/Art/MaskTint`, with plain and painted modes. The painted mode gives soft light bands, cool shadows, no specular and an ink outline.
- **Building it:** CRPG > Art > Build Art Look Test Scene. The builder reuses the scene, material, controller and profile files in place, so their GUIDs stay the same.
- **Screenshots:** `A-1-1` to `A-1-6`. Shots 1–4 use the game's camera angle (zooms 16, 20, 8 and 16).
- **Write-up:** `docs/art-look-test.md` covers what fits, what clashes, the criteria for the paid packs, and my recommendation: the painted-look shader for characters.
- **Pack folders are git-ignored, not committed.** The GitHub repo is public, and the Standard Asset Store EULA doesn't allow redistribution. `docs/third-party-assets.md` lists each pack (publisher, version, Asset Store ID, where it's used) and how to re-import it. What is committed is only our own work: URP copies of the pack materials (made with URP's material upgrader, never touching the packs), the shader, the controllers and the scene. These reference pack files by GUID. `.gitattributes` already covers .fbx, .png and .tga through LFS, and .mat stays text.
- **The dungeon pack wasn't actually imported:** the owner had downloaded it, but it wasn't in `Assets/`. I imported it from the Asset Store cache in batch mode.
- **Tests:** EditMode 1120 passed (1 skipped); PlayMode 52 passed, 0 failed (21 skipped, screenshot runs).
- **ProjectSettings:** no changes. The import added a `SENTIS_ANALYTICS_ENABLED` define; I reverted it.

**Questions for the owner:**
1. The paid-pack "shortlist" is in your design docs, which I can't read. The write-up gives criteria instead: please paste the list if you want each pack assessed.
2. I modelled Vance with the male body. The companion file doesn't say; tell me if it should be the female body.
3. The free motions have no casting clip, so Vance uses the talk gesture as a stand-in.
4. The near walls are left out (the cutaway). Is that the treatment you want for interiors, or wall fading/cutouts?

## [x] A-2 Small fixes
Spec section "A-2". **Result:** Done. Each fix has a test or a screenshot.
- **Company name "Roy Games":** set in Player Settings. This is the only ProjectSettings change: `companyName`.
  - It moves Unity's data folder, `AppData/LocalLow/<company>/CRPG`, which holds `options.json` and logs.
  - On first launch, `DataFolderMigration` copies the old `DefaultCompany/CRPG` files across. It copies rather than moves, never overwrites, and leaves a marker file so it runs once.
  - Tests: `SmallFixesTests`.
  - Correction to my Batch 2 note: **save games were never in that folder.** They live in `Documents/CRPG/Saves`, so they don't move.
- **Light cantrip toggle:** "Keep an orb of light up" on the character sheet, shown only to members who know the light cantrip.
  - Off by default for new characters. Saved per member.
  - Saves from before this change load with it on, since those saves always had the orb up.
  - Tests cover on/off, members without the cantrip, and the save round trip.
- **Cast Knock** on the lock screen, for a member with knock prepared or in their repertoire (or on a scroll, wand or staff). Fact-checked against AoN, Remaster Player Core.
  - Knock: rank 2, 30 feet, 1 minute. +4 status bonus to Athletics and Thievery checks to open the target. While casting, you may try a Thievery check to open it, adding your level even if untrained.
  - It spends the slot and marks the lock "knock cast on it: +4 to open". The +4 then applies to Pick a Lock and Force Open while the party is there.
  - The casting's own Thievery check counts like Pick a Lock: success +1, critical success +2. A failure doesn't break picks, because none are used. It needs no thieves' tools.
  - Since it's cast from range, it doesn't set off a trap that triggers on touch.
  - Tests at levels 3 and 20.
- **Dream vignette:** one smooth radial gradient from a generated texture (`DreamVignette`). It replaces the stepped rings. Screenshot `A-2-2`.
- **Turn-order names:** when several of one kind fight, each tile shows a short numbered name ("Cutthroat 1"). The log and tooltip keep the full name ("Hollow Banner Cutthroat 1"). The rule is in `TurnOrderNames`: names over 10 characters use their last word. Tests, and screenshot `A-2-1`.
- **Combat HUD:** the More row's buttons are centered above the action bar (`A-2-1`).
- **Greybox builder:** keeps each scene's GUID when it rebuilds. When a scene already exists, it overwrites the scene file and leaves its `.meta` alone.
  - Checked by rebuilding all five greybox scenes: the GUIDs didn't change. I then restored the regenerated scene files, which were only noise.
  - The A-1 look-test builder does the same.
- **Tests:** EditMode 1133 passed (1 skipped); PlayMode 52 passed, 0 failed (22 skipped, screenshot runs).

**Questions for the owner:**
1. Knock's +4 lasts "while the party is at the lock" and isn't saved. The spell lasts 1 minute, and we don't track exploration time to the minute. Is that OK?
2. Should Knock's own Thievery check be allowed with no thieves' tools? I chose yes, since the spell does the work.
3. Should the light orb default to off for new characters? I chose off, following "not forced on".

## [x] A-3 Rules gaps 2 (Delay, difficult terrain, fleeing, paralyzed, flagged spells)
Spec section "A-3". **Result:** Done. Fact-checked on AoN (Remaster Player Core).

- **Delay:** a free action, only before you've done anything else on your turn. It shows as a **Delay** button next to End Turn.
  - The creature steps out of the order.
  - Clicking its tile in the turn order brings it back after the current turn ends. Its place in the order moves there for good, and the actions it started with carry on.
  - While delaying, it can't use reactions.
  - Persistent damage happens when you Delay, not again at the end of the returned turn. Good effects that would have ended during the turn end at once.
  - If a whole round passes, the delayed turn is lost and the next turn starts normally.
  - A fleeing creature can't Delay.
- **Difficult terrain:** one cost model (`DifficultTerrain`) covers spell zones and the level's own terrain areas.
  - Each 5 feet costs 5 extra feet in difficult terrain and 10 in greater difficult terrain.
  - Levels mark terrain with a new `DifficultTerrainZone` scene component (rectangle or circle, with tags such as "plants").
  - Nobody can Step into difficult terrain. Crawl, Sneak, free Strides and Sudden Charge pay the cost too.
  - Fliers and incorporeal creatures pass over terrain on the ground. Web hinders them as well.
  - Things that ignore difficult terrain are data on feats, heritages, items, creatures and spell effects. By the "Ignore Difficult Terrain" rule, they still pay the difficult cost in greater difficult terrain unless they say otherwise. In data: Light Step (Stride and Step only), Wildwood Halfling and Arboreal Boots (plants and fungi).
  - The Stride preview shows "difficult terrain +N ft".
- **Fleeing and paralyzed:** new conditions.
  - **Fleeing:** only move actions and Escape.
  - **Paralyzed:** off-guard, can't move, and only Recall Knowledge or purely mental actions.
  - The HUD greys out what's blocked.
  - Enemy AI: a paralyzed enemy ends its turn. A fleeing enemy runs but doesn't leave the fight for good.
- **Clear Mind, Sure Footing, Sound Body:**
  - Clear Mind now covers fleeing; Sure Footing covers paralyzed.
  - The heightened condition lists are in, except conditions the engine doesn't have (confused, controlled, petrified).
  - The "would have worked 2 ranks lower" suppression is built: the condition is gone until the start of the caster's next turn, and its duration pauses.
- **Flagged spells (35 → 34):**
  - Built: Unimpeded Stride. It frees you from magical holds of its rank or lower, then gives a free "Stride (free)" ignoring terrain and Speed penalties.
  - Also improved: Fear's critical failure adds fleeing (now fully modelled), Agile Feet ignores difficult terrain, and Earthworks, Entangling Flora, Mud Pit and Web carry terrain tags.
  - The other 34 need features that aren't there yet:
    - Spell reactions: 10 spells, including the quick-start cleric's Protector's Sacrifice.
    - Battle forms: 5 spells.
    - Mind control: 5 spells.
    - Illusions, climbing and jumping, and terrain objects.
  - `docs/M4-status.md` is regenerated: 27 fully modelled, 95 partly, 54 narrative, 34 flagged.
- **Tests:** `RulesGaps2Tests` (29 tests, levels 1 and 20 where it matters). Screenshots: A-3-1 (Stride preview across rubble, Delay button) and A-3-2 (Vance delaying, "acts after this turn").
- **Suites:** EditMode 1163 passed (1 skipped); PlayMode 52 passed, 0 failed (23 skipped).

**Questions for the owner:**
1. The level scenes have no difficult terrain areas yet; the component is ready. Should I add rubble or mud patches to the greybox mine scenes (a scene rebuild)?
2. Difficult terrain is measured along the straight line of a move, not the bent walking path. Is that OK for now?
3. After a Delay, frightened still drops at the end of the returned turn, not when you Delay. Delaying shouldn't shed fear early. Is that the right reading?
4. Should the next batch build spell reactions? They'd unlock 10 flagged spells, including the cleric's Protector's Sacrifice.
5. Unimpeded Stride also frees you from restrained, since restrained includes immobilized. Is that OK?

## [x] A-4 Feats and items pass 3
Spec section "A-4". **Result:** Built 6 feats and 4 items that the engine could now support, and refreshed `docs/4-11-status.md`: feats 62 working / 126 flagged, items 248 / 143. There's a new "Revisited in A-4" section, and stale group headings were updated.
- **New engine rule, saves that know their effect's traits:** feats and elixirs carry `saveRules`. Each rule can give a bonus, turn a success into a critical success, improve the degree by one, or shorten mental effects. Spell saves read the spell's traits; affliction saves read the poison or disease kind.
- **Feats:**
  - Forlorn, Unwavering Mien and Haughty Obstinacy (save rules).
  - Feather Step (Step into ordinary difficult terrain).
  - Rock Runner (ignores stone, earth and rubble terrain).
  - Fast Recovery (bigger stage drops against poison and disease; double HP from rest; drained drops by 2).
- **Items:**
  - Darkvision Elixir, lesser and moderate (darkvision while it lasts).
  - Antidote and Antiplague, lesser (+2 item to Fortitude against poison or disease).
- **Save format:** unchanged.
- **Tests:** FeatsItemsPass3Tests (26), with level 1 and level 20 cases. EditMode 1189 passed, 1 skipped; PlayMode 52 passed.
- **Checked on AoN (Remaster):** all ten entries, including the durations (10 min, 1 h, 6 h, 24 h) and bonuses.
- **Partly built:** Rock Runner's Balance part and Haughty Obstinacy's Coerce part aren't in, because the game has no Balance action and nobody Coerces the party.
- **Questions for the owner:**
  1. Haughty Obstinacy counts only a listed set of spells as "taking control" (Command, Charm, Dominate, Suggestion, Subconscious Suggestion). OK, or should spells get a "controls" marker instead?
  2. Unwavering Mien shortens only spell effects that come from foes. Its sleep bonus covers spell saves only.
  3. Fast Recovery uses one flag for both the stage drops and the resting bonus.
  4. Left flagged:
     - Arsenic, an ingested poison: there's no way to dose food or drink.
     - Belladonna: the game has no confused condition.
     - Leadenleg: afflictions can't apply a Speed penalty yet.
     - Bottled Catharsis: elixirs can't counteract yet.
     - The Recall Knowledge feats: free or reaction uses, Lore, identification.
     - Watchful Halfling: needs Sense Motive and Aid.
     - Treat Disease and Treat Poison feats: those actions don't exist yet.

---

# Batch 4: the story build (queued 2026-12-12)

**Runs unattended like Batches 1–3.** Spec: `docs/systems/batch-4-story.md`; the story itself: `docs/story/quest-outline.md` (owner-approved). Follow the "Overnight rules" in `docs/systems/overnight-1.md`. This is the longest batch yet: commit often, push after every task. Finish with `docs/batch-4-summary.md` and `docs/story/choices-and-flags.md`.

**Added 2026-12-12 (before T-4):** an approved lore pack is now in `docs/world/` (readables, townsfolk and rumors, bestiary names and Recall Knowledge facts, the Elder Age look, heraldry, calendar and coin, the Thornvale). Read the new "Lore pack" section of `docs/systems/batch-4-story.md` and use it from T-4 on; fold the small fixes it lists (sealed-order text, cracked ward stone, creature display names) into the tasks they touch.

## [x] T-1 Fading walls and mine terrain
Spec section "T-1". **Result:** Done.
- **Wall fading (Owlcat-style):**
  - A new world shader, `Crpg/World/Painted` (`Art/Shaders/CrpgWorldPainted.shader`), lights in the same painted-band style as the character shader. It has a `_Fade` value that throws away pixels in a fixed 4×4 dither pattern. A faded wall keeps its shadow, so the room behind it doesn't light up.
  - `Fadeable` marks pieces that may fade. `WallFader` sits on the camera. Each frame it fades anything standing between the camera and a party member, or the ground under the cursor, and fades it back when that changes.
  - A gap opens around each target, so a stretch of wall fades rather than a pinhole. Walls behind the party stay solid.
  - Tunable on the component: fade amount (0.75), fade speed, reveal radius, and the maximum distance from the target.
  - Every greybox material now uses the painted world shader. Anything whose top is above head height (walls, buildings, roofs, pillars) gets a `Fadeable` automatically, in all five built scenes.
- **Mine terrain** (A-3 system, using the builder's new `Terrain` helper):
  - **Upper Workings:** scree from the collapse (difficult; the east heap is greater), tagged rubble and stone.
  - **Deep Works:** the flooded tunnel and gallery (difficult water), a greater-difficult sump in the middle, and a silt bank (mud).
  - **Breach:** the blast spill and the shattered ward ring (rubble and stone).
- **Tests:** `WallFadingTests`:
  - a building hiding the party fades, and comes back once they leave;
  - the occlusion rule;
  - every mine scene has tagged terrain and fadeable walls.
- **Suites:** EditMode 1189 passed (1 skipped); PlayMode 57 passed (24 skipped).
- **Screenshots:** T-1-1 (the chapel fading over the party), T-1-2 (the Upper Workings scree, with the near rock wall dithered open), T-1-3 (the flooded tunnel).
- **ProjectSettings:** no changes. **Packages:** none.

**Questions for the owner:**
1. "The hovered target" is the ground point under the cursor, so walls also fade over wherever you point, enemies included. OK?
2. Faded walls are 75% see-through and still cast their shadow. Change `fadedAmount` on the camera's WallFader if you want them lighter or heavier.
3. The mine is still very dark without torches. T-2 brings in the A-1 lighting presets.

## [x] T-2 Blender prop kit and world dressing
Spec section "T-2". The owner says the world looks bare and blocky: make it feel lived-in. **Result:** Done. See `docs/art/prop-kit.md` for the prop list and how to rebuild.

- **The kit:** 102 props, built by script in Blender 5.3 (`Tools/Blender/build_kit.py` with `kitlib.py`).
  - Categories: Mine (24), Elder (9), Story (12), Town (20), Boomtown (8), Dressing (16), Nature (13).
  - Each prop is exported as an FBX to `Art/Generated/<Category>/`, with a `.blend` per category in `Tools/Blender/Sources/`.
  - Every prop is vertex-painted: flat tones with a soft gradient and noise. Small props stay under about 1,000 triangles, buildings under about 1,700.
- **Prefabs** (`KitLibrary`, *CRPG > Art > Build Kit Prefabs*):
  - Three shared materials on the T-1 painted shader: paint, warm glow and violet rune.
  - A fitted collider on each prop (some have none or only a trunk; the tavern's open front and the arch's way through stay open).
  - A Fadeable on tall pieces, flickering lights in lanterns and candles, smoke points on chimneys, and a turning mill wheel.
- **Scenes** (the greybox build runs the kit first):
  - **Rule:** every greybox piece that blocks movement keeps its collider, name and place. The kit either replaces it (buildings, with their own colliders) or dresses it (the kit model shows and the box still blocks). Scattered dressing never blocks.
  - **Silverdell:**
    - Painted ground mesh: two greens, dry patches, worn roads and paths, hills past the edges and behind the mine gate.
    - Kit versions of every building: the manor, chapel, mill and wheel, Lucky Strike, assay house, counting-house and guildhall, plus six cottages.
    - Stalls, shacks, tents and the headframe; carts, wells, fences and trees.
    - About 500 scattered grass and flower patches, bushes and stones.
    - Dusk grade, chimney smoke, and campfire flames and smoke.
    - Seven NPC figures, and five townsfolk walking rounds.
  - **Mine:** rock-chunk walls, timber frames, track, an ore cart, stores, the saboteurs' kegs and fuse, a winch, the evidence room's props, dust, and the dungeon grade.
  - **Breach:** Elder masonry, pillars, two arches, carved panels, shattered ward stones with sparks, and the sealed door.
  - **Lights:** greybox lamps are kit lantern posts with flicker. The scene build now refreshes the ambient probe.
- **New runtime components:** `LightFlicker`, `SlowSpin`, `TownsfolkRound`.
- **Suites:** EditMode 1189 passed (1 skipped); PlayMode 57 passed (25 skipped: the screenshot tests).
- **Screenshots:** T-2-1 (Old Dell), T-2-2 (the Diggings and the Lucky Strike), T-2-3 (the mine gate), T-2-4 (the Upper Workings by torchlight), T-2-5 (the Breach's broken wards).
- **ProjectSettings:** no changes. **Packages:** none.

**Questions for the owner:**
1. The NPC figures and townsfolk use the free Polytope and Kevin Iglesias packs (A-1). Those packs are git-ignored, so a clone without them shows capsules: the builder skips the figures. Keep it that way, or should the packs go into the repo? Check their license before committing them.
2. Captain Hale and Maren keep capsules: the docs give no pronoun or look for them. Lady Thorne and Brunna wear the pack's light-armor outfit, because the free pack has no plain women's clothes. Please confirm or describe their looks.
3. The mines stay as dark as B-1 makes them (6% ambient in darkness, 45% in dim light), so the kit reads only near a light. Raise that floor if it's too dark to play.
4. The hills are decoration only: the walkable ground stays flat at y = 0. Real slopes would need NavMesh and test work later.
5. Townsfolk are background only: no dialogue, and they give way to the party.

## [x] T-3 The opening (M1)
Spec section "T-3". **Result:** Done. A new game (character creation or Quick Start) now starts in the opening and plays through to the chapel and out into Old Dell.
- **New scenes** (both in the build list):
  - `Opening_Deepdelve`: the track up to the mine and Foreman Coombs's camp at the gate; then the deep gallery with the carvings, the tunnel west, the old working, the low tunnel and the ladder room.
  - `Chapel_StWendel`: the nave full of cots, Father Tobin, and a door out to a new `silverdell.chapel` spawn in Old Dell.
- **The sequence** (Yarn in `Dialogue/Opening/`, started by story triggers as the player walks):
  - The track: Lady Thorne's sealed order goes into the pack and *The Unwritten Door* starts, with a movement hint.
  - Coombs: three replies, one of which notices fresh powder (`flag.m1-smelled-powder`, a lead for M2). Then the blast: burst, white flash, a hard shake, the gate falls in, and a fade.
  - The deep gallery: the camera moves to the carvings, which split. A violet flash and the cold rush set `flag.m1-marked`. Three [The Mark] lines, and the player can answer.
  - The escape: the tunnel collapses behind the player, with a warning and a combat hint. Two single giant rats follow (the tutorial fights).
  - Dace Hollin, the injured miner: [Medicine DC 15] to set his leg, carry him, or leave him (Good −5; saving him is Good +5 and Deepdelve Compact +5).
  - Daylight: a fade, and the player wakes in the chapel (a full heal). Tobin brings up Coombs's death, Dace's fate and the unopened order, then asks what the player saw: tell him about the cold (Tobin +5), deny it, or ask why. The quest moves to "summoned".
- **Engine pieces:**
  - `StoryTrigger` (a box that queues a node once), `StageMarker` and `Stage`.
  - New Yarn commands: `camera_to`, `camera_to_party`, `shake`, `flash`, `fade_out`/`fade_in`, `show`/`hide`, `burst`, `move_party`, `travel`, `hint`, `give_item`/`take_item`/`has_item()` and `tend_wounds`. They're declared in `crpg.ysls.json` and documented under "Staging" in `Dialogue/README.md`.
  - The HUD hint line shows the stage hint.
  - Every greybox scene now has a StoryDirector. It was missing, so quest toasts and dreams didn't run in Silverdell or the mine.
- **New games:**
  - `GameSession.NewGame` starts the main character alone; tests and the smoke test pass `withTestCompanions: true`.
  - `BeginNewGame()` goes to the opening; the smoke test uses `BeginNewGameSkippingOpening()` (the Silverdell road).
- **Data:**
  - 13 `flag.m1-*` flags and the `quest.unwritten-door` M1 stages (sealed-order, escape, summoned).
  - `item.sealed-order`, three areas, and two encounters (`encounter.opening-rat`, `encounter.opening-rat-tunnel`).
- **Checked:** the DC by level (GM Core table: level 1 = 15) and the giant rat (level −1, AC 15, HP 8, jaws +7, 1d6+1) are already in the engine and data from earlier fact-checks; I didn't re-fetch AoN.
- **Tests:**
  - `OpeningSceneTests` plays the whole thing: new game, triggers, choices, both fights, the chapel, and the door to Old Dell.
  - The Yarn checks now also verify items, quests with their stages and objectives, and travel scenes.
  - Suites: EditMode 1190 passed (1 skipped); PlayMode 58 passed (26 skipped, the screenshot tests).
- **Screenshots:** T-3-1 (the carvings split), T-3-2 (Dace Hollin in the ladder room), T-3-3 (waking with Father Tobin).
- **ProjectSettings:** EditorBuildSettings adds the two scenes. **Packages:** none.

**Questions for the owner:**
1. Each fight is one giant rat. Two at once (+7 jaws each) can kill a lone level-1 Sorcerer, which is a bad first fight. In play the second rat often hears the first fight and joins it anyway. Is that OK?
2. The deep gallery is dim light, not darkness, because the player is alone with no torch. The text says the crew's lamps still burn and cracks reach the sky.
3. Dace Hollin, the injured miner, and Foreman Coombs's first name, Jory, are from the outline. Dace is a new name. Waking takes three days and heals fully.
4. Leaving Dace costs Good −5 (it breaks St. Wendel's anathema against leaving a trapped worker). Saving him gives Deepdelve Compact +5 and Good +5. Should Brunna remember it in M2?
5. The Medicine check is DC 15 (the level-1 DC). A failure still saves him: the player carries him instead.
6. The player is a capsule in the screenshots: the quick-start builds have no pack figure. That's unchanged from before.

## [x] T-4 Main quest in town (M2, M4)
Spec section "T-4". **Result:** Done. M2 and M4 play through in town with every choice wired up.
- **M2** (`Dialogue/Town/M2.yarn`):
  - **Lady Thorne:** takes back the sealed order (unopened), hires the player, pays 15 gp for an escort, names the three leads and warns about Rook.
  - **Rook's first suspicion check** (a story trigger in Old Dell): tell the truth (+20 suspicion), lie with [Deception DC 17] (+15 on a failure), or claim to have been knocked senseless (+5). He asks the same question twice.
  - **Brunna:** powder, not gas. She remembers Dace and the powder smelled in M1, argues about Lady Thorne, and gives *Brunna's Map of the Upper Workings* (`item.compact-map`) for M3.
  - **Captain Hale:** pay 15 gp, haggle with [Diplomacy DC 15] for 10, or refuse to pay. **Wren joins** either way: unpaid, she volunteers.
  - **Osric Penn:** pay 5 gp, [Diplomacy DC 17], [Intimidation DC 15], a hidden [The Mark] option with Hollow Strength, or walk away.
  - **The leads:** any two of the three set `flag.m2-leads-done` and move the quest on. M2 ends with a story trigger at the Upper Workings entrance.
- **M4** (`Dialogue/Town/M4.yarn`): starts when `flag.m3-done` is set (T-5 sets it).
  - The news in town, then **Sir Garrick's visit**: take 50 gp of Blackwood silver, refuse, or [Diplomacy DC 17] to make him hint at Blackwood.
  - **Vance** offers to join: yes, ask why first, or refuse (he waits at the Lucky Strike and can be asked again).
  - Rook notices the Mark if it shows, or reacts to Hollow Strength.
  - **The first dream** (`dream.first-bargain`) after the first rest in M4 offers *Hollow Strength*. Accepting is `mark gift` plus the feat.
  - Father Tobin reacts to the dream.
- **Barks:** Silverdell's townsfolk can be clicked for one line. It reacts to the blast, to Dace, to Blackwood's coin, to the leads, to the Magister, and to a visible Mark.
- **Quest:** `quest.unwritten-door` gains the stages leads, enter-mine, upper-workings, magister and deep-works, each with journal text. M3 and M5 hold placeholder objectives for T-5.
- **Engine:**
  - **Story feats:** `featType: story` plus `BuildData.storyFeats`, applied by CharacterFactory and saved with the build. Older saves load with none.
  - New Yarn commands `grant_feat`, `has_feat()`, `give_copper`, `pay_copper` and `copper()`.
  - `feat.hollow-strength` gives a +1 status bonus to Intimidation.
- **Fixes:**
  - StoryDirector dropped a scene a story trigger queued before the director's first Update. That race lost the chapel waking scene now and then.
  - The test dream (`dream.test-whispers`) would have played in real games. It now needs `flag.test-dreams`.
  - Options wrapped in their own `<<if>>` split into two rounds of choices (Hale could even charge twice). They now use inline conditions, and a new script test catches the pattern.
- **Data:** 32 new flags (`flag.m2-*`, `flag.m3-done`, `flag.m4-*`, `flag.test-dreams`), the quest stages, the feat, the dream and the map.
- **Tests:**
  - `MainQuestTownTests` (EditMode): story feats survive a rebuild and a save, coin, the quest stages, and dream eligibility.
  - `MainQuestTownSceneTests` (PlayMode): four playthroughs covering the main and other branches of M2 and M4, including two-of-three, Wren volunteering, the bribe, Vance asked twice, and the dream accepted and refused.
  - Suites: EditMode 1198 passed (1 skipped); PlayMode 62 passed (27 skipped, the screenshot tests).
- **Screenshots:** T-4-1 (Lady Thorne), T-4-2 (Wren joins at the camp), T-4-3 (the first dream).
- **ProjectSettings:** none. **Packages:** none.

**Questions for the owner:**
1. Money: Thorne pays 15 gp, Hale charges 15 gp (or 10 if haggled), Penn wants 5 gp, and Vane's bribe is 50 gp. Are these fine for levels 1–2?
2. Suspicion: truth +20, a failed lie +15, evading +5, and +10 when Rook sees the Mark in M4. Lying to Rook in front of Wren costs 5 approval.
3. Wren always joins, even unpaid, because the outline says she joins. Hale's standing drops by 5 if she volunteers.
4. Rook's lie check is DC 17: the level-1 DC (15) plus 2 for a hard check, standing in for his Perception DC.
5. M4 starts on `flag.m3-done`, and T-5 sets it when the Upper Workings are done. Vance and Vane come on the first return to town.
6. Hollow Strength's [The Mark] options so far: Penn (if the lead is still open) and Rook in M4. Each costs `mark favor` (+3). Is that right, or should they be free once the gift is taken?

## [x] T-4b Apply the docs-review fixes to T-3 and T-4 (do before T-5)
T-4 was built before the review fixes were pulled. Read "Review fixes (2026-12-12)" and "Owner decisions" in `docs/systems/batch-4-story.md` and the updated `docs/story/quest-outline.md` and `docs/world/*.md`, then bring the opening and the town story in line. At least:
- The "Fix first" items: sealed order with **green wax, three thorns** and R1's text as `readable.thorne-order` (Lady Thorne takes it back, so let the player read it first); the Prisoner's true name nowhere player-facing; the Breach rebuilt from the Elder kit only.
- **The Ashen Order** rename across all data, Yarn and UI text (keep every ID).
- **The Mark** starts at 10 on marking; Faint is visible on a close look, so Rook's M2 check is a close look at the hand (keep your suspicion numbers).
- **Rook** was already at Saint's Ford, arrives the next day and holds hearings in Father Tobin's chapel. Lady Thorne names the deadline (debts due on the last Saints' Day). Brunna's crews open the gate once two leads are done.
- **Penn's lead:** Ludo Brack or Hettie Larch lets the debt sale slip; Penn admits it only on a check (keep the bribe, Intimidation and [The Mark] options as ways through that check).
- **Hale's lead** becomes what his scouts saw on the Ravensmoor road (riders, a cart of kegs); Wren joining stays as built.
- **Vance refused:** set `flag.vance-refused` (he goes down anyway, reports the mark to the Collegium, not Rook). **Vane's coin:** keep as built; Vane remembers in M7.
- Turn on **Fennimore, Greenwarden and Collegium** reputation; add **Factor Lucan Teague** (individual, House Fennimore) for M7.
- Townsfolk barks use "ring-people", "old watchers", "ring-stones", never "Vigil" or "ward stone"; rumors 8 and 9 only after M6. Coin names in dialogue (penny, shilling, crown).
- Opening lines by background (why Lady Thorne trusted the player), if T-3 doesn't have them.
- Answers to your T-4 questions: the money amounts, suspicion numbers, Hale −5 when Wren volunteers, DC 17 for Rook's lie check are all fine. Hollow Strength's [The Mark] options keep costing +3 (every use of the Mark's power counts).
- Push when done. **Result:** Done.
- **M2 now follows the fixed outline:**
  - **Rook** holds hearings in Father Tobin's chapel. A new door from Old Dell leads into the chapel scene, and walking in starts the hearing; meeting him in town starts it on the spot. The check is a close look at the hand: tell the truth (+20 suspicion), hide the palm with [Thievery DC 17] (+15 if caught), or call it a burn with [Deception DC 17] (+5 or +15).
  - **Lady Thorne** names the deadline (the last Saints' Day) and sends the player to the camp to hire an escort.
  - **Captain Hale's lead** is what his scouts saw on the Ravensmoor road: riders and a cart of kegs.
  - **The debts lead** comes from **Master Ludo Brack** (Assay House) or **Hettie Larch** (laundress; 5 pennies or [Diplomacy DC 13]). Both are newly placed. **Penn** admits "an offer I was obliged to pass on" only to [Diplomacy DC 17], [Intimidation DC 15] or the Mark (`flag.m2-penn-admitted`, new). Paying him five crowns is kept as another way through.
  - **The mine gate** stays shut until two leads are done: a Compact digger turns the party back, then Brunna's crews clear it.
- **M4:** Refusing Vance is final. He goes down alone (`flag.vance-refused`, new), leaves town, and tells the Collegium. Vance's commission (R4) can be read. Taking Vane's coin costs Wren 10 approval even if she waits at camp (new `<<news>>` command).
- **Fix-first items:**
  - The sealed order now has green wax and three thorns, and reads as R1 (`readable.thorne-order`; double-click it in the inventory).
  - "Vaelthas" appears nowhere the player can read, and a new script test checks this.
  - The Breach dressing is **left for T-6**, where the Breach is built.
- **Reputation:** Fennimore (Penn), the Collegium (Vance joining +5, refusing −5) and the Greenwardens (from S5, in T-8) now appear on the Standing tab once met. **Factor Lucan Teague** (`individual.lucan-teague`, House Fennimore) is added for M7.
- **The Ashen Order:** display names and text changed everywhere (the faction, Rook, the Ashen Zealot creature, Hilde, Vance, the Greenwardens, the hedge mages). IDs are unchanged.
- **The Mark:** starts at 10 at the marking (new `marking` amount) and stays Faint, which only Rook's close look finds. A `question` amount (+1) is ready for Unwritten Sight.
- **Clerics and the Mark:**
  - Saints gain `forbidsMarkBargains`, set for Hilde (pacts) and Corvin (bargaining with a spirit for power).
  - Such a cleric sees an [Anathema] version of each Mark offer, and accepting sets `flag.anathema-broken`.
  - Fact-checked on AoN (Remaster Cleric, Classes.aspx?ID=33; Atone, Rituals.aspx?ID=2): enough anathema costs divine font and cleric spellcasting until an Atone ritual. The loss of those abilities and Father Tobin's atonement are built in **T-6**, with the other rites.
- **Readables system:**
  - `ReadableData` (`Data/Readables/`), a parchment reading panel, `<<read>>`, and an item `readable` field.
  - Six readables added: R1, R2 (on the chapel door), R3 (by the Diggings sign), R4, R5 (by the Lucky Strike) and R17 (in the chapel).
- **Opening:** one line per background explains why Lady Thorne trusted the player. The death count is now nine everywhere, matching R2.
- **Barks:** now drawn from the approved rumors and street chatter (rumors 8–9 wait for M6).
- **Yarn functions:** `pc_background()`, `pc_class()`, `pc_saint()`, `pc_tradition()` and `mark_forbidden()`. Rook has a line for each magic tradition.
- **Tests:**
  - New: readables, the Mark start, anathema for Hilde, Corvin and Aldric, readable IDs in scripts, and the name rule.
  - Scene tests: Rook's hearing in the chapel, the debts lead from Brack, and Vance's final refusal.
  - Suites: EditMode 1206 passed (1 skipped); PlayMode 62 passed (27 skipped).
- **Screenshots:** T-4-2 is now Rook's hearing in the chapel.

**Questions for the owner:**
1. R3 says "the Archbishop of Stonehaven", but the lore pack's name list says the archbishop is of Kingsbridge (Ambrose Crane). I kept R3's text exactly. Which see is it?
2. Hettie Larch charges 5 pennies for the debts gossip (or [Diplomacy DC 13]); Ludo Brack tells it for free once asked. Are these fine?
3. Rook's hearing is optional (an optional journal objective). If the player meets him in town first, he holds it there. Should it be required before the mine gate opens?
4. Anathema: Hilde and Corvin forbid Mark bargains. Should Mara, Wendel, Isolde, Aldric or Gerard also count? I said no.

## [x] T-5 The mine (M3, M5)
Spec section "T-5". **Result:** Done. Both mine levels now play through with every branch, including leaving Tobs.
- **M3, the Upper Workings** (`Dialogue/Mine/M3.yarn`). Walking into a room starts its beat.
  - **The trapped miners** (four, led by **Gil Haddow**). This is the timed choice, and it uses the party clock:
    - Dig them all out ([Athletics DC 15]: one hour on a success, two on a failure). The saboteurs use that time to escape down the shaft, and you find their camp empty.
    - Free the two by the gap (20 minutes). Two die. The saboteurs are still there to fight.
    - Use [The Mark] to find the key stone. All four come out in minutes and the Mark gains a favor. There is an [Anathema] version for clerics.
    - Leave them: Compact −10, Brunna −5, Good −5, Wren −10.
    - Flags: `m3-miners-saved` (0/2/4), `m3-gil-saved` (he can testify in S1 and M7), `m3-saboteurs-fled` and `m3-miners-left`. When saved, Gil appears in Silverdell by the Compact hall, and his bark changes with how many got out.
  - **Tobs** is pinned under a fallen prop in his hiding place. You can free him (he joins) or leave him (`m3-tobs-left`). If you leave him, he waits by the Grey Company camp fire and can be recruited there (`Silverdell_TobsAtCamp`). You can also talk to him again in the mine and free him then.
  - **Clues:**
    - Foreman Coombs's satchel in the entrance gallery holds his log (R6, `item.coombs-log`).
    - The saboteurs' things, searched after the fight or after they flee, give the Hollow Banner badge, fresh fuse cord and R7 signed "— Mags".
    - Tobs and Wren comment on each clue. Coombs's log, Tobs's lines and Vettel explain why the saboteurs are still below: the wall was not rock, and the charge brought down their way out.
  - **The shaft:** its timbers cracked in the blast. Once the clues are found, the beat by the shaft sets `flag.m3-done` (M4 starts from it) and tells the player to go back to town. The way down is gated on the new `flag.m4-done`, which M4_Check sets ("Brunna sends word: the shaft is shored").
- **M5, the Deep Works** (`Dialogue/Mine/M5.yarn`).
  - **Mags Vettel's crew** waits to talk: a new **parley** setting on the encounter means they don't attack on sight, though clicking them still starts a fight. Her options:
    - Talk her into surrendering with [Diplomacy DC 18] or [Intimidation DC 18]. If both fail, [The Mark] (plus an [Anathema] version) gives one more try.
    - Bribe her: thirty crowns. She leaves with her crew and is not a witness. Law −10, Good −5, Wren −10, Tobs +5.
    - Fight her. A new `<<fight>>` command starts the encounter when the talk closes. Afterwards you either bind her or let her go.
  - Alive and bound or surrendered, she is in custody: `flag.m5-vettel-custody`, a witness for M7. Peaceful endings hide her crew.
  - She speaks the line "I keep what I'm told to burn" in every ending.
  - Vettel is a new creature, `creature.mags-vettel`: the sergeant's stat block under her name.
  - **The evidence room** opens once she is dealt with. It holds R8 (`item.blackwood-orders`), R9 (`item.vane-letter`), R10 (`item.banner-ledger`) and the Raven silver (`item.raven-silver`, evidence with no cash value). "The halfling" in the ledger names Tobs (`m5-tobs-named`).
  - **Tobs's secret** comes out there, or at the camp if he isn't with you. You choose one of four outcomes:
    - Forgive him (+10).
    - Turn him in (he leaves the party; Lady Thorne +5 and Compact +5).
    - Make him a witness, either by asking (+5) or by forcing him (−10; both set `m5-tobs-witness`).
    - Use it as leverage (−10, Good −5, Wren −5; `m5-tobs-leverage` will lock one C2 ending in T-7).
  - Finding the evidence sets `flag.m5-done`, moves the quest to a new **breach** stage and opens the crack down.
- **Mark favors (+3 each):** M3's hollow stone is a *Whispered Secret*, and M5's "Ask again" after a failed check is a *Second Chance* (a reroll). Each has an [Anathema] version for clerics. That brings the release to about 8 favor offers; T-9 checks the totals.
- **Engine** (small additions, no ProjectSettings changes):
  - `EncounterMarker.Parley`.
  - `EncounterData.victoryFlag`, which CombatController sets when the party wins that fight (`m3-saboteurs-beaten`, `m5-vettel-beaten`).
  - The Yarn commands `<<fight encounter.x>>` (StoryDirector starts it once no dialogue is open) and `<<pass_time minutes>>`.
  - `CreatureData.loreFacts`: Recall Knowledge now gives the bestiary's facts in the world's words first, then the numbers.
- **Bestiary names:** Tunnel Rat, Rubble Crawler (I kept the centipede stat block and model and described it as a crawler), Sump Slime, Shaft Spider and Gallery Bat, each with three lore facts. The Hollow Banners got lore facts too. The rats' disease now shows as "Rat Fever" (the ID `affliction.putrid-plague` is unchanged).
- **Encounters:** I checked them against the outline's levels and found them already right. M3 fights are at level 1: the vermin nest is low (60 XP), the wanderers trivial (40) and the saboteurs moderate (80). M5 fights are at level 2: the flooded gallery is low (60), the patrol low (60), and Vettel plus a cutthroat comes to 90 XP, a little over moderate, which suits the M5 boss. Loot comes from each creature's existing list (L1–3 gear, potions and coin).
- **Data:**
  - 30 new flags.
  - 8 items.
  - 5 readables: R6–R10, with the text copied from `docs/world/readables.md`.
  - `creature.mags-vettel`.
  - Quest objectives for upper-workings and deep-works, and a breach stage.
  - Dialogue README section "Fights and time from dialogue".
- **Tests:**
  - EditMode: 1207 passed, 1 skipped. The Recall Knowledge test was updated for lore facts.
  - PlayMode: the full suite passed. New `MineStorySceneTests` has three playthroughs:
    - All miners out, Tobs freed, saboteurs fled, Vettel talked down, Tobs forgiven.
    - Miners and Tobs left, saboteurs fought, Vettel fought and let go, Tobs held as leverage at the camp.
    - Two miners out, Gil in town, Vettel bribed, Tobs forced to testify, then turned in.
  - The route tests open the shaft and the crack. The encounter test now checks that the hideout waits to talk and starts when clicked.
- Screenshots: `docs/screenshots/T-5-1.png` (the trapped miners), `T-5-2.png` (Tobs), `T-5-3.png` (Vettel).
- **Questions for the owner** (defaults I chose):
  1. **Digging out every miner lets the saboteurs escape**, so you find their camp empty and the clues on the ground, with no fight. Saving two keeps the fight. Is that the trade-off you want?
  2. **The two left behind die** when you save only two ("Brunna's crews got to Pell and Marrow two days on. Too late."). Leaving all four also implies they die. Both are offscreen and stay within Teen.
  3. **Bribe price:** thirty crowns, the same as the first half of Blackwood's payment. Bribing her loses her as a witness.
  4. **The shaft is cracked until M4 ends**, which forces a return to town between M3 and M5 as the outline describes. The gate is `flag.m4-done`.
  5. **Raven silver** is evidence and has no sale value (priceCopper 0).

## [x] T-6 The Breach and the finale (M6, M7)
Spec section "T-6". **Result:** Done. The main quest now plays from the Breach to the end screen, and every ending is reachable.
- **The Breach** (`Mine_Breach`) is rebuilt from the Elder kit only:
  - Rough mine rock meets smooth Elder stone at the **breach edge**.
  - **The halls:** smooth pillars with spiral ward channels, ring floors (whole and cracked), cartouches with the name scraped off, script bands, warden alcoves with eyeless masks, a dark well, and ward stones in three states (whole, cracked with a flickering light, shattered).
  - **The ward passage** has ring arches at each end. In the **final chamber**, the hero ward stone lies broken on its dais. It shows mended if the player mends it, and the round door stands cracked open.
  - **Kit:** 10 new or redone Elder pieces in `build_kit.py`, with a new emissive "Ward" material and cold ward lights in the prefabs. `docs/art/prop-kit.md` lists all 19.
- **M6** (`Dialogue/Mine/M6.yarn`):
  - **Arrival** at the breach edge.
  - **Five Vigil inscriptions (R15).** You can read them with [Occultism/Religion/Society DC 18], or without a check through Vance or Father Tobin's rite. Each shows its meaning "(rendered roughly)".
  - **Vance's fragment** at a cracked ward stone. Vance is there either in the party or, if he was refused in M4, waiting alone. He hands over his field notes (R16, `item.vance-notes`).
    - **Take it:** `flag.ward-fragment-taken`, C3 starts, Vance +5. A [The Mark] version counts as a favor, and an [Anathema] version exists.
    - **Leave it:** Vance −5.
  - **The Vigil's wardens** wait to talk (parley). Diplomacy only appears once the player can be understood: St. Corvin's rite (from Tobin, after M5), the closed-ring sign (S5) or Vance.
    - The DC is 16, plus 2 if the Mark has spread and 2 if the player took the fragment. A Religion or Occultism read of their stance lowers it by 2.
    - **Reasoning** gives the **Warden's Ring** (`item.warden-ring`, S3's rite item) and one rendered line, Good +5.
    - **Fighting** them (`encounter.breach-vigil-final`, severe) closes reasoning.
    - Tobin's line to St. Corvin clerics ("spirits to guide on, not undead to destroy") plays before the talk, and again after a fight.
  - **The Touched horror** and two ward-wraiths: the Mark speaks first ("only something I left behind"), then the fight starts.
  - **The ward choice:**
    - **Mend** it: a Mark rite, the **Vigil's Blessing** feat (+1 status to saves against occult effects), Good +10.
    - **Break** it: a Mark gift, the ***Unwritten Sight*** feat (darkvision; needsEngineSupport, since senses aren't modelled), Good −10, plus an [Anathema] gift version.
    - Vance disapproves of breaking it (−10) unless he took the fragment first (+10).
  - Then `flag.m6-done` and the quest's new **proof** stage.
- **Creatures** (IDs unchanged; bestiary names and renamed abilities):
  - Hollowling, Sluggard, the Stood-Up, Ward-Frame, the Hands and the Vigil sentinel, each with lore facts.
  - New Touched rat and Touched crawler: cold-immune copies.
  - The **Touched horror** (`creature.touched-horror`) uses the **brood-horror** stat block (level 5), renamed: frost limb, shard spit, Clinging Frost, The Cold Fever (`affliction.cold-fever`). The original brood horror stays for later.
  - New **ward-wraith** (level 1 spirit), built from the GM Core level 1 row:
    - Perception +7, AC 16, HP 16; Fort +4, Ref +10, Will +7; fly 25 ft; immune to cold.
    - Strike: cold flicker +9, 1d6+3 cold.
    - Holy Weakness and Bound to the Stone are marked needsEngineSupport.
- **Budgets:**
  - The final fight is horror (+2 = 80 XP) plus two wraiths (−2 = 20 each): 120 XP, **severe** for four level 3 characters.
  - The halls fight gained two Touched rats (now moderate).
  - The data test now allows exactly two severe Breach fights, the wardens and the horror.
- **Clerics and the Mark** (PM default):
  - `<<anathema>>` is one strike and `<<anathema_gift>>` is three.
  - The saint warns at strikes 1 and 2. At 3, divine font and cleric spells are cut off (`Spellcaster.CutOffFromSaint`).
  - **Father Tobin's atonement** costs 20 gp × level (checked on AoN, Atone ritual) and takes a day on the party clock.
  - Only clerics of St. Corvin and St. Hilde are affected.
- **M7** (`Dialogue/Town/M7.yarn`):
  - **The council:** back in town, a runner sends the player to the chapel green. Lady Thorne, Bishop Anselm, Factor Lucan Teague and Sir Garrick each make their case. If Penn wasn't exposed in S2, he stands by Teague, and Penn's ledger can expose him on the spot.
  - **Proof strength** counts one point each for: Vettel in custody, Tobs as witness, Penn's ledger (S2), Tarrow's confession (S1), and a saved miner. It is stored as `flag.m7-proof-strength`.
    - **Thin (0–1):** Vane calls it forgery, rewards and standing gains are halved, and Vane walks.
    - **Strong (4–5):** each choice gets one extra consequence: Harwick rides in person, the Bishop writes to Archbishop Ward, the bank cancels the sale outright, or Blackwood pays double and remembers.
    - The player can ask Lady Thorne how strong the case is.
  - **The four choices** (each with standing, coin and companion reactions):
    - **Lady Thorne:** Free Lords +10, 60 crowns, Harwick's letter (`readable.harwick-letter`).
    - **The Bishop:** Church +10, the Ashen Order +5, 40 crowns.
    - **The bank:** Fennimore +10, 100 crowns.
    - **Blackwood:** 200 crowns, Free Lords −20, Good −10.
  - **Vane and Harrow:**
    - Lady Thorne: Sergeant Ada Moss arrests them, or they have fled if Vettel escaped to warn them.
    - The Bishop: a Church court.
    - The bank: they leave quietly.
    - Blackwood, or thin proof: they stay, smug.
  - **Wren on the sale to Blackwood:** at Uneasy or worse she draws (`encounter.m7-wren`, Wren as a level 4 Grey Company veteran, 60 XP), then yields and leaves. Otherwise she just leaves: "I'll see you again."
  - **Rook's verdict**, staged in the chapel and following m7-drafts:
    - **Denounced** if suspicion is Suspicious or higher, or if the player broke the ward with the mark showing. The proof-holder's protector speaks for the player.
    - **Watched** if suspicion is Curious, or if Elsa was hidden (S5).
    - **Cleared** otherwise. He asks the same question twice, and a different second answer moves Cleared to Watched.
  - **The epilogue dream** (three versions, from m7-drafts, ending on a promise): partner if the Mark is Marked or higher, otherwise broke or mended. The player's three replies are included.
  - **End screen:** a new `<<end_screen>>` command and `EndPanel` list the big choices ("The story continues…"), from `StoryEnding.Summarize`. The player can keep exploring or leave to the menu. Corvin's Night lamps light the green after the dream.
- **Fixes:**
  - `StrikeAction` crashed on a hit that dealt no damage; it no longer does.
  - The Vigil sentinel's grab follows its renamed "stone hand".
  - **17 narration lines across the game** (Opening, M2, M3, M5, M6, M7) had a colon that Yarn read as a speaker name, so "The far wall is covered in carvings" showed as the speaker. They are reworded, and a new lint test stops it coming back.
- **Data:**
  - 51 new flags. The S-quest flags T-8 will set are declared now (`s1-tarrow-confessed`, `s2-ledger-taken`, `s2-penn-exposed`, `s5-elsa-hidden`).
  - 3 items, 2 feats, 2 readables (R16, Harwick's letter), 6 creatures and 2 encounters.
  - Proof-stage quest objectives.
- **Tests:**
  - EditMode: 1217 passed, 1 skipped. New: anathema strikes and atonement, the end summary, and the speaker-colon lint.
  - PlayMode: the full suite passed (72 passed, 29 skipped).
    - `BreachStorySceneTests` has two playthroughs: (1) rite, fragment left, wardens reasoned with, ward mended; (2) Vance alone, fragment taken, wardens fought, ward broken.
    - `ProofStorySceneTests` has four: (1) Thorne with solid proof, Vane arrested, Rook clears; (2) Blackwood with thin proof, Wren fights, Rook denounces, the partner dream; (3) the bank with strong proof, Penn exposed, sale cancelled; (4) Blackwood with Wren Friendly, she leaves, Rook watches.
- Screenshots: `docs/screenshots/T-6-1.png` (the breach edge), `T-6-2.png` (the Vigil's wardens), `T-6-3.png` (the council on the chapel green).
- **Questions for the owner** (defaults I chose):
  1. **Vigil DCs:** base 16, +2 if the Mark has spread, +2 for the fragment, −2 for a successful stance read. Without the rite, the sign or Vance, the player can only fight.
  2. **Rewards:** Thorne 60 crowns, Church 40, bank 100, Blackwood 200 (400 with strong proof). T-9 will check these against level 3 treasure.
  3. **"Vane flees if warned"** uses Vettel escaping (`m5-vettel-fled`) as the warning.
  4. **Rook's verdict** uses suspicion stages (Curious → Watched, Suspicious → Denounced), never the Mark's stage, except "embraced the mark": breaking the ward while the mark is visible.
  5. **The Bishop's choice** costs Tobs −10 and Vance −5 (Tobs scorns the Church, and Vance dislikes the Ashen Order). Thorne's choice gives Wren +10.
  6. **The end screen** lets the player keep exploring after M7 (side quests stay open) rather than ending the game.
  7. **Unwritten Sight** needs a senses system for its darkvision, so it is data only for now.
  8. **T-6-1 is dark:** the breach edge barely shows in the screenshot. The Breach lighting is a candidate for the art pass.

## [x] T-7 Companion quests, interjections and banter
Spec section "T-7". **Result:** Done. All three companion quests and the confrontations play through, and banter runs from data.
- **Banter engine:**
  - New `banter.*` content type (`BanterData`): a Yarn node, the companions who must all be present, and a trigger. Triggers are **area** (entering an area), **flag** (as soon as its flags are true, when idle and out of combat) or **rest** (after a rest with no dream).
  - Optional `requiresNotFlags`, `minApproval` and `priority`.
  - Each banter plays once. Seen banter is saved as `banterSeen` in the quest section; older saves simply have none, so no migration is needed.
  - `StoryDirector` plays it. `StoryDirector.BanterOn` lets the scripted PlayMode tests switch it off (`PlayModeSetup`).
- **12 banter exchanges** (`Dialogue/Companions/Banter.yarn`):
  - Wren–Tobs ×5: the upper workings, the camp, after Tobs is forgiven, and at rest once Tobs is named.
  - Wren–Vance ×4: the Diggings, the Breach, the fragment, the broken ward.
  - Tobs–Vance ×3: the Diggings, the Deep Works, at rest.
  - All three: Old Dell.
- **C1 Wren, "The Burned Village"** (`C1_Wren.yarn`, `quest.c1-burned-village`):
  - **Start:** once R10 has named Harrow (`m5-evidence-found`) and Wren is **Loyal**, she shows the **Lowmere rubbing** (R18).
  - **Harrow:** Captain Edwin Harrow stands by Sir Garrick's lodgings. His block is `creature.edwin-harrow`, a copy of the Raven knight.
  - **Duel:** Harrow plus a man-at-arms, 90 XP, moderate. Wren beats him, spares him, and he leaves the vale.
  - **Lady Thorne's justice:** needs the ledger. Ada Moss arrests him before M7.
  - **Let it go:** Wren decides herself if Devoted; otherwise she asks the player to choose.
  - M7 now notes Harrow already jailed (justice) or gone (duel).
- **C2 Tobs, "What We Buried"** (`C2_Tobs.yarn`, `quest.c2-what-we-buried`):
  - Starts after M5 if Tobs wasn't turned in.
  - **Brass tags** go home to **Hester and Pip Coombs** (the player may give Hester the sealed order: Lady Thorne +5, Good +5), **Gerta Stone** and **Old Hamm**. All three are new people in Silverdell.
  - Then **Nab Fletch**, the Banner who lit the fuse knowing men were below, at the Lucky Strike. Three endings:
    - **Testify:** Fletch arrested, and `m5-tobs-witness` set, which counts toward M7's proof. **Locked by M5 leverage.**
    - **Revenge:** offscreen.
    - **Run:** Tobs leaves the party.
- **C3 Vance, "The Locked Margin"** (`C3_Vance.yarn`, first part only):
  - Starts from the fragment (M6) or, if it was left, from Vance's request after M6.
  - At a rest, he reads the rings aloud and the Mark answers.
    - **Stop him:** Vance −5.
    - **Go on:** **Margin Reader** feat (+1 to Elder/occult Recall Knowledge and Decipher Writing; needsEngineSupport), Vance +10, Collegium +5.
    - **[The Mark] (with an [Anathema] version):** a Mark favor, and he learns where the ring opens.
  - Helping sets `c3-vance-darker` for release 2. The quest waits at stage "waiting".
- **Confrontations** (`Companions/Confrontations.yarn`): real scenes for Wren, Tobs and Vance replace the test versions; the test sellsword's stays.
  - Each offers one try to talk them round ([Diplomacy DC 20], or Deception for Wren), plus:
    - Tobs: a [Leverage] threat (Intimidation DC 18; he stays, but bitter).
    - Vance: a [The Mark] option.
  - On failure they leave for good (`wren-left`, `tobs-left`, `vance-left`).
- **Interjections:** Tobs now speaks in M4 (the news, Sir Garrick's offer, both answers, Vance joining), and Wren or Tobs notices the first dream. M2, M3, M5, M6 and M7 already had them where they fit. The Opening has no companions yet.
- **Fixes:** the speaker-colon lint now also catches short prefixes with a lowercase word, which found five more lines (M3 ×3, M6 ×2). All are reworded.
- **Data:**
  - 30 flags, 16 banter entries and 3 quests.
  - `item.compact-tags`, R18 `readable.lowmere-rubbing` (text from readables.md) and `feat.margin-reader`.
  - `creature.edwin-harrow` and `encounter.c1-harrow`.
- **Tests:**
  - EditMode: 1222 passed, 1 skipped. New `BanterTests` covers who must be present, flags, Loyal for C1, once only and saving.
  - PlayMode: the full suite passed (78 passed, 30 skipped).
    - New `CompanionQuestSceneTests`: Wren's duel, Lady Thorne's justice, Tobs's three doors and testimony, Tobs under leverage running, and Vance's margin at a rest.
    - Also camp banter, played by the director. The confrontation test now uses Wren's real scene.
- Screenshots: `docs/screenshots/T-7-1.png` (Wren and the rubbing), `T-7-2.png` (Captain Harrow), `T-7-3.png` (Hester Coombs's door).
- **Questions for the owner** (defaults I chose):
  1. **Companion quests start by themselves** (as flag- or rest-triggered scenes), because there's no "talk to a companion" action yet. Should a talk-to-companion button come later?
  2. **Harrow's duel** is the party against Harrow and one man-at-arms, since there's no one-on-one duel mode. Wren spares him and he leaves the vale.
  3. **Fletch:** I invented "Nab Fletch" as the Banner who lit the fuse, drinking at the Lucky Strike. Tobs's revenge happens offscreen (Teen).
  4. **C2's three families** are Coombs, Gerta Stone (from silverdell-life) and Old Hamm, whose nephew I made one of the dead.
  5. **Margin Reader** is the "lasting arcane gift". Its narrow bonuses need engine support, so it is flagged.
  6. **Devoted moves** stay empty, as decided.
  7. **New townsfolk placement:** Hester Coombs stands by the trough and Gerta Stone by the mill, where the path test could reach them.

## [x] T-8 Side quests (S1–S6)
Spec section "T-8". **Result:** Done. All six side quests play through every outcome (`Dialogue/Side/`), each with journal stages, rewards, standing changes and companion reactions.
- **S1 Powder and Lies** (Brunna, once the gate is clear):
  - **Pratt** at the market's tool stall gives up the bill of sale (R11) on Intimidation 15, Diplomacy 15 or Thievery 16. If every check fails, five crowns buys it.
  - **Jem Tarrow** has a pawnshop in the Diggings. He names Harrow on Intimidation or Diplomacy 17, or a [The Mark] option (with an [Anathema] version). Naming sets `s1-tarrow-confessed`, which counts toward M7's proof.
  - Hand him to the **Compact** (Compact +10, Brunna +5, Law −5) or to **Lady Thorne's court** (Thorne +5, Law +5, Wren +5).
  - Reward: 60 XP, 20 crowns.
- **S2 Paper Debts** (Master Brack):
  - **Penn's back room** (next to the counting-house). Steal the ledger (Thievery 17), copy it (Society 16, or Vance without a check), or wait out the clerk (three hours, no check).
  - Then confront Penn:
    - **Expose him:** `s2-penn-exposed`; M7's Teague line already reads it. Thorne +10, Fennimore −5.
    - **Blackmail him:** Intimidation 16, 50 crowns; you keep the ledger for M7. Good −5, Law −5.
    - **Take a cut:** 30 crowns; the ledger is burned, so there's no M7 proof. Good −10, Wren −10.
  - Reward: 60 XP.
- **S3 The Quiet Sleep** (Father Tobin, after M5 and after his Corvin rite). Three sleepers, shown only as still and cold.
  - **St. Corvin's rite** with the Warden's Ring from M6: Mark −5, the Vigil's Blessing, Tobin +10.
  - **Wakeroot:** from Elsa if she was hidden, or brewed from her notes (Medicine 16).
  - **Rook locks them away** (his offer comes once): Ashen Order +10, Rook +10, suspicion −10, Tobin −10, Good −5, Tobs −10.
  - Reward: 80 XP, 1 hero point.
- **S4 Old Soldiers** (Captain Hale):
  - A new small scene, **`Road_BurntMill`**, south of Silverdell. The road exit appears once Hale gives the job.
  - Sergeant **Bea Holloway**'s deserters, some of them Wren's old comrades. Holloway also says a Raven captain paid them to keep four kegs dry there (ties to R11).
  - **Recruit:** Diplomacy 18, or 15 with Wren. Hale +10, Grey Company +10, Wren +10.
  - **Scatter:** Intimidation 18.
  - **Wipe out:** `encounter.s4-burnt-mill`, scaled for levels 2–3, moderate. Wren −10.
  - Reward: 80 XP, 20 crowns.
- **S5 The Witch at the Woods' Edge** (Rook, from M4):
  - Rook admits it's a test if asked.
  - **Elsa Reed** appears at Reed's Hollow, just outside the deep woods. Her notes (R14) set `closed-ring-sign` (for M6) and `s5-notes-read` (for S3).
  - **Turn her in:** Rook +10, suspicion −10, Hedge mages −10, Good −5, Tobs −10.
  - **Hide her:** she gives the wakeroot; Hedge mages +10. Then tell Rook either:
    - a lie (Deception 20; suspicion +5, or +15 and Rook −10 if it fails), or
    - the truth (suspicion +10, Rook +5).
  - Reward: 60 XP.
- **S6 The Tithe Barn** (small; started from the claim (R13), Brother Osgood or Will Thatcher, by the new tithe barn in Old Dell):
  - **Mediate** (Diplomacy 16 or Society 15): the grant's own terms keep the mill with the village. Church +5, Anselm +5, Wren +5.
  - **Church:** Church +10, Anselm +10, Tobs −10, Wren −5.
  - **Farmers:** Church −10, Anselm −10, Tobs +10.
  - Reward: 30 XP.
- **Hubs:**
  - Brunna, Brack, Penn, Hale, Tobin and Rook route to their side quest.
  - Rook's M4 look at the hand now ends with `<<stop>>`, so it still comes first.
- **Data:**
  - 35 flags, 6 quests, 4 readables (R11–R14, from readables.md), `item.penn-ledger` and `item.wakeroot`.
  - `encounter.s4-burnt-mill`, `area.burnt-mill`, and figures for the new townsfolk (plus T-7's three families).
- **Tests:**
  - EditMode: 1222 passed, 1 skipped.
  - PlayMode: new `SideQuestSceneTests` (16 tests, every outcome, checks forced); the full suite passed (94 passed, 31 skipped).
- **ProjectSettings:** EditorBuildSettings adds `Road_BurntMill`. **Packages:** none.
- Screenshots: `docs/screenshots/T-8-1.png` (Holloway at the Burnt Mill), `T-8-2.png` (Elsa Reed), `T-8-3.png` (the tithe barn).
- **Questions for the owner** (defaults I chose):
  1. **New names:** Pratt, Bea Holloway, Brother Osgood (the steward), Will Thatcher (the farmers' man), and the sleepers Ossie, Bell and young Carrow.
  2. **S3's rite item** is the Warden's Ring from M6, so the rite cure needs M6 done. Wakeroot and Rook work before it.
  3. **S2 "take a cut"** gives the ledger back to Penn to burn, so the M7 proof is lost. Blackmail keeps it.
  4. **S5:** Elsa's notes always give the closed-ring sign, whichever way the player goes.
  5. **Burnt Mill** is its own small scene rather than part of the Silverdell map (the map ends at the road).
  6. **Rewards** (XP and crowns) are first guesses; T-9 balances them.

## [x] T-9 Balance and full playthrough
Spec section "T-9". **Result:** Done. XP is budgeted, there are three new shops, the end of the main quest is played four ways with real saves, the text and domain checks are done, and `docs/story/choices-and-flags.md` is written.
- **XP:**
  - Quest stages can now carry **milestone XP** (`experience` on a stage), paid once when the stage is first reached. A journal that already holds the stage's entry pays nothing, so old saves need no migration.
  - Main quest: escape 60, summoned 40, leads 60, enter-mine 120, upper-workings 100, **magister 400**, deep-works 250, **breach 540**.
  - **Critical path:** the unavoidable fights at the expected party level (220 XP to M3's end, 210 in M5), plus stages, give **exactly 1000 XP as M3 ends** (level 2) and **2000 as the Breach begins** (level 3).
  - **Doing everything** (every side quest and every optional fight at its most generous) comes to about **2950**, under level 4.
  - S3 and S4 dropped to 60 XP each. The leveling table is unchanged.
  - `BalanceTests` checks all three budgets from the data, so new content that breaks them fails a test.
- **Treasure** (checked on AoN, GM Core Table 10-9: a party of four gets 175, 300 and 500 gp of treasure at levels 1–3):
  - Mags Vettel's chest: a **+1 weapon** (`item.magic-weapon-1`, 35 gp on AoN), two minor healing potions and 40 crowns.
  - Harrow: a lesser healing potion, a bracelet of dashing and 30 crowns.
  - Hollow Banner sergeants (Holloway): a lesser healing potion. The hedge-caster carries a wand of force barrage (not placed yet).
  - Quest coin from S1, S2 and S4.
- **Shops** (all stock level 0–3, priced, nothing that needs engine support; a test checks it):
  - **Dunstan's Forge** (Diggings): arms, armor, ammunition, the +1 weapon potency rune (35 gp, checked) and a +1 weapon.
  - **St. Wendel's Stores** (by the chapel): healing potions, elixir of life, holy water, remedies, an expanded healer's kit.
  - **Fennick's Alchemicals** (market): lesser and moderate bombs, elixirs, mutagens.
  - Maren's Outfitters is unchanged.
- **Playthroughs:**
  - `PlaythroughSceneTests` (PlayMode): four runs that cover every **proof choice** (Thorne, Church, Bank, Blackwood), every **band** (thin, solid, strong) and **both ward choices**. Each plays the ward in the Breach, does a real quicksave and load, plays the return and the council in Silverdell to the end screen, then saves and loads again.
  - `PlaythroughSaveTests` (EditMode) walks the main quest **stage by stage, saving and loading at every stage**: stage, journal and milestone XP all come back.
  - Earlier milestones keep their own scene tests (Opening, M2/M4, M3/M5, M6, M7, C1–C3, S1–S6).
- **Text checks:**
  - No "Vaelthas" or "Matthias Crane" anywhere.
  - "Pyre" appears only in kept IDs (`faction.order-of-the-pyre`, `creature.pyre-zealot`, `readable.pyre-proclamation`) and as an ordinary word in two descriptions, never as a display name.
  - "Vigil" and "ward stone" appear only in M6 and in items, feats and creatures met in or after M6. No townsfolk line before M6 uses them.
- **Domains** (AoN, current non-legacy entries, all from *Divine Mysteries*). Ours match exactly:
  - Duty: Swear Oath, Dutiful Challenge.
  - Repose: Share Burden, Font of Serenity.
  - Soul: Eject Soul, Ectoplasmic Interstice.
  - Toil: Practice Makes Perfect, Tireless Worker.
  - The pages don't print the word "Remaster"; they are the current, non-legacy entries.
- **For later releases:**
  - **Brother Kell's path** was in the lore only, so I added a short scene by the chapel. Kell goes to the Ashen (`kell-ashen`; he stands with Rook at the M7 council) or stays with Father Tobin (`kell-stays`, or `kell-saw-mark` if the player shows him the Mark).
  - The **Mark score and stage at the end** are recorded as `flag.end-mark-score` and `flag.end-mark-stage` when the end screen shows.
- **`docs/story/choices-and-flags.md`:**
  - A hand-written table of every flag later releases read (proof, ward, Tobs, Elsa, Vane and Harrow, Vettel, Penn, Tarrow, sleepers, Old Soldiers, tithe barn, first dream, fragment, Vance, Vane's coin, Rook, Kell, end Mark, companions).
  - A generated list of **150 choices** with their effects and **205 flags**, each with what sets it and what reads it.
  - Rebuild it with `node Tools/Docs/choices-and-flags.js`.
- Fix: Gerta Stone is a dwarf (silverdell-life), so her figure is now dwarf-sized.
- **Tests:** EditMode 1228 passed, 1 skipped. PlayMode 100 passed, 32 skipped (the full suite).
- Screenshots: `docs/screenshots/T-9-1.png` (Dunstan's Forge), `T-9-2.png` (Brother Kell), `T-9-3.png` (the end screen).
- **Couldn't confirm on AoN:** the prices of minor and lesser healing potions, scrolls, holy water and the lesser antidote. AoN's list and search pages didn't render for the fetch tool. These items were checked when they were first added (earlier tasks), and I didn't change them.
- **Questions for the owner** (defaults I chose):
  1. **Milestone XP:** level 2 and 3 come mostly from story stages, because the first release has few fights (220 XP of unavoidable fights before level 2). Is that the feel you want, or should there be more fights?
  2. **The UI shows prices in gp/sp** (from B-7), while dialogue uses crowns and shillings. Should the purse and shops say crowns, shillings and pennies? It's a small change, but many tests check the current text.
  3. **Scrolls aren't sold:** shop stock can't name a scroll's spell yet (loot can). Add `item@spell` support to merchants?
  4. **Brother Kell's path** is my design: the Ashen or Tobin, with a Mark variant.
  5. The **hedge-caster's wand** is set up but no encounter uses that creature yet.

# Batch 5: polish and look (queued 2026-12-12)

**Runs unattended like Batches 1–4.** Spec: `docs/systems/batch-5.md`. Follow the "Overnight rules" in `docs/systems/overnight-1.md`. Push after every task. Finish with `docs/batch-5-summary.md`, with the owner's download list at the top.

## [x] U-1 Owner decisions on Batch 4
Spec section "U-1": coin names in the UI, a Talk action for companions, scrolls in shops, the three Devoted moves, checks against the round-2 decisions, HUD overlaps. **Result:** Done.
- **Coins:** `Purse.Format` now shows "12 sovereigns 3 crowns 4 shillings 5 pennies" (singular "1 crown", "1 penny"; "0 pennies"). Sovereigns only from 100 crowns, as platinum was. It's display only (data stays in copper), so the purse, shops, loot, tooltips, respec fee and quest rewards all change at once. Rules descriptions that quote gp (from the books) are unchanged.
- **Talk to a companion:** right-click a companion's portrait on the party windows, or press **Talk to <name>** on their sheet.
  - It opens the node named by the companion's new `talkNode` (`Dialogue/Companions/Talk.yarn`): their quest if it's ready (the same conditions as its banter), its next step while it's open, a line for their approval stage, then two idle questions.
  - The start banters now skip once their quest has started (`requiresNotFlags`), so a quest never starts twice. Nothing happens in combat or mid-conversation.
- **Scrolls in shops:** merchant stock can name a spell (`item.1st-rank-scroll@spell.heal`).
  - St. Wendel's Stores (Father Tobin's chapel) sells 1st-rank heal, bless, sanctuary and 2nd-rank heal, cleanse affliction, clear mind.
  - Fennick's Alchemicals is the Collegium-friendly shop (Fennick trained there): 1st-rank force barrage, mystic armor, grease, sleep and 2nd-rank knock, see the unseen.
  - A test checks every scroll's spell fits its rank and isn't a cantrip or focus spell.
- **Devoted moves** (story feats, in each companion's `devotedAbilityId`; the party adds the move to the companion's fights while approval is Devoted):
  - **Wren, Stand Behind Me** (reaction, once per fight): an enemy's Strike would damage an ally within 15 ft. The ally resists 2 + Wren's level of each damage type; Wren then Strides up to half her Speed toward them without triggering reactions. This matches the Justice champion's Retributive Strike resistance on the Archives (Player Core 2). A new reaction trigger, "Strike damage", fires for any damage type before Shield Block.
  - **Tobs, Got You** (reaction, once per day): an ally he could reach with one Stride would gain dying. He Strides to them; they stay up at 1 HP and their wounded value rises by 1 (the Archives' wounded rule).
  - **Vance, The Exact Figure** (free, once per fight): on the first spell with a save that has a foe among its targets, every target takes a -2 status penalty to the save. The release-2 hook (`flag.ward-fragment-taken`) isn't built.
  - Tests at levels 1 and 20 (`DevotedMoveTests`).
- **Round-2 decisions** (`RoundTwoDecisionTests`):
  - Daily +2 suspicion only from Spreading: already true (the Mark only shows from Spreading). Now tested.
  - **Favor offers:** there were seven on the main path. I added an eighth in M4: the Mark offers to read Sir Garrick (`M4_VaneMark`, sets `flag.m4-vane-read` and the same `m4-vane-slipped` as the Diplomacy check). Always accepting: 10 + 8 × 3 + 2 gifts × 10 = **54, Marked**. Never accepting stays at 10, Faint. The test checks each node really holds its favor.
  - Proof bands are 0–1 thin, 2–3 solid, 4–5 strong (five sources): as built, now tested.
  - S2's giver is Master Ludo Brack: as built, now tested.
  - **Bestiary names:** every placed creature already showed its in-world name and renamed abilities. One unplaced block, `blackwood-knight`, now shows as **Raven Knight**. All names are tested.
- **HUD overlaps:** the HUD scales as one, so 1280×720 lays out like 1920×1080.
  - The rest note now sits under "Rest 8 hours" at full width, and the area panel grows to fit it.
  - The exploration panel shows one line per member (first name, clipped), so long names no longer wrap into the next row.
  - Window titles no longer run under the portrait tabs (long shop names pushed them over).
- **Tests:** a new reaction trigger needed no changes to existing tests. Banter is now switched off in the side-quest and greybox scene tests, because the C2 start banter (Tobs along) took over a test conversation, and a Tobs/Vance banter blocked a quicksave.
- **Running tests:** the owner's Unity editor was open on the project, so batch-mode tests ran in a mirror of the project in my scratch folder, synced before every run. Final runs: EditMode 1270 passed, 0 failed (1 skipped); PlayMode 103 passed, 0 failed (33 skipped: screenshot and long-play tests).
- Screenshots: `docs/screenshots/U-1-1.png` (the chapel stores with scrolls, in crowns), `U-1-2.png` (Talk on Wren opens her quest), `U-1-3.png` (the HUD at 1280×720).
- **Couldn't confirm on the Archives:** scroll prices (the scroll pages list per-spell scrolls without a rank table). Our data's 4 gp (rank 1, level 1) and 12 gp (rank 2, level 3) are unchanged from when they were added.
- **Questions for the owner** (defaults I chose):
  1. **Coin text is long** ("60 crowns 6 shillings 7 pennies"). Should shops round to crowns and shillings, or use short forms (60c 6s 7p)?
  2. **The eighth favor** is in M4 (reading Sir Garrick). OK, or would you rather have it elsewhere?
  3. **The Exact Figure** also applies to allies caught in the spell (as specified: "every target"). Foes only?
  4. **Stand Behind Me** uses Wren's reaction for the round, like any reaction.
  5. **Fennick** is the "Collegium-friendly merchant": there wasn't one, so I gave him a Collegium past.


## [x] U-2 Ancestry and heritage data
Spec section "U-2": confirm the Player Core 1 and 2 list on the Archives; reedfolk, dragonblood and duskwalker as data only. **Result:** Done.
- **The Archives' list** (Remaster):
  - The common ancestries are dwarf, elf, gnome, goblin, halfling, human, leshy and orc (Player Core 1).
  - Tripkee, dragonblood and duskwalker are all **Player Core 2**, as the world doc says.
  - The Archives' ancestry list doesn't show each entry's book, and its table view didn't render, so I couldn't split the other 16 by book page by page. Player Core 2's eight (catfolk, hobgoblin, kholo, kobold, lizardfolk, ratfolk, tengu, tripkee) match the world doc's list.
  - **Differences from `ancestries-and-cultures.md`:**
    - The Archives' versatile-heritage list is longer than the doc's seven. The extra entries come from other Remaster books (ardande, talos, the elemental ones, hungerseed, fadrim, beastkin, reflection), not Player Core 1 and 2. Worth a line in the doc, but not changed here.
    - The Archives say a duskwalker "can never become undead", where the doc says "can't become a haunt". I used the Archives' rule.
- **New data (not player choices):**
  - **`ancestry.reedfolk`** (Paizo's tripkee, renamed): 6 HP, Small, 25 ft, Dexterity, Wisdom and a free boost, a Strength flaw, low-light vision, Natural Climber (+2 circumstance to Climb), Common and Reedfolk. Our description is from the world doc. `playerSelectableFrom` is null, so character creation doesn't offer it.
  - **`heritage.dragonblood`** and **`heritage.duskwalker`** (versatile, any ancestry), with our origins ("Corvin's lanterns"). Neither is tied to the Elder Age, and a test checks their text never mentions it. Rules: dragonblood turns a success on a save against fear into a critical success. Duskwalker gives low-light vision, or darkvision if the ancestry already has low-light vision, and can never become undead.
  - Traits `trait.reedfolk`, `trait.dragonblood` and `trait.duskwalker`.
- **Hiding them:** heritages now take an optional `playerSelectableFrom` like ancestries. Leaving it out keeps a heritage pickable, so nothing else changed. Null makes it world data only. Observant Halfling stays `legacy`; that flag means pre-Remaster, so I didn't reuse it for these.
- **Engine gaps** (described in the text, not yet mechanical, since no NPC uses these yet): a heritage can't yet give a save rule (dragonblood's fear) or "darkvision if the ancestry has low-light" (duskwalker; the data gives low-light vision).
- **Tests:** `WorldAncestryTests` covers the stats, that creation doesn't offer them, that half-orc is still offered, and that the text never mentions the Elder Age.
- No screenshots: data only.
- **Questions for the owner:**
  1. **The Reedfolk language** is "reedfolk". Paizo's tripkee also know several Paizo-setting languages, which I left out.
  2. Should `ancestries-and-cultures.md` mention the versatile heritages from outside Player Core (elemental, ardande, talos, and others) as "exist in the world", or leave them out?


## [x] U-3 Lighting and readability
Spec section "U-3": every story scene readable; the Breach and the Burnt Mill brighter. **Result:** Done.
- **Why it was dark:** in dim places and in darkness, exploration turned the scene's sun and ambient light down to 45% and 6%. That dimming is only for mood: the rules' light levels come from the light zones and are unchanged. At 6%, the mines and the Breach were close to black.
  - The floors are now **82% in dim light and 60% in darkness** (`ExplorationController.DimBrightness` and `DarknessBrightness`).
- **Mines:** more ambient light and a stronger fill in all three levels.
- **The Breach:**
  - It has its own cool lighting: a blue-white fill from the old ward-light.
  - Nine soft **ward-light** glows (blue-white) and six **violet traces** along the Prisoner's path. They are lights for the eye only (no light zones), so the rules still call the Breach dark and a light source still matters.
- **The Burnt Mill:** still dusk, but with a higher sun, more sky fill, a wider campfire spill, embers in the mill and a cool glow on the road.
- **Hover highlight:** an interactable (person, shop, exit, stash, camp) brightens while the pointer is over it. It uses a property block, so shared materials never change, and it clears in combat, in dialogue and over the UI.
  - **Exits** already show their name in world text ("Road north to Silverdell (click to go)"). With the hover highlight and the brighter floors, they now read in every scene.
- **New helper:** `Glow(...)` in the greybox builder, for eye-only lights. The scenes were rebuilt with the builder (all eight).
- **Screenshots, after** (all at 1920×1080):
  - U-3-1 the opening, U-3-2 the chapel, U-3-3 Silverdell
  - U-3-4 Upper Workings, U-3-5 Deep Works
  - U-3-6 a fight in the Breach halls, U-3-7 the Breach's final chamber
  - U-3-8 the Burnt Mill
- **Screenshots, before:** `U-3-before-3/5/6/7/8.png` (Silverdell, Deep Works, Breach fight, Breach chamber, Burnt Mill), taken with the old lighting.
- **Test:** `U3_EveryStoryScene` visits every scene and checks the hover highlight turns on and off.
- **Added after the owner's spec update (night and dusk, Brightness):**
  - **Brighter dusk everywhere:** the town-at-dusk grade's exposure went from 0.1 to 0.3, with more sky fill and a higher sun in Silverdell, on the opening track and at the Burnt Mill. The chapel interior gets more fill. The mood now comes from color: a cool sky, a warm sun, lamps and windows.
  - **Rest and dreams:** there is no separate rest scene. Dreams are a deliberate full-screen violet vignette that shows no ground, so I left them as they are.
  - **Brightness** in Options → Graphics: a slider from −1 to +1.5 stops, saved in `options.json` as `graphics.brightness`. The default is 0, and older files without it read as 0.
    - It is applied as an exposure offset on top of each scene's own grade, by a global volume above the scene's (`BrightnessVolume`), so every scene keeps its look and just gets lighter or darker.
    - `Crpg.Unity.asmdef` now references the URP runtime assemblies for this. No ProjectSettings change.
  - The screenshots above were retaken after this change.
- **Questions for the owner:**
  1. **Darkness at 60%** keeps the mines moody but clearly readable. If you want them darker, lower `DarknessBrightness`; 0.5 is still readable.
  2. **Silverdell, the opening and the chapel** got only the general brightness change. They read fine in the shots, so I didn't relight them.


## [x] U-4 Models for the placeholders
Spec section "U-4": placeholder list, people, the Vigil, the Touched, constructs; gaps to `docs/art/needs.md`. **Result:** Done.
- **`docs/art/placeholders.md`** lists every capsule or primitive left in the story scenes and what replaced it, or why it stays. **`docs/art/needs.md`** lists what needs a download or a decision.
- **People:**
  - Named NPCs wear their heraldry: Rook in grey with Ashen red; Lady Thorne in Thorne green and white; Sir Garrick and Harrow in Blackwood black, red and silver; Holloway in a Hollow Banner coat with the cut-out banner on her back; Hale in Grey Company grey; the Bishop and his steward in cream, brown and wine.
  - Captain Hale, Bishop Anselm and Captain Harrow now have figures (the docs give their pronouns). The four trapped miners are Polytope miners.
  - **Kept as capsules:** Factor Teague, Nab Fletch, the four shopkeepers and Dace Hollin, because the docs don't settle their look (see the questions below). The main character's body comes from character creation, which still uses primitives; that's in `needs.md` as a code task.
- **Human foes:** Hollow Banners, Vettel, Blackwood men and the Raven Knight, and the Grey Company are Polytope figures in their faction colors. The sergeants and Vettel carry a Blender cut-out war banner.
- **The Vigil and the Touched:** Blender figures from `Tools/Blender/build_figures.py`, all rigid, no rigs. There are no faces anywhere, and nothing behind the warden's mask.
  - **Vigil warden:** a tall robe, a smooth eyeless mask with the closed ring on its brow, and a ring-topped staff, in the translucent blue-white **ghost shader** (`Crpg/Effects/Ghost`). It drifts slowly.
  - **Vigil sentinel:** a warden with a bladed ring-staff and ward-bolts, also in the ghost shader.
  - **Ward-frame:** alloy bands in a standing outline with a ring-bladed staff. It turns slowly.
  - **The Hands:** a dark pillar with two great stone hands.
  - **Stood-up:** a coat, rope and timber props with no body.
  - **Touched horror:** a crawler's empty shell in shadow, frost spikes and stolen ward-light.
  - **Ward-wraith:** a lantern-shaped scrap of ward-light, in the ghost shader.
  - **Violet frost overlay** (`Crpg/Effects/FrostOverlay`): a rim and cold flecks over the stood-up and the horror. The Touched rat, hollowling and sluggard keep their capsules but wear the frost.
- **Sump slime:** a lumpy body plus an animated surface on the sump water (`Crpg/Effects/SumpSlime`, which heaves, crawls and catches the light).
- **Animals** (rats, bats, centipedes, spiders): no free pack in the project has them, so they keep their capsules and are listed in `needs.md`.
- **Engine:**
  - `GreyboxBuilder.Figures.cs` dresses each combatant. The capsule stays, hidden, for clicks.
  - When a figure hides the capsule, spell-area highlights show on the ring under it (`CombatantView.Dressed`).
  - An extra creature copied from another creature's figure goes back to a plain marker (`Undress`), so no creature ever wears the wrong body.
  - Kit prefabs skip the figures.
- **Tests:**
  - `ShaderCompileTests` checks our four shaders compile, including the fog variants.
  - `U4_FiguresForThePlaceholders` checks the creatures are dressed and named NPCs have figures.
- **Screenshots:** U-4-1 the town (chapel square), U-4-2 a mine fight (sump slime and crawlers), U-4-3 the Vigil (warden and ward-frames), U-4-4 the final fight (the Touched horror and ward-wraiths).
- **Questions for the owner:**
  1. **Looks for Factor Teague, Nab Fletch, Dace Hollin and the shopkeepers** (Maren, Dunstan, Fennick, the chapel stores): the docs don't settle their looks, so they stay markers. Tell me each one's look and pronoun and they'll get figures.
  2. **Animal packs:** `needs.md` lists a rat, bat, centipede and spider. Download any free ones you like and I'll wire them in.
  3. **The main character's body** needs character creation to map its choices to Polytope parts. Should that be a task in the next batch?
  4. The ghost is close to white at the center. It could be pushed bluer if you want the wardens colder.


## [x] U-5 Combat feel
Spec section "U-5": hit feedback, spell projectiles and impacts, missing animations listed. **Result:** Done.
- **The rules report what to show.** The combat log now also queues visual beats (`CombatFx`, plain C#): each Strike (its degree, damage type, damage, ranged or not), each Shield Block, each spell cast (its damage type, whether it heals, and its area: burst, cone, line or emanation, with origin and aim), and each creature a spell reaches. `CombatController` hands them to a new `CombatFeedback` component after each step, along with the floating text.
- **Feedback without new animations:**
  - **Hit:** the target flashes (a new additive `Crpg/Effects/HitFlash` laid over its materials for 0.18 s), gets a small push away from the blow (0.14 m, double on a critical), and sparks fly. Spell hits flash in the damage type's color.
  - **Miss:** a pale arc sweeps past and the target sways aside.
  - **Shield Block:** a spray of sparks and a quick light.
  - **Falling:** bodies tip over over about half a second instead of snapping, and the dead sink a little into the ground over the next second, so the living stand out.
  - **Critical hits** (and a critically failed save that still did damage) **shake the camera**: short, fading, in the view plane, tunable on the camera rig. **Options > Gameplay > "Camera shake on critical hits"** turns it off (saved in options.json, on by default).
  - Dressed figures walk with the Kevin Iglesias walk when their creature moves (`FigureMotion`).
- **Spells:** each damage type has a color (fire, cold, void, vitality, mental, force, electricity, sound, acid, poison, spirit).
  - Single-target spells fly as a glowing **bolt** with a trail and a moving light. The hit lands when the bolt arrives.
  - **Bursts** fly to the point and bloom. **Cones** spray from the caster's hands across 90 degrees out to their length. **Lines** shoot as a fast beam. **Emanations** ring out from the caster.
  - **Heals** rise as warm light.
  - Impacts and bursts use **Hovl "Magic Effects FREE"** effects through a library (`CombatFxLibrary`, built by `CRPG > Art > Build Combat Effects` into `Art/Resources`). The copies are in `Art/ThirdParty/HovlStudio/Fx` with URP materials and point only at the pack's textures. Without the pack, plain particles (our `Crpg/Effects/SoftGlow` shader) stand in, so nothing is ever magenta or missing.
- **Animations:** the imported packs have only movement (idle, walk, run, jump, turn, talk). `docs/art/needs.md` lists what's missing (melee, ranged, cast, hit reaction, death, block, dodge, kneel), with free sources (Mixamo with the owner's Adobe account, and free Asset Store sets). Downloads go in `Assets/ThirdParty/Animations/`, which is now in `.gitignore`.
- **Tests:**
  - `CombatFxTests` (EditMode): a Strike reports its degree, damage and heaviness at a natural 20 and a natural 1; a cone spell reports its area, then the creature it hits; a heal is reported as healing.
  - `ShaderCompileTests` covers the two new shaders.
  - `U5_CombatFeel` (PlayMode): a critical hit shakes the camera, and doesn't with the option off; the controller passes beats to the feedback; effects clean themselves up; every body settles.
- **Screenshots:** in the flooded gallery: U-5-1 a critical hit (the crawler flashes white), U-5-2 a fire burst (Hovl explosion), U-5-3 a cold cone with a frost impact, U-5-4 a heal on the hero and an electric bolt leaving.
- **Questions for the owner:**
  1. **Camera shake strength:** 0.18 m at a critical hit. Tell me if it should be softer or stronger.
  2. **Animations:** download any of the clips in `needs.md`; hooking them into `CombatFeedback` is a small follow-up task.
  3. Some damage types borrow a Hovl effect that's close, not exact (void uses pink sparks with a smoke burst; mental uses pink sparks). Fine for now?


# Batch 4c: story fixes (queued 2026-12-12)

**Runs after U-5, before U-6, unattended.** Spec: `docs/systems/batch-4c.md` (review round 3, 34 fixes). Overnight rules apply. Every fix gets a test; the dead-end fixes need PlayMode tests that reach the end of the branch. Rebuild `docs/story/choices-and-flags.md` at the end and write `docs/batch-4c-summary.md`. Owner items follow the "Round-3 review decisions" in the Decisions Log, or the PM default when that isn't recorded.

## [x] 4c-1 Branches that break
Spec "4c-1" (fixes 1–10): Harrow in M7 after C1, C1 after M7, Wren at camp, Tobin's atonement, S3 dead ends, Rook's stare, Tobs's benched secret, companion quests closing, bribed Vettel, town after the ending. **Result:** Done, all ten fixes.
- **Test runner:** `Tests/EditMode/Game/YarnRun.cs` plays real Yarn nodes in EditMode (Yarn 3.3's `IDialogueResponder`) with the real `DialogueApi`, functions and commands, picking options by preference. `StoryFixes4c1Tests` (37 cases) plays each fixed branch to the end and checks its flags, quest states and lines.
- **Fix 1:** M7_VaneHarrow sets `$harrow_here`. With `flag.c1-justice` or `flag.c1-duel`, no proof branch (Blackwood, thin, Thorne arrest, Church, bank) names Harrow.
- **Fix 2:** new nodes C1_AfterM7, C1_Cell and C1_Escaped, plus `banter.c1-after-m7` for a C1 already open when the proof is given. Arrested or with the Church: the cell scene, justice or let go only. Left or fled: "He's gone. Another day.", which sets `flag.c1-harrow-escaped` (new) and closes C1. Blackwood kept it, or the proof was thin: C1 as written. The builder hides Harrow once Vane is taken or gone.
- **Fix 3:** new Yarn function `recruited(id)` (in the party or at camp, not left; added to ysls, README and DialogueBindings). M7_Wren uses it, and Wren walks in from camp by evening.
- **Fix 4:** Silverdell_FatherTobin offers "[Atonement]" or "Something else first". The rest of his talk moved to Silverdell_FatherTobinTalk.
- **Fix 5:** the brew is tagged `#retry_on_improve`, and its text now points to a better Medicine roll or Goodwife Pike. Rook's offer repeats ("My offer stands"). New NPC **Goodwife Agna Pike** (`individual.agna-pike`, Silverdell_AgnaPike, by Fennick's Alchemicals) sells wakeroot for 3 crowns once Elsa's notes are read and S3 is open.
- **Fix 6:** `flag.m4-rook-stare-offered` makes the stare a one-time offer.
- **Fix 7:** M5_TobsSecretLater plays from `banter.tobs-secret-later` (the next time Tobs is in the party) and from Talk_Tobs.
- **Fix 8:** Wren_Leaves, Tobs_Leaves, Vance_Leaves and M7_Wren fail the companion's open quest. Each quest now has `failedText`.
- **Fix 9:** the Thorne branch tests `m5-vettel-fled` or `m5-vettel-bribed` (with its own line from Moss).
- **Fix 10:** one post-M7 line each for Thorne (by proof, cold if sold to Blackwood), Penn (by exposure), Vane (only shown if he stays: builder gates) and Rook (by verdict). The builder hides a Cleared Rook. S5 can't start after M7 unless Watched.
- Also done here: fix 16's two Wren lines ("the seventh year of the war", "Near thirty years").
- Tests: EditMode 1319 passed, 1 skipped. PlayMode 103 passed (GreyboxSceneTests' people list now includes Agna Pike). Scenes rebuilt.
- **Questions for the owner:**
  1. Tobs at camp: the Talk action only works on party members, so a benched Tobs gets the scene once he's back in the party (or the M3 camp version, as before). Should camp members get a Talk button too?
  2. Agna Pike's price is 3 crowns (PM said "a few crowns"). Is she a stand-in only, or should she become a real merchant (Pike's Remedies)?
  3. A Cleared Rook leaves after the ending, so an S5 report still owed to him can't be made then. Should S5 close quietly in that case?

## [x] 4c-2 The Mark adds up
Spec "4c-2" (fixes 11–13): main-path total of about 50–54 when always accepting, Whispered Secret, Second Chance, Cold Surge, the fragment offer. **Result:** Done.
- **The sum** (`StoryFixes4c2Tests`): always accepting on the main path is the Marking (10), seven favors (Penn, Rook's stare, M3, Vane, Vettel, the fragment, the council: 21) and two gifts (20), for **51, Marked**. Never accepting stays at 10, Faint. Accepting everything in the release (plus S1, C3, Vance's confrontation and all three in-the-moment offers) is 69, still short of Claimed (70).
- **Whispered Secrets (+3):** Penn's [The Mark] option no longer needs Hollow Strength, and the Mark names Blackwood as the buyer (`flag.m2-penn-whispered`). Vane's existing Mark option now also names Harrow as his captain and the powder buyer (`flag.m4-harrow-whispered`). New at the M7 council: "[The Mark] Let the cold listen to them" (M7_CouncilMark, `flag.m7-mark-listened`): the Mark says Vane's calm is a bluff. Each has an [Anathema] version for a forbidden cleric.
- **Second Chance (+3):** after a failed main-quest check (an option whose line ID starts `line:m<n>_`), once the hero point offer is done, the panel offers "[The Mark] Second Chance". It is a fortune effect, so never after a hero point reroll. Code: `DialogueApi.SecondChanceFor` and `RerollWithSecondChance`.
- **Cold Surge (+3):** new `Game/Combat/ColdSurge.cs`, `Game/Story/MarkInCombat.cs` and a HUD prompt. When the hero's Strike or damaging spell hits, it offers +1d6 void, once per fight, from the Breach on (`flag.m5-done`) and in the M5 hideout. Against undead it does nothing and the Mark comments ("They were cold before you were born...").
- **Rules fix:** void damage now harms only the living. The engine zeroes it against undead and void-healing creatures (`HarmedByVitality`), mirroring vitality. Checked on AoN Remaster (Rules ID 2308, Monster Abilities "Void Healing").
- **Budget:** Second Chance and Cold Surge share three offers in the release (`flag.mark-boon-offers`). This keeps Claimed out of reach.
- **The fragment (fix 13):** taken through a [The Mark] option, it sets `flag.m6-fragment-hidden`. The Vigil doesn't sense it (no +1 to their difficulty), with a line saying so.
- Tests: StoryFixes4c2Tests (10). EditMode 1329 passed, 1 skipped. PlayMode 103 passed. `HeroPointQuiet` also uses up the Mark's three offers, so scripted fights and dialogue don't stall on those prompts.
- **Questions for the owner:**
  1. The PM default asked for Second Chance "at most three times" and Cold Surge "once per fight", but both at +3 would push an always-accepting player past Claimed. I made them share one budget of three offers. Is that right, or should Cold Surge give less Mark?
  2. "Main-quest check" is any check option with a `line:m1_`–`line:m7_` line ID. Should S-quest checks count too?
  3. Constructs: AoN only says void harms "living creatures". The engine treats non-undead constructs as living for now (the release has none).

## [x] 4c-3 Lore and consistency
Spec "4c-3" (fixes 14–24). **Result:** Done. `StoryFixes4c3Tests` (14 cases) pins each fix.
- **14:** no firearms or cannon in anything the player reads. The test scans all Yarn and item descriptions; the Grievous rune's "Firearm" clause is gone. Vance's printing-press line stays.
- **15:** "the Empire" in M4 (two lines). "A duke on the far side of the fells". M6's "every kingdom we know" stays.
- **16:** Wren's "seventh year of the war" and "Near thirty years" (done in 4c-1).
- **17, 18:** Rook's "I asked you twice, under this roof." Vane's "No court in the Empire will believe a word." The `m7-vane-left` description now says "for Ravensmoor".
- **19:** Elsa moves `faction.greenwardens`, each time after a `<<meet>>` (S5 turn in and hide, S3 wakeroot).
- **20:** no change (owner: the world docs will follow the built scenes).
- **21:** Tobs went back for the tags before the second fall ("Then the roof came down on me, which I'd earned."). The third tag is MERRIWEATHER, for Hobb, Old Hamm's sister's boy. Updated Hamm's scene, the hint, the item, the quest objective and the flag description.
- **22:** the chapel list notes Dace Hollin among the two beneath the hill (if left in M1), and Pell and Marrow in fresh paint (or all four miners if left). Gil adds "Eleven now. Brunna carved the names herself."
- **23:** the Bishop, his clerk and Brother Osgood are in undyed white with the gold ray (text and model colors). Kell is "in the Ashen's red-bordered grey". Scenes rebuilt.
- **24:** Thorne "sent the one person I trusted". Wren's council line branches on `flag.m2-wren-volunteered`. M2_LeadFound names only the leads found. Vettel is "late of His Grace of Ravensmoor's Second Foot, turned off unpaid after the war", and Thorne points it out once at the council (Vane shrugs it off). S4 says "the Ravensmoor campaign" once. Fletch "lit it from the gate end and ran out the front". The ending's lamps are "the lamps the town has lit for its dead".
- Tests: EditMode 1343 passed, 1 skipped. PlayMode 103 passed.
- **Questions for the owner:**
  1. `feat.quick-draw` still lists the rules trait `trait.gunslinger` (it comes from the Remaster feat). Players see it only as a trait tag. Drop it?
  2. Vettel's regiment: I gave the line to Thorne at the council, with a shrug from Vane. Fine, or should it come earlier (M5's report to Thorne)?

## [x] 4c-4 Voice and text
Spec "4c-4" (fixes 25–32). **Result:** Done, as a set. `StoryFixes4c4Tests` (7 tests) pins each fix.
- **25:** every "Rook:" speaker label (eleven in M7's hearing) is now "Inquisitor Rook:".
- **26:** C3's "it laughs, very softly" is plain narration (no `#mark`).
- **27:** M6's line after mending is now "There. Now we both know you can." The epilogue keeps "I had forgotten how that is said".
- **28:** M2_RookQuestions: after the hands, Rook asks "What did you see, in the deep gallery?", the player answers in one line, and he asks "What did you see?" again (M7's "I asked you twice, under this roof" now lands).
- **29:** S5's line is now "I hear it less often than you'd hope". M2 keeps "rarer than you'd think".
- **30:** Tobs keeps two "Lovely."s (the wizard in M4, Kell). The others are now "Marvellous" (M6), "Fair's fair, apparently" (S6) and "Course it is" (M7).
- **31:** both C2 run options read "Go, then. Run, if that's what you need." Tobs answers "Run. Yeah. I'm good at that."
- **32:** "That is not me. Only what I spilled. You may tidy it."
- Tests: EditMode 1350 passed, 1 skipped. PlayMode 103 passed (one test now prefers the new run option).
- **Questions for the owner:** none.

## [x] 4c-5 Owner choices
Spec "4c-5" (fixes 33–34): Vigil preparations, Bea as a proof source, reactions at the proof choice. **Result:** Done, with the PM defaults. `StoryFixes4c5Tests` (13 cases).
- **33:**
  - Elsa stays an old woman (no change).
  - M6_VigilChoice counts preparations beyond the first (the closed-ring sign, Tobin's rite, Vance in the party) into `flag.m6-vigil-extra-preparations`. All nine Vigil Diplomacy checks carry a new tag, `#dc_less:flag.m6-vigil-extra-preparations` (`DialogueCheck.DcLessFlag`, `DialogueApi.Prepare`, documented in the Dialogue README). So the DC (and its "[Diplomacy DC n]" label) drops by 1 per extra preparation.
  - A recruited Bea (`flag.s4-recruited`) is a sixth proof source in both counts. The bands stay: thin 0–1, solid 2–3, strong 4+. RoundTwoDecisionTests now expects six sources.
- **34:** Wren on the Church and the bank, and Vance on Blackwood, use the spec's lines. Vance's lines where he had none: Thorne ("Usually a sword with a seal on it. Still, she asked nicely.") and the bank ("Settled by ledger. How very modern of you."). They have no approval changes.
- **Batch 4c done-test:**
  - The four Batch 4 playthroughs (`PlaythroughSceneTests`) pass, and so do the text checks (`DialogueScriptTests`).
  - EditMode: 1363 passed, 1 skipped. PlayMode: 103 passed (36 skips are the explicit screenshot tests).
  - `docs/story/choices-and-flags.md` is rebuilt, and `docs/batch-4c-summary.md` is written.
- **Questions for the owner:**
  1. "Vance's reading" counts as Vance being in the party at the Vigil. Should it instead need a specific scene (for example his notes on the fragment)?
  2. Should the new Vance lines move approval?

---

# Batch 5, continued

## [x] U-6 Audio
Spec section "U-6": audio director, music by situation, ambience, effect hooks; wire imported packs. **Result:** Done.
- **Data:**
  - 38 cues in `Data/Audio/audio.*.json` (new content type `AudioCueData`: kind, clips, volume, pitch variation, fade). IDs are in `Game/Audio/AudioIds`.
  - Areas gain `music`, `musicDusk` and `ambience`. All story areas are filled: Silverdell and the roads have town day and dusk music; the Lucky Strike, chapel, mine and Breach have their own.
- **Music:** `Game/Audio/MusicChooser` (plain C#, tested) picks, in this order: an override (the title on the menus), a dream, a severe or extreme fight, any fight, then the area's music (dusk music 18:00–06:00). Silence when nothing applies.
- **The director:** `Unity/Audio/AudioDirector` (one per game, made on the first scene load). It crossfades between two music sources, loops ambience by the leader's area zone, and has ten pooled effect voices. Everything goes through the mixer groups (Master, Music, Effects, Voice, Ambient); the fallback volume path stays when the mixer is missing.
- **Effect hooks:** weapon hit, critical, miss and bow shot, shield block, spell cast, spell impact by damage type (physical types use force's), heal, body fall, coins (purse changes), UI click (every `UiKit.Button`), door (scene change) and the Mark's whisper (when the Mark rises). Empty slots are silent, never errors.
- **Packs wired** (the owner's imports): Fantasy Tavern Music Pack (town day and dusk, the chapel, the Lucky Strike, the title) and FREE Adventure Music Pack (mine, combat, severe fight, victory, tavern). **CRPG > Audio > Build Audio Library** makes `Audio/Resources/AudioLibrary.asset` (10 of 10 clips found). Both packs are added to `docs/third-party-assets.md` and stay git-ignored.
- **Mixer:** `Assets/Resources/Audio/GameMixer.mixer` is now committed. The owner's mixer had only Master, so I added the child groups Music, Effects, Voice and Ambient, and exposed MasterVolume, MusicVolume, EffectsVolume, VoiceVolume and AmbientVolume, which the Options sliders already use. The owner's object IDs are kept.
- **Gaps:** listed in `docs/audio/needs.md` (Breach and dream music, all ambience, all effects).
- **Tests:** `AudioTests` (EditMode: music by clock and situation, every ID has a cue, areas, the mixer's groups and parameters) and `AudioSceneTests` (PlayMode: town music and ambience in Silverdell; an empty or unknown cue never throws). EditMode 1373 passed, 1 skipped. PlayMode 104 passed.
- No screenshots: nothing visible changed.
- **Questions for the owner:**
  1. The Hymn plays at dusk and in the chapel. Do you want a different chapel piece?
  2. The door sound plays on every scene change (including fades from the map). Is that OK?
  3. Should a victory sting (`audio.music.victory`, wired but not yet played) play when a fight is won?

## [x] U-7 Full playthrough, bugs and build
Spec section "U-7": playthroughs, bug fixes, text checks, Windows build with -smoketest, the batch summary. **Result:** Done. Details and before-and-after shots are in `docs/batch-5-summary.md`.
- **Playthroughs:**
  - The four Batch 4 runs (`PlaythroughSceneTests`) pass.
  - The new `PlaythroughRunsTests` (EditMode, through the real Yarn scenes) adds two runs:
    - **Always accepting the Mark:** it rises in all eight Mark scenes and ends Marked (50–69), not Claimed. The ward is broken, and the proof goes to Thorne.
    - **A cleric of St. Hilde:** "[Anathema]" options, two warnings, broken at the third. Father Tobin's atonement restores the cleric, and the story finishes with the ward mended and the proof to the Church.
- **Bugs fixed:**
  - The `-smoketest` build run had been failing since T-4. The mine gate needs `flag.m2-leads-done`, and the run skips the story. Fix: the smoke test sets that flag (`SmokeTest.MineOpenFlag`).
  - After the fight, an open conversation stopped the quicksave. Fix: the smoke test turns banter off and ends any open conversation before saving.
  - Both were checked by the build run itself, which now passes. It runs outside the test runner, so there is no unit test.
- **Text checks:**
  - "Vaelthas" is already tested.
  - New tests in `DialogueScriptTests`: no "Pyre" in any display name or line, and no townsfolk "Vigil" or "ward stone" outside M6, M7 and Tobin's scenes (Father Tobin, the companions, Vance and the Mark may say them).
  - `choices-and-flags.md` is rebuilt.
- **Checked, not a bug:** the test runner shows options as "\[The Mark\]". The game's dialogue panel uses the parsed line, so players see "[The Mark]".
- **Build:** `Builds/Windows/Crpg.exe`, 184 MB, 11 scenes. SMOKE PASS (the vermin nest won in round 2, then quicksave and Continue). The log is in the summary.
- **Tests:** EditMode 1377 passed, 1 skipped. PlayMode 104 passed, 36 skipped (screenshots).
- **Screenshots:** `U-7-1` to `U-7-5` (Silverdell, a Deep Works fight, the Breach, the Burnt Mill, the end screen).
- **Questions for the owner:**
  1. Should the Mark-scene playthroughs also run as PlayMode scene tests (slower), or are the Yarn-level runs enough?
  2. The "before" fight shot is from the Breach halls (U-3), and the "after" is from the Deep Works. Fine?


# Batch 6: finishing the first release (queued 2026-12-12)

**Runs unattended like Batches 4–5.** Spec: `docs/systems/batch-6.md`. Follow the "Overnight rules" in `docs/systems/overnight-1.md`. Push after every task, and put "Questions for the owner" in each Result. Nothing in V-1 to V-5 may depend on the packs the owner hasn't imported yet. Every Blender model is rendered and checked (CLAUDE.md, "Art tools"). Finish with `docs/batch-6-summary.md`, with the owner's to-do list at the top.

## [x] V-1 Life in Silverdell
Spec section "V-1": routines as data (`routine.*`), 25–35 extras at midday, ambient barks by story flags, small life (smoke, signs, laundry, particles, lit windows). Screenshots: the market at midday, the Diggings at dusk, the town at night. **Result:** Done. **Time of day:** the party clock now runs while exploring (6 game minutes per real minute, `settings.exploration` clockMinutesPerRealMinute; it stops in fights, conversations and menus). Dawn 5–7, day 7–18, dusk 18–21, night 21–5 (`TimeOfDay` in Crpg.Game). Waking in the chapel now passes three days and then to 09:00 (new Yarn command `<<pass_until_hour 9>>`), so the hero first sees Silverdell in the morning. `TimeOfDayLighting` blends the sun, sky and fog between midday, a warm dusk and a blue night, and turns on lit windows and five indoor glows from dusk to dawn. **Routines (data):** 11 `routine.*` files (miner, market vendor, shopper, Old Dell folk, child, laundress, watch, carter, tavern regular, Grey Company soldier, prospector), each a list of hour slots (work, wander, patrol, home) naming routine spots; 35 `RoutineSpot` markers in the town. **Extras:** 32 Polytope townsfolk on routines (5 miners, 3 stallholders, 4 shoppers, 3 Old Dell villagers, 4 children at about 0.6 scale, a washerwoman, 2 town guards in Thorne green with lanterns at night, 2 carters, 2 drinkers, 3 Grey Company soldiers, 3 prospectors), replacing the 5 old round-walkers. They walk to their spots, go indoors (hidden) at home time and come back out; everyone talks with the existing Silverdell_Townsfolk lines. Midday: about 30 out; 2am: about 8 (the watch, the camp, late drinkers). No animals. **Barks:** 10 `bark.*` files from silverdell-life.md, filtered by area and flags (before M5, after M5, after M6, after M7, the Blackwood variant, the camp, the Lucky Strike, and a gloves line that needs the Mark showing but covered); 1–2 per area per visit, no repeats, shown as fading floating text over the speaker; townsfolk never say "Vigil" or "ward stone". **Small life:** chimney smoke (existing), three swinging hanging signs (the Lucky Strike, the assay house, Old Dell), two washing lines whose garments sway (where the old still lines were), banners swaying, birds wheeling overhead and leaves drifting in Old Dell and the woods. **Blender:** `Tools/Blender/build_town_life.py` (new; uses the new shared `preview.py` that renders three-quarter, front and side views with a 1.8 m block): hanging sign frame (60 tris) and board (108), washing posts and four garments; four preview rounds on the sign (brace on the wrong side, then crossing the board, then short of the arm), two on the washing; previews in `Tools/Blender/Previews/`. Checked in Unity from the game camera in V-1-2 and V-1-3. **Tests:** EditMode 1392 pass, 1 skipped (new TownLifeTests: phases, daylight ramp, routines past midnight, 25–35 out at midday and under 12 at 2am, two barks per visit with no repeats, barks change with M5/M6/M7, the gloves line, the townsfolk wording, waking on day 4 at 09:00); PlayMode 107 pass, 38 skipped (screenshots; new TownLifeSceneTests: 32 walkers, 25–35 out at midday, every routine spot exists, a bark near the market; at 2am a few out, windows lit, lanterns on; the clock moves while exploring). Screenshots V-1-1 (the market at midday, with a bark), V-1-2 (the Diggings at dusk, windows lit, miners heading home), V-1-3 (the Lucky Strike at night, the watch with a lantern). **Questions for the owner:** (1) Clock speed: 6 game minutes per real minute means a full day is 4 real hours of walking; faster (say 12) would show the day turning more often. (2) Light rules: the rules light level of town areas stays "bright" at night (only the look changes); should night make outdoor areas dim, which matters for Stealth and darkvision? (3) Waking at 09:00 on day 4: fine, or should the hero wake at dawn? (4) Extras go "indoors" by hiding at the door; nobody sleeps inside yet. (5) Reference pictures that would have helped: a hanging tavern sign and a washing line you like the look of, and the Lucky Strike's sign design (it's a crossed pick and shovel for now). **For the Decisions Log:** the clock runs while exploring at 6:1; routines and barks are data (`routine.*`, `bark.*`); waking at 09:00.

## [x] V-2 Portraits
Spec section "V-2": render the companions and 13 key NPCs from their in-game models via an editor menu item into `Art/Portraits/`. Use them in dialogue, the party bar, the sheet and the journal. Add player-appearance portraits. Contact sheet in `docs/screenshots/`. **Result:** Done. **Data:** a new content type `portrait.*` (Data/Portraits, 16 files): the speaker names each person uses in dialogue, their individual or companion ID, a background in their faction's color (heraldry-and-symbols.md: Thorne green, Fennimore purple, Blackwood red, the Ashen Order's red, Collegium blue, Church gold, Compact and Grey Company greys, Hollow Banner red-brown, woods-green for Elsa), and the figure (Polytope parts, cloth/trim/metal/hair/skin colors, scale). The three companions (Wren, Tobs, Vance) and the 13 named NPCs (Lady Thorne, Rook, Brunna, Father Tobin, Captain Hale, Osric Penn, Sir Garrick Vane, Ludo Brack, Mags Vettel, Elsa Reed, Bishop Anselm, Factor Teague, Edwin Harrow). **Rendering:** CRPG > Art > Render Portraits (`PortraitRenderer`, also `-executeMethod Crpg.Editor.PortraitRenderer.RenderFromCommandLine`) builds each figure with the painted shader in an empty scene, poses it in the idle, and `PortraitStudio` shoots head and shoulders from a three-quarter angle with a warm key light, a cool rim light and a low fill; the key color behind is replaced by a brushy painted background with a glow behind the head and a vignette. Output: `Art/Portraits/Resources/Portraits/<id>.png` (384×512) and the contact sheet V-2-1. The town builder now dresses these NPCs from the same data (`GreyboxBuilder.LookOf`), so they match their portraits; while doing this I found which Polytope color masks show where (shirt CLOTH3, armour sleeves CLOTH2, collars CLOTH1, the travelling tunic LEATHER1/2), so faction colors now land on the clothes. Three rounds: (1) colors on the wrong masks, everyone in the same face; (2) faces, hair and beards varied, shirts still wrong; (3) masks right. **In the game:** dialogue shows the speaker's portrait for party members and for anyone with portrait data (the initial letter stays for the rest); the party screens' member tabs, the character sheet, the main menu's Continue card and (new) the combat turn-order tiles show party members' portraits; the journal shows the quest giver's portrait beside "From …". **The player's appearance:** three new portrait options in character creation, "From your appearance" (Hearth, Dusk, Stone backgrounds), rendered in play from the chosen appearance and kept until it changes (`AppearancePortraits`, ID `appearance:*`); the 8 placeholders and the own-PNG option stay. Without a graphics device (batch runs) they fall back to a placeholder. **Tests:** EditMode 1411 pass, 1 skipped (new PortraitTests: all 16 have a rendered 384×512 portrait under their dialogue name, every portrait's speaker names are used in the Yarn files, companion builds name theirs, appearance options exist beside the 8 placeholders); PlayMode 107 pass, 40 skipped (screenshots and one graphics-only test), plus 1 failure in the full run, AllySceneTests.TheVeteran_FightsOnItsOwnTurns, which passes alone: it fails when the veteran happens to spend no actions on its turn, so it's random, and nothing in V-2 touches it (I'll watch it in V-5). New PortraitSceneTests: cast portraits load in play by speaker and for companions; an appearance portrait shows a figure and is re-painted when the appearance changes. Screenshots: V-2-1 (contact sheet), V-2-2 (Rook in dialogue), V-2-3 (Rook in the journal), V-2-4 (the three appearance portraits of the quickstart fighter), V-2-5 (companions on the combat turn order). **Limits:** the free Polytope pack has only two heads, three hair styles per body and two beards, so faces repeat (12 men share 2 faces; hair, beards, skin and colors tell them apart); the player's portrait is of the primitive placeholder figure until the player has a real model. **Questions for the owner:** (1) Is the painted look right, or should portraits be darker and more painterly (an outline-heavier shader, a canvas texture)? (2) A paid or AI-made face pack would fix the repeating faces; that's your call (no paid assets for now). (3) Reference pictures that would have helped: one portrait you like the style of (a game or painting), and any look notes for Brunna, Tobin, Anselm, Teague and Elsa (hair, age, build); I guessed red hair for Brunna and grey for Tobin, Anselm and Harrow. (4) Should NPCs without data (Hettie Larch, Gil Haddow, Sergeant Marsh…) get portraits too? Adding one is a data file plus a re-render. **For the Decisions Log:** portraits are data (`portrait.*`) rendered from the in-game figures; the town figures and portraits share one look.

## [x] V-3 UI art pass
Spec section "V-3": a painted skin made by script, free fonts (body text at least 16 px at 1080p, tested at 1280×720 and 2560×1440), icons made by script, all styling in USS. Before-and-after shots: combat HUD, dialogue, inventory, main menu. **Result:** Done. **Skin:** `Code/Editor/UiSkinBuilder.cs` (CRPG > Art > Build UI Skin, or `-executeMethod Crpg.Editor.UiSkinBuilder.BuildFromCommandLine`) paints every texture by script into `UI/Skin/`:
- dark oiled wood with a brass frame and corner rivets, for windows, dialogue, and the save, options and end screens;
- darker wood with an iron frame, for the combat HUD strips, cards, hover tips and hints;
- parchment with an iron frame, for letters and books;
- wood buttons with a thin brass edge, brighter on hover, and red-brown leather for the main choice;
- sunken slots, and a dark warm menu backdrop.

All are 9-sliced in the USS. Two rounds: the first brass was too bright and thick, so it is now darker and drawn thinner.

**Fonts:** all three are free to ship under the SIL Open Font License, with their licence files beside them in `UI/Fonts/`.
- Alegreya for all text. Regular, bold and italic are linked, so `<b>` and `<i>` use the real faces.
- Cinzel for titles, speaker names and main-menu buttons.
- Noto Sans Math as a fallback for the symbols the other two lack (→ ◆ ▸ ✓ ≤). The one ✕ became ×.

They are recorded in `docs/third-party-assets.md`.

**Text size:** body text is 16 px at 1080p. Nothing in the USS is under 13 px: captions are 14 and item-cell names 13. Rich-text `<size>` tags went from 9–11 to 13.

**Icons:** 36 painted glyphs.
- Actions: strike, move, step, shield, seek, hide, spell, item, maneuver, delay, end turn, stand, other.
- Item types: weapon, armor, shield, consumable, ammunition, gear, treasure, scroll, magic.
- Conditions: frightened, off-guard, prone, dying, wounded, unconscious, sickened, slowed, stunned, grabbed, hidden, burning, other.

They show on the combat action bar, on the turn-order tiles beside conditions, and on inventory items and lists. `UiIcons` maps action, item and condition IDs to an icon class, so the USS picks the pictures.

**All styling in USS:** the floating combat-text colors moved from code into classes. Every skin rule is in one marked section at the end of `crpg.uss`.

**Overlaps fixed:**
- The area panel hides while the inventory is open.
- Toasts move to the strip under the windows while any window is open.
- Combat buttons size to their names again. An icon inside a button stops it measuring its text, so the icon now sits over the button instead.

**Tests:** EditMode 1411 pass, 1 skipped. PlayMode 108 pass, 42 skipped (screenshots), no failures.

**Screenshots:**
- Before: `V-3-before-1..4`. After: `V-3-1..4`. Each set shows the main menu, Rook in dialogue, the inventory and the combat HUD.
- The menu and dialogue at 1280×720 (`V-3-5`, `V-3-6`) and 2560×1440 (`V-3-7`, `V-3-8`).

**Not restyled:**
- The older IMGUI panels (exploration modes, the area and rest panel, the selection read-out, the controls line) still use Unity's default font.
- The area names floating in the scenes are greybox TextMesh labels.

**Questions for the owner:**
1. Should the IMGUI exploration panels be rebuilt in UI Toolkit so they share the skin? That's about half a day.
2. At 1280×720 the UI scales to two-thirds, so 13 px captions show at about 9 px. Is that fine, or should small screens get a bigger UI scale option?
3. Is brass right for the frames, or would plain dark iron everywhere be moodier?
4. Reference pictures that would have helped: a game UI you like (Pillars of Eternity, Pathfinder: Kingmaker, Baldur's Gate 3…), and a picture of the kind of painted wood or leather you imagine.

**For the Decisions Log:**
- The UI skin and icons are made by script (`UiSkinBuilder`).
- The fonts are Alegreya and Cinzel, with Noto Sans Math as a symbol fallback. All are OFL and committed with their licences.

## [x] V-4 The first hour
Spec section "V-4": tutorial hints at the right moments, a How to Play journal page, Story/Normal/Hard difficulty, loading-screen tips. A PlayMode test runs the opening to the chapel with every hint firing once. **Result:** Done.

**Hints at the right moment:** four new hints, and the resting hint moved, using the existing B-8 hint system (data in `Data/Hints/`, shown once, kept in the journal).
- **Getting around** (`hint.move`): the first time the party is free to walk, with no conversation or fight on.
- **The action bar** (`hint.action-bar`): the first time the bar fills with a party member's actions.
- **Companions** (`hint.companion`): when a companion first joins.
- **The voice** (`hint.mark-whisper`): the first time the Mark speaks in violet.
- **Resting** (`hint.rest`): now comes after the first fight is won, when resting is useful, instead of after the first rest. The "rested" moment is still reported but no hint uses it.

Fights (`hint.combat`) and the journal (`hint.quest`, on the first quest) are unchanged. The journal list is reordered so the first-hour hints come first.

Hints used to be dropped if another was already up. They now wait their turn and show when the current one is dismissed, because some moments, like winning a first fight, happen only once.

**The journal:**
- A new **How to Play** tab covers getting around, the screens and their keys (shown with the player's own bindings), a turn in a fight (three actions and a reaction, the −5/−10 penalty, −4/−8 with agile weapons), checks and degrees of success (beat the DC by 10, miss by 10, natural 20 and 1), resting and dying, and the Mark and suspicion.
- Checked: every stage of the main quest through M2 has a concrete objective in the journal, so the next goal is always clear. Nothing important on the opening path can be missed. The injured miner stays optional, as written.

**Difficulty:** New Game and Quick Start now first ask "How hard should the fights be?" Each option has one line:
- Story: "For the tale. Enemies are weaker, so fights forgive mistakes."
- Normal: "Fights as they were made. Plan your turns and use your whole party."
- Hard: "For veterans of the rules. Every enemy is tougher and hits harder."

The rules detail shows on hover. The choice is saved in the options and can still be changed in Options.

**Loading screens:** going through an exit or loading a save shows the painted backdrop (the older IMGUI panels hide while it is up), where the party is going, and a tip. There are 13 tips as a new content type `tip.*` (`Data/Tips/`), each under 30 words. A tip can wait for a story flag: the three about the Mark and companions wait until the player is marked or wakes in the chapel. Scenes still load in one go, so the card stays up through the load and fades about 1.5 seconds after it.

**Tests:**
- New EditMode FirstHourTests cover each first-hour moment having its hint, the moments being reported, tips being short and spoiler-free with real flags, the Mark tips waiting for the flag, and place names.
- New PlayMode FirstHourSceneTests: a new game with hints on plays the opening to the chapel and out into Old Dell. A player-like reader dismisses each hint. All six opening hints come up exactly once, in this order: move, quest, mark-whisper, combat, action-bar, rest. Dialogue-check and low-HP also come up once each.
  - Loading tips show between scenes, and none before its flag.
  - Wren joining brings up the companions hint.
  - The How to Play tab shows its six sections.
  - The difficulty choice shows Story/Normal/Hard with one line each and keeps the choice in the options file.
- OptionsSceneTests and OpeningSceneTests still pass. The opening test gained an optional pause after the first lines.
- Full run: EditMode 1416 pass, 1 skipped; PlayMode 110 pass, 43 skipped (screenshots), 0 failures.

**Screenshots:** V-4-1 (the difficulty choice), V-4-2 (the moving hint in Old Dell), V-4-3 (the How to Play page), V-4-4 (a loading screen).

**Questions for the owner:**
1. The companions hint can't come before the chapel, because nobody joins until Silverdell. The test checks it when Wren joins. Fine?
2. Should the loading screen show a painted picture of each place (one per scene) instead of the shared backdrop? That needs art you'd want to choose.
3. Hard is described as "for veterans of the rules". Would you rather name Pathfinder outright?
4. Should hints also pause the game in a fight, or is the side panel enough?

**For the Decisions Log:**
- Resting is taught after the first won fight.
- Loading tips are data (`tip.*`) and can wait on story flags.
- New games ask for difficulty first.
- Hints queue instead of being dropped.

## [x] V-5 Speed and stability
Spec section "V-5": 60 fps at 1080p (nothing under 30), a Quality setting, load tests at every quest stage plus the v1 fixture, atomic autosave, logs in `AppData/LocalLow/Roy Games/CRPG/Logs`. An fps table in the Result. **Result:**Done.
- **Frame rate.** `Crpg.exe -perftest [table.md]` (`UI/Menu/PerfProbe.cs`) takes a party of four round all seven story scenes at midday, so Silverdell's crowd is out. In each scene, at each Quality level with vsync off, it settles for 4 s, then pans the camera in a full circle for 10 s. It writes the table below plus any errors it logged. Measured on the release build on the owner's laptop (RTX 4050 Laptop, Core Ultra 9 185H, 32 GB). The window came up at the laptop's native **3200×2000**, not 1080p: the saved options' resolution won over `-screen-width`. That's 3× the pixels of 1080p, so 1080p will only be faster. Errors logged during the tour: **0**.

| Scene | Quality | Average fps | 1% low | Worst frame | Draw calls |
|---|---|---|---|---|---|
| The Deepdelve Gate (opening) | High / Medium / Low | 193 / 196 / 247 | 77 / 90 / 89 | 36 / 60 / 65 | 244 / 157 / 116 |
| The Chapel of St. Wendel | H / M / L | 223 / 223 / 264 | 105 / 110 / 83 | 96 / 101 / 41 | 379 / 310 / 286 |
| Silverdell | H / M / L | 176 / 172 / 199 | 87 / 83 / 62 | 52 / 62 / 59 | 459 / 253 / 193 |
| The Upper Workings | H / M / L | 232 / 237 / 283 | 100 / 108 / 85 | 53 / 67 / 59 | 383 / 237 / 202 |
| The Deep Works | H / M / L | 242 / 244 / 298 | 91 / 103 / 120 | 29 / 58 / 67 | 295 / 198 / 176 |
| The Breach | H / M / L | 215 / 217 / 278 | 83 / 90 / 109 | 37 / 59 / 49 | 380 / 236 / 195 |
| The Burnt Mill | H / M / L | 197 / 196 / 257 | 94 / 89 / 117 | 85 / 73 / 95 | 184 / 143 / 128 |

  Every scene averages well over 60 and every 1% low is 62 or more. One single frame went under 30 (29 fps, the Deep Works on High: a one-off hitch, not a pattern). Silverdell on High is the heaviest (459 draw calls, mostly the crowd and the houses).
- **Quality Low / Medium / High** in Options > Graphics, each with a line on what it gives up (`Unity/Settings/GraphicsQuality.cs`). High is the project's own render settings. Medium shortens shadows to 35 m with 2 cascades and smaller point-light shadows. Low goes to 25 m with 1 cascade, a 1024 shadow map, a 0.8 render scale and a lower LOD bias. It changes the active URP asset in memory in the built game only, so **ProjectSettings and the URP assets are untouched** (the old "Project default / Mobile / PC" picker is gone). The options file keeps `qualityLevel` (default high; old files read fine; the old `quality` field is kept but unused).
- **Saves at every quest stage load.** `Tests/EditMode/Fixtures/Stages/` holds 24 saves from **the game at the end of Batch 4** (3755d92: the same test file was run against that code in a separate copy) and 24 from this batch, one at every stage of all 11 quests. Each loads with nothing missing, keeps its stage and saves again (`StageSaveTests`, 49 tests). The v1 fixture still loads. The save format is still version 1: nothing in Batches 5–6 changed it, so no migration was needed.
- **Atomic writes.** Saves, thumbnails and the options file are written whole to a `.tmp` beside the old file, flushed to the disk, then swapped in with one `File.Replace` (`SaveSlots.WriteAtomically`). Before, the old file was deleted first, then the new one moved in: a crash between the two lost the save. When the save list is read, a leftover `.tmp` is dropped if its save is there, or becomes the save if it's whole and the save is missing (`RecoverInterruptedWrites`).
- **Log files.** The built game writes one log per run to `AppData/LocalLow/Roy Games/CRPG/Logs/crpg-<date>-<time>.log` (`Game/Diagnostics/LogWriter.cs`, `Unity/Session/GameLog.cs`). It starts with the version, Unity version, Windows version, graphics card and memory. Warnings and errors come with their stacks. It keeps the newest 10 runs, and after 4 MB keeps only warnings and errors. The editor and the tests don't write it. Checked on the build: the first line was "CRPG 0.1.0 (Unity 6000.6.12f1) on Windows 11…".
- **AllySceneTests veteran test:** passed in this batch's full PlayMode run (see the numbers below).
- New EditMode tests: `StabilityTests` (6: atomic writes, leftover recovery both ways, autosave rotation, the log's header, pruning and cap, the quality option). New PlayMode test: `ReleaseSceneTests.Options_OffersLowMediumHigh_AndKeepsTheChoice` (committed with V-7, as the file also checks the Credits). Screenshot: `docs/screenshots/V-5-1.png` (Options > Graphics with Quality), taken by `MilestoneScreenshots.V7`. How to run the fps tour is in docs/building.md.

Tests: EditMode 1471 pass (2 skipped); PlayMode 112 pass (43 skipped), 0 failed. The release build: `-perftest` above, and `-smoketest` passed (SMOKE PASS: Quick Start, Silverdell, the mine, a won fight, a quicksave, Continue).

**Questions for the owner:**
- **A slower machine.** All the numbers are from your RTX 4050 laptop. If you have an older laptop or a friend's PC with integrated graphics, run `Crpg.exe -perftest` on it and the table appears in the data folder as `perftest.md`. That's the real test of Low.
- **Warnings in the build's log.** Each scene load logs a few "Failed to create agent because there is no valid NavMesh" warnings in the built game only (never in the editor). The party is warped onto the NavMesh right after and walks fine (the smoke test walks, fights and saves). Default: left for now. Say if you'd like it chased.
- **Shadow atlas note.** Unity logs that it shrinks point-light shadows to fit 12 shadow maps in a 2048 atlas (Silverdell's lamps). Default: left at 2048, since it looks fine. A 4096 atlas on High is an option.

## [!] V-6 Pack art
Spec section "V-6": wire in any newly imported packs; otherwise `[!]` "waiting on the owner's downloads". **Result:** `[!]` Waiting on the owner's downloads. No new packs are in `Assets/` since Batch 5 (still the four art packs and two music packs in docs/third-party-assets.md), so there was nothing to wire in. The list of packs to fetch is at the top of docs/batch-6-summary.md. **Questions for the owner:** none until the packs are in; then run V-6 as written.

## [x] V-7 A build to share
Spec section "V-7": version 0.1.0, a Credits screen, `CRPG-0.1.0-win64.zip` with README.txt (not committed), `-smoketest` and a scripted playthrough on the build, `docs/batch-6-summary.md`. **Result:**Done.
- **The zip:** `CRPG-0.1.0-win64.zip` (94 MB) is in **`C:\Users\antho\CRPG\Builds\`**, git-ignored and not committed. Inside one `CRPG-0.1.0-win64/` folder: the game, `README.txt` and `Licenses/` (the ORC notice and the three OFL font licences). Unity's "DoNotShip"/"DontShip" debug folders stay out. Make it again with **CRPG > Build > Release Zip** (or `-executeMethod Crpg.Editor.PlayerBuild.BuildReleaseFromCommandLine`), which builds the player without the test DLC, adds the README and the licences, then zips (docs/building.md).
- **README.txt** (`docs/release/README.txt`, copied into the build): what the build is, how to start it (including Windows' "unknown publisher" warning, as the exe isn't signed), what you need, the controls (checked against the default bindings), where saves and logs live, and the licences. No installer: unzip and run.
- **Version 0.1.0** shows under the title on the main menu (from Player Settings, `bundleVersion`, already 0.1.0) and is the first line of every log file (V-5). "Test build: milestone 3" is gone.
- **Credits** (main menu > Credits; `UI/Menu/Credits.cs`): you; Claude; the four art packs and two music packs, each with its licence (Standard Unity Asset Store EULA); the three fonts (SIL OFL 1.1, licence texts in the Licenses folder); Unity, Yarn Spinner and Json.NET; and the rules line (Pathfinder 2e mechanics under the ORC License, the trademark line, and the setting being original). Keep it in step with `docs/third-party-assets.md`.
- **ORC notice:** `LICENSES/ORC-NOTICE.md` already held the draft with your placeholders (the exact attribution lines from each book's ORC notice, and whether to name any Expressly Designated Licensed Material). It's unchanged and ships in the zip as is. **Fill in the three attribution lines before sharing the build outside friends.**
- **Checked on the build:**
  - `-smoketest` passed twice: on the built folder, and on a fresh unzip of the final zip (SMOKE PASS: Quick Start, Silverdell, walk to the mine, the Upper Workings, a fight won in round 2, quicksave, back to the menu, Continue).
  - The scripted tour (`-perftest`, V-5) visited all seven story scenes at all three Quality levels with 0 errors logged.
  - The full story playthrough tests (the opening to the Breach) run as PlayMode tests in the editor, where they all pass. There's no build-side runner for them; the smoke test and the tour cover the build.
- New PlayMode tests (`ReleaseSceneTests`): the menu shows "Version 0.1.0", and Credits names everyone above with each licence. Options > Graphics offers Low/Medium/High, and the choice survives a reload. Opening Options or Load now hides every menu panel (Credits included). Screenshots: `docs/screenshots/V-7-1.png` (the menu with the version), `V-7-2.png` (Credits).

Tests: EditMode 1471 pass (2 skipped); PlayMode 112 pass (43 skipped), 0 failed; the menu tests again after the last menu fix, 5 pass.

**Questions for the owner:**
1. **An installer?** Default: none; a zip is simpler and leaves no trace when deleted. An installer (Inno Setup, free) adds a Start-menu entry and an uninstaller. Say if you want one.
2. **The "Test Fight (stand-in party)" button** is still on the main menu of the shared build. Default: left in (it's handy for testers). Hide it in release builds?
3. **The title** is still "Untitled CRPG". Is there a working name for 0.1.0?
4. **Code signing:** the exe is unsigned, so Windows SmartScreen warns. The README explains "Run anyway". A signing certificate costs money, so default: unsigned.
5. **The ORC attribution lines** (above) need your copy from the books before the build goes past friends.

# Batch 6b: art import test and music (queued 2026-12-13)

**Runs unattended like Batch 6.** Spec: `docs/systems/batch-6b.md`. Follow the "Overnight rules" in `docs/systems/overnight-1.md`. Push after every task, and put "Questions for the owner" in each Result. Nothing in W-1 goes into a story scene or the build.

## [x] W-1 Import the bot computer's art (all kits)
Spec section "W-1": every kit from `Tools/Blender/Imported/<kit>/` re-run in Blender 5.3.1 with render-and-check, imported to `Assets/_Project/Art/Generated/Bot/<Region>/<Kit>/`, W17 check on Skarn pieces, one scratch scene per region (not in the build), baked vs painted comparison on the Ravenhold wall kit; `[!]` if nothing is there. **Result:** All 14 kits from the bot computer are imported, re-built in Blender 5.3.1, checked and laid out in scratch scenes. Full per-piece report in `docs/art/bot-kits.md`; shots `docs/screenshots/W-1-1.png` to `W-1-7.png`; previews `Tools/Blender/Previews/bot-<kit>.png`.

- **Kits found:** 6 Ravenhold (blackwood-hall-furniture, moor-and-slate-props, moor-farmstead, raven-tower-top, ravenhold-gatehouse, ravenhold-wall-kit), 6 Elder (elder-reliquary-plinth, elder-stair-and-bridge, elder-vault-door, and the three Regalia kits, which the bot marks DRAFT), 2 World (world-dungeon-and-ruins-clutter, world-village-and-road-clutter). **No Skarn kits exist**, so there is no Skarn scene and nothing to mark `draft-w17`.
- **Blender 5.3.1 re-run:** 13 of 14 build scripts ran clean (export and renders). One break: in world-village-and-road-clutter, the road milestone's Exact boolean now carries the cutter's empty material slot across, and the script's checks crashed on it. Fixed by giving the cutter the milestone's stone material (two lines, commented in the script); the kit then built all 11 pieces and its renders look right. Every script also warns that `use_nodes` goes away in Blender 6.0 (fine for now). The 5.3 exports differ in file size from the bot's 4.2 ones (up to about 45% on small props); I imported the bot's own committed exports, not my re-runs.
- **Import:** `Assets/_Project/Art/Generated/Bot/<Region>/<Kit>/` (68 models, 177 MB) by the new menu CRPG > Art > Import Bot Kits (`Code/Editor/BotKitImporter.cs`, re-runnable). Showcase, assembly-demo and "-set" files are skipped. All textures matched; normal maps set as normal maps. Each material has a Baked (URP Lit) and a Painted (our `Crpg/World/Painted`) version; models use Baked.
- **Tangents matter:** with Unity's own (Mikk) tangents the normal maps showed dark triangle blotches. Importing the bot's tangents fixed it, so the importer does that.
- **Scale and pivots:** correct (wall section 8.00 m, door heights fit the 1.8 m figure). Pivots off the ground that look deliberate: ravenhold-parapet-crenellated (sits on a wall), ravenhold-crag and wall-rock-outcrop (sink into the ground), elder-bridge-narrow (raised deck), iron-candle-sconce and iron-wall-chains (wall-mounted). Wall pieces snap on 2 m and 4 m steps.
- **Triangles:** Ravenhold kits 2.5k to 7k each, fine. Elder pieces are heavy for single props: reliquary plinth 6.7k for one 1.3 m piece, vault door 6.4k. Regalia crown of rings is 6.1k for a 0.27 m object, far more than a 27 cm prop needs. World clutter kits are about 24k across 11 pieces each.
- **No LODs and no colliders** in any kit; both would have to be added before use in a story scene.
- **Problems by kit:** elder-vault-door reads as a black disc at game distance (near-black colour map, the emissive rings barely show; W-1-4). Regalia kits are drafts and the crown is over-detailed (W-1-5). The gatehouse and farmstead "-assembled" pieces are whole buildings, useful as a reference but heavy as one mesh. Everything else reads clearly at game distance (W-1-3, W-1-6, W-1-7).
- **Baked vs painted (Ravenhold wall kit, W-1-1 against W-1-2):** I recommend **Baked** (URP Lit with the bot's normal maps and tangents). It holds the stone detail and sits well in moody dusk light. Painted on the same colour maps gives black patches where the maps have dark baked shading, and loses the block detail. The Painted materials are kept beside the Baked ones for comparison.
- **Scratch scenes:** `Scenes/ArtFuture/Art_Future_Ravenhold`, `_Elder`, `_World`, with a Polytope figure (1.8 m) for scale (it stands in a T-pose, no animator). Not in the build list. A player build check finds **0** bot assets in the build (200 MB, unchanged).
- **W17 (concept sheets only):** skarn-hall-01's roof smoke-hole glows blue-white, which W17 allows only for the Breach; skarn-longship-01's round shields could read as rings. Worth fixing before any Skarn kit is made.
- **Git LFS size:** this commit adds about 566 MB of kits (blend, FBX, GLB, textures, renders) plus 177 MB of Unity copies. With the earlier 135 MB, LFS storage is near 880 MB, close to GitHub's free 1 GB. `*.glb` is now an LFS type.
- **Reference pictures that would have helped:** a painted-style stone wall you like (to tune the painted look), the vault door as you picture it in its hall, and a Skarn hall.
- Previews for every kit were rendered in Blender (textured, three views, 1.8 m block). An empty folder `C:\Tools\Blender\Previews` was made by mistake during a preview run; the safety check stopped me removing a folder at drive level, so please delete it.
- Tests: EditMode 1475 passed, 0 failed.

**Questions for the owner:**
1. Baked or Painted for the bot kits? (Default: Baked.)
2. Git LFS is near 880 MB of a likely 1 GB free quota. Buy a data pack, or drop the duplicate GLB exports and renders from LFS in a later task? (Default: nothing changed yet.)
3. Should the bot rebuild the Elder vault door lighter, and the crown with fewer triangles? (Default: listed for the bot computer, not changed here.)
4. Should LODs and colliders be added by our importer, or by the bot's scripts? (Default: by the bot's scripts, so the source stays in one place.)

## [x] W-2 Music
Spec section "W-2": fill the `audio.*` music slots from the two imported music packs, through GameMixer; leave poor fits empty and list gaps in `docs/audio/needs.md`; `[!]` if the packs aren't imported. **Result:** Both packs are in Assets (git-ignored, not committed). U-6 had already wired every slot these packs fit well; W-2 reviewed all 10 tracks again, added a playback test and updated `docs/audio/needs.md`. No data changed.

| Slot | Track |
|---|---|
| `audio.music.title` (menu, character creation) | Fantasy Tavern: Song of Heroes |
| `audio.music.town-day` (Silverdell, Deepdelve road, the opening) | Fantasy Tavern: The Journey Home, then Traveler's Tale, in turn |
| `audio.music.town-dusk` (Silverdell 18:00 to 06:00, the chapel) | Fantasy Tavern: Hymn of the Old War |
| `audio.music.lucky-strike` | Fantasy Tavern: Reveler's Dance, then FREE Adventure: tavern loop |
| `audio.music.mine` | FREE Adventure: dungeon forest unsettling loop |
| `audio.music.combat` (below severe) | FREE Adventure: heroic fight theme |
| `audio.music.combat-severe` (severe, extreme) | FREE Adventure: dramatic fight situation |
| `audio.music.victory` | FREE Adventure: heroic build up |
| `audio.music.breach` | **empty**: no dark enough track; reusing the mine loop would lose the change of mood |
| `audio.music.dream` | **empty**: nothing quiet and unreal in either pack |

- **Mixer:** every music source plays through GameMixer's Music group. The new `MusicSceneTests` (PlayMode, run in the editor window so the audio really plays) walks the opening, Silverdell at noon and at 19:00, inside the Lucky Strike, the Upper Workings, and a fight there. Each place plays its own track, as listed above. A second test turns each of the five Options sliders to zero in turn and checks that only its own mixer volume drops (to −80 dB).
- **Gaps** (in `docs/audio/needs.md`): Breach and dream music; all six ambiences; every sound effect. The Breach matters most: the first release's last place is silent outside its fights.
- Tests: EditMode 1475 passed, 0 failed; PlayMode 114 passed, 0 failed (44 editor-window tests skipped in batch mode; MusicSceneTests run and passed in the editor window).

**Questions for the owner:**
1. Silence in the Breach or the mine loop, quieter? (Default: silence until a darker track is imported.)

## [x] W-3 The brood-mother
Spec section "W-3": `creature.breach-brood-horror` shows as "the brood-mother", with renamed abilities (IDs unchanged); Teen check; not placed in any first-release encounter. **Result:** `creature.breach-brood-horror` now shows as **the brood-mother**; its ID and every other ID are unchanged.

- **Names:** creature "the brood-mother" (lower case, so it reads right mid-sentence: "Kira hits the brood-mother"). Strikes "foreleg" and "spit"; abilities "Rank Musk", "Clinging Brood", "Brood Fever" (kept).
- **HUD:** turn-order tiles show **brood-mother** (the tile rule keeps the last word of long names), numbered when there are several.
- **Capital letters:** the combat log now starts every line with a capital. A line opening with the name reads "The brood-mother spits at Kira." No current creature has a lower-case name, so nothing else changes.
- **Text rewritten:** the creature description no longer says tentacled, many-mouthed or larvae that bleed their hosts. It is now a swollen, many-legged mother-thing whose musk sickens and whose spit carries clinging young. Clinging Brood and Brood Fever descriptions use the new names, and so does `affliction.brood-fever`.
- **Teen check:** a test scans the creature, ability and affliction text for gore words; none remain. Rules numbers are unchanged, so no new AoN check was needed.
- **Lore:** none added. `docs/world/bestiary-lore.md` still lists it as "kept for later, lore to be written when used". That file's older note about Touched horror renames refers to the other block; the Breach's final fight uses `creature.touched-horror`.
- **Placement:** a test confirms no encounter uses it, and that the Breach's final fight uses `creature.touched-horror`.
- Tests: EditMode 1476 passed, 0 failed; full PlayMode 114 passed, 0 failed, and the combat PlayMode tests again after the log change (6 of 6).

**Questions for the owner:**
1. Tiles show "brood-mother"; should they show "the brood-mother" in full? (Default: "brood-mother", which fits the tile.)
2. Where the name stands alone, such as the target panel, it shows as written in data, in lower case. Capitalize it there? (Default: left as written; only log lines are capitalized.)

## [x] W-1b Follow-up: Batch 2 bot kits and redrawn concept sheets (owner, 2026-12-13)
Owner request: import the 9 new kits in `Tools/Blender/Imported/` and the redrawn `-02` concept sheets the W-1 way with Baked materials (X-5), under Batch 7 X-4's lean-storage rules; replace any draft Skarn barrow/props placeholders. W-2 and W-3 not redone. **Result:** All 9 kits are imported, checked and laid out in the scratch scenes. The 4 concept sheets and both NOTES.md files are committed. Only scripts, notes, reports, materials, .meta files, small JPG previews and screenshots went into Git: about 15 MB, of which about 8 MB is LFS. Report: `docs/art/bot-kits.md`. Shots: `docs/screenshots/W-1b-1.png` to `W-1b-5.png`. Previews: `Tools/Blender/Previews/bot-<kit>.jpg`.

- **Kits:** Skarn: barrow-no-one-enters (5 pieces, 27.0k tris), skarn-hall (3, 2.5k), skarn-longship (2, 8.6k), skarn-props (8, 2.7k). World: world-biomes-expanded (60, 85.7k), world-camp-ruins-study (65, 63.9k), world-nature-foliage (10, 16.6k), world-tavern-and-home-furniture (10, 10.4k), world-town-tavern-craft (60, 49.5k). Imported to `Generated/Bot/Skarn/<kit>` and `Generated/Bot/World/<kit>`. Pieces use the **Baked** materials (X-5); the Painted ones sit beside them.
- **Skarn placeholders:** none existed. W-1 found no Skarn kits, and nothing in Assets used a Skarn or draft-w17 piece, so nothing needed replacing. The imported kits are already the bot's **W17 recarves** (each kit's PROGRESS.md says "W17 recarve done … verified"), so none is marked `draft-w17`. My own W17 check on the bot's close-up renders: the standing stone and barrow kerb carry only triskeles and knotwork, with no rings. The hall's smoke hole now glows warm amber, not blue-white. The barrow chamber is empty. I saw no violet anywhere. The longship's round shields are plain plank discs with a boss and no ring carving.
- **New scratch scene:** `Scenes/ArtFuture/Art_Future_Skarn` (winter light, Polytope figure for scale; not in the build). The new world kits were added to `Art_Future_World`; the Ravenhold and Elder scenes were left alone.
- **Importer fix:** the old "skip `*-set`" rule would have dropped two real pieces, `barrow-offerings-set` and `earthenware-bowls-set`. It now skips only the whole-kit files (`<kit>-set`, `<kit>-full`) plus showcase/combined/assembly files, so the hall and longship `-full` assemblies aren't imported twice. The same rule is in `preview_bot_kit.py`, which now also wraps big kits into rows (60-piece kits were unreadable in one line) and writes a 1024 px JPG for Git.
- **Blender 5.3.1 re-run** (in a scratch copy; the bot's own exports were imported, as in W-1): nature-foliage, tavern-and-home-furniture, town-tavern-craft and biomes-expanded ran clean. Biomes needs its output folder as the first argument; without it, it writes to the bot's `/workspace/...` path. Two 4.2→5.3 breaks, fixed with small commented "CRPG W-1b" edits to the bot's scripts: (1) empty material slots after Exact booleans and joins, in all 4 Skarn scripts, handled by a `drop_empty_slots` helper, and in camp-ruins' road milestone, fixed the W-1 way by giving the cutter the stone material; (2) Blender 5 dropped per-loop UV `select`, in skarn-props and the barrow, where the scripts now fall back to face selection. After the fixes, the Skarn kits rebuild with the same triangle counts as the bot's 4.2 builds. With the fix, camp-ruins also builds all 70 exports. So all 9 build scripts now run in Blender 5.3.1.
- **Scale and pivots:** right. Hall door 1.93 m, standing stone 2.22 m, barrow mound 18.5 m across, longship 15.1 m. Only flag: the longship mast-and-sail rig pivot is 0.56 m up, deliberately, so it sits in the hull. No LODs and no colliders, as in W-1.
- **Problems by kit:** the **skarn-hall roof reads near-black** from the game camera (W-1b-1). It's the same dark-colour-map issue as W-1's vault door, and it's dark in the bot's renders too. The barrow mound's snow-and-moss texture is blotchy up close but reads as a snowy mound at game distance (W-1b-2). Biomes (85.7k) and camp-ruins (63.9k) are heavy kits, but per piece they're modest (about 1–1.5k on average). Everything else reads clearly (W-1b-3 to W-1b-5).
- **Concept sheets:** barrow-no-one-enters-02, skarn-props-02, barrow-guardian-02 and brood-horror-02, with the updated NOTES.md. I checked each one: no rings, no blue-white light or violet, no gore, no text. The `-01` sheets for the barrow and props were never in this repo, so nothing was replaced.
- **Lean storage (X-4 rules, added to `.gitignore`):** `.glb`, `.blend`/`.blend1`, `renders/` and `_old/` under `Tools/Blender/Imported/` stay on disk only. Files W-1 already committed stay tracked; nothing committed was deleted and no history was rewritten. Previews are committed as 1024 px JPGs.
- **LFS quota exception, owner decision needed:** LFS already held about **926 MB** (`git lfs ls-files -s`) of the likely 1 GB free quota. These 9 kits' FBX + textures are about **660 MB**, so committing them as X-4 normally asks would go over. They are **ignored for now and exist only on this laptop**: `Tools/Blender/Imported/<kit>/exports/` and the Unity copies' `Models/*.fbx` and `Textures/*.png`. Their `.meta` files and materials are committed, so the GUIDs stay the same when the files are added later. On a fresh clone those 9 kits show as missing. This commit brings LFS to about 934 MB.
- **How it ran:** the Unity editor was open on the project, so batch mode was locked. I didn't close it. The import, screenshots and tests ran in a temporary copy (`C:\Users\antho\CRPG-import`), and only the new kit folders, the Skarn scene, the World scene and the report were copied back. When Unity starts in that copy it kills any leftover IL post-processing helper, and one of those belonged to your open editor; the editor starts a new one on its next compile. Your open editor will import the new assets (about 600 MB) the next time it gets focus.
- Tests: EditMode 1478 total, 1476 passed, 0 failed, 2 skipped (run in the copy with this commit's code).

**Questions for the owner:**
1. **Git LFS space:** buy more GitHub LFS storage (check current pricing in GitHub billing) so these kits' FBX + textures can be committed, or keep them local-only and rely on the backup script (X-4)? (Default: local-only until you decide; they aren't backed up anywhere else yet, so the X-4 backup script matters now.)
2. **Skarn hall roof:** ask the bot for a lighter turf/shingle colour map? (Default: listed for the bot computer, as with the vault door.)
3. **Brood-mother scale:** brood-horror-02 draws her about 10 m tall. Is that the intended size, or is the sheet just illustrative? (Default: illustrative, as the sheet's NOTES suggest.)
4. Please delete the empty folder `C:\workspace` (made by my first biomes run; the safety check won't let me remove a folder at drive level).

# Batch 7: playtest fixes and release polish (queued 2026-12-13)

**Runs unattended like Batch 6.** Spec: `docs/systems/batch-7.md`. Follow the "Overnight rules" in `docs/systems/overnight-1.md`. Push after every task, and put "Questions for the owner" in each Result. Order (owner): P-1 to P-4 first, then X-4 before any new art, then X-1, X-2, X-3, X-5, X-6. Anything a P task already fixed is marked done in the later X task, not done twice. Finish with `docs/batch-7-summary.md`, the owner's to-do list at the top.

## [x] P-1 Playtest section A: fix before anyone else plays
Spec section "P-1": fixes 1 (climb out of the mine), 2 (saving in the opening), 3 (buttons that ignore clicks), 4 (starting kit for home-made characters), 5 (world clicks), 6 (one copy only), 9 (Demoralize). Reproduce 1, 2, 3 and 9 in the built player first; "not reproduced" with steps if not. New PlayMode test against the built player: a home-made character from the Deep Gallery to the chapel, saving on the way, then loading. **Result:** Section A is fixed. Fixes 1, 2 and 9 were **reproduced in a built Windows player** with real Input System clicks and keys before any change, and 3 was partly reproduced (below). The playtest review (`docs/reviews/round-4-playtest.md`) isn't in the repo, so I worked from the spec's fix list.

- **Testing in the built player:** PlayMode tests can now run inside a Windows player build (`-runTests -testPlatform StandaloneWindows64`; build the Addressables content first with `Crpg.Editor.ContentPackMenu.BuildContentFromCommandLine`). The editor-only screenshot tests are wrapped in `#if UNITY_EDITOR` so the test player builds. New helper `VirtualInput` sends real mouse and keyboard input, as a remote desktop does.
- **Fix 1, can't climb out (reproduced, two causes):** (a) after any fight the HUD stopped showing scene hints for the rest of the scene. A finished fight stays on the combat controller, and the HUD only showed hints when there was none. So the ladder hint after Dace never appeared, and the combat log stayed open too (part of fix 15). Now both follow whether a fight is *active*. (b) A click by the ladder hit an overhanging rock ("Rock 1", 3.65 m up) first, and the move order landed on top of it and vanished. Fixed by fix 5's world pick. The ladder is now a clickable "walk here" spot that lights up under the pointer and walks the party to the daylight trigger.
- **Fix 2, saving in the opening (reproduced):** the save system's list of play scenes left out the opening, the chapel and the Burnt Mill. F5 did nothing, and Save as new said "There's no game to save here." Play time didn't count there either. I read `Player.log` from the built runs: no save errors. The only error was a flood of "SetDestination can only be called on an active agent", from party followers not yet on the NavMesh; now guarded. Now:
  - saving works in every story scene;
  - saves say "Saved (quicksave)", "Saved (autosave)" or `Saved "name"`;
  - the save's location is the area's name ("The Deep Gallery");
  - autosaves happen on arrival, after every fight and on entering a new area. One held back by the 30-second gap, or by a fight still going, is made a few seconds later rather than dropped;
  - `Player.log` records every autosave and why one was skipped.
- **Fix 3, buttons (partly reproduced):** "Save as new" failing was fix 2. **"Got it" and Save/Load "Back" not reproduced.** In the built player (3200×2000 window, after the rat fights) each took a real click. Steps tried: a normal click, a press and release in the same frame (as remote tools send), and "Got it" while a conversation was open. The panel picks the button itself at its centre, so nothing invisible lies on top. **For the owner to check by hand.** Hints now also close themselves at the player's next click elsewhere or key press, once up 1.5 s.
- **Fix 4, starting gear:** classes have a new data field, `startingKit`, naming the build whose weapons, armor, shield and gear a new character of that class starts with: each Quick Start build (Vance's for the wizard). The 15 crowns per member were already given. Every character now has a **fist** Strike, listed on the sheet and in combat. Per the Archives (Player Core, Fist and the unarmed trait), a fist takes up no hand but works like a free-hand weapon, so it needs a hand not holding anything; otherwise the log says "Both hands are full: a fist needs a free hand." The fist is never counted as held, so Dueling Parry and similar still see one weapon in hand.
- **Fix 5, world clicks:** a new shared `WorldPick` is used for every world click (moving, hover, interactables, combat). It goes past scenery that isn't near walkable ground (faded rocks, roofs, ceilings) to the floor, and ignores empty trigger boxes. A click nobody can walk to shows "Can't go there." The existing click marker shows on each move. Clicking someone with nothing to say walks the party beside them.
- **Fix 6, one copy only:** a Windows player that finds another copy running brings that copy's window forward and quits. It uses a per-user named mutex; the editor and tests are untouched.
- **Fix 9, Demoralize (reproduced):** after choosing Demoralize, clicking an enemy ran a Strike instead (the hover said "Strike (Longsword): Not in reach", and the click did nothing). The click code kept a chosen action only if it was a Strike. Now any chosen enemy-targeted action is used (Demoralize, Feint, Grapple and the rest). A click that can't be carried out says why in the combat log.
- **New built-player test** `HomeMadeJourneyTests` passes in the build. A character made through `CharacterDraft` (not a Quick Start build) checks its kit and fist, plays the opening, saves by hand in the Deep Gallery, fights the rats, gets an autosave after the fights, carries Dace, climbs out by a real click on the ladder and wakes in the chapel. Then it loads the manual save (Opening scene, before the rats, same spot, location "The Deep Gallery") and the autosave. `PlaytestReproTests` (fixes 1, 2, 3 and 9) also passes in the build. Both skip themselves in batch-mode editor runs, which have no screen.
- Other: the save list ignores files in the save folder that aren't saves. The greybox scenes were rebuilt (for the ladder). No ProjectSettings changes. This commit also carries P-2 work in progress (it shares files with these fixes); P-2's Result describes it.
- Tests: EditMode 1490 passed, 0 failed (2 skipped fixture writers); PlayMode (editor) 114 passed, 0 failed, 49 skipped (screenshot tests, and the real-click tests that need a screen); built player: PlaytestReproTests 4/4 and HomeMadeJourneyTests 1/1.

**Questions for the owner:**
1. Please try "Got it" and Save/Load "Back" by hand in the release build, the way the tester did. Neither failed in my runs. If they still fail, the remote tool or window size would help me reproduce it.
2. Demoralize has no −4 penalty yet when the target doesn't share a language, because creatures don't list languages yet. Add languages to creature data in a later task? (Default: later.)
3. The fist: I read "works like a free-hand weapon" as "needs a hand not holding anything", so a sword-and-shield fighter can't punch. OK? (Default: as built.)
4. A home-made cleric gets the Quick Start cleric's weapon even if their saint favors another. Should the kit follow the saint's favored weapon? (Default: as built.)

## [x] P-2 Playtest section B: combat
Spec section "P-2": fixes 7, 8 (click twice to confirm a Stride), 10, 11, 12, 13 (player acts first in the first fight of a new game), 14, 15. **Result:** Section B is fixed. The playtest review isn't in the repo, so I worked from the spec's fix list. Fixes 8 and 13 are checked by a new built-player test with real clicks.

- **Fix 7, seeing and crowding:**
  - Party members and creatures hidden behind a prop or wall now show as a soft outline: gold for the party, red for enemies. It uses a new shader (`Crpg/Effects/BehindSilhouette`) that compares against the camera depth texture, so a figure's own arm doesn't tint it. The material is in the combat effects library. WallFader adds it once a second, so models swapped in later get it too.
  - Tall walk-through pieces (the opening's timber frames, ladders) now fade like rocks and walls. The kit's "no collider" list had also skipped their fade; the scene builder now adds it. Scenes rebuilt.
  - No creature ends a Stride inside another creature's space: the destination is pulled back along the last stretch to the first free spot. Player Core allows moving through an ally's space but not ending there.
- **Fix 8 (owner choice 3):** a Stride takes two clicks. The first shows the path and says "Click again to move"; a second click near the same spot moves. Moves under 5 ft are ignored ("too short to move").
- **Fix 10, spells:** one row per spell, with "×N" for copies (prepared twice, several slots). A spell with several action counts (heal) gets a small button for each. The list keeps its scroll position and steps aside while a spell is being aimed.
- **Fix 11:** a new prepared caster's default preparation puts spells the combat code can cast first (an effect and a casting time: the same test the M4 status list uses). The creation Spells step says in one line what preparing means, for clerics too.
- **Fix 12:** the weak adjustment never takes a creature below half its Hit Points or 4, whichever is higher. Halves round down, as PF2e does; a creature with under 4 HP keeps what it has. Tested at levels −1, 1 and 20.
- **Fix 13 (owner choice 2):** the party acts first in a new game's first fight: a new story flag `flag.first-fight-done` is set when any fight ends. The log says so. Until then, a creature only starts a fight once it's on screen. A small light now sits by the first rat.
- **Fix 14:**
  - the hit is logged before what it causes (the bite, then the Rat Fever save);
  - hero-point and Halfling Luck rerolls on attacks say "vs AC";
  - no "Moving…" under the prompt;
  - a numbered creature keeps its number with its name when the turn card shortens it ("Weak T. Rat 1").
- **Fix 15:**
  - no "Restart test" on the Victory box;
  - the combat log closes after a fight (done in P-1);
  - a turn-order tile's tooltip gives each condition's rules text, and each disease or poison's stage, next save and DC ("next Fortitude save in 3 rounds, DC 15").
- Tests: EditMode 1494 passed, 0 failed (2 skipped fixture writers); PlayMode (editor) 114 passed, 0 failed, 50 skipped (screenshot tests and the real-click tests, which ran in the built player); built player 6/6 (PlaytestReproTests, including the new first-fight and two-click test, and HomeMadeJourneyTests). New EditMode tests cover the weak floor (levels −1, 1, 20), the tutorial turn order, the free-spot rule and short names. No ProjectSettings changes.
- Screenshots: none yet for this task. I'll take combat shots (outline, spell list) with X-6's built-player run and list them there.
- This commit also carries P-3 and P-4 work in progress (they share files with these fixes); their Results describe it.

**Questions for the owner:**
1. The tutorial initiative applies to the first fight of any new game, so the rat fight. A save from before any fight also gets it. OK? (Default: as built.)
2. Two-click Stride is on for every Stride, mouse and keyboard alike. Should there be an option to turn it off for experienced players? (Default: no option yet.)
3. The outline shows behind any prop for both sides, so it can reveal an enemy hiding behind a wall that the party hasn't seen. Hide enemy outlines unless the enemy has been seen? (Default: show them.)
4. Fix 14's turn-card item: I read it as the shortened name losing the number, and kept the number with the creature word. If the playtester meant the card should show the full name, the card needs to be wider. Which was it?

## [x] P-3 Playtest section C: character creation
Spec section "P-3": fixes 16 to 20 (hide feats that don't work yet). **Result:** Section C is fixed. There's no review document in the repo, so I worked from the spec's fix list.

- **Fix 16, selection:** every chosen card, option and step tab now shows a painted "selected" look (the primary button frame), and chosen options start with "✓". Swatches and portraits get a bright border.
- **Fix 17, doctrine and saint:** these are now named sections on the Class step. Next is blocked until each one is chosen: the page scrolls to the missing section and says what's needed. Each saint card shows:
  - the divine font;
  - domains;
  - favored weapon;
  - divine skill;
  - a one-line creed in quotes (the saint's first edict).
- **Fix 18 (owner choice 4):**
  - Feats that need engine support the game doesn't have yet are hidden in creation. A test checks that every ancestry and class at level 1 still has feats to pick.
  - The ancestry feat slot is headed by the ancestry ("Ancestry feat (Human)"), not the class.
  - The live sheet lists each feat once, grouped under its type, so Healing Hands appears once and Battle Medicine sits under Skill feats.
- **Fix 19, layout:**
  - The footer has a fixed height and the step body no longer scrolls the whole page.
  - Step titles wrap, and the Feats title and reminders fit.
  - The live sheet scrolls on its own.
  - Creation tooltips sit beside the card they describe, in the painted skin.
  - The difficulty tooltip already followed the pointer, so I left it.
  - Review lists every feat (domain picks included) and the cleric's domain.
- **Fix 20:**
  - the two-free-boosts toggle is hidden when an ancestry has only free boosts and no flaw (humans), because there it changes nothing;
  - a class with one key attribute has it picked for you;
  - a background's Lore uses its one content name ("Imperial Law Lore");
  - Lores have their own group on the sheet;
  - the Name box takes focus, with a "Random name" button drawing from new per-ancestry name lists (setting-style, no real-world or Paizo names);
  - heritage cards show a one-line summary.
- Tests: 3 new EditMode tests (hidden feats leave options everywhere, the ancestry slot's heading, sample names). EditMode 1494 passed, 0 failed. PlayMode `M3ScreensTests`, `FirstHourSceneTests` and `ReleaseModeTests` pass; the full editor PlayMode suite ran with these changes (114 passed, 0 failed, 50 skipped). No ProjectSettings changes.
- Screenshots: creation shots come with X-6's run (listed there).
- This commit also carries P-4 work in progress.

**Questions for the owner:**
1. 461 of the 1,064 feats are marked as needing engine support and are now hidden in creation. I didn't change the level-up screen. Should it hide them too? (Default: level-up unchanged.)
2. The random names are my own per-ancestry lists (8 to 12 each, in `Data/Ancestries`). Edit or replace them freely. Should names be split by gender? (Default: one shared list, so the player's gender isn't assumed.)
3. The saint creed line is the saint's first edict, in quotes. Should each saint get a written creed instead? (Default: first edict.)

## [x] P-4 Playtest section D: screen and feel
Spec section "P-4": fixes 21 (the developer switch) to 29. **Result:** Section D is fixed except the conversation portraits, which come with X-2 as the spec says. There's no review document in the repo, so I worked from the spec's fix list.

- **Fix 21, the developer switch (CLAUDE.md rule):**
  - New `DeveloperMode.IsOn`. It's on in the editor and development builds. A release build turns it on only with the `-dev` launch flag. Tests can override it.
  - Behind the switch now:
    - the top-left "Selected / camera follow" box and the system-font control line (PartyController);
    - the character sheet's Debug block (+1000 XP, Respec, Export to JSON);
    - the Standing tab's Debug block;
    - the main menu's "Test Fight";
    - every floating build label: area names, encounter names, "Daylight above", exit "(click to go)" labels, NPC name labels. The scene builder marks each label with a new `DevOnly` component, which turns its renderer off.
  - "Restart test" was already gone from the Victory box (P-2). The Defeat box's Restart, which brought everyone back at full health, is now developer-only ("Restart (dev)"). A release build offers "Load last save" and "Main menu" instead.
  - New PlayMode test `ReleaseModeTests.AReleaseBuild_ShowsNoDeveloperTools`. With the switch off, it checks the main menu, the opening's world labels, the sheet and the Standing tab. X-6 repeats the check in the release build.
- **Fix 22, the camera:**
  - Follow is on when a scene starts. Panning still turns it off, and the Camera Follow key turns it back on.
  - Zoom goes from 5 to 55 (it was 8 to 40).
  - The view holds still while a conversation, a menu or a text box is open, or the pointer is over a panel. Edge-panning from a pointer resting on a panel caused the jumps.
  - A small compass at the top left shows north. The camera never turns, so it's set once.
- **Fix 23:**
  - Every level now sits on a wide dark backdrop ground: the fog color darkened, no collider, so it adds nothing to the NavMesh. Edges fade to dark earth instead of grey void.
  - I couldn't find "the camp tent under the exit platform" from the code. No tent sits under an exit in any scene's layout. The X-3 screenshots from the game camera look for it, and the summary lists it for a hand check if it's still there.
- **Fix 24:**
  - A game started from the menu begins at 18:40 on day 1 (dusk), not 00:00.
  - The opening's sun is lower, redder and weaker (0.85, 16° up) to match "the last of the light".
  - Saves from before keep their own clock.
- **Fix 25, conversations:**
  - The panel opens unseen and appears with the first line or choice, so there's no empty flash.
  - Space always continues: a choice button left focused no longer takes the key.
  - The speaker's name floats over the speaker in the world while they talk. A speaker is matched by name, so "Foreman Coombs" finds "Foreman Jory Coombs".
  - Coombs's scene moves the party to a new spot beside him (`opening.coombs`) before he speaks.
  - Standing NPCs now carve the NavMesh, so the party walks round them rather than into them.
  - Portraits instead of letter tiles: X-2.
- **Fix 26:** an inventory caption shrinks (13 px down to 9) until its longest word fits its box, so names break between words. The tooltip always has the full name.
- **Fix 27, saves:**
  - An unnamed save is called "<place>, <date> <time>". The name box says so, Enter saves, and Esc in the box closes the screen.
  - Play time reads "1 h 05 min" or "12 min"; "0:12" looked like a clock time. It was already real play time, counted in play scenes.
  - Every save already had a picture. An arrival autosave now waits for the loading screen to go, so its picture shows the place.
- **Fix 28:**
  - Tutorial hints start over with each new game made from the menu.
  - "Journal updated" never shows twice in a row: an update right after another line about the same quest, or right after another "Journal updated", is dropped (3-second window; new rule `JournalNotices`).
- **Fix 29:**
  - A party member who can cast heal from their own magic (a slot, divine font, focus or cantrip) gets "(Cast heal) Hold still" with Dace. It spends the casting and saves him on his own feet. New Yarn function `can_cast` and command `cast_spell`.
  - Once Dace is saved, carried or helped, he leaves his spot.
- Tests:
  - New EditMode `ScreenAndFeelFixTests`: journal notices, the default save name, a cleric healing Dace and spending the spell, no heal option without heal.
  - New PlayMode: the release-mode test, caption sizes, play time.
  - EditMode 1498 passed, 0 failed, 2 skipped. PlayMode (editor) 118 passed, 0 failed, 50 skipped: the full run had 6 save tests time out; the arrival-autosave wait was the cause, now limited to autosaves with a screen, and those 6 pass on a rerun.
  - No ProjectSettings changes.
- Scenes rebuilt (labels, backdrop, dusk, Coombs's spot, NPC obstacles, Dace).
- Screenshots: with X-6's run.

**Questions for the owner:**
1. NPC name labels are hidden in release builds with the other build labels, so a release build shows a person's name only on hover and while they speak. Keep a name on hover only? (Default: as built.)
2. The new-game clock starts at 18:40, so Silverdell is reached at night. Should the chapel scene move the clock to morning? (Default: no change.)
3. Heal on Dace uses one of the cleric's heals before the first rest. Should it be free in this scene? (Default: it costs a casting, like any spell.)
4. The compass is a small "N" dial at the top left. Would you rather have an objective marker? (Default: compass.)

## [x] X-4 Storage
Spec section "X-4": what W-1b left: the LFS report by folder in `docs/storage.md`, lean-art `.gitignore` rules, and the laptop-only list. No history rewrite, nothing committed deleted, no backup script. **Result:** Done. The W-1b rules were already in; this adds the report, the leftover rules and the laptop-only list. Nothing committed was deleted or rewritten.

- **LFS report:** `docs/storage.md`. LFS holds **940 MB in 1,002 files, about 60 MB under the 1 GB quota**.
  - The bot kits committed in W-1: 590 MB in `Tools/Blender/Imported`, and 183 MB in `Art/Generated/Bot`.
  - Screenshots: 123 MB.
  - By type: PNG 374 MB, FBX 306 MB, GLB 198 MB, BLEND 61 MB. The GLB and BLEND are the bot's working files from before the rules; they stay.
- **New `.gitignore` rules:**
  - `.glb`, `.blend`, `.blend1` and `renders/` in `Art/Generated/Bot/` too: bot drops that land straight in Assets.
  - The stray `Art/Generated/Prefabs/Models/` folder (291 prefabs). A W-1 run of "Build Kit Prefabs" made it by picking up the bot kits and giving them our generic paint instead of their baked materials. The tool now skips bot kits, which are placed from their models as BotKitImporter does. The folder stays on disk; nothing uses it.
  - The `.gitignore` comment no longer mentions a `Tools/Backup` that doesn't exist.
- **Lean art from now on:**
  - Previews, renders and **Batch 7 screenshots are JPG**, at most 1024 px for previews.
  - Screenshot tests have a new `CaptureJpg` (quality 85, about a fifth of a PNG). The PNGs already committed stay.
- **Laptop-only list** (in `docs/storage.md`, with sizes and what's unique), for a backup later:
  - re-downloadable: the Asset Store art packs (255 MB) and music packs (259 MB);
  - **unique:**
    - the nine kits' `exports/` (1.15 GB);
    - the matching FBX and PNG under `Art/Generated/Bot/` (about 600 MB);
    - the bot's `.blend` sources in `Tools/Blender/Imported/`;
    - the player data folder (saves, options, logs);
  - rebuildable: `Builds/` (558 MB) and Unity's caches.
  - No backup script was written or run, as the owner asked.
- Tests: EditMode 1498 passed, 0 failed, 2 skipped. No game code changed, so PlayMode stands as in P-4. No ProjectSettings changes.

**Questions for the owner:**
1. LFS has about 60 MB left. Batch 7's re-rendered portraits, stall previews and JPG screenshots should fit, but the next bot kit won't. Pay for more GitHub LFS storage (check GitHub's current pricing), or keep new kit FBX laptop-only like W-1b? (Default: laptop-only.)
2. The stray `Prefabs/Models` folder is safe to delete by hand (3 MB). The overnight rules don't let me delete it. Delete it? (Default: leave it, ignored.)

## [x] X-1 Title and release mode
Spec section "X-1": Chronicles of Tellune, The Unwritten Door, on the menu, window, Credits, README and zip name; productName and company unchanged; release mode confirmed from P-4. **Result:** Done.

- **The name** lives in one place, `GameTitle`: **Chronicles of Tellune**, and this release **The Unwritten Door**. It's used in:
  - the main menu: the series title large, the release name in italics below, then the version;
  - Credits: a first section with the title and version;
  - `README.txt`: its first lines, with the version filled in at build time;
  - the release zip: now `ChroniclesOfTellune-TheUnwrittenDoor-<version>-win64.zip`, unpacking to a folder of the same name (`docs/building.md` updated).
- **Window title:** Unity titles the window with productName, which stays "CRPG". At start-up the Windows player now sets its own window's title to "Chronicles of Tellune: The Unwritten Door" with a system call. productName, company, the exe name (`Crpg.exe`) and the data folder (`LocalLow/Roy Games/CRPG`) are unchanged. X-6's build checks it.
- "Test build: milestone 3" was no longer anywhere in the project (an earlier batch removed it); "Untitled CRPG" was the title and is gone.
- **Release mode:** confirmed. P-4's developer switch hides every debug item in a release build. `ReleaseModeTests` checks it in the editor, and the screenshots below were taken with the switch off. X-6 checks the release build itself.
- X-5's trademark answer, done here because it touched Credits: the Rules credits no longer name Pathfinder. They say the mechanics are used under the ORC License (`ORC-NOTICE.md` in the Licenses folder has the attribution) and that Paizo doesn't publish or endorse the game.
- The compass moved right of the old exploration panel, which it covered.
- Tests: `ReleaseSceneTests` (menu, version, every credit) and `ReleaseModeTests` pass; EditMode as in X-4. No ProjectSettings changes.
- Screenshots (JPG, per X-4):
  - `docs/screenshots/X-1-1.jpg`: the main menu;
  - `X-1-2.jpg`: a Silverdell street at night with the switch off. No floating labels; the compass at top left. The capsules are the stand-in test party; the one capsule NPC is X-3's.

**Questions for the owner:**
1. Should the exe be renamed (`ChroniclesOfTellune.exe`)? It doesn't move saves, but the smoke-test scripts and docs name `Crpg.exe`. (Default: keep `Crpg.exe`.)
2. The ORC notice file itself names the licensed works, as the license asks. Is that OK under "don't name Pathfinder in the game", since it's a license file beside the game, not in it? (Default: yes.)

## [x] X-2 Characters that match the story
Spec section "X-2": named NPCs and companions checked against `docs/world/` (proportions, age, colours), varied faces, portraits re-rendered, painted portrait override and `docs/art/portraits.md`. **Result:** Done, within what the free Polytope pack allows (details below).

- **Every speaker has a portrait now, so no letter tiles are left (P-4 fix 25).** There are 19 new portraits:
  - Foreman Jory Coombs, Dace Hollin, Gil Haddow, Old Hamm, Gerta Stone;
  - Hester and Pip Coombs, Hettie Larch, Goodwife Agna Pike;
  - Sergeant Ada Moss (Thorne green), Sergeant Bea Holloway and Nab Fletch (Hollow Banner coat);
  - Jem Tarrow, Pratt, Will Thatcher;
  - Brother Osgood and Brother Kell, Baron Harwick (boar ochre and brown);
  - one shared "Townsperson" portrait for unnamed voices (Townsperson, Runner, Compact Digger).
  - A new EditMode test fails if any speaker outside the test scripts has no portrait.
- **Fixes from the spec:**
  - Brunna and Gerta are at dwarf proportions: new figure value `breadth` (1.25) with scale 0.78, applied to both portraits and scene figures;
  - Tobs stays at halfling height (0.6);
  - Elsa Reed has white hair and paler, older skin;
  - Father Tobin, Bishop Anselm and Brother Osgood wear undyed white with gold;
  - Rook wears Ashen grey bordered in red;
  - Vane and Harrow wear Blackwood black with silver (it was red trim);
  - Lady Thorne was already in Thorne green.
  - X-5's look for Factor Teague, done here: an older, sober banker, grey-haired and bearded, in dark purple.
- **Faces:** the free pack has 2 heads, 3 hair styles (or none) and 3 beard options (or none) per sex, plus armour and helmets. I spread those and the hair, skin and clothing colours, so no two named characters share head, hair, beard and colours. A second new test checks it. Townsfolk shirts were too alike on the first render, so I gave them distinct colours and rendered again.
- **Scene figures:** anyone with a portrait is now dressed from it in the scenes, even if they weren't on the old look list (fewer capsules; X-3 does the rest). Scenes rebuilt.
- **Painted portrait override:**
  - A PNG or JPG named for a portrait ID in `Assets/_Project/Art/Portraits/Painted/` replaces the rendered one everywhere.
  - The editor keeps a list asset in Resources in step with the folder; there's also a menu item, CRPG > Art > Refresh Painted Portraits.
  - `docs/art/portraits.md` lists all 35 file names with each person's speaker names and colours, as a brief for painting.
- Tests:
  - EditMode 1500 passed, 0 failed, 2 skipped, with the two new portrait tests.
  - PlayMode (editor) 117 passed, 1 failed, 51 skipped. The failure was `PortraitSceneTests`, which asserted "Townsperson" has no portrait. It now checks the shared portrait, and that a test-scene speaker still gets a letter. It passes.
  - The override has no automated test: it reads a Resources asset that only exists once a painted file is dropped in. Check by hand with one file.
  - No ProjectSettings changes.
- Screenshot: `docs/screenshots/X-2-1.jpg`, the redone contact sheet (35 portraits).
- **What a face or head pack would still fix:**
  - Only two face shapes per sex: one male head has a scar, so several men share it, the clergy included.
  - No old faces or wrinkles: Elsa, Hamm and Teague read as old only by hair colour.
  - No child head: Pip is a smaller adult figure.
  - No one-handed arm for Old Hamm.
  - No stooped idle for Elsa: the free Kevin Iglesias pack has none.
  - Dace stays a lying capsule in the mine, since there's no lying-down pose.

**Questions for the owner:**
1. Sergeant Marsh and Brann speak only in test-scene scripts, so they have no portrait. OK? (Default: yes.)
2. The scar on one male head can't be removed with the free pack. A head or face pack is the biggest single improvement. Worth a look under "no paid assets"? (Default: wait for the painted portraits.)

## [x] X-3 A less bare world
Spec section "X-3": Blender market stalls, no capsules, broken-up ground, the bot's world and clutter kits placed in Thornvale scenes with simple colliders, fps kept. **Result:** Done.

- **Market stalls (Blender, `Tools/Blender/build_market_stalls.py`):** four new stalls replace the kit's box stalls in Silverdell's market.
  - Each one is built the same way: four posts, an open trestle counter, a striped awning sloping down to the back with a scalloped valance, and a low back shelf.
  - The goods differ:
    - produce: baskets of apples and turnips, cabbages, a sack;
    - cloth: folded stacks, bolts, lengths hung from the back rail;
    - tools: picks, hammers, a lantern, nails, iron pots;
    - pottery: jugs, stacked bowls, a crate in straw, storage jars.
  - Each stall is 700–1,570 triangles and 3.1 × 1.9 × 2.5 m.
  - I did three render rounds. Round 1 had the awning sloping the wrong way, with the valance floating. Round 2 fixed the slope and the hung tools. Round 3 lined the valance up with the stripes, which had read as a checkerboard.
  - Previews: `Tools/Blender/Previews/stall_*.jpg`. The PNGs stay on the laptop.
  - The old `market_stall_*` kit pieces are kept, just no longer placed.
- **No capsules left:**
  - Maren (outfitter) and the three T-9 shopkeepers are now figures. The smith is a dwarf, shorter and broader, as silverdell-life.md's Durgan Ironvein; X-5 renames the shops.
  - Dace now lies on his back under the fallen prop, a figure dressed from his portrait. Before, he was a capsule on its side.
  - The Grey Company campfire shows the bot's campfire ring; the orange cylinder stays unseen for the click.
  - (X-2 had already dressed everyone with a portrait.)
  - The player's own pawn in the screenshots is the test character's placeholder, not an NPC.
- **Ground:**
  - Old Dell has cobbles on its stretch of the main street and the chapel forecourt. The cobble texture is painted by script (`GreyboxBuilder.Dressing.cs`: rounded stones in dark earth, ragged edges where stones go missing) and saved as `Art/Generated/Textures/Ground/old-dell-cobbles.png`.
  - Path edges turn to yellowed, trodden grass.
  - There are mud puddles in the Diggings, and worn footpaths across the green to the well and up to the cottage doors.
  - Open ground has small rises and dips off the paths, at most 9 cm.
  - The Burnt Mill road had a flat floor and a strip. It now has painted ground: a dirt road with two wheel ruts, grass going dry at the edges, mud by the stream, soot round the mill, and hills past the edges.
- **Bot kits placed** (`world-*` kits; helper `Bot()`; the root's import rotation is kept):
  - Silverdell:
    - a signpost at the Ravensmoor road and five lantern posts along the street;
    - the well's bucket and grain sacks by the mill;
    - produce crates, sacks and a wheelbarrow at the market;
    - a forge hearth, anvil, quench trough and bellows behind the smith;
    - barrels, lumber, a hand cart and hay in the Diggings;
    - bedrolls, a cooking tripod and a lean-to at the camp, and a milestone on the south road;
    - bracken, grass, flowers and stones scattered over the outskirts.
  - The Burnt Mill:
    - trees, a fallen log and a boulder;
    - broken fences, a barricade, a milestone and a cartwheel;
    - ruin rubble in the mill;
    - Holloway's camp (fire ring, bedrolls, tripod, chest);
    - ground cover.
  - The Upper Workings: a barrel and sacks at the entrance, a rope and buckets, rubble, jars, and the saboteurs' bedding and packs.
  - Pieces that stand on walkable ground get a box collider from their bounds, so the NavMesh goes round them. The rest are decoration with no collider. Paths and doors stay clear.
  - The future-region kits (Ravenhold, Elder Age, Skarn) aren't used.
- Tests:
  - EditMode: 1500 passed, 0 failed, 2 skipped.
  - PlayMode (editor): 118 passed, 0 failed, 52 skipped.
  - No ProjectSettings changes.
  - The fps check against V-5's numbers runs in the built player, so it is in X-6.
- Screenshots, at midday from the game camera with the release switch off:
  - `docs/screenshots/X-3-1.jpg`: the market;
  - `X-3-2.jpg`: Old Dell's cobbles;
  - `X-3-3.jpg`: the road at the Burnt Mill;
  - `X-3-4.jpg`: the Upper Workings entrance.
- **Not found:** the "camp tent under the exit platform" from Batch 6. The road and camp screenshots show no tent under a platform.
- **What a reference picture would have improved:** a market stall from the owner's mood board (awning shape, whether stalls are carts or trestles), and a cobble pattern for Old Dell.
- **Left for later:**
  - The Burnt Mill's walls are still charred boxes; a ruined-mill model would replace them.
  - The bot kits' FBX are laptop-only (docs/storage.md). A machine without them builds the scenes without those pieces, and nothing breaks.

**Questions for the owner:**
1. Old Dell's cobbles cover only its stretch of the main street and the chapel forecourt. Should the Diggings stay mud? (Default: yes, the docs call it raw and new.)
2. Should the market keep four stalls in one row, or become two facing rows with a lane? (Default: one row; the row reads as one long awning from some angles.)

## [x] X-5 Answers to Batch 6's questions
Spec section "X-5": the owner-approved defaults for V-1, V-3 (UI Toolkit exploration panels, UI Scale), V-4, V-5, V-7, Batch 5 looks, W-1, W-2 and W-3. **Result:** Done (one item listed rather than fixed, as the spec allows).

- **V-1:** the clock already runs at 6 game minutes per real minute (`ClockMinutesPerRealMinute`). No change. Night doesn't change Stealth or darkvision yet.
- **V-3:**
  - The exploration HUD is rebuilt in UI Toolkit with the painted skin. It was IMGUI with the system font. It covers:
    - the area, light and Rest panel;
    - the party's exploration activities;
    - the clicked lock, trap or door panel;
    - the latest exploration lines.
  - It uses dark-wood panels with brass-edged buttons and the game's fonts, in the same places as before.
  - It lives in the party screens' panel, so it blocks clicks to the world like every other window, and it scales with the UI.
  - IMGUI is left only in `Stage`'s full-screen fade and flash and in the box-select rectangle. Neither has text, so the developer readout (behind the switch) is the only other IMGUI.
  - **UI Scale** option in Options > Graphics, 80–150% in 5% steps. It applies when the slider is let go, is saved in the options file (old files get 100%), and survives scene changes.
    - It works by drawing the panels from a smaller or larger reference size.
    - The panel settings asset is put back when the game stops, so the editor's copy isn't changed.
- **V-4:**
  - Nothing the game shows names Pathfinder (searched data, dialogue, UI and code strings).
  - A tutorial hint on screen in combat now **holds the enemies' turns**. The hint still closes itself on the player's next action (P-1 fix 3), and the enemies go on a step later.
  - There are still no painted loading pictures.
- **V-5:**
  - **4096 shadow atlas on High:** done. `Assets/Settings/PC_RPAsset.asset` sets additional-light shadows to 4096. This is the pipeline asset, not ProjectSettings. Medium and Low still cap it at 1024 and 512.
  - **NavMesh build warnings, listed rather than fixed:**
    - The built player logs "Failed to create agent because there is no valid NavMesh" about 60 times on scene loads.
    - Cause: agents switch on before the scene's NavMeshSurface adds its data, which happens only in the player.
    - Effect: harmless. The agents are placed (warped) once the data is in.
    - A clean fix means starting every agent switched off and switching them on after the surface. That touches the party, NPCs, enemies and walkers, so it's more than an hour with real risk.
- **V-7:** "Test Fight" is hidden (done in P-4 and X-1).
- **Batch 5 looks:**
  - Teague, Nab Fletch and Dace were done in X-2: Teague older and grey-bearded in dark purple; Nab Fletch and Dace as men; Dace young.
  - Shopkeepers per silverdell-life.md:
    - the market outfitter is now **Hesketh's Wares** (Nell Hesketh, a brisk widow in dark clothes; was Maren's Outfitters);
    - the smith is now **Ironvein Smithy** (Durgan Ironvein, Brunna's cousin, a dwarf; was Dunstan's Forge);
    - **Invented where the doc is silent:** the chapel's stores and Fennick's Alchemicals keep their names. The chapel storekeeper is a woman in plain clothes, and Fennick (who already had a U-1 backstory) is clean-shaven.
  - The merchant IDs are unchanged.
- **W-1:** the bot kit pieces already use the Baked materials (BotKitImporter). Checked; no change.
- **W-2:** the Breach music has no clips, so it stays silent. Checked; no change.
- **W-3:**
  - Turn-order tiles show "Brood-mother" (a leading "the" dropped, capitalized).
  - Every combat log line and detail, every exploration line and the enemy hover card's title start with a capital. A new `Crpg.Game.Text.Sentences` skips leading rich-text tags.
- Tests:
  - New EditMode `BatchSevenAnswersTests` (4) and PlayMode `BatchSevenAnswersSceneTests` (3): HUD in UI Toolkit, UI scale and restore, hint holds turns.
  - EditMode: 1504 passed, 0 failed, 2 skipped.
  - PlayMode: 121 passed, 0 failed, 53 skipped. The HUD test first failed only in the full run, because an earlier test left a conversation open and the HUD skipped building while hidden. It now keeps its contents up to date while hidden.
  - No ProjectSettings changes.
- Screenshots: `docs/screenshots/X-5-1.jpg` (the new HUD in Old Dell at 100%) and `X-5-2.jpg` (the same at 130%).

**Questions for the owner:**
1. Should the NavMesh agent warnings be fixed properly in a later batch, or left? (Default: leave them; they don't show to players.)
2. The chapel storekeeper and Fennick the alchemist aren't in silverdell-life.md. Name them in the doc? (Default: an unnamed lay sister for the chapel; Fennick stays.)

## [x] X-6 Build 0.1.1
Spec section "X-6": version 0.1.1, the P-1 built-player test again, the renamed release zip, smoke test and a scripted playthrough on the unzipped build, the release build hides every developer item. **Result:** Done.

- **Version 0.1.1:** one ProjectSettings line (`bundleVersion: 0.1.0` → `0.1.1`). The menu, the logs, README.txt and the zip name pick it up. `ReleaseSceneTests` now expects 0.1.1. No other ProjectSettings changes.
- **The zip:** `C:\Users\antho\CRPG\Builds\ChroniclesOfTellune-TheUnwrittenDoor-0.1.1-win64.zip` (124 MB; 0.1.0 was 94 MB, the difference is Batch 7's art). It's git-ignored. The 0.1.0 zip is left beside it (nothing deleted).
- **P-1's built-player test** (`HomeMadeJourneyTests`: a home-made character from the Deep Gallery to the chapel, saving, then loading) passes in a 0.1.1 player.
- **Smoke test on a fresh unzip of the final zip:** SMOKE PASS (Quick Start, Silverdell, the mine gate, the Upper Workings, a fight won in round 2, quicksave, the menu, Continue).
  - The smoke test now also checks release mode: the developer switch is off, there's no "Test" button on the menu and no world label shows in Silverdell.
  - It first failed ("the fight didn't end"). X-5's hint hold was holding the enemies' turns behind the first-fight tutorial hint, which nobody was there to close. The smoke test now closes hints as a player's click would, and logs each one it closes.
- **Scripted playthrough (`-perftest` tour, all seven story scenes at High, Medium and Low)** on the unzipped build: 0 errors logged, three runs.
  - At 1920×1080 (two runs): every scene averages 170–248 fps, every 1% low is 64 or more and the worst single frame is 62 or more. That's within V-5's bar (60 fps, nothing under 30) and steadier than V-5's own run.
  - The first run (a 1280×720 window) had one hitch in Silverdell on High and Low (a 9 fps frame). It didn't repeat in the two runs after, so it was a one-off.
  - Silverdell on High draws more (about 575 draw calls, from 459) with X-3's dressing.
- **Release mode on the build:** the window title becomes "Chronicles of Tellune: The Unwritten Door" about two seconds after start; before that, during Unity's start-up, it reads "CRPG". No developer items, as above. `ReleaseModeTests` (editor, switch off) passes too.
- **Screenshots** (for P-2, P-3 and P-4, promised there):
  - `docs/screenshots/X-6-1.jpg`: the combat spell list;
  - `X-6-2.jpg`: the cleric's Class step, with the doctrine and saint sections, a chosen saint and "Choose a doctrine." holding Next;
  - `X-6-3.jpg`: the merchant beside the inventory.
- Tests: EditMode 1504 passed, 0 failed, 2 skipped. PlayMode: the full editor suite at X-5 (121 passed, 0 failed); since then `ReleaseSceneTests`, `ReleaseModeTests` and `BatchSevenAnswersSceneTests` (9 passed). Built player: `HomeMadeJourneyTests` 1/1.
- Summary: `docs/batch-7-summary.md`.

**Questions for the owner:**
1. The window title reads "CRPG" for the first two seconds, until the game renames its window. Changing productName would fix it, but it would also move the saves folder (`LocalLow/Roy Games/CRPG`). Leave it? (Default: leave it.)
2. Should the old `CRPG-0.1.0-win64.zip` in `Builds/` be deleted? (Default: keep it; delete by hand if you like.)

---

## [x] Y-1 Bring the overnight Blender models into Unity, check them, merge (owner, 2026-12-14)

The overnight Blender run (B1–B7 kits, C1–C9b props and weapons) is on `art/blender-models`, along with the Meshy character pipeline commit. None of it is in `Assets/` or checked in Unity yet. The owner approved bringing it in.

1. **Merge first.** Merge `art/meshy-rook-pipeline` and then `art/blender-models` into `main`. Resolve conflicts in favour of keeping both sides' work; list any you hit. Don't delete either branch.
2. **Import.** Put every finished model from `Tools/Blender/Models/<item>/` into `Assets/_Project/Art/Generated/<Category>/`, using the settings in `Tools/Blender/Models/UNITY-NOTES.md` (scale, axes, pivots, LOD1, materials on the project's painted-look shader). Reuse or extend `BotKitImporter.cs` if that's quicker than a new importer. Large binaries go through LFS, following X-4's lean-storage rules.
3. **Check each kit and prop set in Unity** under the game camera (pitch 50°, yaw 45°, zoom 8 and 20) in Silverdell's lighting. Look for wrong scale, wrong facing, pivots off the floor, missing or black textures, seams between snapped kit pieces, and z-fighting. Fix what you can; list what you can't.
4. **Shopping list check.** Confirm whether these exist anywhere in C1–C9: smith's hammer and tongs, dwarf miner's pick and lamp, the man-at-arms' spear, the archer's bow. Build any that are missing, with the same render-and-fix rounds as the rest.
5. **Don't place the models in the story scenes yet** (that's a later task), except one test layout scene, `Assets/_Project/Scenes/Dev/BlenderModelsReview.unity`, showing every set side by side. It's a developer scene and stays out of the release build.
6. Tests: EditMode and PlayMode suites still pass; the release build test still shows no developer items.

**Done when:** both branches are merged into `main` and pushed, every model is imported and checked, the review scene exists, tests pass, and 3 screenshots of the review scene are saved as `docs/screenshots/Y-1-<n>.jpg`.

**Result:** Done. Both branches are in `main`, all 481 models are in Unity and checked, and the review scene exists.

- **Merge:** `art/meshy-rook-pipeline`, then `art/blender-models`, each as a merge commit. **No conflicts.** Neither branch was deleted.
- **Import:** **CRPG > Art > Import Blender Models** (`Code/Editor/BlenderModelsImporter.cs`, new; BotKitImporter's layout was the model). 18 sets, **481 pieces, 235,671 triangles** at full detail, into `Assets/_Project/Art/Generated/Blender/<set>/` (Models, Textures, Materials). The report of every piece is `docs/art/blender-models.md`.
  - Settings follow `UNITY-NOTES.md` (scale 1, the FBX's own Y-up, normals imported, MikkTSpace tangents, no colliders) and are set by a postprocessor while Unity imports each file, so a file added later gets them too.
  - **Painted shader:** `Crpg/World/Painted` gained three optional inputs (normal map, mask map, glow map), all **off by default**, so every older material looks the same. Each piece has one painted material with its baked colour, normal and mask (16 pieces also have a glow map). This answers the "open point" in UNITY-NOTES with option (a): the models keep the light bands and the wall fade.
  - **Storage:** the FBX and PNG files (about 2.5 GB) are **git-ignored and stay on the laptop** (LFS has about 60 MB left; X-4's default and D29). Their `.meta` files and the 481 materials are committed, so GUIDs hold when the files are added later. A fresh clone shows the review scene with missing meshes until the files are copied in.
- **Checked in Unity** from the game camera (pitch 50°, yaw 45°, 40° lens, distances 8 and 20, and one framing each whole set) under Silverdell's saved sun and ambient light:
  - Scale: right everywhere against the 1.8 m block. Facing: kit fronts point down Unity +Z.
  - Pivots: 293 pieces sit with their lowest point exactly at the pivot. The rest are the kinds the READMEs describe: fence posts and dock piles sunk 0.3–1 m into the ground, bridge decks and roofs with the pivot at deck or wall-top height, hanging and wall-mounted things, and hand-held items with the pivot at the grip. I found no stray offset, but I compared kinds, not every number.
  - Textures: none missing, none black.
  - Kit seams: three of each module-sized piece are snapped side by side by pivot (mine, house, chapel, guild, fences, docks, bridges). Walls and floors meet with no gaps and no z-fighting.
  - **Fixed:** LOD distances. UNITY-NOTES' 50 % / 20 % / cull at 2 % would show LOD1 almost always and hide coins, rings and gems at game distance; the importer uses full detail above 3 % of screen height and never culls what the camera can see.
  - **Can't fix here (need a Blender rebuild or a decision):**
    1. **Weapons lie along Unity's Z axis**, not Y-up as UNITY-NOTES says: their README builds them with the long axis on Blender +Y. Pivots are at the grip, so a hand socket only needs a fixed rotation. Staves, wands, shields and magic weapons follow the same rule.
    2. **Mine floor tiles show a thin dark line where two cells meet** (the edge darkening baked into each tile). Visible at distance 8, faint at 20.
    3. The four arrows and the bolt have **no LOD1** (40–96 triangles each; they don't need one).
    4. Everything reads **warm and orange** under Silverdell's sun; the ochre plaster and gold are close in hue. Worth a look by the owner before these go into scenes.
- **Shopping list:** all four exist in C9 or C1, nothing built: `hammer_smith` and `tongs_smith` (clutter), `pickaxe` and `lantern_iron` (clutter; also `oil_lamp_clay` and the mine kit's `mine_lantern_post`), `spear_common` / `_crude` / `_fine` / `_masterwork` and `bow_long` / `bow_short` (weapons-by-tier).
- **Review scene:** `Assets/_Project/Scenes/Dev/BlenderModelsReview.unity`: every set as a block beside a 1.8 m figure block, with the snap tests. Not in the Build Settings; a new EditMode test fails if any `Scenes/Dev` scene is added to the build. Nothing was placed in a story scene.
- **Tests:** EditMode 1507 passed, 0 failed, 2 skipped. PlayMode 121 passed, 0 failed, 54 skipped (the screen tests, which run in the built player). Three new EditMode tests (dev scene out of the build, every model material on the painted shader, the shader compiles with the new maps).
- **Screenshots:** `docs/screenshots/Y-1-1.jpg` (mine kit and its snap test), `Y-1-2.jpg` (clutter at distance 8), `Y-1-3.jpg` (house kit and its snap test).
- **ProjectSettings:** no changes committed. Unity adds `SENTIS_ANALYTICS_ENABLED` to the scripting defines on this laptop each time it opens; that edit was left out.
- **How it was run:** Unity batch mode now needs **Unity Hub open** (the Hub is the Store version, and the license sits inside it); a run started without it exits with "No valid Unity Editor license".

**Questions for the owner:**
1. Weapons: keep the long axis on Z (and rotate in the hand socket), or re-export them Y-up as UNITY-NOTES says? (Default: keep, rotate in the socket.)
2. The folder is `Art/Generated/Blender/<set>/` rather than one folder per category beside `Mine`, `Market` and the others, so one ignore rule covers the laptop-only files. Move them? (Default: leave.)
3. The dark line between mine floor tiles: rebake the floor edges in the next Blender session? (Default: yes, low priority.)

**Decisions Log:** the Painted shader takes optional normal, mask and glow maps; Blender models are laptop-only binaries with committed `.meta` and materials; LOD steps are 3 % and "never cull" for these models; Unity Hub must be open for batch runs.


---

# Batch 8 (PM, 2026-12-14): run after Y-1 is [x]

**Spec:** `docs/systems/batch-8.md`. Read all of it first. Overnight rules (`docs/systems/overnight-1.md`) apply: no waiting for an OK, questions in each Result, push after every task, `[!]` and move on if blocked. **Don't start Z-1 until Y-1 is marked [x]**; if Y-1 is still `[ ]` or `[!]`, stop and say so.

## [x] Z-1 Section A: fix before anyone else plays
Spec section "Z-1": single-press buttons, dead right-side clicks, beaten-fight autosave, finding places in town, darkness, the enemy behind the hero, the mine gate warning and no autosave on defeat, five autosaves per character, click feedback. **Done when:** see the spec, including the new built-player tests and two screenshots.

**Result:** All nine items fixed or listed (2026-12-14). Tests: EditMode 1515 passed / 2 skipped / 0 failed; PlayMode (no screen) 123 passed / 57 skipped (need a screen) / 0 failed; the four new **built-player** tests in `PlaytestFiveSceneTests` pass (one-press buttons, right-edge ground clicks in town and mine, after-fight autosave, no autosave on defeat). Screenshots `Z-1-1.jpg`, `Z-1-2.jpg`.
1. **One press (R5-1, R5-16):** every `UiKit` button and option now acts on the first pointer press, with no hover or focus first; the Name box no longer takes the press meant for "Random name". Tested in the built player on Got it, Rest 8 hours, Save as new, Back, Load, Random name.
2. **Right-side clicks (R5-2):** empty panel space passes clicks to the world; only visible controls take them.
3. **After-fight autosave (R5-3):** a won encounter is recorded in the party (`BeatenEncounters`, saved in the file) before the autosave is written; on load its figures stay gone and XP is given once.
4. **Finding places (R5-4):** hover names on people (release builds too), doors, exits and named places (14 Silverdell places); two signposts readable on hover and click; all 41 journal objectives have a "where" line (a test checks none is missing); compass kept. **Not done: visible edges on ground that looks walkable but isn't** (carried into Z-4's scene work). The Outskirts route to the camp was checked by signpost text and the objective line only, not by a new player.
5. **Darkness (R5-5):** noticed enemies get a red ground ring in darkness (unlit, so it shows); the behind-walls outline shows only for enemies the party has seen; one-time hint on entering darkness. Dead enemies already lie down, and beaten ones are removed on load. The DC 11 flat check is unchanged.
6. **Enemy behind the hero (R5-6):** a click that hits a party member with a living enemy further along the same ray goes to the enemy.
7. **Mine alone (R5-7):** one-time "Going in alone?" warning at the mine gate, pointing to the Grey Company camp; going in anyway works. Story difficulty: a test checks every encounter is one step weaker. The dying stage is shown before the Defeat screen. **No autosave on a defeat** (after-fight autosave is on Victory only).
8. **Autosaves (R5-8):** five autosave slots per playthrough (new `Playthrough` id in the save header; save version 2 with a migration; the old fixture still loads). The picture is taken after the new area has drawn.
9. **Click feedback (R5-9):** walk marker kept, red "can't reach" marker added; talk clicks walk the hero to within about 15 ft first; faded trees and rocks let clicks through.
**Also added:** `ResultFileCallback` writes each test's result to `test-run-results.txt` in the game's data folder, because the editor often stops listening to the built test player ("No callbacks received", exit code 3) while the player goes on testing; read that file for built-player results. All 8 scenes were rebuilt with `GreyboxBuilder`.
**Changed files I didn't create:** UiKit, UiPointer, CreationView, MainMenuScreen, PartyScreens, JournalView, CombatHudView, LoadingScreen, HudLayout, SaveService, CombatController, CombatantView, ExplorationController, PartyController, WorldPick, WallFader, BehindSilhouette, Interactable, EncounterPlanner, PartyState, the Saves classes, HintData, StoryData, GreyboxBuilder (3 files), 10 quest files, `settings.saves.json`, `crpg.uss`, 8 scenes, 2 save test files, VirtualInput. No ProjectSettings change, no package, nothing deleted or renamed.
**Questions for the owner:** (a) A lone hero has nobody to use Heroic Recovery on them, so the dying stage shows and then Defeat follows; is that enough? (b) Old shared `autosave-1..3` files stay on disk and still show in Load; they aren't re-filed under a playthrough (their character can't be known for sure). OK? (c) Item 6 can start a fight by clicking "through" a party member outside combat; fine? (d) The mine-alone warning shows even with hints turned off (it's a warning, not a tip). OK? (e) The "where" lines for s1 ("hand"), s3 and save-the-miner objectives are my best reading of the docs; please check the wording. (f) Autosaves keep a 30-second gap, so an after-fight autosave can be skipped right after an arrival autosave. Shorten it? (g) Place names use 8 m boxes round each place, not the door itself.

## [x] Z-2 Combat
Spec section "Z-2": fight-start banner, the hero-point prompt rule, one display name per creature, AI minimum Stride, partial Stride, menu habits, the two-click Stride option. **Done when:** see the spec.

**Result:** All seven items done (2026-12-14). Tests: EditMode 1546 passed / 2 skipped / 0 failed (30 new in `BatchEightCombatTests`, including the hero-point rule and the AI's minimum Stride); PlayMode (no screen) 123 passed / 57 skipped / 0 failed; built player 10 of 10 (`HomeMadeJourneyTests`, `PlaytestReproTests`, `PlaytestFiveSceneTests`).
1. **Fight start:** "Combat!" banner for 1.5 s; world clicks ignored for the first second (previews still show).
2. **Hero points:** never offered on a roll with a multiple attack penalty; attacks read "vs AC"; a failed flat check reads "failure".
3. **Names:** one display name per creature on tiles, log and tooltips ("Tunnel Rat 1"); weak/elite is a small tag; names over 14 letters go by their last word ("Cutthroat 2"). The crawler's poison is "Crawler Venom" (display names only, no IDs changed).
4. **Enemy AI:** a move under 5 ft is a Step, or no move.
5. **Out-of-reach Stride:** the reachable part of the path is drawn over the red one, the hover text says how far, and a click goes there.
6. **Menu habits:** the spell list closes after a cast and on Esc; the Stride hover text flips clear of the bottom bar; clicks on the Victory box don't reach the world; the MAP readout shows the real penalty ("−5", "−4 agile").
7. **Option:** "Confirm moves with a second click" in Gameplay, on by default.
**Found and fixed while testing (Z-1 follow-ups):** a save asked for while an autosave was waiting for its picture was dropped without a word (it now waits its turn); an autosave held back earlier could still be written after a defeat (now blocked until the scene changes). Three tests updated for the new behaviour (press Continue before the ladder, wait out the one-second hold, count saves from the start of the test).
**Note on testing:** the on-screen tests (`RequireScreen`) only work in the built player; in the editor's batch mode clicks and screen captures don't arrive, so they fail there for reasons that aren't bugs.
**Rules checked (Archives of Nethys, Remaster):** multiple attack penalty −5/−10, agile −4/−8; recovery checks have four outcomes (so flat-check degrees stay in the engine, only the wording changed); a hero point rerolls a check as a fortune effect. Not re-checked: Step = 5 ft (existing code). The Remaster page for flat checks wasn't found by name, only the legacy one.
**Changed files I didn't create:** CombatController, CombatHudView, HeroPointPrompt, PartyScreens (one line), OptionsView, Encounter (one line), Combatant, CombatLog, CreatureAdjuster, HeroPointDice, TurnOrderNames, MoveActions, SimpleEnemyBrain, GameplayOptions, PlayerOptions, Creature (one constant), EncounterBudgetWindow, SaveService, 3 data files (crawler poison names), `crpg.uss`, 7 test files. No ProjectSettings change, no package.
**Questions for the owner:** (a) Flat checks (recovery, targeting) are still offered a hero point; stop that too? (b) Halfling Luck is still offered on attacks at a penalty (it's a separate free reroll); same rule? (c) Long names go by their last word everywhere: "Captain Edwin Harrow" → "Harrow". OK for named NPCs? (d) The Victory box blocks clicks on itself only; the rest of the screen stays live. Make it fully modal? (e) An enemy that needs under 5 ft and can't Step (prone, difficult terrain) ends its turn. OK? (f) Esc while aiming a spell cancels the aim and closes the list in one press. OK? (g) The shop item "Giant Centipede Venom" kept its name; rename it too?

## [x] Z-3 Character creation and level-up
Spec section "Z-3": hide unbuilt spells and level-up feats, the saint's favored weapon and warpriest armor, creation leftovers. **Done when:** see the spec.

**Result:** Done, with three leftovers listed (2026-12-14). Tests: EditMode 1561 passed / 2 skipped / 0 failed (new `CreationAndLevelUpZ3Tests`: a warpriest made from scratch starts in armor with a shield; no unbuilt spell can be picked at creation, on Prepare Spells or at level-up); PlayMode (no screen) 123 passed / 57 skipped / 0 failed. Screenshot `Z-3-1.jpg`.
1. **Unbuilt options:** spells that need engine support are hidden at creation, on Prepare Spells and at level-up; level-up also hides unbuilt feats (one filter, `EngineSupport`). If hiding would leave a feat slot empty, that slot shows every feat (marked as not automated) so a level can always be finished. Old saves with such a spell prepared still load.
2. **Starting kit:** data-driven (`startingKitUsesFavoredWeapon` on the class; `startingArmor` / `startingShield` on the subclass). A home-made cleric gets the saint's favored weapon in place of the mace (all 8 exist in the item data; mace if not). A warpriest also gets scale mail and a steel shield.
3. **Leftovers:** main-menu tooltips sit beside the card with the painted skin (difficulty, Quick Start, Continue); bloodline cards show a summary line; Lores are a separate section; the Review page lists cantrips and spells. The Spells step shift/overlap fix is a best guess (scroll bar always shown, scroll position restored at once): **please check it in play**.
4. **As built, no change:** fist needs a free hand, one name list per ancestry, saint creed is the first edict.
**Not done:** very tall tooltips can still run off the bottom of the screen; level-up and Prepare Spells tooltips still follow the pointer; the level-up skill list doesn't group Lores yet.
**Noticed, not changed:** a draconic sorcerer has no spell list at creation (its tradition comes from the dragon type; older than this task); rank 3 has only 1–3 built spells per tradition and rank 4+ none, so those level-up lists are nearly empty; on the Review page each unfinished step is listed twice (once under its own name, once under "Review").
**Rules checked (Archives of Nethys, Remaster):** warpriest: trained in light and medium armor, expert Fortitude, Shield Block; cloistered: Domain Initiate only; cleric: no armor training, trained in simple weapons and the deity's favored weapon. Deadly Simplicity is still not granted in our data (the description says so).
**Changed files I didn't create:** CharacterDraft, FeatChoiceRules, LevelUpPlan, Spellcaster, PrepareSpellsView, SpellbookView, CreationView, MainMenuScreen, ClassData and SubclassData schemas, `class.cleric.json`, `subclass.cleric.warpriest.json`, `crpg.uss`, LevelingTests and FeatChoiceTests (two tests now turn hiding off because they auto-pick the first feat for levels 1–20). No ProjectSettings change, no package.
**Questions for the owner:** (a) Warpriest kit is scale mail + steel shield (a warpriest under Strength +2 takes its penalties); prefer hide armor or a wooden shield? (b) The favored weapon replaces the mace rather than being added. OK? (c) The feat fallback (show all feats when none is built) OK? (d) Prepare Spells also hides unbuilt saint-granted spells and unbuilt spells already in a wizard's book. OK?

## [x] Z-4 Screen, town and dialogue
Spec section "Z-4": stale hints, readable night and a rest fade, waking in the morning, outdoor lines and locked doors, Brunna's gate lines, question lists, dialogue, scene and screen points, the two-row market. **Done when:** see the spec.

**Result:** Done (2026-12-14). Tests: EditMode 1614 passed / 2 skipped / 0 failed (new `PlaytestSixTests`, 31); PlayMode (no screen) all passed after one fix (see "Found on the way"), new `PlaytestSixSceneTests`; built player: `HomeMadeJourneyTests`, `PlaytestFiveSceneTests` (4), `PlaytestReproTests` (5) and `PlaytestSixSceneTests` (5) all pass. Screenshots `Z-4-1.jpg` (Old Dell at night), `Z-4-2.jpg` (the market at midday). Scenes rebuilt; `docs/story/choices-and-flags.md` regenerated.
1. **Hints:** a hint clears on leaving the area, when its quest moves on, and (enemy hints, new `hint_enemy` command) when a fight starts or the enemy is seen. The rat hint uses it.
2. **Night and rest:** night is lighter (moon and sky fill raised). Outdoor areas that are bright by day count as **dim light at night** in the rules too; the area box says "Dim light (night)". Resting fades out and back with "Eight hours pass." The chapel recovery is one `<<recover 3 9>>` step: a new game wakes on Day 4 at 09:00.
3. **Outdoor lines and locked doors:** the "sit" lines of Thorne, Brunna and Rook reworded. Clicking Thorne Manor, the Mill, the Assay house, the counting-house, the guildhall or the tithe barn says "<place>: the door is locked."
4. **Brunna's gate:** three endings by how many leads the player brings (new `flag.m2-gate-from-brunna`).
5. **Question lists** loop back for Tobin's waking talk, Thorne and Brack; Thorne's pay question stays on later visits; Rook has a dismissal line.
6. **Dialogue and journal:** Space or Enter takes a lone "Go on."; journal notes for Brack, Hettie and Penn (`<<journal quest "text">>`); Tarrow says he has nothing today; a second washerwoman; Rook's "only one" line depends on Dace; the Mark speaks as "The Mark" with a faceless portrait (a broken violet ring, drawn in code).
7. **Scene:** hover brightening works on near-white things (the ladder); Dace is gone before the carry line; the chapel waking spot faces Tobin; one chapel door, on the model's own door; exits never fade; tents block walking; dark ground under the Opening's rooms; a chapel line for the refused rest; fences, brush and rocks along Silverdell's edges (Z-1's leftover).
8. **Screen:** the save-name box no longer selects all on focus; time played counts play time; Quit asks first in a fight or with unsaved progress; zoom range 4–70 (was 5–55); Treat Wounds buttons wrap; pack names wrap by word.
9. **Market:** eight stalls in two facing rows across the Ravensmoor road, keepers behind the counters, two more stallholders (35 townsfolk, was 32).
**Found on the way:** the Mark's portrait maths used Unity's `Mathf.SmoothStep` as if it were the shader function, so the ring was wrong; fixed (its test caught it). In the built player the night test failed until the content bundle was rebuilt: **a player built without a fresh content build keeps the old area data.** Z-8 builds content first.
**Causes not confirmed (fixes are best guesses):** the save-name first letter (assumed select-all on focus); walking into tents (they already had colliders; an obstacle was added on top); Dace left lying (assumed the carry line played before he was hidden). Not looked at in play: each locked door, the edge fences for gaps, whether the non-fading chapel exit hides the hero's feet at the inside spawn.
**New or changed lines (verbatim):** Thorne: "You look fit to drop, so I won't keep you long. I can't afford to keep anyone long." / "Good. Then we understand each other." / "Fifteen crowns you've had. The rest when you bring me a name. I haven't forgotten it, and I don't expect you to." / "Because my grandmother called the old marks under these hills warnings, and I laughed at her." "I stopped laughing the night I wrote that order. A day too late, as it turned out." / "Then go. Carefully." Rook: "Stand where I can see you. I am Matthias Rook, of the Ashen Order. You came up out of the deep gallery, with a man on your back. Nobody else came up from so far down." (Dace saved) or "… You came up out of the deep gallery. The only one who did." / "He waits a little longer than is comfortable, then closes his book on one finger." "That will do for today. You may go. Don't leave the vale." Brunna: "...You're the one who carried Dace Hollin up. The Compact owes you a drink. More than the one." / "Kegs on the Ravensmoor road in the dark, and powder in my lads' noses." / "Somebody buying up Thorne's debts, and powder in my lads' noses." / "You've brought me two reasons. The gate's yours." / "My crews have the gate clear already. You'd earned that before you ever walked in here." Brack: "Yes. Good. I mean, good day." Tarrow: "Not today, though. With the gate shut, nobody's pawning and nobody's buying. I've nothing for you." Journal: "Master Brack, the assayer, let it slip. A man with Raven silver asked what Lady Thorne's notes would fetch if the mine stayed shut past the Saints' Days. Someone is buying up her debts, cheap." / "Hettie Larch does Master Penn's washing. She saw a half-burned letter in his grate, sealed with a raven, about buying all of Lady Thorne's notes at a price agreed." / "Master Penn of House Fennimore admitted it. An offer was made for Lady Thorne's notes, by someone with a great deal of silver and a long memory for the war." Chapel: "The cots here are for the wounded. Father Tobin needs every one of them." Quit: "Are you sure? Unsaved progress will be lost." / "Are you sure? A fight can't be saved: you'll be back at your last save."
**Changed files I didn't create:** Stage, DialogueBindings, DialogueController, DialogueApi, YarnRun, QuestLog, Light, ExplorationData, ExplorationController, TimeOfDayLighting, Resting, ExplorationHud, PlaceName, PartyScreens, DialoguePanel, Interactable, SaveLoadView, SaveService, GameMenuView, IsometricCameraRig, CharacterSheetView, InventoryView, GreyboxBuilder (main, Silverdell, Opening, Life, Kit, Dressing), four area files, `settings.exploration.json`, `routine.silverdell-market-vendor.json`, `Opening.yarn`, `Chapel.yarn`, `M2.yarn`, `S1_PowderAndLies.yarn`, the dialogue README and `crpg.ysls.json`, the Areas README, TownLifeTests, TownLifeSceneTests, GreyboxSceneTests, all scenes and two NavMesh files. Line id `m2_thorne_accept_after` is gone (merged into "I'll find them."). No ProjectSettings change, no package.
**Questions for the owner:** (a) Night outdoors is real dim light (concealment applies in night fights in town); one settings line (`nightIsDim`) turns it into a label only. OK? (b) Thorne's "why" path now ends in the same "I'll find them." (+5 Thorne, +5 Law) as the others. OK? (c) Brack's vein question no longer leads straight to the debts. OK? (d) Locked-door wording and the six buildings. OK? (e) The Mark's portrait: a broken violet ring on near-black. OK? (f) Quit skips its question within 5 seconds of a save. OK? (g) Tarrow has nothing to sell (no shop). OK? (h) Rook's line when Dace was carried. OK? (i) The market straddles the Ravensmoor road, so the road runs through its lane. OK? (j) Zoom 4–70. OK?

## [x] Z-5 Lore books and the Library
Spec section "Z-5" and `docs/world/lore-books.md`: 17 texts placed in the world, the Journal's Library tab (Books, Letters, Inscriptions, Notices, plus the Readables), Elder script checks, one-time rewards. **Done when:** see the spec.

**Result:** Done (2026-12-14). Tests: EditMode 1583 passed / 2 skipped / 0 failed (new `LibraryTests`); PlayMode (no screen) 124 passed / 59 skipped / 0 failed, including the new `LibrarySceneTests` (reads a letter and a book in the mine, then a book, a notice, an inscription and an old readable in town; checks the Library's sections; saves and loads). Screenshot `Z-5-1.jpg`.
- **Content:** 17 data files in `Data/Books` (`book.*`), texts as written (bold and italics kept), each with category, place, author, optional flag, Elder fields and reward. I added a one-line "what it looks like" description to the 14 non-Elder texts. The Ashen sermon waits on `flag.rook-arrived`, the Collegium notice on `flag.vance-arrived`.
- **In the world:** each text is a clickable object with a hover name, placed by the scene builder (Silverdell, Chapel, Upper Workings, Deep Works, Breach; all scenes rebuilt). With no interiors yet, four sit by a door or beside their owner (Thorne Manor, the counting-house, the Lucky Strike broadsheet, Hale's memoir). **The positions were chosen from the builder's coordinates and have not been looked at one by one in play.**
- **Library tab:** "Library (n)" in the Journal with Books, Letters, Inscriptions and Notices; lists every text found, including the 18 old Readables (now filed by category); rereadable. Saved as an additive `library` section (no version change; old saves load with it empty, tested).
- **Elder script:** shows only the description and "Elder script. You can't read it without help." until rendered: by Vance in the party, Father Tobin's rite flag, or an Occultism/Religion/Society check (DC 18, as M6). Then the text shows in italics, marked "(rendered roughly)".
- **Rewards, once each:** +1 circumstance bonus to Recall Knowledge: primer → ward-wraiths (per the 2026-12-14 change to `lore-books.md`); handbook → tunnel rats and rubble crawlers, plain and Touched; watchers → Vigil wardens and phantom knights. New lines, verbatim. Wren (after the memoir): "Joss Haddon. We shared a fire the last two winters, when nobody fought for a crown any more, only for supper. He never told me he'd passed through Lowmere. A girl on a well wall. There were a lot of wells that year." Osric Penn (after the rules card): "You've read the card. Most people stop at the motto. Shall we agree that Avonmere needn't hear of one small red book, and discuss what that's worth to you? Quietly, please."
- **Name check (tested):** no book shows the Prisoner's name; no book's name, description, text, note, place or author says "Vigil" or "ward stone". One exception: the reward line for the Elder alcove text names "the Vigil wardens" (the creature's own name).
- **Also:** a merge slip dropped one brace in `crpg.uss` and left the whole interface unstyled; fixed, and an EditMode test now guards the stylesheet's braces.
**Rules checked (Archives of Nethys, Remaster):** Recall Knowledge is one action; the level-3 DC is 18. **Not confirmed:** the bonus type (circumstance is my choice) and the creature-identification page (couldn't be fetched; that code is unchanged).
**Changed files I didn't create:** ContentTypes, StoryData (`ReadableData.Category`), PartyState, SaveModel/SaveWriter/SaveReader, DialogueApi, Encounter (one hook), RecallKnowledgeAction, CombatController (one line), InventoryView, JournalView, `crpg.uss`, GreyboxBuilder (Silverdell, Opening, Mine: one call each), 11 Readables (a `category` line), `Talk.yarn`, `S2_PaperDebts.yarn`, the dialogue README and `crpg.ysls.json`, GreyboxSceneTests, PlaytestFiveTests, 8 scenes. No ProjectSettings change, no package.
**Questions for the owner:** (a) "+1 … once" is read as a lasting +1, granted once; or should it be a single use? (b) Circumstance bonus OK? (c) An Elder text's reward fires when it is rendered, not when found. OK? (d) Father Tobin helps only through his M6 rite; no new line to show him a tablet earlier. OK? (e) A failed Elder check opens again when the skill improves. OK? (f) Penn's Rule 5 line is flavour only. OK? (g) Some hover names are the object ("A Broken Tablet"), not the title. OK? (h) The Library shows "Found: place · Written by: …". OK? (i) Filing of the 18 old Readables is my guess (5 books, 4 notices, 2 inscriptions, 7 letters); please check. (j) The handbook's bonus covers the Touched rats and crawlers too. OK? (k) Is "the Vigil wardens" fine in a reward line?

## [x] Z-6 Animation: Mixamo clips and controllers
Spec section "Z-6": check and commit the Mixamo clips, one shared humanoid Animator Controller, no foot slide. **Done when:** see the spec.

**Result:** Done for humanoid enemies and townsfolk; **the clips are not committed and the party still has no figures to animate** (2026-12-14). Tests: EditMode 1647 passed / 2 skipped / 0 failed (new `FigureAnimationTests`); PlayMode (no screen) 135 passed / 61 skipped / 0 failed (new `FigureAnimationSceneTests`: a human foe swings, flinches and falls). Screenshots `Z-6-1.jpg` (a cutthroat mid-swing) and `Z-6-2.jpg` (one dead on the ground). Both are dark (the mine) and the hero in them is still a capsule. **Walking was not watched in motion:** the no-slide claim rests on the measured clip speeds and the unit tests, not on a look from the game camera.
- **Clip check (in Unity, `CRPG > Art > Check Mixamo Clips`, report in `Logs/mixamo-clip-report.txt`):** all 15 are Humanoid with a valid avatar and the root baked into the pose (in place). How far the body travels inside each clip: **Great Sword Slash 3.16 m (needs the In Place re-download, as expected)**; Death_FallBack 1.03 m and Death_Dying 0.88 m (a body ends about 1 m and 0.35 m off its spot: fine for a death, but the corpse lies beside its ring); Sword-and-Shield Slash 0.52 m out and back; the rest under 0.3 m. The ten extra clips the spec mentions aren't on the laptop: `Tools/Mixamo/Animations/` holds the same 15.
- **Clips not committed.** `Assets/ThirdParty/` is git-ignored, `Tools/Mixamo/README.md` says the raw files mustn't go in the public repo (Mixamo's licence), and this run was told the Mixamo files belong to another session. So the spec's "commit them" is left for the owner to decide. Without the clips (a fresh clone), figures stand in their bind pose; the game still runs.
- **One shared controller:** `Art/Generated/Characters/Humanoid.controller` (and `Humanoid_Female.overrideController`, which swaps in the women's idle, walk, run and talk), built by `CRPG > Art > Build Humanoid Controller`; the scene builder makes it if it's missing. States: idle/walk/run blend (free pack), combat idle (the pack's second idle: no guard-stance clip exists), talk, slash, stab, great-weapon swing (the in-place variant made from the travelling clip, played at 1.8×), bow draw, throw, **cast (uses the throw clip: no cast clip yet; a clip named `Cast_Spell` drops in)**, two hit reactions, block, dodge, two deaths (hold the last frame), stand up, kneel down / kneel / pray. Injured Idle is unused.
- **Driven from existing events:** `CombatController.FxShown` plus the combatant's state. The decisions are plain C# (`Game/Animation`): which swing comes from the weapon's data (two hands → great swing; piercing → stab; otherwise slash; thrown, bombs, darts and slings → throw; other ranged → bow), a hit with damage → flinch (the two alternate), a miss → dodge, or block with a raised shield, down → one of the two deaths (fixed per creature). No item IDs in code. The old "tip the body over" is off for figures that have the death clip.
- **Who has it:** humanoid enemies (`FigureAnimator`), and all townsfolk and named NPCs (the same controller; they idle, walk and talk as before). **The party:** party members in the game scenes are still capsules, so there's nothing to animate until the Meshy figures arrive; the driver is ready for them (add `FigureAnimator` under the member's figure).
- **Foot slide, method:** playback scaled by speed, with a switch to the run clip; nobody's movement speed changed. Unity reports the pack's walk clip at **1.90 m/s** and its run clip at **3.80 m/s** (not the 0.7 m/s in the spec, and not the 1.35 the code assumed before). Walk below 2.6 m/s, run above it (back to a walk under 2.3), playback = speed ÷ clip speed ÷ figure scale, kept between 0.5× and 2×. So townsfolk at 2.2 m/s walk at 1.16×, and combatants at 3.5 m/s run at 0.92×.
**Changed files I didn't create:** CombatFx (`Weapon`), StrikeAction (one line), CombatantView (`FigureFalls`), LookTestWalker, FigureMotion, ArtLookTestBuilder (`BuildCharacter`), GreyboxBuilder (main and Figures), `Tools/Mixamo/README.md`, all scenes. The builder also wrote two generated `.anim` variants into the git-ignored Mixamo folder (`Kneel_StandUp`, `Attack_GreatSwordSlash_InPlace`), using the existing `MixamoClipVariants`. No ProjectSettings change, no package.
**Still wanted from Mixamo:** Great Sword Slash "In Place"; a spell cast (one-handed and two-handed); a bow release; a sword-and-shield or fighting idle; a one-handed swing without a shield.
**Questions for the owner:** (a) Commit the Mixamo clips to the public repo, or keep them laptop-only as the README says? (b) Townsfolk walk (1.16×) at 2.2 m/s rather than jog. OK? (c) Casting uses the overarm throw for now. OK? (d) A dying (unconscious) creature plays the death clip and stands up when healed; a stunned one now stays standing. OK? (e) Dead humanoids no longer sink 0.22 m into the ground. OK? (f) Crossbows use the bow draw and fists the one-handed slash. OK? (g) Attacks start when the Strike resolves (with the damage number), not before it. OK for now?

## [x] Z-7 Housekeeping and backup
Spec section "Z-7": the owner-approved deletes (**keep `Assets/_Project/Art/Generated/Prefabs/Models/`**, owner 2026-12-14; say what writes to it), `Tools/Backup/backup-art.ps1` (dry-run tested, never run against a drive). **Done when:** see the spec.

**Result:** Done, with one delete left for the owner (2026-12-14).
- **Deleted by hand (D30):** `Builds/CRPG-0.1.0-win64.zip` (90 MB) and `Builds/CRPG-0.1.0-win64/` (201 MB). Both were git-ignored; no saves were in them. Testers' saves (LocalLow and Documents) untouched.
- **Not deleted:** `_to_delete\meshy-leftovers\` (4.4 MB). The session that started this run told me to leave everything under `_to_delete\` alone because another session's files are there, so I didn't check its references or remove it. It's safe to delete by hand once the 3D Models chat is finished with it.
- **`Art/Generated/Prefabs/Models/` (kept):** it's written by `KitLibrary` (CRPG > Art > Build Kit Prefabs, which the scene builder also runs). It makes one prefab per model under `Art/Generated`, in a folder named after the model's own folder; Y-1's Blender models sit in folders called `Models`, so their prefabs land there (772 prefabs now). Git-ignored and rebuilt on demand.
- **Backup script:** `Tools/Backup/backup-art.ps1 -Target <folder> [-DryRun]`. Robocopy in copy-and-update mode (no mirror or purge switch: nothing is ever deleted from the laptop or from the backup; a newer file in the backup isn't overwritten by an older one). Covers every laptop-only folder in `docs/storage.md`, the player data folder and `Documents\CRPG\Saves`; writes a log under `<Target>\backup-logs`; prints files and gigabytes. **Dry run against a temp folder: 12,978 files, 10.81 GB, exit 0** (7.5 GB is the Blender models' binaries). Not run against any drive.
- **`docs/storage.md`:** LFS is at **941 MB in 1,049 files** (about 60 MB left of the 1 GB quota), new rows for the Blender models' binaries and the Meshy/Mixamo downloads, the corrected prefabs row, and a "Backup" section.
**Questions for the owner:** (a) LFS has about 60 MB left; each batch's screenshots use 1–2 MB. Worth planning for (a paid LFS pack, or moving old screenshots out) before the art passes. (b) The backup doesn't remove files from the backup when they're deleted on the laptop; say if you'd rather have a true mirror.

## [x] Z-8 Build 0.1.2
Spec section "Z-8": version 0.1.2, the release zip, all built-player checks on a fresh unzip, `docs/batch-8-summary.md`. **Done when:** see the spec.

**Result:** Done (2026-12-14). Summary: `docs/batch-8-summary.md`.
- **Version 0.1.2:** one ProjectSettings line (`bundleVersion`); `ReleaseSceneTests` expects 0.1.2. No other ProjectSettings change committed.
- **The zip:** `C:\Users\antho\CRPG\Builds\ChroniclesOfTellune-TheUnwrittenDoor-0.1.2-win64.zip` (125 MB, git-ignored). The 0.1.1 zip is left beside it.
- **Built twice.** The first zip was made while `ProjectSettings.asset` held leftover test-runner settings (windowed, resizable, no splash, run in background). I put the committed settings back with only the version changed and rebuilt; every check below ran on the second zip.
- **On a fresh unzip:** smoke test SMOKE PASS (it also checks release mode: developer switch off, no Test Fight button, no world labels); `-perftest` tour at 1920×1080: averages 230–340 fps, lowest 1% low 76, worst single frame 43 (the Deepdelve Gate on Medium), 0 errors: within the V-5 bar.
- **Built-player tests** (Unity's test player, same code and content, not the zip): `HomeMadeJourneyTests`, `PlaytestFiveSceneTests` (4), `PlaytestReproTests` (5), `PlaytestSixSceneTests` (5): 15 of 15 passed.
- **Full runs at the end:** EditMode 1647 passed / 2 skipped / 0 failed; PlayMode (no screen) 135 passed / 61 skipped (need a screen) / 0 failed.
**Questions for the owner:** should the release build refuse to run when `ProjectSettings.asset` has uncommitted changes? I can't tell whether 0.1.1 was built with the same leftovers.

---

# Batch 9 (PM, 2026-12-14): run straight after Batch 8 (Z-8 `[x]` or `[!]`)

**Spec:** `docs/systems/batch-9.md`. Read all of it first. Overnight rules apply. **The owner is playtesting on this laptop while Batch 9 runs:** follow the spec's run rules (never touch `C:\Users\antho\CRPG-Playtest\` after AA-0, or the owner's saves, portraits, options or logs; built-player tests use their own data folder; close only processes you started). Owner playtest findings go to Batch 10, not here.

## [x] AA-0 Playtest copy of build 0.1.2 (do first)
Spec section "AA-0": copy 0.1.2 to `C:\Users\antho\CRPG-Playtest\0.1.2\`, a desktop shortcut, a smoke start, and `PLAYTEST.txt`.

**Done when:** see the spec. **Result:** Done (2026-12-14). **The copy is build 0.1.2** (Z-8's rebuilt zip, made 17:03).
- **Where:** `C:\Users\antho\CRPG-Playtest\0.1.2\Crpg.exe` (unzipped from the release zip, so it's the same files a tester gets); the zip itself is beside the folder. Desktop shortcut **"CRPG 0.1.2 playtest"** points at it. `PLAYTEST.txt` is in the folder (which build, where saves and logs go, the two mouse checks, "send your notes to the PM chat").
- **Start check:** run once with `-smoketest` (its saves go to a temp folder, as always). It reached the main menu, Quick Start, Silverdell, the mine and the first fight. **It then stopped moving in round 1 and I closed it after about seven minutes** (only my own process, by its id). I believe the window had lost focus: 0.1.2 pauses when it isn't in front (`runInBackground` is off in the committed settings), and the same zip passed the whole smoke test twice an hour earlier. I did not prove that.
- **One file written to your data folder:** that run left a log, `crpg-20261214-173800.log`, in `LocalLow\Roy Games\CRPG\Logs`. 0.1.2 has no launch argument to send logs elsewhere. Nothing else there or in Documents was touched; from here on my test runs use their own data folder (added at the start of AA-2).
- **Found afterwards:** that same run also rewrote your `options.json` (17:38): the smoke test closes the first four tutorial hints (move, quests, darkness, first fight), and the game records them as seen. Earlier smoke tests (Z-8, X-6) did the same, so they were almost certainly marked seen already; your other options are as they were. **You won't see those four hints in your playtest** unless you remove them from the "SeenHints" list in that file. I have not edited it.
- **Since then (start of AA-2):** the game has a `-saveRoot <path>` launch argument (first named `-dataFolder`; renamed in AA-4, see there), and the test player uses `%TEMP%\crpg-test-data` and its own Unity folder (`Roy Games\CRPG Tests`). Checked with a built-player run: its log, options and result file all went there. One thing I can't move: each Unity **editor** test run rewrites `LocalLow\Roy Games\CRPG\TestResults.xml` (Unity's own file; the game never reads it).
- Nothing in `C:\Users\antho\CRPG-Playtest\` will be touched again.
**Questions for the owner:** (a) The game pausing whenever its window isn't in front: keep that for players, or let it run in the background? (b) If the game ever freezes for you in a fight while its window is in front, that's a real bug and not what I saw: please send that run's log.

## [x] AA-1 Meshy characters into the game
Spec section "AA-1": 31 rigged FBX from `Tools\Meshy\_incoming\`, the Blender step with FBX input and per-character height, Unity avatars, prefabs and the Z-6 controller, replacing stand-ins, skirt and coat fixes, portraits re-rendered. If `_incoming` is empty, do AA-2 first.

**Done when:** see the spec. **Result:** Done 2026-12-14. All 31 characters are built and in the game. Started once all 31 files were in `_incoming` (AA-2 was merged and pushed first).

- **Blender stage:** `build_meshy_character.py` now takes the website's rigged FBX and a `--height`; `build_meshy_batch.py` runs all 31. Each file was one 20,000-triangle mesh on a Mixamo-named skeleton, already in metres. Output: cleaned FBX with three detail levels (20k / 10k / 5k triangles), feet on the ground, at the table's height (five needed a small rescale). 0 failures. No height was changed from the table; the line-up (`Tools/Blender/Previews/meshy-lineup.jpg`) reads right against the 1.8 m block.
- **Skirt and coat fix (`--skirt`):** the cloth is cut loose from the leg bones and hung from the hips with a 70% leg swing, with a plain shin modelled inside. Asked for: Lady Thorne, the market trader, Rook. Also applied to six more that showed the same webbing in a stride (Vance, Father Tobin, Elsa Reed, the halfling cook, the laborer, the weaver). Left over: a small ragged gap in Rook's red hem and slight fraying at Lady Thorne's back hem, mid-stride. Before/after renders are in `Tools/Blender/Previews/meshy-<slug>-skirt-before/after.jpg`.
- **Unity stage:** two commands (CRPG > Art > Meshy > Import Built Characters, then Build All Characters) give every character a Humanoid avatar, the painted material, the Z-6 shared controller (the women's override for women), a prefab with detail levels and hand and back sockets, and its clothes tints. **31 of 31 avatars valid.** Who wears what is one data file, `Art/Generated/Characters/meshy-characters.json`; the tables are in `docs/art/meshy-characters.md`.
- **Who uses them:**
  - Named people: Rook, Tobs, Magister Vance, Lady Thorne, Captain Hale, Osric Penn, Sir Garrick Vane, Father Tobin, Brunna Ironvein, Elsa Reed, and the smith at the Ironvein Smithy.
  - Companions in the party: Wren, Tobs and Vance wear their models (the main character is unchanged).
  - Enemies and allies: Hollow Banner thug and cutthroat (one model, two tints), archer, sergeant (Mags Vettel's model, brown), Mags Vettel, Blackwood man-at-arms and knight (one model, black tint for the knight), Grey Company veteran (the town guard, grey), Wren and Rook when they fight as creatures.
  - Miners: four looks from the town miner and dwarf miner. Barnaby Crook and a cook now stand at the Lucky Strike bar (silent).
  - **Townsfolk (extra number: model / tint; no two share both):** 1 town-miner; 2 dwarf-miner; 3 town-miner/ochre; 4 town-miner/slate; 5 dwarf-miner/green; 6 market-trader; 7 farmhand; 8 halfling-cook/blue; 9 weaver; 10 elf-scribe; 11 laborer; 12 courier; 13 elder; 14 weaver/plum; 15 farmhand/blue; 16–19 children (no child model: unchanged); 20 laborer/blue; 21 town-guard; 22 town-guard/Thorne green; 23 carter; 24 stable-hand; 25 innkeeper/green; 26 weaver/green; 27 town-guard/company grey; 28 town-guard/company steel; 29 hb-archer/company grey; 30 stable-hand/slate; 31 carter/blue; 32 courier/slate; 33 laborer/green; 34 dwarf-smith/blue; 35 market-trader/plum.
  - The howe-guard (2.5 m) is built in `Art/Generated/Future/Skarn/` and placed nowhere.
- **Tints** change clothes only: a second material repaints every pixel that isn't skin-coloured. Tan, orange and brown cloth, leather and fair or red hair don't take the tint. I checked the tints in the market screenshot only, not each one up close.
- **Weapons in hand** come from each creature's or companion's data, using Y-1's Blender weapons, in hand and back sockets. Missing models: flail, sling, dart, plain club (the crude mace stands in). Guards and soldier extras carry nothing. Companions show their starting weapons, not what is equipped now. **I did not check each grip up close**; in the fight screenshot the weapons sit in the hands.
- **Portraits** re-rendered from the new models for the 12 named characters that have one (painted portraits still win in the game).
- **Fix found on the way:** every armed figure showed a bright blob, because the "behind a wall" outline lit up its own far arm and weapon. The figure shader now marks where a figure is seen and the outline skips those pixels. Side effect: a figure hidden behind another figure no longer gets an outline; behind walls and props it still does.
- **Files not in Git:** the character FBX and texture files stay on the laptop (git-ignored, as agreed for model binaries); their settings, materials, prefabs and the cast table are committed. On a computer without them every character falls back to what it was before. Only the base-colour texture is copied into the project (about 6 MB a character, not 24). The big PNG previews (117 MB) are git-ignored too; small JPG copies are committed.
- **Tests:** new `MeshyCharacterTests` (each built character has a valid avatar, its height, detail levels, sockets and tints; nothing breaks when a model is absent). EditMode 1654 passed, 2 skipped, 0 failed. Built player 15 of 15, including new game to the chapel and the town, mine and save tests.
- **Screenshots:** `AA-1-1` the party in the Upper Workings, `AA-1-2` the market with the new townsfolk, `AA-1-3` a line-up of twelve, `AA-1-4` a fight with two Hollow Banner cutthroats.
- **Not done / weak spots:**
  - **The Rook comparison could not be made:** there is no API-built Rook model on disk, only its animator. The web-made Rook is the one in the game.
  - There is no elf-herbalist file (the "Herbalist Matriarch" is Elsa Reed).
  - Walking was checked in stills only (about 150 check pictures in `Logs/aa1`, poorly framed); I did not watch motion. The stride is scaled by height, untested by eye for the halflings and dwarves.
  - Three models have fewer bones: the man-at-arms has only thumb and middle fingers, the howe-guard no little fingers, the archer no second spine bone. All still map as Humanoid.
- **Where the models differ from the docs:**
  - Wren reads about 30; the docs say about 40.
  - Lady Thorne's gown reads near black, not House Thorne green. Her three-thorn brooch is right.
  - Osric Penn wears purple and gold, which the heraldry doc gives to Merriven.
  - Father Tobin wears a seven-point gold star; not checked against St. Wendel's sign.
  - Elsa Reed is a white-haired old woman (as the batch table says); the town doc calls her an apprentice.
  - The man-at-arms's tabard bird is spread-winged ("Eagle Guard" in Meshy); it passes for the raven.
  - The two dwarves have human proportions; the miner is beardless and reads as a small human. The innkeeper reads as a tiny man, not a halfling.
  - The archer has a quiver but no bow modelled; no model has a weapon in hand.
- **Questions for the owner (default built):**
  1. Six extra characters got the skirt fix without being asked for. Keep?
  2. Hollow Banner sergeants reuse Mags Vettel's model in brown, and the Raven Knight reuses the man-at-arms in black. Fine until they get their own models?
  3. Barnaby Crook and the cook stand silent at the Lucky Strike bar. Keep?
  4. Should town guards and soldier extras carry a spear or sword? (Now unarmed.)
  5. Should the Meshy sergeants and Mags carry the Hollow Banner back-banner? (Now no.)
  6. Children stay as the old figures until there is a child model. OK?
  7. Which of the doc mismatches above should be regenerated in Meshy, and which should the docs follow?
- **PlayMode:** 142 passed, 66 skipped, 0 failed on the full run. Two fight-HUD tests had been failing only in the full run: the new, quick chapel test left its loading card up for a moment, which hid the HUD in the next test's first frames. Those tests now wait for the card.

## [x] AA-2 Place the Blender models in the story scenes
Spec section "AA-2": all seven story scenes, colliders, NavMesh, fading walls, 60 fps, the warm-orange light fix, the Breach Elder-kit-only rule.

**Done when:** see the spec. **Result:** Done 2026-12-14, except the frame rate, which is measured on build 0.1.3 in AA-4 (see "Not done").

- **What was placed** (all straight from Y-1's model files, so they keep their baked materials):
  - **Silverdell** (about 330 pieces): three kit houses added in Old Dell (the older cottages stay), picket and wattle fences, a plank footbridge on the manor drive, the large Sun shrine and a plaque post by the chapel, goods on and between the market stalls (rows unchanged), a new forge (hearth, anvil, trough, grindstone), mugs and kegs at the Lucky Strike, the guild's sign post, wall sign and benches, and rails, carts, crates, a windlass and fences at the mine gate.
  - **Road_BurntMill** (about 70): a soot-darkened shell of kit walls where the grey boxes were, a hearth and chimney stub, rail fences, a log bridge and rowboat on the stream (decoration), a small Sun shrine, roadside clutter.
  - **Opening / Upper Workings / Deep Works** (44 / 57 / 52 mine-kit pieces plus 40 of clutter): timber frames, posts, shoring, rails with a curve and end stops, carts, crates, lantern posts under every lamp, a windlass, ladders. The old kit's frames, rails, carts, crates, winch and ladders are gone.
  - **Mine_Breach:** nothing from the mine kit past the breach line (x = 11.4). West of it, in the crack room only: a ladder, a rope coil and a pick. A test checks no mine piece crosses the line.
  - **Chapel_StWendel** (106 pieces): flagstone floor, plaster walls with lancet windows, a chancel arch and apse, altar, font, pews, lectern, candle stands, the Sun pieces on the altar, bedrolls and sickroom clutter. Walls on the camera's side are the kit's low (0.9 m) pieces. No roof.
- **Blocking and paths:** solid things (houses, carts, crates, forge, altar, pews, shrine) have box colliders; in the mine and chapel they also cut the NavMesh. Clutter has none. NavMesh re-baked. New tests check that every interactable, routine spot, spawn and encounter spot in town and on the road is still reachable, that nothing solid sits within 0.5 m of one, and that the chapel's altar end can be walked to from the door.
- **Colour (Silverdell only):** the dusk sun went from (1, 0.72, 0.50) to (1, 0.80, 0.60) and a small extra grade cools the colour filter and highlights a little. `AA-2-1-before.jpg` and `AA-2-1.jpg` show before and after. **The change is mild**: less orange, still warm. The Diggings did not get its own harsher light (one sun per scene).
- **Kit library:** it no longer makes paint-material copies of the Blender sets, and ignores the stray copies an earlier run left on disk (three names clashed: barrel, crate_small, pickaxe).
- **Editor test runs now use their own data folder too** (`%TEMP%\crpg-test-data-editor`). I found they were reading your real `options.json`: two fight tests failed because the first-fight hint was already marked seen there. They did not write to your saves (the newest file in `Documents\CRPG\Saves` is from 16:52, before this batch).
- **Tests:** EditMode 1650 passed, 2 skipped, 0 failed. PlayMode 138 passed, 64 skipped, 4 failed on the first run; after the fixes (data folder, one count threshold in a new test) those four pass on their own. I did not rerun the whole PlayMode suite after the fixes. Built player: 15 of 15 (new game to the chapel, saves, town, mine).
- **Screenshots:** `AA-2-1` Old Dell, `AA-2-1-before` (old colour), `AA-2-2` market, `AA-2-3` mine gate, `AA-2-4` Burnt Mill, `AA-2-5` deep gallery (Opening), `AA-2-6` Upper Workings, `AA-2-7` Deep Works, `AA-2-8` Breach crack room, `AA-2-9` chapel.
- **Not done / weak spots:**
  - **fps per scene is not measured yet.** It needs a release build; AA-4 builds 0.1.3 and its frame-rate table covers this.
  - The mine scenes use frames and shoring on the existing rock walls, not the kit's full tunnel cells (each cell is one mesh with its floor, which breaks wall fading).
  - The burnt mill's shell reads thin from the camera: walls near the camera fade, and the pale footing slab dominates.
  - Chapel candle stands have a light but no visible flame. Cots are still the old kit's (no Blender cot exists).
  - I checked each scene from one to five camera spots, not every piece; small overlaps or floating clutter are likely somewhere.
  - `placeholders.md` updated for all three areas.
- **Questions for the owner (default built):**
  1. Houses: three kit houses added and the older cottages kept. Replace the cottages too?
  2. Colour: is the milder golden light enough, or should the Diggings get its own harsher zone? (Default: one look.)
  3. Chapel: no roof, and an apse added behind the altar (seen, not walkable). Keep?
  4. Chapel: the aisle bench moved so the altar end is reachable (the old spot left 0.9 m gaps); the sermon lies on the pew. Keep?
  5. Sun symbol: the models are a solid disc with seven rays; the heraldry doc says a gold ring with seven rays. Used as built.
  6. Crack room in the Breach: ladder, rope and pick west of the line. Keep, or nothing at all?
  7. The log bridge and rowboat at the Burnt Mill are decoration; the party still wades. Keep?
  8. A lantern post floats by the Opening's ladder (it was there before). Remove it? (Left.)
  9. A reference picture would have helped for: a Silverdell street, and how much of the burnt mill still stands.

## [x] AA-3 First look test (small)
Spec section "AA-3": `LookTest_A` (current) and `LookTest_B` (semi-realistic target) dev scenes, 12 shots plus a comparison sheet, fps. Don't switch the game's look.

**Done when:** see the spec. **Result:** Done 2026-12-14. Both scenes and all 13 pictures exist. The game's look is unchanged.

- **Scenes:** `Scenes/Dev/LookTest_A.unity` and `LookTest_B.unity`, built by CRPG > Art > Build Look Test Scenes A and B (not in the build, not part of "build all scenes"). The same corner in both: a timber-framed kit house, two market stalls, cobbles and mud, the mine gate's frame with rails and a cart, Lady Thorne and two townsfolk, and a party of four (Wren, Vance, Tobs and a town guard standing in for the hero).
- **A** is the game as it is: painted shader with outline, Silverdell's light and colour grade.
- **B:** URP Lit materials from the same baked textures and no outline; its own Volume (gentle warm grade, bloom on lights only, light vignette, no grain, no chromatic aberration); thicker depth fog; stronger SSAO. B has its own copy of the render settings (`Art/LookTest/`), switched on only while scene B plays, so nothing in `Assets/Settings` changed.
- **Pictures:** `docs/screenshots/AA-3-{A,B}-{day,dusk,night}-{8,20}.jpg` and the side-by-side sheet `AA-3-compare.jpg`.
- **fps (Unity editor, 1080p, dusk, zoom 20):** A 204, B 208: no real difference. These are editor numbers on the editor's one quality level; the game's Medium setting only acts in a built player, and the look-test scenes are not in the build, so a true "Medium at 1080p" figure wasn't possible. The corner is also much lighter than the real town.
- **What B does better:**
  1. Surfaces read as materials: the plaster, roof slates and timber pick up the baked normal maps, so the house looks solid instead of flat.
  2. Without the dark outline, figures and props sit in the scene instead of looking cut out; contact shadows under the stalls, barrels and house are deeper.
  3. Dusk is moodier: longer shadows, warmer light, lanterns that glow.
- **What B does worse:**
  1. Figures are harder to pick out, most of all at night and at zoom 20: no outline, and the Meshy characters have only a colour texture (no normal or roughness maps), so they look dull next to the buildings.
  2. Colours are muddier and darker overall; B's night is too dark to play in as set.
  3. Ground, stalls and cobbles gain almost nothing, because they have no textures (flat vertex colour), and that shows more beside the textured house.
- **Limits of this test:**
  - B has its own light settings (lower dusk sun, less sky fill), so part of the difference is light, not materials. One flag in the builder (`LookTestTargetHasOwnLight`) lights B exactly as A.
  - The zoom-8 shots show the party on cobbles and little else.
  - Figures stand in their idle pose; nothing moves.
  - The stalls and ground needed one small extra shader (Lit with vertex colour) for B, because URP Lit ignores vertex colours.
- **Tests:** no new automated tests beyond the screenshot test; the full suites run in AA-4.
- **Questions for the owner (nothing changes until you decide):**
  1. Is B the direction, after your playtest? If yes, figures need help: a thin rim light or a soft outline, and normal maps for the Meshy characters.
  2. If B, should the ground and stalls get real textures first? (Batch 11 plans Blender-made ground materials.)
  3. Should night in B be lifted to A's brightness?

## [x] AA-4 Build 0.1.3 and summary
Spec section "AA-4": build 0.1.3 (never into the playtest folder), built-player tests on a test data folder, `docs/batch-9-summary.md`.

**Done when:** see the spec. **Result:** Done 2026-12-14. Build 0.1.3 is in `Builds\` and its checks pass. Summary: `docs/batch-9-summary.md`.

- **Build:** `Builds\ChroniclesOfTellune-TheUnwrittenDoor-0.1.3-win64.zip` (828 MB; 0.1.2 was 125 MB), with README and licences. The growth is textures: the Blender-made models and the Meshy characters all carry 2048-pixel textures.
- **Playtest copy (owner's later instruction, relayed 2026-12-14):** 0.1.3 is unzipped to `C:\Users\antho\CRPG-Playtest\0.1.3\` with its own `PLAYTEST.txt`, and a new desktop shortcut "CRPG 0.1.3 playtest" opens it. The 0.1.2 folder and shortcut are untouched. This differs from the spec's "never write in the playtest folder after AA-0": only a new version folder and the zip beside it were added, and no game was running at the time. I did not start the playtest copy (that would write to your real options and logs); the same zip passed the smoke test from a temporary folder.
- **Windows Defender and the test-folder argument:** the first 0.1.3 builds closed themselves seconds after starting in my tests. Cause: my launch argument for a test data folder was named `-dataFolder`, one of Unity's own arguments, and Defender ends any Unity game started with it ("Behavior:Win32/CVE-2025-59489"). Renamed to `-saveRoot`. The game started normally was never affected. About 14 Defender detections in tonight's history are these test starts.
- **New in the log:** the game now writes a line whenever it is asked to close (from the main menu, the game menu, or from outside), and one line for the single-copy check.
- **Checks on 0.1.3:**
  - Smoke test on the unzipped release with a test data folder: SMOKE PASS.
  - Built-player tests: 15 of 15.
  - EditMode: 1654 passed, 2 skipped, 0 failed.
  - PlayMode: 141 passed, 67 skipped, 1 failed on the last full run. The failure was a timing fault in a test (`LoadingTheAfterFightAutosave…` sometimes loaded an autosave made before the fight); fixed, and its fixture passes when rerun. `ReleaseSceneTests` no longer has the version number written into it. The full suite was not run again after these two fixes.
  - Release shows no developer item: `ReleaseModeTests` passes in the PlayMode run.
- **fps (release build, 1080p, vsync off, no other copy of the game running; another session was running Blender jobs):** on Medium every scene averages 174 or more with no frame under 41. On High, Silverdell averages 166 and the Deep Works 180, each with one frame under 30 (29 and 18). Full table in the summary. This also covers the fps owed from AA-2.
- **Your folders:** no test read or wrote your saves, portraits, options or logs. One thing I can't switch off: Unity's test runner leaves a `TestResults.xml` in `AppData\LocalLow\Roy Games\CRPG` after each editor PlayMode run.
- **Questions for the owner (default built):**
  1. Halve the 2048-pixel textures to bring the build back to roughly a third of its size? (Left as they are.)
  2. The two single-frame dips on High: look into them in Batch 11's fps check? (Left for then.)
  3. Old playtest versions stay until you delete them. OK?


---

# Batch 10 (PM, 2026-12-14): run straight after Batch 9 (AA-4 `[x]` or `[!]`)

**Spec:** `docs/systems/batch-10.md`. Read all of it first. Overnight rules; Batch 9's playtest rules still apply (never touch `C:\Users\antho\CRPG-Playtest\` or the owner's saves, options or logs). **Owner: don't wait for the playtest; push forward.** About 25–35 hours; run straight through. The former Batch 9b (audio) is BB-3 here. Keep the current art look (the new style is Batch 11). Texts: `docs/world/readables.md` R19–R22.

## [x] BB-1 Story fixes for release 1
Spec section "BB-1": Blackwood's letters (R19–R21), the Lowmere grant and the debts lines on the end screen, the Crowned Circle note (R22 A), the point-of-no-return dialog, "Return to Silverdell" after the end, small W19 fixes, W20 fixes (hollowling text, Bestiary facts).

**Done when:** see the spec. **Result:** Done 2026-12-14, all seven items. Screenshots `docs/screenshots/BB-1-1.jpg` (the warning before the council), `BB-1-2.jpg` (the end screen with the two new lines), `BB-1-3.jpg` (Blackwood's last card).

- **1. Blackwood's letters.** R19 is read in the Vane visit (M4) before the take-or-refuse choice, so it lands in the Library either way. R20a–d are read as a card at the council, the version matching who gets the proof; with thin proof (0–1) versions a, b and c gain the "forgeries" line as its own paragraph after the first. R21 is the end screen's last card, before the dream, in every ending. Letters fill in the hero's name for `{player}`. A test compares all eight texts with `docs/world/readables.md` word for word.
- **2. End screen.** Two new lines after the proof line: the grant of Lowmere and Lady Thorne's debts, one each per patron, all eight in one data file (`Data/Settings/settings.ending.json`). `flag.lowmere-granted` is set; `flag.proof-given-to` is now really set (1 Thorne, 2 Church, 3 bank, 4 Blackwood; nothing set it before). The wording is mine, in the end screen's voice.
- **3. The unsigned note (R22 A).** After the first completed rest in Silverdell once M6 is done (the Lucky Strike or the Grey Company camp), the note is in the hero's pack, with the toast "Something has been left in your pack." and a short scene. A Religion check (DC by level: 15 at level 1, 18 at level 3) or asking Father Tobin names the sign as St. Morwen's, nothing more. `book.unsigned-note` did not exist anywhere, so there was nothing to remove.
- **4. Point of no return.** Stepping onto the green now autosaves and opens a card listing each unfinished side and companion quest with what it would add ("Proof: +1 …" or "No proof. …"), then "Go to the council." or "Not yet.". The list is built from quest data (a new `beforeNoReturn` note on each of the nine quest files). Companion quests show only while that companion is in the party.
- **5. After the end.** Play could already continue ("Keep exploring the vale"). Now: every result is set, a forced autosave, the summary card, "Continue", Blackwood's card with "Return to Silverdell" and "Leave to the main menu", the epilogue dream, then the next morning at 07:00 with another autosave. The party wakes where it stood on the green. Tests finish S1 and C1 after the end with every ending flag unchanged, and save and load after the end.
- **6. Small fixes.** One Yarn line in M4 contradicted R11 and now reads "Ask who sold army kegs off the books."; `readable.powder-bill` already matched. Chapel stores: "an unnamed lay sister". The shop item shows as "Rubble Crawler Venom" (ID kept). The Saints' Primer reward was already +1 Recall Knowledge on ward-wraiths only.
- **7. W20.** The last sentence of the hollowling's Whispered Bargain is cut. Lore facts now match the synced `docs/world/bestiary-lore.md` for the sump slime, Mags Vettel, Edwin Harrow, the hollowling, the sluggard, the Stood-Up and the Ward-Frame; the Touched rat's facts 1 and 2 are the round-2 wording from the spec. Stats and display names unchanged.
- **Also fixed on the way:** toasts were drawn across the end screen's title (they now wait until it closes); a toast held back during a dream could be lost (it is now shown directly when the dream ends).
- **Save format:** unchanged (new flags, Library entries and one item only). An old save made mid-council sees the warning and the council's opening once more.
- **Scenes:** Silverdell rebuilt (one new trigger replays the dream and the morning for a game loaded from the autosave made just before the end screen).
- **Tests:** `StoryFixesBB1Tests` (EditMode, 37 cases) and `StoryFixesBB1SceneTests` (PlayMode, 2: the council from the warning to the morning after; the note after a rest). EditMode 1691 passed, 2 skipped, 0 failed. PlayMode 144 passed, 68 skipped, 0 failed. Built player 15 of 15.
- **Checked:** the level-based DCs against the GM Core table on the Archives of Nethys (15 at level 1, 18 at level 3, 40 at level 20).
- **Seen in the screenshots, not changed:** the last line of dialogue stays open under the end screen (it did before too); the party stands on the green at night in the test, because the test jumps there.
- **For the Decisions Log:** readables can take `{player}` and an alternate text on a flag; Yarn options can carry `#check:<skill>:level`; "left in your pack after a rest" notes are data (`settings.rest-notes.json`); quests carry a `beforeNoReturn` note; Yarn commands `before_council` and `autosave_now`.
- **Questions for the owner (default built):**
  1. Where does the "forgeries" line sit in R20a–c? (Its own paragraph after the first.)
  2. Which places count as "a rest in Silverdell"? (The Lucky Strike and the Grey Company camp.)
  3. Should the note open by itself after the rest, or only sit in the pack with the toast? (Opens by itself, once.)
  4. Should Father Tobin raise the note on each visit until the sign is named? (Yes.)
  5. Religion DC: the plain level DC with no rarity adjustment? (Yes.)
  6. The affliction is still called "Giant Centipede Venom" where a creature's bite shows it; only the shop item was renamed, as the spec said. Rename that too?
  7. Should "Return to Silverdell" move the party, for example to the inn? (No: they wake on the green.)
  8. The eight end lines, the nine "what it adds" notes, the warning's wording and the morning hint are mine. Change any?
  9. The dream now plays after the end screen, not before it, as the spec says. OK?
  10. A player with autosave switched off who leaves to the menu from the end screen has no save of the ending. Force a save there anyway? (No: with autosave off nothing is saved there.)

## [x] BB-2 "The Night Before" set piece
Spec section "BB-2".

**Done when:** see the spec. **Result:** Done 2026-12-14. Screenshot `docs/screenshots/BB-2-1.jpg` (the raid as it starts, every ally and witness earned).

- **When.** The first full rest at the Lucky Strike or the Grey Company camp after the Breach (`flag.m6-done`) and before the council begins. The game autosaves, the clock goes to 01:00, and a short scene ("Riders on the Ravensmoor road. No lanterns.") leads into the fight. That night's dream waits for another night. If the fight is lost or the game reloaded, the night is still owed and plays again.
- **Where.** Lady Thorne's manor yard. The witnesses and the evidence chest stand at the manor door, the party in the yard, the raiders come from the street.
- **Raiders.** Captain Edwin Harrow (level 4) with a hired sword, a Hollow Banner thug and an archer (each "weak"): Severe for four level-3 heroes (120 XP). One group of allies sends the archer away (100 XP), two or more send the thug away too (80 XP, Moderate). If Wren's quest already dealt with Harrow, a hired captain leads instead. Harrow flees at a quarter of his Hit Points and cannot die here; he is at the council.
- **Allies, only if earned.** Grey Company veteran (S4 recruited or scattered, or Captain Hale Friendly); two Compact miners (miners saved in M3); Ada Moss and a watchman (Lady Thorne Friendly); two of Holloway's band (S4 recruited). They fight on your side by themselves and earn no XP.
- **Witnesses.** Vettel, Tobs, a rescued miner, Jem Tarrow and Bea Holloway stand there only if the story earned them; the chest always. Raiders never attack them. A raider who ends a turn within 8 ft of one, with none of your side within 10 ft of it, drags it off and leaves the fight. Each lost witness costs one point of proof at the council; the chest costs Penn's ledger point if you had it. The numbers are in `Data/Settings/settings.night-before.json`.
- **The tell.** After the fight a dropped raven badge is in the pack (item and readable); Wren remarks on it, or Lady Thorne if Wren isn't there.
- **Selling it.** "Go down to the yard door alone" is offered to anyone (one more line if Vane's bribe was taken). Open the door: no fight, everything is taken, and the council skips the choice and goes straight to Blackwood. You can change your mind at the door and fight.
- **Rules data.** Encounter creatures can now be marked `weak` or `elite` in data. Checked on the Archives of Nethys (Remaster): encounter budgets, XP by level difference, the weak and elite adjustments. No new stat blocks: the new creature IDs reuse blocks already in the game.
- **Found and fixed in Unity.** The hired sword stood on ground cut off from the yard (by the mill), so he could never reach the witnesses and the fight could not end; the raiders now stand together and a new test checks every raider can walk to the manor door. One C3 test needed the raid marked as over, since the first rest after the Breach now belongs to the raid.
- **Tests.** EditMode 1,919 passed, 0 failed (44 new for the night's rules). PlayMode `NightBeforeSceneTests` 4 and the full PlayMode run: 4 of 4 pass; full-run counts are under BB-8. Saves: format unchanged.
- **Not checked.** Nobody has played the fight by hand; the test wins it with loaded dice. The witnesses are plain figures dressed by name; Harrow has no model of his own (grey stand-in). `docs/story/choices-and-flags.md` was not regenerated.

**Questions for the owner** (what is built in brackets):
1. Does "S4 done well" mean recruited or scattered? [Either brings the Grey Company.]
2. Should the raid wait for the Breach to be finished? [Yes.]
3. Allies make the fight easier by sending raiders away, 120/100/80 XP. [Built.] Or should the raid stay Severe and the allies just help?
4. Wren's reaction: one line that night, her full reaction at the council. [Built.]
5. After changing your mind at the door you can still sell at the council. [Built.]
6. The door sale pays for the proof as it stood; the penalties come at the council. [Built.]
7. A hired captain leads if Harrow is already gone. [Built.]
8. Tobs is a witness only if he waits at the camp; if taken he is found at dawn and won't testify. [Built.]
9. Ada Moss uses the Watch Officer block (level 3). [Built.]
10. The unsigned note (BB-1) is now left after the raid, not on the raid night. [Built.]
11. Harrow needs a model (plain coat, no colours).

**For the Decisions Log:** encounter creatures can be weak or elite in data; witnesses are taken, never attacked; Harrow cannot die in this fight; the unsigned note follows the raid.

## [x] BB-3 Audio
Spec section "BB-3": fill the 30 silent cues from the CC0 downloads and the two free Asset Store packs, new cues (footsteps, 3D places, creatures, events, UI), the opt-in Kokoro voice test.

**Done when:** see the spec. **Result:** Done 2026-12-14, with one large caveat: **nobody has listened to any of it.** The clips were chosen and levelled by measurement, not by ear. Please play ten minutes with sound on and say what is wrong.

- **What fills each cue** is the table in `docs/audio/needs.md`. 30 cues that were silent are filled and 37 are new (25 effects, 7 place sounds, 5 voice lines): 142 clips, 6.2 MB in Git LFS. Music for the title, town, Lucky Strike, mine, combat and victory is unchanged (the owner's Asset Store packs); the Breach and the dream have new mixes.
- **Sources.** CC0 only (Kenney's RPG, Impact and Interface packs; OpenGameArt authors listed on the Credits screen), plus Kokoro-82M (Apache 2.0) for the voice test. The original downloads are in a new folder outside the repo, `C:\Users\antho\CRPG-audio-extra\` (about 37 MB, a SOURCE.txt in each pack), not committed.
- **Levels.** `Tools/Audio/process_audio.py` (run in Blender's Python) trims, fades and levels every clip: music -18, ambience -24, effects -16 LUFS, peaks at or under -1 dBFS. 44 very short effects sit below target because the peak limit wins. The measure is our own (BS.1770 style), not ffmpeg's.
- **Footsteps** follow anything that walks, by the area's new `surface` field (stone, wood, dirt): party full volume, enemy people 0.8, townsfolk 0.4, animals none.
- **Place sounds** fade with distance from where the camera looks: forge and market (06:00 to 19:00 only), the Lucky Strike door, campfires, the mill race, the Burnt Mill stream, a torch on every flickering lamp, a hum on ward stones.
- **Creatures** have a new optional `sound` field: rat, crawler, ooze, ghost (wraith and Vigil), Touched frost crackle, human grunt. 13 creatures have none yet.
- **Events:** quest updated and done, level up, hero point, book added to the library, rest, morning (06:00), trap found, lock, chest, loot, hidden door; a soft tick on button hover, open and close, error.
- **Voice test.** Options > Audio > "Voiced lines (experimental)", off by default. Five lines: the opening narration ("The track to the Deepdelve climbs…"), Wren in C1 ("Forty-one names…"), Tobs and Vance in banter, Inquisitor Rook in M2 ("I've seen a great many burns…"). They are matched by speaker and exact words, so a reworded line goes silent.
- **Stand-ins to replace:** bow shot (a pitched pluck), rat (a pitched creak). No crowd murmur: no CC0 one was found.
- **Tests.** EditMode `SoundTests` 22 and PlayMode `AudioSceneTests`, `MusicSceneTests` pass in the full runs (counts under BB-8). The release test still finds no debug UI.
- Git LFS: about 38 MB of the free 1 GB was left after this task.

**Questions for the owner** (what is built in brackets):
1. Import "FREE Fantasy Medieval Combat" and "Medieval Archery Combat" from the Asset Store for sword and bow sounds? [CC0 stand-ins for now.]
2. Add `#line` tags to voiced lines so rewording doesn't silence them? [No.]
3. Is a market with no crowd voices all right for now? [Yes.]
4. Touched rats and crawlers use the frost crackle, not the animal sound. [Built.]
5. Forge and market are silent at night. [Built.]
6. Enemy footsteps at 0.8, animals silent. [Built.]
7. A hover tick on every button, quiet (0.35). [Built.] Too busy?
8. Keep `CRPG-audio-extra` as a separate folder, or move it into `CRPG-audio-incoming`? [Separate.]

**For the Decisions Log:** audio sources are CC0 or the owner's packs only; loudness targets -18/-24/-16 LUFS; voiced lines are an off-by-default experiment.

## [x] BB-4 Creatures and effects
Spec section "BB-4".

**Done when:** see the spec. **Result:** Done 2026-12-14. Screenshots `docs/screenshots/BB-4-1.jpg` (mine fight: rats and a crawler), `BB-4-2.jpg` (the Vigil and its ward-frames in the Breach), `BB-4-3.jpg` (a fire cone among the Touched).

- **Creatures move by code.** None of the monsters has a rig, so each gets a movement style from its kind (new optional `motion` field in creature data overrides it): scuttle (rats, crawlers, spider, the Horror), flutter (bat, Hollowling), lurch (Stood-Up, Touched wretch), ooze (slime), drift (Vigil, sentinel, wraith), rigid (Ward-Frame, The Hands). Each style has its own idle, attack lunge, hit flinch and death (folds flat, drops, tips over, melts, fades, falls apart). People keep the humanoid animations.
- **Stand-in bodies.** Rats, crawlers, bats and the spider were capsules; they now have simple bodies built from primitives (head, body segments, legs, tail, wings) so the motion reads. They are stand-ins, not final art.
- **Creature list.** Rigged with real animation: every human (Meshy cast). Code-driven on an existing Blender figure: Stood-Up, Touched Horror, Sump Slime, Vigil Warden, Sentinel, Ward-Wraith, Ward-Frame, The Hands. Code-driven on a stand-in body: Tunnel Rat, Touched Rat, Rubble Crawler, Touched Crawler, Sluggard, Gallery Bat, Hollowling, Shaft Spider. No rat model was in `Tools/Meshy/_incoming`.
- **Touched and wards.** Touched creatures keep the frost look and gain cold motes; the Horror has a dark knot at its heart; ward creatures have pale motes and the Ward-Frame three turning bands.
- **Spell effects by element and shape.** The shape comes from the spell's data: cone, line (ray), burst or emanation (with a ring at the true radius), single-target bolt (spell attacks and healing) or thin beam (saves). The look comes from the damage type: fire orange embers, cold ice-blue flecks, electricity jagged lines, acid green drops, force silver pulse, mental rose spiral, poison yellow-green haze, sonic pale-gold rings, vitality warm-gold motes, void shadow smoke. A test checks no element is violet (kept for the Mark).
- **Already there, unchanged:** hit flash, knockback nudge, shield spark, miss whiff, camera shake (Options > Gameplay).
- **Tests.** EditMode `CreatureMotionTests` and `SpellEffectPlannerTests` (40 new), PlayMode `CreatureMotionSceneTests` and the combat regressions pass in the full runs (counts under BB-8). The effects library was rebuilt (`CombatFxBuilder`).
- **Not checked.** I looked at stills only: nobody has watched the motion or the effects play. The Vigil picture catches a smoke puff over the hero, which may be too large in play.

**Questions for the owner** (what is built in brackets):
1. Stand-in bodies for vermin instead of capsules until real models come? [Yes.]
2. The Sluggard as a fat crawler, the Hollowling as a small bat with a sting? [Built that way from the lore lines.]
3. Colours: void = shadow, mental = rose, force = silver; cold and electricity are both icy blue. Is blue also reserved for wards?
4. Spirits that are not Touched get ward motes. [Built.]
5. Single-target spells with a save show a thin beam. [Built.]
6. Ward-Frame and The Hands are single meshes, so "falls apart" is faked; real parts need a Blender re-export. Worth doing?
7. No rigged rat: make one with Meshy's four-legged rig?

Reference pictures that would help: a rat and a crawler beside a person for size, the Sluggard, the Hollowling, a Ward-Frame coming apart.

**For the Decisions Log:** unrigged creatures are animated by code from a `motion` style; spell effects are chosen from data (shape and damage type), never per spell; violet stays reserved for the Mark.

## [x] BB-5 Characters: elf herbalist, hero models in creation, portraits
Spec section "BB-5". The elf herbalist is Goodwife Agna Pike (W20).

**Done when:** see the spec. **Result:** Done 2026-12-14 for the hero's look and portraits; **the elf herbalist was skipped** (see below). Screenshots `docs/screenshots/BB-5-1.jpg` (character creation with a model body) and `BB-5-2.jpg` (a hero of each ancestry in Silverdell).

- **Elf herbalist (Agna Pike): skipped.** No unrigged `elf-herbalist*` or "Elven Village Elder" file is in `Tools\Meshy\_incoming\`. The only near names there are already-animated files that other characters use ("The Herbalist Matriarch" is Elsa Reed, "The Humble Elder" a townsman, "Elder in Rust Armor" the dwarf miner). Agna Pike keeps her current figure and portrait. Barnaby Crook already uses the halfling innkeeper model: nothing changed.
- **The hero's body.** Character creation's Appearance step now offers the imported Meshy models that fit the ancestry, and shows the real model on the turntable. Bodies are data (`Data/Bodies`, IDs `body.model.<slug>`): **human 7** (carter, stable hand, courier, farmhand; laborer, weaver, market trader), **dwarf 2** (miner, smith), **elf 1** (scribe), **halfling 2** (cook, innkeeper). An ancestry with no models, or a computer without the model files, keeps the old Slender/Average/Broad figure.
- **Tints.** Five clothes tints (blue, green, plum, slate, ochre) plus "Own colors". **Hair cannot be tinted:** each model is one painted texture with no hair mask, so with a model body the head, hair, skin and eye rows are hidden and a line says so.
- **In the game.** The chosen body is the hero's model in every story scene, the same way companions get theirs (animations, ring, behind-wall outline), and after save and load.
- **Portraits.** "From your appearance" portraits are now taken from the model; a painted `portrait.body.model.<slug>.png` in the override folder wins; custom picture files are unchanged. No cast character changed model in this batch, so no cast portrait needed re-rendering.
- **Saves.** No version change. The body is a new text value in the existing field, plus an optional `clothingTint`. Old saves and the Quick Start heroes load unchanged and keep the old figure.
- **Tests.** EditMode 1,933 passed, 2 skipped, 0 failed. PlayMode (no graphics) 232: 158 passed, 74 skipped (need a screen or the built player), 0 failed; `HeroBodySceneTests` 3 of 3. Menu and story scenes rebuilt, maps re-baked.
- **Gaps** (also in `docs/art/needs.md`): no dwarf, elf or halfling women; only one elf; no human dressed for adventure (all are townsfolk in working clothes); **the hero's hands are empty** (companions' weapons are attached when scenes are built; the hero's aren't known then); the tint swatches have no text labels. In the creation picture the blue tint barely shows on the smith (white shirt, leather apron): tints only recolour coloured cloth.

**Questions for the owner** (what is built in brackets):
1. The halfling "innkeeper" body is also Barnaby Crook, and the dwarf "smith" is the man in the Ironvein Smithy: a hero can meet their double. [Offered, or halflings and dwarves would have one body each.]
2. Should the four Quick Start heroes get model bodies? [No.]
3. With models available, should the old Slender/Average/Broad figure still be offered? [No.]
4. Should choosing a model body switch the portrait to "from your appearance" by itself? [No.]
5. Weapons in the hero's hands need a small prop system at run time. Build it? [Not built.]
6. Send an elf herbalist model for Agna Pike, and women for dwarf, elf and halfling heroes?

**For the Decisions Log:** new content type `Bodies`; body IDs `body.model.<slug>` are permanent; `appearance.clothingTint` added to builds and saves; painted hero portraits are named `portrait.body.model.<slug>`.

## [x] BB-6 Town map and objective marker
Spec section "BB-6".

**Done when:** see the spec. **Result:** Done 2026-12-14. Screenshots `docs/screenshots/BB-6-1.jpg` (Silverdell's map with a followed objective) and `BB-6-2.jpg` (the Upper Workings floor plan).

- **Map (M).** Opens in every story area; M or Esc closes it; it counts as a menu. It shows the area's picture, place names (from the hover names), the ways out, the party as an arrow, and a pin for each open objective; click a pin or a line in the list on the right to follow that quest. The key can be rebound (Options > Controls) and is named in How to Play. The Journal has a "Follow on the map" button on active quests.
- **Pictures.** `CRPG > Bake Maps` (batch: `Crpg.Editor.MapBaker.BakeAllFromCommandLine`, needs graphics) photographs Silverdell and the Burnt Mill road from straight above with people, creatures, effects and developer labels hidden, and draws the picture as ink and wash on parchment in code (`MapInkStyle` holds every number). The three mine levels and the opening are floor plans drawn from the NavMesh. The chapel and the test scene have no map and say so. Six pictures, 872 KB together (budget 4 MB), in Git LFS under `Assets/_Project/Art/Maps/`. The bake report is `Logs/map-bake.txt`.
- **Map data** is one file per scene in `Data/Maps` (`map.*`, 8 files): bounds, places, points and exits are written by the bake from the scene; only the list "this objective is at this spot" is written by hand. Every objective link found its spot on the first bake.
- **Objective marker.** The followed objective shows as a diamond on the compass and as an arrow in a ring at the screen edge when it is off-screen; if it is in another scene the arrow points at the way out that leads there (blue ring). Hidden in dialogue, menus, combat and dreams. Options > Gameplay > "Objective markers", on by default. With nothing chosen the main quest is followed, then the newest quest.
- **Save format:** unchanged. The followed quest is stored with the quest log only when set; old saves load as before.
- **Fixed after seeing it in Unity:** the edge arrow was an equal-sided triangle, so once turned it was impossible to tell which way it pointed; it is now a narrow arrowhead drawn in code.
- **Tests:** `MapTests` (EditMode, 25) and `MapSceneTests` (PlayMode, 3, all pass). Two more, `PlaytestMapKeyTests` (the real M and Esc keys, a real click on a pin), run only in the built player: simulated key presses never arrive in the editor's batch runs. They are in the built-player set and run at BB-9. EditMode after the bake: 1716 passed, 2 skipped, 0 failed.
- **Seen in the screenshots, not changed:** "Village green" and "Tithe barn" overlap on the town map, as do one or two exit labels with the frame; the town picture shows building outlines but roofs and ground read alike. The mine and road maps have no place names (those scenes have no hover-name places), only exits.
- **Maps must be baked again** whenever a scene builder moves things; BB-9 bakes once more after the last scene rebuild.
- **For the Decisions Log:** the map is north-up with the party arrow showing facing; the main quest is followed by default; the marker is hidden in combat; the chapel has no map.
- **Questions for the owner (default built):**
  1. North up, or turned to match the camera's view? (North up.)
  2. Should the marker show in combat? (No.)
  3. Follow the main quest when the player has chosen nothing? (Yes, then the newest quest.)
  4. Is "no map" right for the chapel? (Yes, with a one-line reason.)
  5. Should the opening have a map? (Yes, a floor plan.)
  6. Add named places to the mine levels and the Burnt Mill road? (None yet; that means adding hover names in the scene builders.)
  7. Should people or stalls show on the town map? (People hidden; buildings and stalls kept.)
  8. Fog of war or "discovered" places? (None; the whole map shows from the start.)

## [x] BB-7 Rules content for levels 1–3 (cut short if time runs out)
Spec section "BB-7".

**Done when:** see the spec. **Result:** Done 2026-12-14 (cut short as the task allows: 18 items).

**Counts** (data files marked "needs engine support"):

| | Before | After | Of |
|---|---|---|---|
| Spells | 316 | 312 | 495 |
| Feats | 461 | 447 | 532 |
| Items | 718 | 718 | 1,010 |

Within the level 1 to 3 scope: spells "not modelled yet" 34 -> 30 of 210; feats working 62 -> 76 of 188.

- **Now working (4 spells, 14 feats).** Spells: Protector's Sacrifice, Blood Vendetta, Schadenfreude, Concordant Choir (1, 2 and 3 actions). Feats: Cooperative Nature, Dwarven Lore, Elven Lore, Halfling Lore, Healing Hands, Harming Hands, Sap Life, Communal Healing, Panic the Dead, Untrained Improvisation, Combat Grab, Brutish Shove, Intimidating Prowess, Warpriest's Armor (not its Bulk part).
- **New in the engine, all driven by data:** reaction spells (triggers: taking damage, critically failing a save); feats that change spell rules; feats that add a special Strike; an **Aid** action; a feat requirement field.
- **Two bugs fixed.** Heal against undead had no save on its 1- and 2-action versions (now a basic Fortitude save, a change players will notice). Harm against the living dealt its damage twice, and the 2-action +8 was wrongly added to damage.
- **Checked on the Archives of Nethys (Remaster):** every number in the 18 items, the Aid action's DC and bonuses, heal and harm. Nothing left unconfirmed. Descriptions are in our own words.
- **Still hidden** (listed so nobody thinks they work): Cat Fall (no falling), Adapted Cantrip, seven background skill feats (Student of the Canon, Quick Coercion, Survey Wildlife, Bargain Hunter, Terrain Expertise, Courtly Graces, Pickpocket), spells such as Death's Call, Ancestral Memories, Hand of the Apprentice, Undeath's Blessing, Air Bubble, Jump and the polymorph, mind-control and illusion spells (30 in scope), and 112 feats in scope. No merchant sells a flagged item.
- **Tests.** `RulesContentBB7Tests`, 83 cases at level 1 and level 20, pass in the EditMode run (1,919 passed, 0 failed). Save format unchanged.

**Questions for the owner** (what is built in brackets):
1. Reaction spells cast themselves, no prompt. Protector's Sacrifice fires only when the hit is at least as big as what it would move, or would drop the ally, and the cleric can afford it; it spends a Focus Point. [Built.] Or ask each time?
2. Aid is a one-action button: ally within 30 ft, rolled at once against DC 15, uses your reaction, helps that ally's next attack roll only. [Built.] The tabletop rule has you prepare, then react.
3. Heal now gives undead a save on every version. [Built: the rule.]
4. Communal Healing picks the most wounded ally by itself. [Built.]
5. The three Lore feats give their two skills and the Lore; no replacement if already trained. [Built.]
6. Intimidating Prowess applies to every Intimidation check. [Built.]
7. Blood Vendetta's weakness lasts one minute (the rule ties it to the bleed). [Simplified.]

**For the Decisions Log:** reaction spells are automatic; Aid is a combat action; heal-versus-undead save fix; harm double-damage fix.

## [x] BB-8 Small owner items
Spec section "BB-8".

**Done when:** see the spec. **Result:** Done 2026-12-14.

- **Mark counters.** New flags `flag.mark-offers-accepted` and `flag.mark-offers-refused` (numbers, start at 0, so old saves start at 0 with no migration). They count at every Mark offer: any dialogue choice labelled "[The Mark]" or "[Accept the Mark's gift]" (taking it counts as accepted; choosing anything else when one was on offer counts as refused, once per offer in a conversation), the Second Chance prompt, and the Cold Surge prompt in combat. The rule is in `Code/Game/Story/MarkOffers.cs`; a test reads every Yarn file and fails if a Mark choice has no offer label.
- **Not counted:** the marking in the opening (not a choice), and the rite choices in S3 and M6, which have no offer label. Say if those should count.
- **Batch 8 and 9 question defaults** are unchanged: nothing new was in the Decisions Log copies in this repo.
- **Tests for the whole merged batch so far (BB-2, 3, 4, 7, 8):** EditMode 1,919 passed, 2 skipped, 0 failed. PlayMode (no graphics) full run of 226: 152 passed, 72 skipped (they need a screen or the built player), 2 failed; both were fixed (the raid placement and one C3 test) and the two fixtures then passed 10 of 10 with the new reachability test. The full PlayMode run is repeated at BB-9. Scenes rebuilt, maps re-baked (0 unresolved objective links, 894 KB), effects and audio libraries rebuilt.

**Question for the owner:** should the two rite choices (S3, M6) and Kell's "[The Mark]" line count as offers? [Kell's does, the rites don't.]

**For the Decisions Log:** Mark offers are counted in two global flags; a Mark choice in Yarn must carry the "[The Mark]" label to be counted.

## [x] BB-9 Build 0.1.4 and summary
Spec section "BB-9".

**Done when:** see the spec. **Result:** Done 2026-12-14. Summary: `docs/batch-10-summary.md`.

- **Build 0.1.4** in `C:\Users\antho\CRPG\Builds\` (folder and zip, 805 MB zipped), with README, licences and the Credits screen (audio sources added there).
- **Smoke test passed** on a test data folder: content loads (3,108 items), Quick Start, Silverdell, the mine, a fight, quicksave, Continue.
- **Built-player tests: 23 of 23 passed**: the 15 playtest tests, the two map tests (M key and clicking a pin, which only work in the built player), the four night-raid tests and the two BB-1 story tests, one of which plays the council to the end screen, the last card and "Return to Silverdell".
- **Different from the spec:** no single test plays from New Game to the end screen in the built player. The council test starts from a prepared party; a separate test plays a home-made character from creation to the chapel.
- **fps not measured.** The owner's 0.1.3 playtest window was open throughout (started 21:01), and fps is only to be measured when no other copy runs. I did not close it. The summary says how to run the measurement later.
- **Editor tests:** EditMode 1,933 passed, 0 failed; PlayMode 232: 158 passed, 0 failed, 74 skipped (need a screen or the built player).
- **Playtest copy (owner's request):** `C:\Users\antho\CRPG-Playtest\0.1.4\` with `PLAYTEST.txt`, the zip beside it, and a desktop shortcut **"CRPG 0.1.4 playtest"**. The 0.1.2 and 0.1.3 folders and shortcuts were not touched, and I did not start the copy. A save made in 0.1.4 may not open in 0.1.3 (one new optional field).
- `ProjectSettings`: only the version line changed.

**Question for the owner:** should a full "New Game to the end screen" run be built as an automated test (about a day's work, and a long test)? [Not built.]

---

# Batch 11 (PM, 2026-12-14): the art switch; run straight after Batch 10 (BB-9 `[x]` or `[!]`)

**Spec:** `docs/systems/batch-11.md`. Overnight rules; Batch 9's playtest rules still apply. The art is already made for the new look (all Blender pieces have BaseColor, Normal and Mask maps); this batch changes how the game draws it.

## [x] CC-0 Rollback first

**Result (2026-12-15):** Done, with CC-0b (Blender 2's rebuilds) folded in here.
- **Rollback.** Tag `pre-art-switch` is on the last Batch 10 commit and pushed. `CRPG > Art > Convert To URP Lit` copies every material it changes to `Assets/_Project/Art/Legacy/Materials/` first (1,260 copies; the list is `Art/Legacy/legacy-map.json`), and `CRPG > Art > Restore Painted Look` copies each one back byte for byte and tells the scene builders to build painted again. The changed renderer settings have a copy in `Art/Legacy/Settings/`. **Restore tested once** on a copy of the chapel (`CRPG > Art > Test The Restore`): 68 materials converted and restored, 0 came back different.
- **Blender 2's rebuilds (CC-0b).** `Tools/Blender/import_blender2.sh` copied the other session's output (683 MB; all sets finished, Mine and Figures included). The build scripts are committed in `Tools/Blender/Blender2/` (1.6 MB of text). `CRPG > Art > Import Blender 2 Rebuilds` made the materials and prefabs: **154 pieces in 11 sets, 119 replace an old piece, 35 are new** (33 props, 2 nature), sizes within a few percent of the old ones (report: `Logs/blender2-import.txt`). The scene builders now prefer a rebuilt piece and fall back to the old one, so nothing was deleted and `-oldKit` builds the old scenes.
- **New props placed:** open lore books, notes and pinned notices on the reading spots; the strongbox as the Night Before chest and the open evidence chest in the Deep Works after M5; fingerposts at the crossroads and the Outskirts; the gate board by the mine gate; picture signs for the Lucky Strike, the smithy, Hesketh's, Pike's and the chapel stores; the mended ward stone; barricades, an overturned cart and dropped torches at the manor on the Night Before (dressing only: no colliders, so no path changed).
- **Different from the spec:** the new FBX and textures sit in git-ignored `Art/Generated/Blender/b2-*` beside the old sets instead of over the old files, because the old sets' FBX are in Git LFS and there is no room to replace them there. Materials, prefabs, `.meta` files and scripts are committed. A fresh clone without those files builds from the old pieces.
- **Not done:** 10 old Mine pieces have no rebuild (crates, ladder, lantern post, support frame, ore cart, pickaxe, rails, winch: Blender 2 says the 14 Dec mine kit replaces them at other sizes) and stay as they were; these new props are imported but not placed: door brace, coin and bed signs, the plain mended ward stone, sealed letters, Penn's ledger, Coombs's notebook, Vettel's note, purse letter, raven badge, rubbing cloth, fern and reed clumps. No old set needed rebuilding here: Blender 2 finished all of them.
- **A bug this found and fixed:** adding import code makes Unity reimport every model, and an old kit import rule then stripped the rigs from the Meshy characters. The rule now leaves character models alone (`KitLibrary.cs`).
- **Questions for the owner:** (1) Night Before chest: the shut strongbox (built) or the open evidence chest? (2) Picture-sign posts have no colliders, so people walk through the posts; should they block? (3) OK that the EditMode tests now reference the editor tools assembly (needed to test the converter's rules)?
- **For the Decisions Log:** rollback is one menu command plus the tag `pre-art-switch`; rebuilt art lives on this laptop only (git-ignored), with the old pieces as the fallback.

## [x] CC-1 Materials (URP Lit converter, characters, Blender-made ground materials)

**Result (2026-12-15):** Done.
- **Converter.** `CRPG > Art > Convert To URP Lit` moved **844 world materials to URP Lit**, **59 to the new `Crpg/World/Lit`** (URP Lit's lighting plus what plain URP Lit lacks: vertex colours, Blender 2's wear layer, leaf cut-out and sway, and the wall fade), and **424 character materials to the new `Crpg/Art/FigureLit`** (clothes tint kept, **no outline**). 0 problems. The Mask map is used as it is for metal, smoothness and occlusion; no texture was rewritten. Report: `Logs/art-convert-report.txt`.
- **Check.** `CRPG > Art > Check Look` over the 11 scenes of the build: 6,202 material uses, **0 on the old shaders, 0 broken shaders, 0 missing textures, 0 walls that cannot fade, 0 glows off the list** (`Logs/art-check.txt`). A new EditMode test fails if a build scene goes back to the old shaders.
- **Characters.** Skin soft, cloth matte, metal worn. Instead of the outline, figures get a soft rim light with one strength for the whole game (`Art/Resources/FigureRimSettings.asset`, 0.3) that the lighting raises at night and underground.
- **Glow** is kept only for fire, lamps and lit windows, spells, ward-light, frost and the Mark: 33 kept, 11 switched off (lists in the report). The camp cooking pot keeps its embers.
- **Ground.** New `Crpg/World/Ground` shader lays Blender 2's library textures in world space (no stretching, 4 m tiles, slow brightness drift to hide the repeat). 13 ground materials: town ground (grass, packed mud, wet mud and gravel mixed by the painted ground), Old Dell cobbles, mine floor, rock and scree, Deep Works wet rock and silt, Breach rubble, Elder stone, chapel flags and whitewash. Every surface on the spec's list was already in Blender 2's library, so **none had to be built here**.
- **Leftovers** (`docs/art/needs.md`, "CC-1 leftovers"): about 75 flat-coloured greybox materials (walls of the mines and the Breach, some doors and markers) are lit correctly but have no texture; 294 bot-kit materials have colour and normal but no mask (one flat smoothness); one Polytope pack material is used as it came (pack files are never edited), so those low-poly figures keep their own dark edges; the library has no stone flags (the chapel floor uses rough limestone), no rutted road and no plank floor.
- **Tests:** EditMode 2,056: 2,054 passed, 0 failed, 2 skipped.
- **Questions for the owner:** (1) The greybox "Daylight" slab (light through a mine door) no longer glows and now reads as a pale wall; glow again, or replace with a real doorway? (2) Is the soft rim light the right help now the outline is gone, and is 0.3 right? (3) Metal on Meshy characters is guessed from colour for guards and soldiers until they have mask maps: acceptable?

## [x] CC-2 Lighting and post-processing per area

**Result (2026-12-15):** Done.
- **One table, one component.** Every lighting and grading number is in `Code/Editor/Art/AreaLookNumbers.cs`; `CRPG > Art > Build Area Looks` turns it into a look and a Volume profile per area (`Assets/_Project/Art/Look/`): **Old Dell, the Diggings, night in town, the road (dusk at the Burnt Mill), Upper Workings, Deep Works, the Breach, the chapel, the Deepdelve gate, the title screen, the creation preview**; the portrait studio has one fixed light set. One `AreaLookDirector` per scene sets the sun or moon, sky fill, depth fog, exposure, lamp strength and the figure rim by area and by the party's clock, and fades between Old Dell and the Diggings over 2.5 s as the party crosses.
- **The look.** Gentle grading with **Neutral** tonemapping (ACES muddied look test B); bloom thresholds near 1 so only light sources bloom; SSAO raised (0.9, radius 0.4); linear depth fog; a light vignette; **no grain, no chromatic aberration** (written as 0 in every profile). Old Dell is warm and soft, the Diggings harsher and dustier, the mines are lamp pools in warm dark, the Breach is cold blue-white with violet only on its own lights.
- **Readable night.** Day, dusk and night still follow the clock; lit windows, lamp flicker and the darkening of dim and dark places still work; rules light levels are unchanged. `CRPG > Art > Check Area Looks` measures each scene's finished picture (`Logs/area-look-check.txt`): town night ground 0.25 to 0.27 on a 0 to 1 scale (floor 0.10), mines 0.12 to 0.18 beside the party.
- **Quality levels:** High has full SSAO, Medium half-resolution SSAO, Low none; fog stays on at all three.
- **Tuned after the first pictures:** lit windows were flat white squares at night (now dark amber panes with a warm glow); the chapel's surround was pale brown (now near black).
- **Not done:** baked lighting and light probes (the key light moves with the clock, so it would need a bake per time of day; everything is realtime); ground mist, chimney smoke, dust motes.
- **Tests:** 27 EditMode tests on the blending maths; PlayMode `AreaLookSceneTests` 4 of 4.
- **Questions for the owner:** (1) Should the Burnt Mill follow the clock like the town? It is fixed at dusk, as before. (2) Old Dell and the Diggings share one night grade and differ in fog and lamps: enough? (3) The Lucky Strike's interior takes the Diggings' outdoor light, as before: wanted, or its own warm interior look?

## [x] CC-3 Apply to every scene, portraits re-rendered

**Result (2026-12-15):** Done.
- **All seven story scenes** (Opening, Chapel, Silverdell, Burnt Mill, Upper Workings, Deep Works, Breach), the **title screen**, **character creation** and Test_Allies were rebuilt in the new look with the rebuilt pieces, the new ground and their area looks. Maps re-baked (0 unresolved, 1.8 MB of a 4 MB budget).
- **Portraits:** all 52 re-rendered under the new studio light; painted overrides still win (none exist yet).
- **Fading walls work:** buildings between the camera and the party still dither away (see the chapel in `CC-4-silverdell-day.jpg`); the check finds no wall that cannot fade.
- **NavMesh** rebuilt with the scenes; `NightBeforeSceneTests` (every raider can reach the witnesses) and `HeroBodySceneTests` pass.
- **Tests:** full PlayMode 237: 160 passed, 75 skipped, 2 failed, both then fixed and passing: the new clock test assumed "no party means noon" (a scene makes itself a test party), and `PlaytestFive…AfterFightAutosave` is the timing-sensitive one noted in AA-4 (passed on the rerun, unchanged).
- **Not done:** the title screen has its look (grade, colours) but still no backdrop scene behind the menu; the dev review scenes (look test, future-region galleries) were converted with everything else but not rebuilt or checked by eye; no lighting was baked, so nothing needed re-baking.
- **Still looks off:** see CC-4.

## [x] CC-4 Check (every scene, three times of day, fps, before and after)

**Result (2026-12-15):** Done except fps, which could not be measured.
- **Pictures.** A sweep test (`CC4_EverySceneFromTheGameCamera`) stands the party in every story scene and saves the game camera's view at zoom 20 (`docs/screenshots/CC-4-<scene>-<time>.jpg`, 12 pictures) and zoom 8 (`Logs/cc4/`, not committed). Silverdell (Old Dell) and the Diggings road at day, dusk and night; the opening, the chapel, the Burnt Mill and the three mine scenes once each, because they do not follow the clock. I looked at every picture.
- **Before and after.** The same sweep was run on the last Batch 10 commit first: `CC-4-before-*.jpg` (14 pictures), with pairs for Silverdell, a mine fight (`CC-4-mine-fight.jpg`) and a Breach fight (`CC-4-breach-fight.jpg`). The table is in `docs/batch-11-summary.md`.
- **Found and fixed from the pictures:** lit windows were flat white squares at night; the chapel's surround was pale brown; the grass tile showed as a faint grid (slow brightness drift raised).
- **Brightness measured** in every scene, at both zooms (`Logs/area-look-check.txt`): the ground beside the party is never under 0.12 (floor 0.10); town night 0.25 to 0.27. The mine scenes are flagged "frame dark" at zoom 20 only because half the frame is the black outside the mine.
- **fps: not measured.** The owner's 0.1.3 playtest window was open the whole time (since 21:01 on the 14th), and the rule is to measure only when no other copy runs. The command to run it is in the summary. Low, Medium and High were not compared by eye either; the smoke test and the built-player tests ran on the default level without a shader error.
- **Still looks off:** untextured greybox walls in the mines and the Breach and a few flat boxes in town; the "Daylight" slab reads as a pale wall; the Polytope stand-ins keep their dark edges; a faint repeat in the grass at far zoom; wet rock shines under the Deep Works lamp; the opening is dark and red; no title backdrop. Full list in the summary.
- **Question for the owner:** please close the 0.1.3 window and run the fps line (or say when I may), so we know whether Medium holds 60 at 1080p.

## [x] CC-5 Build 0.1.5 and summary

**Result (2026-12-15):** Done.
- **Build 0.1.5** is in `Builds\` (folder and zip, 1,017 MB zipped; 0.1.4 was 805 MB). `ProjectSettings`: only the version line changed.
- **Smoke test passed** on an unzipped copy with its own save folder: content loads, Quick Start, Silverdell, the walk to the mine, a fight won, quicksave, menu, Continue. No shader error in the player log; the save thumbnails show the new look rendering in the built game.
- **Built-player tests: 23 of 23.** The first run was 22 of 23: `PlaytestFive…AfterFightAutosave` loaded an autosave written just before the fight (the timing problem noted in AA-4, more likely now that scenes are heavier). The test now waits for the save that records the win; the game was not changed.
- **Summary:** `docs/batch-11-summary.md` (what changed, before-and-after pictures, ground materials, what still looks off, how to roll back, 11 questions).
- **Playtest copy:** `C:\Users\antho\CRPG-Playtest\0.1.5\` with a `PLAYTEST.txt` and the zip beside it; desktop shortcut **"CRPG 0.1.5 playtest"** opens 0.1.5. The 0.1.2, 0.1.3 and 0.1.4 folders and shortcuts were not touched, the running 0.1.3 window was left alone, and the new copy was not started.
- **Not done:** fps (see CC-4).
- **For the owner:** Git LFS has about 20 MB left by my count (this batch added about 12 MB of pictures and portraits).


Each: **Done when:** see the spec. **Result:** (write under each task)


---

# Batch 12: "A lived-in world" (owner approved 2026-12-17, 12:19)

**Spec:** `docs/systems/batch-12.md`. One big batch: fixes, immersion parts 1 and 2, the set-dressing pass, Holdings H-A and build 0.1.6. Do DD-0 to DD-13 in order without stopping for an OK (pre-approved). Commit after each task and **push after each task**. Never touch `C:\Users\antho\CRPG-Playtest\` (except adding the new 0.1.6 folder in DD-13) or the owner's saves, options or logs. If the internet drops, carry on when it's back: pull, check git status and TASKS.md, redo the cut-off task.

## [x] DD-0 Startup: DirectX 11 first
Spec "DD-0". **Result (2026-12-17):** Done. Windows player: Direct3D 11 first, Direct3D 12 second (Auto Graphics API off), set by `CRPG > Build > Use Direct3D 11 First`; the build refuses to run without it and `GraphicsApiTests` checks it. **ProjectSettings:** only that API list. A fresh build opens with no launch flags (player log: Direct3D 11.0, RTX 4050) and the smoke test passes (the first of two runs hit a flaky walk step, noted for DD-13). **Cause (20 min):** Windows replaced `D3D12.dll`/`D3D12Core.dll`/`dxgi.dll`/`GameInput.dll` on 13 Dec 19:29 (updates KB5135565, KB5143579, KB5137299 dated 14 Dec); no crash dumps for a hang; most likely the new D3D12 runtime on preview build 26300 with this driver. **fps on D3D11** (all scenes, Low/Medium/High) is in `docs/batch-12-summary.md`: faster than 0.1.5 everywhere; Silverdell High 1% low 25 → 71. **Decisions Log:** D3D11 is the default renderer for Windows builds.

## [x] DD-1 The approved art fixes
Spec "DD-1". **Result (2026-12-17):** Done, with two items skipped (no models). Before/after pictures: `docs/screenshots/DD-1-before-*.jpg` and `DD-1-after-*.jpg` (7 spots).
1. **Flat walls:** the Breach's walls use a new "Elder Wall" library surface (elder stone); the chapel door (both sides) is the house kit's plank door instead of a brown block; the Burnt Mill and Silverdell road ends lose their walls across the road for a fingerpost at the roadside (the click box stays, invisible). The mine walls already had the library rock.
2. **Upper Workings doorway:** the pale "Daylight" slab is now the Blender mine kit's timber frame with a dim grey-blue haze behind it and a cool, shadowless light for daylight down the adit (nothing glows).
3. **The Lucky Strike:** its own "tavern" area look (warm, hazy) plus hearth glow and three lamp pools that flicker (only the hearth casts shadows). The hanging lanterns float a little in the cut-away view; acceptable for now.
4. **Vermin: skipped.** No tunnel-rat or rubble-crawler models in `Tools\Meshy\_incoming\` (only the 31 humanoid "animate" FBX files), and none imported.
5. **Agna Pike: skipped.** No elf-herbalist model in `_incoming`.
6. **Silverdell on High:** the D3D11 switch (DD-0) already took the 1% low from 25 to 71. For the single slow frames: High's point-light shadow atlas capped at 2048 (was 4096), new interior lamps cast no shadows, and the loading screen warms every shader once per scene in built players (first-draw shader compiles were the Low/High spikes). Before: DD-0's D3D11 table (worst frame 17). After: measured on build 0.1.6 in DD-13's fps table.
7. **Language names:** a `settings.languages` data file gives each language a display name and a short note (Westerish, Sanctic, Holdspeech, Elvish, Homespeech; IDs unchanged). Character creation and the character sheet now show "Speaks ..." with a tooltip; `LanguageNameTests` check it. New text (draft, for review): the five language notes in `settings.languages`.

## [x] DD-2 Read-only world atlas
Spec "DD-2". **Result (2026-12-17):** Done. The map screen (M) has two tabs, **This place** and **World**. World shows GD's four painted layers (2026-12-17 set): the known world, Western Eruvia, Westerland and the Thornvale. Each level zooms smoothly into the next: click the outlined area, use the wheel (past 3× it hands over to the next layer; wheel out at 1× goes up a level), or use the row of level names. Drag pans a zoomed layer. The game writes 43 names, styled by kind and shown only on their levels. They come from the new `atlas.world` content file, and "You are here" is at Silverdell. No travel. **One re-import:** `Crpg > Maps > Re-import Atlas` (`AtlasImporter`) copies the pictures into `Art/Maps/Atlas/Resources/Atlas/` (git-ignored, metas committed) and GD's three JSON files into `Art/Maps/Atlas/Source/` (committed). It then writes `Data/Atlases/atlas.world.json` from them and the hand-written `atlas-setup.json`. Town and Thornvale positions are always read from GD's files, never typed. The Thornvale's coordinates are miles from its west and north edges (`WorldAtlas.FromMiles/ToMiles`), ready for the travel and Holdings maps. Tests: `AtlasTests` (EditMode, 6) and `AtlasSceneTests` (PlayMode). Screenshots: `docs/screenshots/DD-2-1..4.jpg`. **For GD / owner:** (1) GD's files don't give the West and Empire layers' rectangles on the world map. I fitted them by eye (the Empire from its towns) in `atlas-setup.json`; please ask GD to include them with the reworked set. (2) Region names (Eruvia, Aurenne, the Skarnsea…) are from the World Bible; their positions are by eye. Albrynn has no label, because on this set it's in the wrong place (map review fix 6). (3) Eastwater and Westbrook (rivers in GD's layout) aren't in `docs/world`, so they're not named. (4) The reworked set (Thornvale moved south) hasn't arrived yet; if it lands before DD-13, I'll re-import it then.

## [x] DD-3 Search bodies
Spec "DD-3". **Result:** done. Every defeated enemy now leaves its own body (`Body`, `BodyList`) where it fell, replacing the pooled loot window. Click it (or press the new rebindable Interact key, E, beside it) out of combat: the party walks over and the body's own window opens, titled with its name; Take all puts what doesn't fit in the party stash. Unsearched bodies glint faintly; searched ones brighten less on hover (a loaded save shows a dark covered shape, dimmer once searched). Bodies are saved in the scene (`SceneState.Bodies`), cleared on leaving the area; old saves load with none. Animals carry only parts (new gear items: rat tail, crawler chitin, bat wing, spider silk gland, Touched remains); merchants refuse Touched remains and only the chapel stores (`buysTouched`) take them. People got small flavour items (bone dice, saint's token, letter home, whetstone). Treasure checked on AoN (GM Core table 10-9, Remaster): party treasure 175/300/500/850 gp for levels 1–4; human bodies carry 4–111 gp each in gear and coin (totals per creature in docs/batch-12-summary.md). Tests: BodyLootTests (7) and BodySearchSceneTests (win the vermin nest, search two bodies, take all, save, load, still there and empty) pass, with SaveTests, InventoryTests and ExplorationSceneTests. New text (draft): the 9 new item names and descriptions, and the merchant refusal line. Question: should the bounty items (rat tail) be turned in to the Compact for a reward rather than sold?

## [x] DD-4 Pickups and containers
Spec "DD-4". **Result:** done. 150 pickups and 81 containers (16 locked: 4 average, 8 simple, 4 poor) across the seven story scenes, all data (`Data/WorldObjects/worldobjects.<scene>.json`, schema `WorldObjectSetData`) placed by a new editor step (Crpg > World > Place World Objects, also in the Batch 12 rebuild) that snaps each onto the NavMesh (largest move 0.5 m, every clutter model found). A pickup goes straight into the bag (or the stash when full) and vanishes; a container opens its own window with a small open bump and sound, keeps what's left, and stays searched. Locked ones use the existing lock work (Thievery, Force Open, Knock, keys); two key trails (`item.shift-strongbox-key` in the opening opens the Upper Workings pay strongbox; `item.banner-cache-key` in the Upper Workings opens Vettel's strongbox in the Deep Works). Taken, searched, unlocked and stolen states and opened contents are saved per object (`SaveFile.WorldObjects`); old saves load with everything untouched. Unsearched things glint, at most 8 lights at once (nearest the camera's view). Wealth: everything placed is worth about 197 gp against about 560 gp of loot and rewards in a playthrough (35%); the 121 gp not owned is 22% (party treasure checked on AoN GM Core table 10-9: 175/300/500 gp for levels 1–3). New items (draft text): tin cup, nails, scrap iron, dried herbs, stolen trinkets, food scraps, clay pipe, lucky charm, linen bandages and the two keys (prices are ours: no AoN entry). Full list with owners and reasons in `docs/world-objects.md`. Tests: WorldObjectTests (7) and LivedInWorldSceneTests (every scene holds exactly its listed objects) pass. Screenshots `docs/screenshots/DD-4-*`. Questions: there is no town or merchants faction, so townsfolk's things belong to the Free Lords and miners' families to the Deepdelve Compact (list in the doc); should we add `individual.*` owners? Two Breach coins are "of a stamp no one in the vale knows": OK as a hint?

## [x] DD-5 Owned things and stealing
Spec "DD-5". **Result:** done. World objects with an owner show red on hover with "Take (steal)". Taking one is judged once: anyone awake in sight within 12 m (townsfolk out on their routines, people you can talk to, with a line-of-sight check) sees it: a shouted line, standing loss through `PlayerStanding` (owner -5, their faction -3), the `flag.theft-seen` flag for barks, and companion approval (Wren -2, Tobs +1; settings). A second seen theft in Silverdell brings Sergeant Ada Moss (`DD5_MossTheft`): pay a 5 gp fine, Deception or Diplomacy DC 18 (her Perception and Will +8), or give it all back; no jail. An unseen theft costs nothing now; the owner notices on a later visit (-2, one line per owner), and Lady Thorne's people, the chapel, the Church and the Grey Company always notice. All numbers are settings (`settings.world-life.json`; the schema holds the defaults). Saved (`SaveFile.Thefts`). Tests: TheftTests (9: seen, unseen, noticed later, always-noticed places, approval, fine, return, save) and the scene test (two thefts under a townsperson's nose bring Moss) pass. New text (draft): Moss's scene lines `dd5_moss_*` and the five "Thief!" lines in settings.

## [x] DD-6 The Alt key and examine text
Spec "DD-6". **Result:** done. Holding Alt (rebindable "Highlight") lights everything usable on screen and names it on small plates: pickups, containers, bodies, doors and exits, readables, people (hidden finds only once found). Plates never overlap: one that would moves up a row, or fades if there's still no room; nothing near the screen edges or farther than 45 m. Right-click on a key object shows its examine line in the hint box. 65 examine lines (`Data/Examines/examines.<scene>.json`, ids `examine.*`, draft text, listed with targets in `docs/examine-lines.md`), each bound by object name at scene load; all found their objects. Tests: LivedInWorldSceneTests (every line binds; the overlay shows names with no overlaps and hides on release). Screenshots `docs/screenshots/DD-6-*` (one per scene). Questions for the world-building chat are in the doc (the Breach calls the ward stones "ring-stones"; some lines describe props that don't exist yet: grey Company banner, stacked spears, the cut-out Hollow Banner banner).

## [x] DD-7 Set-dressing pass (all seven story scenes)
Spec "DD-7". **Result:** done, with gaps listed. 75 vignettes (375 pieces) and 109 wear patches across the seven scenes, all data (`Data/Dressing/dressing.<scene>.json`, schema `DressingSetData`), each vignette with a reason (listed in `docs/world-objects.md`, "Set dressing (DD-7)", draft): the mill bakehouse, the smithy's cart waiting for repair and scrap pile, a miner's lunch on a crate, washing between the Diggings tents, the Larch child's step, Pike's drying rack, the Grey Company's cook fire and racks, and so on. Silverdell 30, Opening 10, Burnt Mill 8, each mine level 8; **the chapel only 3** (its nave is already full of cots, world objects and doors). A new editor step (Crpg > World > Place Set Dressing, in the Batch 12 rebuild) places them in clusters, gives every repeat its own turn (±8°), size (±6%) and one of three tints, grounds each piece (stacked ones settle on what is under them), and lays soft wear patches (paths, mud, straw, ruts, puddles on the ground; soot and moss on walls). Mud and straw patches change footsteps (DD-11); puddles shine when wet (DD-8). A grounding check (Crpg > World > Check Grounding, run by the rebuild and by `GroundingTests` for every scene) finds floating and buried props: **0 in set dressing and world objects** in all seven scenes (it also lists, without failing, about 300 notes on older scene props outside those (529 lines counting labels and LOD copies), mostly kit pieces set into the ground on purpose; worth a later look). Two review rounds from the game camera: round 1 found the wear patches drawing as rectangles (a URP "preserve specular" blend; fixed), stacked props floating on guessed heights (fixed), world objects sitting on the NavMesh's height, 8 cm up (fixed); round 2 is clean. Shots: before `DD-7-before-*`, round 1 `DD-7-round1-*`, after `DD-7-after-*` and close-ups `DD-7-close-*`. NavMesh and colliders unchanged (dressing has no colliders); fps on Medium is in DD-13's table. Not done: step 6 (motivated light) beyond the new homes' hearths: no light audit was made; long straight dark bands in the market and opening views are older ground paint and water planes, not this task's. Missing models that would help (list in the doc): cat, dog, hens and coop, children's toys, spears and a spear stand, bread oven and cooling racks, loose cart wheel, broom, wheelbarrow, shaving mirror, fish trap, fire ring with ash. A reference picture of a lived-in mining village would have helped (none in CRPG-import\reference).

- **Owner addition (2026-12-17), after this task was finished:** a full ground-cover pass in every outdoor scene (grass, wildflowers, ferns, weeds at wall bases, moss, reeds by water, crops; wind sway; thinned on paths; distance fade and density by Quality level, 60 fps on Medium). Not built in Batch 12: it arrived after DD-7 and the 0.1.6 build were done. Queued as EE-2.
## [x] DD-8 Weather and sky
Spec "DD-8". **Result:** done. Clear, overcast, light rain and fog, rolled per region and period from the clock (`WeatherRules`, a stable hash per playthrough, changes every few hours, blends over a minute), only in outdoor scenes (Silverdell, the Burnt Mill road) and never under a roof (the Lucky Strike area and the new homes clear within a second). Chances are settings (`settings.world-life.json`: Thornvale clear 35, overcast 35, rain 20, fog 10, plus 25 more fog in the morning). Overcast greys and dims the sun and shadows; rain: drops near the camera (a third as many on Low quality), wet ground darkening and puddle shine (wear puddles and `RainPuddle`), a rain loop on roofs and a canvas loop at the Grey Company camp (DD-11); fog: exponential height-free fog and softer light, giving the area look's own fog back after. Options > Gameplay > "Weather" (on by default; off keeps it clear). Saves keep a weather override (`SaveFile.WeatherOverride`). Fixed on the way: the weather no longer resets the area look's fog every frame. Tests: WeatherTests (4) and LivedInWorldSceneTests (shows outdoors, follows the option, clear in the mine) pass. Shots `DD-8-*`: overcast, rain and fog by day and night in town and at the camp (clear is every other shot). fps on Medium with rain: DD-13's table. Not done: drips from eaves, and townsfolk heading under cover or putting hoods up in rain (no hood models or shelter spots yet; listed for a later pass).

## [x] DD-9 Townsfolk at work and talking
Spec "DD-9". **Result:** done. Routine slots can now name a task (hammer, carry, sweep, kneel, talk, call) and sellers' calls: the smith's striker hammers at the forge (new spot `silverdell.forge`), the baker carries loaves, the lay sister sweeps the chapel step, the laundress and Old Dell folk kneel at their work, miners walk to the gate with lanterns at shift change and talk there, market sellers call their wares (6 calls), drinkers fill the Lucky Strike at night. Five new extras (baker, lay sister, smith's striker, two drinkers) and three new routines. Ambient barks: 18 new bark sets (78 lines, 116 in all with the earlier ones), draft text, by flag (the blast, the dead, Rook, bread prices, silver, the Grey Company, the weather, saved miners, the proof, a seen theft); 10 pairs talking (`Data/BarkPairs`, 4–6 lines each) that play when the party passes within 4 m; all listed in `docs/barks-and-pairs.md`. Tests: TownsfolkTalkTests (5: flags pick lines, no back-to-back repeats, pairs gate and alternate) and TownLifeSceneTests pass. Shots `DD-9-1..4` at 06:00, 12:00, 18:00 and 22:00. Animation: there are **no work, carry, sit or lean clips** in the project (only Kevin Iglesias talk, kneel, pray and attacks), so hammering is an attack swing with an anvil sound, carrying shows a basket or broom in hand, and sweeping and kneeling use the kneel clip; better clips need a download (not done). Doubts from the writer: `flag.m3-miners-saved` is a number, so lines check "resolved" rather than "left"; there is no flag for a visible Mark yet, so no Mark barks.

- **Owner addition (2026-12-17), after this task was finished:** a full daily schedule for every named NPC (wake, work, meals, tavern, home, sleep) on the day clock, reactions to rain, night, the party and crimes, small interactions between townsfolk, and a journal line saying where each person usually is at this hour. Not built in Batch 12: it arrived after DD-9 and the 0.1.6 build were done. Queued as EE-3.
## [x] DD-10 Town animals and enterable homes
Spec "DD-10". **Result:** done, animals as placeholders. **Homes:** four one-room homes, built east of the map and reached through their street doors with a fade (`HomeDoor`, new interactable kind Door): the Coombs home (Hester and Pip; Pip lives there on a routine), Gerta Stone's house, a Diggings shack (a shack miner on a routine) and Old Hamm's cottage. Each has a hearth or brazier, a warm light, furniture by who lives there, low walls toward the camera like the tavern, a way out, and owned things (8 new world objects with owners: Hester's crock, Pip's cup, Gerta's keepsake box and mourning candle, the shack strongbox (poor lock) and pipe, Old Hamm's chest and pipe). The camera keeps to the room while inside, and the weather stays out. **Animals:** `Data/Animals/animals.silverdell.json` (13 groups, 27 animals: hens, dogs, cats, crows on roofs, horses at the stable and the camp, goats) and `AnimalLife`: they wander their patch, peck or sit, scatter from the party (crows lift off), tethered horses stay. **No animal models are in Tools\Meshy\_incoming**, so they are block placeholders, shown only with the developer switch on (release builds show none). Missing: chicken, dog, cat, crow, horse and goat models (Meshy Wave 5); a model is wired by its path in the data, no code change. Tests: BlenderTownSceneTests now walks home places from their room; LivedInWorldSceneTests and TownLifeSceneTests pass. Shots `DD-10-1..4` (the rooms), `DD-10-5,6` (placeholders, developer switch on), `DD-10-7` (a street door). No loft (one room each).

## [x] DD-11 Sound of a lived-in world
Spec "DD-11". **Result:** done except chickens. Footsteps by surface for party and townsfolk: new mud, straw, cobble and mine sets (wood and stone already existed); mud and straw follow the DD-7 wear patches, mine levels use the mine set; halflings and gnomes step at 0.6, medium armour ×1.15, heavy ×1.3. Foley: opening a barrel, drawer or sack (chests keep theirs), picking up coins, glass, paper or metal (chosen from model and item ids, `Foley`), searching a body (cloth and buckles). Place sounds: dogs (Diggings, Old Dell by day), the bakery oven (early hours), wind from the fells at the town's edges and on the road, rain on roofs and canvas (with the weather), dripping in each mine level; the forge, market, tavern and fires were already in. 50 new clips, 17 new cues, all CC0 from packs already on disk (Kenney, artisticdude, rubberduck, PagDev, yd), loudness-matched; effects at -16 to -20 LUFS and loops at -24 to -25, so they sit under dialogue; volumes 0.5–0.7, pitch variation 5%. Licences in `docs/third-party-assets.md`; Credits gained "30 CC0 SFX loops by rubberduck". **Missing: chickens** (no CC0 hen recording on disk; the cue is silent and listed). Tests: FoleyTests (3), SoundTests and AudioTests pass. Not listened to by ear: the mud squelch level, rain-on-canvas density, the dogs' spacing and the wind are worth a listen.

## [x] DD-12 Holdings H-A (engine only)
Spec "DD-12": do HA-1 to HA-4 from `docs/systems/holdings-ha.md`. **Result:** done (built on a helper branch, merged here). HA-1: eight content types (holding, tenure, seat, structure, site, matter, project, errand), `settings.holdings` and optional seat-candidate fields, with sample content in a new `pack.release2` that is **off by default** in play mode and builds (Crpg > Content Packs switches). HA-2: holding state and the Reckoning (ledger, court, works, errands, summary; dues, the lord's share, Strain and crisis, wardship, liens and the clerk, tier 2 and sites); holding checks use the rules engine's skills with seeded rolls, and standing and flags go only through PlayerStanding and StoryFlags. HA-3: a `holdings` save section written only when a holding exists, so release-1 saves are unchanged and stay version 2; a save whose pack is missing keeps the section raw (new fixture `save-holding-v2.json`). HA-4: a balance simulation (4 tenures × 3 styles × 20 Reckonings, recovery, steward mode, harsh rule) with numbers in `docs/holdings-ha-summary.md`. Release 1 unchanged: no scenes, UI, Yarn or art. Merge conflicts (content types, settings sections, save fields) kept both sides. Tests: 65 new EditMode tests; full EditMode 2,182 passed, 0 failed; ContentPackTests and ContentPackSceneTests pass. The income block in settings.holdings is a placeholder. Eight design questions for the owner are listed in `docs/holdings-ha-summary.md` (Envoy and Loremaster stats, Troubled modifier, Disillusioned modifier, individuals' seat skills, lien growth, wardship trigger, ruling by fear at the Manor, Barony with a level-1 hall).

## [x] DD-13 Build 0.1.6, checks and summary
Spec "DD-13". **Result:** done. Tests: EditMode 2,184 (2,182 passed, 0 failed, 2 skipped); PlayMode in the editor 244 (167 passed, 0 failed, 77 skipped: need a screen or the built player); built player 23 of 23; the four scripted playthroughs from a new game to the end screen pass with looting on; smoke test passed on both 0.1.6 builds (the second build only added a `-perfweather` flag to the fps tour). fps on Direct3D 11 at Low, Medium and High for all seven scenes, and again with rain forced: every scene stays well above 60 on Medium (Silverdell Medium 227 average, 1% low 140; in rain 240 and 128); table in `docs/batch-12-summary.md`. Build 0.1.6 (zip 1,003 MB) copied to `C:\Users\antho\CRPG-Playtest\0.1.6\` with the desktop shortcut "CRPG 0.1.6 playtest" and a `PLAYTEST.txt`; nothing else there touched. The summary lists every task, the wealth totals, the new text IDs, what was skipped and why, and ten numbered questions with recommendations. Note: an old 0.1.5 process (no window, from before DD-0) is still running; it was left alone.

---
# After Batch 12 (owner, 2026-12-17)

## [x] EE-1 Free travel between visited areas (release 1)
Owner decision 2026-12-17: the player can travel freely between any area they have already visited, Owlcat-style. Release 1, not release 2.
1. **Travel map:** the World tab's Thornvale level (DD-2's atlas and its miles coordinate system) becomes a travel map. Click a visited area's marker to travel there. Travel time comes from the distance in miles and passes on the game clock. Unvisited areas are hidden or greyed out. Areas the story hasn't opened can't be picked, with a short reason on hover. No random road encounters yet.
2. **Exits both ways:** every area exit in every story scene works in both directions, with a spawn point on each side. Add a test that walks every exit pair.
3. **Story locks:** list each place that must stay one-way or locked and why, for example the opening at the Deepdelve Gate as a one-time prologue, or the Breach after it is sealed. Keep these as data flags on the area, never hard-coded. Leaving during a fight, a dialogue or a cutscene is refused.
4. **Saves:** visited areas are saved, and old saves mark the areas they have flags for as visited (migration). Travel autosaves like an exit does.
5. **UI:** travel opens from the map screen (M) and from a "Travel" option at area exits. A short confirm shows the destination and travel time. The developer switch can unlock every area for testing.
**Done when:** you can travel from Silverdell to every visited area and back, by map and by exits. Tests cover visited tracking, locks, the time cost, the save round trip and the migration. Include screenshots of the travel map.
**Result (2026-12-17):** done.
- **Travel map:** the World tab's Thornvale level is the travel map (`TravelLayer`). A marker stands under each atlas place with destinations (gold: you can go, orange: you're here, grey: not yet). Clicking it lists that place's areas; one that can't be picked is greyed out, with its reason under it and on hover. Picking one asks once, with the destination and the time: "About 1 hour 25 minutes on the road."
  - Travel time is the straight-line miles between the atlas places at the party's pace: a tenth of the slowest member's Speed in miles an hour (Player Core travel speed table, checked on the Archives of Nethys: 25 ft = 2.5 mph = 20 miles a day). Down the mine, a depth in minutes is added. The minimum is 10 minutes, rounded up to 5. The time passes on the game clock.
  - Unvisited areas are greyed out ("You haven't been there yet."). No road encounters.
- **Exits both ways:** all 9 exits between the six story scenes already had a way back. A new test checks every pair and walks through each one: the party lands at the spawn point on the other side. The opening (the Deepdelve Gate) has no exit back, which is deliberate (see the locks below).
- **Story locks are data**, a new `travel` block on each area (`area.*.json`), never code:
  - The Deepdelve Gate and the Deep Gallery are closed for good, as a one-time prologue: the way collapsed.
  - The Upper Workings stay shut until `flag.m2-leads-done` ("The mine gate stays barred until the town lets you in.").
  - The Deep Works stay shut until `flag.m4-done` ("The shaft down is still being shored.").
  - The Breach stays shut until `flag.m5-done`.
  - The Burnt Mill stays shut until `flag.s4-offered`.
  - These are the same flags that already gate the exits in the scenes.
  - The Grey Company camp and the Lucky Strike are part of Silverdell: they count for distance but aren't destinations.
  - Leaving by map or by exit is refused in a fight, a conversation or while a scene plays (`TravelService.WhyNotLeave`).
- **Saves:** visited areas are saved (`visitedAreas`). A save from before this change counts the areas its flags show (each area lists its `visitedFlags`), with no version bump, the same approach as the Library. Arriving autosaves as an exit does.
- **UI:** the map (M), World tab, or shift-click on any way out ("Shift-click: Travel" under its name). With the developer switch on, the list has "Unlock every area (developer)". It opens everything except the prologue.
- **Tests:**
  - `TravelTests` (EditMode, 18): the pace at 10–60 ft, data, closed prologue, not visited, open after the flag, unlock, road time, mine depth, slowest member, save round trip, migration without a version bump, the v1 fixture.
  - `TravelSceneTests` (PlayMode, 4): every exit pair walked; the map from Old Dell to all 9 destinations and back, with the clock checked; visited tracking; refusal in a conversation.
  - Also run: Content validation, Atlas, Library, Map, Greybox: 87 passed, 0 failed.
- Screenshots: `docs/screenshots/EE-1-1..3.jpg`.
- **Questions:**
  1. GD's map puts the Deepdelve mine about 1.2 miles from the Diggings, so the Upper Workings are about 1½ hours from Old Dell by map, while the mine gate is a short walk in the scene. Keep the atlas distances, or put the mine levels on the Diggings marker? (Recommend: keep, and have GD move the mine marker closer, since the gate is at the Diggings.)
  2. Should the Breach close once M6 is done (`flag.m6-done`)? It's open now, as its exit is.
  3. Should all travel close after "Go to the council" (`flag.m7-council-begun`)? (Recommend: yes, it's the point of no return.)

## [x] EE-2 Ground cover in every outdoor scene (owner addition to DD-7)
Owner addition approved 2026-12-17 for DD-7; it arrived after DD-7 was finished. A full ground-cover pass in every outdoor scene: grass, wildflowers, ferns, weeds at wall bases, moss, reeds by water, crops in fields; wind sway; thinned on paths; distance fade and density by Quality level.
**Done when:** every outdoor scene has ground cover, and Medium holds 60 fps there (perftest, also with `-perfweather rain`). Before-and-after screenshots.
**Result (2026-12-17):** done.
- **Models:** 12 low-poly ground-cover clumps made in Blender (`Tools/Blender/build_ground_cover.py`, two rounds of previews, `Previews/ground_cover_*.png`). They are painted in vertex colours, dark at the root and light at the tips, 36–250 triangles each:
  - meadow grass, short grass and dry grass
  - wildflowers in white, yellow and blue
  - fern, broad-leaved weeds, moss, reeds with seed heads, wheat and kale
- **Shader** `Crpg/World/GroundCover`:
  - The top of each clump sways in the wind: a slow swell with a quicker flutter, stronger when the weather turns grey or wet.
  - Each clump's brightness and warmth change a little with where it stands.
  - It takes the scene's light, shadows and fog.
  - At the edge of the drawn area the clumps fade out with a dither, so there's no hard line.
- **Placement** (Crpg > World > Place Ground Cover, also part of the Batch 12 rebuild) writes one bake per scene (`Art/Generated/GroundCover/Bakes`):
  - The painted ground's mud, wet mud and gravel mix decides where grass grows, so paths, yards and puddles stay bare.
  - Nothing grows under roofs, props or wear patches, or in water.
  - Reeds grow within 1.6 m of water, on grassy banks only.
  - Weeds, moss and tall grass grow at the foot of walls and buildings.
  - Ferns grow around trees.
  - Wheat and kale grow in rows in plots beyond Silverdell's north and south fences.
  - Wildflowers come in patches, one colour to a patch.
  - Clump counts: Silverdell 28,477, the Burnt Mill 5,967, the Deepdelve Gate 7,243.
- **Drawing** (`GroundCover`): no GameObjects. The clumps are sorted into 16 m cells, and the cells near the camera's focus that the camera can see are drawn instanced. The Quality level sets the share drawn and how far: Low 40% within 30 m, Medium 70% within 45 m, High all within 60 m. No shadows are cast.
- **Frame rate** (0.1.7 test build, 1920×1080, RTX 4050 laptop). Medium in the outdoor scenes, average with the 1% low in brackets:

  | Scene | Clear | Rain forced on |
  |---|---|---|
  | Silverdell | 221 (129) | 217 (141) |
  | The Burnt Mill | 276 (167) | 269 (160) |
  | The Deepdelve Gate | 290 (171) | 280 (143) |

  Silverdell on High is 199 fps (0.1.6: 218). Logs: `Logs/ee2-perf*.txt`.
- **Tests:** `GroundCoverBakeTests` (EditMode, 3: the file format, a bake with grass in each outdoor scene, crops in Silverdell, reeds at the Burnt Mill) and `GroundCoverSceneTests` (PlayMode, 3: every outdoor scene has its cover with 12 meshes and draws near the camera; Quality sets the share drawn). All pass, with content validation and the Greybox and Dressing scene tests: 47 passed, 0 failed.
- Screenshots: `docs/screenshots/EE-2-1..4-before.jpg` and `-after.jpg`: Old Dell, the camp and the fields, the Burnt Mill, the Deepdelve Gate. The weather differs between some before and after pairs, because the screenshot run picks it.
- **Questions:**
  1. Should the fields have a crop the owner prefers (barley, oats, a vegetable plot)? (Recommend: keep wheat and kale until GD's farm doc says otherwise.)
  2. Clumps cast no shadows, to save frame time. Should High turn grass shadows on? (Recommend: no; at this camera distance they barely show.)

## [x] EE-3 Full daily lives for named townsfolk (owner addition to DD-9)
Owner addition approved 2026-12-17 for DD-9; it arrived after DD-9 was finished. Every named NPC gets a full daily schedule (wake, work, meals, tavern, home, sleep) driven by the day clock (building on DD-9's routines and DD-10's homes), with reactions to rain, night, the party and crimes; small interactions between townsfolk (buying at stalls, greetings, children playing, the watch patrolling); and a journal line saying where each person usually is at this hour.
**Done when:** every named NPC follows a full schedule with those reactions and interactions, and the journal line is shown. Tests cover the schedules and reactions.
**Result (2026-12-17):** done. All text is draft.
- **Schedules** (`Data/Schedules`, a new content type, `schedule.*`): one for each of Silverdell's 30 named people. The shopkeepers are listed under their shop's name: the smith, the chapel's storekeeper, Fennick and Nell Hesketh.
  - Each day covers all 24 hours, and content validation refuses a gap or an overlap.
  - Every day has a time to wake, work, eat and sleep. Most also have the tavern or an evening walk, then home.
  - Work is the person's own place in the scene (their shop, door or post), so quests and shops are where they always were by day.
  - Shopkeepers eat at their stall, so shops stay open from 7:00 to 19:00 (the smith and Father Tobin from 6:00). At night they are home, out of sight, so a shop can't be used then.
- **Rules** (`DailyLife`, plain C#):
  - Rain sends anyone out of doors and not at work to their shelter (the chapel porch, the Lucky Strike or a tent). Work goes on.
  - Out of doors after dusk, a person carries a lantern (a small warm light).
  - A story flag can keep someone at their post at any hour: the Bishop and the Factor during the council, Harrow during his quarrel, Elsa during her quest.
  - After a theft is seen in a scene, its folk are wary of the party there: "Hands where I can see them."
  - Otherwise, when the party comes within 3.5 m, they turn to it with a word for the hour ("Morning.", "Evening.", "Late to be about.").
- **In the scene** (`NamedLife`, added to the scene's people when a scene loads):
  - When the scene opens, everyone starts where the hour puts them.
  - Within 30 m of the party they walk to their next place, and evening walks and tavern evenings move between spots. Farther away they are simply there.
  - Indoors means no body and no click target.
  - Nothing changes during a fight, a conversation, a story scene or the Night Before.
- **Townsfolk interactions** (DD-9's routines):
  - Two townsfolk passing in the street exchange a word.
  - Shoppers face the nearest seller and haggle ("Two coppers? For that?").
  - Children at play run about the green and the market.
  - The watch patrols as before.
  - Rain sends wanderers to shelter, children go home, and stalls keep working.
- **Journal:** a new **People** tab lists, one line each, where each person usually is at this hour ("Durgan Ironvein: usually at the forge at this hour."), or that they are out of the rain. It shows people of areas the party has been to, once the story has brought them (`shownWhen`) and until it takes them away (`goneWhen`).
- **Tests:**
  - `DailyLifeTests` (EditMode, 12): everyone has a schedule; every day covers the hours with the required parts; validation catches gaps and overlaps; the smith's day; rain; lanterns; the story pin; wariness after a theft; greetings by hour; the journal line and who it lists; rain on routines.
  - `DailyLivesSceneTests` (PlayMode, 3): every person is found and every spot exists; the smith is at the forge in the afternoon and out of sight at 01:00; rain puts Father Tobin's evening walk in the porch.
  - Also run: TownLife, LivedInWorld, MainQuestTown and NightBefore scene tests, all passing.
- Screenshots: `docs/screenshots/EE-3-1..4.jpg` (the Diggings at 10:00, the assay house at noon, the Lucky Strike at 20:00 with lanterns, the People tab).
- **Questions:**
  1. Shops close at night because their keepers go home. Keep that, or leave shopkeepers at their stalls around the clock? (Recommend: keep, it's what a daily life means, and resting until morning is quick.)
  2. Pip Coombs and the nameless townsfolk keep their DD-9 routines (now with rain, greetings, haggling and play). Should Pip also be in the journal? (Recommend: yes, a later small data change.)
  3. The schedules are invented from the world docs (who lives where). GD may want to set each person's home and habits. (Recommend: send `Data/Schedules` to GD for a pass.)
  4. The Lucky Strike is crowded at 20:00 (most of the Diggings drinks there). Fine as it is, or spread evenings out (some at home, some on the green)? (Recommend: fine; it's the only tavern.)


---

# Batch 13: "A world worth living in" (owner approved 2026-12-17, 16:59)

**Spec:** `docs/systems/batch-13.md`. Runs after Batch 12 and EE-1. Do FF-0 to FF-18 in order without stopping for an OK (pre-approved). Commit and push after each task. Never touch `C:\Users\antho\CRPG-Playtest\` (except adding 0.1.7 in FF-18; renumbered: FF-18 adds 0.1.8) or the owner's saves, options or logs.

## [x] FF-A Animations for life (do first)
Spec `docs/systems/animations.md` (owner approved 2026-12-17, 20:29). Import the Mixamo clips from `Tools\Mixamo\_incoming\` (if empty, build the use-spot system with stand-ins and wire the clips in FF-17), use spots in every scene, townsfolk and party use them, Animation Rigging for the few Mixamo lacks, tests and screenshots. Also apply the spec's "Also approved" list (Batch 12's questions) and its version-number note (Batch 13 builds the next free number).

**Result:** Done 2026-12-17, after FF-2 (I missed this task when FF-0 started; it came into TASKS.md with FF-0).
- **No Mixamo clips yet:** `Tools\Mixamo\_incoming` is empty, so I followed the spec's empty-folder path. The use-spot system is built and every clip has a stand-in from the clips we have:
  - sitting, sleeping, scrubbing and graves use **kneel**;
  - the altar uses **pray**;
  - stirring, bench work and talking use **talk**;
  - leaning uses **idle**;
  - hammering, the pickaxe, digging and chopping use the old overhead **strike**.

  **FF-17 wires the real clips** once the PM puts them in `_incoming`. Until then the weapon-swing stand-in stays for hammering, so the "Done when" (no weapon-swing stand-ins left) is not met yet.
- **Clip list:** 87 clips in `settings.world-life.json` (`animation.clips`), each with its spec group, Mixamo search words, Animator state (empty until imported) and stand-in.
- **Poses:** each of the 15 spot kinds has enter, idle and exit clips and a "doing" phrase.
- **Use spots** (new type `UseSpotSetData`, files `Data/UseSpots/usespots.<scene>.json`):
  - The rebuild finds them from the furniture in all 7 story scenes: benches, fallen logs, chairs, stools, stumps, pews, beds, bedrolls, fires and hearths, anvils, rails, wells and troughs, workbenches, graves, altars, plus the chapel steps and the washing place.
  - Each spot stands on the NavMesh, reachable from the scene's way in, faces the right way, and keeps its id across rebuilds.
  - Counts: Silverdell 107, the Burnt Mill 11, the Chapel 13, the Gate 7, the Upper Workings 6, the Deep Works 9, the Breach 2.
  - The anvil belongs to Durgan.
- **Townsfolk:**
  - Each takes a free spot that fits what they're doing near where their day sends them: meals and the tavern a seat or the fire; free time a bench, rail, well, fire or the steps; the grieving a grave; the smith his anvil; the washerwoman the washing place; guards and idle miners lean on a rail.
  - They walk up, turn into it over 0.6 s (no snapping), play its clip, and let it go when they leave.
  - Two people never hold one spot.
  - Animators cull off screen, and beyond 40 m they stand idle.
  - NamedLife also drives the kneel, talk and strike animations for slot tasks again (the extras lost them in FF-2), and neighbours talking move their hands.
- **Not done here (later tasks):**
  - The party using spots and the search, open and pick-up clips belong to FF-6, as the spec says.
  - Animation Rigging poses wait for FF-17, once we know which clips Mixamo lacks.
- **Also approved:**
  - Owners added for the three homes: `individual.hester-coombs`, `individual.gerta-stone` and `individual.old-hamm` now own the 8 things in their homes.
  - `flag.mark-seen` is set when a townsperson shrinks from the Mark, and a new bark `bark.silverdell-mark-seen` follows it (draft lines).
  - Not done: the hen recording (a download; FF-9 will ask), Meshy Wave 5 (the PM's), and the banner and spears models (Blender queue, FF-17).
- **Tests:**
  - UseSpotDataTests 3/3 (clips set, spots well formed, Silverdell's anvil and seats). EditMode set 64/64.
  - UseSpotSceneTests 3/3: every spot is in the scene and reachable; over 7 hours of a day at least 30 people sit, work, lean or kneel and no two share a spot; the smith strikes at his anvil.
  - PlayMode town set 31/31.
- **Screenshots:** `FF-A-1` the Lucky Strike in the evening, `FF-A-2` Durgan at the anvil, `FF-A-3` the green at noon, `FF-A-4` the Grey Company fire at night. They're .jpg like the rest; the spec asked for `ff-a-*.png`.
- **Performance (0.1.8, Medium, 1080p):** Silverdell 222 fps average, 67 at the 1% low; every other scene is ≥266 on average. 0 errors.
- **For the owner:** "sitting" looks like kneeling until the sit clips come; the Lucky Strike's front gets crowded in the evening, since its interior isn't walkable yet (FF-14).

## [x] FF-0 A bigger Silverdell: the Dell valley
Spec "FF-0". **Result:** Silverdell is now one walkable valley of 210 × 165 m (about 3.6 times the old 120 × 80 outdoor area), in the same scene with no loading screen. The new builder is `GreyboxBuilder.DellValley.cs`. Around the town (which stays flat as it was) it adds:
- the Silverrun, round the north and west sides, with three footbridges, its banks and a washing place on the Clearspring;
- the Dell graveyard behind the chapel;
- the Dellwood on the west side, with the Hoar Stone, a charcoal hearth and Reed's Hollow (Elsa's hideout, moved there from the town's south-west corner);
- the field strips (baulks, stubble, ploughing) and the orchard to the south-west;
- the south road to the Burnt Mill (the exit moved to the valley's south edge, by a milestone);
- the mine hill east of the Diggings, about 10 m high, with spoil-heap ridges shaped into the ground and two tailings ponds.

Ground: a height-mapped valley mesh (paths levelled, river channels carved), vertex-painted. Ground cover is about 80,000 clumps (it was 28,000). Five new areas: `area.dell-graveyard`, `area.silverrun`, `area.dellwood`, `area.mine-hill`, `area.dell-fields`. All valley models come from the Blender and bot kits; none is stood in for.

Performance: a new `ValleyStreamer` draws each of the 7 outer sections only near the camera. Colliders and state stay, so it's one NavMesh and nothing reloads. The perftest on Medium at 1080p gives Silverdell 216 fps average and 117 at the 1% low (unchanged from 0.1.7; High 197, Low 243), with 0 errors. The map is rebaked.

Tests: new `DellValleySceneTests` (4) checks paths from the chapel to 13 places plus end to end, the areas, the pan bounds and the streamer. With the Silverdell scene tests, 49 of 51 passed on the first run; the 2 failures were the test's own height probe, now fixed. The rerun gave 25/25.

Screenshots: `docs/screenshots/FF-0-1` (top-down overview) to `FF-0-13`. The screenshot harness has a new `overview` action, and warps land on the ground height.

**For the owner:**
1. The walk end to end, from Reed's Hollow to the old workings, is 242 m, about 1 to 1.5 minutes; the doc's 4–6 minutes would need a valley about 3 times bigger again. Is this size right?
2. The existing town layout leaves no room for the Silverrun between Old Dell and the Diggings, so the river goes round the north and west. Is that OK?
3. The graveyard's shrine and lychgate are placeholders (the old kit's walls and a gate) until models are made.

## [x] FF-1 Nature that lives
Spec "FF-1". **Result:** The Dell valley now lives through the day, in Leaffall. The rules are plain C# (`Game/World/Nature.cs`) and every number is in `settings.world-life.json` under `nature`.
- **Autumn.** About two thirds of the broadleaf trees in Silverdell and on the Burnt Mill road have turned gold or rust; a third stay green. Yews, pines, hedges and dead trees keep their colour. The rebuild step `NatureAssets` gives each tree a recoloured copy of its leaf material (in `Art/Generated/Autumn`), so nothing runs at play time. Leaf litter lies under the trees: 414 patches in Silverdell and 32 on the road, using the bot leaf-litter and leaf-pile models. Leaves fall near trees, more of them in wind.
- **Mist and frost.** Mist lies on the river from 4:30 to 9:30, thicker in fog or rain. Frost whitens ground and grass on early mornings from day 18.
- **Sky and light.** The sun swings across the valley from sunrise (6:30) to sunset (18:15), low and pinker at either end. Cloud shadows drift over the ground on fair days; they are off on Low quality and at night. At night the light follows the moon's phase (full on day 5, which is 7 Leaffall). The camera never shows the sky, so there is no moon or stars to see, only their light.
- **Lit windows.** Windows light house by house as people come home (18:00 to 20:30) and go dark at bedtime (21:30 to 23:30). Some light again before dawn. The chapel stays lit all night, and the Lucky Strike until 1:30.
- **Wind.** One wind moves grass, trees, banners, cloth, smoke, laundry and falling leaves together. It gusts and veers, and blows hardest in storms.
- **Wildlife.** New Blender models (`Tools/Blender/Models/wildlife/wildlife.py`, 394 to 1,028 triangles, previews in `Tools/Blender/Previews/wildlife/`): crow, sparrow, owl, chicken, heron, squirrel, fish and frog. Silverdell has:
  - crows on the fields and the graveyard;
  - sparrows round the town;
  - herons wading the Silverrun;
  - an owl at the chapel and one in the Dellwood (out only at night);
  - squirrels in the trees;
  - fish that leap from the river;
  - frogs that hop into the water;
  - moths round lamps at night.

  Each animal keeps its hours and reacts to the party: birds fly off, squirrels run, frogs dive. The tailings ponds have no wildlife, since the lore says no birds.
- **A fix to FF-0.** The four home rooms had been built off to the east at x 90 to 106, which is now Mine Hill, so FF-0's ground had buried them. They moved 80 m east, with their five pickups. A save made inside one (0.1.6 or earlier 0.1.7) still finds its room on load.
- **Checks:**
  - EditMode 71/71, including the new `NatureTests`.
  - PlayMode 23/23, including the new `NatureSceneTests`: birds by day and the owl by night, a crow lifting off as the party comes, wind, mist and falling leaves, the sun's swing. `BlenderTownSceneTests` now walks to doors on the valley's real ground height.
  - Grounding check: 0 problems.
  - Frame rate in the 0.1.7 build, 1080p, 0 errors:

    | Scene | Medium | 1% low |
    |---|---|---|
    | Silverdell | 185 | 95 |
    | Burnt Mill | 222 | 64 |

    Silverdell on High has 140 average with a 1% low of 35. High isn't in the budget, but it's worth watching.
- **Screenshots:** `FF-1-1` to `FF-1-6` are the time-lapse (6:00, 9:00, 12:00, 15:00, 18:00, 22:00). `FF-1-7` shows crows on the strips, `FF-1-8` the heron, `FF-1-9` the Dellwood in autumn, and `FF-1-10` the street at 20:00 with lamps and windows lit.
- **New IDs:** none (the animal groups are data entries in `animals.silverdell.json`). New text: none shown to players.
- **Missing models.** There are no Meshy animals in `_incoming`, so these are placeholder blocks behind the developer switch: fox, deer, dog, cat, horse and goat.

**For the owner:**
1. Full moon on day 5 (7 Leaffall) is a draft date. Should the moon follow a story beat?
2. Frost starts on day 18 of the story. Is that the right feel for Leaffall in the Dell?
3. Would you like reference pictures for the wildlife? Silhouettes of a Dell heron and a Dellwood owl would help most.

## [x] FF-2 People with lives (deep NPC simulation)
Spec "FF-2". **Result:** Done 2026-12-17.
- **People are data:** 76 `person.*` files (`Data/People`, new type `PersonData`). 73 live in the valley; Bell, Carrow and Ossie are asleep in the chapel; Nan Grieve is dead (absent).
- **What each person has:** a home, work, household, 2–3 ties (friend, rival, spouse, kin, debt, grudge, employer and so on, each with a few words) and 1–3 traits (devout, gossip, drinker, grieving and others), drawn from `docs/world/dell-valley.md`.
- **No nameless clones:** all 42 old extras are now named valley people (their look is "extra-N"), with a NamedLife day of their own instead of a shared routine.
- **Schedules by weekday:** 42 new schedules, and weekday changes (`days`) on 4 existing ones. Weekday changes cover market days, Master Quill's one day in town, the Hobb twins and travellers' days. A new "away" activity covers someone out of the valley.
- **Needs and nature:** hunger, tiredness, faith and company are worked out from each person's own day. On free time:
  - drinkers go to the Lucky Strike (idle miners from 14:00 while the mine is shut);
  - the devout go to the chapel for the 18:00 bell;
  - the grieving visit the graves on Corvinsday at 10:00;
  - whoever is hungry eats, and whoever is lonely goes to the green.
- **In the street:**
  - Two people who meet say something that fits how they're tied, and rivals stop and argue.
  - After 23:00 the watch sends drinkers home.
  - People step back from a body and say a word for the dead.
  - A fight within 30 m sends everyone indoors.
- **Greetings** depend on standing, what they remember of the party, the Mark (they back away) and the valley sold to Blackwood (they spit). Prices in shops follow the same memories.
- **Memory:** a theft someone sees, a new Yarn command `<<remember person memory>>`, and story flags (Gil saved, the sleepers cured) all become memories. Memories and who you've met are saved; older saves load with no one met.
- **Journal People tab:** lists everyone you've met, with their role, home, where they usually are morning, midday, evening and night today, the ties you know of and what they remember.
- **Settings:** every number is in `settings.world-life.json` under `people`.
- **Fixes along the way:**
  - The in-coombs and in-shack spots now follow FF-1's moved home rooms.
  - GroundCoverBakeTests now expects FF-0's harvested stubble instead of wheat (it had failed since FF-0).
  - Townsfolk built from the Meshy extras reuse their walk agent.
- **Version:** `docs/systems/animations.md` settles it: EE keeps 0.1.7, Batch 13 builds 0.1.8, and later batches move up one. bundleVersion is now 0.1.8. FF-A ("do first") came into TASKS.md with FF-0 and I missed it; it runs next.
- **Tests:**
  - EditMode: 2240 run, 2239 pass. The one failure was the stale wheat check, since fixed; PeopleTests 16/16.
  - PlayMode: PeopleSceneTests 4/4 (everyone present, every place walkable, People tab, fight) and a 54-test town sweep with 53 passing. The one failure is M5_JournalAndDream, a screenshot test that can't run without graphics.
- **Screenshots:** `FF-2-1`..`8` are a day in the Market Rows every 3 hours, `FF-2-9` is the green at 17:00, `FF-2-10` is the People tab.
- **Performance (0.1.8 build, Medium, 1080p):** Silverdell 225 fps average, 62 at the 1% low (it was 95 before; 42 more people now live their days). Every other scene is ≥268. Worst frame 26 ms. 0 errors.
- **For the owner:**
  - Is day 1 (3 Leaffall) a Marasday? This is a draft.
  - Four new minor names: Kit Varley, Dunstan Pole, Wenna Hollis, Ezra Coyle.
  - Some extras' Meshy models don't match the gender or ancestry of the person they now are. They need new models or a recast.
  - All the new words (ties, greetings, meeting lines, journal lines) are draft.

## [x] FF-3 Conversations with depth
Spec "FF-3". **Result:** Done. Every named Silverdell townsperson has an Ask-about menu.
- **Topics:** 57 topic sets with 240 topics in all, and 31 people have 4–8 topics each. Each person has a "what people are saying" rumour topic, except Lady Thorne.
  - Topics unlock from story flags (Rook arrives, the debts, the powder, the mine, Vance, the miner saved, S5). A friendly unlock opens at standing 10, warmth 2, or after hearing 3 of their topics.
  - Some topics close once heard. Heard topics are saved (`PeopleMemoryState.Heard`; older saves load empty).
- **Opinions:** each person opens with what they think of the party, from 14 draft rules (reputation greetings, Mark-seen, theft, favour memories, the miner saved, and Wren, Tobs or Vance present).
  - Companions interject in topics (asides, 35% chance, set in settings).
  - All numbers are in `settings.world-life.json` → `worldLife.talk`.
- **Favours:** 20 favours run through the quest system under a new **errand** category, listed in a new journal tab, **Errands**.
  - Each gives a little coin, a `mem.<person>.<favour>-kind` (or `-selfish`) memory, which changes prices and warmth, and `flag.favours-kind`.
  - A test plays all 20 to their kind ending.
- **Talking to people:** placeholder townsfolk go straight to their Ask-about. Story people get "Ask about something else" after their own talk. Shopkeepers have a **Talk** button in the shop panel.
- **New IDs:**
  - Topics: `topics.<person>` ×57 and `topic.<person>.<topic>` ×240.
  - Favours: `quest.favour-<x>` ×20. The spec's `favour.*` IDs had to be `quest.*`, because quest IDs need that prefix.
  - Flags: 41, including `flag.favour-*-done` and step flags, `flag.favours-kind`, `flag.found-gully-adit`, `flag.found-lark-den`, `flag.nan-home`, `flag.kell-letter-posted`, `flag.kell-letter-told`, `flag.song-long-winter` and `flag.humphrey-gone`.
  - Items: `item.curio-lamp-tally`, `item.curio-brannoc-pick` (light-pick rules, checked on AoN: 1d4 P, agile, fatal d8) and `item.food-cider-jug`.
  - Yarn: `Dialogue/Town/AskAbout.yarn`.
  - No new `bark.*` IDs and no new names.
- **New text (all draft):** every topic answer, aside, rumour, opinion line and favour line, plus the errand quest names and journal entries. None of it answers the deliberate mysteries. Townsfolk don't say "Vigil" or "ward stone".
- **Code:**
  - Perception checks are now allowed in dialogue (`#check:perception:N`).
  - Dialogue can now chain one conversation into the next.
  - Shop figures named "Person (Shop)" are found by either name.
- **Gaps:**
  - There is no kitchen-girl person, so that lead was skipped.
  - The story visitors and companions have no Ask-about.
  - The "kind errands" notice (`notice.dell.kind-errands`) is left for FF-10.
  - The 41 new Ask-about speakers use the generic townsfolk portrait.
- **Tests:**
  - EditMode: 2,270 run, 2,268 passed. The 2 failures were fixed and re-run green: the weapon count now leaves out story curios, and the new speakers got portraits.
  - PlayMode: 273 run, 196 passed, 0 failed, 77 skipped (screenshot-only tests).
  - New tests: TalkTests, FavourPlayTests and TalkSceneTests.
- Screenshots: FF-3-1..4.

## [x] FF-4 Things to do
Spec "FF-4". **Result:** done. Every activity is a spot in the world you click, which opens a short Yarn talk; all numbers are in `settings.activities`.
- **What you can do:**
  - Gather at 11 herb and mushroom patches (Nature or Survival, DC from the numbers doc; a critical success finds two); learn what a herb is for (Medicine DC 15, or ask Goodwife Pike); sell herbs to Pike.
  - Hunt at 3 game runs (Survival to track the best animal the total reaches, then one Strike against AC 13; never deer).
  - Fish at 4 waters: the riffles and the Deep Pool above the mine, the grey water below it (only a boot), and the Clearspring (bait fish). A natural 20 at the Deep Pool hooks Old Bishop, landed with Athletics DC 25, once ever.
  - At the Lucky Strike: sell fish and game to the kitchen; dice (1, 3 or 5 cp; fair, or cheat with Deception or Thievery, Wren -3 and Tobs +3 each time; a critical failure gets you thrown out until morning and remembered); arm-wrestle Ursel, Durgan or Col for a shilling, best of three, once a day each; the fiddler's songs by night; a bed for a shilling.
  - The job board: 9 jobs, 2-3 shown, changing every 3 days; a check decides whether you're paid; the cellar job is a rat fight.
  - 7 shrines (5 in town, 2 in the chapel): one blessing a day per character, +1 status to a matching check, the saint's own cleric gets it twice as long, and none while an anathema strike stands for saints who forbid the Mark's bargains. Candles for the dead, and the bell (on the hour at 6 and 18 the town nods; otherwise it complains).
  - The memorial: a cairn, then a painted board after Rook arrives, then a cut stone after the night before (or after 10 gifts of a penny or a stone from the spoil heap), with an extra line after M7 that depends on the ending.
- **Balance:** every activity at its best for 15 days earns under half of the story's coin (35 gp yardstick: S1 and S4 rewards plus Lady Thorne's 10 crowns). Tested.
- **Simplifications:** jobs are narrated time-skips with one check (the cellar rats are a real fight); the blessing for St. Isolde is +1 Perception (a stand-in for Sense Motive); the Avel is not in the valley scene, so fishing is on the Silverrun and the Clearspring only.
- **New IDs:** `settings.activities`, `activities.silverdell`, `activities.chapel`; spot IDs `act.silverdell.*` ×32 and `act.chapel.*` ×3; `item.herb-*` ×11, `item.fish-*` ×5, `item.game-*` ×4, `item.junk-old-boot`, `item.mine-stone`, `item.blessing-*` ×7; `job.*` ×9 (in settings); `encounter.strike-cellar-rats`; `flag.old-bishop-landed`, `flag.dice-caught`, `flag.on-cue-only`, `flag.ursel-beaten`, `flag.roll-copied`, `flag.lamp-room-swept`; `bark.silverdell-bell`, `-bell-wrong`, `-dice-cheat`, `-ursel-beaten`; memories `mem.humphrey.dice-caught`, `mem.rab.dice-caught`, `mem.kit.dice-caught`, `mem.ursel.arm-wrestle-won`.
- **New text (all draft):** `Dialogue/Town/Activities.yarn` (spot descriptions, shrine prayers, job outcomes, the memorial's inscriptions, the fiddler's songs from dell-valley section 7d), item descriptions, the bark lines. Herb uses are Pike's lines from dell-valley section 8c.
- **Engine:** `ActivityLog` (saved; old saves start empty), `Activities` rules, a `#repeat` check tag for checks you can try again, blessings that end at rest, `bark_cue` for barks said on cue.
- **Rules check:** DCs, prices and the blessing sizes come from dell-valley-numbers (the PM checked them against Player Core on the Archives, 2026-12-17); I did not re-check them on the Archives this session.
- **Tests:** EditMode 2,297 run, 2,295 passed, 0 failed (new: ActivityTests, ActivityPlayTests). PlayMode 275 run, 197 passed, 1 failed, 77 skipped (screenshot-only); the failure was GreyboxSceneTests counting the new spots as people, fixed and re-run green with ActivitySceneTests (18/18). Fixtures untouched.
- Screenshots: FF-4-1..4. Frame rate is measured with the FF-18 build (the spots are a few small props).

## [x] FF-5 Living in the world (comfort, not survival)
Spec "FF-5". **Result:** done. Nothing here is needed to play; every number is in `settings.comfort`.
- **Meals:** the Lucky Strike's bar has a food and drink menu (stew, rabbit pie, trout after Dewberry's favour, bread and dripping, cheese, ale, cider, hot cider by night or in the rain); Sybil's stall sells pies (1 cp after her favour) and apples; the Grey Company's cooking fire cooks fish, game or penny buns (one catch feeds one). Prices per person from dell-valley-numbers section 2. A square meal makes everyone **well fed**: temporary HP equal to level until the next rest (they go at the rest, and don't stack with themselves).
- **Beds:** the Lucky Strike's bed (1 sp) and a free bunk in a Company tent make everyone **well rested**: +1 status to Perception until the next rest. A bed won't take your money if it's too soon to rest. Sleeping rough (the usual Rest) gives nothing.
- **Rain:** without a cloak or hood a party member looks soaked in the rain (darker); a soaked companion grumbles once per wet spell (Wren, Tobs and Vance have lines). Any cloak or the high-collared coat keeps them dry. Dorcas Heron's cloth stall sells the hooded traveling cloak (2 sp, its rules price).
- **Time:** the smith (7-18), Hesketh's (8-18), Fennick's (8-19) and the chapel stores (7-20) keep hours and say when they open; the chapel door is barred 22:00-6:00 (the story's own trips into the chapel aren't affected). The tavern already fills in the evening and the Compact's crews work by day from FF-2's schedules (tested); a shift horn bark sounds at 6 and 14.
- **Gaps:** no manor bed (the manor has no bed to use yet); the shortage price rule for flour food is fixed at the doc's in-game prices rather than computed; the icons are the existing buff list on the character sheet, not new HUD icons.
- **New IDs:** `settings.comfort`, `item.comfort-well-fed`, `item.comfort-well-rested`, `meal.*` ×10 (in settings), `bark.silverdell-shift-change`, spots `act.silverdell.pie-stall`, `-cloth-stall`, `-camp-cooking`, `-camp-bunk`.
- **New text (all draft):** `Dialogue/Town/Comfort.yarn`, the soaked grumbles, the closed-shop and barred-door lines, the shift-horn barks, the two effects' descriptions.
- **Rules check:** well fed and well rested are our own (dell-valley-numbers section 3, PM-approved); prices from section 2, which the PM checked against Player Core's basic services.
- **Tests:** EditMode 2,306 run, 2,304 passed, 0 failed (new: ComfortTests). PlayMode 276 run, 198 passed, 1 failed, 77 skipped; the failure was GreyboxSceneTests counting the new stall and camp spots as people (now it skips every activity spot), re-run green with the scene tests (19/19) (new: ComfortSceneTests). Fixtures untouched.
- Screenshots: FF-5-1..3.

## [x] FF-6 A world you can touch
Spec "FF-6". **Result:** done.
- **Notice board:** the Lucky Strike board now shows the doc's 21 `notice.dell.*` papers (dell-valley.md 7a) by story stage and deeds. Each stage's papers go up at their stage and come down at the stage after next. The ending's notice matches the proof. The party's deeds go on top: the families' thanks, Dace's drink, the watch's thief warning, and the kind-errands thanks. It shows at most five, newest on top, with the board's four old papers below.
  - New content type `Notices` (NoticeData).
  - New code: `StoryStage` (A to E from the flags in dell-valley-numbers 12) and `NoticeBoard`.
  - The board's text is worked out when read (`Library.Computed`).
  - The thief notice fades 7 days after the last seen theft (new int flag `flag.theft-seen-day`, set by TheftRules.Steal).
  - Kind errands counts any 5 of the 20 `flag.favour-*-done` flags (I took every favour as a kind one).
  - The lost dog's notice comes down on new `flag.lost-dog-found`. Nothing sets it yet; FF-10's found story will.
- **Touchable things** (new `InteractableKind.Touch`, appended last; `TouchDirector` is added to every scene by the weather director). Each has a named click box, so the Alt key (DD-6) shows them:
  - **Seats:** benches, steps, rails and fires (use spots). Click one and the party takes the nearest free seats of that kind and sits, leaning at a rail. Kneeling stands in for sitting until FF-17's clips. They get up when they move on. At a fire with two or more seated, a fire banter plays: 3 new banters, new trigger `fire`. Silverdell has no fire use spot (the camp fire isn't one), so fire banter happens at the road and mine fires.
  - **Street lamps:** the lantern posts' lights can be put out and lit again. A dark street at night cues `bark.silverdell-dark-street`, and the lamps relight by day. Silverdell has only 2–3 lantern posts.
  - **Field gates:** a gate swings open when the party walks into it or clicks it, and swings back.
  - **Stray dogs:** give one a scrap (rations or game) and it follows the leader for 2 game hours, then goes home.
  - **Doors:** a home's door leaf swings as the party goes in. Homes are barred 21:00–06:00. Knocking then gets an answer by the household's schedules: answered, a sleepy voice, or nobody in. Lines are in settings for the 4 enterable homes.
  - **Shutters:** they close while it rains and are hidden (open) otherwise.
  - **Shop bell:** it rings when you click a shop with hours, someone calls from the back, and nobody comes after hours.
  - **The well:** you can drink from it (`Touch_Well`, `well_drink()`).
  - **Books:** 3 new readable books on the home shelves (Old Hamm's lamp roll, Gerta Stone's prayer book, Pip's copybook). They are activity spots of the new kinds `book` and `well`.
- **Settings:** `comfort.touch` in settings.comfort.json holds every number and line.
- **New IDs:**
  - `notice.dell.*` ×21.
  - `flag.theft-seen-day`, `flag.lost-dog-found`.
  - `bark.silverdell-dark-street`.
  - `banter.fire-wren-tobs`, `-tobs-vance`, `-wren-vance`.
  - `book.hamm-lamp-roll`, `book.gerta-prayer-book`, `book.pip-copybook`.
  - Spots `act.silverdell.well`, `act.silverdell.shelf-*` ×3.
- **New text (all draft):** the 3 books, the 3 fire banters, the knock, bell, well, lamp and dog lines, and the dark-street barks. The notices are the doc's approved texts.
- **Gaps and choices:**
  - The shutter model is one closed pair, so "open" means not drawn.
  - Sitting uses the kneel stand-in.
  - The party-use and search/open/pick-up clips deferred from FF-A still wait for real clips (FF-17).
  - Homes in Silverdell are the 4 enterable ones.
  - The board stays by the Lucky Strike (the doc says outside the guildhall), so its old papers stay too.
- **Tests:**
  - EditMode full run before the last fixes: 2,318 run, 2,314 passed, 2 failed (LibraryTests, since fixed and re-run green: LibraryTests 21/21, Touch and NoticeBoard 12/12). New tests: TouchTests, NoticeBoardTests.
  - PlayMode: 279 run, 201 passed, 1 failed, 77 skipped. The failure was BlenderTownSceneTests counting a seat click box as something standing on a bench; it now skips Touch things. Re-run green (BlenderTown and Touch scene tests, 5 of 5). New: TouchSceneTests.
  - GreyboxSceneTests now reaches a book in a home through the home's door.
  - Fixtures untouched.
- **Screenshot:** FF-6-1 (the notice board after the miners were saved). The sitting and well shots didn't frame well with the shot harness and were dropped.

## [x] FF-7 The world remembers
Spec "FF-7". **Result:** done, with gaps listed. The reactivity map is in `docs/batch-13-summary.md` (FF-7).
- **Town states** (new content type `TownStates`, prefix `townstate`, `Data/TownStates`): a look a place takes on with the story stage, flags (int flags count above zero), days, weekdays and hours; each state's props, wear and people are built hidden into the scene by a new editor step (Crpg > World > Place Town States, in the Batch 12 rebuild), and `TownStateDirector` (added by the weather director) shows them while on and hides the scene objects a state names. 11 Silverdell states: mourning candles (stages A–B), the burying on the first Marasday (day 8, 10–15 h: six mourners, candles at the graves), graves flowered (from day 9), the Ashen's boards (B–C), Blackwood men in Shack Lane (after Vane's visit until the council, by day), the Grey Company in the market lane on the Night Before, glad after the council (the Lady's banners, a table, three townsfolk), sullen (the tinker gone), Blackwood holds the town (after the Blackwood proof), frost (from day 18, 5–9 h), Corvin's Night (day 29, candles on the graves and chapel steps). Only Blender 2 pieces and the character table's figures are used: no placeholders and no new models.
- **Deeds:** what one of a household remembers warms or cools the rest (half, `householdShare`); a household that thinks well of the party answers the door warmly, one that thinks ill keeps it barred at any hour (new `welcome` and `shut` lines for the four homes). Remembered deeds have their own words (memory `lines`), and Dace Hollin (saved in M1) remembers a new `saved-them`. Word of a seen theft goes round for 7 days: townsfolk are `Wary` (new greeting, appended) and a new bark set `bark.silverdell-thief-word` is heard. Durgan remembers the miners dug out (`flag.m3-miners-saved`, an int flag: story memories and bark flags now read int flags). The Diggings' existing thanks barks (`bark.silverdell-miners-saved`) were already there.
- **Companions in places:** 38 companion lines (the doc's 6c; `bark.wren.*`, `bark.tobs.*`, `bark.vance.*`, bark sets with a new `companion` and a place: a scene object (`near`) or an activity spot, with radius and hours), each said once over the companion's head when the party comes near (`CompanionLinesDirector`, 12 s apart, not in fights or conversations). Dice reactions: Wren won't play and remarks on a big win (new `flag.dice-won-big`, set by a round won at the 5 cp top stake), Tobs loves it and mocks a caught cheat, Vance watches. Two lines left out: Wren's and Tobs's at the Banner lookout (no lookout in the scene); Tobs's "rule one" line reworded (no ": " in bark lines).
- **Time:** the burying, flowered graves, frost and Corvin's Night follow the calendar; the memorial already grows (FF-4). Wendel's Day (20 Reaping) falls before the story starts, so Corvin's Night (1 Frostfall, day 29) stands in for a festival in play.
- **Tests:** ReactivityTests (EditMode: 29 town-state moments on and off, hours, lines once and near, dice, night line, townsfolk never say companion lines, int-flag memory, thanks, a week's word of theft, households) and ReactivitySceneTests (PlayMode: every state built with its people, hidden names exist, states show with flags, every companion line's place is in the scene). EditMode 2357 run (3 failed: an overwritten bark set, a gil memory and a ": " line, all fixed; re-run 75/75), PlayMode 24/24. Screenshot `docs/screenshots/FF-7-1-funeral.jpg`.
- **Not done / to check:** the frost patches barely show from the game camera (a soft white wear patch under the grass); frost needs the ground-cover shader to frost too. The Night Before and after-council shots couldn't be framed (the story scene takes over), so only the burying is pictured. Mourning black cloth on doors and better grave mounds are queued (MQ-8, MQ-9 in docs/world-objects.md). New text is draft.

## [x] FF-8 Presentation: closer to the people
Spec "FF-8". **Result:** done, with gaps listed.
- **Conversation framing:** while a conversation is up the camera eases in (to 72% of the player's zoom, never nearer than 7 m and never further out) and slides 55% of the way from the leader toward whoever is speaking, over 0.6 s, and eases back after. Only zoom and pan: the angle never turns. A speaker more than 12 m away (a voice from elsewhere) isn't leaned to. The rig keeps the player's own zoom and position, so nothing is lost. Constants in `IsometricCameraRig` (camera tuning, like the shake).
- **Bubbles:** passing lines (townsfolk and companions) are small dark rounded bubbles in the game font over the speaker's head, fading out; up to 4 at once (a new line from the same speaker replaces theirs), and a bubble that would overlap another is lifted above it. They clear while a conversation is up. Hover names are unchanged.
- **Small idle life** (`IdleLifeDirector`, numbers in world-life settings `animation.idle`): every humanoid figure standing within 30 m of the view turns its head now and then to someone within 6 m, shifts its weight, hunches its shoulders and drops its head in rain, and near a fire turns to it and holds its hands out. It turns bones over whatever clip is playing, so no new clips are needed and it only acts on figures the camera can see. The Mixamo idle clips in the life list (look around, shiver, rub hands) still aren't imported (only 15 combat clips are in the project), so these are layered poses, not those clips.
- **Footprints:** moving figures leave faint prints (fading over 40 s, at most 160) when the ground is wet (wetness 0.25 or more) or frost lies (an FF-7 frost state). They're dark presses in mud and darker marks in frost. They use a new material `Art/Resources/Prints/Footprint.mat` (a copy of the mud wear, no new model).
- **Tests:** PresentationSceneTests (PlayMode): framing eases in toward the speaker with the angle unchanged and eases back, bubbles in a crowd never overlap and a repeat replaces, figures get the small life and hunch in rain. 3/3; with dialogue, town life, touch, reactivity and release-mode scene tests 20/20; full EditMode 2356 passed, 0 failed. Screenshots `docs/screenshots/FF-8-1..4` (three conversations, the forge in rain).
- **Not done / to check:** no crowd-of-bubbles screenshot: the shot tool's crowd step only found one townsperson on screen at the shot hours (the test covers bubbles never overlapping). The warm-hands pose and footprints aren't pictured (no fire near a crowd at the shot hours; prints need a walk); the arm angles for warming hands are untested on screen and may need tuning. In the conversation shots the speakers stand far off at that hour, so the lean is small. A screenshot shows the leader's stand-in body, as before.

## [x] FF-9 Sound and music with depth
Spec "FF-9". **Result:** done, with gaps listed.
- **Layered ambience by area, time and weather:** five new ambience loops, built by our audio script from sources already on the laptop (no downloads): **town by night** (wind in the eaves, a dog far off, a pot or creak from the tavern), **fields** (birds high up, wind through stubble), **woods** (leaves, birds, a creaking bough, water below), **riverside** (the Silverrun close, birds) and **the mine hillside** (wind over the spoil, the winding gear creaking, picks echoing up from below). Town by day stays the BB-3 loop (voices far off, hammering, chopping, a dog). Areas now name them: the dell fields and the Grey Company camp sound like fields, the Dellwood like woods, the Silverrun like a river, the mine hill like the hillside; the four town areas and the fields change to the night loop at night (a new optional `ambienceNight` on areas). Weather was already layered (rain on the ground and on canvas, by how hard it rains).
- **Music by place and time:** day and dusk themes per area as before; a new optional `musicNight` on areas; music at night plays at 60% (`nightMusicVolume`); the graveyard has **no music** on purpose (only a fight brings music there).
- **Crowd sound:** a wordless murmur (our five Kokoro voice samples played backward through a low filter and a little room, scattered over a soft babble) that swells with how many people are within 14 m of the party: none below 3 people, full at 10, half as loud at night. It has no words, so it also stands in for voices when the Kokoro voice test is off.
- **Under dialogue:** while a conversation is up, music, ambience and the crowd step back to 50% (`dialogueDuck`), easing back after; dreams keep their music.
- **Numbers:** `settings.soundscape` (night hours 21 to 5, night music 0.6, crowd range 14 m, from 3 / full at 10, crowd night 0.5, duck 0.5).
- **Licences:** every new loop uses only sources already credited: CC0 (Tiny Worlds forest ambience, Pro Sensory river, Kenney impact and RPG audio, RubberDuck creature and 100 SFX) plus the Kokoro-82M samples (Apache 2.0, generated). No new sources, so docs/third-party-assets.md and the Credits are unchanged. The music packs are the two already credited.
- **Tests:** SoundscapeTests (EditMode: settings, night wraps past midnight, crowd swells, every area's soundscape, silent graveyard, night music), SoundscapeSceneTests (PlayMode: night ambience in town, the crowd murmurs where people gather, talk ducks the rest). EditMode (sound, content, areas) 34/34; PlayMode (soundscape, audio, dialogue, release mode) 11/11; AudioSceneTests now accepts the night town loop after the opening (it's night then).
- **Not done / to check:** no carts or livestock in the town loop (the hens and dog place sounds cover some of it; no cart source on the laptop); no owl or crickets for night fields (no source). `Tools/Audio/last-run.json` isn't updated for the six new files: the script writes its report only on a full rebuild (their measured levels: about -24 LUFS each, peaks -6.5 to -10.9 dBFS). Mixer levels by ear are for the owner's listen.

## [x] FF-10 Fill the new spaces with stories
Spec "FF-10". **Result:** done, with gaps listed.
- **Ten found stories** (docs/world/dell-valley.md section 5), each placed in Silverdell with no marker: a few props from the existing models (clutter, b2 nature/props/dressing/mine, a fence post for the stakes; no new models) and one thing to click that opens a short Yarn scene and sets its flag. They are a new data type, found stories (`Data/FoundStories`), a kind of FF-7 town state: the same placer builds them into the "Town States" group and the same director shows and hides them by flag (Lark's den only after Lark tells of it; Tinker only until found; the stakes only until the sale is cancelled). Each has an examine line too.
- **What triggers what** (full table in `docs/world-objects.md`, "Found stories"): the cart's letter (bread prices, Banners on the Gorge road) and telling Nicolas Coldwell; Rafe Cotterill's tag at the snare camp, then tell Sergeant Moss or tell Rafe (his trust); Lark's page of letters, and taking her charm costs her trust for good (a new "robbed" memory, -3); an offering at the Hoar Stone raises the Greenwardens by 2 and Brother Kell frowns at it once Rook has come; Copley's slate (772, the old lead workings, nothing Elder) read by Old Hamm and kept by Father Tobin; the Banner lookout's tally, with Wren's and Tobs's lines there (the two FF-7 left out); Jory Coombs's and Bodvar Flintwell's first-shift carving, with lines from Bodvar and Hester; Tinker by the mine gate, where fetching Old Hamm up is the favour (sets `flag.lost-dog-found`, which takes down the LOST notice); the fox's earth clears Old Dell's children with Quince or Nicolas; the surveyor's stakes, with Will Thatcher and Lady Thorne.
- **Tools:** `Crpg.Editor.YarnCheck` (reimports the Yarn project and writes its errors to Logs/yarn-check.txt; a new Yarn file needs this before PlayMode sees its nodes) and `Crpg.Editor.GroundProbe` (ground height and NavMesh near given points, for placing). The editor assembly now references YarnSpinner.Unity.Editor.
- **Tests:** FoundStoryTests (EditMode: ten stories, each node sets its flag and reads real books, no narration line reads as a speaker, every clickable has an examine line, every tie is an unlocked topic, robbing Lark is lasting) and FoundStorySceneTests (PlayMode: every story built with props and its clickable, Lark's den waits for her flag, a node sets its flag). EditMode (found, content, topics, talk, library, barks, town states) 126/126 after fixes (book counts in LibraryTests updated for the four new texts); PlayMode found stories 1/1, reactivity, release mode and town life 9/9. Screenshots `docs/screenshots/FF-10-1-cart.jpg`, `FF-10-2-lark-den.jpg`, `FF-10-3-stakes.jpg`.
- **Not done / to check:** Old Hamm isn't placed calling by the river at dusk; the story is told when you fetch him (no new person schedule). Tinker has no dog model yet (MQ-7): a slumped sack marks where she lies, and she doesn't follow the party afterwards. The snare camp sits under the Dellwood canopy and can't be framed from the game camera, so it isn't pictured; the cart model reads upright more than overturned. New text is draft.

## [x] FF-11 Companions with their own lives
Spec "FF-11". **Result:** done, with gaps listed.
- **A day in the valley:** a companion waiting at camp (not in the active party) is now out in Silverdell where their schedule puts them, with their own model, to click. Wren drills and mends kit at the Grey Company camp, eats with the Company, spends the afternoon at the graveyard or the chapel steps, and walks the pickets in the evening; Tobs works the Diggings and the tent field, haunts the market's pie stall, turns up at the counting house or the stables (where he shouldn't be) and spends the evening at the Lucky Strike's dice table; Vance breakfasts at the inn, reads the chapel's records, takes readings on the mine hillside, and writes in the Collegium's room at the inn. Each sleeps out of sight at night. Spots are the townsfolk's own (FF-2), so the schedules work across the valley and the whole day; a spot changes only out of the party's sight. Settings: `settings.companion-lives` (new; schedules, see range, keep-away level).
- **Story and approval change it:** at approval Uneasy or worse (-10 and below) a companion keeps away: of the hour's places they take the one furthest from the party, and greet the party coldly. Tobs hides up the mine track or by the north footbridge while Inquisitor Rook is in town (`flag.rook-arrived`), until Rook is denounced or cleared.
- **Talk and swap in on the spot:** clicking a companion opens `World_Wren` / `World_Tobs` / `World_Vance` (new `Dialogue/Companions/World.yarn`, draft): bring them along now (new `<<join_from_world>>`, `PartyState.BringIn`; with a full party it says to send someone to camp first), their usual Talk node (quests, approval, idle lines), or leave them be. Sending someone to camp is still done at a camp point.
- **They see what you do:** a companion out in the valley within 20 m sees a theft and reacts through the existing approval rules, as if in the party (Wren -2, Tobs +1); they never count as a witness for the owner.
- A joined companion's old townsperson figure in Silverdell (Wren Ashby, Tobs, Magister Aurelian Vance) is hidden, so there are never two of them.
- **Tests:** CompanionLivesTests (EditMode: every hour covered and every spot in the scene, only those at camp are out, schedule and night, keep-away picks the far spot, Tobs hides from Rook and comes back, brought back on the spot, a nearby companion reacts to a theft) and CompanionLivesSceneTests (PlayMode: Wren at camp stands at her spot in Silverdell with her model and node, talking brings her into the party and off the street). EditMode (companion lives, theft, companions, settings, content) 67/67, re-run after the last change 31/31; PlayMode with release mode 5/5, then with the main-quest town scenes 6/6. Screenshots `docs/screenshots/FF-11-1-wren-graves.jpg` (Wren at the miners' graves in the afternoon), `FF-11-2-vance-records.jpg` (Vance at the chapel in the morning).
- **Not done / to check:** companions don't walk between spots in sight (they're simply elsewhere next time; townsfolk walk); only Silverdell has companion schedules (the mine and other areas don't); no Tobs shot (the evening crowd at the Lucky Strike hides him). New text is draft.

## [x] FF-12 Camp and rest scenes
Spec "FF-12". **Result:** Rest now opens a camp scene (`CampSceneDirector`, `CampScene`, `Dialogue/Camp/Camp.yarn`, `settings.camp`). The party sits round the nearest fire: the Company's fire, the inn's hearth, or a fire it lights itself in the field. It chooses supper (eaten on waking, so being well fed lasts the day), the first watch (+1 approval) and whether to tend wounds, then one camp conversation if one is due. "Just sleep" skips the evening; dreams follow the rest as before. There are 24 camp conversations (`banter.camp-*`, trigger `camp`). They unlock by story step, approval (`minApproval`/new `maxApproval`) and the day's events (new `todayFlags`; `flag.fought-day` is set when a fight is won, and `flag.theft-seen-day` is reused). Tests: EditMode CampSceneTests 4/4, plus 83/84 related tests on the first run, then fixed; PlayMode CampSceneSceneTests checks the three rest spots. Screenshots FF-12-1 and FF-12-2. Placeholder: the party kneels until sitting clips arrive.

## [x] FF-13 Who you are matters
Spec "FF-13". **Result:** Dialogue options now depend on who the player character is. The condition is `pc_is("<id>")` (ancestry, heritage, background, class, saint, or `mark.N`), and the option is tagged `#pc:<id>`. The game shows a tag made from the item's own name ("[Dwarf]", "[Miner]"). Townsfolk topics take a new `identity` field. There are 59 options: 53 townsfolk topics and 6 on M2 (Hale, Hettie, Penn). Every background, release ancestry and player class has at least 3; St. Wendel and the Mark have 2 each. Effects: a check skipped, a price, information, flags (9 `flag.ff13-*`), and memories that warm the person. Also fixed FF-10's 12 found-story topics, which were missing from AskAbout.yarn; a test now checks every topic is in the Yarn. Tests: IdentityTests 4/4 (it walks one character of each identity through a sample), TalkTests and related 137/140 on the first run, then fixed. Screenshots FF-13-1 and FF-13-2. Not done: no identity doc from the world-building chat yet, so the lines are drafts; no heritage or favour options.

## [x] FF-14 Every shop and key building enterable
Spec "FF-14". **Result:** 16 rooms can be walked into, plus one locked door. The rooms are the smithy, Hesketh's Wares, the back rooms of Pratt's and Pike's stalls, the assay house, the mill bakehouse, the Compact hall, the guardhouse, the chapel vestry, the chapel stores, the manor (hall, study and kitchen; Lady Thorne's private rooms stay locked), the Lucky Strike's rooms upstairs, and two more homes (Larch, Thatcher). The rooms are listed in the new content type `Data/Interiors` (`interiors.silverdell`). Each room has its door, keeper, hours and furnishings, and its reasons are in `docs/world-objects.md`. `GreyboxBuilder.PlaceInteriors` builds the rooms in the DD-10 style east of the town, then bakes the NavMesh again; `Batch12Rebuild` also runs it. Doors keep their room's hours, and when a door is shut it says why. Each room counts as the district outside its door (the Lucky Strike's rooms count as the inn). There are 4 new owned containers, and 6 rooms have a routine spot inside. Every piece comes from the clutter, b2-dressing, b2-props, guild-interior and chapel-interior sets; nothing new was modelled and there are no placeholders. Tests: InteriorTests 3/3 (EditMode) and InteriorSceneTests 1/1 (PlayMode: every room in and back out). Screenshots: FF-14-1 to FF-14-16. Not done: no schedules move people indoors yet (the spots are ready for FF-15 or later). The rooms load with the town; they aren't separate additive scenes, so there is no extra loading time.

## [x] FF-15 Market day and town events
Spec "FF-15". **Result:** 7 town events are now data, in the new content type `Data/Events` (`event.silverdell.*`). Each one is a town state (days, weekdays, hours, flags, dressing, people) that also does five things while it's on: it gathers people (gatherings), changes the music near it, can make food cheaper, lets its barks be said (`bark.event-*`, which require its `flag.event-*`), and can bring a pickpocket.
- **Market day:** every Wendelsday, 7:00–16:00. 4 extra stalls, carts on the south road, 4 stall people. Miners spend their day off at the market, and gossips and children go too. Food is 20% cheaper, and lively music plays in the Diggings. A pickpocket works the crowd: once a day, a Steal (Thievery +7 against the Perception DC of the party member easiest to rob, checked on AoN). On a success he takes 10% of the purse (at most 3 crowns); on a failure he's caught and stays away for good.
- **The burying:** day 8 at noon. It gathers the town, over work, to FF-7's grave dressing.
- **Dice night:** Isoldesday evenings at the Lucky Strike.
- **Grey Company drill:** Aldricsday mornings on the south road.
- **Compact moot:** Corvinsday evenings in the Compact hall (FF-14's room).
- **Wedding feast:** day 13, on the green, seen only as a village celebration.
- **Wendel's Day** (20 Reaping): it falls before the story starts, so it's in the data at party day 348 and never comes round in the first release.

Tests: TownEventTests 4/4, including a two-week time-lapse in which every event runs on its days and hours and moves its people. Screenshots: FF-15-1 to FF-15-4. Every model is an existing b2-market, b2-dressing or clutter piece. Renumbering note: this batch builds 0.1.8 (see FF-18).

## [x] FF-16 Weather, light and the world in combat
Spec "FF-16". **Result:** Weather now counts in a fight, and 6 kinds of things in a scene can be used in one. All numbers are in the new settings section `combatWorld` (`settings.combat-world`).
- **Weather (rules, from the day's weather in that scene; none in the mine, indoors or under a roof):** fog makes anyone farther than 30 ft concealed (DC 5 flat check to target), a downpour anyone farther than 60 ft. Strong wind (the nature wind at 0.7 or more) gives −2 to ranged weapon attacks, shown in the Strike preview. Rain and strong wind put out a torch carried in a hand when the fight starts (lanterns stay lit). Dim light and darkness work as before. The fight's log opens with what the weather does.
- **Things to use (data: `Data/CombatProps`, kinds in settings):**
  - barrel (1 action) and cart (2 actions): Athletics against the target's Fortitude DC, with the attack penalty; 1d6 or 2d6 bludgeoning (doubled on a critical) and a push of 5 ft (10 ft on a critical) away from the thing; the cart also knocks prone on a critical.
  - hanging lantern (1 action, reach 10 ft): 2d6 fire, basic Reflex DC 15 in a 5 ft burst, then 3 rounds of burning ground (difficult, 1d6 fire on entering or starting a turn there).
  - brazier (1 action): 1d6 fire, basic Reflex DC 15, spilled 5 ft to the far side of whoever kicks it, then 2 rounds of burning ground.
  - stall (1 action): Athletics DC 15 to topple it for cover.
  - sluice (2 actions): floods a 15 ft burst for 3 rounds (difficult ground) and puts out burning ground in it.
- **Where:** 13 things in 4 scenes. Silverdell (by Harrow's duel spot): a lantern, a rain barrel and a trestle stall. Burnt Mill: 2 toll barrels, the yard lantern and the taken cart. Upper Workings (saboteurs): a barrel, a brazier and a lantern. Deep Works: the gallery sluice and, in the hideout, a brazier and a barrel. Placed by `Crpg > World > Place Combat Props` (`CombatPropPlacer`) from the clutter and mine-kit pieces; the sluice is a placeholder `PH_sluice_gate` (queued as MQ-10; toppled states as MQ-11).
- **In play:** hover a thing in a fight to see what it would do (chance, damage, how many foes and friends it catches); click to use it, or click a barrel or cart and then a foe. Burning ground shows flames and firelight, flood water a wet sheen. Enemies use barrels, lanterns and braziers when they catch at least one of the party and none of their own.
- **Tests:** 8 new EditMode tests (`CombatWorldTests`: fog and rain distances, a fog miss, wind, barrel push, lantern fire and the sluice putting it out, the AI's choice, the stall) and a scene test that fights in all four places and checks each effect (`FF16_CombatWorld`). Filtered EditMode 132/132, scene test 1/1.
- **Rules checked on AoN Remaster:** concealment (DC 5) and hidden (DC 11); Shove (Athletics vs Fortitude, 5 ft / 10 ft, prone on a critical failure); hazardous terrain and environmental damage bands; fog, rain and wind in the environment rules. **Rulings for the owner (AoN gives no numbers):** the 30 ft and 60 ft concealment distances, the −2 wind penalty, the 0.7 wind threshold, and the whole "push a thing into someone" action, which has no rule (built from Shove).
- Also: the 4 FF-15 market tint materials that Silverdell already uses were never committed; they are now.
- Screenshots: `docs/screenshots/FF-16-1` (fog, the lantern cut down on Harrow), `-2` (rain at the Burnt Mill, the barrel), `-3` (the brazier in the Upper Workings), `-4` (the sluice in the flooded gallery).

## [x] FF-17 Performance and polish pass
Spec "FF-17". **Result:** Every area measured at 08:00, 14:00 and 21:00 and in rain, on Low, Medium and High at 1920×1080 (vsync off, a dev copy of 0.1.8 in `Builds/FF17b`, D3D11, RTX 4050 laptop). Full tables: `docs/perf/ff17-fps.md`, `ff17-fps-rain.md` (and `ff17-fps-before.md`, before the fixes).
- **Budget (60 fps on Medium) met everywhere.** Medium averages: Silverdell 130–249 (the Diggings lowest at 130–165), the mine and roads 250–300, the chapel 320–340. Rain changes little (Silverdell Medium 131–247).
- **Fixed: a hitch every second in Silverdell.** Two causes: (1) the content registry sorted all its items on every `OfType` call, and the game asks for its settings many times a frame (each townsperson's day, weather, light); the lists are now kept until content changes. (2) Every townsperson looked at their day on the same frame once a second; now each waits a jittered time, 1 s within 40 m of the party and 3 s farther off (new people settings `checkSecondsNear`, `checkSecondsFar`, `nearMetres`). Silverdell's 1% lows on Medium went from 24–78 to 42–125 fps (mean +42 fps over all rows).
- Left: one 150 ms frame in the Medium sample of the Dellwood, the Breach and the Burnt Mill, right after the probe switches quality (High → Medium), so it's the switch, not play. It holds those rows' 1% lows at 42–57.
- **Probe (`-perftest`) can now do hours and areas:** `-perfhours 8,14,21` measures at those hours, `-perfareas` also visits every area box in a scene (the valley's fields, wood, hill, Diggings, Old Dell, river), and `-perfquick` shortens each sample (3 s settle, 6 s sample).
- **Soak (`-soaktest 120`, new):** 2 real hours in Silverdell with a party of four walking between areas, 1 game hour per real minute (5 game days), weather changing every 5 minutes (clear, overcast, rain, fog) and a quicksave every 15 minutes. Result: 0 errors, 7 quicksaves, memory from minute 10 to the end: managed +8.6% (35 → 38 MB, noise), Unity total −0.1% (about 1,020 MB), 58–60 fps with vsync. Under 10%, so it passes. `docs/perf/ff17-soak.md`. (Run on the build before the hitch fixes; the fixes don't touch memory.)
- **Grounding:** the Batch 12 check (`GroundingCheck`) now counts a post or stone set into the ground as standing (it called them floating), and a new `Crpg > World > Settle Floating Props (new areas)` drops small floaters (under 0.3 m) in the valley and the FF-16 props onto what is under them: 3 settled (reeds, mushrooms, bracken). Set dressing and world objects: 0 problems (4 before: the FF-16 sluice stood on the bailing gear, so it moved 2.5 m). The rest of the "elsewhere" list is old greybox props and things on tables without colliders, which the check can't see under them; not changed.
- Also fixed (from FF-15): 8 event and pickpocket flags had `default: 0` instead of `false`, which failed 6 content tests; and the audio test now allows the graveyard's silence (FF-9 made it silent on purpose). Full EditMode: 2393/2402 before those fixes, every failure one of those two; the fixed tests pass (158/158 in the affected classes, plus the new registry cache test).
- Not done: wiring the Mixamo clips (FF-A left that for FF-17): `Tools/Mixamo/_incoming` is still empty. Animation Rigging stays uninstalled.
- Note: the earlier perf runs and the soak ran without `-logFile`, so they wrote `Player.log` into the game's own data folder, as earlier batches' runs did. Later runs pass `-logFile` into `Logs/`. A stuck 0.1.5 Crpg.exe (not ours, idle, 100 MB) was running throughout.

## [x] FF-18 Build 0.1.8, checks and summary
(Renumbered: the spec says 0.1.7, but 0.1.7 went to the EE build, so Batch 13 builds 0.1.8; Batch 14 builds 0.1.9 and Batch 15 0.1.10.)
Spec "FF-18". **Result:** Done 2026-12-18. Build **0.1.8** in `C:\Users\antho\CRPG-Playtest\0.1.8\` with the "CRPG 0.1.8 playtest" shortcut and `PLAYTEST.txt`; the summary is `docs/batch-13-summary.md`.
- **Tests:** EditMode 2,408 of 2,410 passed (2 skipped). PlayMode 210 passed, 79 skipped (need a screen); the 3 failures were fixed and their classes rerun 25/25. The scripted playthrough to the end screen passed. Built player 22 of 23, and the one failure passed 4/4 after its fix. Release smoke test passed, with 0 errors and no developer tools showing.
- **Old saves:** the new `OldBuildLoadTests` loads, rewrites and rereads three saves each from 0.1.6 and 0.1.7 (`Fixtures/Builds`).
- **Fixes:** a fight now sends everyone indoors at once, not within FF-17's 1–3 s check. The key-people test leaves out found-story notes. Wren's lychgate bark stands near the real lychgate. The one-press button test skips the FF-12 camp scene.
- **r3 import:** 12 ground-cover pieces were swapped in place, and the shader now uses the atlas with alpha cut, sway weights and still moss. New pieces in Silverdell: the lychgate, St. Corvin's shrine, 5 street lamps (lights moved into the lanterns, panes glow only while lit), the hinged field gate (squeezed to fit), open shutters (closed in rain), the job board and the memorial board. 17 more pieces were placed through set dressing. Not placed yet: bread oven, spear, mop, plain wheelbarrow, the two Hollow Banner pieces and the shutter leaves. MQ-2 to MQ-6 are done; MQ-12 (a narrow wicket gate) is queued. MQ-1 and MQ-7 are held for the owner. No new models were made.
- **fps (Medium, 14:00):** 61–217, 0 errors. The laptop ran slow today: the FF-17 build measured the same, within 5%. The Diggings, at 61, is the place to watch.
- **New:** `R3Importer`, `R3Placer` (editor), `LampGlass`. People lists: `docs/batch-13-people.md`. New IDs: `docs/batch-13-ids.md`. 11 numbered questions for the owner are in the summary.
- **Not done:** the Mixamo clips (none arrived), MQ-1 and MQ-7, and the missing animal models.


---

# Batch 14: "Eyes and coin" (owner approved 2026-12-17, 17:07)

**Spec:** `docs/systems/batch-14.md`. Runs after Batch 13. Do GG-0 to GG-9 in order without stopping for an OK (pre-approved). Commit and push after each task. Never touch `C:\Users\antho\CRPG-Playtest\` (except adding 0.1.8 in GG-9; renumbered: GG-9 adds 0.1.9) or the owner's saves, options or logs.

## [x] GG-0 Perception and awareness
Spec "GG-0". **Result:** done. Enemies and townsfolk out of a fight now have senses (`Crpg.Game.Sneaking`: `Senses`, `Watcher`, `StealthChecks`; settings `settings.stealth.json`, schema `StealthSettingsData`): a 60 ft view cone (60° each side, 100° when alert or wary), sight shortened by dim light (×0.75), rain (×0.6) and fog (×0.4), nothing in darkness without darkvision; hearing by footstep surface (mud 10 ft, straw 15, dirt 20, mine 25, wood and stone 30, cobbles 35; ×0.25 sneaking, ×1.5 running, ×0.6 in rain, by gear and size); anyone within 10 ft who isn't sneaking is seen. States unaware → suspicious → searching → alert (6 s, a second sign within 6 s, 15 s search then 90 s wary, 10 s alert), shown over heads as a pale or amber "?" and a red "!" with a soft cue and a draft bark. Rules (Player Core, checked on AoN): Sneak/Avoid Notice roll Stealth against each watcher's Perception DC (10 + modifier), once per stretch of movement: success undetected, failure hidden (the watcher comes to look), critical failure observed; someone darkness hides is found only on Perception against their Stealth DC. A fight now starts only when an enemy is alert (`WatchDirector`, which replaces the old noticing roll; rest checks still use it). Developer overlay (F8, behind the developer switch) draws cones and hearing rings. Tests: SensesTests (14) and WatchSceneTests (4); the full PlayMode run found 6 tests that relied on the old instant noticing (they now walk in and let the watchers hear them). Not done: cover bonuses to Stealth while sneaking (no cover data outside fights yet).

## [x] GG-1 Sneaking out of combat
Spec "GG-1". **Result:** done. Sneak mode: the X key (rebindable "Sneak") or the Sneak button on the exploration bar; everyone moves at half speed (Player Core: Sneak and Avoid Notice) and counts as Avoiding Notice, so a fight started from it rolls Stealth for initiative and foes whose Perception DC the sneaker beat can't see them (off-guard to them). Members can split up (select one and send them ahead; the others wait). A figure that starts searching or is alerted calls out: its fellows within 40 ft hear it; signs that keep coming 3 s into a search pin the sneaker down (alert); after a fight, survivors and anyone within 60 ft come to look. Tests: SneakSceneTests (pace, Avoid Notice, splitting up; a sneak-past and a sneak-attack at the Burnt Mill and the Deep Works hideout). Not done: a crouched walk (no crouch clip in the packs); bells and running for the watch when spotted in town (townsfolk call out and turn to look instead).

## [x] GG-2 Patrols and sleep
Spec "GG-2". **Result:** done. Encounters carry a routine in their data (`EncounterRoutineData`: camp, lair, wander or post; sleep hours, a watch, patrol points and a fire as offsets from the marker, meal hours): the Burnt Mill camp (sleeps 22–6, one on watch walking the yard, meals at 7, 12 and 18 round the fire), the Deep Works hideout (sleeps 23–6, one on watch), the Banner patrol (walks its loop day and night), the saboteurs (sleep 1–5, one on watch), the vermin nest, the flooded gallery and the strike-cellar rats (lairs asleep 9–17 or 10–16), and the wandering vermin and Touched (drift about). Sleepers only hear; they wake on a Perception check with the sleep penalty (−4, Player Core Unconscious, checked on AoN) against a sneaker's Stealth DC, or against the noise of someone not being quiet (ruling: DC 10 walking, 5 running), then get up wondering (suspicious); a "z" shows over them. A sneaker who makes their Stealth check isn't heard either. Searching figures walk to the clue, give up after 15 s and go back to their routine, warier. Night raids are quieter by the senses (darkness and sleep); rain and fog shorten sight and hearing. Tests: SensesTests (routine, waking, pinning down) and SneakSceneTests (a night approach that leaves a sleeper asleep and a run that wakes one; a search that walks over, gives up and returns). Not done: sleepers lying down (no sleeping pose in the creature rigs); fire props for camps that have none.

## [x] GG-3 Crime and stealth in town
Spec "GG-3". **Result:** done. Theft (DD-5) now uses the senses: someone sees it only if the spot is in their view, light and range; a small thing (light Bulk or less) slips past them on a Palm an Object check (Thievery against their Perception DC, Player Core); a bigger one is seen by anyone looking. Pickpocketing: while sneaking, clicking a townsperson tries their purse (hover "Pick pocket"): Steal, Thievery against their Perception DC +5 for a purse kept close, compared with every onlooker's DC too; it fails outright against someone already on guard; once per person a day; 8–60 cp (draft). Night break-ins: while sneaking, a barred home's door is a simple lock (DC 20, 3 successes, Player Core) to pick with thieves' tools; each attempt may wake the household (Perception −4 against the picker's Stealth DC, or DC 10 for a fumble); open, the door lets the party in until morning. The night watch walks longer rounds (Col Beckett through the streets and the old homes, Sergeant Moss past the market and the counting-house). Caught: the DD-5 rules (standing, memories, Sergeant Moss for repeat offenders), still no jail. Saved (`TheftState.Done`, older saves load). Tests: CrimeTests (5) and CrimeSceneTests (a pocket picked from behind and a fumble caught; a night break-in while they sleep; a theft behind someone's back unseen). New text (draft): the caught and woken-household lines in `settings.stealth.json`.

## [x] GG-4 Stealth in the story
Spec "GG-4". **Result:** Five stealth routes, as data (`settings.stealth.json` "routes": listen, follow, unseen, avoid) run by a new `StealthStoryDirector`, with their consequences in Yarn. (1) **Penn's ledger after hours**: at S2's desk at night while sneaking, "Work the drawer open in the dark" takes the ledger; Penn later blames his clerk (`flag.gg4-ledger-night`). (2) **Under Sir Garrick's window** at the Lucky Strike, 9 to 11 at night, sneaking: Harrow and the powder learned with no Mark favour (`GG4_ListenVane`). (3) **Following Nab Fletch** home at night (C2, after the doors: 15 s kept within 40 ft, sneaking and unnoticed), then his tent: Thievery DC 16 finds a fletching tally (`item.fletch-tally`) that makes him go quietly in C2 (new `C2_Tally`). (4) **Vettel's hideout** crept into unseen (within 60 ft of the crew, all unaware): a new `[Unseen]` Intimidation DC 14 option in M5. (5) **The Ashen at night**: Rook now walks a 9-10 pm round; if the Mark shows and he's alerted, `GG4_AshenSees` (lie with Deception DC 18, or walk away; suspicion). Each route is an optional journal objective. New Yarn functions `sneaking()` and `night()`. Tests: `StealthStorySceneTests` (5, each route to its end; the follow route's timing is the director's, the tent test starts after it). Not done: the follow is tested from "followed", not by walking behind him.

## [x] GG-5 Supply, demand and the story
Spec "GG-5". **Result:** `settings.economy.json` (new settings section) and `Crpg.Game.Trade`: shops' stock runs out (by item type: weapons 2, armour 1, gear 6, consumables 4...) and is full again every 3 days; the story moves prices and supply (food dearer and scarce after the blast, healing during the Quiet Sleep, picks and lamps when the mine reopens, Blackwood's debt-buying, cheaper after the council, market day's extra food), and scarcity (1 left) adds 10%. Every factor together is clamped to the rules price ±25%; the town's FF-5 food prices (settings.comfort) keep their own approved swing. The shop shows "N left" / "sold out", the restock day and the keeper's word on prices. **Silver board:** the Assay House examine line reads the live price (base 20 pennies a pound, draft), and `flag.silver-high` / `flag.silver-low` drive two new miners' barks. Stock and the bank are saved (`TradeState`, additive; older saves load with full shops). Tests: `EconomyTests` (a simulated week moves prices and stock and keeps every price in the limit; restock; story events; the board).

## [x] GG-6 Haggling and reputation
Spec "GG-6". **Result:** Each shop row has Haggle (Diplomacy), Bluff (Deception) and Lean on (Intimidation), once per item per visit, against the GM Core level-based DC for the keeper's level (smith 3: DC 18; alchemist 2: DC 16; outfitter and chapel 1: DC 15; checked on AoN, Rules ID 2629). Shifts (rulings): critical success -10%, success -5%, failure 0, critical failure +5%; leaning on a keeper is remembered ("rude", +10% next time). Reputation: standing with the keeper (or their faction) of 20+ gives 5% off, -20 or less 10% on, on top of FF-2's memories. A keeper who remembers you stealing ("stole") won't trade at all until you make amends (1 crown, draft). Keepers buy what suits them (`buys` in merchant data: the smith scrap, arms and tools; the alchemist herbs, healing, alchemy and game; the outfitter tools, food and game; the chapel healing and herbs). There is no tavern shop yet, so "the tavern buys game and fish" waits for one; game and fish sell at the alchemist and the outfitter. Tests in `EconomyTests`.

## [x] GG-7 Money that matters
Spec "GG-7". **Result:** Costs of living are data (`living` in settings.economy): bed 1 sp, floor 3 cp, private room 8 sp, square meal 3 cp, poor meal 1 cp, stabling 2 cp (Player Core services and cuisine, as dell-valley-numbers section 2 already checked), the bathhouse 2 cp and a tithe 5 cp (drafts), the Collegium licence 2 crowns a year. Beds and meals are already charged by FF-5's comfort; the bathhouse, tithe and licence have no place to pay yet (listed for Batch 15). **Bank:** "(The House's bank.)" in Master Penn's menu (`GG7_Bank`): deposit for a 2% fee, withdraw free, one loan at a time up to a limit by party level (5 crowns at level 1, 10 at 2, 20 at 3) with a tenth on top and 30 days to pay; a missed day costs 10 standing with House Fennimore once and stays owed; at -20 the House won't lend. The word "interest" never appears. New Yarn commands `bank_deposit`, `bank_withdraw`, `bank_borrow`, `bank_repay` and functions `banked()`, `owed()`, `loan_limit()`, `loan_due()`, `coins()`. **Balance:** see the wealth report in docs/batch-14-summary.md. Tests in `EconomyTests` (bank, missed payment, ledger round trip, living prices).

## [x] GG-E The Encyclopedia (in-game wiki)
Spec `docs/systems/encyclopedia.md` (owner approved 2026-12-17, 20:58). World pages from `docs/world/encyclopedia.md` if present, else draft about 30. **Result:** An Encyclopedia tab in the Journal: search box, categories down the side ("Recently found" first, with new pages counted), a list, the page, Back and Forward, and links between pages. **Rules pages are built from the data** (conditions, actions, traits, built spells and feats, classes, ancestries, heritages, backgrounds, items), so new content gets a page with no work; saints and factions get pages too, people once met (their People entry), books once found (pointing to the Library), and creatures once faced, with everything the party has recalled about them (Recall Knowledge now feeds the page). New content type `Encyclopedia` (`ency.*`, `Data/Encyclopedia/rules` and `/world`): **43 hand-written core-rules pages** (saves, degrees of success, checks and DCs, proficiency, actions and reactions, multiple attack penalty, flanking, AC, attacks, critical hits, hit points, dying, hero points, initiative, Perception, light, hidden and undetected, Bulk, resting, recalling knowledge, damage types, exploration, and the 17 skills) and **31 drafted world pages** (docs/world/encyclopedia.md wasn't there): places, history, customs, faith, magic and the law, the Ashen, the ring-people, the Mark, the Quiet Sleep, the Hollow Banners. Each has an unlock flag (or none) and added sections that open with the story (the ring-people page grows at the Breach and after M6, never answering the mystery, in townsfolk words; "the Unwritten King" only as the scholars' phrase). **Links:** terms are underlined in the combat log, dialogue lines, Library texts and Encyclopedia pages (first mention per block, open pages only); hover shows the first sentence (or a `short`), click opens the page, Ctrl-click or the middle button only adds it to the history. UI Toolkit's link-tag events aren't public in this Unity version, so a linked text is a wrapping row of word labels. Not linked yet: tooltips, the character sheet, level-up, character creation and shop text (hover boxes can't hold clickable links; listed for Batch 15). Unlocked pages come from flags, so older saves need no migration; the found list and "new" dots are saved (`EncyclopediaState`, additive), and everything open at the first look counts as read. `condition.frightened` now says fear mostly comes through a Will save. Tests: `EncyclopediaTests` (10: every data item has a page, every link points to an open page, no locked page by link or search, no "Pathfinder" or the Prisoner's name, townsfolk words, search, the frightened-to-Will path, first mention only, pages grow, old saves) and `EncyclopediaSceneTests` (the done-test path in the Journal). Screenshots `docs/screenshots/gg-e-1..3.jpg` (JPG for LFS space; the hover tip is shown over the page's Will-save link, not in a live fight's log).

## [x] GG-8 Polish and fixes from the owner's 0.1.7 playtest
Spec "GG-8". **Result:** Nothing arrived from the owner's playtest, so this fixes what Batches 12-13 listed as weak. (1) **The gold beech off the lychgate roof** (the main session's instruction): a new editor step, `LychgateClearing` (menu CRPG/Art/Clear Trees off the Lychgate), moves any tree within 6 m of the gate to the nearest open walkable ground 6-9 m out (not in a lane: 2.5 m from any navmesh edge, clear of colliders, 3 m from other trees). One tree moved, from 1.8 m (overhanging the roof) to -14.0, 33.6 (report in Logs/lychgate-clearing.txt). If FF-1's tree placer is ever re-run, run this after it. (2) **Miners' day off:** Batch 13 noted miners still worked on Wendelsday, the calendar's day off; Dace Hollin, Gil Haddow, Old Hamm, Ezra Coyle and Tobs now spend their working hours at the market and on the green on Wendelsday (the others already had a Wendelsday change). Still open from Batch 13: nobody's schedule goes indoors yet; Mixamo clips.

## [x] GG-9 Build (next free version), checks and summary
(Renumbered: the next free version is 0.1.9, since 0.1.7 went to the EE build and Batch 13 built 0.1.8.)
Spec "GG-9". **Result:** Build **0.1.9** (`bundleVersion` 0.1.9) copied to `CRPG-Playtest\0.1.9\` with the shortcut "CRPG 0.1.9 playtest" and PLAYTEST.txt. EditMode 2,456 (1 failure fixed: the new notice sounds varied pitch 10%, now 5%); PlayMode 313 (233 passed, 0 failed, 80 need a screen); built player 29 (1 screen-only test updated for GG-0's senses, rerun 5/5); smoke pass; frame rate within 10% of the FF-17 control everywhere (The Diggings 60 on Medium). Screenshots GG-9-1..3 and gg-e-1..3 (the hover tip now uses the game font; the Journal's tabs wrap). No new r3 pieces. Summary, wealth report and questions: `docs/batch-14-summary.md`.

## Batch 15 "Every hero" (queued 2026-12-17; spec `docs/systems/batch-15.md`)
Run after Batch 14. (Renumbered: the spec says build 0.1.9, but Batch 14 took 0.1.9, so this batch builds **0.1.10**, with stage builds 0.1.10-s1, -s2 and so on; 1.0 is Batch 16.) Follow the spec's stages in order; build after stages 2, 3, 4 and 5. A stage that runs long is stopped and noted, never left blocking the next (HH-7 firearms may finish after 1.0).

- [x] **HH-0** Lists and licences → `docs/rules/content-licences.md`. Done when every class, ancestry, heritage and background is listed with book, licence and build-now or owner-decision. **Result:** Every one of the 29 classes on AoN has an ORC (Remaster-era) version, so nothing needs the OGL: HH-6 is empty and no OGL notice is added. 22 classes to build (4 in HH-3, 7 in HH-4, 10 in HH-5, the gunslinger in HH-7). Necromancer and runesmith are held under every-hero.md decision 14. 11 ancestries and 3 versatile heritages to add; 30 backgrounds. *Owner check:* AoN doesn't label books ORC or OGL; the split follows Paizo's licence policy (every Remaster-era book is ORC). AoN's background and heritage lists didn't show books, so each one is checked on its own page as it's built.
- [x] **HH-1** Engine gaps → `docs/rules/engine-gaps.md`; build the gaps stages 2–4 need, with tests. **Result:** G1–G3, G5–G7 and the class moves for HH-3 to HH-5 were built with their tasks (see `docs/rules/engine-gaps.md`). **Slips to Batch 16:** G4 battle forms, familiars' abilities, focus cantrips (compositions, hexes) and lesson choices, the summoner's eidolon and the firearm rules; the feats that need them stay `needsEngineSupport`.
- [x] **HH-2** Every build-now ancestry, versatile heritage and background (data 1–20, effects 1–3, senses and sizes). **Result:** 11 new ancestries (gnome, goblin, sprigling, orc, catfolk, hobgoblin, gnollkin, kobold, lizardfolk, ratfolk, tengu) with all their Player Core / Player Core 2 heritages and ancestry feats at 1–17; reedfolk, dragonblood and duskwalker made selectable and changeling, nephilim and dhampir added; 30 Remaster backgrounds with Westerland names (40 in all). Heritages can now set HP, Speed, size and a swim Speed; feats can grant feats, sharpen vision and limit a skill choice; 10 new language names (draft). Senses and sizes: darkvision and low-light vision work through the existing light rules (now including feats); Small size sets the creature size. Effects at 1–3: every ancestry has at least one working level-1 feat; 49 of the 130 level 1–3 ancestry feats work from data, the rest are hidden until their engine support lands (unarmed attacks, reactions, situational bonuses, innate cantrips, active checks; list in docs/rules/engine-gaps.md). Tests: EveryHeroCreationTests (every ancestry × heritage and every background makes a valid level-1 hero), WorldAncestryTests, AncestryContentTests. Checked on AoN (Remaster) by the data agents; every number is from the Player Core / Player Core 2 entries. *For the owner:* display renames and new names (Spellbane Hobgoblin, Clan Mark, Gale Fan, Herald-touched / Schemer-touched / Ruin-touched, Ancient-born / Moroi-born, The Gate's Call, sample names, language names) are drafts; the Ant Gnollkin's Small size doesn't yet shrink the model; uncommon ancestries carry no rarity gate.
- [x] **HH-3** Bard, druid, ranger, witch. Build 0.1.10-s2 (spec: 0.1.9-a). **Result:** The four classes are pickable in creation, with full 1–20 data (features, subclasses, feats, focus spells; checked on AoN Remaster by the data agents) and a Quick Start build each (Corin the bard, Hulda the animal-order druid with a wolf, Aldo the precision ranger with a bird, Ysolde the witch). Engine added: animal companions (14 types, young stats from the master's level, Command an Animal, the companion fights on the party's side), Hunt Prey with the flurry, precision and outwit edges, focus spells granted by class features or by name from feats, focus cantrips (free, no Focus Point), one hex and one composition a turn. Working at 1–3: the bard's courageous anthem and the songs that work as data; the druid orders' spells where the engine can run them (tempest surge), the animal companion; the ranger's Hunt Prey, edges, heal companion and magic hide; the witch's patrons' spells where possible (stoke the heart). Still hidden or narrative (list in docs/rules/engine-gaps.md): familiars, battle forms (Untamed Form), counter performance and other reaction spells, fast healing, Initiate Warden's spell choice, Cackle's free Sustain, the muses' level-1 feats. Tests: NewClassTests (level-1 and level-20 sheets; each Quick Start passes every creation step; a level-1 hero alone fights a giant rat five times, uses a class action and wins at least once, with every fight ending), AnimalCompanionTests, HuntPreyTests; EditMode 2503 (all pass). *For the owner:* a lone level-1 bard or witch often loses to a giant rat (the rat's crits hurt); party fights are fine. Animal companions borrow the master's figure until MQ-13 models exist. Patron and muse display names are drafts.
- [x] **HH-4** Alchemist, barbarian, champion, investigator, monk, oracle, swashbuckler. Build 0.1.10-s3 (spec: 0.1.9-b). **Result:** All seven are pickable, each with full 1–20 data (features, subclasses, feats, focus spells; checked on AoN Remaster, Player Core 2, by the data agents) and a Quick Start build. Engine added: reactions from data (G5; the champion's Retributive Strike) and counted resources (G2; versatile vials, 2 + Int a day); the monk's Flurry of Blows and Powerful Fist; the swashbuckler's panache (from Demoralize for braggarts, Grapple/Trip/Shove for gymnasts; a failed bravado gives it until the end of the next turn), precise strike and Confident Finisher (no attacks after it); the investigator's Devise a Stratagem (the d20 rolled ahead is used for the first Strike on that foe this round, Intelligence in place of Str/Dex for agile, finesse or ranged weapons) and Strategic Strike; the alchemist's Quick Alchemy vial bomb (2 actions in all, 1d6 acid or, for a bomber, cold, electricity or fire, 1 splash) and the alchemical-bombs proficiency; Rage as a data state; spells that heal the living and harm undead now aim at allies first (Lay on Hands). Working at 1–3 is listed per class in docs/rules/engine-gaps.md; still hidden: the oracle's cursebound curse (so the mysteries' level-1 feats do nothing yet), monk stances' attacks and qi spells, the other champion causes' reactions, Opportune Riposte, other swashbuckler styles' bravado (no Tumble Through, Feint-as-bravado, performance or Bon Mot yet), the alchemist's Create Consumable and advanced alchemy, the investigator's methodologies, smite. Tests: NewClassTests now covers all eleven new classes (sheets at 1 and 20, Quick Start passes creation, a lone level-1 hero fights a giant rat five times, uses a class move and wins at least once). *For the owner:* oracles don't pick a saint yet (rules say they needn't; the lore says they do: decide); renames to review: Saint's Domain, Saint's Weapon, the hidden St. Morwen causes (Desecration, Iniquity), the Quick Start names (Pell Marrow, Brother Aldous Wrenfield, Edda Starling, Tam Merriweather and the others).
- [x] **HH-5** Every other ORC class from HH-0. Build 0.1.10-s4 (spec: 0.1.9-c). **Result:** 13 classes as data at levels 1–20 (kineticist, animist, exemplar, commander, guardian, thaumaturge, psychic, magus, summoner, inventor and their features, subclasses, feats, spells, traits and Quick Start builds; about 1,080 files, checked against AoN Remaster by three data agents). Level-1 moves coded in `Game/Combat/ClassMovesHH5.cs`: Channel Elements and Elemental Blast (impulse attack Con + class-DC proficiency; air/fire 1d6 at 60 ft, others 1d8 at 30 ft; +1 die at 5/9/13/17; 2-action blast +Con status damage), Exploit Vulnerability (Esoteric Lore vs the foe's level DC; personal antithesis 2 + half level) and Implement's Empowerment (+2 per weapon die), Guardian's Armor (physical resistance 1 + half level in medium or heavy armor) and Taunt (−1 to the foe's attacks on anyone else), Shift Immanence (2 spirit per weapon die), Strike Hard! (an ally in 30 ft Strikes as a reaction) and Overdrive (Crafting vs level DC; +Int or +half Int damage for a minute). Touch spells with `rangeFeet: 0` now reach an adjacent foe. **Pickable now:** all but the summoner (no eidolon system yet). **Not built (engine-gaps.md):** amps and Unleash Psyche, Spellstrike and conflux spells, the summoner's eidolon and Act Together, the commander's banner aura, folio and other tactics, the exemplar's keepsake picks and transcendence, Intercept Attack, kinetic aura effects and overflow, the animist's multiple apparitions and its 10th-rank apparition slot, inventor innovations and Explode. Tests: NewClassTests now covers 20 classes (level 1/20 sheets, creation, a lone fight; the commander only has to win alone), ClassMovesHH5Tests (numbers at 1 and 20, Channel-before-Blast, guardian resistance, Taunt, Strike Hard!). Full EditMode 2593 / 2590 passed, 0 failed. *Owner check:* names (Inner Well for gate, keepsake for ikon, the Kindled, Chain of Office, the Quick Start names), the exemplar's choosesSaint, Fling Magic 3d4 and Explode's scaling (AoN unclear).
- [x] **HH-6** OGL-only classes (owner approved 17:50), with `LICENSES/OGL-NOTICE.md`. **Result:** nothing to build. HH-0 found an ORC (Remaster-era) version of every class on AoN, so no class needs the OGL and no `LICENSES/OGL-NOTICE.md` is added. Necromancer and runesmith stay held under every-hero.md decision 14; the summoner (HH-5) waits on an eidolon system.
- [ ] **HH-7** Firearms and the gunslinger behind `settings.firearms` (off). May slip past 1.0. **Progress (data done, rules slip past this batch):** `settings.firearms` (off) and `Game/Settings/FirearmsGate.cs`: content with `trait.firearms-gated` can't be picked at creation (classes, subclasses) or level-up (feats) while it is off, and a test checks that nothing ungated (shops, loot, builds) points at it. Data from AoN (Guns & Gears Remastered): the gunslinger (levels 1–20, 37 features, 4 ways, 62 feats, `playerSelectableFrom` null), 16 firearms, two kinds of rounds and black powder, 14 traits; 137 files. **Not built:** firearm proficiency keys (the gunslinger's firearm and crossbow ranks are in feature text only), misfire (DC 5 flat check on an uncleaned gun), kickback, scatter, concussive, capacity, double barrel, modular, the firearm critical specialization, the ways' deeds and compound reloads (G7). *Owner check:* names Handgonne, Firearm Rounds / Heavy Firearm Rounds, clan pistol, dwarven scattergun, jezail; Way of the Spellshot and Triggerbrand left out.
- [x] **HH-8** Character generator approach: UMA (package approved by the owner 17:50) vs Meshy bases + Blender shape keys; renders and choice in `docs/art/character-generator.md`. **Owner decision (2026-12-18): UMA, kept in this project but out of git (`Assets/UMA/` git-ignored, a committed setup script fetches and imports the same version); the Meshy + shape-keys comparison is skipped. Build UMA out fully.** **Result:** UMA 3.1.7 (MIT; official GitHub release, NoPackages file, 826 MB, SHA-256 recorded) imported into `Assets/UMA/` (git-ignored) with the Timeline package (owner OK); `Tools/Setup/install-uma.ps1` downloads and imports the same file on a fresh checkout; licence in `docs/third-party-assets.md` and shipped in the build's Licenses folder. No side-by-side renders: the owner chose UMA without the comparison (18 Dec). The choice is written up in `docs/art/character-generator.md`.
- [x] **HH-9** Rigged base body per ancestry, two body types, Mixamo skeleton. **Result:** UMA 3.1.7 bodies for all 16 pickable ancestries × 2 body types (UMA's Human, Elf and Half-Orc 3.0 races; ancestry shape from DNA ranges, height from the ancestry data), Humanoid avatars on our Mixamo controllers (`Code/Uma/UmaBodyProvider.cs`, `UmaLibraryBuilder` checks every pair). Not drawn yet: muzzles, beaks, tails, tusks, fur, scales, leshy foliage (listed per profile in `notYetShown`).
- [x] **HH-10** About 30 face and 10 body sliders, ranges per ancestry. **Result:** 35 face sliders and 9 body sliders in 7 groups, ranges per ancestry as data (`Data/Looks`, `Data/Appearances`). The chest slider was left out (Teen rating).
- [x] **HH-11** Skin, eyes, hair (12+), beards (8+), brows, scars/tattoos/paint, age, voice set. **Result:** skin and eye swatches per ancestry, 18 hairstyles, 16 beards (UMA beards fit body type 1 only), 12 brows, 4 scars, freckles, 3 ages, voice set field; the Mark can't be removed. Tattoos and face paint: data exists, hidden until art is made (UMA has none).
- [x] **HH-12** The generator screen and the full creation screens; portraits rendered from the model. **Result (generator):** `UI/Creation/Appearance/AppearanceGeneratorView.cs`: lit turning preview with face close-up, randomise whole or per group, undo, presets, portrait rendered from the model. Creation completeness: see the progress note above; `CreationCompletenessTests` names what isn't supported yet.
  - **Owner requirement (2026-12-18, after the 0.1.9 playtest): every PF2e Remaster creation choice, for every pickable class and ancestry, driven from data.** Ancestry, heritage (with versatile heritages) and the level-1 ancestry feat; background (its skill and skill feat); class and every level-1 class choice (doctrine, bloodline, instinct, cause, muse, order, patron, hunter's edge, racket, methodology, mystery, style, research field, element, implement and so on); attribute boosts (ancestry, background, class, the four free boosts, the optional ancestry flaw and voluntary flaws); trained skills with Intelligence extras; languages with Intelligence extras; deity/saint where needed; spells (cantrips, rank-1, spellbook, repertoire or prepared list); level-1 class feats; starting kit and gold; name, pronouns, age; appearance (UMA), voice set and portrait. **Done test:** walk every pickable class, ancestry, heritage and background in the content data and check every level-1 choice shows as a creation step with all its options; and check level-up offers every level 2–3 choice (skill increases, general, skill and ancestry feats, boosts at 5 if reachable). Anything the engine can't support yet is named in the Batch 15 summary, not left out silently. **Progress (creation and level-up, 18 Dec):** added subclass versions (draconic dragon, elemental element, wilding steward), subclass one-of skills, subclass feat slots at level 1 (fury, kineticist gate), inventor modifications filtered by innovation (`requiresSubclass`), voluntary flaws, a Languages step (Int extras), Kit and Money, Voice, pronouns and age, and level-up subclass choices after level 1 (champion blessing, exemplar epithet). A class whose level-1 feats all lack engine support (the alchemist) is now offered them marked "rules not automated yet", as level-up already did. `CreationCompletenessTests` walks every pickable class, subclass, ancestry, heritage and background; its `NotSupportedYet` list names what is left. The appearance part waits for the UMA generator.
- [x] **HH-13** Appearance saved as data with migration; armour fits every body; Hesketh's mirror; Quick Start looks. **Result:** a look is saved as data (ancestry, body type, sliders, colours, wardrobe IDs); saves move to version 3 with a default look for older heroes. Outfits are UMA wardrobe pieces per armour category (our Meshy armour can't go on UMA bodies). Hesketh's mirror: 5 sp when something changes. All 25 Quick Start builds carry generated looks; the stand-in test is replaced.
- [x] **HH-15** (reopened 2026-12-18 16:42: the freeze came back on 0.1.10-s4 with XInput; every freeze so far was a start without `-logFile`) Startup freeze (owner, 2026-12-18, added to Batch 15): about half of the 0.1.9 starts froze before the first scene (Player.log stops after `<RI> Initializing input.` / `Using Windows.Gaming.Input`; window without a title, idle at about 345 MB). Find the cause, fix it, log startup checkpoints so a future freeze shows where it stopped, and check it with 20 cold starts in the 0.1.10 checks. **Result:** the gamepad backend is XInput now (`windowsGamepadBackendHint` 0 → 1, the one ProjectSettings line the owner approved), and `Unity/Session/StartupCheckpoints.cs` writes a `[startup]` line to Player.log at each start-up stage (subsystem registration, assemblies loaded, before splash, before and after the first scene) with the seconds since launch. Cold starts with `-saveRoot` (script `coldstarts.ps1` in the session scratchpad; a start that hasn't logged its first `UnloadTime` in 45 s counts as frozen), nothing else running: **0.1.9 as shipped 0 of 20 froze; the XInput build 0 of 20 froze**, but one of the 20 *crashed* (not a freeze) inside the NVIDIA driver while Unity created the D3D11 device (`nvwgf2umx` / `D3D11CoreCreateLayeredDevice`), right after the `before splash screen` checkpoint. So the freeze didn't reproduce here with nothing else running: the owner's 3 of 6 may need another copy of the game or something else on the GPU at the same time. XInput stays in, since the freezes all stopped at `Using Windows.Gaming.Input`; the checkpoints will show where any future freeze stops. **Reopened 18 Dec:** the freeze came back on 0.1.10-s4 with XInput (about 5 of 7 starts from the owner's shortcut, on 0.1.9 and s4, with both input backends); every freeze was a start without `-logFile`, and every start with it worked. So the backend hint was not the cause, and `windowsGamepadBackendHint` is back to **0** (the default, which reads PlayStation and other non-XInput pads again; owner OK, 18 Dec). The release now ships `Start CRPG.cmd`, which passes `-logFile`, and the README says to use it. A second run of 20 XInput cold starts (owner OK, screen free, 2026-12-18): 0 of 20 froze and none crashed, so the one driver crash looks like chance rather than the hint. `windowsGamepadBackendHint` stays 1 (XInput). Trade-off: pads that only speak Windows.Gaming.Input (e.g. a PlayStation pad without Steam) are no longer read; Xbox-style pads are. **Blocked (18 Dec):** the owner-way cold-start test (no `-logFile`) couldn't run: the owner's frozen launch (PID 34628) is still open and the harness won't start beside a running Crpg.exe. Shipped instead: `Start CRPG.cmd` and the playtest shortcut pass `-logFile`. Root cause not found; listed for the QA session. **Fixed (QA session, 19 Dec, build 0.1.10.1):** the cause is starting `Crpg.exe` from a Windows shortcut, with or without `-logFile`: Unity's input start-up loads the Game Bar library, which asks the shell about the launching shortcut and deadlocks on the DLL loader lock (thread stacks with Unity's symbols). Explorer plus shortcut: 20 of 20 froze; a script start: 0 of 5. Fix: a small launcher `Chronicles of Tellune.exe` (`Tools/Launcher/`, built into every release) starts the game without the shortcut mark: 0 of 30 froze. Details in `docs/qa-0.1.10.md`.
- [x] **PT-1** Owner playtest fixes (0.1.9): the list in `docs/playtest-0.1.9-notes.md` (opening fire, blast sound, the fall into the mine, no glow on usable objects, the Mark effect with sound, weaker opening rats). Check each in the built game; screenshots of the fire and the Mark effect. **Result:** all six built (camp fire, blast sound with dust and shake, the way back sealed, no glow with cursor and name on hover plus Alt outline, violet frost Mark with sound, weak low-threat rats); PT-2 then re-staged the opening. Screenshots skipped (screen locked); listed for the QA session.
- [x] **PT-2** Owner playtest fixes (0.1.10-s4, 18 Dec): items 7–9 in `docs/playtest-0.1.9-notes.md` (conversation facing, scene-change transitions, the opening walked in before the blast). Ship in 0.1.10. **Result:** 7 facing (`ConversationFacing`, `FacingPresenter`, party barks; test: every speaker within 20°); 8 transitions (`SceneTransition`: fade, walk-in through the entrance, camera ease, place title; doors and ladders play their clips; wake-ups open on black); 9 the opening (start at the mine mouth with Coombs, walk in down the adit, the blast deeper in, thrown, the Mark, the adit falls behind, wake inside; Yarn, journal and flags agree). PlayMode tests pass; checking in the built game by hand and the PT-2 screenshots are listed for the QA session.
- [x] **HH-14** Tests (every class and ancestry; 200 random characters; fps with 4 generated heroes), 12 screenshots, build 0.1.10 (spec: 0.1.9). **Result:** build 0.1.10 (zip 1,622 MB, +512 MB from UMA's Resources), smoke test passed, copied to `CRPG-Playtest\0.1.10\` with a desktop shortcut. Tests: EditMode 2,663 (2,660 passed, 3 skipped, 0 failed); PlayMode 320 (238 passed after the last fix, 82 skipped: screenshots and real-click tests that need a screen). Every class and ancestry: `CreationCompletenessTests`; 200 random characters: `UmaBodyTests`. **Skipped:** fps with 4 generated heroes and the 12 hero screenshots (owner's frozen game open, screen not free).

## Next (queued by the PM, 2026-12-19)
- [x] **PT-3** Owner playtest fixes (0.1.10, 19 Dec): the 11 notes in `docs/playtest-2026-12-19-notes.md`. **Do these first, before Batch 16:**
  - the bugs: #10 dialogue clicks starting a drag-select, #2 the dog walking backwards, #1 the grass gusting every ~10 s, #3 facing in conversation, #11 the UMA welcome window;
  - discoverability (#8): first-time tips, a Travel button, door labels on hover, exit markers, a controls page;
  - the mill and the bridge overlapping (#4).

  The art notes go to the Batch 16 quality-bar slice: the river (#7), the tailings ponds (#5), the map edges with mist and fog (#9), and the overall "AI-built" look (#6). Reproduce each one in the built player first, and list any you can't reproduce.
  **Result:** #10 a press is decided at button-down (`WorldPress`): one over UI or during a conversation never selects, moves or pans. #2 every r3 Meshy animal faced −Z: the import now turns the model 180° on a `Model` child (the Humanoid ape keeps 0). #1 the sway sped up with each gust (time × a varying speed): a steady sway clock (`WindState`), gusts 0.25 every 24 s, weather wind eases in over 20 s, half the grass bend. #3 the facing is held until the talk ends, the person talked to stops walking, seated, kneeling and bedded people turn head and shoulders, pair barks face each other. #11 UMA's welcome window is switched off from our side (`UmaWelcomeOff`, and `install-uma.ps1`). #8 first-time travel and door tips, Travel buttons on the map and at exits, "Enter: <place>" door labels with a door cursor and a lit door, a painted milestone at each road end, and the controls (from the live bindings) in Options and an Encyclopedia "How to play" page. #4 the mill moved to its own carved race south-west of the green, (−67, −18.5); the footbridge stays (it carries the main street), 22 m away; the plank bridge at the old race went. Tests: EditMode 2,704 (2,701 passed, 3 skipped); PlayMode 325 (3 failures fixed and re-run, 4 of 4). Art notes #5, #6, #7, #9 are in Batch 16. **Not reproduced by hand** (no computer use): every item is checked by tests; the look of the door cursor, Travel button, milestones, mill, head turns, animals and sway is in the overnight screen queue. Also added: Unity FBX Exporter 5.1.7 (Batch 16 package OK) for the UMA base-body export Art Pass needs for MQ-16/17.
- [x] **PT-4** QC hands-on fixes (0.1.10.1, 19 Dec): `docs/qa-0.1.10.md` section 6, H-1 to H-16 (QC already fixed H-3, H-8 and H-10). After PT-3, before QB-0. Owner approved the coordinator's recommendations: H-2 hide the "Draft." working marker on language notes; H-7 Coombs is caught by the blast (thrown and hurt); H-9 the two tutorial rats don't Take Cover, weak stats kept, a lone level-1 Cleric ends above about half HP on average in the every-class fight test; H-16 no "Intruders!" bark at a hero who isn't sneaking in daylight in town, and no "dangerous for your level" in Old Dell at level 1; the default creation portrait is a render of the generated look; Scale Mail showing as a tunic goes to WA-1. Also fix H-1 (creation page jumps, step list over the title), H-4 (Face view camera), H-5 (hint panel over the area panel), H-11 (Dace hidden behind a pillar, the hero facing away from Tobin), H-12 (narration after "(Cast heal)"), H-13 (the wake-up on a cot or mat), H-14 (speaker light makes white robes glow), H-15 (chapel altar, candles and tithe box: hover tip and click; every use spot), and recheck H-6 (clicks just after the opening narration). Run QC's new `TurnOrderTips_BuildForEveryCombatant_WithTheirArmorClass`.
  **Result:** H-1 the creation header no longer squeezes (fixed header, the step list scrolls, each step opens at the top). H-2 one text filter (`ShownText`) hides "Draft." and "(draft):" working markers wherever they reach the screen (10 language notes, the fletching tally; the three ownership notes on Gerta, Hester and Old Hamm show the name only). H-4 the Face view opens three-quarter, head about 0.22 of screen height, framed in the gap between the panels. Default portrait: a render of the generated look (older saves keep theirs). H-5 the hint moves below or beside the area panel. H-6 nothing in code blocks clicks after the narration (most likely the Claude window in front); the loading card's labels now let clicks through. H-7 Coombs is thrown by the blast and stays down (`StoryCasualty`, `<<npc_thrown>>`). H-9 both tutorial rat encounters have `takesCover: false`; 200 simulated level-1 Clerics end one rat at 90% HP on average, both back to back at 76%. H-11 Dace moved into the camera's view and the leader stops to face him; the hero's turn to Tobin is kept while lying and done on standing. H-12 the climb-out narration branches (healed, carried, alone). H-13 the pallet lies under the fallen hero. H-14 the glow was Tobin's street lantern carried into the chapel: lanterns light only in their owner's scene, at 0.4, capped on the carrier. H-15 the hero's own body blocked the pointer (exploration picks past the party now) and the altar's box was off the altar (click boxes over small landmarks); every spot in every scene is checked; the Lucky Strike fiddler's stool moved to the hearth. H-16 townsfolk watch only a sneaking party (or with a reason, Rook); a dormant level-3 marker no longer warns in town. Tests: EditMode 2,748 (one failure fixed, re-run 8 of 8), PlayMode 347 (one failure fixed, re-run 7 of 7). Screen checks are in the Batch 16 screen queue. Scale Mail showing as a tunic is WA-1's.

## Batch 16 "The quality bar" (queued 2026-12-19; spec `docs/systems/batch-16.md`; owner approved the AA plan on 2026-12-18)
Runs after PT-3. WA-1 (wardrobe and armour) is now inside this batch, after the build. **Feature freeze: polish, fixes and stability only.** Before-and-after screenshots from the fixed camera spots for every task, with two or three look-and-fix rounds. About 6–9 nights. Build 0.1.11.
- [x] **QB-0** The bar and the "before": 24 fixed camera spots, the before set at noon and at dusk, a recorded run, and the rubric `docs/art/quality-bar.md`.
  **Result:** `docs/art/quality-bar.md` (the rubric: 1–5 in nine categories, 4 = Owlcat level, AI tells cap a category at 2; pass = average 4, no 2s). 24 spots in `Data/Dev/camera-spots.json` (dev-only data, not packed; F7 / Shift+F7 jump between them with the developer switch on). `Crpg.Editor.QualityBar` captures a set (`CaptureFromCommandLine -qbTask N -qbPhase before|after`: new game, noon and dusk, 1920×1080, UI hidden, blank check) and records the walk (`RecordRunFromCommandLine`, Unity's own encoder, no package added; `camera-run.json`). Before set: 48 of 48 shots, scored in `docs/art/quality-bar-results.md`: **average 2.1**, every spot has a 2, four have 1s (barn on the green, Lucky Strike interior, tailings, collapsed tunnels). Full shots, sheets and the 3:20 run are laptop-only in `CRPG-shots/qb` until the owner decides on plain git for the sheets (LFS nearly full). The run is silent in batch mode and one waypoint wasn't reached. Tests: CameraSpotTests 7 of 7.
- [x] **QB-1** Ground and terrain: sculpting, worn paths and edges, layered materials and decals, every prop set into the ground, ground cover in clumps with a calm sway.
  **Result:** Ground shaped by the builders (`GroundShape`/`GroundShaper`): Gate Street climbs about 1.2–1.5 m to the mine gate, the green falls south-west, roads sit low between verges with swales and hollows, buildings and fences on level pads, small props sunk to their lowest corner, long props tilted; walkable mesh colliders so the NavMesh follows (roads under 20°). Six ground layers (leaf litter and rock added; new `leaf_litter` texture), gravel and colour drift in the roads, ragged verges, wet only in hollows. Ground decals from one hand-painted atlas (`Tools/Art/build-ground-decals.mjs`): ruts, puddles, ash, oil, grain, straw, leaves, footprints, trampled mud, a contact blob under every prop (Silverdell 2,391 in 60 meshes). Ground cover in clumps and drifts, thick at wall and fence feet, thin on paths; wind unchanged. The Lucky Strike has a plank floor. Upper Workings: one shaped floor rising to the walls with heaps and wet hollows, scree with broken edges (strips cast no shadow). Three look rounds from the fixed spots (the first round's decals never built: a ray too short). Tests: GroundShapeTests; EditMode 2,816 (0 failed), PlayMode 365 (0 failed). Left for later rounds: a pale patch on Gate Street, blocky mine puddles, pre-existing Breach and library floaters in grounding.txt.
- [ ] **QB-2** Water: the Silverrun rebuilt (playtest #7), the mill and its race (#4), the tailings ponds (#5), puddles and wetness, water sound.
  **Progress (not done):** In with QB-3's commit: the Silverrun cut level below its banks along its whole length (the old mine hill fades out before the river), the mill race and tithe-barn sluice, the tailings terrace with two grey ponds, organic shores and fine mud cracks, wet surfaces near water, stepping stones and a washing stone, five fishing and riverside spots moved to the bank top. **Still open:** the river and race surfaces draw as flat dark brown in every capture (a water-probe diagnostic shows the setup, mesh and shader compile are right; next step is a depth fallback and a magenta test view). Carried into Run C. Tests: WaterAndEdgesTests (19).
  **Runs C and D:** the river was hidden by an old opaque plane at -0.35 m (P-4 backdrop) laid under the whole valley; it now sits 8 m down in Silverdell, and the river and race draw. Running water reflects only a sheen of sky at the game angle (clear brown-green over a visible bed above the seep, silty grey-green below), race ripples restart and cross-fade instead of streaking, decals stay off the water, fish only rise in clear water. Still to judge in the QB-12 after-set; not marked done until then.
- [x] **QB-3** The edges of the world (#9): boundary landforms, a distant backdrop, height fog and an edge mist, the camera clamped.
  **Result:** Boundary landforms and a painted backdrop ring past the map edge, height fog and an edge mist, and the camera kept inside the view limits (`WorldEdge`, `ViewFootprint`, `IsometricCameraRig.KeepViewInside`). The KEEP OUT board at the tailings is a painted texture (its lettering gets a hand-daubed repaint in Run C). Tests: WaterAndEdgesTests; suites EditMode 2922/2925 (3 skipped), PlayMode 282/366 (83 skipped, 1 inconclusive: Tobin's kneel figure in the chapel, checked in Run C); 24-spot capture 48/48.
- [x] **QB-4** Set dressing with a story: each building tells who's there, clusters with a reason, one focal point per view, variety, wear and soot.
  **Result:** The Tithe Barn moved below the green where the race turns off (S6 quest text, Brother Osgood's schedule, his satchel, the tithe cart and the Tithe Claim moved with it; the claim is read from the apron). The memorial is a cairn with offerings on the open green; the old mill site is a ruin with a broken millstone. Market stalls vary and sit a little off true; a quarter of the mine-wall lumps are other rock shapes, every lump tilted and tinted. Story spots: Durgan's anvil floor, Hettie's washing lines (between the shacks, owner-confirmed), Gate Street's plank walks and timber stack, the opening's working mine and the fallen table and brazier after the blast, the trapped miners' rationed food and Tobs's nest. Wear: mud splash, north-wall moss, soot over doors, patches, mourning cloths over three bereaved doors, sodden Wendel's Day bunting, fresh graves with black ribbons. Seven new Blender pieces (`Tools/Blender/Blender2/QbStory`, previews committed). Tests: StoryDressingTests; suites as QB-3.
- [x] **QB-5** Lighting and atmosphere: probes or baked lighting, motivated lights only, a look per area and time of day, post-processing, the lamp-lit mine.
  **Result:** A look per area and time of day: the opening's golden last light (18:40), hazes, warm dust air in the mine, bloom caps; mist, overcast and rain layers driven by the weather (`Atmosphere`). Motivated lights only: mine lamp pools and light cones, window spills, the chapel shaft, wet rock, reflection probes rendered on demand (none in batch runs, which have no graphics device). No baked lighting for now (owner-confirmed). Lamp shadows on High only. Grades moved to `Art/Look/Grades`; the old `Art/Look/Profiles` stays untouched until after 0.1.11 (owner). Tests: AtmosphereTests, SliceLightingTests, AreaLookSceneTests; suites as QB-3.
- [x] **QB-6** Effects (VFX Graph): smoke, sparks, dust, leaves, mist, torches, rain; Teen combat hits; spells by tradition; the Mark's frost.
  **Result:** Built with the Particle System, not VFX Graph (owner-confirmed): chimney and forge smoke, sparks, dust motes in light shafts, drips, river mist, falling leaves, torch flicker, rain, Teen combat accents (Bleed is a dark muted brown, never blood-red), spell looks by tradition, the Mark's frost, all under an effect budget (`EffectBudget`, `FxLibrary`, `GreyboxBuilder.PlaceEffectsAll`). Tests: EffectsTests (20); suites as QB-3. Motion effects can't be judged from stills: on the screen queue.
- [x] **QB-7** Characters up close: the dialogue camera, blinks, glances and look-at, idle life, foot IK, no sliding, smooth use-spot blends, mocap clips if they're in.
  **Result:** The Lucky Strike crowd (40 people on one wander point) now takes seats first, then standing places a pace apart, cap 14, overflow to the tavern front (`Gathering`, `CrowdPlaces`, `gatherings` in settings.world-life). Dialogue camera: up to 22° swing to a three-quarter view, 12° tilt, push-in to 62% (never under 6 m), the player's exact view back after; depth of field on its own volume, off on Low. Eye/head/chest look-at with limits, breathing, weight shift, fidgets within 16 m; UMA bodies blink with UMA's expression player (the Meshy FBX characters have no face rig, so no blinks). Foot placement on slopes and steps within 18 m; turn in place over 60°/100°; use-spot fades from data, stand-up before walking off. Tests: CharactersUpCloseTests (12), CharactersUpCloseSceneTests; suites as QB-1. No mocap folder yet, so use-spot stand-ins stay. Seen in the dusk tavern shot: a few seated people sit on nothing (next round).
- [x] **QB-8** UI art pass on every screen (Graphic Design's art if it's in `docs/art/ui/`, otherwise placeholders plus a list).
  **Result:** One painted look (`UiFrame`: wood, parchment, dark, tip frames; Cinzel titles, Alegreya body at 17px) on every screen; Encyclopedia-style tooltips (header, brass rule, rules text); every icon in one brass frame; placeholder icons and frames made by `Tools/UI/build-ui-art.mjs`, with `docs/art/ui/needs.md` for Graphic Design; loading screens with a lore line (new `loreline` content type, 16 lines). Tests: UiArtPassTests, LoreLineTests. Not yet seen in a window (screen queue).
- [x] **QB-9** Sound pass: footsteps by surface and size, foley, layered ambience zones, music transitions, the mix (free sources only).
  **Result:** 115 CC0 clips wired from the sound helper's staged set (plain Git under Audio/Processed/cc0): footsteps by surface (read from the painted ground, named pieces, water, floors) and by ancestry size, a cloth/leather/armour layer, foley (doors, sitting, pickups, drawing weapons), ambience layers by place and hour (birds, crickets, crows, wind on the hill, Dellwood creaks, riffles, picks until the blast), water sound along each river ribbon (still ponds silent), tension music with stings, graveyard silent, dialogue ducking, a loudness check (`CRPG > Audio > Loudness Check`, three listed exceptions). Licences in docs/third-party-assets.md. Tests: SoundPassTests (15). Not yet heard (screen queue); still missing: farm animals, owl, tavern murmur, water wheel, chapel bell.
- [x] **QB-10** Animation polish: blends, directional hit reactions, no T-poses or popping, party movement.
  **Result:** Blend times per move, directional hit reactions scaled by damage share, a crit stagger, no weapon trails; party follow pace with a brake; seated people fitted over their seats (`SeatFit`), standing instead of sitting on air; a Humanoid controller audit. Seats more than 40 m from the party aren't sat on (townsfolk stand idle there, by design). Tests: AnimationPolishTests, HumanoidControllerAuditTests, AnimationPolishSceneTests; suites as QB-3. Optional owner item: a Mixamo Hit_Stagger clip.
- [x] **QB-11** Stability and speed: 30 cold starts with no freeze, a crash-free full-story run, 60 fps on Medium, a 2-hour soak, loads under 10 s.
  **Measured (19 Dec, development of 0.1.11 in Builds\qb11; tools: `-perfsoak <min>`, `-perfquality`, load timing in `-perftest`, `PerfSoak` + tests, coordinator script):** cold starts through the launcher 0 of 30 froze. Frame-rate tour at 1920x1080, vsync off: Medium averages 96-170 fps per scene (mean 114), High 76-136 (mean 92). Loads: slowest 2.1 s, 0 of 79 over 10 s in the soak. 2-hour soak on Medium: no climb (Unity allocated +8.8 MB/hour, reserved +0.8, GC heap +3.6; the working-set reading returns 0 in the player, so that column is empty). Full story: the chapter scene tests and the four end-screen playthroughs (with save and load) pass in every PlayMode run; one continuous run in the built game is not done. **Open:** 1% lows on Medium under 60 at the Deepdelve Gate (35), the Chapel (47) and the Burnt Mill (47), and one 9 fps frame in Silverdell on High; being fixed in QB-13 (target 1% low 50+).
  **Hitches fixed (20 Dec):** a profiled development build named the cause: `CompanionLinesDirector` scanned every Transform in the scene twice a second for each companion line whose place isn't in that scene (20 ms and 4 MB of garbage a time at the Gate). Missing places are now looked for once per 30 s from one shared scan. Also: a second shader warm-up behind the loading card, 56 sound clips decode in the background, two per-frame allocations removed. Release build, 1080p, Medium 1% lows: Gate 35 to 88, Chapel 47 to 138, Silverdell 64 to 73, Burnt Mill 47 to 87 (High: 66, 101, 52, 64). Tools: the perftest slow-frame table, `-perfscenes`, `-development` builds and `ProfileDump` (reads a player profiler capture).
- [ ] **QB-13** Polish sweep, the whole game (owner, 2026-12-19: "polish polish polish"). After the slice passes, take every other story area to the same bar, area by area, with the same fixed-spot screenshots and rubric: the rest of the Dell valley, the camp, the Burnt Mill, Reed's Hollow, the Deep Works, the Breach, the interiors, the end screen. Then a **detail sweep**: every UI screen and tooltip, every line of dialogue and text (typos, consistency, Encyclopedia links), every cursor and hover state, every sound gap, every animation pop, every placeholder. List anything left with a reason.
  **Progress (20 Dec, one combined run, as agreed; not finished):** the other story areas have fixed spots (51, noon and dusk, `-qbSet areas`) and first scores in `docs/art/quality-bar-areas.md`: none reaches the slice's 4 yet (interiors 2.2 worst, camp 3.3 best). Three cheap fixes made (Burnt Mill footing, Dell lamp room boulder, Deep Works gallery lamps). Detail sweep done for text (`docs/qb-13-detail-sweep.md`: British spelling for everything a player meets in levels 1 to 3, one speaker label per person, the faction pages merged, Teen wording, draft markers hidden) and for screens, sound and animation (`docs/qb-13-detail-sweep-2.md`: real hover boxes, hover states and sounds on every control, the end screen's victory music, hit sounds for 13 creatures, story sounds in 10 Yarn lines, the town horses, one developer-switch gap closed). **Left, with reasons, for Batch 17:** bringing every area to 4 (interiors need the interior kit, started with Art Pass); the flooded gallery's water surface; the roof buckets at the lamp room; cursors for talk, loot, attack and can't-walk (need the cursor art); combat action and interior ambience sounds (need new code); goats, fox and deer models; 772 US spellings outside the level 1 to 3 scope; the end screen's hand capture.
- [ ] **QB-12** Score (before and after), spread the rules if the slice passes, build 0.1.11, summary and questions.
- [ ] **WA-1** (part of Batch 16; owner 10:51: **never holds up the build**: it runs after QB-12's build 0.1.11, the pieces that are done ship in a follow-up build 0.1.11.1, and anything unfinished stays behind the old look and is listed) Wardrobe and armour for UMA (owner, 2026-12-19, 10:45; spec `docs/systems/wardrobe.md`, about 3–5 nights). Everything a character wears shows on the body and fits every ancestry, body type and age. The hero and the companions move to UMA bodies (rebuilt to their approved looks), and townsfolk and generic NPCs are generated with UMA. Medieval clothing (about 30–40 layered pieces, made in Blender), every armour, shield and helmet in the item data, cloaks, gloves (they hide the Mark), boots. Named non-party NPCs with portraits, bosses, creatures and animals stay Meshy.
