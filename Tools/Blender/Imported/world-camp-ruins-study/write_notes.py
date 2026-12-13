import json, re
r=json.load(open('build_report.json')); v=json.load(open('reimport_verify.json')); S=v['_summary']
ALT={
"camp-tent-aframe":"Worn canvas A-frame tent on a ridge pole with two end poles, guy ropes and stakes; one front flap folded open.",
"camp-lean-to-shelter":"Bark-pole lean-to on two forked posts, seven sloping roof poles under a canvas sheet, a few stones in front.",
"camp-bedroll-rolled":"Rolled muted-green wool bedroll tied with two leather straps.",
"camp-bedroll-unrolled":"Unrolled wool bedroll with a rolled pillow end and a folded canvas blanket.",
"camp-stool":"Three-legged round wooden camp stool with stretchers.",
"camp-cooking-pot-tripod":"Iron cooking pot hanging by a chain from a lashed bark-pole tripod over charred logs and warm embers.",
"camp-backpack-satchel":"Leather backpack with green leather flap, front pocket, canvas side pockets, shoulder straps and a wool roll.",
"camp-canteen":"Flat leather-wrapped canteen lying down with brass neck, cork and a loose leather strap.",
"road-lamp-post":"Timber lamp post on a stone footing with an iron arm and a hanging lantern with a warm amber glow.",
"road-noticeboard":"Roofed plank noticeboard on two posts with four blank parchment sheets.",
"road-barricade":"Timber X-frame road barricade with two crossbeams.",
"road-wooden-footbridge":"Arched plank footbridge with two stringers, posts and curved handrails.",
"road-stone-bridge-parapet":"Cut-stone bridge parapet section with coping slabs, one slab fallen in front.",
"road-horse-trough":"Plank horse trough with iron bands on two stone trestles, filled with dark water.",
"road-wagon-body":"Weathered plank wagon body with stakes, four spoked iron-tired wheels and a draw tongue.",
"road-fence-post-rail":"Post-and-rail fence: three pointed posts and four rails.",
"road-fence-picket-rough":"Rough split-timber picket fence with uneven pointed pickets on two rails between bark posts.",
"road-fence-broken":"Broken fence: one upright post, one leaning, one fallen, rails sagging and lying on the ground.",
"road-cairn-stacked":"Mossy stacked-stone trail cairn of seven stones with loose stones at its base.",
"road-milestone-tall":"Tall round-topped mossy stone waymarker on a plinth with one blank vertical notch.",
"ruin-broken-stone-arch":"Cut-stone arch on two block piers with a gap where voussoirs have fallen; a fallen block and rubble in front.",
"ruin-wall-corner":"L-shaped ruined block wall corner with stepped broken tops and rubble.",
"ruin-wall-stub":"Short mossy broken block wall with three fallen blocks in front.",
"ruin-column-drum-tall":"Fallen fluted column drum lying on its side with small rubble.",
"ruin-column-drum-short":"Short octagonal column drum standing slightly tilted.",
"ruin-column-drum-split":"Half of a split fluted drum lying flat side down, a quarter chunk and chips beside it.",
"ruin-cobblestone-cluster":"Irregular patch of rounded cobblestones.",
"ruin-flagstone-cracked-a":"Square flagstone cracked into three pieces.",
"ruin-flagstone-cracked-b":"Rectangular flagstone cracked into four pieces.",
"ruin-flagstone-mossy":"Mossy flagstone with chipped corners.",
"ruin-rubble-scatter-small":"Small scatter of stone rubble.",
"ruin-rubble-scatter-medium":"Medium scatter of tilted cut blocks and stone rubble.",
"ruin-rubble-scatter-beams":"Two fallen timber beams, one propped on a rubble pile, with cut blocks.",
"ruin-stone-steps-stub":"Broken four-step stone stair stub, narrowing at the top, with a fallen block.",
"crypt-stone-altar":"Plain block stone altar on a plinth with an overhanging top slab.",
"crypt-iron-portcullis":"Riveted iron portcullis with nine spiked bars and four cross straps.",
"crypt-hanging-iron-cage":"Empty octagonal iron cage with cone cap and three chain links (shown on a render-only gallows).",
"crypt-floor-grate":"Square iron floor drain grate with a frame and crossed bars.",
"crypt-wall-torch-sconce":"Wall-mounted iron torch bracket holding a wooden torch with a warm flame (shown on a render-only wall).",
"crypt-standing-brazier-tall":"Tall three-legged iron brazier with a bowl of warm glowing coals.",
"crypt-wall-brazier":"Wall-mounted iron brazier bowl on brackets with warm glowing coals (shown on a render-only wall).",
"crypt-iron-door-intact":"Heavy oak plank door with three riveted iron straps and a ring pull.",
"crypt-iron-door-broken":"Splintered oak door with a missing plank, a bent strap and plank fragments on the ground.",
"crypt-stone-bench":"Plain stone slab bench on two block legs.",
"crypt-urn-stone":"Plain lidded stone funerary urn on a square plinth.",
"study-bookshelf-empty":"Tall empty oak bookshelf with four shelves.",
"study-bookshelf-stocked":"Tall oak bookshelf stocked with blank brown, green and oxblood leather books.",
"study-writing-desk":"Oak writing desk with a three-drawer pedestal, brass knobs and a back gallery.",
"study-scroll-rack":"Oak 3x3 cubby rack holding blank rolled parchment scrolls.",
"alchemy-apothecary-cabinet":"Oak apothecary cabinet with 36 small drawers, brass knobs and two lower doors.",
"alchemy-worktable":"Heavy oak worktable with a lower plank shelf.",
"alchemy-bottles-amber":"Set of six muted amber glass flasks, bottles, vials and a jar, with corks.",
"alchemy-bottles-green":"Set of six muted green glass flasks, bottles, vials and a jar, with corks.",
"alchemy-bottles-clear":"Set of six clear smoky glass flasks, bottles, vials and a jar, with corks.",
"alchemy-flasks-rack":"Small oak test rack holding six corked vials in amber, green and clear glass.",
"alchemy-mortar-pestle":"Weathered stone mortar with a pestle leaning in it.",
"alchemy-brass-scales":"Muted brass balance scales with an iron beam and two hanging pans.",
"study-candelabra":"Iron five-candle candelabra with brass cups, cream wax candles and small warm flames.",
"study-books-stack":"Stack of five closed blank leather books.",
"study-chest-ironbound":"Medium plank chest with iron bands, lock plate and side handles.",
"study-strongbox-small":"Compact oak strongbox with iron corner caps, bands, lock plate and top handle.",
"study-chest-open-empty":"Empty wooden supply chest with its iron-strapped lid open on hinges.",
"study-wooden-chair":"Simple oak study chair with a three-slat ladder back.",
"alchemy-alembic-stand":"Iron ring stand holding a green glass flask with a clear alembic head and spout into an amber vial, over a small brass burner.",
"study-inkwell-tray":"Oak tray with a dark stoneware inkwell, a feather quill and a blank parchment sheet."}
src=open('build_world_camp_ruins_study.py').read()
order=re.findall(r'\("((?:camp|road|ruin|crypt|study|alchemy)-[a-z0-9-]+)", p_',src)
assert len(order)==65 and set(order)==set(ALT), len(order)
KIND={"crypt-wall-torch-sconce":"Wall: back-centre (back face Y=0, mount Z=0, faces -Y)","crypt-wall-brazier":"Wall: back-centre (back face Y=0, mount Z=0, faces -Y)","crypt-hanging-iron-cage":"Hanging: top-centre at top of chain (hangs below Z=0)"}
rows=[]
for i,n in enumerate(order,1):
    c=r['pieces'][n]; d=c['dims_m']; em=' (emissive)' if r['bake'][n]['emission_strength']>0 else ''
    rows.append("| %d | %s | %.2f x %.2f x %.2f | %s | %s | %s | %s%s |"%(i,n,d[0],d[1],d[2],format(c['tris'],','),format(c['verts'],','),KIND.get(n,'Ground-centre (0,0,0)'),ALT[n],em))
