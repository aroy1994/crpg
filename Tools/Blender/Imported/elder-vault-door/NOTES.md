# Elder Vault Door – Blender kit (Section B, Sheet 8)

Scope: Elder

Personal CRPG concept work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work. DRAFT for Quality Control review.
Built 2026-12-12, about 10:55 PM–11:35 PM CT by Software Developer, Blender 4.2.5 LTS (/workspace/tools/blender).
Conventions copied from /workspace/crpg/models/ravenhold-wall-kit/ (1 BU = 1 m, Z up in Blender, exported Y up; ortho preview cameras, mid-grey backdrop, 3 suns, Cycles CPU + OIDN, AgX).

Source concept: /workspace/crpg/concepts/elder-age/elder-vault-door-01.png (redo attempt 4). The sheet lies flat as a slab; per Wesley it is built UPRIGHT as a wall vault door.

## Rebuild
`cd /workspace/crpg/models/elder-vault-door && /workspace/tools/blender --background --factory-startup --python build_elder_vault_door.py -- --render --export`
(`--quick` = 16-sample renders; the final previews were rendered with --quick because the shared box was overloaded.)

## Files
1. build_elder_vault_door.py – self-contained builder; elder-vault-door.blend (procedural, closed state); elder-vault-door-baked-export.blend
2. build_report.json – counts, bounds, hierarchy, normal/UV checks, GLB/FBX re-import results
3. exports/elder-vault-door.glb / .fbx – whole hierarchy, textures embedded
4. exports/textures/T_elder_vault_<frame|ring_outer|ring_middle|ring_inner>_{BaseColor,Normal,Emissive}.png (1024 px)
5. renders/preview-hero-closed.png, preview-front-rings-turning-scale.png, preview-closeup-sealed-ring.png
6. _old/: superseded render rounds (bright channels; cradle shading fold, fixed by rebuilding the cradle as quad strips)

## Hierarchy and pivots (Unity: rotate the ring objects, not the root)
1. ElderVaultDoor_Root (empty) at ground centre (0,0,0)
2. ElderVault_Frame (mesh, origin 0,0,0, child of Root): static surround ring (outer dia 7.0 m, 1.0 m deep) on a curved cradle foot (1.2 m deep) that stands on the ground.
3. RingPivot (empty, child of Root) at (0, 0, 3.6) = shared ring centre, no rotation.
4. Ring_Outer, Ring_Middle, Ring_Inner: three SEPARATE meshes, children of RingPivot, local origin (0,0,0) = the shared pivot. Each turns about its local door axis (Blender Y; front of the door faces −Y). The preview "turning" render rotates them +32°, −55°, +20°.
5. Radial gaps between rings: 1 cm (outer 2.06–3.0 m, middle 1.16–2.05 m, inner disc 0–1.15 m); frame inner face at 3.02 m.
6. The door (3 rings) is 6.0 m in diameter. Overall 7.0 m wide × 7.1 m tall × 1.2 m deep.

## Sealed-ring sign
1. Pale stone ring (r 0.55–0.78 m) on the inner disc with ONE gap at the top (80°–100°), closed by a short curved plug seated in the gap, a little prouder and narrower than the ring, with hairline joints.
2. No crossbar, no bar across the centre, no theta look. It belongs to Ring_Inner, so it turns with that ring.

## Light channels (dim)
Thin broken arcs: frame (4 arcs at r 3.25), outer ring (3 arcs at r 2.53), middle ring (2 arcs at r 1.6). Emission strength 0.45 (stair/plinth use 6). The broken arcs rotate with their ring, so the "lock" can be read by lining the gaps up.

## Known gaps
1. The sheet's half-open view is an iris; concentric full rings can turn but cannot open as an iris. Opening has to be a separate move in Unity (for example slide or sink the ring set), or a later iris-plate variant.
2. Channels are dim but still read as clear lines in the renders; lower the emission strength in Unity if needed.
3. The coat/thin-film sheen is not baked.

## Pieces (tris / bounds in metres, Blender Z up)
| Mesh | Verts | Tris | Bounds min → max |
|---|---|---|---|
| ElderVault_Frame | 1,012 | 2,004 | (−3.5, −0.6, 0) → (3.5, 0.6, 7.1) |
| Ring_Outer | 936 | 1,860 | (−3.0, −0.364, 0.6) → (3.0, 0.38, 6.6) |
| Ring_Middle | 712 | 1,416 | (−2.05, −0.404, 1.55) → (2.05, 0.38, 5.65) |
| Ring_Inner (with seal) | 578 | 1,144 | (−1.15, −0.615, 2.45) → (1.15, 0.38, 4.75) |
| Total | 3,238 | 6,424 | |
Checks: 0 inward shells and 0 non-manifold edges on all 4; one UVMap each, all in 0–1, 0 overlapping cells (256 grid). Ring_Inner has no light channel, so it has BaseColor + Normal only.

## Verification
GLB and FBX re-imported in an empty scene: same 6-node hierarchy (Root → Frame, Root → RingPivot → 3 rings), RingPivot at (0, 0, 3.6), ring origins at the pivot, same tris and bounds, embedded 1024 px maps (3 per mesh, 2 on Ring_Inner). Not opened in Unity yet.

## Renders – alt text and QA (checked with Read)
1. preview-hero-closed.png: three-quarter view of a huge upright round door of dark polished stone, three nested rings with faint broken pale-blue arcs, a pale sealed ring at the centre, a curved cradle foot, and a 1.8 m mannequin at about a quarter of its height.
2. preview-front-rings-turning-scale.png: flat front view with the three rings turned to different angles (the arc breaks and the seal's plug move off-axis), mannequin for scale.
3. preview-closeup-sealed-ring.png: close view of the pale ring with its single gap at the top closed by a seated curved plug; hairline radial seams on the rings.
QA: no clipping, floating parts or inverted normals; the cradle shading fold in rounds 3–4 is fixed; no crossbar or theta; no faces or text.
