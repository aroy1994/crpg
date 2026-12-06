# System Doc: Overnight Batch 1 (2026-12-05)

Nine tasks for one long unattended run: a HUD fix, rules follow-ups, hero points, first-release creatures, the encounter builder, content packs, exploration and resting (M7), quests and story in play (M5), and a greybox of Silverdell and the mine (M8a).

The owner asked for a long run while he sleeps. **Where this spec says "PM default", the project manager chose it without the owner; build it as written, keep every number in data, and the owner may change it in the morning.**

## Overnight rules (these override the "wait for an OK" step for this batch only)
1. Work through the tasks in TASKS.md order without waiting for approval. For each task, write your plan as the first lines of its first commit message (or a short `docs/plans/<task>.md`), then build.
2. **Don't stop to ask.** When something is unclear, choose the most reasonable option that fits CLAUDE.md, this spec and the Decisions Log, and list it under **"Questions for the owner"** in that task's Result line.
3. **Packages:** only Addressables (pre-approved) may be added. **ProjectSettings:** only the minimum a task needs (e.g. Addressables settings, a new layer or tag); list every change in the Result line. **Never delete or rename existing assets or content IDs**; deprecate instead.
4. Commit after each step, run all tests before marking a task done, **push after every finished task**.
5. If a task is blocked, mark it `[!]` with the reason and **move on to the next task** rather than stopping the run.
6. Fact-check every rules number on the Archives of Nethys (Remaster) as CLAUDE.md requires; never copy its text.
7. Screenshots: 1–3 for each M task (M7, M5, M8a) and for any task with new UI, as `docs/screenshots/<task>-<n>.png`.
8. At the very end, write `docs/overnight-1-summary.md`: what got done, what's blocked, every "Questions for the owner", and anything for the Decisions Log.

---

## O-1 HUD and screen layering fix (small, do first)
From the M4 review: the Prepare Spells title overlaps the selection readout (top left) and its Cancel button overlaps the Inventory button (top right).
- Full screens (Prepare Spells, character sheet, inventory, Save/Load, level-up, etc.) either hide the HUD corner readouts while open or sit inside a safe area below them. Pick one rule and apply it to **every** screen through a shared base/layout, not per screen.
- Check each screen at 1920×1080 and 1280×720.
- **Done when:** no overlap on any screen at both sizes; a screenshot of Prepare Spells.

## 4-2h Rules engine follow-ups
From earlier Result lines. Fact-check each on AoN.
- **Blinded** (including as part of unconscious), **dazzled** if missing, and what they do to Perception, targeting and flat checks (concealed/hidden targets).
- **Stunned with a duration** (stunned N vs stunned for a time), and **slowed** interplay.
- **Grabbed and restrained** limits: off-guard/immobilized, flat check for manipulate actions where the rules require it, escape actions (Escape with Athletics/Acrobatics/unarmed attack). Add the **Grapple** action (Athletics vs Fortitude DC) and **Escape** to the combat action bar. Also **Trip** and **Shove**, since forced movement is a common 4-11 blocker: Shove moves the target 5 ft (10 ft on a crit) without triggering reactions; Trip makes the target prone.
- **Favored weapon / chosen group proficiency:** a weapon uses the rank the class grants for that specific weapon or group (cleric's favored weapon, fighter's weapon group) when it's higher.
- Revisit `docs/4-11-status.md` and `docs/M4-status.md`: un-flag anything that only needed these.
- **Done when:** tests for each condition and action (level 1 and level 20 cases), statuses updated, pushed.

## 4-9 Hero points (PM default)
- Each **player-controlled character** (main character and companions) holds 0–3 hero points. Creatures don't use them.
- **Gain:** a new game starts each character at 1. After a full rest (8 hours, see M7), anyone below 1 goes up to 1. Story milestones give +1 to every party member via a Yarn command `<<hero_point>>` and a quest reward field (M5). All amounts in `settings` data.
- **Spend 1:** reroll a check you just rolled and take the second result (it has the fortune trait; check how it interacts with other fortune effects).
- **Spend all (at least 1):** the Remaster's Heroic Recovery. **Fact-check the exact Remaster wording** on AoN (when it can be used and what happens to dying, wounded and consciousness) and follow it.
- **UI:** pips on each portrait. After a party member **fails or critically fails** a check (attack roll, save, skill check), a small prompt offers "Reroll (1 Hero Point)" / "Keep". A per-character toggle on the sheet, "Ask to use hero points" (on by default), turns the prompt off. Heroic Recovery is offered when a character would reach dying, with the same toggle.
- Save hero points in the save file (bump `saveVersion` only if the format needs a migration; add the migration and keep the v1 fixture loading).
- **Done when:** gain/spend/recovery work in combat and dialogue checks, tests pass, pushed.

