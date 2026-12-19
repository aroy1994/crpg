# Batch 16 "The quality bar" (spec)

**From the PM, 2026-12-19. Owner: "Get Batch 16 ready to go" (10:49); AA plan approved 2026-12-18 (Decisions Log, "Toward AA quality").** This is the first polish batch. **No new systems** (the feature freeze); only polish, fixes and stability. It runs after PT-3. About **9–14 overnight runs** for QB-0 to QB-13 and build **0.1.11**, then **WA-1** (wardrobe and armour, `docs/systems/wardrobe.md`, about 3–5 nights) inside this batch. **WA-1 never holds up the build** (owner, 10:51): it runs after 0.1.11 and ships in a follow-up build 0.1.11.1; anything unfinished keeps the old look and is listed.

## The goal
Polish one stretch of the game **by hand** until it holds up next to Owlcat's Wrath of the Righteous:
- **The slice:** the opening (the camp fire, the blast, the fall into the mine); Silverdell's centre (Old Dell green and chapel, Gate Street, the Market Rows, the Lucky Strike, the mill and the river from the footbridge to the tailings ponds); and the Upper Workings.

Then write down the rules that got it there, and spread them to the rest of the game as far as time allows (QB-12). **1.0 ships when the slice meets the bar and every story area has had the spread pass** (Batch 17).

The owner's verdict on 0.1.10 (playtest 2026-12-19, note 6): the world "looks like it was built with AI… might even qualify as AI slop." This batch exists to fix that.

## Rules for the whole batch
- **One Unity editor at a time.** Never touch `CRPG-Playtest` or the owner's saves.
- **Look, don't guess:**
  - Every task ends with before-and-after screenshots from the **same fixed camera spots** (QB-0), saved to `docs/screenshots/qb-<task>-<spot>-before|after.png`.
  - Look at each one at full size and at the game camera's distance, fix what reads badly, and shoot again: **two or three rounds per spot**.
- **Art Direction** (`docs/art/art-direction.md`) is the target. The Dell Valley doc (`docs/world/dell-valley.md`) says what each place is and why it's there. Graphic Design's reference board, if it's in `docs/art/`, is the mood.
- **Kill the AI tells.** Never:
  - scatter evenly with no purpose;
  - repeat the same piece in view without variation;
  - leave terrain flat, with no wear, paths or edges;
  - float props or sink them at random, or line them up in a grid;
  - leave every surface clean;
  - light without a source, or leave no focal point.
- **Performance budget:** 60 fps on Medium at 1080p on the laptop. High may cost more. Check after each task.
- **Teen:** no blood or gore in effects (hits are sparks, dust and grunts).

## QB-0 The bar and the "before"
1. **Fixed camera spots:** 24 spots across the slice (position, zoom, time of day, weather) in `Data/Dev/camera-spots.json`, reachable with a developer-switch key. Shoot all 24 at noon and at dusk: the **before** set.
2. **A recorded run:** a 3-minute scripted walk through the slice, recorded to `docs/screenshots/qb-0-run-before.mp4` (laptop-only if large).
3. **The rubric** (`docs/art/quality-bar.md`). Each spot is scored 1–5 on:
   - **ground and terrain**, **composition and focal point**, **props and wear**, **lighting**, **atmosphere**, **water** (where there is any), **characters and animation**, **UI**, and **sound** (for the run);
   - **4 = Owlcat-level**, and the slice passes at an average of 4 with no 2s.
   - Claude Code scores its own after shots honestly. The Fable chat re-scores from the same screenshots.

## QB-1 Ground and terrain
- **Shape:** sculpt the slice's terrain properly: gentle rises, banks, ditches, the mine hill's slope, the green's slope.
  - **Worn paths:** desire lines, cart ruts, trampled mud at doors, wells and stalls.
  - **Edges:** where grass meets road, verges and kerbs of trodden earth.
- **Materials:** blend 4–6 layers (grass, mud, gravel, stone, leaf litter, wet ground) by height, slope and paint.
  - Vary colour over large distances to break up tiling.
  - **Decals:** puddles, wheel ruts, spilled grain, ash, cart oil, footprints.
