"""C1 one-piece rebuild: rebuilds study-chest-open-empty inside the saved baked-export scene, re-bakes only its 512 px maps,
swaps its mesh under every instance, and re-exports the piece, the study-alchemy showcase and the master showcase.
Run: /workspace/tools/blender --threads 4 --background --factory-startup --python rebuild_c1_chest_open.py"""
import bpy, os, sys
ROOTD = "/workspace/crpg/models/world-camp-ruins-study/"
bpy.ops.wm.open_mainfile(filepath=ROOTD + "world-camp-ruins-study-baked-export.blend")
src = open(ROOTD + "build_world_camp_ruins_study.py").read().split("\nmain()")[0]
sys.argv = [sys.argv[0]]
g = {"__file__": ROOTD + "build_world_camp_ruins_study.py", "__name__": "c1"}
exec(compile(src, "build_world_camp_ruins_study.py", "exec"), g)
sc = bpy.context.scene; sc.render.threads_mode = 'FIXED'; sc.render.threads = 4
for k in ("BaseColor", "Normal"):
    im = bpy.data.images.get("T_study_chest_open_empty_" + k)
    if im: bpy.data.images.remove(im)
M = g["boost_bump"](g["build_materials"]())
new = g["p_chest_open"](M); g["center_xy"](new); g["ground_z"](new)
old = bpy.data.objects["study_chest_open_empty"]
kit = old.users_collection[0]; g["move_to"](new, kit)
chk = g["mesh_checks"](new); print("C1_MESHCHECK", chk["tris"], chk["verts"], chk["dims_m"], chk["degenerate_tris_lt_1e-9"], chk["sliver_tris_lt_1e-6"], chk["nonmanifold_edges"], chk["inward_shells"], chk["uv_overlap_cells"])
kit.hide_render = False
bk = g["bake_piece"](sc, new, "study_chest_open_empty", size=512)
new.data.materials[0].node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.8
oldmesh = old.data
for o in bpy.data.objects:
    if o.data is oldmesh: o.data = new.data
nm = new.data; bpy.data.objects.remove(new, do_unlink=True); nm.name = "study_chest_open_empty"
E = ROOTD + "exports/"
g["export_sel"]([old], E + "study-chest-open-empty")
sheet = [o for o in bpy.data.collections["Sheet_study-alchemy"].objects if o.name.startswith("SC_")]
g["export_sel"](sheet, E + "world-camp-ruins-study-showcase-study-alchemy")
master = [o for o in bpy.data.objects if o.name.startswith("M_SC_")]
print("C1_COUNTS sheet=%d master=%d" % (len(sheet), len(master)))
g["export_sel"](master, E + "world-camp-ruins-study-showcase")
bpy.ops.wm.save_as_mainfile(filepath=ROOTD + "world-camp-ruins-study-baked-export.blend")
# renders from the baked scene: study-alchemy sheet + chest close-up
allc = [c for c in bpy.data.collections if c.name.startswith("Sheet_") or c.name == "Kit_Pieces_AtOrigin"]
sc.cycles.samples = 22; sc.cycles.use_denoising = True
try: sc.cycles.denoiser = 'OPENIMAGEDENOISE'
except Exception: pass
sc.render.resolution_x, sc.render.resolution_y = 1600, 900
for c in allc: c.hide_render = c.name != "Sheet_study-alchemy"
sc.camera = bpy.data.objects["Cam_study-alchemy"]; sc.render.filepath = ROOTD + "renders/contact-sheet-04-study-alchemy.png"
bpy.ops.render.render(write_still=True); print("RENDERED sheet4")
inst = bpy.data.objects["SC_study-chest-open-empty"]
cam = g["setup_camera"]("Cam_C1_Chest", g["world_points"]([inst]), 24, 28, 1.25)
sc.camera = cam; sc.render.filepath = ROOTD + "renders/closeup-study-chest-open-empty.png"
bpy.ops.render.render(write_still=True); print("RENDERED closeup")
print("C1_DONE")
