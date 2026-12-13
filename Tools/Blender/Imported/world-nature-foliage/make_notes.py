"""make_notes.py - writes NOTES.md for world-nature-foliage from build_report.json + verify_report.json (system python3)."""
import json, os
root = os.path.dirname(os.path.abspath(__file__))
R = json.load(open(os.path.join(root, "build_report.json"))); V = json.load(open(os.path.join(root, "verify_report.json")))
E, T, RN = V["exports"], V["textures"], V["renders"]
ALT = {
 "mossy_fieldstone_boulder": "A rounded, faceted grey fieldstone boulder about 1.2 m across with green moss on its upper faces and two small stones at its foot.",
 "slate_rock_cluster": "A low cluster of jagged dark-grey slate fins in leaning layers, with a few flat slate slabs and patches of dark earth and moss at the base.",
 "fallen_mossy_log": "A 2.4 m weathered fallen log with ridged grey-brown bark, moss patches on top, a short broken branch stub, a pale cut end and a splintered tapered end.",
 "scrub_bush": "A knee-to-waist-high woody bush with several twisted brown stems rising into rounded clumps of dark-green foliage.",
 "tree_stump_with_mushrooms": "A weathered tree stump with a jagged broken top, flared roots, ochre shelf fungi on its side and a few small cream-stemmed ochre mushrooms at its base.",
 "stepping_stones": "Four flat grey flagstones with moss on top, laid in a short curving path, with small moss tufts between them.",
 "dead_branches_pile": "A low pile of grey, gnarled fallen branches and twigs crossing one another on the ground.",
 "leaf_litter_patch": "A low patch of dark earth covered with scattered ochre, russet and brown fallen leaves.",
 "moor_heather_tuft": "A low moorland heather tuft with brown-grey woody stems, sage-green foliage and rust-ochre dry flower tips, with a few grass blades. No purple.",
 "forest_fern_cluster": "A green fern with eleven arching serrated fronds radiating from a dark crown at ground level.",
}
SZ = {"mossy_fieldstone_boulder": "~1.2 x ~0.85 h", "slate_rock_cluster": "~1.6 x ~0.95 h", "fallen_mossy_log": "~2.4 L x 0.42 dia", "scrub_bush": "~1.0 x ~0.95 h",
      "tree_stump_with_mushrooms": "~0.75 w x ~0.65 h", "stepping_stones": "~1.4 footprint, 0.08-0.12 thick", "dead_branches_pile": "~1.3 x ~0.35 h",
      "leaf_litter_patch": "~1.5 x 0.06-0.08 h", "moor_heather_tuft": "~0.85 x ~0.45 h", "forest_fern_cluster": "~0.95 x ~0.55 h"}
