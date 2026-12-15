# Figures (Blender-2, section 2.7)

All 9 old Figures pieces rebuilt (none skipped: no 14 Dec set has constructs or ghosts). Constructs and ghosts only:
no bodies, no faces, no hands with flesh. Built by `build.py` (pieces in `pieces.py`, shapes and materials in
`figparts.py`, shared baking/export/preview code in `../_lib/bakeset.py`). Run `./run.sh [piece ...]` (one Blender
process; `--measure` checks sizes only).

## How they are made
- Each piece is a low poly (UVs packed per piece) baked in Cycles from a high poly to its own 1K maps:
  `maps/<piece>/T_<piece>_BaseColor / Normal (OpenGL) / Mask (R metal, G AO, B curvature, A smoothness) / ORM`,
  plus `T_<piece>_Emission` on pieces with ward-light or frost. `maps/<piece>/bake/` holds the raw passes (can be deleted).
- Material slots (FBX): `<piece>` (cloth, stone, alloy, wood...), `<piece>_glow` (ward-light, blue-white #BFD8FF) and
  `<piece>_frost` (violet frost), all on the same texture set; the glow and frost slots use the Emission map, so
  Unity can flicker or fade ward-light and frost separately. Glow slots only where the old piece had Ward, frost
  only where it had Rune.
- FBX in old axes (Y up, front = -Z in Unity), objects `<piece>` / `<piece>_LOD1`; GLB (LOD0, ORM packed) beside it.
- No `wear` attribute: dirt, damp and tarnish are baked into the maps.
- Previews `previews/<piece>.png`: three-quarter (~50° down), front, side with the 1.8 m figure, a dim cold-light
  panel for glow pieces, and LOD1 when there is one. 3 review rounds.

## Pieces

| Piece | Replaces (old size x × y × z) | New size | Tris LOD0 / LOD1 | Slots | Notes |
|---|---|---|---|---|---|
| vigil_warden | vigil_warden 1.33 × 2.68 × 1.00 | 1.36 × 2.68 × 0.99 | 2176 / 1088 | main, glow | robed, hooded, smooth eyeless pale mask with a small dark closed ring on the brow, ring-topped staff in the right sleeve; sleeves empty (dark cuffs) |
| vigil_sentinel | vigil_sentinel 1.39 × 2.86 × 1.00 | 1.42 × 2.86 × 1.00 | 2604 / 1302 | main, glow | the warden plus alloy shoulder plates, a quiver of ward-bolts, a bladed ring staff |
| ward_frame | ward_frame 1.66 × 2.86 × 0.72 | 1.64 × 2.86 × 0.72 | 5496 / 2748 | main, glow | pale alloy bands in a standing figure's outline round a dim ward-light core, holding a bladed ring staff; no head or face |
| vigil_hands | vigil_hands 2.99 × 3.35 × 1.25 | 3.03 × 3.35 × 1.28 | 3648 / 1824 | main, glow | Elder stone pillar with alloy collars, a closed ring of ward-light on its face, two stone arms holding out open hands, palms up |
| stood_up | stood_up 1.10 × 2.11 × 1.06 | 1.06 × 2.11 × 1.09 | 2018 / 1008 | main, frost | an empty miner's coat on broken pit-props bound with rope, hood up over nothing (dark opening), violet frost on the timber and seams |
| touched_horror | touched_horror 2.50 × 1.99 × 4.20 | 2.44 × 1.96 × 4.20 | 5232 / 2616 | main, glow, frost | a crawler's empty pale shell with twelve splayed legs, a blind head plate, a knot of shadow on its back bristling with violet frost and stabbed by shards of stolen ward-light |
| ward_wraith | ward_wraith 0.31 × 1.15 × 0.36 | 0.32 × 1.14 × 0.34 | 720 / – | glow only | a miner's lantern drawn in dim broken ward-light, trailing a fading wisp; old had Rune + Ward, now all glow (no frost) |
| sump_slime | sump_slime 2.63 × 0.48 × 2.22 | 2.61 × 0.47 × 2.23 | 1012 / – | main | low lumpy grey skin of tailings and lamp oil; not Touched, no glow |
| hollow_banner_back | hollow_banner_back 0.60 × 1.90 × 0.08 | 0.62 × 1.90 × 0.08 | 840 / – | main | the Hollow Banners' back banner: faded red cloth on a cross-bar pole, a ragged empty square cut through it, torn tails; rusty iron ferrule (no Elder alloy) |

Sizes within 5 % on every axis and pivots kept (lowest points: wraith 0.10 m above the floor as before, slime -0.125
as before). 25.6k triangles LOD0 in all.

## Animation and Unity notes
- All are static props in a neutral pose. ward_frame is meant to turn slowly: turn the whole object (it is never
  rigged); the staff and its ring are part of the same mesh. ward_wraith: drift, bob and flicker in Unity. sump_slime:
  ooze with a vertex-offset shader. Vigil figures are ghosts: Unity adds the fade, transparency and the cold light.
- Emission strength in the previews is low (1.1 for glow, 1.0 for frost); set the HDR intensity in the Unity material.

## Still off
- The Vigil masks still read a little like a round port in a hood from the front; a reference picture of the
  Warden's mask would help.
- ward_frame's legs are stacks of bands and read a little like stacked rings close up; fine from the game camera.
- touched_horror's shell plates are soft lumps rather than crisp chitin; the frost tufts are small at game distance.
- The banner's cut-out square has clean edges (the torn tails carry the raggedness).