## 4-3g Content data: first-release creatures and remaining factions
- **Factions:** add the six not yet built, inactive in the first release but present as data: `faction.greenwardens`, `faction.collegium`, `faction.hedge-mages`, `faction.house-fennimore`, `faction.crown-assessors`, `faction.crowned-circle`. Keep each description to 2–3 sentences:
  - Greenwardens: old-faith druids and hedge-witches who keep the deep woods wild; hunted by the Order of the Pyre. Leaning: good/chaotic. Rival: Order of the Pyre.
  - Collegium: the arcane guild that issues magic licenses; wants a monopoly on arcane magic and Elder Age lore to study; very interested in the broken prison. Leaning: lawful. Rival: hedge mages.
  - Hedge mages: unlicensed arcane casters, a loose network trying to work without the Collegium or the Pyre catching them. Leaning: chaotic. Rival: Collegium.
  - House Fennimore: a banking family that lends to everyone and wants control of the silver through debt; holds many Free Lords' debts. Leaning: neutral.
  - Crown Assessors: the Emperor's tax men, after the Emperor's share of the silver; thin on the ground, easily bribed or bullied. Leaning: lawful.
  - Crowned Circle: the secret cult of the heretic St. Morwen, hungry for power; the Prisoner's first eager servants. Leaning: evil. Rival: the Church.
  - Add the rival links on both sides (the Order of the Pyre, the Church).
- **Creatures (PM default roster):** PF2e Remaster creatures (Monster Core preferred) of **level −1 to 5**, renamed and re-described for our setting where the original name is Paizo setting-specific, numbers unchanged. Cover the slice's needs:
  - **Mine vermin and cave life:** rats/giant rats, centipedes, cave spiders, a slime/ooze, bats.
  - **People:** Hollow Banner bandits in several roles (thug, archer, cutthroat exists, a sergeant/leader, a hedge-caster), Blackwood men-at-arms and a knight/officer, a Grey Company veteran (ally stat block), Order of the Pyre zealots and an inquisitor-level stat block for Rook (story fights only).
  - **The Breach:** ghostly Vigil wardens (incorporeal undead, use a ghost/spirit stat block), twisted creatures from the Prisoner's passing (pick a few aberrations or fiends that fit; reskin as "the Touched"), a stone guardian/construct for the prison halls, and one level 4–5 final encounter creature for the slice ending (choose something suitable; note it under Questions).
  - Original creatures only where nothing fits; build them with the GM Core creature-building tables and say so.
- Each creature: full stat block as data (all fields the combat engine reads), traits, abilities modelled where the engine supports them, else `needsEngineSupport` with a reason; Teen-safe descriptions in our own words.
- Add a `docs/creatures-status.md` table: ID, source creature and level, what works, what's flagged.
- **Done when:** all load with zero validator errors, a smoke test spawns each one in a fight and runs AI turns without errors, pushed.

## 4-8 Encounter builder (PM default)
- An **encounter** content type (`Data/Encounters/`, `encounter.*`): creatures and counts, placement hints, level type **fixed** or **scaled** (with `minLevel`/`maxLevel`), intended threat (trivial/low/moderate/severe/extreme), optional story flag conditions.
- Use the PF2e XP budget (Remaster GM Core tables; fact-check) with party-size adjustment.
- **Scaled encounters** match the party's level inside the min–max range by applying elite/weak adjustments and adding or removing creatures from an allowed list to reach the target budget, never above the max. Below the minimum: no scaling down, and the player gets a warning when entering the area/encounter ("This area is dangerous for your level").
- **PM default threat by type:** main story fights moderate, bosses severe, side content low–moderate, filler trivial (writers set it per encounter; these are the documented guidelines).
- **Difficulty setting (PM default):** Story (enemies get the weak adjustment), Normal (default), Hard (enemies get the elite adjustment). Changeable at any time from the Esc menu → Options (create a minimal Options screen if none exists). Saved.
- A debug tool or editor menu that shows an encounter's budget and the adjusted roster for a given party level.
- **Done when:** tests for the budget math (party of 4 and 3, levels 1 and 20), scaling up/down inside the range, the warning, the difficulty setting; the test scene's bandit fight becomes an encounter asset; pushed.

