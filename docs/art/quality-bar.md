# The quality bar (Batch 16, QB-0)

How every polish task is judged. The target is `art-direction.md`; the reference is Owlcat's Pathfinder: Wrath of the Righteous **at its game camera** (the bar is "holds up next to it", not "looks like it"). The owner's verdict on 0.1.10 that started this: the world "looks like it was built with AI".

This file has two halves. The rubric (below) is fixed from QB-0 on, so before and after scores compare. "How we build a place" (the end) is written in QB-12, from what actually raised the scores.

## How a spot is scored

- **24 fixed camera spots** across the slice, in `Assets/_Project/Data/Dev/camera-spots.json` (developer switch: the spot keys jump the camera). Each spot is shot at **noon** and at **dusk**, 1920×1080, UI hidden, same camera, same weather. Full shots are laptop-only in `C:\Users\antho\CRPG-shots\qb\`; a 6×4 contact sheet per task and time is committed as `docs/screenshots/qb/qb-<task>-<time>-<before|after>-sheet.jpg`.
- **The recorded run:** a scripted 3-minute walk through the slice (opening → Silverdell's centre → the Upper Workings), laptop-only as `qb-<task>-run-<before|after>.mp4`. It is the only place sound, animation in motion and UI are judged.
- **Who scores:** Claude Code scores its own shots, honestly, looking at each at full size and at game-camera distance. The Fable chat re-scores from the same images. Where they differ by 2 or more, the lower one stands until the shot is fixed.
- **Pass:** the slice averages **4 or more** across every scored category and spot, with **no 2s anywhere**.

## The scale (every category)

| Score | Meaning |
|---|---|
| 1 | Broken or placeholder: grey boxes, missing pieces, floating or sunk props, wrong scale, holes, pink or black materials. |
| 2 | Plainly generated: one or more of the AI tells below dominate the view. |
| 3 | Competent but generic: nothing wrong, nothing that tells you where you are or who lives here. A tech demo. |
| 4 | **Owlcat level.** Reads as a real, lived-in place with a mood; detail where the eye goes; a player wouldn't call it unfinished. |
| 5 | Better than needed: a screenshot you'd use for the store page. |

## The categories

Each spot scores every category that applies; "water" only where water is in view, "sound" only on the run.

1. **Ground and terrain.** Shape (rises, banks, ditches, slopes), worn paths and desire lines, ruts and trampled mud at doors, wells and stalls, verges where grass meets road, 4–6 blended ground layers, no visible tiling, decals (puddles, ash, spilled grain). Every prop sits *in* the ground.
2. **Composition and focal point.** One clear focal point per view; a readable path; layers of foreground, middle and background; nothing lined up on a grid; no empty middle distance.
3. **Props and wear.** Each building tells who lives or works there; clusters with a reason; no repeated piece in view without variation (scale, rotation, tint, damage); wear by gravity and use (soot over doors, moss on north faces, mud splashes, mended patches).
4. **Lighting.** Every light has a source you can see or infer; warm interiors read from outside at dusk; shadows grounded (contact shadows, AO); the ground, the party and enemies always readable (Art Direction pillar 4).
5. **Atmosphere.** The area's fog, haze, smoke and particles from Art Direction section 5; the edge of the world never shows; time of day reads at a glance.
6. **Water.** A bed below the banks, banks that are mud, stone and reed, flow and foam where it moves, still where it's still, depth colour, reflections; the Silverrun clear above the mine and grey below.
7. **Characters and animation.** Feet on the ground, no sliding, no T-poses or pops, people doing believable things in believable places, faces and bodies alive in conversation (blinks, glances, breathing).
8. **UI.** One consistent painted look, readable at 1080p, no overlaps, tooltips in the Encyclopedia's style. Scored on the spots where UI shows and on the run.
9. **Sound** (run only). Footsteps by surface, ambience that changes with place and time, water that sounds where it is, dialogue always on top, nothing silent that shouldn't be.

## The AI tells (each one caps its category at 2)

- Things scattered evenly with no purpose, or lined up in a grid.
- The same piece repeated in view without variation.
- Flat terrain with no wear, paths or edges; ground with visible tiling.
- Props floating above or sunk at random into the ground.
- Every surface clean and new.
- Light with no source, flat even lighting, or no focal point.
- A hard edge to the world: a flat plane, a seam, a void, a skybox line.

## Results

Scores go in `docs/art/quality-bar-results.md` (QB-12): one table per time of day, a row per spot, a column per category, before and after side by side, with a line on the worst thing in each low score.

## How we build a place

*(Written in QB-12 from the slice that passed: the rules that raised the scores, in the order to apply them to a new area.)*
