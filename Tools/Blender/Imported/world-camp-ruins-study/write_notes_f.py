import json, subprocess
subprocess.run(["python3", "write_notes.py"], check=True)
v = json.load(open('reimport_verify.json')); S = v['_summary']; r = json.load(open('build_report.json'))
nm = S['normal_maps']; isl = S['f1_f6_islands']
BEFORE = {"ruin-broken-stone-arch": "F1: tilted top voussoir on left pier 137 mm clear",
 "crypt-iron-door-broken": "F2: rivet 89 mm in mid-air (no plank behind)",
 "camp-lean-to-shelter": "F3: canvas 41 mm off poles; right post + front stones 21 mm above ground; one stone 97 mm from anything",
 "road-barricade": "F4: crossbeams 16 mm and 53 mm clear of the X-frames",
 "camp-tent-aframe": "F5: end poles 14 mm and stakes 15 mm above ground; guy ropes 9-45 mm from stakes",
 "study-scroll-rack": "F6: 17 scrolls 6-18.5 mm above cubby floors",
 "alchemy-worktable": "F6: lower shelf 33 mm from legs",
 "road-fence-broken": "F6: splinter 25 mm off the post",
 "road-wooden-footbridge": "F6: 10 planks 14-15.5 mm above stringers",
 "ruin-rubble-scatter-medium": "F6: one block 16 mm clear; 12 stones 9 mm above ground",
 "camp-bedroll-rolled": "F6: roll 8 mm above ground, 12 mm inside straps",
 "alchemy-brass-scales": "F6: pivot piece 2.4-16 mm clear"}
FIX = {"ruin-broken-stone-arch": "Pier blocks 321.5 mm on a 320 mm course and voussoirs overlapping 1.5 mm (no open joints); the broken top voussoir is lowered in the build in 1 mm steps until it bears on the pier voussoir, plus 6 mm bearing",
 "crypt-iron-door-broken": "Rivets are only placed where a plank exists behind them (plank height checked)",
 "camp-lean-to-shelter": "Canvas aligned to the roof-pole plane and lowered in 1 mm steps onto the poles (+6 mm bearing); roof-pole feet raised so posts, poles and stones all share Z = 0",
 "road-barricade": "Top beam lowered in 1 mm steps until it rests in the V of both X-frames; front beam pushed back until it meets the front legs (+6 mm bearing each)",
 "camp-tent-aframe": "Canvas raised 13 mm so its edge sits on Z = 0 with poles, stakes and pegs; stakes made upright; guy ropes end inside the stake tops; back panel and front flap span the full width and sit on Z = 0",
 "study-scroll-rack": "Every scroll rests on its cubby floor (1 mm bearing)",
 "alchemy-worktable": "Lower shelf sized to butt the legs' inner faces (1.478 m)",
 "road-fence-broken": "Splinter moved onto the post top (2 mm bearing)",
 "road-wooden-footbridge": "Stringers follow the deck arc radially, top 1 mm into every plank; handrails lengthened to the end posts (QC O4)",
 "ruin-rubble-scatter-medium": "Blocks rest exactly on Z = 0 (sharp-cornered); stones share the same ground",
 "camp-bedroll-rolled": "Straps overlap the roll and are clipped above Z = 0.003, so the roll rests on the ground",
 "alchemy-brass-scales": "Beam rests on the column top, finial sits on the beam, pan strings end in the beam"}
rows = []
for i, (n, b) in enumerate(BEFORE.items(), 1):
    a = isl[n]
    rows.append("| %d | %s | %s | %s | %d islands, %d floating > 1 mm, max gap %.2f mm, min Z %.3f m |" % (i, n, b, FIX[n], a['islands'], a['floating_gt_1mm'], a['max_gap_mm'], a['min_z_m']))
low = sorted(nm['per_piece'].items(), key=lambda kv: kv[1]['mean_tilt_deg'])[:5]
txt = open('NOTES.md').read()
txt = txt.replace("5. Textures: per-piece 512x512 baked maps", "5. Textures (re-baked for F7 with stronger procedural relief: every Bump node strength 1.0, height distance 15 mm, 60 mm on cut/mossy/rubble stone, 37.5 mm on glass): per-piece 512x512 baked maps")
txt += """
## F1-F7 fix log (2026-12-13, about 1:25-2:10 AM CT, after QC report 2026-12-13-crpg-wave4-world-camp-ruins-study-wesley.md)
Pre-fix files are archived in _old/pre-F1-F7/ (script, NOTES.md, exports/, renders/, logs, build_report.json, reimport_verify.json).
Gap check (build_report.json f1_f6_gaps at build time, reimport_verify.json f1_f6_islands on the re-imported .glb): a part/island counts as connected when it rests on Z = 0 (within 1 mm) or its triangles intersect another part (BVH overlap); otherwise its gap is the nearest distance from its vertices and face centres to any other island.

| # | Piece | QC before | Fix | After (re-imported .glb) |
|---|---|---|---|---|
""" + "\n".join(rows) + """

F7 normal maps (all 65, metric as QC: share of pixels more than 10 levels off flat (128,128,255), and mean tilt over the whole 512 px map):
1. Pixels > 10 levels off flat: min %.2f %%, median %.2f %%, max %.2f %%.
2. Mean tilt: min %.2f deg, median %.2f deg, max %.2f deg. Max deviation: min %d, median %d, max %d levels.
3. Pieces under 5 %% or under 3 deg: %d. Lowest five by tilt: %s.
""" % (nm['pct_gt10']['min'], nm['pct_gt10']['median'], nm['pct_gt10']['max'], nm['mean_tilt_deg']['min'], nm['mean_tilt_deg']['median'], nm['mean_tilt_deg']['max'],
       nm['max_dev']['min'], nm['max_dev']['median'], nm['max_dev']['max'], len(nm['fail_lt_5pct_or_lt_3deg']), ", ".join("%s %.2f deg" % (k, x['mean_tilt_deg']) for k, x in low))
open('NOTES.md', 'w').write(txt)
pr = open('PROGRESS.md').read().replace("5. Next: Quality Control review via Wesley.\n", "")
pr += """5. 1:24 AM CT: QC PASS WITH CONDITIONS (F1-F7). Pre-fix files archived to _old/pre-F1-F7/.
6. ~1:25-2:10 AM CT: F1-F6 seating fixes (targeted 1 mm step seating, ground fixes, rivet rule) and F7 bump boost; 4 fix builds (intermediate logs in _old/pre-F1-F7/).
7. Final: build QC 0 failures; re-import of 136 files clean; 12 F pieces 0 floating islands; all 65 normal maps pass. Next: QC re-check (-v2 report) via Wesley.
"""
open('PROGRESS.md', 'w').write(pr)
print("notes ok", S['fails'])
