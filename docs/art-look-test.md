# Art look test (A-1, 2026-12-06)

**Question:** do the four free packs look like one game under our lighting, and what would the real art need?
**This is a test, not final art.** No gameplay scene was changed.

**Scene:** `Assets/_Project/Scenes/Art_LookTest.unity` (not in the build list). Rebuild it with **CRPG > Art > Build Art Look Test Scene**. You need the packs imported (see `docs/third-party-assets.md`).

**In Play mode:**
- Left click moves the party.
- **1** goes to the mine corner, **2** to the street at dusk.
- **C** casts the test spell, **T** toggles talking.
- **P** switches the painted look on and off.

**Screenshots** (1920×1080). 1–4 use the game's camera angle (pitch 50°, yaw 45°):

| Shot | What | Camera |
|---|---|---|
| A-1-1 | The party walks into the mine chamber | game camera, zoom 16 |
| A-1-2 | The street at dusk | game camera, zoom 20 (the default) |
| A-1-3 | The four up close | game camera, closest zoom (8) |
| A-1-4 | Vance's spell mid-cast: circle under him, bolt halfway to the dummy | game camera, zoom 16 |
| A-1-5 | Painted look *before* (plain URP lit) | portrait camera at eye height |
| A-1-6 | Painted look *after* | portrait camera at eye height |

## What's in the scene
- **Mine corner:** a 5×2-tile corridor and a 5×5-tile chamber built from the dungeon pack's 2 m pieces. It adds timber props, rubble, four wall lamps with warm point lights and a cold blue glow from the far door.
  - Walls only on the far (north and east) sides, the usual isometric cutaway. The void around the pieces is pure black.
- **Street stand-in:** greybox timber-framed houses, a market stall, a well, a lamp post and a cart. They use URP Lit materials with generated "brushy" textures (soft value noise plus stroke streaks). The dusk sun is low and warm, the sky fill cool, and the windows glow.
- **Party:**

  | Character | Build | Scale |
  |---|---|---|
  | Hero | male, armor set 01_A, bare head | 1 |
  | Wren | female, armor set 05_C with cape | 1 |
  | Tobs | male, plain cloth set (halfling stand-in) | 0.6 |
  | Vance | male, cloth set and cape | 1 |

  - Each has its own colors through `Crpg/Art/MaskTint`.
  - Their walk, idle and talk clips come from the Kevin Iglesias pack, through a humanoid Animator controller. A `NavMeshAgent` drives the Speed parameter.
- **Spell:**
  - The Hovl "Magic circle" goes under Vance.
  - The bolt is our own glowing orb and trail, carrying the Hovl "Sparks blue" scaled down; the free pack has no projectile.
  - A Hovl "Electro hit" plays on the straw target dummy.
- **Lighting presets** (reusable Volume profiles):
  - `Art/Lighting/Preset_Dungeon.asset`: neutral tonemapping, bloom, a strong vignette, desaturation (−22), a slight green-brown color filter and split toning (teal shadows, amber highlights).
  - `Art/Lighting/Preset_TownDusk.asset`: the same family, lighter vignette, a warmer filter.
  - Each preset is a GameObject with its Volume and lights. `LookTestDirector` switches them and sets the ambient colors to match.

## What fits
- **The dungeon pack and our lighting are the best match.** The pack is properly hand-painted (2048² textures with painted stone edges) and reads well in the dark under warm point lights. Shot A-1-1 is the closest to "moody, grounded, painted" of the set.
- **The Hovl effects fit the mood.** Additive glow plus bloom looks right in the dark mine (A-1-4). The magic circle reads clearly from the game camera.
- **Scale works.** The Polytope characters are about 1.8 m tall, and the dungeon walls are 3 m with 2 m tiles. The party sits naturally in a 4 m corridor, and Tobs at 0.6 reads clearly as small.
- **The Kevin Iglesias motions retarget cleanly** onto the Polytope humanoid rigs: the walk and idle play without fixes, for male and female.

