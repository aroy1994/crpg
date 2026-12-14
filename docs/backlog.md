# Backlog

**Claude Code: do not work from this file.** It's the project manager's list of what's left, in rough build order. Work only from `TASKS.md`. Updated 2026-12-14.

## Done (details in the Decisions Log and each batch's summary)
- **Foundations (Phase 4):** rules engine (PF2e Remaster, levels 1–20), content data (5 classes, 4 ancestries, 1,064 feats, 989 items, 495 spells, saints, factions, companions, creatures), saves, Yarn Spinner dialogue, player standing, story flags, encounters, hero points, content packs, feat and item effects.
- **Milestones M1–M8:** movement, combat, characters, spellcasting, quests and story, exploration and resting, greybox, and the whole first-release story (Batch 4: M1–M7, C1–C3, S1–S6, banters).
- **Batches 1–7:** HUD, Windows build and smoke test, rules gaps, art look test, Devoted moves (Batch 5), townsfolk routines, the day clock, rendered portraits, the painted UI skin, Quality levels, the bot computer's 14 kits imported, music in 8 slots, the audio mixer, Round 4 playtest fixes, the developer switch, the title "Chronicles of Tellune: The Unwritten Door", build **0.1.1**.
- **Art, 2026-12-13/14:** Meshy Waves 1–3 generated; 31 humanoids rigged and downloaded (on the gaming PC); overnight Blender run B1–B7 kits and C1–C9b props.
- **Y-1 (2026-12-14):** both art branches merged into `main`; 481 Blender pieces imported and checked (laptop-only files).

## Queued
- **Batch 8** (`docs/systems/batch-8.md`, running): Round 5 playtest fixes, the Batch 7 answers, the 17 lore books and the Library tab, Mixamo clips wired in, a backup script, build 0.1.2.
- **Batch 9** (`docs/systems/batch-9.md`, straight after): a playtest copy of 0.1.2, the 31 Meshy characters in, the Blender models placed in all seven story scenes, a first look test, build 0.1.3.
- **Roadmap to 1.0** (early January; CRPG Project Plan): Batch 10 playtest fixes and the art style choice · Batch 11 art style, creatures and effects, hero models, town map, remaining spells and feats · Batch 12 audio (free sources) · Batch 13 the 1.0 build.

## Next
### Art and animation
- **Meshy characters into the game:** Batch 9 (AA-1). Still to do after it: the elf herbalist's Blender rig, animals and creatures.
- **Creature animation:** Generic rigs and idle, move, attack, hit and death for the rat, spider, bat, crawler and the Touched horror; the tunnel rat Smart Rig test decides the route; code-driven motion as the fallback.
- **The look test** (Art Direction §12): one Silverdell corner built in both styles; the owner picks; then the switch to semi-realistic painterly.
- **Placing the Blender kits:** Batch 9 (AA-2).
- **Meshy Wave 5** before the month ends (about 13 January): a PM shortlist by 20 December (named NPCs not yet made, the Vigil warden, the Touched horror, more townsfolk).
- **Bot computer fixes:** lighter Elder vault door, simpler Crown of Rings, LODs and colliders, the Skarn hall's glow and the longship's shields.
- Spell projectiles and effects; painted portraits from Graphic Design.

### Audio
- A darker free track for the Breach and the dreams (both silent now); ambience and effects through the mixer.

### Rules and content passes
- Spell reactions (about 10 flagged spells, including Protector's Sacrifice), the confused condition, Treat Poison and Treat Disease.
- Remaining flagged spells, feats and items (`docs/M4-status.md`, `docs/4-11-status.md`).
- Demoralize's language penalty once creatures list languages.
- Saint avatars for the Avatar spell (rank 10; not urgent).
- Bestiary names for built creatures not yet covered, or confirm they aren't placed.

### Release
- **Release 1 is for the owner only (2026-12-14):** no installer, signing, trademark check or store work. Kept: credits and the licence notice file. If it's ever shared more widely, those come back, plus the ORC attribution lines.
- A town map on M (Round 5 choice F1 (b)), after the hover names and signposts.

## Owner tasks
- About 17:00 on 14 December: have the bot copy the 31 FBX files to `Tools\Meshy\_incoming\`, then paste the Batch 9 prompt.
- Playtest 0.1.2 from the desktop shortcut (with the two mouse checks) and send notes to the PM.
- A backup drive and the backup script; check the real GitHub LFS quota.
- Add the free audio packs to My Assets when the PM sends the list.

## Open design items (see the Decisions Log, Open)
- Owner review of the PM-default Mark favors and gifts.
- Saints' edicts and anathema are still drafts.
- Level bands for later DLC; which classes and ancestries unlock in which release.
- Banter triggers beyond Batch 4's 12 exchanges.
- "(draft)" doc names stay (the tool can't rename); "Start Here - Doc Guide" says what's approved.
