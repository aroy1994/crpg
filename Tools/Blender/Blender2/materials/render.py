"""Cycles previews for each library material: a sphere and the tile laid flat and repeated 2 x 2 (so seams and
repeats would show), seen from the game camera's angle (50 degrees down). The 1.8 m figure stands beside tiles of 2 m
and more. Trim sheets get a flat view and a small demo of beams and stones mapped to their bands.

blender.exe --background --factory-startup --python materials/render.py -- [name ...]
"""
import sys, os, math, json
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE); sys.path.insert(0, os.path.join(os.path.dirname(HERE), "_lib"))
import bpy
import numpy as np
from mathutils import Vector
import mk, matlib

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
RES = 768
names = [a for a in args if not a.startswith("--")] or matlib.names()
PREV = os.path.join(HERE, "previews")


def scene():
    sc = mk.reset()
    sc.cycles.samples = 48; sc.cycles.use_denoising = True
    sc.render.resolution_x = sc.render.resolution_y = RES
    sc.render.image_settings.file_format = "PNG"
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"
    w = bpy.data.worlds.new("w"); w.use_nodes = True; sc.world = w
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.42, 0.44, 0.48, 1); bg.inputs[1].default_value = 0.6
    for rot, e, c, a in (((52, 0, 118), 3.4, (1.0, 0.93, 0.82), 6), ((62, 0, -70), 0.9, (0.75, 0.85, 1.0), 20)):
        d = bpy.data.lights.new("sun", "SUN"); d.energy = e; d.color = c; d.angle = math.radians(a)
        o = bpy.data.objects.new("sun", d); sc.collection.objects.link(o); o.rotation_euler = [math.radians(x) for x in rot]
    cd = bpy.data.cameras.new("cam"); cd.lens = 50
    cam = bpy.data.objects.new("cam", cd); sc.collection.objects.link(cam); sc.camera = cam
    return sc, cam


def aim(cam, centre, radius, pitch, yaw, fill=1.1):
    fov = cam.data.angle
    dist = radius / math.sin(fov / 2) * fill
    p, y = math.radians(pitch), math.radians(yaw)
    d = Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p)))
    cam.location = Vector(centre) + d * dist
    cam.rotation_euler = (Vector(centre) - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.clip_end = dist * 4 + 50; cam.data.clip_start = 0.01


def shoot(sc, path):
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)


def backdrop(z):
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, z))
    g = bpy.context.active_object
    m = bpy.data.materials.new("bd"); m.use_nodes = True
    p = m.node_tree.nodes["Principled BSDF"]; p.inputs["Base Color"].default_value = (0.3, 0.3, 0.3, 1); p.inputs["Roughness"].default_value = 1
    g.data.materials.append(m)
    return g


def render_material(name):
    d = matlib.info(name); T = float(d["tile_m"])
    sc, cam = scene()
    # Sphere: radius a quarter of the tile, so a 4 m ground tile wraps a 2 m ball once round its middle.
    r = T / 4
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, segments=96, ring_count=48, location=(0, 0, r))
    s = bpy.context.active_object; bpy.ops.object.shade_smooth()
    matlib.apply(s, name, uv_scale=(2 * math.pi * r, math.pi * r))
    bd = backdrop(0)
    aim(cam, (0, 0, r), r * 1.15, 22, 30)
    shoot(sc, os.path.join(PREV, "%s_sphere.png" % name))
    bpy.data.objects.remove(s, do_unlink=True)
    # Tile: 2T x 2T plane, UVs 0..1 = 2T metres, so the tile repeats 2 x 2.
    bpy.ops.mesh.primitive_plane_add(size=2 * T, location=(0, 0, 0.001))
    p = bpy.context.active_object
    matlib.apply(p, name, uv_scale=(2 * T, 2 * T))
    bd.location.z = -0.01
    objs = [p]
    if T >= 2:
        f = mk.figure(); f.location = (T * 0.7, -T * 0.7, 0.001); objs.append(f)
    aim(cam, (0, 0, 0), T * 1.414, 50, 20, fill=0.92)
    shoot(sc, os.path.join(PREV, "%s_tile.png" % name))


def render_trim(name):
    d = matlib.info(name); T = float(d["tile_m"])
    sc, cam = scene()
    # Flat, raking light from the left so the bevels read.
    bpy.ops.mesh.primitive_plane_add(size=T, location=(0, 0, 0))
    p = bpy.context.active_object
    matlib.apply(p, name, uv_scale=(T, T))
    backdrop(-0.01)
    aim(cam, (0, 0, 0), T * 0.72, 89.9, 0, fill=1.0)
    shoot(sc, os.path.join(PREV, "%s_sheet.png" % name))
    bpy.data.objects.remove(p, do_unlink=True)
    # Demo: one box per band, each face UV'd to the band (length along U in metres), stacked like a kit sample.
    bands = d["bands"]; y = 0.0; objs = []
    for bn, b in bands.items():
        hgt = b["height_m"]; L = 1.6
        bpy.ops.mesh.primitive_cube_add(size=1, location=(0, y, hgt / 2))
        o = bpy.context.active_object; o.scale = (L, hgt, hgt); bpy.ops.object.transform_apply(scale=True)
        me = o.data; uv = me.uv_layers.active.data
        lo = [min(v.co[i] for v in me.vertices) for i in range(3)]
        for poly in me.polygons:
            nrm = poly.normal
            for li in poly.loop_indices:
                v = me.vertices[me.loops[li].vertex_index].co
                if abs(nrm.x) > 0.5:      # end faces: a scrap of the band
                    u, t = v.y - lo[1], v.z - lo[2]
                elif abs(nrm.y) > 0.5:
                    u, t = v.x - lo[0], v.z - lo[2]
                else:
                    u, t = v.x - lo[0], v.y - lo[1]
                tt = t / hgt
                uv[li].uv = (u / T, b["v0"] + tt * (b["v1"] - b["v0"]))
        matlib.apply(o, name, uv_scale=(1.0, 1.0), tile_m=1.0)
        objs.append(o); y += hgt + 0.08
    f = mk.figure(); f.location = (1.5, y * 0.3, 0)
    backdrop(0)
    aim(cam, (0, y / 2, 0.2), max(1.2, y / 2 + 0.4), 50, 30, fill=0.95)
    shoot(sc, os.path.join(PREV, "%s_demo.png" % name))


for nm in names:
    if matlib.info(nm).get("kind") == "trim":
        render_trim(nm)
    else:
        render_material(nm)
    print("RENDERED", nm)
print("DONE")
