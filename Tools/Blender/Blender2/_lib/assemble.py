"""Gathers a kit's built pieces into <kit>.blend (one collection per piece, LODs in a hidden collection) and renders
an assembled demo from the game camera's angle. The kit folder supplies demo.py with:
  layout(put)                 calls put(piece, x, y, z=0, rot=0, tilt=None) for each placed piece
  LIGHTS = [(x, y, z, watts, (r, g, b)), ...]      warm point lights
  SHOTS = [(tag, ortho_scale, (x, y, z)), ...]     camera targets
  SUN = watts (optional), WORLD = strength (optional)

  blender.exe --background --factory-startup --python Tools/Blender/Models/_lib/assemble.py -- <kit folder>
"""
import bpy, os, sys, math, glob, importlib.util
from mathutils import Vector

ROOT = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
KIT = os.path.basename(ROOT)
spec = importlib.util.spec_from_file_location("demo", os.path.join(ROOT, "demo.py"))
demo_mod = importlib.util.module_from_spec(spec); spec.loader.exec_module(demo_mod)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.unit_settings.system = "METRIC"
names = sorted(os.path.splitext(os.path.basename(p))[0] for p in glob.glob(os.path.join(ROOT, "blend", "*.blend")))
kit = bpy.data.collections.new(KIT.replace("-", "_")); sc.collection.children.link(kit)
lods = bpy.data.collections.new(kit.name + "_LODs"); sc.collection.children.link(lods)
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
bpy.context.view_layer.layer_collection.children[lods.name].exclude = True

demo = bpy.data.collections.new("demo_level"); sc.collection.children.link(demo)
OFF = Vector((200, 0, 0))


def put(n, x, y, z=0.0, rot=0.0, tilt=None):
    if n not in low:
        print("DEMO missing piece", n); return None
    o = low[n].copy(); demo.objects.link(o)
    o.location = OFF + Vector((x, y, z)); o.rotation_euler = tilt or (0, 0, math.radians(rot))
    return o


demo_mod.layout(put)
w = bpy.data.worlds.new("w"); w.use_nodes = True; sc.world = w
w.node_tree.nodes["Background"].inputs[0].default_value = (0.10, 0.12, 0.17, 1)
w.node_tree.nodes["Background"].inputs[1].default_value = getattr(demo_mod, "WORLD", 0.35)


def light(kind, loc, energy, color, size=0.3, rot=None):
    d = bpy.data.lights.new("demo_light", kind); d.energy = energy; d.color = color
    if kind == "POINT":
        d.shadow_soft_size = size
    o = bpy.data.objects.new("demo_light", d); demo.objects.link(o); o.location = OFF + Vector(loc)
    if rot:
        o.rotation_euler = [math.radians(a) for a in rot]


light("SUN", (0, 0, 20), getattr(demo_mod, "SUN", 1.1), (0.78, 0.86, 1.0), rot=(48, 0, 150))
for x, y, z, e, c in demo_mod.LIGHTS:
    light("POINT", (x, y, z), e, c, size=0.5)
bpy.ops.mesh.primitive_plane_add(size=120, location=OFF + Vector((0, 0, getattr(demo_mod, "GROUND_Z", -0.09))))
g = bpy.context.active_object; g.name = "demo_ground"
gm = bpy.data.materials.new("demo_ground"); gm.use_nodes = True
gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = getattr(demo_mod, "GROUND", (0.02, 0.02, 0.022, 1))
g.data.materials.append(gm)
for c in g.users_collection:
    c.objects.unlink(g)
demo.objects.link(g)
cam_d = bpy.data.cameras.new("demo_cam"); cam_d.type = "ORTHO"; cam_d.clip_end = 300
cam = bpy.data.objects.new("demo_cam", cam_d); demo.objects.link(cam); sc.camera = cam
pr, yr = math.radians(50), math.radians(45)
d = Vector((math.sin(yr) * math.cos(pr), -math.cos(yr) * math.cos(pr), math.sin(pr)))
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
for tag, scale, t in demo_mod.SHOTS:
    cam_d.ortho_scale = scale
    tg = OFF + Vector(t)
    cam.location = tg + d * 60
    cam.rotation_euler = (tg - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(ROOT, "renders", "_%s.png" % tag)
    bpy.ops.render.render(write_still=True)
kit.hide_render = False
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, KIT + ".blend"))
bpy.ops.file.make_paths_relative()
bpy.ops.wm.save_mainfile()
print("ASSEMBLED", len(names), "pieces")
