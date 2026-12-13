"""C1 targeted re-verify: runs the full re-import checks from verify_world_camp_ruins_study_reimport.py on the 6 re-exported files only,
plus a QC-style same-facing coplanar overlap test (normal dot > 0.9999, plane distance < 0.5 mm, 2D overlap > 1 mm2, different parts)
and the floating-part check on the chest. Writes reimport_verify_c1.json.
Run: /workspace/tools/blender --threads 4 --background --factory-startup --python verify_c1_chest_open.py"""
import re
ROOTD = "/workspace/crpg/models/world-camp-ruins-study/"
V = open(ROOTD + "verify_world_camp_ruins_study_reimport.py").read()
FILES = ["study-chest-open-empty.glb", "study-chest-open-empty.fbx", "world-camp-ruins-study-showcase-study-alchemy.glb",
         "world-camp-ruins-study-showcase-study-alchemy.fbx", "world-camp-ruins-study-showcase.glb", "world-camp-ruins-study-showcase.fbx"]
V = V.replace('files += ["world-camp-ruins-study-showcase.glb", "world-camp-ruins-study-showcase.fbx"]',
              'files += ["world-camp-ruins-study-showcase.glb", "world-camp-ruins-study-showcase.fbx"]\nfiles = ' + repr(FILES))
V = V.replace('if f.endswith(".glb") and f[:-4] in FPIECES:', 'if f.startswith("study-chest-open-empty"):\n        S["f1_f6_islands"][f] = islands_gaps(meshes[0]); S["coplanar"][f] = coplanar_pairs(meshes[0])\n        if S["coplanar"][f]["pairs"]: fails.append((f, "coplanar"))\n    if f.startswith("world-camp-ruins-study-showcase"):\n        for o in meshes:\n            if "chest" in o.name.lower() and "open" in o.name.lower():\n                S["coplanar"][f + ":" + o.name] = coplanar_pairs(o); S["f1_f6_islands"][f + ":" + o.name] = islands_gaps(o)\n                if S["coplanar"][f + ":" + o.name]["pairs"]: fails.append((f, o.name, "coplanar"))\n                if S["f1_f6_islands"][f + ":" + o.name]["floating_gt_1mm"]: fails.append((f, o.name, "floating"))\n    if False:')
V = V.replace('if S["f1_f6_islands"][f[:-4]]["floating_gt_1mm"]', 'if S["f1_f6_islands"][f]["floating_gt_1mm"]')
V = V.replace('S["f1_f6_islands"] = {}', 'S["f1_f6_islands"] = {}; S["coplanar"] = {}\n' + open(ROOTD + "_coplanar.py").read())
V = V.replace('"reimport_verify.json"', '"reimport_verify_c1.json"')
V = V.replace('if f.endswith(".glb") and "showcase" not in f:', 'if "showcase" not in f:')
exec(compile(V, "verify_c1", "exec"))
