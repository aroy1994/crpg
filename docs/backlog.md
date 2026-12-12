# Backlog

**Claude Code: do not work from this file.** It's the project manager's list of what's left, in rough build order. Work only from `TASKS.md`. Updated 2026-12-12.

## Done (details in the Decisions Log and each batch's summary)
- **Phase 4 foundations:** 4-1 structure, 4-2 rules engine (and 4-2h follow-ups), 4-3 content data (classes, ancestries, feats, spells, equipment, saints, factions, companions, creatures), 4-4 saves, 4-5 dialogue (Yarn Spinner), 4-6 player standing, 4-7 story flags (IDs like `flag.harwick-spared`), 4-8 encounter builder, 4-9 hero points, 4-10 content packs, 4-11 feat and item effects.
- **Milestones:** M1 movement, M2 combat, M3 characters, M4 spellcasting, M5 quests and story in play, M6 save/load in play (covered by 4-4 and M5), M7 exploration and resting, M8a greybox.
- **Batches 1–3:** HUD layering, Windows build and smoke test, rules gaps, creature abilities, spells/feats/items passes, hiding the Mark, options and hints, UI Toolkit combat HUD, art look test, small fixes.
- **Review fixes done:** dream screen, test hint line, light readout, turn-order names, allies in encounters, Windows build check, Roy Games company name, Light toggle, Cast Knock, smooth vignette, scene GUIDs kept, fading walls, mine terrain patches.

## In progress
### M8 Vertical slice content (Batch 4: `docs/systems/batch-4-story.md`)
- T-1 fading walls ✅ · T-2 Blender kit and world dressing ✅ · T-3 the opening ✅ · T-4 town story · T-5 the mine · T-6 the Breach and finale · T-7 companion quests and banter · T-8 side quests · T-9 balance and full playthrough.
- Plus the docs-review fixes and owner decisions of 2026-12-12 (spec section "Review fixes"), including the Ashen Order rename (display names only), the Mark retune and three more active factions.

## Next
### Rules and content passes
- Spell reactions (unlocks about 10 flagged spells, including Protector's Sacrifice), the confused condition, Treat Poison and Treat Disease actions.
- Remaining flagged spells, feats and items (see `docs/M4-status.md`, `docs/4-11-status.md`).
- Saint avatars: the Avatar spell needs our own form for each saint before it's castable (rank 10; not urgent).
- Confirm the saints' domains "duty", "repose", "soul" and "toil" are Remaster domains on the Archives of Nethys, and that their focus spells are the Remaster versions.
- Bestiary lore and local names for the built creatures not yet covered (cave spiders, slime, bats, stone guardian, Ashen zealots, Hollow Banner hedge-caster, Grey Company veteran), or confirm they aren't placed.

### Art and audio (no paid assets for now)
- Animations: casting, attacks, hit reactions and deaths for the party and enemies (free sources; the free motion pack has none).
- Spell projectiles (the free effects pack has none).
- Portraits for the companions and key NPCs (placeholders until there's a plan).
- Audio: import the free music packs (Fantasy Tavern Music Pack, FREE Adventure Music Pack); wire music by situation, ambience and effects through the mixer.
- Owner: create `Assets/Resources/Audio/GameMixer.mixer` with the five exposed volume parameters (a 2-minute editor step).

### M9 Polish and first release
- Tutorial pass on the opening, performance, bug fixing, a full playthrough test, an installer or shareable build.
- Owner: paste the exact ORC attribution lines into `LICENSES/ORC-NOTICE.md` before sharing the game.
- After Batch 4: rename approved "(draft)" doc files (project side) once repo paths won't break.

## Open design items (see the Decisions Log, Open)
- Companion Devoted moves; banter triggers beyond Batch 4's ~12 exchanges.
- Owner review of the PM-default Mark favors and gifts.
- Saints' edicts and anathema are still drafts.
- Level bands for later DLC; which classes and ancestries unlock in which release.
- Reedfolk, dragonblood and duskwalker entries (world-building chat).
