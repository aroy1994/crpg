Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Shields (C2) - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Made 2026-12-13 by Graphic Design (Blender lane 2) from the Track C plan. Nothing is posted or sent. Anthony's OK, relayed by Wesley, is still needed.

## Sheets (each 2048 x 2048 PNG, 4 panels: front/side, 3/4 or top, detail callout)
- `shields-01-by-tier-front.png`: round, heater, kite and buckler, 4 tiers each, front views with dimensions
- `shields-02-side-back-detail.png`: side and 3/4 profiles, back views (grip bar, arm straps), boss and rim detail, size and construction table
- `shields-03-faction-variants.png`: Blackwood and Hollow Banner versions of round, heater and kite; side and 3/4 views; faction-mark detail

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box points at the detail panel. Labels exist only on the sheet; no object carries text or a logo, except the fictional faction crests (see Fix list).

## Dimensions (metres, design targets)

| Shield | Size | Thickness | Boss |
|---|---|---|---|
| Round | 0.75 diameter | 0.05 | 0.15 wide x 0.06 high |
| Heater | 0.70 high x 0.55 wide, gently curved | 0.04 | none |
| Kite | 1.00 high x 0.50 wide, curved | 0.04 | none |
| Buckler | 0.30 diameter | 0.04 | 0.12 wide x 0.05 high |

## Construction and tiers

- The round shield boss is ONE smooth plain low dome sitting on the face: no flange, collar, steps, ridges or engraved rings. The thin rim band is a plain functional edge, not a motif. Round faces: radial planks or plain colour; no painted bands or swirls.
- Backs: round has a central iron grip bar and two arm straps; heater has two arm straps and a grip strap; kite adds a long shoulder strap. Bare worn wood and leather.
- crude: rough uneven planks, lashed cord, lumpy iron boss, bare wood. common: planked, plain iron edge, plain painted or linen face. fine: leather-covered face, steel edge, bronze studs or rivets. masterwork: solid painted face (deep green, or red-brown with a cream band on heater/kite only), polished steel edge, gold studs. No emblems on base shields.
- Variants: Blackwood and Hollow Banner versions of all three styles (round, heater, kite); plus the buckler if wanted.

## Materials and colour hexes (base colours)

| Material | Hex |
|---|---|
| rough plank wood | #8A6A44 |
| ash / oak planks | #7A5634 |
| leather facing | #5A3A24 |
| crude iron | #4A4640 |
| common iron | #6E6B66 |
| fine steel rim | #A4A8A8 |
| masterwork steel rim | #C0C2C0 |
| bronze studs | #8C6A3A |
| gold rivets | #C9A227 |
| masterwork paint green / cream / red-brown | #2F5233 / #D8CFAE / #7A3A2A |
| Blackwood paint | #151515 |
| Blackwood silver raven | #C0C4C8 |
| Blackwood red border | #8B1E1E |
| Hollow Banner old paint (brown / red) | #5A3F2E / #7A3A2A |
| Hollow Banner bare wood patch | #B79A70 |
- Use the shared /workspace/crpg/models/_shared/trim-sheets/metal-sheet strips where they fit (wood, leather, iron, Blackwood iron, Hollow Banner grey).

## Triangle budget (PLAN section 4)

- Shield, all styles: 1000-2500 tris; LOD1 (about 50 percent) over 2k. Texel density 1024 px per metre for held items; 1K maps or the shared metal sheet.

## Pivot and orientation (proposal)

- One mesh per shield at the origin; pivot at the centre of the arm grip on the back face (where the forearm sits). Front-face normal toward +Y in Blender (the same long-axis convention as the weapons), up = +Z; 1 BU = 1 m, exports Y up. Confirm against the Unity shield socket.

## Guardrails (all of them apply)
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- Warm colours (gold, ember orange, green, amber, red) as painted inlay only; no emissive and no glow on the models (any glow is a later Unity VFX); never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers or writing-like runes on any object, and no real logos (the fictional faction crests are the exception). Marks are plain straight engraved lines and simple geometric shapes (diamonds, dots, bands, open curves); nothing may read as a letter, number or rune.
- Rating: Teen (no blood, wounds, gore, nudity). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.

## Flags and open questions

- Blackwood raven: flat raised silver silhouette, wings spread, heavy straight beak, shaggy throat feathers, wedge tail, head turned in profile; matte black #151515 with a thin red #8B1E1E border. Claude Code remodels the raven from this written description, not from the sheet art (Anthony, 12/14). Hollow Banner: no badge, a ragged chisel-cut empty patch of bare wood with nail or stitch holes. These are fictional faction crests, not logos (Anthony, 12/14); keep both marks.
- The kite style is drawn with the same face design as the heater on sheet 3 (art limitation); vary only the outline.
- Blackwood scope question (world vs Ravenhold) defaults to world.

## Fix round (Dec 13)
- Raven fix (Dec 13 fix round): the Blackwood raven on sheet 3 (the black Blackwood shields and the faction detail) is drawn as a raven, not an eagle. It is a flat raised silver (#C0C4C8) silhouette. Per Anthony 12/14, Claude Code remodels it from the written description (heavy straight beak, shaggy throat feathers, wedge tail), not from the sheet art. Older version kept in _old/ (*-eagle-v1 files).

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\world\blender\shields\ (copied from /workspace/crpg/blender-concepts/shields/)

## Review decisions (12/14, Anthony via Wesley)
- Faction crests (Anthony, 12/14): the Blackwood raven and the Hollow Banner mark are fictional faction crests, not logos. Keep them. The no-logos rule does not apply to them.
- Raven (Anthony, 12/14): Claude Code remodels the raven from this written description, not from the sheet art: heavy straight beak, shaggy throat feathers, wedge tail; flat raised silver silhouette, wings spread, head in profile. Applies to the Blackwood shields and the Blackwood crossbow stock.
