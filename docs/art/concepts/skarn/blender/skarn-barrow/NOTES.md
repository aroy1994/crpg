Scope: Skarn

# Skarn barrow (D13) - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Made 2026-12-14 by Graphic Design (Blender Track D, approved by Anthony 12/14, relayed by Wesley). Nothing is posted or sent. Concept reference only; nothing was copied to Assets.

## Sheets (each 2048 x 2048 PNG)
- `skarn-barrow-01-views-and-plans.png`: 3/4, side, top, entrance and earth-cut views of the mound and kerb ring, plus drawn plan, section along the passage, front elevation and passage cross-section to build to
- `skarn-barrow-02-kit-pieces.png`: kit: kerb stone A with triskele, B with spiral and plait, C plain, entrance portal, 2 m passage section, empty chamber, mound shell, passage wall detail and the kerb ring layout
- `skarn-barrow-03-carving-and-specs.png`: triskele spec drawing, 128/64/48 px legibility test, granite detail, offerings outside the ring, palette with hexes, triangle budget, pivots, offerings list, guardrails

How to read a sheet: captions sit under each picture (labels never on objects); red dimension lines are metres and are design targets (AI-painted proportions are approximate, so build to the numbers and to the tiles marked "to build to", not to pixel ratios); the green dot on a kit tile is the pivot. No object carries text, a rune-like mark or a logo. 1024 px painted views are in _src/ (box only), with compose.py, which builds the sheets.

## Source and look
- Based on /workspace/crpg/concepts/skarn/barrow-no-one-enters-02.png (Skarn concept NOTES item 15, the W17-audited redraw; Scope: Skarn) and the lore there: a barrow that no one enters; kerb stones carved with triskele spirals and knotwork; offerings (two bowls, a ribboned post, a broken spear) left at a distance; passage and chamber completely empty.
- Reuses the approved Skarn triskele spec from /workspace/crpg/blender-concepts/skarn-artifacts-and-wayside-stones/NOTES.md: 2x land, about 0.65-turn arms, open hub, free arm ends, and it must read at 48 px. The carvings on the kerb stone pictures were drawn by script to those numbers (the generated stone itself was plain); the barrow has no bones or objects inside, on display or anywhere.
- Style: semi-realistic painterly per /workspace/crpg/docs/art-direction.md. Rough mossy granite and turf; no snow in the geometry (snow is a texture overlay later).

## Dimensions (metres, design targets)

| Part | Size |
|---|---|
| Mound | 16.0 diameter, 3.2 high at the centre, turf cap with a low earth skirt |
| Kerb ring | 26 upright rough granite stones around the mound at radius about 8.2, spaced about 1.9 along the ring; entrance on the east side |
| Kerb stone A (triskele) | 1.3 W x 0.5 D x 1.1 H; triskele 0.6 across |
| Kerb stone B (spiral + plait) | 1.4 W x 0.6 D x 0.9 H, rounded top; one open spiral 1.5 turns (0.45 across) and a 3-strand plait band 0.3 wide x 0.08 high |
| Kerb stone C (plain) | 0.9 W x 0.5 D x 1.5 H, slight lean, no carving |
| Entrance portal | two jambs and a lintel 2.0 x 0.5 x 0.3; opening 1.0 wide x 1.4 high; 3 stone steps of 0.2 down to the floor at Z = -0.6 |
| Passage | 6.0 long (three 2.0 m sections), 1.0 clear width x 1.4 clear height, walls 0.4 thick dry-laid granite, flat lintels 0.3 thick on top |
| Chamber | 3.0 x 3.0 x 2.0 clear, rough dry-laid granite, packed-earth floor at Z = -0.6, flat or low corbelled roof; completely empty |
| Offerings | 4 to 6 m outside the ring: 2 bowls 0.25 across, post 1.8 tall with ochre ribbons, spear shaft snapped in two (about 1.1 total) |

Kerb ring pattern: stones go A, B, C in turn around the ring (about 9 A, 9 B, 8 C), carved face outward.

## Triskele spec on kerb stone A (carry from the Skarn artifacts set)

- Three arms, each about 0.65 turn, an open spiral from an open hub radius 0.05 out to R = 0.30 (0.60 across); every arm end is free; the hub is open (no ring, no disc; the arms do not meet).
- Groove 35 mm wide, 30 mm deep; land between neighbouring arms about 90 mm, which is 2.5 times the groove (rule is at least 2x).
- Legibility test: the same carving is shown at 128, 64 and 48 px on sheet 03 (tile T2) under flat overcast light. It reads as three separate arms at all three sizes; do not use it below about 48 px. Keep the groove deep enough that three dark strokes show.
- Stone B carries ONE open spiral (1.5 turns, free inner and outer ends, groove 30 mm) and a 3-strand plait band; the plait strands dip under at each crossing and the gaps are elongated, never round.

