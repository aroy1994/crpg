# Batch 3: summary

All four tasks are done and pushed, in TASKS.md order. **Nothing is blocked.** Each task's full Result line in TASKS.md has the details. This page collects what you need to act on.

**Final test run:** EditMode 1189 passed. 1 was skipped: the hand-run save-fixture writer. PlayMode 52 passed, 0 failed. 23 were skipped: the editor-only screenshot captures, which were run separately.

## What got done

| Task | What it delivers | Commits |
|---|---|---|
| A-1 Art look test | A test scene, `Art_LookTest`, built from the four free packs (not in the build list). It has a torch-lit mine corner, a Silverdell street at dusk, the party of four animated and walking on the NavMesh, and Vance's spell effects. There are two lighting presets and a painted-look URP shader. Write-up: `docs/art-look-test.md`. Pack folders are git-ignored (EULA), and `docs/third-party-assets.md` says how to re-import them. | 4f321cf |
| A-2 Small fixes | <ul><li>Company name "Roy Games", with a one-time copy of the old data folder.</li><li>A light-orb toggle.</li><li>Cast Knock on locks.</li><li>A smooth dream vignette.</li><li>Short numbered turn-order names.</li><li>The More row centered.</li><li>The greybox builder keeps scene GUIDs.</li></ul> | a0e4bb0 |
| A-3 Rules gaps 2 | <ul><li>Delay.</li><li>Difficult and greater difficult terrain, with a `DifficultTerrainZone` scene component, terrain tags and ignore rules.</li><li>The fleeing and paralyzed conditions.</li><li>Clear Mind, Sure Footing and Sound Body: heightened lists and near-miss suppression.</li><li>Unimpeded Stride built. Fear now fully modelled.</li></ul> | f65ed38 |
| A-4 Feats and items pass 3 | <ul><li>Saves that know their effect's traits.</li><li>Forlorn, Unwavering Mien, Haughty Obstinacy, Feather Step, Rock Runner, Fast Recovery.</li><li>Darkvision Elixir (lesser, moderate), Antidote and Antiplague (lesser).</li><li>Status doc: feats 62 working / 126 flagged, items 248 / 143.</li></ul> | 70d9113 |

**Packages:** none added.

**ProjectSettings changes:** one, `companyName` = "Roy Games" (A-2, approved). Unity's SENTIS define was reverted before each commit.

**Save format:** additive only, so no version bump. Each party member gains an optional "keep a light orb up" field (A-2). Older saves load with it on, matching how they played.

**New content:**
- Conditions `condition.fleeing` and `condition.paralyzed` (A-3).
- New optional data fields:
  - `ignoresDifficultTerrain` on feats, heritages, items and creatures (A-3).
  - `saveRules` on feats and elixirs (A-4).
  - `vision` on elixirs (A-4).
  - Spell zones: `greaterDifficult`, `terrainTags` and `hindersFliers` (A-3).
  - Heightened spells can add `conditions` (A-3).
- New effect kinds:
  - The `free-movement` spell effect (A-3).
  - The `fastAfflictionRecovery` feat effect (A-4).

**Engine changes worth knowing about** (outside each task's own scope):
- Movement cost is now terrain-aware everywhere: Stride, Step, Crawl, Sneak, free Strides, Sudden Charge and AI approach all use one path-cost function (A-3).
- Counteracting can now *suppress*. An effect that would have been ended 2 ranks lower is set aside until the start of the caster's next turn, with its duration paused (A-3).
- Spell saves now see the spell's traits, and affliction saves see the affliction's kind. Rules stays Unity-free: the Rules assembly gets a hook (`Creature.AfflictionSaveModifiers`), and the Game assembly fills it (A-4).
- Exploration lighting and combat vision both read a drunk darkvision elixir (A-4).

## Questions for the owner

Each question records a default I chose instead of stopping. Tell me which ones to change.

### A-1
1. The paid-pack shortlist is in your design docs, which I can't read. The write-up gives criteria instead: paste the list if you want each pack assessed.
2. I modelled Vance with the male body. Tell me if it should be the female body.
3. The free motions have no casting clip, so Vance uses the talk gesture as a stand-in.
4. Near walls are left out (a cutaway). Is that the treatment you want for interiors, or wall fading and cutouts?

### A-2
1. Knock's +4 lasts while the party is at the lock and isn't saved. We don't track exploration time to the minute.
2. Knock's own Thievery check is allowed without thieves' tools.
3. The light orb defaults to off for new characters.

### A-3
1. The level scenes have no difficult terrain areas yet. Should I add rubble or mud patches to the greybox mine scenes? That means a scene rebuild.
2. Difficult terrain is measured along the straight line of a move, not the bent walking path.
3. After a Delay, frightened drops at the end of the returned turn, not when you Delay.
4. Should the next batch build spell reactions? They would unlock 10 flagged spells, including the cleric's Protector's Sacrifice.
5. Unimpeded Stride also frees you from restrained, because restrained includes immobilized.

### A-4
1. Haughty Obstinacy treats a listed set of spells as "taking control": Command, Charm, Dominate, Suggestion and Subconscious Suggestion. Is a list in the feat's data OK, or should spells carry a "controls" marker?
2. Unwavering Mien shortens only foes' spell effects, and its sleep bonus covers only spell saves.
3. Fast Recovery's stage drops and its resting bonus share one flag.
4. Still flagged:
   - Arsenic (ingested: there's no way to dose food or drink).
   - Belladonna (no confused condition).
   - Leadenleg (afflictions can't apply a Speed penalty yet).
   - Bottled Catharsis (elixirs can't counteract yet).
   - The Recall Knowledge feats (free or reaction uses, Lore, identification).
   - Watchful Halfling (needs Sense Motive and Aid).
   - The Treat Disease and Treat Poison feats (those actions don't exist yet).

   Good candidates for a pass 4: a confused condition, Treat Poison and Treat Disease, and spell reactions.

## Decisions Log suggestions

- **Batch 3 art:** the painted-look shader is recommended for characters (A-1). Third-party pack files stay out of the public repo.
- **Data folder:** the company name is "Roy Games", so the data folder is `AppData/LocalLow/Roy Games/CRPG`. Saves stay in `Documents/CRPG/Saves`.
- **Difficult terrain** follows the Remaster "Ignore Difficult Terrain" rule: ignoring it still leaves greater difficult terrain costing like difficult.
- **Save rules** are data on feats and elixirs, keyed on effect traits. New content should give its effects accurate traits (emotion, mental, sleep, poison...) so these rules apply.
