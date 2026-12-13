
import json, os, sys
K = {
 "ravenhold-gatehouse": dict(title="Ravenhold Gatehouse kit (Sheet 1)", sheet="/workspace/crpg/concepts/ravenhold/ravenhold-gatehouse-01.png", script="build_ravenhold_gatehouse.py",
   pivot="Tower: centre of base, Z=0. Gate block: footprint centre, Z=0, gate faces -Y. Portcullis: bottom-centre (raise along +Z, slides in the 0.2 m groove cut 0.55-0.75 m behind the gate face). Wall banner: bottom-centre, hangs from the gate-block iron bracket, front faces -Y. Crag: footprint centre on ground, plateau top at Z=3.0 (building placement height), skirt sinks to Z=-0.2. Assembled: crag at origin; gate block at (0,0,3); towers at (+/-5.6,-1.2,3), left rotated 180 deg; portcullis at (0,-2.75,4.7) shown half raised; banners at (+/-2.15,-3.4,5.75).",
   alt=["preview-iso-overview.png: High three-quarter view of a dark slate-stone gatehouse on a single grey rocky crag on a plain mid-grey floor. Two squat round towers with tall conical slate roofs and arrow slits flank a gate block with a hipped slate roof, an arched passage with an iron and timber portcullis half raised, and two black banners with a plain silver bird. An earth ramp climbs the front of the crag to the gate. A small dark human figure stands on the ground in front for scale.",
        "preview-alt-view.png: Low front-left view of the same gatehouse on its crag, showing the towers' string courses and slits, the arched gate with its stone voussoir ring, the banners and the ramp, with the human figure for scale.",
        "preview-baked-export-check.png: The same three-quarter view rendered with the exported baked 1024 px colour and normal maps instead of the procedural materials, to show what Unity will receive."]),
 "raven-tower-top": dict(title="Raven Tower Top kit (Sheet 3)", sheet="/workspace/crpg/concepts/ravenhold/raven-tower-top-01.png", script="build_raven_tower_top.py",
   pivot="Tower top: centre of base, Z=0; drum radius 2.6 m so it can cap a 2.6 m radius tower shaft or stand on the ground. Perch ledge: wall-plate back face at X=0 (mount against a wall facing +X), lowest point Z=0. Raven: between the feet, Z=0, beak toward +X. Ladder: centre of the rails' foot, Z=0, wall stand-offs on -X. Assembled: tower top at origin, ladder at (2.8,0,0), 6 ravens on perch bars.",
   alt=["preview-iso-overview.png: High three-quarter view of a round dark slate-stone tower top on a mid-grey floor: a stone drum with an open timber-posted gallery, a stone cornice and a conical slate roof with an iron finial. Weathered timber perch ledges on diagonal braces stick out around it at two heights, small black ravens sit on several perches, and a timber ladder leans on one side. A small dark human figure stands at the base for scale.",
        "preview-alt-view.png: The four kit pieces laid out separately on mid-grey: the tower top, a single timber perch ledge, a small black raven, and the ladder, with a dark human figure for scale.",
        "preview-baked-export-check.png: The assembled tower rendered with the exported baked colour and normal maps."]),
 "moor-farmstead": dict(title="Moor Farmstead kit (Sheet 4)", sheet="/workspace/crpg/concepts/ravenhold/moor-farmstead-01.png", script="build_moor_farmstead.py",
   pivot="Every piece: footprint centre at ground, Z=0 (longhouse footing and tree roots sink to -0.1, ground-patch edges dip to -0.12). Longhouse: main door faces -Y, second door in the +X gable. Sheepfold opening faces +X/-Y. Assembled: ground at origin, longhouse (-2,4,0), sheepfold (-5.5,-4.2,0), peat stack (5.5,-3,0), thorn tree (5.6,5,0) rotated -10 deg.",
   alt=["preview-iso-overview.png: High three-quarter view of a moor farmstead on a patch of olive-brown moor grass on a mid-grey floor: a long low rough-stone longhouse with stone gables and a dark slate roof weighted with rows of stones, an oval dry-stone sheepfold with on-edge coping stones and a gap entrance, a rounded dark-brown peat stack and a wind-bent thorn tree. A small dark human figure stands in the yard for scale.",
        "preview-alt-view.png: Low front-left view of the same farmstead showing the longhouse front door and small windows, the sheepfold, the peat stack and the leaning thorn tree, with the human figure.",
        "preview-baked-export-check.png: The farmstead rendered with the exported baked colour and normal maps."]),
 "moor-and-slate-props": dict(title="Moor and Slate Props kit (Sheet 5)", sheet="/workspace/crpg/concepts/ravenhold/moor-and-slate-props-01.png", script="build_moor_and_slate_props.py",
   pivot="Every prop: footprint centre on the ground, Z=0, at world origin. Wool bale ropes dip 3 cm below Z=0 (bale settles into the ground). Accent: the sheet's heather violet is replaced with muted rust/ochre (leather wraps, dye mark, lichen, weights) so violet stays Elder-Age only.",
   alt=["preview-iso-overview.png: Nine moor props spaced out in two rows on a mid-grey floor with a dark human figure for scale: a short dry-stone wall with coping stones, a timber field gate with cross braces, a slate quarry cart on a short rail track, a stack of split slates, a roped cream wool bale with a rust dye mark, a shepherd's crook with a rust leather wrap, a tapered wayside marker stone ringed with small stones and grass tufts, a peat-cutting spade and a small wool merchant's balance with rust-coloured weights.",
        "preview-alt-view.png: Lower front-left view of the same nine props and the human figure.",
        "preview-baked-export-check.png: The props rendered with the exported baked colour and normal maps."]),
 "blackwood-hall-furniture": dict(title="Blackwood Hall Furniture kit (Sheet 6)", sheet="/workspace/crpg/concepts/ravenhold/blackwood-hall-furniture-01.png", script="build_blackwood_hall_furniture.py",
   pivot="Every piece: footprint centre on the ground, Z=0, at world origin. Chair faces -Y (back at +Y). Hearth firebox opening (rectangular) faces -Y, back flat at Y=+0.35 for wall placement. Banner stand: a 0.4 m iron foot plate was added so it stands on its own.",
   alt=["preview-iso-overview.png: Six dark-wood and stone hall furnishings spaced out on a mid-grey floor with a dark human figure for scale: a long heavy plank table with iron-banded legs, a stern high-backed chair with a peaked crest and dark iron panel, a three-legged iron candle stand with a cream candle, a small oval wine table with a pewter jug and two cups, a black banner on a pole with a plain silver bird, and a plain grey stone hearth surround with a rectangular firebox.",
        "preview-alt-view.png: Lower front-left view of the same six pieces and the human figure.",
        "preview-baked-export-check.png: The furniture rendered with the exported baked colour and normal maps, in the new two-row layout with the chair clearly visible at the front right.",
        "preview-chair-closeup.png: Close three-quarter view of the plain high-backed dark-oak chair with a peaked crest, an iron back panel, four legs with a stretcher rail and no arms, on the mid-grey floor."]),
}
root = sys.argv[1]; kit = os.path.basename(root.rstrip("/")); k = K[kit]
R = json.load(open(os.path.join(root, "build_report.json"))); V = json.load(open(os.path.join(root, "verify_report.json")))
L = ["# " + k["title"], "", "Personal CRPG work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work. Draft look-test assets.",
     "Source concept: " + k["sheet"], "Built 2026-12-12, about 11:00-11:40 PM CT, Blender " + R["blender"] + " headless.", "",
     "## Rebuild", "cd /workspace/crpg/models/%s && /workspace/tools/blender --background --factory-startup --threads 4 --python %s -- --render --export" % (kit, k["script"]),
     "Then audit: /workspace/tools/blender --background --factory-startup --threads 4 --python verify_glb.py -- .", "kitlib.py (shared helpers; identical copy in each Section A kit) must sit beside the script.", "",
     "## Files",
     "- %s, kitlib.py, verify_glb.py" % k["script"], "- %s.blend (procedural materials, collections Kit_Pieces_AtOrigin / Layout_Separated%s, cameras)" % (kit, " / Layout_Assembled" if "assembled" in R.get("exports", {}) else ""),
     "- %s-baked-export.blend (baked single-material state used for export)" % kit,
     "- exports/: one .glb + .fbx per piece at origin, %s-showcase.glb/.fbx (all pieces laid out)%s" % (kit, (", %s-assembled.glb/.fbx" % kit) if "assembled" in R.get("exports", {}) else ""),
     "- exports/textures/: T_<piece>_BaseColor.png (1024, sRGB) + T_<piece>_Normal.png (1024, tangent space, Non-Color), embedded in GLB and FBX",
     "- renders/: preview-iso-overview.png, preview-alt-view.png, preview-baked-export-check.png" + (", preview-chair-closeup.png" if kit.startswith("blackwood") else "") + " (1600x900, Cycles CPU, OIDN denoised)",
     "- build_report.json, verify_report.json, build.log, verify.log; _old/ holds the quick 20-sample check renders", "",
     "## Conventions", "- 1 Blender unit = 1 m (Unity 1:1). Z up in Blender; GLB/FBX exported Y-up (FBX -Z forward). Front of each piece faces -Y.",
     "- " + k["pivot"], "",
     "## Pieces (Blender = mesh verts in .blend; GLB = vertex count after UV seam / sharp-normal splits, read from the GLB accessors)",
     "| Piece | File | Blender verts | GLB verts | Tris (Blender / GLB / FBX) | Degenerate tris | Size X x Y x Z (m) |", "|---|---|---|---|---|---|---|"]
