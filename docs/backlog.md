# Backlog

**Claude Code: do not work from this file.** It's the project manager's list of what's left, in rough build order. Work only from `TASKS.md`. Updated 2026-12-14.

## Done (details in the Decisions Log and each batch's summary)
- **Foundations (Phase 4):** rules engine (PF2e Remaster, levels 1–20), content data (5 classes, 4 ancestries, 1,064 feats, 989 items, 495 spells, saints, factions, companions, creatures), saves, Yarn Spinner dialogue, player standing, story flags, encounters, hero points, content packs, feat and item effects.
- **Milestones M1–M8:** movement, combat, characters, spellcasting, quests and story, exploration and resting, greybox, and the whole first-release story (Batch 4: M1–M7, C1–C3, S1–S6, banters).
- **Batches 1–7:** HUD, Windows build and smoke test, rules gaps, art look test, Devoted moves (Batch 5), townsfolk routines, the day clock, rendered portraits, the painted UI skin, Quality levels, the bot computer's 14 kits imported, music in 8 slots, the audio mixer, Round 4 playtest fixes, the developer switch, the title "Chronicles of Tellune: The Unwritten Door", build **0.1.1**.
- **Art, 2026-12-13/14:** Meshy Waves 1–3 generated; 25 humanoids rigged and downloaded (on the gaming PC); overnight Blender run B1–B7 kits and C1–C9b props (on branch `art/blender-models`).

## Queued
- **Y-1:** merge both art branches into `main`; import and check the overnight Blender models; a developer-only review scene. (TASKS.md; needs a Claude Code session started on the laptop.)
- **Batch 8** (`docs/systems/batch-8.md`, after Y-1): Round 5 playtest fixes (section A first), the Batch 7 answers, the 17 lore books and the Journal's Library tab, Mixamo clips wired into animation controllers, housekeeping and a backup script, build 0.1.2.

## Next
### Art and animation
- **Meshy characters into the game:** the 3D Models chat cleans the 25 rigged FBX in Blender (skirts for Elinor and the merchant, Rook's coat, the elf herbalist's rig), then Claude Code imports them and swaps out the Polytope figures.
- **Creature animation:** Generic rigs and idle, move, attack, hit and death for the rat, spider, bat, crawler and the Touched horror; the tunnel rat Smart Rig test decides the route; code-driven motion as the fallback.
- **The look test** (Art Direction §12): one Silverdell corner built in both styles; the owner picks; then the switch to semi-realistic painterly.
- **Placing the Blender kits:** the mine kit, house, chapel and guild interiors, fences, bridges and docks into the story scenes (after Y-1's review scene).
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
- **Before sharing beyond friends:** the ORC attribution lines (owner), a third playtest after Batch 8, an installer and signing (optional), a trademark check on the title.
- A town map on M (Round 5 choice F1 (b)), after the hover names and signposts.

## Owner tasks
- Answer the 2026-12-14 decision list (Round 5, Batch 7 questions, three draft docs, backup).
- Two mouse checks with a real mouse: single-click "Got it" and "Back"; click the ground on the far right in town.
- Copy the rigged FBX files to `Tools\Meshy\_incoming\`; start Y-1, then Batch 8.
- A backup drive; check the real GitHub LFS quota; the ORC notice.

## Open design items (see the Decisions Log, Open)
- Owner review of the PM-default Mark favors and gifts.
- Saints' edicts and anathema are still drafts.
- Level bands for later DLC; which classes and ancestries unlock in which release.
- Banter triggers beyond Batch 4's 12 exchanges.
- After the look test: rename approved "(draft)" doc files on the project side.
