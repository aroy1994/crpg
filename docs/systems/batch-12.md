# System spec: Batch 12, "A lived-in world" (immersion, set dressing, fixes, Holdings H-A)

**Written by the PM, 2026-12-17. Owner approved (12:15–12:19): one big batch folding in the old Batch 12 (immersion part 1 and fixes), Holdings H-A and the old Batch 13 (immersion part 2).** Owner's words after playing 0.1.5: "overall I was impressed ... we need to be able to pick things up in the world, search dead people/animals ... we need to increase the immersion" and "the world in some ways looks like it was put together by AI." Graphical effects can wait; **immersion is the priority.**

**Run:** tasks DD-0 to DD-13 in order, no OK needed between them (pre-approved). Commit after each task. Push when each task is done (the PM can't push from the cloud right now, so your pushes are how the PM sees progress). **Estimate: 3–4 overnight runs (about 30–45 hours).** If a run is cut off (the laptop goes offline at times), pull, check `git status` and TASKS.md, redo the cut-off task and carry on.

## Standing rules for the whole batch
1. Read `docs/art/art-direction.md` before any art or dressing work. Read the `docs/world/` docs a task names before writing any text.
2. **Never touch `C:\Users\antho\CRPG-Playtest\`** or the owner's saves, options or logs (`AppData\LocalLow\Roy Games\CRPG`). Test with a test saveRoot. Run a built player only for the checks a task asks for.
3. Content is data with permanent IDs; every number in settings; saves stay versioned and every old fixture keeps loading.
4. **Text:** any new player-facing words (examine text, barks, item descriptions) are drafts in the setting's voice, written from `docs/world/`, never naming the Prisoner, never "Vigil" or "ward stone" in townsfolk mouths, Teen rating, no gore. List every new text ID in the summary so the world-building chat can review them.
5. **Art:** Blender models from scripts in `Tools/Blender/` with the render-and-check rule (CLAUDE.md "Art tools"); materials from the Blender 2 material library; big files laptop-only as before. Meshy models only if the files are already in `Tools\Meshy\_incoming\`.
6. Every debug label, test button and placement gizmo stays behind the one developer switch.
7. Screenshots per task to `docs/screenshots/DD-<n>-<k>.jpg` (1920x1080, Medium).

---

## Part A: fixes (approved 2026-12-15 and 2026-12-17)

## DD-0 Startup: DirectX 11 first
Since 15 Dec every build hangs at startup on the owner's laptop under Direct3D 12 (no window; Player.log stops right after engine init; same NVIDIA driver 32.0.16.2140; Windows preview build 26300). `-force-d3d11` works.
1. Player Settings (Windows): Graphics APIs **Direct3D 11 first, Direct3D 12 second** (ask nothing; owner approved this ProjectSettings change).
2. Look for the cause for 20 minutes at most (Windows updates since 14 Dec, crash dumps in `%LOCALAPPDATA%\CrashDumps`, GameInput/Gaming Services); report, don't spend longer.
3. Re-run the CC-5 perftest on D3D11 (all scenes, Low/Medium/High) and put the table in the summary.
**Done when:** a fresh build opens with no launch flags on this laptop; fps table recorded.

## DD-1 The approved art fixes
From the owner's 2026-12-15 decisions (Decisions Log, "Batch 10 and Batch 11"):
1. **Flat greybox walls** in the mine, the Breach, the chapel door and the Burnt Mill wall: textured from the Blender 2 material library.
2. **The pale "Daylight" slab** at the Upper Workings door: replaced with a real timbered mine doorway (Blender).
3. **The Lucky Strike's interior:** its own warm indoor look (firelight, lamp pools, soft haze).
4. **Vermin:** tunnel rat and rubble crawler stand-ins replaced by the Meshy models in `Tools\Meshy\_incoming\` (or already imported), moved by code (idle, move, attack, hit, death), never rigged.
5. **The elf herbalist (Agna Pike):** only if an unrigged elf-herbalist FBX/GLB is in `_incoming` (BB-5 item 1's steps); otherwise skip and say so.
6. **Silverdell on High:** find and fix the 1% low of 25 fps and the single slow frames (likely shadows, light count or a spike on load); report before and after.
7. **Language display names:** add a display-name field per language; show Westerish (Common), Sanctic, Holdspeech (Dwarven), Elvish, Homespeech (Halfling) everywhere the player sees a language. Data IDs unchanged.
**Done when:** each item is done or listed as skipped with a reason; before/after screenshots.

## DD-2 Read-only world atlas
The four painted map layers (style B, on the locked world geography) are in `C:\Users\antho\CRPG-import\maps\` once Graphic Design delivers them: `map-world.png`, `map-west.png`, `map-empire.png`, `map-thornvale.png`, plus `empire_layout.json`, `roads_world.json` and `thornvale_places.json`. Copy them into the project laptop-only (git-ignored like the other big art; commit only `.meta` files and the JSON).
1. A **World** tab in the map screen (beside BB-6's town map): four zoom levels (the known world → Western Eruvia → the Empire → the Thornvale) with smooth zoom and pan between them, and click-to-zoom on marked areas.
2. **Names overlaid by the game** from the position files (the maps carry no lettering), sized per zoom level; places from `docs/world/` only. A "You are here" marker at Silverdell. No travel (release 2).
3. If the files haven't arrived, build the screen with a plain placeholder image and the same overlay, and say so.
4. **Graphic Design is reworking the maps now** for the approved map review (W22, `docs/world/map-review-2026-12-17.md`): Albrynn and the Skarnsea isles change, and **the Thornvale and Kingsbridge move about 120–150 mi south** to the Empire's middle. So read every position from the JSON files, never hard-code one, and make swapping in a new map set a single re-import (an editor menu item "Crpg > Maps > Re-import Atlas"). If a newer set lands in `CRPG-import\maps\` before DD-13, re-import it then.
5. The reworked Thornvale layer is also the future **travel map and Holdings map** (Holdings H16): keep its importer and coordinate system reusable (miles from the west and north edges).
**Done when:** the atlas opens from the map screen, zooms through all four levels, names sit on the right places; screenshots of each level.

---

## Part B: immersion, part 1 (looting, pickups, containers)

## DD-3 Search bodies
1. Every defeated creature or person leaves a **body** where it fell (no fade-out). Click it (or walk up and press the interact key) to open **its own search window** with a **Take all** button. This **replaces** the end-of-fight pooled loot window (`LootPile` per body instead of per fight).
2. **People** carry what their data's loot list says, plus coins. Fill out the loot lists of every humanoid creature and placed NPC who can die so each carries what they'd really have (weapon, a pouch, a personal item now and then: a letter, a charm, a ration, dice). Keep values in line with the PF2e treasure-by-level guidance (check the Archives of Nethys, Remaster) and record the totals in the summary.
3. **Animals and vermin** carry **sellable parts only** (no crafting in 1.0): e.g. rat tails (the Compact pays a small bounty), crawler chitin, bat wings, a Touched part that merchants refuse and Father Tobin buys to burn. New item IDs, cheap, light Bulk.
4. Bodies stay until the party leaves the area; **saves keep them** (which bodies, what's left). Old saves load with no bodies.
5. A body you've emptied shows as searched (dimmer outline, no glint). Searching is out of combat only.
**Done when:** EditMode tests (loot per body, save round trip, old fixtures load); PlayMode: win a fight, search two bodies, take all, save, load, bodies still there and empty.

## DD-4 Pickups and containers
1. **Pickups:** about **150** items placed by hand across all seven story scenes: coins, herbs, bottles, tools, candles, a whetstone, scraps of food, keys, notes and letters (existing readables where they fit), a few potions and scrolls hidden well. Click to pick up; it goes to the active character's inventory (or the party stash if full, with a message). Each glints faintly when on screen and outlines on hover.
2. **Containers:** about **80**: chests, strongboxes, barrels, crates, sacks, desks, shelves, cupboards, a coffer under a bed. Open with a short animation and sound; a search window like DD-3's. **Locked** ones use the existing lock system (Thievery, keys, Knock). Some keys are pickups elsewhere (a small trail or two).
3. **Placement with a reason** (this is the point): the herbalist's shelf has herbs, the smith's crate has nails and scrap, a miner's bunk has his tin cup and a letter home, Hollow Banner caches have stolen goods. No random loot in random barrels. Record every placement in `docs/world-objects.md` (ID, scene, what, why).
4. Values follow the same treasure guidance; a full release-1 playthrough that searches everything should end with about **25–40% more wealth** than now. Report the totals.
5. Saves keep what's been taken and opened.
**Done when:** tests (pickup, stash overflow, locked container with key and with Knock, save round trip); screenshots of six containers and their contents.

## DD-5 Owned things and stealing
1. Things in homes, stalls, the chapel stores and private rooms are **owned** (an owner individual or faction ID on the pickup or container). Hovering shows them **in red** with "Take (steal)".
2. Taking an owned thing **in sight** of its owner or anyone nearby (line of sight, a short radius, awake townsfolk and guards) is **seen**: standing loss with the owner and their faction through `PlayerStanding` (small numbers in settings), a bark, and on a second theft in Silverdell **Sergeant Ada Moss confronts the party** (pay a fine, talk your way out with Deception or Diplomacy, or give it back). **No jail.** Companions react through the existing approval system (Wren disapproves, Tobs approves).
3. Unseen theft costs nothing now but sets a flag the owner may notice later (one bark per owner at most).
4. Lady Thorne's manor, the chapel and the Grey Company camp: theft there is always noticed later.
**Done when:** tests for seen and unseen theft, standing writes through the service, Moss's scene, approval reactions.

## DD-6 The Alt key and examine text
1. **Hold Alt** (rebindable, Owlcat style) to show every interactable thing on screen: pickups, containers, bodies, doors, readables, people's names. Thin outlines plus small name plates that don't overlap (stack or fade), off at the screen edges.
2. **Examine:** about **60** key objects across the scenes get a short examine line (one to three sentences, the setting's voice): the chapel altar, the list of the dead, the burned cart on the road, the mine's ward-marks (Elder look; townsfolk words only), Thorne's three thorns over the manor gate, the Grey Company's stacked spears, a Hollow Banner cut-out banner, and so on. Drafts from `docs/world/` (rule 4); list them as `examine.*` IDs for the world-building chat.
3. Right-click (or a small eye icon) to examine; the line shows in the hint box and the journal's Library keeps none of them (they're not lore books).
**Done when:** Alt highlights everything in every scene without clutter (screenshots); 60 examine lines in data.

---

## Part C: the lived-in world (set dressing and immersion part 2)

## DD-7 Set-dressing pass (all seven story scenes)
**The problem:** scenes read as placed by rules: even spacing, repeated pieces at the same angle, clean flat ground, objects floating or sunk, nothing telling a story. **Fix by hand, scene by scene, with intent.** Use Graphic Design's reference board if it's in `C:\Users\antho\CRPG-import\reference\` (mood only).
1. **Vignettes:** every building and corner gets a reason someone lives or works there. A baker's flour sacks and a cat by the oven; the smithy's quench tub, scrap pile and a cart waiting for repair; a miner's lunch on a crate; laundry between tents in the Diggings; a child's toy by a doorstep; herbs drying at the herbalist's; the Grey Company's cook fire and stacked spears. Aim for **8–12 vignettes per area**, listed in `docs/world-objects.md`.
2. **Clusters, not confetti:** group props where people use them; leave open space where people walk. Thin out evenly scattered props.
3. **Wear:** worn dirt paths between doors (ground decals or blended ground paint), mud and straw at the stables and gates, wheel ruts on the roads, puddles after rain, moss on shaded walls, soot above chimneys and forges, scuffed thresholds.
4. **Variety:** every repeated piece gets a different rotation, slight scale, tint and wear; no two neighbours match.
5. **Grounding:** nothing floats or pokes through; contact shadows or ambient occlusion where things meet the ground. Write an editor check that flags floating and buried objects and run it on every scene.
6. **Motivated light:** every light has a source you can see (lamp, window, fire, forge, the sky). Remove lights that come from nowhere; add lit windows at night.
7. **Two review rounds per area:** shoot each area from the game camera (day and night), compare against Art Direction and the reference board, write what still reads fake, fix, shoot again. Put the before/after pairs in `docs/screenshots/DD-7-*`.
8. Keep NavMesh, colliders and 60 fps on Medium; re-bake as needed.
**Done when:** all seven scenes dressed and reviewed twice; the floating-object check passes everywhere; fps still holds on Medium.

## DD-8 Weather and sky
1. **Weather states:** clear, overcast, light rain, fog (no storms in 1.0), changing slowly with the day clock; rain and fog only outdoors. Settings for chances per area (the Thornvale is damp; mornings foggy more often).
2. Rain: particles near the camera, wet-surface darkening and puddle shine on ground materials, drips from eaves, rain sound, townsfolk heading under cover or carrying on in hoods (routine variant). Fog: height fog and softer light.
3. Performance: holds 60 fps on Medium; Low turns rain particles down.
4. An Options toggle "Weather" (on by default). Saves keep the current weather.
**Done when:** each state shown in screenshots, day and night, in town and at the camp.

## DD-9 Townsfolk at work and talking
1. Extend the existing routines so townsfolk **do their jobs** visibly: the smith hammers, the baker carries loaves, miners trudge to and from the gate with lamps at shift change, market sellers call out, the lay sister sweeps the chapel step, children run between houses by day, the Lucky Strike fills at night.
2. **Ambient barks:** about **80** short lines (overheard as the party passes, never repeating back to back): gossip about the blast, the dead, Rook, the price of bread, the silver, the Grey Company, the weather; and reactions to the party's deeds through existing flags (saved miners, the proof, a known theft, a visible mark). Drafts under rule 4, as `bark.*` IDs.
3. **Pairs talking:** a few two-person exchanges that play when the party is near (four to six lines each, about 10 of them).
4. Animation: use the Mixamo clips already in the project (work, carry, talk, sit, lean); new clips only if free and already downloaded.
**Done when:** a day-night time-lapse of Silverdell shows people working, moving between jobs and talking (screenshots at four times of day); barks fire by flag in tests.

## DD-10 Town animals and enterable homes
1. **Animals:** chickens, a few dogs, cats, pigeons or crows on rooftops, a horse at the stable and the Grey Company camp, a goat or two in Old Dell. **Only if their Meshy models are in `Tools\Meshy\_incoming\`** (the PM is ordering them in Meshy Wave 5); move them by code (wander, peck, sit, flee from the party), never rigged. If none are there, build the code and data with simple placeholders hidden behind the developer switch, and list what's missing.
2. **Enterable homes:** 3–4 homes in Old Dell and the Diggings get small interiors (one room, maybe a loft): a miner's family home, the widow Gerta Stone's house, a shack in the Diggings, Old Hamm's cottage. Dressed with intent (DD-7 rules), with owned items (DD-5) and a family member or two on a routine. Doors open with a fade; the camera handles the room like the tavern.
**Done when:** animals (or the placeholder system) and the homes are in, with screenshots.

## DD-11 Sound of a lived-in world
1. **Footsteps by surface** for the party and townsfolk (mud, cobbles, wood, straw, stone, the mine), quieter for halflings, louder in armour.
2. **Foley:** containers opening (chest, barrel, drawer, sack), picking up (coins, glass, paper, metal), doors, a body being searched (cloth and buckles, nothing gory).
3. **Place sounds:** the forge, the bakery, the market crowd by day, the tavern at night, dogs and chickens, wind in the fells, rain on roofs and canvas, dripping in the mine.
4. Free sources only (CC0 or the two free Asset Store packs), licences in `docs/third-party-assets.md` and Credits.
**Done when:** every new action and place has a sound; the mixer levels sit under dialogue.

---

## Part D: Holdings H-A and the build

## DD-12 Holdings H-A (engine only)
Do **HA-1 to HA-4 from `docs/systems/holdings-ha.md`** exactly as written there (its "Hard rules" apply: no scenes, UI, Yarn content or art; release 1 unchanged; sample content in `pack.release2`, off by default). Mark DD-12 done when HA-4 is.

## DD-13 Build 0.1.6, checks and summary
1. All EditMode and PlayMode tests pass; the built-player suite passes; a scripted playthrough from a new game to the end screen passes with looting on.
2. fps on D3D11 at Low/Medium/High per scene (60 on Medium with weather on).
3. Build **0.1.6**, copy it to `C:\Users\antho\CRPG-Playtest\0.1.6\` (a new folder; touch nothing else there) with a desktop shortcut "CRPG 0.1.6 playtest" and a `PLAYTEST.txt` saying what's new and what to look at (immersion first).
4. Write `docs/batch-12-summary.md`: what was built per task, test counts, fps, the wealth totals, every new text ID for the world-building review, every skipped item and why, and numbered questions for the owner with a recommendation each. Push.
