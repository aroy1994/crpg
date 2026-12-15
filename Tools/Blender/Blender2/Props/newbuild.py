"""Build driver for section 3's new props (from ../_props/propbuild.py, minus the old-bounds fitting): one Blender
process builds the named pieces one after another.

For each piece: parts -> low mesh (UVs) -> high mesh -> bake BaseColor, Normal, Mask, ORM (+ Emission for flames) ->
LOD1 only when LOD0 is over 2k triangles -> preview sheet -> FBX + GLB -> report. Object names: <piece> (or
<piece>_LOD0 / <piece>_LOD1). FBX axes as the old kit (-Z forward, Y up), so Unity sees x wide, y tall, z deep."""
import os, sys, json, math, time
sys.dont_write_bytecode = True
import numpy as np
import bpy
from mathutils import Vector
import mk


def preview(name, low, out_png, res=640, samples=40, side_yaw=90, close=False, dark=False):
    """Three views (three-quarter 50 deg down, front, side) with the 1.8 m figure. Pieces under 0.8 m (or close=True)
    get close-up views and a fourth panel beside the figure. dark=True adds a night panel (flames, the ward-light)."""
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"; sc.cycles.samples = samples; sc.cycles.use_denoising = True
    sc.render.resolution_x = sc.render.resolution_y = res
    sc.render.image_settings.file_format = "PNG"; sc.render.film_transparent = False
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"
    w = bpy.data.worlds.new("w"); w.use_nodes = True; sc.world = w
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.42, 0.44, 0.48, 1); bg.inputs[1].default_value = 0.6
    lo, hi = mk._bounds([low])
    size = float(np.linalg.norm(hi - lo))
    big = float((hi - lo).max()) >= 0.8 and not close
    floor = min(0.0, float(lo[2])) - 0.002
    bpy.ops.mesh.primitive_plane_add(size=max(60, size * 12), location=(0, 0, floor))
    ground = bpy.context.active_object
    gm = bpy.data.materials.new("ground"); gm.use_nodes = True
    gb = gm.node_tree.nodes["Principled BSDF"]; gb.inputs["Base Color"].default_value = (0.36, 0.34, 0.31, 1)
    gb.inputs["Roughness"].default_value = 1.0
    ground.data.materials.append(gm)
    extra = [ground]
    suns = []
    def sun(rot, energy, color, angle):
        d = bpy.data.lights.new("sun", "SUN"); d.energy = energy; d.color = color; d.angle = math.radians(angle)
        o = bpy.data.objects.new("sun", d); sc.collection.objects.link(o)
        o.rotation_euler = [math.radians(a) for a in rot]; suns.append(o); return o
    extra += [sun((50, 0, 130), 3.6, (1.0, 0.92, 0.80), 4), sun((65, 0, -60), 0.8, (0.75, 0.85, 1.0), 25)]
    fig = mk.figure(); extra.append(fig)
    fig.location = (float(hi[0]) + 0.55, float(hi[1]) + 0.3, floor + 0.002); bpy.context.view_layer.update()
    cam_d = bpy.data.cameras.new("cam"); cam_d.lens = 50
    cam = bpy.data.objects.new("cam", cam_d); sc.collection.objects.link(cam); sc.camera = cam; extra.append(cam)
    shots = []
    views = [("34", 50, 45, False), ("front", 8, 0, False), ("side", 8, side_yaw, False)]
    if not big:
        views.append(("scale", 30, 30, False))
    if dark:
        views.append(("night", 50, 45, True))
    for tag, pitch, yaw, night in views:
        with_fig = big or tag == "scale"
        fig.hide_render = not with_fig
        for s_ in suns:
            s_.data.energy = s_.data.energy * (0.04 if night else 1.0)
        bg.inputs[1].default_value = 0.04 if night else 0.6
        blo, bhi = mk._bounds([low, fig] if with_fig else [low])
        c = (blo + bhi) / 2; r = float(np.linalg.norm(bhi - blo)) / 2
        dist = r / math.sin(cam_d.angle / 2) * (1.02 if with_fig else 0.92)
        pr, yr = math.radians(pitch), math.radians(yaw)
        d = Vector((math.sin(yr) * math.cos(pr), -math.cos(yr) * math.cos(pr), math.sin(pr)))
        cam.location = Vector(c) + d * dist
        cam.rotation_euler = (Vector(c) - cam.location).to_track_quat("-Z", "Y").to_euler()
        cam_d.clip_end = dist * 4 + 100; cam_d.clip_start = min(0.05, dist * 0.02)
        p = os.path.join(os.path.dirname(out_png), "_%s_%s.png" % (name, tag)); sc.render.filepath = p
        bpy.ops.render.render(write_still=True); shots.append(p)
        for s_ in suns:
            s_.data.energy = s_.data.energy / (0.04 if night else 1.0)
    imgs = []
    for p in shots:
        im = bpy.data.images.load(p); a = np.empty(res * res * 4, np.float32); im.pixels.foreach_get(a)
        imgs.append(a.reshape(res, res, 4)); bpy.data.images.remove(im); os.remove(p)
    sheet = np.concatenate(imgs, 1)
    o = bpy.data.images.new("sheet", res * len(imgs), res, alpha=False)
    o.pixels.foreach_set(sheet.ravel()); o.filepath_raw = out_png; o.file_format = "PNG"; o.save()
    bpy.data.images.remove(o)
    for x in extra:
        bpy.data.objects.remove(x, do_unlink=True)


