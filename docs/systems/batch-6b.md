# System Doc: Batch 6b, art import and music (2026-12-13)

Two short tasks after Batch 6. Owner-approved 2026-12-13. Overnight rules; push after each; screenshots per TASKS.md rule 5.

## W-1 Import the bot computer's art (all kits)
**Owner decision 2026-12-13: import everything the bot computer has made.** These are for **future arcs** (Ravenhold, more Elder Age, the Regalia, the Skarn north), not this release: nothing goes into a story scene.
- **Where the files are:** the owner's bot computer copies, between batches, every kit folder (build script, .blend, FBX/GLB exports, baked maps, renders, NOTES.md) to `Tools/Blender/Imported/<kit>/`, and the concept sheets to `docs/art/concepts/<region>/` (ravenhold, elder-age, skarn, creatures). If nothing is there, mark `[!]` and move on.
- Check `.gitattributes`: .blend, .fbx, .glb and .png go through Git LFS. Commit the kits and sheets.
- **Re-run each build script in our Blender (5.3.1)**, headless as in CLAUDE.md. Fix anything that breaks between 4.2 and 5.3. Apply the render-and-check loop.
- Import each kit into `Assets/_Project/Art/Generated/Bot/<Region or Category>/<Kit>/` (Region: Ravenhold, Elder, Skarn). Never overwrite the existing `Generated/` folders. Generic world models (not tied to a future region) go under `Bot/World/`; they may be used in current scenes only in a later, separate task.
- **W17 check:** no rings, seamless dark stone, blue-white light or violet frost on any Skarn piece. The **Skarn barrow** and **Skarn props** kits are marked `draft-w17` in their folder name or a README until the recarved versions arrive; when they do, replace them.
- One scratch scene per region (`Art_Future_Ravenhold`, `Art_Future_Elder`, `Art_Future_Skarn`; not in the build): the kits laid out with a Polytope figure for scale, matching lighting (dusk, Breach-style, winter) and the game camera.
- On the Ravenhold wall kit, compare the **baked textures as made** against **our painted-look materials**; recommend one for all the kits in the Result.
- Check scale (1 m art), pivots, snapping, triangle counts, LODs, colliders. Keep the build size in mind: these assets aren't referenced by any scene in the build, so they must not be pulled into it (check the build report).
- **Done when:** every kit is imported, 1–2 screenshots per region scene, and a Result listing problems per kit.

## W-2 Music
The owner has imported the **Fantasy Tavern Music Pack** and the **FREE Adventure Music Pack** through the Package Manager (if not, mark `[!]` and stop).
- Fill the `audio.*` music slots from U-6: tavern loops for the Lucky Strike, the unsettling dungeon or forest loop for the mine, and the best fits for town, combat and the Breach. Leave a slot empty rather than use a poor fit; list the gaps in `docs/audio/needs.md`.
- Route everything through `Assets/Resources/Audio/GameMixer.mixer`; check the five Options sliders change what they should.
- Third-party pack files stay out of the repo (as with the art packs): commit only our data and references.
- **Done when:** music plays and changes by situation in a quick run of the opening, Silverdell and the mine; the Result lists which track sits in which slot.

## W-3 The brood-mother (W17, owner-approved 2026-12-13)
- `creature.breach-brood-horror`: display name **"the brood-mother"** (ID unchanged). Short names in the HUD as the brood-mother.
- Display names of its abilities (IDs unchanged): keep "tentacle" → **"foreleg"**; "larval spit" → **"spit"**; "Revolting Stench" → **"Rank Musk"**; "Clinging Larvae" → **"Clinging Brood"**; "Brood Fever" stays. Check the Teen rule: no gore in any text.
- Add a Bestiary Lore entry only if the world-building chat has written one in `docs/world/bestiary-lore.md`; otherwise none (it isn't placed in this release).
- It isn't placed in any first-release encounter (the Breach's final fight uses `creature.touched-horror`); confirm that stays true.
- **Done when:** tests and the text checks pass.
