Scope: Elder

# D8 Elder stair and bridge - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Track D row D8, approved by Anthony via Wesley 2026-12-14 9:11 AM CT. Made by Graphic Design (Blender lane 2). Nothing is posted or sent.

Personal CRPG concept work (Anthony-approved exception), not City work, not canon. Source art and lore: /workspace/crpg/concepts/elder-age/ (sheets elder-stair-and-bridge-01.png and its NOTES.md), /workspace/crpg/docs/art-direction.md. Dimensions follow the existing Blender kit notes where one exists (/workspace/crpg/models/elder-stair-and-bridge/NOTES.md).

## Sheets (each 2048 x 2048 PNG, 4 panels)
- `elder-stair-and-bridge-01-stair-and-assembly.png`: curved stair in 3/4, front, side elevation and top plan, plus the stair + bridge + mirrored stair assembly
- `elder-stair-and-bridge-02-bridge-detail-kit.png`: bridge side elevation and top plan, bridge 3/4, a detail of nosings, handrail and ring balusters, sizes, kit pieces, snap rule and colours

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box marks a detail. Labels exist only beside the pictures; no object carries text or letter-like marks. There are no people or silhouettes in the art.

## Brief

- A curved stair and a narrow bridge of dark green-black Elder stone: steps slightly too tall, a ring-shaped railing, no faces, no builders (concept sheet 7). The stair makes a 180-degree U-turn round a central column; the bridge is a narrow arched span that joins the stair's top landing. A second, mirrored stair can sit at the far end (assembly view).
- The concept's solid curved outer wall has large smooth oval openings. Keep them on the stair wall as drawn. The railing is a smooth handrail held by separate free-standing oval stone ring balusters (single rings only).

## Sizes (metres, design targets)

| Piece | Size |
|---|---|
| Curved stair, overall | about 4.78 x 4.78 footprint (base plinth r 2.39), 4.15 H |
| Steps | 11 steps, rise 0.25 (slightly too tall), run about 0.30 on the centre line |
| Landing | 30 degrees of turn at 3.0 m height |
| Tread band | radius 0.5-2.0 (1.5 wide) |
| Column | r 0.51, up to 4.15 m with a plain rounded cap |
| Narrow bridge | span 8.0, deck 1.5 wide, arch rises 0.30 at mid-span, curbs rounded; underside arch 1.3 thick at the ends, 0.35 at mid-span |
- Sizes follow the existing kit notes.

## Modular kit breakdown

| # | Piece | Notes |
|---|---|---|
| 1 | Base plinth | round, r 2.39, stepped edge, no ring of light |
| 2 | Column | r 0.51 to 4.15, plain rounded cap |
| 3 | Tread band | 11 steps + landing; plain carved groove under each nosing (no light) |
| 4 | Outer curved wall | solid, with large smooth oval openings |
| 5 | Handrail | smooth, helical, on the outer edge |
| 6 | Oval ring balusters | 5 separate single rings under the rail |
| 7 | Narrow bridge | one piece; end steps on the art are not part of the kit |
- Snap rule: the stair's top exit face is the plane x = 0, y 0.5-2.0 (centre y 1.25), deck z 3.0, facing -X. Put the bridge at (0, 1.25, 3.0) turned 180 degrees about Z; a second stair turned 180 degrees goes at (-8, 2.5, 0). Pivots: stair at the helix centre on the ground; bridge at the start-end centre at deck level.
- Steps are necessarily right-angled (soften with a small bevel); everything else is curved.

## Materials and colour hexes (plain base colour)

| Material | Hex |
|---|---|
| Elder stone, dark green-black, faint pearly sheen | #1E2B26 |
| worn lighter edges, step nosings | #5C6B63 |
| joint lines, hairline cracks, nosing grooves | #9AA39B |
- Pearly sheen is a soft painted highlight only. No emission, no light channels, no light ring on the floor.

## Triangle budget (proposal)

- Stair 4000-6000 in total; bridge 1500-2500; LOD1 about 40 percent. Textures 2K, 512 px per metre.

## LODs and colliders (Claude Code, build both)

- LODs, rough guide: LOD0 = full kit pieces as on the sheets. LOD1 about 40 percent of LOD0 triangles: drop bevels and small chips, keep the rails and baluster silhouettes as simple prisms. LOD2 about 15 percent: each stair flight as a plain ramp-of-steps block, the bridge as a flat deck with a box rail; one material. Suggested Unity LOD switches at about 60, 25 and 10 percent screen height (tune in the LOD group).
- Colliders: simple only. Every stair run as one or a few boxes or a single convex ramp (steps are walked on as a ramp collider, not a mesh of treads); landings as boxes; the bridge deck as a box; rails and balusters get no collider or one thin box per rail run. No mesh colliders.

## W17 conflicts with the Elder Age concept, and how the sheets resolve them

- **Ring-shaped railing / concentric rings.** The concept calls for a ring-shaped railing. Resolution kept (as in the existing kit): single oval ring balusters, each a separate piece, never nested or concentric, plus smooth oval openings in the wall. FLAG: in top plan the plinth, column and tread band share one centre because that is a spiral stair, a functional shape and not an engraved pattern. No concentric patterns are carved on any face.
- **Blue-white light channels.** The concept (and the earlier Blender kit, which bakes Emissive maps with strength 6) has cold blue-white channels along nosings, deck edges and a light ring on the plinth. Removed: nosings get a plain carved groove, the bridge deck has none, and the plinth ring is dropped. Do not reuse the earlier kit's Emissive textures. Any glow is a later Unity VFX. FLAG.
- **Seamless dark stone.** Same colour as the concept but with visible block joints, worn edges and chips so it is not seamless. FLAG.
- **Solid body with oval cut-outs** (concept) versus free-standing balusters (earlier kit): the sheets show both; the oval openings are kept as the concept drew them.

## Guardrails (all of them apply, rules of 12/14)

- No text or letter-like marks on any object. Engraving is plain geometric only: straight lines, joints, bands, dots, open arcs. Carvings never show faces (Elder rule: hands, doors and stars only, none used here unless a sheet says so).
- No glow and no emissive anywhere: no emission maps, no emissive strength, no glow meshes, halo planes or baked bloom sprites. Any glow is a later Unity VFX. Colours are plain base-colour paint.
- W17: no concentric rings (see the conflict list above for what is kept and why), no seamless dark stone, no blue-white light, no violet or purple, no gore. Rating: Teen.
- Original designs only; do not copy Owlcat, Paizo, other games or any artist. Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no visible tiling. Elder Age stone is the one place dark green-black stone is allowed (art direction section 2), with visible joints per the conflict list.
- Never write to C:\Users\antho\CRPG\Assets and never open Unity: these are concept files only.

## Flags and open questions

- The art's bridge has small end steps; they are not part of the kit. The bridge meets the stair landings directly (see the snap rule).
- Art proportions are approximate; build to the metre numbers.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\elder-age\blender\elder-stair-and-bridge\ (copied from /workspace/crpg/blender-concepts/elder-stair-and-bridge/)
