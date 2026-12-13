"""Renders renders/preview-closeup-door-bar-pull.png: the exported door GLB (baked maps) beside a 1.8 m scale post. Cycles CPU, 4 fixed threads, 24 samples, OIDN."""
import bpy, os
from math import radians
from mathutils import Vector
ROOT = os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ROOT, "exports", "skarn-hall-door.glb"))
sc = bpy.context.scene; sc.render.threads_mode = 'FIXED'; sc.render.threads = 4
r = sc.render; r.engine = 'CYCLES'; r.resolution_x = 1600; r.resolution_y = 900; sc.cycles.device = 'CPU'; sc.cycles.samples = 24
sc.cycles.use_denoising = True; sc.cycles.denoiser = 'OPENIMAGEDENOISE'
sc.view_settings.view_transform = 'AgX'; sc.view_settings.exposure = 0.4
w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.19, 0.19, 0.2, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.6
def sun(name, e, d):
    L = bpy.data.lights.new(name, 'SUN'); L.energy = e; o = bpy.data.objects.new(name, L); sc.collection.objects.link(o)
    o.rotation_euler = Vector(d).to_track_quat('Z', 'Y').to_euler()
sun("Key", 6.0, (1.0, -0.4, 0.8)); sun("Fill", 2.0, (1.0, 0.8, 0.3))
# glTF is Y-up; imported into Blender Z-up. Door leaf front face is +X. Look from +X toward -X, centred on the pull.
cam_d = bpy.data.cameras.new("C"); cam_d.type = 'ORTHO'; cam_d.ortho_scale = 1.5
cam = bpy.data.objects.new("C", cam_d); sc.collection.objects.link(cam)
cam.location = (5, 0.72, 1.0); cam.rotation_euler = (radians(90), 0, radians(90)); sc.camera = cam
bpy.ops.mesh.primitive_plane_add(size=50, location=(0, 0, -0.01)); fl = bpy.context.object
m = bpy.data.materials.new("fl"); m.diffuse_color = (0.2, 0.2, 0.2, 1); fl.data.materials.append(m)
sc.render.filepath = os.path.join(ROOT, "renders", "preview-closeup-door-bar-pull.png"); bpy.ops.render.render(write_still=True); print("DOOR_RENDERED")
