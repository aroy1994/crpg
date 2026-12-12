# Backlog

**Claude Code: do not work from this file.** It's the project manager's list of every task we know is coming, in build order. Tasks move into `TASKS.md` (with a full spec in `docs/systems/`) when it's their turn. Work only from `TASKS.md`.

Each entry lists what the task covers, what it depends on, and what must be decided before its spec is written.

---

## Phase 4: Architecture foundations (after the rules engine)

### 4-3 Content data (spec ready: `docs/systems/content-data.md`)
- **Decided:** JSON files; everything for levels 1–20 for the 5 first-release classes (all class feats, all reachable spells, all ancestry/general/skill feats for 4 ancestries); Claude Code writes descriptions in its own words; ~10 reskinned backgrounds; PF2e creatures renamed plus originals; full equipment and runes at every item level.
- **Split into:** 4-3a format and loader (first) → 4-3b classes → 4-3c ancestries, heritages, backgrounds → 4-3d feats → 4-3e spells → 4-3f equipment → 4-3g saints, factions, companions, first creatures. 4-3b–g can run alongside the milestones.
- **Depends on:** 4-2.

### 4-2h Rules engine follow-ups
- **Covers:** pieces 4-2 flagged as not yet modelled: the blinded condition (part of unconscious), stunned with a duration, grabbed/restrained action limits (flat checks, no attacks), armor check penalty and Strength requirement (needs item data), attribute boosts at levels 5/10/15/20 (done in 4-3b); using a specific weapon with the favored-weapon or chosen-group proficiency rank (from 4-3b).
- **Depends on:** 4-3a (items and class data). Can be folded into 4-3b/4-3f where it fits.

### 4-11 Feat and item effects for levels 1–3 (queued after M3)
- **Covers:** making the level 1–3 feats and item level 0–4 consumables/magic items work in the engine and combat (most are flagged `needsEngineSupport` after 4-3d/4-3f), including the reaction system (Reactive Strike, Shield Block), potions, Treat Wounds and Battle Medicine.
- **Later:** the same pass for each new level band as DLC arrive.

### 4-6 Player standing framework (queued in TASKS.md; spec: `docs/systems/story-systems.md`)
- **Covers:** one system for Good/Evil and Law/Chaos scores, the hidden Mark score, faction reputation, individual reputation and companion approval. Words shown to the player ("Friendly", "Uneasy"), rival-faction reactions, and companion reactions to morality drift. Any dialogue line or quest can read or change any score the same way.
- **Depends on:** 4-3 (factions and companions as data).
- **Decide first:** score ranges and the thresholds behind each word; rival pairs; Mark score thresholds and effects; companion warning/leave thresholds. (Open items in the Decisions Log.)

### 4-7 Story flags (queued in TASKS.md; spec: `docs/systems/story-systems.md`)
- **Covers:** one global store of named choices (e.g. `flag.spared_harwick`) that any content pack can read and write; flags have permanent IDs; main-story DLC can check the previous chapter's ending flags.
- **Depends on:** 4-3 (IDs).
- **Decide first:** flag naming convention.

### 4-4 Save system (queued in TASKS.md; spec: `docs/systems/story-systems.md`)
- **Covers:** versioned saves that carry forward across DLC: character, party, inventory, scores (4-6), story flags (4-7), quest states, current area. Old saves must load in newer versions (migrations). Multiple save slots, quicksave, autosave.
- **Depends on:** 4-3, 4-6, 4-7.
- **Decide first:** save format (proposal: JSON with a version number); number of slots; autosave points.

### 4-5 Dialogue (Yarn Spinner) (queued in TASKS.md; spec: `docs/systems/story-systems.md`)
- **Covers:** install Yarn Spinner (pre-approved); connect it to skill checks (rolled by the rules engine), story flags, player standing, and **[The Mark]** whisper lines; companion interjections.
- **Depends on:** 4-2, 4-6, 4-7.
- **Decide first:** how checks show in dialogue (e.g. "[Diplomacy DC 15]"); whether failed checks can be retried.

### 4-8 Encounter builder
- **Covers:** encounters defined by a PF2e XP budget and a level type (fixed, or scaled with a min and max level). Scaling uses elite/weak templates and adding or removing creatures. Under-level warning for side content.
- **Depends on:** 4-2, 4-3.
- **Decide first:** default difficulty per encounter type; whether there's a player-facing difficulty setting.

