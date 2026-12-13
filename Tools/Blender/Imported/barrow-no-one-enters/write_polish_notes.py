"""W17 polish notes: strips stale pre-recarve tables from NOTES.md, regenerates tables from build_report.json / w17_reimport_verify.json, appends the polish section."""
import json, os, re
ROOT = os.path.dirname(os.path.abspath(__file__)); KIT = os.path.basename(ROOT)
new = json.load(open(os.path.join(ROOT, "build_report.json")))
pol = json.load(open(os.path.join(ROOT, "_old/pre-W17-polish/build_report.json")))
ver = json.load(open(os.path.join(ROOT, "w17_reimport_verify.json")))
txt = open(os.path.join(ROOT, "NOTES.md")).read()
def strip(h):
    global txt
    m = re.search(r"^## " + re.escape(h) + r".*?(?=^## |\Z)", txt, re.S | re.M)
    if m: txt = txt[:m.start()] + txt[m.end():]
for h in ("Pieces (Blender vertex", "Verified re-import (verify_report.json)", "QA status", "W17 polish"): strip(h)
txt = txt.replace("(the only ring is the single iron door pull)", "(the door pull was one iron ring until the 2026-12-13 polish pass; it is now a forged bar pull, so Skarn has no rings anywhere)")
L = []
L.append("## Pieces (current; Blender verts / tris from build_report.json after the 2026-12-13 polish pass)\n")
L.append("Superseded pre-recarve tables were removed on 2026-12-13; the old numbers are in _old/pre-W17/NOTES.md (and _old/pre-W17-polish/NOTES.md for the first recarve).\n")
L.append("| Piece | Blender verts | Tris | Size (m) |"); L.append("|---|---|---|---|")
for k, v in new["pieces"].items(): L.append("| %s | %s | %s | %s |" % (k, "{:,}".format(v["verts"]), "{:,}".format(v["tris"]), " x ".join("%.2f" % x for x in v["size_m"])))
L.append("| Total | %s | %s | |" % ("{:,}".format(new["total_blender_verts"]), "{:,}".format(new["total_tris"])))
L.append("\n## Re-import verification (current, w17_reimport_verify.json)\n")
L.append("Every .glb/.fbx re-imported in Blender 4.2.5; positions welded at 1e-6 m before topology checks. Bounds are the re-imported world bounds in Blender Z-up (X x Y x Z, m); assembly/showcase files list the whole assembly.\n")
L.append("| File | Tris | Degenerate <1e-9 | Slivers <1e-6 | Non-manifold | Inward shells | UV overlap cells | Violet % | Blue-white emissive | Bounds (m) |"); L.append("|---|---|---|---|---|---|---|---|---|---|")
for fn, rows in ver["files"].items():
    sm = lambda k: sum(r[k] for r in rows)
    mn = [min(r["bbox_min"][i] for r in rows) for i in range(3)]; mx = [max(r["bbox_max"][i] for r in rows) for i in range(3)]
    L.append("| %s | %d | %d | %d | %d | %d | %d | %.3f | %d | %s |" % (fn, sm("tris"), sm("deg_lt_1e-9"), sm("sliver_lt_1e-6"), sm("nonmanifold_welded"), sm("inward_shells_welded"), sm("uv_overlap_cells"), max(r["embedded_violet_pct"] for r in rows), sm("blue_white_emissive_materials"), " x ".join("%.2f" % (mx[i] - mn[i]) for i in range(3))))
