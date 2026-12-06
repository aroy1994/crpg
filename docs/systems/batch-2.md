# System Doc: Batch 2 (2026-12-06)

Work that doesn't need new owner decisions: review fixes, a Windows build check, rules and creature gaps, more spells/feats/items working, hiding the Mark, an options menu with hints, and the combat HUD moved to UI Toolkit.

**Run rules:** the same as "Overnight rules" in `docs/systems/overnight-1.md` (no waiting for an OK, no stopping to ask, "Questions for the owner" in each Result, push after every task, `[!]` and move on if blocked, AoN fact-checks, screenshots for UI tasks). Finish with `docs/batch-2-summary.md` in the same shape as `docs/overnight-1-summary.md`.

Where this spec says "PM default", the project manager chose it; build it with numbers in data.

---

## B-1 Review fixes (owner-approved 2026-12-06)
- **New games start in Silverdell** on the Ravensmoor road (spawn point there). The test scene stays reachable from a debug/menu option for tests.
- **Grey Company camp rest spot:** the camp allows resting (no interruptions).
- **Dream presentation:** much darker (the scene barely visible behind a deep violet vignette), HUD and toasts hidden while a dream plays; queued toasts show after it ends.
- **Silverdell hint line:** remove the test scene's "Combat: walk through the doorway…" hint from non-test scenes (hints become per-scene or come from B-8's hint system).
- **Light readout:** show the area's own light level and the party's carried light separately (e.g. "Darkness · Wren carries a torch").
- **Turn-order tiles:** long names (e.g. "Elite Hollow Banner Sergeant") shorten or scale to fit two lines at most.
- **Allies in encounters:** encounters can list creatures with a side (enemy / ally / neutral). Allies act on their own AI turns against enemies, don't count toward the XP budget and give no XP. The Grey Company veteran gets a test encounter where it fights beside the party.
- **Done when:** each fix shows in a screenshot or test; pushed.

## B-2 Windows build check
- Make a Windows (64-bit) player build with the Addressables content built first. Fix whatever stops it building or running.
- Run it: main menu → Quick Start → arrive in Silverdell → walk into the mine → a fight → save → quit → Continue loads it. Automate what you can (a smoke-test command-line flag that runs the route and writes a log), and run it.
- Test with and without the test DLC pack.
- Write `docs/building.md`: how to build, where the build goes, how to run the smoke test, known issues. Don't commit the build itself (add the output folder to .gitignore if needed).
- **Done when:** the build runs the route without errors in both pack setups; pushed.

