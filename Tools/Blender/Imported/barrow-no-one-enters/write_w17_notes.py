"""Writes the W17 sections of NOTES.md from build_report.json, _old/pre-W17/build_report.json and w17_reimport_verify.json."""
import json, os, sys
BT = chr(96)
ROOT = os.path.dirname(os.path.abspath(__file__)); KIT = os.path.basename(ROOT)
new = json.load(open(os.path.join(ROOT, "build_report.json"))); old = json.load(open(os.path.join(ROOT, "_old/pre-W17/build_report.json")))
ver = json.load(open(os.path.join(ROOT, "w17_reimport_verify.json")))
script = [f for f in os.listdir(ROOT) if f.startswith("build_") and f.endswith(".py")][0]
CH = {
 "barrow-no-one-enters": [
  "Kerb stones: the single-arm 'spiral' groove (read as concentric arcs in the old close-up) is gone. Kerbs now alternate a triskele (three open spirals) and a horizontal three-strand braided knotwork band. The kerb is hand-set and irregular (radius and angle jitter), and the snow drift edge is wind-blown and irregular, so there is no clean ring.",
  "Entrance portal: the jamb stones now carry vertical braided knotwork, and the lintel carries a triskele boss with braided knotwork on each side. Before, these were plain dark blocks.",
  "Stone: every stone material (kerbs, portal, passage and chamber lining, floor flags) is now weathered grey granite with mineral speckle, straight tool marks, lichen, visible joints and white snow. The old near-black lining and floor stone is gone.",
  "Closed mound: the black 'door_void' box is replaced by a rough stacked-fieldstone seal.",
  "Cutaway: the chamber is a clean, empty hewn-granite room (walls, cap stones and flag floor only). The offerings set (bowls, ribboned post, broken spears, which stay outside the door) is no longer placed in the cutaway layout or render.",
  "Snow and lighting: snow and its shadow tint are now neutral white/grey (the old tint was slightly blue). The render fill and rim lights are warm-neutral. Nothing in the kit emits light.",
  "Geometry: post-C1 cleanup runs per part before UV unwrap (merge by distance 1e-5, dissolve degenerate, collapse the shortest edge of any tri < 1e-6 m2, fill open holes, orient every shell outward, 0.4 mm inset so touching parts never share coincident faces). The ring-drift seam had a doubled internal wall, which caused 12 non-manifold edges; it is removed. UV islands that carry carvings get 3x texel density before re-packing."],
 "skarn-props": [
  "Standing stone: the concentric-ring carving is gone. It now has a triskele (three open spirals) over a vertical braided knotwork band. The stone is weathered grey granite with speckle, straight tool marks, lichen and a white snow cap (before: a smooth grey-green monolith).",
  "High seat: the diamond-lattice 'knot' is replaced by true braided knotwork. The back panel has a vertical three-strand braid, the apron a horizontal braid band, and the crest a triskele.",
  "Iron rings removed: the sea-chest ring pull is now a bar handle, and the two boat-shed door ring pulls are now D-bar pulls.",
  "Fire basket: the coals keep their warm amber/orange ember emission in the render scene only. The exported material has no emission channel, so 0 blue-white emissive.",
  "Snow and lighting: snow is neutral white/grey, and the render fill and rim lights are warm-neutral.",
  "Geometry: same post-C1 per-part cleanup and outward-shell pass as barrow-no-one-enters; carved UV islands get 2x texel density."]}
L = []
L.append("## W17 recarve (2026-12-13, CT)\n")
L.append("Archived pre-W17 state: _old/pre-W17/ (script, .blend, build/verify reports and logs, exports/, renders/), copied with cp -n.\n")
L.append("Rebuild: " + BT + "/workspace/tools/blender --background --factory-startup --threads 4 --python %s -- --render --export --quick" % script + BT + "; verify: " + BT + "/workspace/tools/blender --background --factory-startup --threads 4 --python verify_w17_reimport.py" + BT + " (writes w17_reimport_verify.json). Helper module: w17_checks.py. Cycles CPU threads_mode FIXED, 4 threads; renders 24 samples with OpenImageDenoise; texture bakes 1 sample.\n")
L.append("### What changed\n")
for i, c in enumerate(CH[KIT], 1): L.append("%d. %s" % (i, c))
L.append("\n### Pieces after W17 (Blender verts / tris, before -> after)\n")
L.append("| Piece | Blender verts (before -> after) | Tris (before -> after) | Size after (m) | Normal-map RG std |")
L.append("|---|---|---|---|---|")
for k, v in new["pieces"].items():
    o = old["pieces"].get(k, {}); sz = " x ".join("%.2f" % x for x in v["size_m"])
    nstd = new.get("textures", {}).get(k, {}).get("normal_rg_std", "")
    L.append("| %s | %s -> %s | %s -> %s | %s | %s |" % (k, "{:,}".format(o.get("verts", 0)), "{:,}".format(v["verts"]), "{:,}".format(o.get("tris", 0)), "{:,}".format(v["tris"]), sz, nstd))