L.append("\nTextures: " + "; ".join("%s RG std %.4f / %.1f%% tilted (genuine=%s)" % (k.replace("T_", "").replace(".png", ""), t["rg_std"], t["pct_pixels_tilted_gt_0.02"], t["genuine"]) for k, t in ver["textures"].items() if "rg_std" in t) + ". All BaseColor maps 1024 px, violet 0.000%%. Verification failures: %d.\n" % len(ver["fails"]))
chg = {"barrow-no-one-enters": [
 "BF1 tool marks: the granite chisel marks were a world-space wave texture, whose planar bands became nested contour loops around each curved kerb stone. They now use the per-face planar BoxUV coordinates with no distortion, so every mark is a straight, parallel line on each face (a mark changes direction only where one projected face meets the next, as a straight chevron, never a closed loop). Applies to every stone material in the kit.",
 "BF1b stray glyph: the braided-band carve mask ended on the sloped top face of the right-hand kerb stone, leaving a rounded-rectangle outline with a mark in it. Kerb carvings are now limited to side faces (|normal z| < 0.5), so nothing is stamped on the stone tops. Gone in preview-closeup-doorway-offerings.png.",
 "C2 door seal: the notch's earth face (y -5.5) sat in front of the old seal box and showed as a flat brown panel. Three courses of individual granite blocks (about 0.28-0.46 m wide, 12 mm joints) now stand proud of that face between the jambs; the old box stays behind them as backing. Closed-mound and exterior-assembly tris rise by the block count (see the table).",
 "C1 notes: stale pre-recarve tris tables removed; old verify.log and verify_report.json moved to _old/pre-W17-polish/."],
 "skarn-props": [
 "BF1b check: the standing stone uses the same granite shader, so it got the same straight-mark fix (BoxUV, no distortion). The narrow top edges now show straight parallel marks; the former nested chevrons are gone. Geometry, triskele and braid are unchanged.",
 "C1 notes: stale pre-recarve tris and verify tables removed; old verify.log and verify_report.json moved to _old/pre-W17-polish/."],
 "skarn-hall": [
 "H1 door pull: the single iron ring pull (torus) is replaced by a forged D-bar pull (polyrod, 6-sided, 14 mm radius, 0.08 to 0.165 m off the leaf). Door tris 172 -> 116, Blender verts 98 -> 72. Skarn now has no rings in any kit.",
 "Housekeeping needed to pass the same checks as the other kits: each part is pulled in 0.4 mm before joining so touching parts no longer share edges (the building had 12 non-manifold edges after the export weld; now 0), and the snow material gained a finer grain so the snowdrift normal map is genuine (it was nearly flat). Cycles uses FIXED 4 threads and texture bakes use 1 sample. Geometry is otherwise unchanged (building 1,468 tris, snowdrift 920).",
 "New render preview-closeup-door-bar-pull.png comes from render_door_closeup.py (renders the exported door GLB). The glow in the smoke hole is render-scene only; no exported file carries emission."]}[KIT]
L.append("## W17 polish (2026-12-13, second pass after QC report 2026-12-13-crpg-skarn-w17-recarve-wesley.md)\n")
L.append("Archived before this pass: _old/pre-W17-polish/ (script, NOTES, exports, renders, reports, logs, .blend; cp -n). Verify: " + chr(96) + "/workspace/tools/blender --background --factory-startup --threads 4 --python verify_w17_reimport.py" + chr(96) + ".\n")
for i, c in enumerate(chg, 1): L.append("%d. %s" % (i, c))
L.append("\nTris before -> after this pass: " + "; ".join("%s %s -> %s" % (k, "{:,}".format(pol["pieces"][k]["tris"]), "{:,}".format(v["tris"])) for k, v in new["pieces"].items() if k in pol["pieces"] and pol["pieces"][k]["tris"] != v["tris"]) + ("" if any(pol["pieces"][k]["tris"] != v["tris"] for k, v in new["pieces"].items() if k in pol["pieces"]) else "no tri changes") + ".\n")
txt = txt.rstrip() + "\n\n" + "\n".join(L) + "\n"
if KIT == "barrow-no-one-enters":
    txt = txt.replace("- See the render folder", "- preview-closeup-portal-kerb-carvings.png: close-up of triskele and braided-knotwork kerb stones with straight chisel marks.\n- preview-closeup-empty-chamber-cutaway.png: empty hewn-granite chamber.\n- See the render folder", 1)
open(os.path.join(ROOT, "NOTES.md"), "w").write(txt)
pr = os.path.join(ROOT, "PROGRESS.md"); old = open(pr).read() if os.path.exists(pr) else "# PROGRESS - " + KIT + "\n\n"
old = old.rstrip() + "\n\n- 2026-12-13 W17 recarve done (spirals/knotwork only, granite, no blue-white, no violet, empty barrow chamber); verified.\n- 2026-12-13 W17 polish done per QC report: " + chg[0].split(":")[0] + (" and others (see NOTES.md)" if len(chg) > 1 else "") + "; verification failures: %d.\n" % len(ver["fails"])
open(pr, "w").write(old); print("notes ok", KIT)