## 4-10 Content packs (Addressables)
Install Addressables (pre-approved). Follow decision 1l (DLC continue one save) and rule 8.
- The **base game is a pack** (`pack.base`): its content data and (later) its scenes, art and Yarn scripts are an Addressables group or set of groups with a manifest (pack ID, version, display name, required packs).
- At startup the game finds every installed pack (by manifest), loads their content into the one registry, and reports conflicts (two packs defining the same ID is an error unless one explicitly overrides with a declared `overrides` list).
- The save already lists packs and versions (4-4): fill it with real values, and keep the missing-pack behavior.
- A **test DLC pack** (`pack.test-dlc`) in the project with a couple of items, a flag and a creature, which can be included or excluded from a build/play-mode setting to prove nothing assumes it exists, and that a save made with it loads without it (keeping its data).
- Editor play mode must still work without a full Addressables build each time (use the editor's fast mode or an equivalent).
- **Done when:** the game runs with only the base pack and with base + test DLC; tests for discovery, conflicts and the save round-trip; build instructions in `docs/content-packs.md`; pushed.

## M7 Exploration and resting (PM defaults)
- **Areas:** an `area` content type (`area.*`): display name, scene, light level default, `restAllowed`, `restInterruptChance` (0–1), side-content `minLevel`/`maxLevel` for the 4-8 warning, ambient settings later.
- **Resting:** "Rest" button out of combat when no hostile creature is aware of the party. A full rest is 8 hours on the party clock: HP by the Remaster resting rules (fact-check), spells and focus points refreshed, daily items reset, hero points topped up (4-9), conditions that end with rest. In areas with an interrupt chance, roll once: an interruption starts a data-defined encounter (from the area's list) and the rest doesn't complete. **No rations or supplies (PM default)**; a data switch for later. Hook for M5 dreams after a rest completes.
- **Exploration activities:** each character picks one (shown on the portrait): **Search** (Seek for hidden things as you move at half speed), **Avoid Notice**, **Defend** (Raise a Shield at combat start), **Scout** (+1 initiative to the party), **Detect Magic** (if they have it), **Follow the Expert**, or none. Fact-check each on AoN and implement the effects that matter here.
- **Hidden things:** traps, secret doors and hidden caches with a Perception DC; characters with Search get a secret check when within range; found things get highlighted. Traps: a trap content type with stealth DC, disable (Thievery DC, actions), trigger, effect (damage/save/condition); start with 2–3 simple hazards from GM Core (fact-check).
- **Locks:** Pick a Lock (Thievery, thieves' toolkit) with simple/average/good locks; Force Open (Athletics); keys as items.
- **Light and darkness:** zones with bright/dim/darkness; **darkvision and low-light vision** from ancestry/heritage data; torches and other light sources held in a hand with a radius; PF2e effects of dim light and darkness on seeing (concealed/undetected) wired into targeting and Perception; a party "light" indicator. The mine is dark by default.
- **Test content:** a test dungeon room in the test scene with a trap, a secret door, a locked chest, a dark section and a rest spot with an interrupt chance.
- **Done when:** everything above works in the test scene, tests for each rule, 1–3 screenshots (darkness with a torch, a found trap), pushed.

## M5 Quests, companions and story in play (PM defaults)
Builds on 4-4 to 4-7 (dialogue, standing, flags and saves already exist).
- **Quests:** a `quest` content type (`quest.*`): title, giver, category (main/side/companion), stages each with journal text and objectives, optional rewards (XP, coins, items, standing changes, hero point). Yarn commands `<<quest_start id>>`, `<<quest_stage id stage>>`, `<<quest_objective id obj>>`, `<<quest_complete id>>`, `<<quest_fail id>>`, functions `quest_state(id)`, `quest_stage(id)`. Quest state goes in the save's quest section (with a migration if needed).
- **Journal (PM default):** a Journal screen (J key) with Active / Completed / Failed tabs; each quest shows its giver, current objectives as a checklist, and its journal entries in order (newest first). A short toast when a quest starts, updates or ends. No map markers yet.
- **Companions joining and leaving:** `<<join_party id>>`, `<<leave_party id>>` (story leaving, used by the confrontation outcome), and a **party screen** to swap active companions while the party is at a designated rest/camp point (party max 4; waiting companions stay at the camp and don't gain approval from choices they didn't witness; they still get XP).
- **Confrontation hook:** S-6's `CompanionConfrontation` event starts that companion's confrontation Yarn node (by convention `<companionShortName>_Confrontation`); test versions only.
- **Dreams (PM default):** after a completed rest, if an eligible dream exists (data: Yarn node, conditions on Mark stage/flags/quests, once only, priority), it plays as **dialogue in a dream presentation**: the screen fades to a dark violet vignette, no party portraits, the [The Mark] speaker styling; offers inside use the existing `<<mark ...>>` commands. One test dream.
- **Inquisitor's suspicion (PM default):** a new standing value `standing.suspicion` (0–100, hidden) in the 4-6 framework, stages Unaware (0–24) / Curious (25–49) / Suspicious (50–74) / Hunting (75+). It rises when the mark is visible (Spreading or higher and not hidden) in town, a small set amount per day (data), and via content commands; Yarn function `suspicion_stage()`. Hiding the mark: a worn-item slot check (gloves/high collar items get a `hidesMark` flag) plus a Deception option content can call. Rook's dialogue and the hunt are M8 content.
- **Test content:** a short test quest chain in the test scene (start from the gate sergeant, two objectives, a choice with standing changes, completion reward), a companion joining and being swapped at a camp point, a test dream on rest.
- **Done when:** the test chain plays start to finish and survives save/load at every stage, tests for each command and the journal model, 1–3 screenshots (journal, dream), pushed.

## M8a Greybox of Silverdell and the Deepdelve mine
Layout only, so later art and content have a place to go. Read `docs/world/starting-town-and-dungeon.md` and `docs/world/companions.md`.
- **Scenes:** `Silverdell` (Old Dell, the Diggings and the outskirts as one scene if performance allows, otherwise split) and three mine scenes `Mine_UpperWorkings`, `Mine_DeepWorks`, `Mine_Breach`. Placeholder primitives (ProBuilder is not installed; use primitives/meshes already in the project) with world-space labels for each building/room, a navigable NavMesh, and the M1 camera.
- **Places to block out:** Thorne Manor, Chapel of St. Wendel, mill, village green (Old Dell); Lucky Strike tavern, assay house, Fennimore counting-house, Deepdelve Compact guildhall, market, mine gate (Diggings); road to Ravensmoor, the deep woods' edge, the Grey Company camp (outskirts). Mine: collapsed tunnels and a trapped-miners area and Tobs's hiding place (Upper Workings); flooded galleries and the Hollow Banner hideout with an evidence room (Deep Works); Elder Age stone halls, broken wards and a final chamber (Breach).
- **Area data** (M7's `area` type) for each, with rest rules (town: rest at the Lucky Strike only; mine: rest allowed with interrupt chances rising deeper) and light (mine dark).
- **Exits and travel:** area exits between town districts and the mine gate → each mine level, with spawn points; transitions autosave (4-4).
- **NPC markers:** a placeholder figure with a Talk interactable for each key person in the town doc (Lady Thorne, Brunna Ironvein, Osric Penn, Sir Garrick Vane, Father Tobin, Captain Hale, Rook and Vance placed but inactive until content says so), each with a one-line placeholder Yarn node. Add `individual.*` data for any of them who don't have it yet (no starting standing changes).
- **Encounter markers:** place 4-8 encounter assets using 4-3g creatures where the town doc says enemies are (vermin and saboteurs in the Upper Workings, Hollow Banners in the Deep Works, Vigil ghosts and the Touched in the Breach); fixed level, level 1–3 per the slice plan; trivial to moderate, with a severe final encounter.
- **Lighting:** a moody placeholder lighting pass per the art direction (stylized, hand-painted, moody), dark mine with light sources from M7.
- **Done when:** you can walk from Silverdell into the mine and down to the Breach's final chamber, every key person can be talked to, every encounter can start, saves work across scenes, 2–3 screenshots (town overview, a mine level), pushed.
