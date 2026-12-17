Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Magic weapons (C3) - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Made 2026-12-13 by Graphic Design (Blender lane 2) from the Track C plan. Nothing is posted or sent. Anthony's OK, relayed by Wesley, is still needed.

## Sheets (each 2048 x 2048 PNG, 4 panels: front/side, 3/4 or top, detail callout)
- `weapons-magic-01-by-family.png`: magic blades (3 arming/great/dagger), hafted (axe, mace, warhammer, maul), reach and ranged (spear, halberd, long bow, crossbow), 3/4 view
- `weapons-magic-02-details-palette.png`: inlay and gem close-ups (sword, axe head, mace head, crossbow stock, bow grip) and the palette and rules

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box points at the detail panel. Labels exist only on the sheet; no object carries text or a logo.

## What a magic weapon is

- A mundane base weapon (see weapons-by-tier, masterwork or fine) plus an inlay-and-gem pack: base plus up to 30 percent triangles. Each family gets its own look: blades with a gold or coloured fuller inlay; axes and hammers with inlaid bands; maces with a socketed gem in the head; staves with socketed gems (see staves-and-wands); bows and crossbows with inlaid bands on limbs and stock.
- Colour per item from the warm palette only; one accent colour per weapon plus gold.

## Dimensions (metres, design targets; same as the mundane base)

| Item | Length |
|---|---|
| Arming sword / great sword / dagger | 0.95 / 1.45 / 0.30 |
| Battle axe / war mace / warhammer / maul | 0.80 / 0.65 / 0.70 / 1.20 |
| Spear / halberd | 1.90 / 2.10 |
| Long bow / crossbow | 1.80 / 0.85 |
| Gems | cut gems 0.01-0.025 across, in plain bronze or gold bezels (not rings) |

## Materials, magic palette and colour hexes

| Material | Hex |
|---|---|
| warm gold (inlay, bezels) | #C9A227 |
| ember orange (inlay, painted) | #E8742A |
| green (inlay, painted) | #2E8B57 |
| amber (inlay, gem) | #E0A030 |
| red (garnet, ruby, inlay) | #B8352A |
| masterwork steel | #C0C2C0 |
| bronze | #8C6A3A |
| dark wood haft | #4A3A2C |
- No emissive or glow on the models; any glow is a later Unity VFX. Inlay colours stay as plain base-colour paint. The painted base colour shows the inlay slightly brighter than the steel; never blue-white or violet.

## Triangle budget (PLAN section 4)

- Mundane base budget plus up to 30 percent: sword 900-2000 (+30%), axe 800-1800, mace 700-1500, hammer 800-1800, spear 500-1200, polearm 1200-2500, bow 700-1500, crossbow 1500-3000. LOD1 over 2k. Texel density 1024 px per metre; 1K maps or the shared metal sheet.

## Pivot and orientation (proposal)

- Same as weapons-by-tier: grip centre at the origin, tip or head toward +Y, flat faces toward +/-Z; bows at the grip; crossbows at the fore-grip. 1 BU = 1 m; exports Y up.

## Guardrails (all of them apply)
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- Warm colours (gold, ember orange, green, amber, red) as painted inlay only; no emissive and no glow on the models (any glow is a later Unity VFX); never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers, writing-like runes or logos on any object. Marks are plain straight engraved lines and simple geometric shapes (diamonds, dots, bands, open curves); nothing may read as a letter, number or rune.
- Rating: Teen (no blood, wounds, gore, nudity). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.

## Flags and open questions

- Rune fix (Dec 13): the earlier sheets had inlay marks that could read as runic letters. Both sheets are redrawn with plain straight engraved lines, simple diamonds, dots, bands and gems only. Model the inlays from those shapes and check by eye that none reads as a letter, number, closed ring or concentric circle. The earlier rune-like version is in _old/ (*-runes-v1).
- Gem list for the magic items: ruby, emerald, amber, topaz gold, garnet, jade (no amethyst, no blue-white diamond, no sapphire here).

## Fix round (Dec 13)
- Both sheets recomposed: all rune-like marks replaced by plain engraved lines, diamonds and dots; gems unchanged. Nothing on the art reads as a letter.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\world\blender\weapons-magic\ (copied from /workspace/crpg/blender-concepts/weapons-magic/)

## Review decisions (12/14, Anthony via Wesley)
- No emissive or glow on the models; any glow is a later Unity VFX. Inlay colours stay as plain base-colour paint. The earlier pending W17/PLAN emissive flag is closed.
