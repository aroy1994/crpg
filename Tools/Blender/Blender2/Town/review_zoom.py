"""Review close-ups (not deliverables): builds a piece and renders a region from the game camera's angle.

    blender.exe --background --factory-startup --python Town/review_zoom.py -- <piece> <x> <y> <z> <size_m> <out.png> [yaw] [pitch]
"""
import os, sys, math
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402
import townlib as tl  # noqa: E402
import pieces  # noqa: E402

a = sys.argv[sys.argv.index("--") + 1:]
name, x, y, z, size, out = a[0], float(a[1]), float(a[2]), float(a[3]), float(a[4]), a[5]
yaw = float(a[6]) if len(a) > 6 else 45.0
pitch = float(a[7]) if len(a) > 7 else 50.0
bpy.ops.wm.read_factory_settings(use_empty=True)
g = tl.Geo(lod=0, seed=sum(map(ord, name)))
pieces.PIECES[name](g)
ob = tl.to_object(g, name)
tl.swap_render_materials(ob, True)
sc = bpy.context.scene
sc.render.engine = "CYCLES"; tl._gpu(sc); sc.cycles.samples = 48; sc.cycles.use_denoising = True
sc.render.resolution_x = sc.render.resolution_y = 768
sc.view_settings.view_transform = "Standard"
w = bpy.data.worlds.new("w"); w.use_nodes = True; sc.world = w
w.node_tree.nodes["Background"].inputs[0].default_value = (0.42, 0.44, 0.48, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.6
for rot, e, col, ang in (((50, 0, 130), 3.6, (1.0, 0.92, 0.80), 4), ((65, 0, -60), 0.8, (0.75, 0.85, 1.0), 25)):
    d = bpy.data.lights.new("sun", "SUN"); d.energy = e; d.color = col; d.angle = math.radians(ang)
    o = bpy.data.objects.new("sun", d); sc.collection.objects.link(o); o.rotation_euler = [math.radians(v) for v in rot]
cd = bpy.data.cameras.new("cam"); cd.type = "ORTHO"; cd.ortho_scale = size
cam = bpy.data.objects.new("cam", cd); sc.collection.objects.link(cam); sc.camera = cam
pr, yr = math.radians(pitch), math.radians(yaw)
dvec = Vector((math.sin(yr) * math.cos(pr), -math.cos(yr) * math.cos(pr), math.sin(pr)))
c = Vector((x, y, z)); cam.location = c + dvec * 60; cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
cd.clip_end = 200
sc.render.filepath = out
bpy.ops.render.render(write_still=True)
print("ZOOM", out)
