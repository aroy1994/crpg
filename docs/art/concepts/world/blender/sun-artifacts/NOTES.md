Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Sun artifacts (C6) - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Made 2026-12-13 by Graphic Design (Blender lane 2) from the Track C plan. Nothing is posted or sent. Anthony's OK, relayed by Wesley, is still needed.

## Sheets (each 2048 x 2048 PNG, 4 panels: front/side, 3/4 or top, detail callout)
- `sun-artifacts-01-pendant-casket-censer-chalice.png`: pendant relic, reliquary casket, hand censer, chalice
- `sun-artifacts-02-finial-plaque-emblem.png`: staff finial, standing sun plaque, sun emblem detail, sizes and palette

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box points at the detail panel. Labels exist only on the sheet; no object carries text or a logo.

## Dimensions (metres, design targets)

| Item | Size | Sun overall dia. |
|---|---|---|
| Pendant relic (sun on a pointed gold lug, dark leather cord with a short plain gold chain section, cord about 0.55 long) | sun 0.07 | 0.07 |
| Reliquary casket (oak box, hipped lid, gold edge bands, corner caps, clasp) | 0.30 x 0.18 x 0.20 | 0.10, on the front gold panel |
| Hand censer (gold bowl 0.20 dia., domed lid with a few plain round vent holes, three chains to a top lug) | 0.20 dia. bowl, 0.45 with chains | 0.08, on the bowl body |
| Chalice (shallow tapering bowl, stem, knop, stepped-cone foot) | 0.22 high, bowl 0.11 dia. | 0.07, on the bowl |
| Staff finial (sun on a short gold stem and flat plate on a gold ferrule collar, oak shaft) | top 0.40 of a 1.8 m staff; plate 0.07 | 0.14 |
| Standing sun plaque (arch-top oak board, gold edge band, stepped oak base with two feet) | 0.35 H x 0.25 W x 0.12 D | 0.18 |

## The Sun emblem

- Same emblem rule as the Sun shrine set (C5): a solid disc with exactly 7 rays, ray 1 straight up, the others 51.43 degrees apart; rays are pointed kite pyramids with base half-width 0.34 rd, base at 0.80 rd, tip at 1.75 rd (overall diameter 3.5 x disc radius rd); relief about 0.03 of the shrine scale, scaled down for small items (about 3 to 6 mm).
- No ring, outline band, halo, glow or emissive. Gold is plain painted metal. The art panels have the emblem placed on a plain gold surface; the generated objects themselves show nothing there.
- The 7 rays are counted on every item on the sheets. On gold-on-gold items (casket, chalice) the emblem is raised and slightly brighter, so it reads by relief and shading.

## Materials and colour hexes

| Material | Hex |
|---|---|
| sun gold | #C9A44C, approved Sun gold (shade range #816931 to #ECD082) |
| bronze fittings | #8C6A3A |
| dark oak | #4A3A2C |
| oak | #7A5634 |
| leather cord | #5A3A24 |
- Chains are plain functional links (small, never a decorative ring motif). Censer vent holes are small plain round holes, not rings of holes forming concentric patterns.

## Triangle budget (PLAN section 4)

- Sun relic 2000-6000 tris (legendary 4000-8000 not used here); in practice pendant 500-1500, chalice 800-1800, casket 1500-3000, censer 1500-3500, staff finial 800-2000 (staff shaft separate), standing plaque 1000-2500. LOD1 over 2k. Texel density 1024 px per metre for held items and the pendant; 512 px per metre for the casket, plaque and censer.

## Pivot and orientation (proposal)

- Pendant: pivot at the top of the cord; censer: pivot at the top of the chains; chalice, casket, plaque: centre of the base on the ground, front toward -Y, Z up; finial: pivot at the base of the ferrule collar on the staff axis, +Y along the staff axis for staff items. 1 BU = 1 m.

## Guardrails (all of them apply)
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- Warm magic only: gold, ember orange, green, amber, red as small emissive-mask areas (strength 1.0 or lower); never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers, writing-like runes or logos on any object. Marks are plain straight engraved lines and simple geometric shapes (diamonds, dots, bands, open curves); nothing may read as a letter, number or rune.
- Rating: Teen (no blood, wounds, gore, nudity). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.

## Flags and open questions

- Only the empty objects came from the art generator; the sun emblems were drawn by a script so each has exactly 7 rays. Perspective views squeeze the emblem approximately; the front view of the emblem is the reference (sheet 2).
- The pendant panel was shifted and its background extended to make room; a faint tone seam in the background is not part of the design.
- The finial's staff shaft is shown as a plain oak shaft with bark-like grain; the plain gold plate has no concentric rings.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\world\blender\sun-artifacts\ (copied from /workspace/crpg/blender-concepts/sun-artifacts/)
