Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Sun shrine and guild sign (C5) - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Made 2026-12-13 by Graphic Design (Blender lane 2) from the Track C plan. Nothing is posted or sent. Anthony's OK, relayed by Wesley, is still needed.

## Sheets (each 2048 x 2048 PNG, 4 panels: front/side, 3/4 or top, detail callout)
- `sun-shrine-01-front-elevations.png`: small shrine, large shrine, sun-plaque post (front and side), sun emblem detail
- `sun-shrine-02-three-quarter-materials.png`: 3/4 views of the small and large shrines, materials vignettes, sun emblem tilted to show relief
- `guild-sign-01.png`: wall-bracket guild sign front and 3/4, emblem and bracket detail, free-standing post sign

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box points at the detail panel. Labels exist only on the sheet; no object carries text or a logo.

## Dimensions (metres, design targets)

| Piece | W x D x H |
|---|---|
| Small Sun shrine (plinth, stele with niche, slate gable) | 1.5 x 1.2 x 2.0 |
| Large Sun shrine (3-step plinth, back wall with panel, altar table, 2 oak posts, slate roof) | 2.8 x 2.0 x 3.0 |
| Sun-plaque post (oak post on stone foot, gabled cap, plaque, 2 iron straps) | 0.58 x 0.45 x 2.30 |
| Guild sign board | 0.9 W x 0.7 H x 0.04 thick |
| Guild sign bracket arm | about 1.2 m projection from the wall |
| Free-standing guild post sign | about 2.6 m high; arm about 1.0 m; board 0.9 x 0.7 |
- The three sizes of Sun shrine are existing sizes from the parked model (/workspace/crpg/models/sun-shrine/blend/shrine_geo.py); the art proportions are approximate.

## The Sun emblem (all shrine pieces)

- A solid gold disc with exactly 7 rays. Ray 1 points straight up; the other six are spaced 51.43 degrees apart. No ring, no outline band, no halo, no glow, no emissive.
- Proportions (from shrine_geo.py): disc radius rd; each ray is a kite-shaped pyramid with base half-width 0.34 rd, base starting at 0.80 rd, tip at 1.75 rd, so overall diameter is 3.5 x rd. Disc relief 0.03 m with a gentle dome in the centre; ray ridge peaks about 0.029 m. Rays are separate pointed shapes meeting the disc, not a ring.
| Piece | rd (disc radius) | disc dia. | overall dia. |
|---|---|---|---|
| Small shrine niche | 0.12 | 0.24 | 0.42 |
| Large shrine panel | 0.30 | 0.60 | 1.05 |
| Plaque post | 0.10 | 0.20 | 0.35 |
- The emblem on the concept sheets was drawn to this rule (7 rays counted) and placed on the art; the generated shrine art itself shows an empty niche.

## Guild sign

- The guild emblem is FINAL (Anthony, 12/14): two crossed mining picks under a three-peaked mountain, flat relief carving in grey #7D7F7D on black-stained oak. It replaces the earlier hammer-with-tongs-and-scale idea. Build it as drawn.
- No lettering, no logos. The emblem is carved relief only. The chain links are two short plain functional chains (not decorative rings).

## Materials and colour hexes

| Material | Hex |
|---|---|
| Sun gold | #C9A44C, approved Sun gold, Wesley 2026-12-13 9:10 PM CT (shade range #816931 to #ECD082, hand-painted facets) |
| limewash | #F2EFE6 |
| weathered stone | #8A8578 |
| slate roof | #55585A |
| oak | #7A5634 |
| black iron | #2E2B28 |
| moss | #5E6B3E |
| sign board (black-stained oak) | #1B1B1B, with oak grain showing |
| sign emblem (grey painted relief) | #7D7F7D |
- Sun gold is a plain painted metal, not emissive.

## Triangle budget (PLAN section 4 and proposals)

- Small shrine 2000-4000 tris; large shrine 4000-8000 (LOD1 over 2k); sun-plaque post 800-1500 (the parked model was 572 tris); Sun emblem 300-600 each; guild sign with bracket and chains 1200-2500; free-standing post sign 1500-3000. The PLAN has no explicit shrine or sign budget; these are proposals.
- Hero props: 1K maps at about 512 px per metre (Art Direction); shared trim sheet for the stone, slate and oak where it fits.

## Pivot and orientation (proposal)

- Shrines and posts: pivot at the centre of the footprint on the ground, min Z = 0, front toward -Y. Sign: pivot at the wall plate centre; hung sign hangs along -Z. 1 BU = 1 m.

## Guardrails (all of them apply)
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- Warm colours (gold, ember orange, green, amber, red) as painted inlay only; no emissive and no glow on the models (any glow is a later Unity VFX); never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers, writing-like runes or logos on any object. Marks are plain straight engraved lines and simple geometric shapes (diamonds, dots, bands, open curves); nothing may read as a letter, number or rune.
- Rating: Teen (no blood, wounds, gore, nudity). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.

## Flags and open questions

- The 3/4 views show the sun emblem squeezed to follow the viewing angle; the true emblem is flat and face-on (front sheet).
- Stone and slate are weathered but not seamless dark stone; no blue-white or violet light anywhere.

## Fix round (Dec 13)
- Guild sign emblem: crossed mining picks under a mountain (now FINAL, see Review decisions 12/14). No change to the art.

## Review decisions (12/14, Anthony via Wesley)
- Accepted as drawn: the shorter front roof on the shrine and the emblem plaque. Build both as shown on the sheets.
- The guild emblem is FINAL as crossed picks under a mountain; this is the final emblem.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\world\blender\sun-shrine-and-guild-sign\ (copied from /workspace/crpg/blender-concepts/sun-shrine-and-guild-sign/)
