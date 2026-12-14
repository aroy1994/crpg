# Sun artifacts (queue item C6)

**Scope: world.** Six Sun relics: pendant, reliquary casket, hand censer, chalice, staff finial and standing plaque. No Elder Age or Skarn motifs. Every piece carries the Sun emblem: a solid disc with exactly seven rays, ray 1 straight up; no ring, band, halo, glow or emissive. No lettering or engraved marks.

Concept: `docs/art/concepts/world/blender/sun-artifacts/` (two sheets, NOTES.md). The sheets are marked "Draft, not approved"; the queue lists the item as ready. Built 2026-12-14.

## What is here

`sun-artifacts.blend`, `blend/`, `fbx/`, `glb/`, `textures/` (BaseColor, Normal, ORM per piece), `renders/`, `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`. The scripts reuse `../sun-shrine-and-guild-sign/common.py` and `../chapel-interior/common.py`, so those folders must be present.

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| sun_casket | 789 / 393 | 2048 | 0.31 x 0.20 x 0.20 | 2618 |
| sun_censer | 2519 / 1259 | 1024 | 0.21 x 0.21 x 0.45 | 1893 |
| sun_chalice | 679 / 338 | 1024 | 0.11 x 0.11 x 0.22 | 2791 |
| sun_pendant | 650 / 324 | 1024 | 0.08 x 0.01 x 0.32 | 6955 |
| sun_plaque_standing | 521 / 259 | 2048 | 0.25 x 0.12 x 0.35 | 2821 |
| sun_staff_finial | 558 / 278 | 1024 | 0.14 x 0.28 x 0.07 | 3657 |

| Piece | What it is | Sun overall | Pivot |
|---|---|---|---|
| sun_pendant | two-sided Sun on a pointed gold lug, loop of dark leather cord with a gold ferrule on each end | 0.07 | top of the cord; hangs along −Z |
| sun_casket | dark oak box and hipped lid, gold bands, corner posts, feet and clasp, Sun on a gold front panel | 0.10 | centre of the base, front toward −Y |
| sun_censer | gold bowl 0.20 across on a foot, domed lid with five plain vent holes, three chains to a top loop, Sun on the bowl | 0.08 | top of the chains; hangs along −Z |
| sun_chalice | stepped foot, stem with a knop, tapering bowl, Sun on the bowl | 0.07 | centre of the base, Sun toward −Y |
| sun_staff_finial | gold ferrule collar, neck and flat plate (0.07 across), two-sided Sun on a short stem | 0.14 | base of the collar on the staff axis; staff runs along +Y; Sun faces +Z and −Z |
| sun_plaque_standing | arch-topped oak board with a gold edge band, on a stepped oak base with two feet | 0.18 | centre of the base, front toward −Y |

## The Sun emblem

Same rule as C5: disc radius rd, seven kite rays from 0.80 rd to 1.75 rd, base half-width 0.34 rd, overall diameter 3.5 rd. Relief is about a quarter of rd (5 mm on the pendant, 12 mm on the plaque). The emblem is a slightly brighter, smoother gold (#E2C56C) than the vessels (#B9953F), both inside the approved shade range, so it reads on gold-on-gold pieces. On the censer and chalice it is bent to follow the bowl.

## Departures from the concept and the brief

1. **Pendant has no chain section.** The sheet shows a few gold links joining cord to lug; at this size they are replaced by a plain gold ferrule on each cord end. The cord is a hanging loop about 0.6 m round.
2. **Staff finial has no shaft.** The NOTES say the shaft is separate; the collar is sized to slip over the C4 staves (shaft radius 0.018 to 0.02).
3. **No engraving on the finial collar or the censer.** The sheet's collar shows small engraved marks; left plain to stay clear of anything rune-like.
4. **Censer vent holes are baked dents, not real holes.**
5. **Standing plaque's top is a plain round arch**, not the sheet's shouldered arch.
6. **Texture sizes are larger than the texel targets need** (1K and 2K): the emblem's thin rays were ragged at 512. They can be halved on import for distant use.
7. **Triangle counts are mostly below the NOTES' ranges.** The censer is the heaviest at 2,519, nearly all of it chain links. No LOD2.
8. **Casket lid**: the gold hip bands end bluntly at the lid corners, and the grain on the lid's end panels is a little stretched.

## Library change

`_lib/mk.py`: `mat_iron` takes `pitting` (default 1.0, unchanged for every earlier kit). Gold here uses 0.0, because the forged-iron pits made small gold pieces look pocked.

## What a reference would have improved

- How worn or bright the town's Sun gold should be (new-minted or old and rubbed).
- Whether the pendant must show chain links at inventory-icon size.
