# Ravenhold Wall Kit – v2 polish pass (Sheet 2)

Scope: Ravenhold

Personal CRPG concept work for Anthony Roy. QC marked v1 PASS WITH CONDITIONS, and Wesley relayed Anthony's go-ahead for this polish pass on 2026-12-12. Built about 10:55–11:35 PM CT.
v1 is archived unchanged in _old/v1-before-polish/ (renders, exports, .blend, script, NOTES, report).

## Tools and command
- Blender 4.2.5 LTS: /workspace/tools/blender
- Build: `/workspace/tools/blender --threads 4 --background --factory-startup --python build_wall_kit.py -- --render --export`
  - At --threads 4, the full render + export run goes past a 13-minute shell call. The final outputs came from two runs: `-- --export`, and `-- --render --skip-sep` (assembly and close-up at 48 samples).
  - The separated view is from the full run at 80 samples.
- GLB check script: _old/verify_glb_v2_tmp.py. It parses the GLB JSON and binary directly with numpy.

## Snapping spec (1 unit = 1 m, exported Y-up)
- Base grid is 4.0 m.
  - **ravenhold_wall_straight** is now 8.0 m (X −4..+4).
  - The rock-outcrop wall and the parapet module are 4.0 m (X −2..+2).
- Wall thickness is 2.0 m (Y −1..+1).
- Walkway is at Z 4.5. The paving top, including the stair landing, is at Z 4.53.
- Outer face is −Y. Pivots sit at the centre of the footprint on the ground.
- Merlon period is 4/3 m: 3 merlons per 4 m (0.80 m merlon, 0.533 m gap). Every module ends on a half gap, so the rhythm carries across seams. The 8 m wall has 6 merlons and the parapet module has 3.
- Inner curb gap for stair entry is at local X +1.8..+4.0 on every straight wall. It is paved flush at 4.53.
- Stair, buttress and parapet use the transform of the wall they attach to. The parapet goes up +4.5 when it caps the rock-outcrop wall.
- Stair geometry: 14 risers of 0.30 m on a 0.40 m run, from local X −3.2 to a 1.4 m landing at X +2.4..+3.8. The landing lands in the curb gap. The side wall has 4 stepped merlons along the flight and 2 on the landing.
- Tower: faces at ±2.5. A wall's pivot sits 2.5 + L/2 from the tower centre: 6.5 m for the 8 m wall, 4.5 m for a 4 m wall.
- Assembly snap check:
  - tower face 2.5 = wall A X 2.5..10.5 = rock wall X 10.5..14.5
  - wall B Y 2.5..10.5
  - stair landing world Y 2.7..4.1 sits inside the wall B curb gap at Y 2.5..4.7
  - landing top 4.53 = paving 4.53

## Counts
"Blender verts" is the mesh vertex count in Blender. "GLB verts" is higher because UV, normal and tangent seams split vertices.

| Piece | Blender verts | GLB verts | Tris | Near-zero tris (before → after cleanup) |
|---|---|---|---|---|
| ravenhold_wall_straight (8 m) | 518 | 2,084 | 944 | 4 → 0 |
| ravenhold_corner_tower | 885 | 3,533 | 1,642 | 0 → 0 |
| ravenhold_wall_stair | 978 | 3,942 | 1,832 | 0 → 0 |
| ravenhold_parapet_crenellated | 216 | 872 | 396 | 0 → 0 |
| ravenhold_buttress | 204 | 832 | 376 | 0 → 0 |
| ravenhold_wall_rock_outcrop (C1 crag) | 885 | 2,820 | 1,718 | 0 → 0 |
| **Kit total** | **3,686** | **14,083** | **6,908** | **0** |

- Combined GLB: 6 nodes, 14,083 GLB verts, 6,908 tris.
- Assembly demo GLB: 7 nodes, 16,167 GLB verts, 7,852 tris.
- The C1 counts for the other 5 pieces match v2 exactly; their geometry is unchanged.
- GLB check on every file:
  - 0 triangles under 1e-6 m²
  - UVs inside 0..1
  - tangents present
  - each piece has 1 material with both baseColorTexture and normalTexture, and 2 embedded images
  - single-piece node translation (0,0,0)

## Textures
Path: exports/textures/<piece>_color.png and <piece>_normal.png, 1024×1024. The 6 pieces are ravenhold-wall-straight, ravenhold-corner-tower, ravenhold-wall-stair, ravenhold-parapet-crenellated, ravenhold-buttress and ravenhold-wall-rock-outcrop.
- **Color:** Cycles diffuse-colour bake. It includes AO darkening, moss and wear.
- **Normal:** Cycles tangent-space bake of the mortar grooves, chip relief and stone grain. Stored as Non-Color.
- **Export material:** the color map goes to Base Color. The normal map (Non-Color) goes through a Normal Map node (tangent, UVMap) to Normal. Roughness 0.9, metallic 0.
- **Formats:** GLB and FBX, with tangent space on and textures embedded.