## What clashes
- **Shading: the characters are flat, the dungeon is painted.**
  - Polytope characters are low-poly with flat color regions: one 256² base texture tinted by masks, with no painted light or wear.
  - Next to the dungeon pack's painted 2048² stone they look like a different game, plainest in close-ups (A-1-5).
  - From the real camera (A-1-1, A-1-3) the gap is much smaller, because the characters are small on screen.
- **Texel density:**
  - The dungeon's stone is about 1024 px per metre; the characters get about 100 px per metre of body.
  - At game zoom this barely shows. In close-up portraits (dialogue, character sheet) it shows a lot.
- **Palettes:** the Polytope default colors are saturated (gold metal, red cloth). We set our own per character, and the grade pulls them toward the scene's browns and greens. Any character pack we buy should have a tint/mask system like Polytope's, so palettes stay under our control.
- **Proportions:** Polytope uses slightly heroic proportions (big shoulder pads, large hands). Fine for the camera distance, slightly cartoonish up close.
- **Idle pose:** on these rigs the pack's idle holds the arms a little wide of the body (the bulky shoulder pads). A real idle set, or small Avatar muscle tweaks, would fix it.
- **Clips missing for a CRPG:** there's no casting animation in the free motions (Vance uses the talk gesture as a stand-in), and no attack, hit, death or sneak. The paid version or another pack is needed.
- **Pipeline:** none of the four packs is URP-ready out of the box. Dungeon, Polytope and Hovl all ship built-in-pipeline materials. We convert copies (dungeon, Hovl) or use our own shader (Polytope). Polytope also ships URP shader packages inside its folder; we didn't import them, because that would change the pack's files.

## What the paid packs on the shortlist would need to match
I can't see the shortlist (it's in the owner's design docs), so these are the criteria for any candidate:
1. **URP support** (URP 17 / Unity 6), or plain textures we can put on URP Lit or our shader.
2. **Painted textures at a matching density:** environment around 512–1024 px/m, characters at least 512² per character (1024² for the main cast). Painted light and wear in the albedo, not flat color.
3. **Humanoid rigs** (Mecanim) so the motion packs retarget, and **modular parts** or **color masks** so we can make many people from one kit.
4. **Muted base palettes**, or a tint system, so the grade doesn't have to fight them.
5. **Animation sets** with combat, casting, hit reactions, death and conversation idles, all humanoid.
6. **Effects** that are additive and bloom-friendly, like Hovl's. Projectiles are needed: the free pack has none.

## The painted-look trial
`Crpg/Art/MaskTint` has a **Painted look** toggle. It's cheap: one extra outline pass and simple math, with no extra textures.

What it does:
- Turns the light into two soft bands (a smoothstep on N·L), on the sun and on every torch or lamp.
- Gives the shadow side a cool tint.
- Drops specular, lowers saturation a little and adds a gentle rim.
- Draws a thin dark ink outline (an inverted-hull pass, constant width on screen).

**Before (A-5) and after (A-6):**
- The painted look pulls the characters toward the dungeon pack's style. The metal stops looking like shiny plastic, the forms read as broad shapes, and the outline separates them from busy backgrounds.
- The outline also draws some inner lines at mesh seams (visible on armor edges). It reads as "ink", but it's the shader's main artifact.

## Recommendation
- **Characters: use the painted-look shader, not plain Polytope.**
  - At the game camera's distance it costs nothing and closes most of the gap with hand-painted environments.
  - Plain Polytope under URP Lit looks "clean low-poly", which leans away from "grounded, hand-painted".
  - Keep Polytope (or any kit with color masks) as the *system* for making many NPCs. For the main cast and portraits, budget for higher-detail painted characters later.
- **Environments:** the dungeon pack's style is the target. Look for town and wilderness packs with the same painted texture approach and density.
- **Lighting:** keep both Volume presets as the starting point for the game's real scenes (mine and Silverdell). They do most of the work of making four unrelated packs feel like one game.
- **Next steps if this direction is approved:**
  - Tune the outline (fix the seam artifacts with smoothed normals in a vertex channel).
  - Add a cheap painted noise to the shading.
  - Try the painted look on the greybox materials too.