tb = tg = tt = 0
for name, p in R["pieces"].items():
    v = V.get(p["file"] + ".glb", {})
    tb += p["blender_verts"]; tg += v.get("glb_verts", 0); tt += p["tris"]
    L.append("| %s | %s.glb/.fbx | %d | %d | %d / %s / %s | %d | %.2f x %.2f x %.2f |" % (name, p["file"], p["blender_verts"], v.get("glb_verts", -1), p["tris"], v.get("glb_tris"), v.get("fbx_tris"), v.get("degenerate_tris", -1), *p["size_m"]))
L.append("| **Total (unique pieces)** | | **%d** | **%d** | **%d** | | |" % (tb, tg, tt))
L += ["", "## GLB / FBX re-import audit (verify_glb.py)", "| File | Objects | GLB verts | GLB tris | Degenerate | UV0 | UV range | BaseColor tex | Normal tex | Images | FBX tris | FBX normal-map mats | Bounds min -> max (m, Blender Z-up) |", "|---|---|---|---|---|---|---|---|---|---|---|---|---|"]
for f, v in V.items():
    L.append("| %s | %d | %d | %d | %d | %s | %s | %s | %s | %d | %s | %s | %s -> %s |" % (f, v["objects"], v["glb_verts"], v["glb_tris"], v["degenerate_tris"], v["uv0_present"], v["uv_range"], v["basecolor_tex"], v["normal_tex"], v["images"], v.get("fbx_tris"), v.get("fbx_normalmap_mats"), v["bbox_min"], v["bbox_max"]))
L += ["", "## Materials", "- Render .blend: procedural Principled BSDF on a world-scaled shader UV (BoxUV): irregular dark slate masonry (noise-distorted blocks, dark mortar, bump), dressed coping, faceted rock with moss on up-facing faces, slate roofing laid along the eaves, weathered timber, dark oak, dark iron, black banner cloth, flat silver device, wool, peat, moor grass, bark/foliage and a muted rust-ochre accent.",
      "- Export: per piece, the Base Color chain is baked through an emission pass (lighting-free colour incl. AO/edge wear/moss) and the procedural bump is baked to a tangent-space normal map, both 1024 px with 8 px margin on the Smart-UV 'UVMap'. One Principled material per piece: BaseColor texture + Normal Map node (tangent, UVMap), roughness 0.85 (0.6 with metallic 0.5-0.6 on the mostly-iron pieces). BoxUV is removed before export; GLB includes tangents.",
      "", "## Renders: alt text"] + ["%d. %s" % (i + 1, a) for i, a in enumerate(k["alt"])]
open(os.path.join(root, "NOTES_auto.md"), "w").write("\n".join(L) + "\n")
print("ok", kit)
