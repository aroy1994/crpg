"""Gathers every built piece into mine-kit.blend (one collection per piece, LODs in a hidden collection), and renders
an assembled demo level from the game camera's angle so the kit can be judged together.

  blender.exe --background --factory-startup --python Tools/Blender/Models/mine-kit/assemble.py
"""
import bpy, os, math, glob, json
from mathutils import Vector

ROOT = os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.unit_settings.system = "METRIC"

names = sorted(os.path.splitext(os.path.basename(p))[0] for p in glob.glob(os.path.join(ROOT, "blend", "*.blend")))
kit = bpy.data.collections.new("mine_kit"); sc.collection.children.link(kit)
lods = bpy.data.collections.new("mine_kit_LODs"); sc.collection.children.link(lods)
low = {}
for i, n in enumerate(names):
    with bpy.data.libraries.load(os.path.join(ROOT, "blend", n + ".blend")) as (src, dst):
        dst.objects = [o for o in src.objects if o.startswith("SM_")]
    col = bpy.data.collections.new(n); kit.children.link(col)
    for o in dst.objects:
        o.location = ((i % 6) * 6.0, -(i // 6) * 6.0, 0)
        o.hide_render = False
        (col if o.name.endswith("_LOD0") else lods).objects.link(o)
        if o.name.endswith("_LOD0"):
            low[n] = o
lods.hide_viewport = True; lods.hide_render = True
bpy.context.view_layer.layer_collection.children["mine_kit_LODs"].exclude = True

# ---- demo level ------------------------------------------------------------------------------------------------------
demo = bpy.data.collections.new("demo_level"); sc.collection.children.link(demo)
OFF = Vector((200, 0, 0))


def put(n, x, y, z=0.0, rot=0.0, tilt=None):
    if n not in low:
        return None
    o = low[n].copy(); demo.objects.link(o)
    o.location = OFF + Vector((x, y, z)); o.rotation_euler = (0, 0, math.radians(rot))
    if tilt:
        o.rotation_euler = tilt
    return o


put("mine_tunnel_crossing", 0, 0)
put("mine_tunnel_straight_timbered", 0, -4)
put("mine_tunnel_straight", 0, -8)
put("mine_tunnel_dead_end", 0, 4)
put("mine_tunnel_straight", 4, 0, rot=90)
put("mine_tunnel_corner", 8, 0, rot=180)
put("mine_tunnel_tee", -4, 0)
put("mine_tunnel_ramp", -4, -4)
for y in (-9, -7, -5, -3):
    put("mine_rail_straight", 0, y)
put("mine_rail_crossing", 0, 0)
put("mine_rail_straight", 3, 0, rot=90); put("mine_rail_straight", 5, 0, rot=90)
put("mine_rail_curve", 8, 0, rot=90)
put("mine_rail_straight", 0, 3)
put("mine_rail_end_stop", 0, 4.5 - 1.0 + 0.0)
put("mine_cart_loaded", 0, -5.2, 0.12)
put("mine_cart_empty", 4.3, 0, 0.12, rot=90)
put("mine_cart_wrecked", -4.2, 0.3)
put("mine_lantern_post", -1.25, -1.75, rot=0)
put("mine_lantern_post", 1.3, 2.3, rot=180)
put("mine_crate_stack", -5.0, 0.9, rot=20)
put("mine_crate_large", 1.05, -7.2, rot=80)
put("mine_crate_small", 0.95, -8.3, rot=15)
put("mine_windlass", 8.6, 0.6, rot=40)
put("mine_hand_cart", -0.9, -8.6, rot=-25)
put("mine_shoring_panel", 4.0, 1.42, rot=180)
put("mine_ladder", -1.1, 5.2, tilt=(math.radians(-14), 0, math.radians(180)))
put("mine_timber_post", 6.9, 1.0)
put("mine_timber_frame", 0, 2.1)

w = bpy.data.worlds.new("w"); w.use_nodes = True; sc.world = w
w.node_tree.nodes["Background"].inputs[0].default_value = (0.10, 0.12, 0.17, 1)
w.node_tree.nodes["Background"].inputs[1].default_value = 0.35
extra = []


def light(kind, loc, energy, color, size=0.3, rot=None):
    d = bpy.data.lights.new("demo_light", kind); d.energy = energy; d.color = color
    if kind == "POINT":
        d.shadow_soft_size = size
    o = bpy.data.objects.new("demo_light", d); demo.objects.link(o); o.location = OFF + Vector(loc)
    if rot:
        o.rotation_euler = [math.radians(a) for a in rot]
    extra.append(o)


light("SUN", (0, 0, 20), 1.1, (0.78, 0.86, 1.0), rot=(48, 0, 150))
light("POINT", (-0.63, -1.75, 1.72), 260, (1.0, 0.62, 0.25))
light("POINT", (0.68, 2.3, 1.72), 200, (1.0, 0.62, 0.25))
light("POINT", (7.6, 0.8, 2.0), 320, (1.0, 0.7, 0.4), size=0.6)
light("POINT", (0.4, -7.5, 2.0), 300, (1.0, 0.7, 0.4), size=0.6)
light("POINT", (-4.5, -0.3, 2.0), 220, (1.0, 0.7, 0.4), size=0.6)

bpy.ops.mesh.primitive_plane_add(size=80, location=OFF + Vector((0, 0, -0.09)))
g = bpy.context.active_object; g.name = "demo_ground"
gm = bpy.data.materials.new("demo_ground"); gm.use_nodes = True
gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.02, 0.02, 0.022, 1)
g.data.materials.append(gm)
for c in g.users_collection:
    c.objects.unlink(g)
demo.objects.link(g)

cam_d = bpy.data.cameras.new("demo_cam"); cam_d.type = "ORTHO"; cam_d.ortho_scale = 21
cam = bpy.data.objects.new("demo_cam", cam_d); demo.objects.link(cam); sc.camera = cam
pr, yr = math.radians(50), math.radians(45)
tgt = OFF + Vector((1.5, -1.5, 1.0))
d = Vector((math.sin(yr) * math.cos(pr), -math.cos(yr) * math.cos(pr), math.sin(pr)))
cam.location = tgt + d * 60
cam.rotation_euler = (tgt - cam.location).to_track_quat("-Z", "Y").to_euler()
cam_d.clip_end = 300

sc.render.engine = "CYCLES"
try:
    prefs = bpy.context.preferences.addons["cycles"].preferences
    prefs.compute_device_type = "OPTIX"; prefs.get_devices()
    for dv in prefs.devices:
        dv.use = dv.type == "OPTIX"
    sc.cycles.device = "GPU"
except Exception as e:
    print("CPU render:", e)
sc.cycles.samples = 96; sc.cycles.use_denoising = True
sc.render.resolution_x = 1920; sc.render.resolution_y = 1200
sc.view_settings.view_transform = "Standard"
kit.hide_render = True
os.makedirs(os.path.join(ROOT, "renders"), exist_ok=True)
for tag, scale, t in (("demo_level", 21, (1.5, -1.5, 1.0)), ("demo_close", 9.5, (0.2, -3.2, 1.0))):
    cam_d.ortho_scale = scale
    tg = OFF + Vector(t)
    cam.location = tg + d * 60
    sc.render.filepath = os.path.join(ROOT, "renders", "_%s.png" % tag)
    bpy.ops.render.render(write_still=True)
kit.hide_render = False
path = os.path.join(ROOT, "mine-kit.blend")
bpy.ops.wm.save_as_mainfile(filepath=path)
bpy.ops.file.make_paths_relative()
bpy.ops.wm.save_mainfile()
print("ASSEMBLED", len(names), "pieces")
