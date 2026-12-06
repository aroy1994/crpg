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

## [ ] B-1 Review fixes
Spec section "B-1". **Result:**

## [ ] B-2 Windows build check
Spec section "B-2". **Result:**

## [ ] B-3 Rules gaps (fatigue, sizes, detection, afflictions, grapple details, level-up 4–20)
Spec section "B-3". **Result:**

## [ ] B-4 Creature abilities
Spec section "B-4". **Result:**

## [ ] B-5 Spells pass 2
Spec section "B-5". **Result:**

## [ ] B-6 Feats and items pass 2
Spec section "B-6". **Result:**

## [ ] B-7 Hiding the Mark: collars and cloaks
Spec section "B-7". **Result:**

## [ ] B-8 Options menu and tutorial hints
Spec section "B-8". Screenshots. **Result:**

## [ ] B-9 Combat HUD in UI Toolkit
Spec section "B-9". Screenshots. **Result:**