## C1 fix (QC, 2026-12-12, about 11:40–11:58 PM CT)
Only ravenhold_wall_rock_outcrop's crag changed. Pre-C1 files are archived in _old/v2-before-c1/. C1 test renders are in _old/c1-test-renders/.
- **Height cap:** the crag is now the exact boolean union of 10 faceted convex slate blades (CRAG_BLADES in the script). They are tallest at the centre, step down toward both ends, and lean outward.
  - All points are capped at Z ≤ 4.30.
  - Checked in Python on the final mesh's crag faces: crag max Z = **4.30 m**. There is an assert at ≤ 4.4.
  - That is below the 4.5 m walkway and the 5.2 m parapet sill.
  - The piece's overall bounds max Z is 5.0, which is the wall curb.
- **No flat cut end faces:** the crag stays inside |X| ≤ 1.78 (max measured 1.78), so it is never sliced at the ±2.0 snap planes. The ends are natural, tapering blade faces. The only cuts are hidden: below ground and inside the wall body.
- **Sharper silhouette:** jagged chisel-topped slate ridges and spires. 1,718 tris for the piece, 0 near-zero-area triangles before and after cleanup.
- **Rebuild:**
  - Re-baked: ravenhold-wall-rock-outcrop_color.png and _normal.png, 1024 px.
  - Re-exported: all GLB/FBX files, including the combined and assembly demo files.
  - Re-rendered: all 3 previews at 48 samples, denoised, via `-- --render --render-only` run in parallel with `-- --export`.
- **Visual QA with Read:** in all 3 renders the crag sits well below the parapet sill and walkway, has no flat end face, reads jagged, and is grounded on its earth and moss patch.

## What changed in v2
1. **Stone:** darker, rougher weathered slate. Blocks are noise-distorted, every third course is narrower so the coursing is irregular, block values vary, and there are chip facets and grain. Coping and flagstones are blue-grey. There is moss near bases and on caps.
2. **Rock outcrop:** the boulder pile is replaced by one solid faceted crag. It is a noise-displaced ellipsoid with ridge noise and spires, cut flat at X ±1.9 and inside the wall, then decimated. It has an earth and moss patch at its base, which is exported as part of the piece.
3. **Proportions:** the straight wall is now 8 m with 6 merlons. The curb has a gap for stair entry, and the stair side has merlons.
4. **Mesh cleanup:** degenerate geometry dissolved, beauty triangulation, slivers collapsed or flipped.
5. **Renders:** the parapet is lifted +0.34 in the separated layout so its corbel sits on the floor. Render-only earth patches sit under each piece. The stair is turned 90° in the separated layout so its treads show.

## Renders: alt text
1. renders/preview-separated-iso.png: High isometric view of six dark weathered slate castle pieces spaced apart on a plain mid-grey floor, each on a small patch of earth and moss: a long crenellated wall with six merlons and a small dark human figure for scale, a squat square corner tower with arrow slits and an arched door, a stone wall stair with merlons stepping up its side and an arched opening below, a short crenellated parapet strip, a stepped tapered buttress, and a short wall section anchored by a jagged cluster of dark slate rock spires at its base, well below the walkway.
2. renders/preview-snapped-assembly.png: High isometric view of the pieces snapped into a castle corner on a mid-grey floor: a dark slate corner tower with two long crenellated walls. On the near wall, a stepped buttress stands against the outer face and the end section is anchored by a jagged dark slate crag at its base. On the far wall, a stair with stepped merlons climbs to the walkway beside the tower. A small dark figure by the tower base shows human scale.
3. renders/preview-closeup-materials.png: Close three-quarter view of rough dark slate masonry with irregular block courses and dark mortar, blue-grey bevelled coping caps on evenly spaced merlons, a stepped buttress with sloped weathering caps against the wall, moss on an earth patch at the base, and a jagged cluster of chisel-topped dark slate spires anchoring the wall base below the parapet.

## Visual QA with Read
- **Round 1:** the crag read as a rounded boulder, a wave texture made the rock look striped, and the stair side wall faced the camera. Saved in _old/v2-render-round1.
- **Round 2:** the crag was a boxy lump with large flat cut faces. Saved in _old/v2-render-round2.
- **Round 3:** a single faceted crag with more ridges. Saved in _old/v2-render-round3.
- **Final:**
  - Stone is dark and rough with irregular courses, and the caps are blue-grey.
  - No floating parts, no seam gaps, no flicker bands, no pitch-black faces.
  - Background is plain mid-grey.
  - The parapet strip sits on the floor.
  - The stair treads, landing and side merlons read clearly.
- **Open items:**
  - Both crag issues (monolith look, 6.08 m height) are fixed by C1 above.
  - The brick pattern is still fairly regular next to Sheet 2's rough-cut blocks.
  - Unity import of the GLB and FBX files has not been checked (FBX was checked at file level only).
