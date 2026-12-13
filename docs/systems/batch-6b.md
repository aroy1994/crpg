# System Doc: Batch 6b, art import test and music (2026-12-13)

Two short tasks after Batch 6. Owner-approved 2026-12-13. Overnight rules; push after each; screenshots per TASKS.md rule 5.

## W-1 Import test: the Ravenhold wall kit
The owner's bot computer made 16 draft Blender kits for **future arcs** (not this release). The owner has copied one, the Ravenhold wall kit, to `Tools/Blender/Imported/ravenhold-wall-kit/` (build script, .blend, FBX/GLB exports, baked 1024 maps, renders, NOTES.md), and the approved concept sheets to `docs/art/concepts/ravenhold/` and `docs/art/concepts/elder-age/`.
- Check `.gitattributes`: .blend, .fbx, .glb and .png go through Git LFS. Commit the kit and the sheets.
- **Re-run the build script in our Blender (5.3.1)**, headless as in CLAUDE.md. Fix anything that breaks between 4.2 and 5.3. Apply the render-and-check loop.
- Import the FBX into `Assets/_Project/Art/Generated/Future/Ravenhold/` and build a scratch scene `Art_ImportTest_Ravenhold` (not in the build): a short wall run with a corner tower and a stair, a Polytope figure for scale, the dusk lighting preset and the game camera.
- Compare **baked textures as made** against **our painted-look materials** on the same pieces. Recommend one in the Result.
- Check scale (1 m art), pivots, snapping between pieces, triangle counts, LODs needed, colliders.
- **Done when:** the scene exists, 2–3 screenshots from the game camera, and a Result with what to change before the other 15 kits are brought in. Nothing from this kit is placed in story scenes.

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