L = ["# World Nature & Foliage clutter pack", "", "Scope: world (generic world dressing); no Elder Age or Skarn motifs.", "", "Personal CRPG work for Anthony Roy (approved via Wesley). Not City work. Draft game assets for QC.",
     "Built 2026-12-13 (about 12:10-12:50 AM CT), Blender %s headless, Cycles CPU, --threads 4." % R["blender"], "",
     "## Rebuild", "cd /workspace/crpg/models/world-nature-foliage && /workspace/tools/blender --background --factory-startup --threads 4 --python build_world_nature_foliage.py -- --render --export",
     "Audit: /workspace/tools/blender --background --factory-startup --threads 4 --python verify_glb.py -- .  then  python3 make_notes.py",
     "Self-contained: kitlib.py (local copy of _shared/kitlib.py; bake_piece takes stem= so maps are named <piece>_color.png / <piece>_normal.png), verify_glb.py, make_notes.py all sit in this folder.", "",
     "## Files",
     "- build_world_nature_foliage.py, kitlib.py, verify_glb.py, make_notes.py",
     "- world-nature-foliage.blend (procedural shaders; collections Kit_Pieces_AtOrigin / Layout_Grid_2x5 / Layout_Closeup; cameras Cam_Overview, Cam_Alt, Cam_Closeup)",
     "- world-nature-foliage-baked-export.blend (baked single-material state used for export)",
     "- exports/: 10 x <piece>.glb + .fbx at world origin, world-nature-foliage-showcase.glb/.fbx (all 10 in the 2 x 5 grid, no scale figure)",
     "- exports/textures/: <piece>_color.png (1024, sRGB, baked Base Color) + <piece>_normal.png (1024, Non-Color, tangent space) -> Normal Map node (tangent, UVMap) -> Principled BSDF; embedded in GLB and FBX",
     "- renders/: preview-iso-overview.png, preview-alt-view.png, preview-closeup-detail.png, preview-baked-export-check.png (1600x900, Cycles CPU, OIDN denoised, mid-grey backdrop, 1.8 m dark scale figure)",
     "- build_report.json, verify_report.json, build.log, verify.log; _old/ holds superseded quick-check and first-pass renders (copied with cp -n, nothing deleted)", "",
     "## Conventions / pivot spec",
     "- 1 Blender unit = 1 m (Unity 1:1). Z up in Blender; GLB/FBX exported Y-up (FBX -Z forward).",
     "- Every piece: object origin at world (0,0,0) = footprint centre on the ground; lowest vertex exactly Z = 0 (no floating, no sinking). The log's origin is the centre of its 2.4 m body; the splinters add 0.19 m on +X.",
     "- Every mesh closed (0 open edges), normals recalculated outward; per-shell signed-volume check = 0 flipped shells. Degenerate tris (<1e-6 m2) removed and re-checked = 0.",
     "- Palette: moss greens, timber browns, bark greys, dark slate, muted ochre/russet. Heather uses sage green, brown-grey stems and rust-ochre dry buds. Violet pixel check (hue 255-330 deg, sat > 0.2) on every baked colour map and every render = 0.0%. (Normal maps read as blue-violet by nature; they are data, not colour.)",
     "- Zero text, letters, numbers, labels or watermarks; no gore. Teen-safe.", "",
     "## Pieces (Blender = mesh verts in .blend; GLB = verts after UV seam / sharp-normal / tangent splits, from the GLB accessors)",
     "| # | Piece | File | Blender verts | GLB verts | Tris (Blender / GLB / FBX) | Degenerate | Flipped shells | Open edges | Measured X x Y x Z (m) | Brief target (m) |", "|---|---|---|---|---|---|---|---|---|---|---|"]
tb = tg = tt = 0
for i, (n, p) in enumerate(R["pieces"].items()):
    v = E.get(p["file"] + ".glb", {}); tb += p["blender_verts"]; tg += v.get("glb_verts", 0); tt += p["tris"]
    L.append("| %d | %s | %s.glb/.fbx | %d | %d | %d / %s / %s | %d / %d | %d / %d | %d | %.2f x %.2f x %.2f | %s |" % (i + 1, n, p["file"], p["blender_verts"], v.get("glb_verts", -1), p["tris"], v.get("glb_tris"), v.get("fbx_tris"),
             p["degenerate_tris"], v.get("degenerate_tris", -1), p["flipped_shells"], v.get("flipped_shells", -1), p["open_edges"], *p["size_m"], SZ[n]))
L.append("| | **Total** | | **%d** | **%d** | **%d** | | | | | |" % (tb, tg, tt))
L += ["", "Degenerate / flipped columns: Blender build / GLB re-import (re-import merges UV-seam splits before the signed-volume test).", "",
      "## GLB / FBX re-import audit (verify_glb.py)", "| File | Objects | GLB verts | GLB tris | FBX tris | Dup tris / dup directed edges | UV0 range | Tangents | BaseColor + Normal tex | Images (1024 sq) | Min colour std | Normal relief: min max-delta / min mean tilt (deg) | FBX normal-map mats | Origin | Bounds min -> max (m, Z-up) |", "|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|"]
for f, v in E.items():
    L.append("| %s | %d | %d | %d | %s | %d / %d | %s | %s | %s / %s | %d (%s) | %s | %d / %.2f (%s) | %s | %s | %s -> %s |" % (f, v["objects"], v["glb_verts"], v["glb_tris"], v.get("fbx_tris"), v["duplicate_tris"], v["duplicate_directed_edges"], v["uv_range"], v["tangents"], v["basecolor_tex"], v["normal_tex"], v["images"], v["image_sizes_ok"], v["color_min_std"], v["normal_min_max_delta"], v["normal_min_mean_tilt_deg"], "PASS" if v["normal_relief_ok"] else "FAIL", v.get("fbx_normalmap_mats"), v["origin"], v["bbox_min"], v["bbox_max"]))