## B-3 Rules gaps
From the 4-2h, 4-9, M7 Questions. Fact-check each on AoN.
- **Fatigued** condition (and rest clearing it); **sizes** in combat (space, reach, Grapple/Shove/Trip size limits, creatures' sizes from data).
- **Darkness and detection:** hidden and undetected applied fully (off-guard, guessing a square, flat checks); **Hide**, **Sneak** and **Seek** in combat; **Avoid Notice** uses Stealth against enemies' Perception DCs to decide who's spotted at the start of a fight; "enemies aware" uses Perception instead of a fixed 60 ft.
- **Afflictions:** poisons and diseases with stages, saves, onset and durations; apply them from items (poisons, Poisoned Lock trap), creature abilities and spells.
- **Grapple and Shove details:** a Grapple critical failure lets the target choose (AI picks); Escape works one effect at a time; Shove's follow-up Stride; Escape critical success's free 5-ft Stride; **Crawl**.
- **Hero points:** a reroll may also be offered on a success (setting, off by default); flat checks can be rerolled if the Remaster allows it (check the wording).
- **Locks:** repair or replace broken picks (buy at merchants; Repair activity if the rules allow).
- **Level-up choices 4–20** for the five first-release classes are all pickable in the level-up screen (e.g. the Fighter's weapon group at level 5), even though content stops at 3: rule 4.
- **Done when:** tests for each (level 1 and level 20 cases where relevant), status docs updated, pushed.

## B-4 Creature abilities
- **Creature spellcasting** (innate, prepared, spontaneous entries from stat blocks) using the M4 casting engine, with AI that picks sensible spells.
- **Creature reactions** (Reactive Strike and others in the first-release roster), **auras**, **flight** (real fly Speed; ghosts float over difficult terrain instead of using fly as land Speed), **hardness**, **incorporeal** rules (resistances, moving through walls if the engine can support it, else note).
- AI: use special actions when they're good (e.g. Grab after a hit, spells against groups).
- Re-check every 4-3g creature: clear `needsEngineSupport` where now built, update `docs/creatures-status.md`.
- **Done when:** every first-release creature fights with its real abilities or has a listed reason; a smoke test runs each one; pushed.

## B-5 Spells pass 2
- Go through the 125 still-flagged in-scope spells in `docs/M4-status.md` (cantrips, ranks 1–2, level 1–3 focus spells). Build every one the engine can now support (new conditions, darkness, afflictions, forced movement, sizes, creature systems), plus **summoning** (summoned creatures act on the caster's turn with their own actions per the Remaster rules), **illusions** that matter in combat, and light/darkness spells with M7.
- Exploration and utility spells: give them a working effect where there's a system for it (locks, traps, light, detection, dialogue checks), otherwise keep as narrative with a clear note.
- **Done when:** the status doc shows each spell's state; smoke test casts every working spell; pushed.

## B-6 Feats and items pass 2
- Same for the level 1–3 feats and level 0–4 items still flagged in `docs/4-11-status.md`: build everything the engine now supports (Hide/Sneak, Recall Knowledge (build it: a check against a creature's level-based DC that reveals weaknesses/resistances/a save), exploration and skill actions, forced movement, poisons, item activations, Assurance/Halfling Luck roll prompts).
- **Done when:** status doc updated, tests per group, pushed.

## B-7 Hiding the Mark: collars and cloaks
- Add original worn items (common, level 0–1, sold in Silverdell): a **high-collared coat** (`item.high-collared-coat`) and a **hooded traveling cloak** (`item.hooded-traveling-cloak`), both `hidesMark`. Grid sizes, Bulk, prices consistent with similar clothing in Player Core (fact-check comparable items).
- The Mark is on the player's **hand and wrist (PM default)**, so gloves hide it at Spreading and Marked; from **Claimed** it has spread up the arm to the neck, so it needs gloves **and** a collar or hood (data rule per stage).
- A Yarn function `mark_hidden()` and a Deception hook for conversations where someone looks closely.
- **Done when:** tests for the per-stage rule, items in a merchant, pushed.

## B-8 Options menu and tutorial hints
- **Options** (Esc menu and main menu), saved outside save files: **Graphics** (resolution, fullscreen/windowed, quality preset, vsync, frame cap), **Audio** (master, music, effects, voice, ambient sliders wired to an audio mixer even if there's no audio yet), **Controls** (rebind keys with the Input System, reset to defaults), **Gameplay** (difficulty from 4-8, hero point prompts default, combat speed for enemy turns, show roll breakdowns by default, autosave on/off, tutorial hints on/off).
- **Tutorial hints (PM default):** a `hint.*` content type (text, trigger, once only). Triggers: first time entering combat, first low-HP character, first rest, first locked door, first trap found, first dialogue check, first quest, first level up, first time the Mark shows. Shown as a small dismissible panel; a "Hints" list in the Journal to reread them. Write the text in plain words.
- **Done when:** every option applies and persists across restarts, hints fire once each, screenshots of Options and a hint, pushed.

## B-9 Combat HUD in UI Toolkit
- Replace the M2 IMGUI combat HUD with UI Toolkit, using `crpg.uss`, inside the O-1 layout: turn-order bar, action bar with the 3-action pips and reaction, action buttons (Strike, Stride, Step, spells, items, feats, Grapple/Trip/Shove/Escape, Hide/Sneak/Seek, Raise a Shield, Take Cover, Delay if it exists, End Turn), hover tooltips with costs and traits, the combat log (expandable, with full breakdowns), floating text, HP/condition display on portraits, hero point pips, and the target/range previews.
- Keyboard shortcuts for every action (shown in tooltips, rebindable through B-8).
- Keep it functional and clean; final art comes later. Keep the IMGUI code until the new HUD passes all PlayMode tests, then remove it.
- **Done when:** a full fight plays with only the new HUD, PlayMode tests pass, 2–3 screenshots, pushed.