sb=S['showcase_bounds_m']
sbl="\n".join("%d. %s: %.2f x %.2f x %.2f m (X x Y x Z, Blender axes, re-imported file)"%(k,f,*x['dims_xyz_blender']) for k,(f,x) in enumerate(sb.items(),1))
B="\x60"
tot=sum(c['tris'] for c in r['pieces'].values())
notes="""# World Camp, Ruins & Study Pack (CRPG, Wave 4) - NOTES

Scope: world (generic world dressing); no Elder Age or Skarn faction motifs.
Pack tag: world (generic world dressing). No Elder Age or Skarn faction motifs.

Personal CRPG world-dressing pack for Anthony Roy, relayed by Wesley. DRAFT for Quality Control. Built 2026-12-13 (about 12:35-1:05 AM CT) in Blender 4.2.5 LTS.

## Build and verify commands
1. Build, render, bake and export: BT/workspace/tools/blender --threads 4 --background --factory-startup --python build_world_camp_ruins_study.py -- --render --exportBT (add BT--quickBT for 12 samples).
2. Re-import check: BT/workspace/tools/blender --background --factory-startup --python verify_world_camp_ruins_study_reimport.pyBT writes reimport_verify.json. BTwrite_notes.pyBT regenerates this file from build_report.json + reimport_verify.json.
3. Shared helpers (C1 clean_bmesh, mesh_checks, three-sun lights, bake, GLB/FBX export) are copied verbatim from the Wave 1 village script (itself from post-C1 Kit 7).
4. Cycles is kept polite: threads_mode FIXED, 4 threads, 22 samples + OpenImageDenoise for renders, 1-sample bakes.

## Conventions
1. 1 BU = 1 m. Z up in Blender; .glb and .fbx are Y-up (FBX axis_forward -Z, axis_up Y, FBX_SCALE_ALL).
2. Pivots: floor pieces are ground-centre (bbox XY centre at 0,0; min Z = 0). Wall props (crypt-wall-torch-sconce, crypt-wall-brazier) are back-centre: back face on Y = 0, mount point Z = 0, prop projects toward -Y. The hanging cage pivots at the top of its top chain link and hangs below Z = 0.
3. Cleanup on every piece before UV: each part gets a tiny 0.1-0.3 % scale about its own centre (so exactly touching parts never weld into non-manifold edges), then the C1 pass: merge 1e-5, dissolve degenerate 2e-4, beauty triangulate, collapse slivers under 1e-6 m2, recalculate normals outward.
4. One UVMap per piece (smart_project + pack_islands), inside 0-1, 0 overlap cells.
5. Textures: per-piece 512x512 baked maps (Wesley-approved for 100+ scale) in exports/textures/T_<piece>_BaseColor.png and T_<piece>_Normal.png (tangent space, Non-Color); T_<piece>_Emissive.png only on the 6 warm-light pieces (lamp-post lantern, pot-tripod embers, torch flame, both braziers' coals, candelabra flames). Embedded in both .glb and .fbx. Metallic 0; roughness 0.8 default, 0.15 bottle sets, 0.3 rack and alembic, 0.5-0.6 iron/brass-heavy pieces.
6. Glass is baked as opaque tinted glass (muted amber, muted green, clear smoky grey), low roughness, no transmission; assign a transparent shader in Unity if see-through glass is wanted.
7. Content (W17): no concentric-ring motifs, no dark green-black seamless stone, no blue-white light, no violet; no text, letters, numbers, runes or watermarks; no faces, skulls, bones, gore or blood. Sheets, scrolls and books are blank; the milestone notch is a plain slot.
8. Render-only items (not exported): 1.8 m faceless scale figure on each sheet, plain grey display walls behind the 2 wall props, and a grey display gallows for the hanging cage.

## Pieces (65)
Built dims are X x Y x Z in metres. Tris and Blender verts are after cleanup; tris match on re-import.

| # | Piece (exports/<name>.glb/.fbx) | Built dims (m) | Tris | Blender verts | Pivot | Alt text |
|---|---|---|---|---|---|---|
""".replace("BT",B) + "\n".join(rows) + """

Total: 65 pieces, %s tris.

## Showcases (exports/)
1. world-camp-ruins-study-showcase-camp-road / -ruins-crypt-a / -ruins-crypt-b / -study-alchemy (.glb and .fbx): the contact-sheet layouts (pieces only).
2. world-camp-ruins-study-showcase.glb and .fbx: master showcase, the four layouts side by side along Y at 14 m pitch.

Exact showcase bounding dimensions from the exported files:
%s

## Re-import verification (reimport_verify.json)
1. Files checked: %d (65 .glb, 65 .fbx, 4 group showcase .glb, master showcase .glb + .fbx), %d meshes, %s tris.
2. Degenerate tris (< 1e-9 m2): %d. Slivers (< 1e-6 m2): %d. Non-manifold edges (after welding UV-seam splits): %d. Inward shells: %d.
3. UV failures (not exactly 1 map, outside 0-1, or overlap): %d. Texture failures (missing or blank BaseColor/Normal): %d.
4. Max violet pixel %% in BaseColor/Emissive maps: %s. Max blue-white pixel %% in Emissive maps: %s.
5. The four group-showcase .fbx files were exported too but not re-imported (same meshes as the checked .glb files).

## Renders (renders/, 1600x900, Cycles)
1. contact-sheet-01-camp-road.png: 20 pieces + scale figure.
2. contact-sheet-02-ruins-crypt-a.png: 13 pieces + scale figure.
3. contact-sheet-03-ruins-crypt-b.png: 12 pieces + scale figure; wall props on display walls, cage on a display gallows.
4. contact-sheet-04-study-alchemy.png: 20 pieces + scale figure.
Pieces are at true scale, so the smallest props (canteen, inkwell tray, vials) read small on the sheets.
""" % (format(tot,','), sbl, S['files'], S['meshes'], format(S['tris'],','), S['deg'], S['sliver'], S['nonmanifold'], S['inward'], S['uv_fail'], S['tex_fail'], S['violet_px_pct_max'], S['bluewhite_emissive_px_pct_max'])
open('NOTES.md','w').write(notes)
open('PROGRESS.md','w').write("""# PROGRESS - world-camp-ruins-study
1. 2026-12-13 ~12:35 AM CT: script written; first build 65/65 pieces, 12 had non-manifold welds from exactly touching parts.
2. ~12:45 AM CT: added the pre-join micro-scale guard; build QC 0 failures; first renders. Broken door top batten floated; fixed (battens at 0.4/0.9 m). First run log archived in _old/build-full-run1.log.
3. ~12:55 AM CT: final build, render, 512 px bake and export done.
4. ~1:00 AM CT: re-import verification of 136 files: all zero (degenerate, sliver, non-manifold, inward, UV, texture, violet, blue-white).
5. Next: Quality Control review via Wesley.
""")
print(len(rows), tot)