L += ["", "## Texture check", "Colour maps: RGB std (0-1; non-blank > 0.05) and violet fraction. Normal maps: deviation from flat (128,128,255): max channel delta (0-255, must be > 15), % of pixels off flat by > 3 and > 10 levels, mean and p99 tilt (deg, mean must be > 1.0; includes unused flat UV space).",
      "| Map | Size | Colour std | Violet | Normal max delta | % > 3 / % > 10 | Mean / p99 tilt (deg) | Result |", "|---|---|---|---|---|---|---|---|"]
for k, t in T.items():
    if k.endswith("_normal.png"): L.append("| %s | %s | | | %d | %.1f / %.1f | %.2f / %.1f | %s |" % (k, t["size"], t["max_delta"], t["pct_gt3"], t["pct_gt10"], t["mean_tilt_deg"], t["p99_tilt_deg"], "PASS" if t["relief_ok"] else "FAIL"))
    else: L.append("| %s | %s | %s | %s | | | | %s |" % (k, t["size"], t["std"], t["violet_frac"], "PASS" if t["std"] > 0.05 and t["violet_frac"] == 0 else "FAIL"))
L += ["", "## Renders"]
for k, r in RN.items(): L.append("- renders/%s: %s, violet fraction %s" % (k, r["size"], r["violet_frac"]))
L += ["", "## Alt text (per piece)"] + ["- %s: %s" % (n, ALT[n]) for n in R["pieces"]]
L += ["", "## Alt text (renders)",
      "1. preview-iso-overview.png: High three-quarter view of ten nature clutter pieces in two spaced rows on a mid-grey floor, with a dark 1.8 m human figure at the front left for scale. Back row: a mossy fieldstone boulder, a jagged dark slate outcrop, a long fallen mossy log, a dark-green scrub bush and a broken tree stump with ochre mushrooms. Front row: four mossy stepping stones, a pile of grey dead branches, a patch of ochre and russet fallen leaves, a sage-green and rust-ochre heather tuft and a green fern.",
      "2. preview-alt-view.png: Low front view of the same two rows, showing each piece's silhouette and height against the human figure.",
      "3. preview-closeup-detail.png: Close three-quarter view of the boulder, fern, leaf-litter patch, stump with mushrooms and fallen log, showing moss, bark ridges, end grain, fern fronds and leaf detail, with the human figure at the left.",
      "4. preview-baked-export-check.png: The same overview as image 1 rendered with the exported baked 1024 px colour and normal maps, to show what Unity receives.",
      "", "## QA notes",
      "- Layout: back row holds the taller pieces and front row the low ground pieces, columns sized to the widest piece plus 0.9 m and rows 1.3 m apart, so no piece overlaps another in any render. The scale figure stands at the front left, outside every sight line.",
      "- Bake: Base Color baked through an emission pass (lighting-free colour incl. AO, edge wear and moss); procedural bump baked to a tangent-space normal map; 8 px margin on the Smart-UV 'UVMap' (0.012 island margin). Roughness 0.85, metallic 0. Shader-only BoxUV removed before export.",
      "- Leaf litter (5,400 tris), fern (2,880) and heather (2,656) are the heaviest pieces because every leaf, frond and blade is a closed solid strip (no single-sided cards, so nothing flips or vanishes in Unity). For a lighter mobile LOD they could become alpha cards later.",
      "- QC F2 fix (2026-12-13, about 12:50 AM-1:30 AM CT): the boulder's fieldstone bump was near-flat (baked normal max delta 8/255, mean tilt 0.72 deg). boost_bump() now layers Voronoi pitting (scale 9) + fine grain noise (scale 28) + the original noise into the Bump node (strength 0.5, distance 0.03). Only mossy-fieldstone-boulder (colour + normal) and the showcase were re-baked/re-exported with --only=mossy-fieldstone-boulder; the other 9 pieces' exports and maps are untouched and their existing maps were reused in the showcase. All 4 renders were re-rendered so the procedural previews match the new bump. Pre-fix files are in _old/pre-F2-2026-12-13/.",
      "- Moss: this pack sets a greener moss tint on its own materials (add_ao_moss default changed inside nature_mats only); the shared kitlib is untouched.",
     ]
open(os.path.join(root, "NOTES.md"), "w").write("\n".join(L) + "\n"); print("NOTES ok", len(L))
