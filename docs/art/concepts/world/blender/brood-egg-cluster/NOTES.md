Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Brood-mother egg cluster (C9b) - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Made 2026-12-13 by Graphic Design (Blender lane 2) from the Track C plan. Nothing is posted or sent. Anthony's OK, relayed by Wesley, is still needed.

## Sheets (each 2048 x 2048 PNG, 4 panels: front/side, 3/4 or top, detail callout)
- `brood-egg-cluster-01.png`: DEFAULT 12-sac cluster (front and top views), 5-sac and about 30-sac variants with dimensions, single smooth sac views with attachment pads, sizes, colours and rules

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box points at the detail panel. Labels exist only on the sheet; no object carries text or a logo.

## Brief

- A static prop: smooth, taut, pearly egg sacs clustered on cave rock, for the brood-mother's lair. Warm pale pearl colour. Nothing visible inside the sacs, no glow, no blue-white or violet tint, no fluids or slime. Teen rating. Colour-matched to the brood-mother (/workspace/crpg/meshy-refs/brood-mother/): plates bone-ivory, joints and pads ochre-brown; the brood-mother set itself leaves egg sacs out, so this prop carries them.
- DEFAULT is the 12-sac cluster (medium); the 5-sac (small) and about 30-sac (large) clusters are variants.
- The sacs on the art are my own design. The first version looked like crumpled dough; it was redrawn on Dec 13 as smooth, taut ovoids (old version in _old/).

## Sizes (metres, design targets)

| Piece | Size |
|---|---|
| Single sac: smooth ovoid, taut pearly skin, on a small flattened ochre-brown attachment pad | 0.25-0.35 tall x 0.22-0.30 wide |
| DEFAULT medium cluster: 12 sacs on a rock ledge | 0.95 W x 0.60 H |
| Variant small cluster: 5 sacs on a small rock | 0.60 W x 0.45 H |
| Variant large cluster: about 30 sacs of mixed sizes, uneven mound on a rock outcrop | 1.50 W x 1.10 H |
- Sacs vary in size (about 70-120 percent of the base size) and tilt; no neat grid. Dimensions are design targets; the art proportions are approximate.

## Materials and colour hexes

| Material | Hex |
|---|---|
| sac skin (warm pale pearl, soft satin sheen) | #E4D9C0 |
| sac shadow side (deeper cream) | #C9BB9C |
| attachment pads (ochre-brown) | #8A7A5C |
| cave rock | #6F6A60 |
| dark rock crevices | #4A3C2C |
- The sacs are opaque and smooth: no wrinkles, folds, creases, veins or seams; no subsurface look, no inner shape, no translucency, no emissive, no wet or slime sheen. Pearly means a soft warm satin highlight only (smoothness about 0.35 to 0.45).

## Triangle budget (proposal; the PLAN has no egg-cluster class)

- Single sac 150-400 tris; small cluster 600-1200; medium cluster 1500-3000; large cluster 3000-6000; LOD1 about 40 percent for the large one. Props at 512 px per metre (1K map for the medium and large clusters, one shared sac texture atlas is fine since sacs repeat).

## Pivot and orientation (proposal)

- Cluster: centre of the rock footprint, min Z = 0, front toward -Y. Single sac: centre of its attachment pad. 1 BU = 1 m, Y up on export.

## Guardrails (all of them apply)
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- Warm magic only: gold, ember orange, green, amber, red as small emissive-mask areas (strength 1.0 or lower); never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers, writing-like runes or logos on any object. Marks are plain straight engraved lines and simple geometric shapes (diamonds, dots, bands, open curves); nothing may read as a letter, number or rune.
- Rating: Teen (no blood, wounds, gore, nudity). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.

## Flags and open questions

- Smooth and taut is the rule now (Wesley, Dec 13): model each sac as a clean ovoid with no folds; the paint carries the pearly sheen.
- The art shows the 12-sac default as a ring-and-cluster pile of about 11 sacs in front view; build exactly 12. The 5 and about 30 counts are approximate on the art.
- No egg count rule from the lore; 12 default, 5 and about 30 variants are my suggestions.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\world\blender\brood-egg-cluster\ (copied from /workspace/crpg/blender-concepts/brood-egg-cluster/)
