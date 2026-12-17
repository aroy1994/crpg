Scope: Skarn

# Skarn props (D14) - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Made 2026-12-14 by Graphic Design (Blender Track D, approved by Anthony 12/14, relayed by Wesley). Nothing is posted or sent. Concept reference only; nothing was copied to Assets.

## Sheets (each 2048 x 2048 PNG)
- `skarn-props-01-props-1-8.png`: high seat, sea chest, fish drying rack, standing stone (open spiral and plait), sledge, cold fire basket, boat shed, rolled sail, and the standing stone carving spec
- `skarn-props-02-props-9-12-and-details.png`: feast table and benches, grain bin, boat cradle, net drying poles, four detail callouts (seat plait, chest corner, shed gable spiral, stone spiral) and a scale lineup of all 12 props
- `skarn-props-03-elevations-and-specs.png`: drawn elevations to build to (high seat, boat shed, chest and table), size table, palette with hexes, triangle budget, pivots, LOD and collider guide, guardrails

How to read a sheet: captions sit under each picture (labels never on objects); red dimension lines are metres and are design targets (AI-painted proportions are approximate, so build to the numbers and to the tiles marked "to build to", not to pixel ratios); the green dot on a kit tile is the pivot. No object carries text, a rune-like mark or a logo. 1024 px painted views are in _src/ (box only), with compose.py, which builds the sheets.

## Source and look
- Based on /workspace/crpg/concepts/skarn/skarn-props-02.png (Skarn concept NOTES item 16, the W17-audited redraw; Scope: Skarn): eight props (high seat, sea chest, fish drying rack, ring-free standing stone, sledge, fire basket, boat shed doors, rolled wool sail on a yard). Four props are added here (feast table and benches, grain bin, boat cradle, net poles) to dress a Skarn hall and boat shed.
- Reuses the approved Skarn motifs: one open spiral (1.5 turns, free ends, groove about 2x spacing rule met) and open plait bands from /workspace/crpg/blender-concepts/skarn-artifacts-and-wayside-stones/NOTES.md. The spiral and plait on the standing stone were drawn by script to those numbers on a plain generated stone.
- Changes from the concept: the fire basket is cold and empty (the concept had glowing embers; no fire light, no emissive); the sea chest has plain flat bar handles and a plain lock plate instead of ring handles; no barrel or hooped bucket is used (round hoops read as rings).
- Style: semi-realistic painterly per /workspace/crpg/docs/art-direction.md.

## Dimensions (metres, design targets, W x D x H)

| Prop | Size | Notes |
|---|---|---|
| P1 High seat | 0.85 x 0.75 x 1.8 | seat 0.5 high, arms 0.7, open plait bands on back posts, top rail and arm fronts |
| P2 Sea chest | 1.1 x 0.55 x 0.55 | flat iron straps, plain rectangular lock plate, flat bar side handles, no rings |
| P3 Fish drying rack | 2.0 x 0.9 x 1.6 | lashed poles, six dried fish as separate meshes |
| P4 Standing stone | 1.1 x 0.5 x 2.4 | one open spiral 1.5 turns, 0.70 across, groove 40 mm, turn spacing about 5 x groove; a 3-strand plait band 0.6 x 0.09 below; moss on the north side |
| P5 Sledge | 1.8 x 0.6 x 0.45 | two curved runners, cross slats, rope lashings |
| P6 Fire basket | 0.6 x 0.6 x 0.9 | four legs, cage of bars; cold black charcoal and grey ash painted in; no fire, no embers |
| P7 Boat shed | 4.0 x 3.0 x 3.4 | eave 2.6, shingle gable, double doors 2.4 wide x 2.3 high, one open spiral and an open plait band on the gable and door posts |
| P8 Rolled sail on yard | 4.0 long x 0.4 diameter | plain rust-red wool, rope lashing, no emblem |
| P9 Feast table + 2 benches | table 2.4 x 0.8 x 0.85; benches 2.4 x 0.3 x 0.45 | plain planks, trestle legs |
| P10 Grain bin | 1.0 x 0.7 x 0.8 | plank box, hinged lid, flat iron corner straps |
| P11 Boat cradle | 3.0 x 1.0 x 0.9 | two timber stocks with sloped supports; the small boat is optional and drawn only for context |
| P12 Net poles | 2.6 x 0.3 x 2.2 | two poles, rope net about 2.0 across, plain wooden floats |