## Materials and colour hexes (base colours)

| Material | Hex |
|---|---|
| rough granite | #7C766A |
| darker granite crevice | #5A564E |
| moss | #5E6B3E |
| pale lichen | #A9B07C |
| turf, dry grass | #6E7444 |
| peat, packed earth | #4A3A28 |
| earth cut face | #78604A |
| oak post, bowls | #4A3A2C |
| ochre ribbon | #B8923E |
| iron spear head | #8B4A2A |

## Modular kit breakdown (2 m grid for the passage)

| Piece | Triangle budget (LOD0) |
|---|---|
| K1 kerb stone A | 800-2000 |
| K2 kerb stone B | 800-2000 |
| K3 kerb stone C | 500-1200 |
| K4 entrance portal | 1200-2500 |
| K5 passage section 2 m | 800-1800 |
| K6 chamber | 1500-3000 |
| K7 mound shell with skirt | 1500-3000 |
| Offerings (bowl, ribboned post, spear) | 150-600 each |
- Use 3 kerb meshes instanced 26 times with random yaw (carved face outward) and small scale variation. Whole barrow under 40000 triangles; 1K maps at about 512 px per metre; one granite trim sheet.
- Carvings are normal-map relief (plus real groove geometry only if the budget allows).

## Grid and pivots (proposal)

- 1 Blender unit = 1 m; Z up; ground Z = 0. Passage runs along X, entrance at +X (east), chamber at the -X end.
- Kerb stone pivot: footprint centre at ground, carved face toward -Y, rotate to face outward. Passage section: bottom centre of the 2 m cell at floor level (Z = -0.6), ports at both ends. Portal: floor centre at the threshold. Chamber: floor centre. Mound: centre of the ring at Z = 0.

## LODs and colliders (Claude Code to build)

- Build LODs for every mesh over about 1k triangles: LOD0 at the budget below, LOD1 at about 50 percent of LOD0 triangles, LOD2 at about 20 to 25 percent (silhouette only: drop carving relief, small parts and rivets; merge strakes or planks into flat bands). Rough Unity LOD Group screen heights: LOD0 above 30 percent, LOD1 10 to 30 percent, LOD2 3 to 10 percent, culled below 3 percent. Pieces under 1k triangles need LOD0 only.
- Colliders: simple only. Use a box collider or a low-poly convex collider (about 12 to 32 triangles, separate mesh named <piece>_col, no render material). No mesh colliders, no colliders on small decoration, trim or carved detail, and no collider across a doorway or other opening.
- Kerb stones: one convex collider each (about 12 triangles); the portal two jamb boxes plus a lintel box; each 2 m passage section two wall boxes and a roof box (no collider across the opening); chamber four wall boxes and a floor plane; mound shell one low dome convex or a few boxes (not walkable on top unless you want it).
- Offerings, bowls, ribbons and spear get no collider.
- Whole-barrow LOD2: dome plus kerb ring as one merged mesh of about 800 to 1500 triangles; carvings become texture only.

## Guardrails (all of them apply)
- W17: no concentric rings (spirals stay open, never ring-like), no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- No emissive on any model; warm colours are painted base colour only; any glow is a later Unity VFX. Never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers, writing-like runes or logos on any object. Skarn open spirals, the open triskele and plait or twist bands are the only carved marks; nothing may read as a letter, number or rune.
- Rating: Teen (no blood, wounds, gore, nudity; no bones on display). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.
- Never write to C:\Users\antho\CRPG\Assets; concept reference only, nothing was copied to Assets.

## Flags and open questions
- The chamber and passage are empty on every view (checked on each sheet); there are no bones, coffin, treasure, offerings or light inside.
- The painted mound views show plain kerb stones (carving is only on K1 and K2 and in the drawn specs); the number of carved stones in the ring (A and B in turn) is a design choice from the concept, which carved most of them.
- The earth-cut view (A5, K7) is an exterior mound with an earth face, not a true cutaway; use the drawn section A7 for the interior.
- The painted entrance and passage views are slightly taller than the drawn 1.4 m clear height; build to the numbers.
- The sheet T2 legibility test is a flat render of the spec, not a game render; verify at 48 px in Unity.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\skarn\blender\skarn-barrow\ (copied from /workspace/crpg/blender-concepts/skarn-barrow/, SHA-256 checked file by file)