### 4-9 Hero points
- **Covers:** hero points (gain, spend to reroll, spend all to avoid death).
- **Depends on:** 4-2.
- **Decide first:** how the game awards them (per session doesn't apply to a video game; proposal: at story milestones and rests).

### 4-10 Content packs (Addressables)
- **Covers:** install Addressables (pre-approved); the base game as the first content pack; loading packs at startup; engine code never assumes which packs exist.
- **Depends on:** 4-3.
- **Decide first:** nothing major; follow the 1l rule (DLC continue one save).

---

**Overnight batch 1 (queued 2026-12-05, spec `docs/systems/overnight-1.md`):** O-1 HUD fix, 4-2h, 4-9, 4-3g, 4-8, 4-10, M7, M5, M8a (greybox). M6 is mostly covered by 4-4 plus M5's quest saves.

## Phase 5: Milestones (the playable game)

### M1 Movement on a test map (done 2026-12-05)
- **Covers:** a 3D isometric camera at a **fixed angle** (pan and zoom, no rotation; Owlcat Pathfinder style), click-to-move with pathfinding on a simple test map, party of up to 4 following the leader, selecting characters.
- **Depends on:** 4-1. (Can start in parallel with 4-3 onward.)
- **Decide first:** camera angle and zoom range; Unity NavMesh vs another pathfinding approach; placeholder art from the Asset Store.

### M2 One turn-based fight (queued in TASKS.md; spec `docs/systems/m2-combat.md`)
- **Covers:** start combat, roll initiative, turn order UI, 3-action bar, movement measured in feet with a range preview, Strike with attack roll breakdown, enemy turns with basic AI, end of combat.
- **Depends on:** M1, 4-2, 4-3 (creatures and weapons).
- **Decide first:** enemy AI depth for the first release; how much of the roll breakdown to show by default.

### M3 Character creation, character sheet, leveling and inventory (queued; spec `docs/systems/m3-characters.md`)
- **Character creation (decided CG-1 to CG-6):** step-by-step flow (ancestry → heritage → background → class and subclass → attribute boosts → skills → starting feats → saint for Clerics / spells for casters → appearance → portrait → name) with a running character sheet beside each step; appearance from **presets** (head, hair, body, colors) that fit Asset Store character kits, no sliders; a set of **painted portraits** plus the option to use your own image; morality starts **True Neutral, hidden**; **4 quick-start pre-builts**, one per first-release class; **respec for a fee** at a trainer in Silverdell.
- **Character sheet and leveling:** full sheet (stats, skills, feats, spells, conditions, morality label, the mark); level-up screen with feat, skill, boost and spell choices; levels 1–3 playable (engine supports 1–20).
- **Inventory and equipment:** party inventory, equipping weapons, armor and shields, runes, consumables, shops and gold, loot.
- **Depends on:** M2, 4-3b, 4-3c, 4-3f (and 4-3d/4-3e for feat and spell picks).
- **Inventory decided (2026-12-05):** **Diablo-style grid**; **Bulk encumbrance on** (standard PF2e rules); **per-character inventories plus a shared party stash**.

### M4 Spellcasting (queued with 4-3e; spec `docs/systems/m4-spellcasting.md`)
- **Covers:** prepared casting (Cleric, Wizard) and spontaneous casting (Sorcerer), spell slots, cantrips, focus spells, spell targeting and areas, saves against spells.
- **Depends on:** M2, M3, 4-3.
- **Decided (M4-1 to M4-4):** area previews on the ground; Prepare Spells screen on rest; saves in the combat log; out-of-combat casting. All spells are in the data (4-3e); effects built for cantrips and ranks 1–2 first.

### M5 Dialogue, quests and story systems
- **Covers:** dialogue UI, quest log, story flags, player standing in action (morality, Mark score, reputation, approval), companions joining and leaving, [The Mark] whispers and dream bargains on rest, the inquisitor's suspicion track.
- **Depends on:** 4-4, 4-5, 4-6, 4-7.
- **Decide first:** quest log design; how dreams play out (scene vs dialogue).

### M6 Save and load in play
- **Covers:** save/load menus, autosave, saves surviving a game update.
- **Depends on:** 4-4, M5.

### M7 Exploration and resting
- **Covers:** searching, traps and secret doors (Perception checks), locks (Thievery), rest and healing, the dream-bargain trigger on rest, light and darkness in the mine.
- **Depends on:** M1, M2, 4-2.
- **Decide first:** how resting works (anywhere vs safe spots; time pressure).

### M8 Vertical slice content
- **Covers:** Silverdell (Old Dell, the Diggings, outskirts), the Deepdelve mine's three levels, all first-release NPCs, the three companions with joining scenes, the main quest through the slice ending, side quests, encounters, loot, and the cliffhanger.
- **Depends on:** everything above.
- **Decide first:** side quest list; encounter list and monster roster; art and audio plan.

### M9 Polish and first release
- **Covers:** main menu, options (graphics, audio, controls), tutorial hints, bug fixing, performance, a Windows build.
- **Depends on:** M8.

---

## Polish and fixes found in review
- **(Fixed in O-1)** **UI overlap (M4 screenshot):** the Prepare Spells title overlaps the selection readout (top left) and its Cancel button overlaps the Inventory button (top right). Screens should hide or sit below the HUD.
- **Saint avatars:** the Avatar spell's forms are tied to Paizo gods; each saint needs its own avatar form before Avatar is castable.

- **From overnight batch 1 review (2026-12-06):**
  - **Owner approved:** new games start in Silverdell on the Ravensmoor road; the Grey Company camp gets a rest spot; all worn gloves hide the Mark; suspicion +2/day and mine interrupts 15/30/45% kept; the small rules shortcuts in `docs/overnight-1-summary.md` stay for now.
  - Dream presentation is too faint: the scene stays fully visible and quest toasts show over the dream. Make the dream screen darker and hide toasts/HUD during it.
  - Silverdell still shows the test scene's hint line ("Combat: walk through the doorway into the north room…").
  - The area readout says "Bright light" in the dark mine when a party member carries a torch; show the area's own light level and the carried light separately.
  - Long "Elite …" names wrap to three lines on the turn-order tiles.
  - Allied stat blocks (Grey Company veteran) always spawn as enemies; add an ally/neutral side to encounters.
  - No full Windows player build has been made and run yet, so Addressables loading in a build is untested. Do one build-and-run check.
  - The Brood Horror (level 5) is built but unused; keep for later or a side encounter.
  - Trapped miners, Tobs's hiding place and the evidence room are labels only (M8 content).
  - ~~Follow-ups listed in `docs/overnight-1-summary.md` "Questions for the owner" (fatigued condition, darkness off-guard, Avoid Notice detection, afflictions, Shove's follow-up Stride, sizes in combat, Fighter weapon-group pick at level 5).~~ Done in B-3.

- **From Batch 2 review (2026-12-06):**
  - **Owner approved:** company name **Roy Games** (Player Settings); plain work gloves kept; summons stay automatic for now; add an on/off toggle for the Light cantrip; add a "Cast Knock" button on locks; all other Batch 2 defaults stay.
  - The dream vignette shows stepped rounded-rectangle bands; use one smooth radial gradient (a shader or a single soft texture).
  - Combat HUD: enemy names are cut to "Hollow Ban…" on the turn-order tiles (show a short name or number them "Cutthroat 1"); the "More" row sits off-center with an empty left half.
  - The greybox builder should keep scene GUIDs when it rebuilds a scene.
  - B-2: set the company name to Roy Games in Player Settings (approved ProjectSettings change).
  - B-8: create `Assets/Resources/Audio/GameMixer.mixer` with the five exposed volume parameters (a 2-minute editor step).

- **From Batch 3 review (2026-12-12), owner decisions:**
  - Painted-look shader on every character (Polytope parts) in gameplay scenes.
  - Walls between the camera and the party **fade out** (Owlcat-style) instead of being cut away.
  - **No paid assets for now.** Free packs plus Blender (driven by Claude Code from scripts) fill the gaps: props, Elder Age stonework, kit variations, and cleanup.
  - Add rubble and mud difficult-terrain patches to the greybox mine scenes.
  - Next rules pass: spell reactions, confused condition, Treat Poison and Treat Disease.

## Not yet scheduled
- Level bands for later DLC, and which classes and ancestries unlock in which release.
- Companion banter writing.
- Art direction and audio direction docs.