## Materials and colour hexes (base colours)

| Material | Hex |
|---|---|
| dark oak | #4A3A2C |
| weathered oak | #6A5E50 |
| granite | #7C766A |
| moss | #5E6B3E |
| rust iron | #8B4A2A |
| dark iron | #4A4440 |
| rust-red wool | #8A3A2A |
| rope, hemp | #6A5A3A |
| dried fish, dull | #8A7A5A |
| cold ash, charcoal | #3A3632 |

## Triangle budget (LOD0) and pivots

| Prop | Triangles |
|---|---|
| P1 high seat | 1500-3500 |
| P2 sea chest | 800-1800 |
| P3 drying rack with 6 fish | 1200-2500 |
| P4 standing stone | 1500-3500 (carving as normal relief) |
| P5 sledge | 600-1500 |
| P6 fire basket | 600-1400 |
| P7 boat shed | 3000-6000 |
| P8 rolled sail | 400-900 |
| P9 table and 2 benches | 800-1800 |
| P10 grain bin | 600-1400 |
| P11 boat cradle | 800-1800 |
| P12 net poles with net | 1000-2500 |
- Texel density 512 px per metre (1024 for the seat and chest); one oak trim sheet shared by the wooden props. Whole set under 30000 triangles if each is placed once.
- Not a 2 m grid kit; each prop is standalone. 1 Blender unit = 1 m; Z up; props sit on Z = 0; front faces -Y. Pivot at the footprint centre on the ground (boat shed: floor centre of the door side, doors are separate hinged meshes; rolled sail: centre of the roll).

## LODs and colliders (Claude Code to build)

- Build LODs for every mesh over about 1k triangles: LOD0 at the budget below, LOD1 at about 50 percent of LOD0 triangles, LOD2 at about 20 to 25 percent (silhouette only: drop carving relief, small parts and rivets; merge strakes or planks into flat bands). Rough Unity LOD Group screen heights: LOD0 above 30 percent, LOD1 10 to 30 percent, LOD2 3 to 10 percent, culled below 3 percent. Pieces under 1k triangles need LOD0 only.
- Colliders: simple only. Use a box collider or a low-poly convex collider (about 12 to 32 triangles, separate mesh named <piece>_col, no render material). No mesh colliders, no colliders on small decoration, trim or carved detail, and no collider across a doorway or other opening.
- One box collider per prop (chest, bin, table top, seat, sledge, basket); one convex collider for the standing stone; shed: four wall boxes and a roof box with the door gap open; rack, nets, rolled sail, fish and carvings get no collider (or one thin box for the rack).
- LOD2 for the stone: a tapered convex block with the carving as texture only.

## Guardrails (all of them apply)
- W17: no concentric rings (spirals stay open, never ring-like), no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- No emissive on any model; warm colours are painted base colour only; any glow is a later Unity VFX. Never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers, writing-like runes or logos on any object. Skarn open spirals, the open triskele and plait or twist bands are the only carved marks; nothing may read as a letter, number or rune.
- Rating: Teen (no blood, wounds, gore, nudity; no bones on display). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.
- Never write to C:\Users\antho\CRPG\Assets; concept reference only, nothing was copied to Assets.

## Flags and open questions
- The concept's glowing embers in the fire basket are removed: it is cold and empty. If the game wants a lit brazier, that is a Unity VFX and a light, not a model.
- The painted chest and bin carry plait panels on some faces; the chest should be plain planks with iron straps per the numbers; plait is only on the seat, shed, bin panels and stone.
- The gable spiral on the shed is painted by the image model and may look like more than 1.5 turns at small size; build it as the single open spiral in the stone spec.
- The boat cradle picture shows a small boat on it; it is context only.
- Pitched sizes are design targets; the painted lineup tile is a rough scale aid.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\skarn\blender\skarn-props\ (copied from /workspace/crpg/blender-concepts/skarn-props/, SHA-256 checked file by file)
