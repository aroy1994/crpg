# Batch 9: playtest copy, Meshy characters in, Blender models placed, first look test, build 0.1.3

**Written by the PM, 2026-12-14. Approved by the owner the same day ("do Batch 9 as recommended").** Runs straight after Batch 8: start AA-0 once Z-8 is `[x]` or `[!]`. Tasks AA-0 to AA-4, in order.

**Run rules:** the "Overnight rules" in `docs/systems/overnight-1.md`: no waiting for an OK, no stopping to ask, "Questions for the owner" in each Result, push after every task, `[!]` and move on if blocked. Finish with `docs/batch-9-summary.md`.

**The owner is playtesting while this batch runs**, on the same laptop, from the copy AA-0 makes. So for the whole batch:
- **Never write, move or delete anything in `C:\Users\antho\CRPG-Playtest\`** after AA-0, or in the owner's game data: `Documents\CRPG\Saves`, `Documents\CRPG\Portraits` and `AppData\LocalLow\Roy Games\CRPG` (options, logs). Built-player tests must use their own save and data folder. If any test writes to the real folders today, add a launch argument for a test folder first and use it.
- Don't close or kill a game window you didn't start. Close only the processes your own tests started, by their process id.
- The laptop will be slower while the owner plays. Don't treat a slow frame rate as a failure while a second game is running. Measure fps (AA-2 and AA-4) only when no `Crpg.exe` other than your own is running, and say in the Result if you couldn't.
- The owner's playtest notes go to the PM and become Batch 10. **Don't fix playtest findings in this batch.**

**Tests:** EditMode and PlayMode suites pass after every task, and the release build still shows no developer item.

---

## AA-0 A separate copy of the game for the owner's playtest (do first)

1. Take build **0.1.2** from Z-8: the zip and the unzipped folder in `C:\Users\antho\CRPG\Builds\`.
   - If Z-8 is `[!]` and there's no 0.1.2, use the newest build that exists (0.1.1) and say so in big letters in the Result.
2. Copy it to **`C:\Users\antho\CRPG-Playtest\0.1.2\`**, outside the repo, so no later build or clean-up can touch it. Unzip it there, so `Crpg.exe` runs straight from that folder.
3. Put a shortcut named **"CRPG 0.1.2 playtest"** on the owner's desktop, pointing at that `Crpg.exe`.
4. Start the copy once with `-smoketest`, point it at a test save folder if AA's rules need it, and check that it reaches the main menu. Then close only that process.
5. Write `C:\Users\antho\CRPG-Playtest\0.1.2\PLAYTEST.txt`, a short plain-text note for the owner:
   - which build it is and when it was made;
   - where saves and logs go;
   - the two mouse checks from Round 5: single-click "Got it" and "Back"; click the ground at the far right of the screen in town;
   - "send your notes to the PM chat".

**Done when:** the copy runs from the playtest folder, the shortcut is on the desktop, and the Result says which build it is.

---

## AA-1 Meshy characters into the game

**Input:** `Tools\Meshy\_incoming\`. The owner copies **31 rigged FBX files** there on the evening of 2026-12-14. They came from the Meshy **website**, already rigged on the Mixamo skeleton, with no animation, about 20k triangles each, and named `Meshy_AI_<Meshy name>…fbx`.
- If `_incoming` is empty or files are missing when you reach AA-1, do AA-2 first and come back.
- If they're still missing after AA-2, mark AA-1 `[!]` and list what's missing.

**Pipeline:** use `docs/art/meshy-pipeline.md` **from step 2**.
- Skip step 1 (the API remesh, resize and rig). It's done, and it costs credits.
- Teach `Tools/Blender/build_meshy_character.py` to take an **FBX** input and a **height** argument. It should scale to the height in the table below, not a fixed 1.8 m. Keep the feet at the origin, the bone-name clean-up, LODs and previews.
- Unity (step 3): Humanoid avatar, the shared controller and clips from Z-6, a prefab per character, and the material on the project's painted shader.
- Storage (D29): the FBX and texture files stay laptop-only and git-ignored. Commit the `.meta` files, materials, prefabs and controllers.
- Do the **render-and-check rounds** from CLAUDE.md "Art tools" for each character. Then check every character in Unity from the game camera (zoom 8 and 20) in town light and in mine light, walking and idle.

**Who is who.** Find each file by the Meshy name. "Use" is what the model replaces. Heights are in metres; the PM set them, and you may change one by ±5 % if it plainly reads wrong next to the others, but say so.

| Meshy name | Slug | Use | Height |
|---|---|---|---|
| Grey Sentinel | matthias-rook | Inquisitor Matthias Rook. If the API-built Rook from `meshy-pipeline.md` reads better, keep that one and say which you kept. | 1.82 |
| Crimson Vanguard | wren-ashby | **Wren Ashby** (companion) | 1.72 |
| Cheerful Tinker | tobs-underhill | **Tobs** (companion, halfling) | 1.00 |
| Blue Cloak Magistrate | aurelian-vance | **Magister Aurelian Vance** (companion) | 1.78 |
| Emerald Matriarch | elinor-thorne | Lady Elinor Thorne | 1.70 |
| Weathered Sentinel | captain-hale | Captain Hale (Grey Company) | 1.75 |
| Purple Steward | osric-penn | Osric Penn | 1.75 |
| Ravencrest Sentinel | garrick-vane | Sir Garrick Vane (Blackwood) | 1.80 |
| Crimson Sentinel | mags-vettel | Sergeant Mags Vettel (Hollow Banners) | 1.72 |
| Starbearer | father-tobin | Father Tobin | 1.75 |
| Ironbraid Matron | brunna-ironvein | Brunna Ironvein (dwarf) | 1.30 |
| Herbalist Matriarch | elsa-reed | Elsa Reed (old woman) | 1.60 |
| Weathered Wanderer | hb-cutthroat | Hollow Banner cutthroat; also thugs, with a tint change | 1.75 |
| Eagle Guard | blackwood-man-at-arms | Blackwood man-at-arms | 1.78 |
| Weathered Wayfarer | hb-archer | Hollow Banner archer (bow from C9) | 1.72 |
| Ironclad Sentinel | town-guard | Silverdell watch and Thorne guards | 1.75 |
| Blacksmith | dwarf-smith | Dunstan's Forge smith (dwarf) | 1.30 |
| Elder in Rust Armor | dwarf-miner | dwarf miners (pick and lamp from C9) | 1.28 |
| Weathered Squire | town-miner | human miners; also the four trapped miners | 1.75 |
| Silverleaf Envoy | elf-scribe | townsfolk: scribe or clerk | 1.88 |
| Cheerful Baker | halfling-cook | townsfolk: the Lucky Strike's cook | 1.00 |
| Jovial Innkeeper | innkeeper | the Lucky Strike's keeper | 1.05 |
| Village Seamstress | laborer | townsfolk | 1.68 |
| Humble Elder | elder | townsfolk | 1.66 |
| Green Vest Woodsman | carter | townsfolk | 1.80 |
| Frontier Matriarch | weaver | townsfolk | 1.62 |
| Green Tunic Traveler | stable-hand | townsfolk | 1.80 |
| Curly-Haired Adventurer | courier | townsfolk | 1.68 |
| Weathered Farmhand | farmhand | townsfolk | 1.75 |
| Medieval Market Woman | market-trader | market stallholders | 1.65 |
| Mossbound Knight | howe-guard | **Future arc only:** the howe-guard (W17/W18). Import to `Art/Generated/Future/Skarn/`, put it in no story scene, and give it no Mixamo controller beyond idle. | 2.50 |

**Rules for placing them:**
1. **Match the docs.** Ancestry, age and faction colours come from `docs/world/` and `heraldry-and-symbols.md`. If a model contradicts them (wrong colours, wrong age, wrong ancestry), still use it if it's the closest fit, and list the mismatch.
2. **The main character stays as built** (character creation's appearance). Don't replace it.
3. **Townsfolk:** spread the 15 townsfolk models over the 32 townsfolk and their routines, using material tint variants (clothes colour only, never skin). Never put two identical models side by side, and keep each model's routines spread across town. List the assignment in the Result.
4. **Fixes in Blender:**
   - Lady Thorne's and the market trader's **skirts stretch with the legs**. Reweight the skirt so it follows the hips with a soft falloff to the thighs.
   - Do the same for **Rook's coat**, which clips.
   - Do two render rounds on each. If it still looks wrong, keep the best version and list it.
5. **Not in this batch:** the elf herbalist. Her Meshy rig failed on her long dress. If the PM has put `elf-herbalist*.fbx` or `.glb` (unrigged) in `_incoming`, rig her in Blender with the same Mixamo bone names, otherwise skip her. Also out: animals, creatures, the brood-mother and the St. Wendel statue (not downloaded yet). The capsules and Polytope stand-ins stay where no model exists. Update `docs/art/placeholders.md`.
6. **Portraits:** re-render the portraits (`PortraitStudio`) for every character whose model changed. The painted-portrait override folder still wins where a painted one exists.
7. **Weapons:** the C9 weapons lie along Z (Y-1's default); rotate them in the hand socket. Give each fighter the weapon from their data (spear, bow, sword and so on).

**Tests:**
- a new EditMode test that every replaced character's prefab has a Humanoid avatar, uses the shared controller, and has a height within 5 % of the table;
- the built-player smoke test still passes;
- the new-game-to-chapel built-player test still passes.

**Done when:** every character in the table that has a file is in the game and checked; Batch 8's mine-to-chapel test passes; and `docs/screenshots/AA-1-<n>.jpg` (3–5 shots) show the party in the mine, Silverdell's market with townsfolk, and the key NPCs side by side.

---

## AA-2 Place the Blender models in the story scenes

Y-1 imported **481 pieces** (18 sets) into `Art/Generated/Blender/<set>/` but placed none. Place them now, replacing greybox and placeholder pieces. Use `docs/art/placeholders.md`, `docs/world/silverdell-life.md`, `docs/world/starting-town-and-dungeon.md`, `docs/world/elder-age-look.md` and "Art Direction" §5 (repo copy if present, else the palette notes below) as the guide.

1. **Silverdell:**
   - **Old Dell:** timber-framed houses, the chapel's surroundings, fences, the bridge and river edge.
   - **The Diggings:** raw timber, canvas and mud.
   - **The market:** keep the two facing rows from Z-4, dressed with stalls and clutter.
   - The forge, the Lucky Strike, the guild and the mine gate area.
2. **Road_BurntMill:** fences, bridges, the mill ruin, roadside clutter.
3. **Opening_Deepdelve, Mine_UpperWorkings, Mine_DeepWorks:** the mine kit (walls, supports, rails, lanterns) replaces the greybox. Keep the existing layout, routes and encounter spots.
4. **Mine_Breach:** **only the Elder Age kit** (story rule). No mine timber past the breach line.
5. **Chapel_StWendel:** the chapel kit and its furnishings.

**Must hold everywhere:**
- Every door, exit, quest object, lore book (Z-5), NPC routine and encounter spot is still reachable. Re-bake the NavMesh.
- Y-1 imported **no colliders**. Add simple box or mesh colliders, or NavMesh obstacles, to what should block.
- Walls that can hide the party use the **fading wall** setup.
- Clutter never blocks a path narrower than 1.5 m.
- Per-scene budget: **60 fps or more at 1080p on Medium** on the laptop (measure only when the owner's game isn't running; see the run rules). Use LODs and static batching where needed.
- **Colour:** Y-1 found everything reads **warm and orange** under Silverdell's sun. Don't change the textures. Instead adjust the Silverdell lighting preset and material tint toward Art Direction §5:
  - Old Dell: warm ochre plaster, oak brown, slate grey-blue, moss green, under late golden sun or soft overcast;
  - the Diggings: raw pale timber, canvas cream, brown mud, harsher light.
  - Show before and after.
- The end-to-end story built-player test (new game to the end screen, if it exists) still passes.

**Done when:** all seven story scenes use the Blender pieces, the NavMesh and tests pass, `placeholders.md` is updated, fps is listed per scene, and `docs/screenshots/AA-2-<n>.jpg` (one per scene, from the game camera) is saved.

---

## AA-3 First look test (small)

A first, small version of "Art Direction" §12. The full test waits for Graphic Design's materials, so this one uses only what's already in the project.

1. **Scene:** a new developer scene, `Scenes/Dev/LookTest_A.unity` and `LookTest_B.unity` (out of the build).
2. **Content:** the same Silverdell corner in both: a timber-framed house, two market stalls, cobbles and mud, the edge of the mine gate, two townsfolk and Lady Thorne (Meshy models), and the party standing in front.
3. **A = the current look:** the painted shader with outline, as in the game now.
4. **B = the target look:**
   - URP Lit materials using the same baked textures (base colour, normal, mask), with no outline;
   - a URP Volume per Art Direction §5: gentle warm grading, soft bloom on lights only, SSAO, depth fog, light vignette;
   - no grain, no chromatic aberration.
5. **Shots:** both at day, dusk and night, from the game camera at zoom 8 and 20. That's 12 shots: `docs/screenshots/AA-3-A-day-8.jpg` and so on, plus one side-by-side contact sheet `AA-3-compare.jpg`.
6. **fps** for A and B at 1080p Medium.

**Done when:** both scenes and all shots exist, and the Result gives fps and three lines on what B does better and worse. **Don't switch the game's look.** The owner decides after his playtest.

---

## AA-4 Build 0.1.3 and summary

1. Build **0.1.3** to `C:\Users\antho\CRPG\Builds\` with the usual zip, README and licences. **Never** build into the playtest folder.
2. Run the smoke test and all built-player tests on 0.1.3, using a test data folder.
3. Write `docs/batch-9-summary.md`:
   - what changed;
   - the character list with any doc mismatches;
   - the townsfolk assignment;
   - fps per scene;
   - the look test findings;
   - every "Questions for the owner".

**Done when:** 0.1.3 builds and its tests pass, the summary is pushed, and every AA task is `[x]` or `[!]`.