L.append("| Total | %s -> %s | %s -> %s | | |" % ("{:,}".format(old["total_blender_verts"]), "{:,}".format(new["total_blender_verts"]), "{:,}".format(old["total_tris"]), "{:,}".format(new["total_tris"])))
L.append("\n### Re-import verification (w17_reimport_verify.json)\n")
L.append("Every .glb and .fbx was re-imported in Blender 4.2.5. Positions were welded at 1e-6 m (to merge UV/normal seam splits only) before the topology checks.\n")
L.append("| File | Objects | Tris | Degenerate <1e-9 | Slivers <1e-6 | Non-manifold (welded) | Inward shells | UV layers / overlap cells | 1024 px maps + normal wired | Violet % | Blue-white emissive |")
L.append("|---|---|---|---|---|---|---|---|---|---|---|")
for fn, rows in ver["files"].items():
    s = lambda k: sum(r[k] for r in rows)
    ok = all(any(list(sz) == [1024, 1024] for _, sz in r["images"]) and r["normal_map_wired"] for r in rows)
    L.append("| %s | %d | %d | %d | %d | %d | %d | %s / %d | %s | %.3f | %d |" % (fn, len(rows), s("tris"), s("deg_lt_1e-9"), s("sliver_lt_1e-6"), s("nonmanifold_welded"), s("inward_shells_welded"),
             ",".join(sorted({"%d" % len(r["uv_layers"]) for r in rows})), s("uv_overlap_cells"), "yes" if ok else "NO", max(r["embedded_violet_pct"] for r in rows), s("blue_white_emissive_materials")))
L.append("\nTexture files (exports/textures):\n")
L.append("| Texture | Size | Check |"); L.append("|---|---|---|")
for fn, t in ver["textures"].items():
    chk = ("RG std %.4f, %.1f%% pixels tilted > 0.02, genuine=%s" % (t["rg_std"], t["pct_pixels_tilted_gt_0.02"], t["genuine"])) if "rg_std" in t else ("non-blank=%s, violet %.4f%%" % (t["non_blank"], t["violet_pct"]))
    L.append("| %s | %dx%d | %s |" % (fn, t["size"][0], t["size"][1], chk))
L.append("\nVerification failures: %d.\n" % len(ver["fails"]))
notes = open(os.path.join(ROOT, "NOTES.md")).read()
if "## W17 recarve" in notes: notes = notes[:notes.index("## W17 recarve")]
lines = [l for l in notes.split("\n") if not l.startswith("Scope:")]
scope = {"barrow-no-one-enters": "Scope: Skarn — weathered northern hewn-stone & turf burial-mound faction kit (W17-compliant: spirals/knotwork only, no Elder motifs, empty chamber).",
         "skarn-props": "Scope: Skarn — weathered northern timber, iron & fieldstone faction prop kit (W17-compliant: spirals/knotwork only, no Elder motifs)."}[KIT]
lines.insert(1, scope)
notes = "\n".join(lines)
notes = notes.replace("Carvings (knotwork, spirals, rings) are shader detail", "Carvings (triskele spirals and braided knotwork only; no concentric rings since W17) are shader detail")
notes = notes.replace("a tall standing stone with concentric ring carving", "a tall weathered granite standing stone carved with a triskele over a braided knotwork band (W17)")
notes = notes.replace("ringed by spiral-carved kerb stones", "ringed by an irregular kerb of granite stones carved alternately with triskele spirals and knotwork bands (W17)")
notes = notes.rstrip() + "\n\n" + "\n".join(L) + "\n"
open(os.path.join(ROOT, "NOTES.md"), "w").write(notes); print("NOTES written", KIT)