def build(C, name, render=True):
    """C is the set's common module (PIECES, materials, ROOT, SET)."""
    t0 = time.time()
    fn, o = C.PIECES[name]
    mk.reset()
    C.materials()
    parts = fn()
    root = C.ROOT
    low = mk.build_low(name, parts)
    t0l = mk.tri_count(low)
    highs = mk.build_high(name, parts)
    ground = None
    lo, hi = mk._bounds([low])
    if o.get("ground_ao", True):
        bpy.ops.mesh.primitive_plane_add(size=float(max(hi[0] - lo[0], hi[1] - lo[1])) * 3 + 2, location=(0, 0, float(lo[2]) - 0.002))
        ground = bpy.context.active_object; ground.name = "ao_ground"; ground.hide_render = True
    area = mk.surface_area(low)
    files = mk.bake_textures(name, low, highs, os.path.join(root, "maps"), o["size"], o["cage"], o["ray"], ground=ground,
                             has_glow=o.get("glow", False), **o.get("bake_kw", {}))
    hp_tris = sum(mk.tri_count(h) for h in highs)
    if ground is not None:
        bpy.data.objects.remove(ground, do_unlink=True)
    for h in highs:
        me = h.data; bpy.data.objects.remove(h, do_unlink=True); bpy.data.meshes.remove(me)
    low.data.materials.append(mk.final_material(name, files, glow_strength=o.get("glow_strength")))
    objs = [low]
    if t0l > 2000:
        objs.append(mk.make_lod(low, 1, o.get("lod_ratio", 0.5)))
        low.name = low.data.name = name + "_LOD0"
        objs[1].name = objs[1].data.name = name + "_LOD1"
    else:
        low.name = low.data.name = name
    if render:
        for x in objs[1:]:
            x.hide_render = True
        os.makedirs(os.path.join(root, "previews"), exist_ok=True)
        preview(name, low, os.path.join(root, "previews", name + ".png"), side_yaw=o.get("side_yaw", 90),
                close=o.get("close", False), dark=o.get("glow", False))
        if len(objs) > 1:
            low.hide_render = True; objs[1].hide_render = False
            os.makedirs(os.path.join(root, "review"), exist_ok=True)
            preview(name + "_LOD1", objs[1], os.path.join(root, "review", name + "_LOD1.png"), side_yaw=o.get("side_yaw", 90))
            low.hide_render = False
        for x in objs[1:]:
            x.hide_render = False
    blend = os.path.join(root, "blend", name + ".blend"); os.makedirs(os.path.dirname(blend), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=blend, relative_remap=True)
    mk.export(objs, os.path.join(root, "fbx", name + ".fbx"), os.path.join(root, "glb", name + ".glb"))
    lo, hi = mk._bounds([low])
    size_u = [float(hi[0] - lo[0]), float(hi[2] - lo[2]), float(hi[1] - lo[1])]
    rep = dict(name=name, set=C.SET, group=o.get("group"), tris=[mk.tri_count(x) for x in objs], texture=o["size"],
               size_u=[round(x, 3) for x in size_u], lowest=round(float(lo[2]), 3), highest=round(float(hi[2]), 3),
               centre=[round(float(hi[0] + lo[0]) / 2, 3), round(float(hi[1] + lo[1]) / 2, 3)],
               area_m2=round(area, 3), texel_px_per_m=round(math.sqrt(o["size"] ** 2 * 0.62 / max(area, 1e-6))),
               high_tris=hp_tris, maps=sorted(os.path.basename(p) for p in files.values()), seconds=round(time.time() - t0))
    os.makedirs(os.path.join(root, "report"), exist_ok=True)
    json.dump(rep, open(os.path.join(root, "report", name + ".json"), "w"), indent=1)
    print("DONE", json.dumps(rep))
    return rep


def main(C):
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--list" in args:
        print("PIECES " + " ".join(C.PIECES)); return
    groups = [a[2:] for a in args if a.startswith("--g=")]
    names = [a for a in args if not a.startswith("--")]
    if groups:
        names += [n for n, (fn, o) in C.PIECES.items() if o.get("group") in [g[2:] if g.startswith("g=") else g for g in groups]]
    names = names or list(C.PIECES)
    for n in names:
        try:
            build(C, n, render="--norender" not in args)
        except Exception:
            import traceback; traceback.print_exc(); print("FAIL", n)