- **Every prop sits in the ground:** bury the base a little, add a ring of dirt or grass at the foot, and use contact shadows.
- **Ground cover from EE-2, re-done:**
  - clumps and drifts, not an even spread;
  - thicker at fences, walls and building feet; thin on paths;
  - a **gentle** wind sway (playtest #1 fixed in PT-3; keep it calm).

## QB-2 Water
- **The Silverrun (playtest #7):**
  - a bed carved below the banks;
  - muddy, stony and reedy banks;
  - flow direction and speed, with foam at stones and riffles;
  - depth colour, and reflections (planar or SSR);
  - **clear above the mine and grey below**, with the visible grey line where the Clearspring meets it;
  - stepping stones and the washing stone.
- **The mill (#4):**
  - the millrace turning off the stream, the undershot wheel turning in grey water with a grey crust on the race;
  - the footbridge on its own stretch upstream. PT-3 moves them; this task makes them look right.
- **The tailings ponds (#5):** flat, still grey water; grey mud banks with drying cracks; dead reeds; settling-layer stains; the KEEP OUT sign. No birds.
- **Puddles** after rain, and wet surfaces (a wetness parameter on materials, driven by the weather).
- **Sound:** the water's sound follows the water (the river, the race, the wheel, still ponds silent).

## QB-3 The edges of the world (#9)
- Every boundary rises into hills, thick forest, a cliff or a river gorge, so the land plainly goes on.
- **Backdrop:** low-detail distant terrain beyond (the Ironbacks to the north and east, the Wealdheart to the west, the vale to the south) against the sky.
- **Height fog and an edge mist** that thicken toward the border; distance haze by time of day.
- **The camera:** pan clamped so the edge of the playable area never shows; no seams, flat planes or void.

## QB-4 Set dressing with a story
- Re-do the slice's dressing by the rules above, using the Dell Valley doc's people and places:
  - **every building tells who lives or works there** (Durgan's swept anvil floor, Hettie's washing lines, the counting-house's glass, the Tent Field's thin pots);
  - **clusters with a reason**, not scatter;
  - one focal point per view;
  - variety in every repeated piece (scale, rotation, tint, damage, wear).
- **Wear and story:** mud splashes on walls, moss on north faces, soot over doors and chimneys, mended patches, the Wendel's Day bunting sodden and torn, black ribbons, the memorial cairn.
- **New props** only where a vignette needs them (Blender, Art Tools rules). No new systems.

## QB-5 Lighting and atmosphere
- **Baked or probe lighting** for the slice (Adaptive Probe Volumes or baked lightmaps), reflection probes, and light probes for characters.
- **Motivated lights only:** windows, lamps, the forge, the fire, lanterns. Warm interiors read from outside at dusk.
- **Per-area looks:** a grade (LUT), fog colour and density, and shadow softness for morning mist, noon, dusk and night, plus rain and overcast, each tuned and shot.
- **Post:** ambient occlusion, gentle bloom, depth of field only in dialogue, film grain off, colour grading per area.
- **The mine:** lamp-lit pools of warm light in darkness, dust in the beams, wet rock sheen.

## QB-6 Effects (VFX Graph)
- **Life:**
  - chimney smoke and forge sparks;
  - dust motes in light beams;
  - falling leaves (Leaffall);
  - mist over the water at dawn;
  - torches and lamps that flicker and throw light;
  - rain splashes and drips from eaves;
  - breath in the cold.
- **Combat:** hits as sparks, dust and grunts; spells by tradition (divine gold, arcane blue-white geometry, primal green and earth, occult violet, all within Art Direction); the Mark's frost; and the Touched's violet frost.
- **Budget:** pooled, culled off screen, and within the fps budget.

## QB-7 Characters up close
- **Dialogue camera:**
  - frames the speaker, three-quarter, at a slight push-in;
  - turns both people to face each other (playtest #3, fixed in PT-3);
  - depth of field on the background.
- **Life in faces and bodies:**
  - blinks;
  - glances at the speaker (head and eye look-at IK);
  - small idle variations;
  - weight shifts;
  - breathing.
- **Feet:**
  - foot IK on slopes and steps;
  - no sliding (match clip speed to movement);
  - turn in place instead of spinning.
- **Using FF-A and the mocap:**
  - every use spot's enter and exit blends smoothly;
  - replace any keyframed stand-in with the owner's mocap clips if they're in `Tools\Mocap\` (see `docs/art/mocap-recording-list.md`).

## QB-8 UI art pass
- One consistent look, to Art Direction:
  - painted frames;
  - a parchment and dark-wood palette;
  - one serif for titles and one readable sans or serif for body text, sized for 1080p;
  - consistent icon framing;
  - tooltips with headers and rules text in the Encyclopedia's style.
- **Icons:** use Graphic Design's icons from `docs/art/ui/` if they're there; otherwise make a clean placeholder set and list what's missing for Graphic Design.
- **Every screen:** main menu, character creation, the character sheet, inventory, Journal (Quests, Library, People, Encyclopedia), map, dialogue, combat HUD, options, loading screens (painted art plus a lore line).
- The controls screen and first-time tips from PT-3, restyled.

## QB-9 Sound pass
- **Footsteps** by surface (mud, gravel, wood, stone, grass, water) and by size (halfling to dwarf).
- **Foley:** cloth and armour on movement, sitting down, doors, chests and pickups.
- **Ambience:** layered zones (the green, the market, the forge, the river, the mine, wind on the hill) that crossfade by position and time of day.
- **Music:** transitions between explore, tension and combat, quieter at night, silent where intended.
- **The mix:** dialogue always on top; a loudness check across the slice.
- **Free sources only**, each licence recorded in `docs/third-party-assets.md`.

## QB-10 Animation polish
- Blend times and transitions across locomotion, use spots, combat stances and hit reactions.
- **Combat:**
  - hit reactions by direction and weight;
  - a stagger on criticals;
  - weapon trails only where Art Direction allows;
  - no T-poses or popping;
  - death animations that settle into a ragdoll-free final pose.
- **Party movement:** formation spacing, no bumping, and smooth group stops.

## QB-11 Stability and speed
- **The startup freeze stays fixed:** 30 cold starts with no freeze.
- **A full-story scripted run** from a new game to the end screen, crash-free, every build, with a log.
- **60 fps on Medium at 1080p** across the slice. Record the High numbers too.
- **Memory:** a 2-hour soak with no climb.
- **Loading:** no area takes over 10 s to load on the laptop.

## QB-12 Score, spread and build
1. Shoot the **after** set from all 24 spots (noon and dusk) plus the recorded run. Score both sets with the rubric. Write `docs/art/quality-bar-results.md`, with the before and after scores side by side.
2. **If the slice averages 4 with no 2s:** write the rules that got it there into `docs/art/quality-bar.md` ("how we build a place"), and spread them to the rest of the valley, the Deep Works, the Breach, the camp and the Burnt Mill, as far as time allows. List what's left for Batch 17.
3. **If it doesn't pass:** list the low scores and the reasons, and fix the worst first. Don't spread until it passes.
4. **Build 0.1.11** to `CRPG-Playtest\0.1.11\`, with the summary in `docs/batch-16-summary.md`. Add the Decisions Log items and questions for the owner (recommendation first).

## QB-13 Polish sweep: the whole game (owner, 2026-12-19: "polish polish polish")
- **After the slice passes,** take every other story area to the same bar, area by area, with fixed-spot screenshots and the rubric: the rest of the Dell valley, the Grey Company camp, the Burnt Mill, Reed's Hollow, the Deep Works, the Breach, every interior and the end screen.
- **Then a detail sweep of everything:**
  - every UI screen, tooltip, cursor and hover state;
  - every line of dialogue and in-game text (typos, consistency, Encyclopedia links);
  - every sound gap;
  - every animation pop or T-pose;
  - every placeholder.
- List anything left, with a reason. QB-12's build moves to after QB-13.

## WA-1 Wardrobe and armour (inside this batch, after the build)
- Spec `docs/systems/wardrobe.md`. It starts after QB-12's build 0.1.11, so polish ships first.
- Ship what's done as **0.1.11.1**. Any character or item not yet converted keeps its current look and goes on a list. No half-done piece may break a save or a scene.

## Others, in parallel
- **Graphic Design:** the reference board (approved 2026-12-17); UI frames and an icon set in Art Direction's style, to `docs/art/ui/`; loading-screen paintings of the slice.
- **The Fable chat:** score the before and after screenshots with the rubric; a recorded side-by-side with Owlcat's Wrath of the Righteous.
- **The owner:** screenshots of the worst spots while playing (they go in `docs/screenshots/owner/`), and the mocap videos when recorded.
