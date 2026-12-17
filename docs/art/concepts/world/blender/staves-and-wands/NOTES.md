Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Staves and wands (C4) - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Made 2026-12-13 by Graphic Design (Blender lane 2) from the Track C plan. Nothing is posted or sent. Anthony's OK, relayed by Wesley, is still needed.

## Sheets (each 2048 x 2048 PNG, 4 panels: front/side, 3/4 or top, detail callout)
- `staves-and-wands-01.png`: six staves (walking, shod, forked, wrapped, carved, ornate), five wands (bone, wood, brass-capped, gem-tipped, ornate), staff-head and wand-tip details

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box points at the detail panel. Labels exist only on the sheet; no object carries text or a logo.

## Dimensions (metres, design targets)

| Item | Length |
|---|---|
| Walking staff | 1.60 |
| Shod staff (iron foot) | 1.70 |
| Forked staff | 1.55 |
| Wrapped staff (leather grip section) | 1.65 |
| Carved staff | 1.75 |
| Ornate staff (bronze fittings, prong-set gem) | 1.80 |
| Wands (bone, wood, brass-capped, gem-tipped, ornate) | 0.30 / 0.32 / 0.30 / 0.33 / 0.35 |
| Shaft thickness | staves 0.03-0.04, wands 0.012-0.018 |
| Gems | staff 0.04-0.05 long; wand 0.015-0.02 long; set in a basket of 3-4 prongs |

## Design rules

- Carved staff: plain straight engraved bands and simple diamonds only (no chevrons, herringbone, spirals, knotwork, filigree, leaf scrolls, runes or letters). Bone wand: plain straight notches. These are world-scope carvings; no Skarn motifs.
- Gems sit in a basket of prongs or a plain bezel, never a ring-shaped setting that reads as a ring or halo. Ornate staff head: a bronze claw-prong head holding one warm amber gem; no halo, no glow.
- Forked staff: a natural crotch of a branch with leather lashing.

## Materials and colour hexes (base colours)

| Material | Hex |
|---|---|
| oak / ash staff wood | #7A5634 |
| dark wood (wands) | #4A3A2C |
| bone | #D9CDB0 |
| leather wrap | #5A3A24 |
| bronze fittings / brass caps | #8C6A3A |
| gold bands | #C9A227 |
| iron shoe | #4A4640 |
| amber gem | #E0A030 |
| emerald gem | #2E8B57 |
| ruby gem | #B8352A |
- Gems are opaque-ish with high smoothness (no alpha); no amethyst, no blue-white diamond. Gem colour is plain painted base colour.

## Triangle budget (PLAN section 4)

- Staff plain to ornate 600-3000 tris; wand 300-800; magic version base plus up to 30 percent; LOD1 over 2k. Texel density 1024 px per metre; 1K maps or the shared metal sheet.

## Pivot and orientation (proposal)

- Staves: pivot at the grip point (about one third up from the foot for walking, shod, forked, wrapped and carved; the hand hold of the ornate staff), long axis along +Y in Blender, head toward +Y. Wands: pivot at the grip centre, tip toward +Y. 1 BU = 1 m; exports Y up.

## Guardrails (all of them apply)
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- Warm colours (gold, ember orange, green, amber, red) as painted inlay only; no emissive and no glow on the models (any glow is a later Unity VFX); never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers, writing-like runes or logos on any object. Marks are plain straight engraved lines and simple geometric shapes (diamonds, dots, bands, open curves); nothing may read as a letter, number or rune.
- Rating: Teen (no blood, wounds, gore, nudity). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.

## Flags and open questions

- The generated bone wand shows plain notch bands around the shaft; model them as shallow plain notches, not as a repeated ring motif.
- Staff and wand lengths are design guesses from real-world staves and wands; no lore size given.

## Fix round (Dec 13)
- Sheet recomposed: staff and wand decoration redrawn as plain engraved bands, straight lines and diamonds; no filigree, scrolls or rune-like marks; no glow. Earlier ornate version is in _old/ (*-ornate-v1).

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\world\blender\staves-and-wands\ (copied from /workspace/crpg/blender-concepts/staves-and-wands/)

## Review decisions (12/14, Anthony via Wesley)
- No emissive or glow on the models; any glow is a later Unity VFX. Inlay colours stay as plain base-colour paint. The earlier pending W17/PLAN emissive flag is closed.
