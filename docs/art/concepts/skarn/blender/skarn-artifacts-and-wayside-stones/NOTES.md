Scope: Skarn

# Skarn artifacts and wayside stones (C7) - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Made 2026-12-13 by Graphic Design (Blender lane 2) from the Track C plan. Nothing is posted or sent. Anthony's OK, relayed by Wesley, is still needed.

## Sheets (each 2048 x 2048 PNG, 4 panels: front/side, 3/4 or top, detail callout)
- `skarn-wayside-stones-01-views.png`: wayside stone A and B, front with carvings, plus back-left 3/4 views
- `skarn-wayside-stones-02-triskele-detail.png`: triskele callout (QC fix), the same carving at 128/64/48/32 px under overcast light, stone A spiral and the plait and twist bands, art bar and colours
- `skarn-artifacts-01-horn-axe-comb-stave.png`: carved drinking horn, knotwork axe head, bone comb, carved stave head
- `skarn-artifacts-02-amulet-story-stone.png`: triskele amulet on cord (with detail), story-stone, sizes and rules

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box points at the detail panel. Labels exist only on the sheet; no object carries text or a logo.

## Source and QC

- Stones follow the parked model /workspace/crpg/models/skarn-wayside-stones/ (size guide only) and the QC report /workspace/qc/reports/2026-12-13-crpg-skarn-wayside-stones-graphic-design.md (pass with conditions). QC findings carried to this set: the blocking triskele fix and the Owlcat art bar. No v2 model is planned.
- Scope: Skarn only. Open single spirals, open triskele and open plait or twist knotwork are the Skarn motifs. Never closed or concentric rings, no torcs or penannular brooches, no runes or letters.

## Wayside stones: dimensions (metres, design targets)

| Stone | Stone body W x D x H | Incl. turf collar W x D x H |
|---|---|---|
| A: tall slightly leaning slab (about 3 degrees), top broken at an angle | 0.70 x 0.30 x 1.6 | 1.02 x 0.46 x 1.71 |
| B: shorter round-topped stone, slight lean | 0.60 x 0.36 x 1.1 | 0.86 x 0.54 x 1.19 |
- Pivot: footprint centre, ground at Z = 0; the turf skirt sinks about 0.06 m below. Front (carved face) toward -Y in Blender. Back and sides plain. 1 BU = 1 m.

## Triskele on stone B (QC blocking fix)

- Carving about 0.30 m across, groove 18 mm wide, depth 22 mm (2.0-2.5 cm).
- Three arms, each about 0.65 turn (0.6-0.7), an open spiral from an open hub radius about 0.03 m out to R = 0.15 m; every arm end is free; the hub is open (no ring, no disc, the arms do not meet).
- Land between neighbouring arms at least 43 mm, which is 2.4 times the groove width (the QC build had 14 mm = 0.75 x groove; rule is at least 2x).
- Must read as three arms, never rings, at 48 px under overcast light: the 48 px and 32 px panels on sheet 2 are the test. It reads as a three-arm pinwheel at 128 and 64 px and still as three swirling arms at 48 px; at 32 px it is a swirl with three weak arms, so it is not meant to be read below about 48 px (in game it is 23 px at 100 px/m; carve it deep enough that the three separate arms show as three dark strokes).
- Stone A carving (QC passed): one open spiral, 1.5 turns, free inner end and free tail, groove about 20 mm, turn spacing about 4.3 x groove (R about 0.15 m, 0.30 m across).
- Bands (both under the carving, in a shallow channel): A 3-strand plait, about 80 mm tall; B 2-strand twist, about 60 mm tall. Strands dip under at each crossing so no gap is closed by a continuous ridge; gaps are elongated lenses (aspect at least 1.4), never round.

## Art bar (Owlcat hero prop, from QC)

- Put chips, a broken corner and strata in the geometry (stone A: the angled broken top; both: chipped edges and horizontal strata faults), not only in the texture.
- Stronger value contrast and painted facets than the QC build; hand-painted value shifts, no Voronoi look, no hard black ink cracks, no visible tiling.
- A blended moss-cap edge (soft transition, not a hard pasted band), varied lichen (pale green and rust orange, different sizes), turf and earth skirt with peat tone.
- Base colour near #7C766A (the QC build was warmer and 10 percent darker).

## Skarn artifacts: dimensions (metres, design targets)

| Item | Size |
|---|---|
| Carved drinking horn: curved horn, plain bronze rim band at the mouth, plain tip cap, one carved open 3-strand plait band along the middle | 0.40 long |
| Knotwork axe head: socketed bronze head, raised open 3-strand plait band on the blade face, no circles | 0.20 long |
| Bone comb: single row of teeth, a rope-twist top band, no circles | 0.14 x 0.11 x 0.008 |
| Carved stave head: dark oak, smooth rounded knob above a wrapped 3-strand plait band (the wrap band is a plait, not a ring) | top 0.45 of a stave |
| Triskele amulet: flat bronze triskele, arm width 5 mm, gap about 6 mm, arms 0.65 turn, open hub, cord through a small lug on one arm | 0.05 across |
| Story-stone: smooth oval river-stone slab, one open spiral (1.5 turns) and a 3-strand plait band, no runes or pictures | 0.40 x 0.30 x 0.06 |

## Materials and colour hexes

| Material | Hex |
|---|---|
| stone base | #7C766A |
| moss | #5E6B3E |
| pale green lichen | #A9B07C |
| rust lichen | #A8652F |
| peat and turf skirt | #4A3A28 |
| bronze (green-brown patina) | #7A6638 |
| rusted iron | #8B4A2A |
| dark oak | #4A3A2C |
| bone and horn cream | #D9CDB0 |
| leather cord | #5A3A24 |
- Matches the barrow-guardian-arms set (C2b) bronze, wood and moss hexes.

## Triangle budget and textures (PLAN section 4)

- Wayside stones 2000-6000 tris each (PLAN Skarn relic 2-6k; QC build: A 4032, B 2880), LOD1 about 36 percent; textures: 1K maps at about 512 px per metre for the stones (the earlier build used 2048 at about 1000 px per metre; the set rule is 1K at 512 px per metre).
- Horn 1500-3500, axe head 900-2000, comb 600-1500, stave head 1000-2500, amulet 300-900, story-stone 800-2000 tris; held items and small artifacts at 1024 px per metre.

## Pivots (proposal)

- Stones: footprint centre on the ground. Horn: centre of the curve, mouth toward +Y. Axe head: centre of the socket, blade toward +X. Comb: centre of the top edge. Stave head: base of the head on the stave axis, +Y up the stave. Amulet: top of the cord. Story-stone: centre of the underside on the ground.

## Guardrails (all of them apply)
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- Warm magic only: gold, ember orange, green, amber, red as small emissive-mask areas (strength 1.0 or lower); never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers, writing-like runes or logos on any object. Marks are abstract ticks, chevrons, dots and open curves.
- Rating: Teen (no blood, wounds, gore, nudity). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.

## Flags and open questions

- The carvings on the stone panels, the amulet and the story-stone were drawn by a script so they follow the numbers above; the generated art itself shows plain stone. Carving shading is approximate.
- Stone back-left 3/4 views show plain backs; the carved face is on the front sheets.
- The first drinking horn showed small curled scrolls; regenerated with a plain plait band (first version in _gen/_old/) because curls could read as closed spirals.
- Skarn knotwork gaps are the unavoidable weave gaps; QC accepted them in the earlier kit if elongated.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\skarn\blender\skarn-artifacts-and-wayside-stones\ (copied from /workspace/crpg/blender-concepts/skarn-artifacts-and-wayside-stones/)
