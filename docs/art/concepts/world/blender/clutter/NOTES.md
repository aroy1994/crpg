Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Clutter (C9) - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Made 2026-12-13 by Graphic Design (Blender lane 2) from the Track C plan. Nothing is posted or sent. Anthony's OK, relayed by Wesley, is still needed.

## Sheets (each 2048 x 2048 PNG, 4 panels: front/side, 3/4 or top, detail callout)
- `clutter-01-tableware-food-cookware.png`: tableware x9, food x9, cookware x6
- `clutter-02-books-scrolls.png`: books and writing x9, scrolls and maps x6, light sources x9 (unlit)
- `clutter-03-tools-sacks-crates.png`: hand tools x9, sacks, baskets and barrels x9, crates and cargo x9
- `clutter-04-coins-potions-bottles.png`: coins, piles and purses x9, potion bottles x9, bottles, jars and jugs x9
- `clutter-05-alchemy.png`: alchemy gear x9, ingredients x9, workshop furniture x6
- `clutter-06-smithy.png`: smithy large props x6, smithing tools and stock x9, finished smith goods x9

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box points at the detail panel. Labels exist only on the sheet; no object carries text or a logo.

## How to use these sheets

- Each sheet shows 6-9 small items per panel in a neat grid. Sizes are on each sheet's text panel (metres) and repeated in this file; the art is a look reference, the numbers rule. Items are grouped by clutter atlas as the PLAN suggests (tableware and food; books, scrolls, candles; tools, sacks, baskets, crates; coins, potions, bottles; alchemy; smithy).
- About 25-40 small items share each 2048 x 2048 clutter atlas; larger props (anvil, forge, big crates, workshop furniture, grindstone) get their own 512-1024 bakes. Texel density 512 px per metre for props and clutter (Art Direction); 1024 px per metre only for held items seen close.

## Triangle budgets (PLAN section 4)

| Class | Tris |
|---|---|
| tableware | 100-400 |
| book or scroll | 150-600 |
| candle | 100-300 |
| lantern | 400-900 |
| tool | 200-900 |
| sack or basket | 300-800 |
| crate | 100-500 |
| bottle or potion | 200-600 |
| food | 100-600 |
| coin (one) | 30-100 |
| coin pile | 300-1000 |
| alchemy | 500-2500 |
| smithy (anvil, bellows, forge) | 400-3000 |
- LOD1 for pieces over 2k tris.

## Sizes (metres, design targets)

- See each sheet's text panel. Highlights: plate 0.24, mug 0.11 H, loaf 0.22, cheese wheel 0.28 dia., cooking pot 0.30, book 0.22 x 0.15 x 0.04, scroll 0.35 long, candle 0.12 H, lantern 0.28, shovel 1.1, sack 0.55 H, barrel 0.55 H x 0.40, crate 0.35-0.60, coin 0.025 dia. x 0.002, potion flask 0.10, wine bottle 0.30, alembic 0.40, alchemy table 1.2 x 0.6 x 0.85, anvil 0.85 x 0.30 x 0.30 on a 0.45 stump, forge hearth 1.3 x 1.0 x 1.9, ingot 0.20 x 0.06 x 0.04.

## Materials and colour hexes

| Material | Hex |
|---|---|
| oak and crate wood | #7A5634 |
| dark wood | #4A3A2C |
| leather | #5A3A24 |
| burlap and straw | #C2A878 |
| parchment | #E8DCC0 |
| wax red | #9B2A22 |
| pewter | #7D7F7D |
| iron | #2E2B28 |
| dark iron | #4A4640 |
| rust | #8B4A2A |
| clay | #A8583A |
| copper | #B87333 |
| brass | #8C6A3A |
| gold coin | #C9A44C |
| silver coin (warm) | #C0BCB2 |
| copper coin | #B87333 |
| potion liquids | red #9B1B30, amber #D98E1F, green #3E7A4A |

## Pivots (proposal)

- Ground props: centre of the footprint, min Z = 0, front toward -Y. Table items: centre of the base. Hanging items (lantern, kettle, cauldron): top of the hanger. Coin piles: centre of the base. 1 BU = 1 m.

## Rules specific to clutter

- No text, labels, titles or marks on any object: books and scrolls are blank, bottles have no labels, coins are plain and unmarked, the wax seal is a plain blob.
- Lights are unlit: no flame, no glow, no emissive. Forge coals are unlit and metal is cold. Potion liquids are matte or lightly glossy, never glowing; warm colours only (no blue-white, no violet).
- No gore. Food is plain (no animal remains beyond a cooked joint, a cooked fowl and a fish).

## Guardrails (all of them apply)
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- Warm magic only: gold, ember orange, green, amber, red as small emissive-mask areas (strength 1.0 or lower); never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers, writing-like runes or logos on any object. Marks are plain straight engraved lines and simple geometric shapes (diamonds, dots, bands, open curves); nothing may read as a letter, number or rune.
- Rating: Teen (no blood, wounds, gore, nudity). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.

## Flags and open questions

- The first light-source panel showed lit flames; regenerated unlit (first version in _gen/_old/).
- Panels are grids of 6-9 items; individual item sizes come from the text panels, not from the grid art.
- Atlas layout and exact item lists are for Claude Code to choose; any item shown can be dropped.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\world\blender\clutter\ (NOT yet copied; after 9 PM CT, see /workspace/crpg/models/MORNING-COPY.md)
