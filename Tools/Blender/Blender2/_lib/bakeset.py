"""Baked-prop pipeline for the Mine and Figures sets (Blender-2, section 2.7), on top of mk.py (the mine kit's toolkit).

mk.build_piece names objects SM_<piece>_LOD0 and puts everything in one material. The old pieces being replaced were
single objects named <piece>, so this wrapper keeps mk's parts, high-to-low bake and texture painting, and changes
what comes out:
  - objects `<piece>` (or `<piece>_LOD0` / `<piece>_LOD1` when LOD0 is over 2k triangles), old export axes (Y up,
    -Z forward, 1 unit = 1 m), FBX plus a GLB of LOD0;
  - material slots split by what the faces are: `<piece>` (BaseColor, Normal, Mask), `<piece>_glow` and
    `<piece>_frost` (the same maps plus the Emission map), so Unity can flicker ward-light, a lamp or frost on its
    own. All slots of a piece share one 1K texture set (T_<piece>_*.png);
  - one preview sheet per piece: three-quarter from the game camera (50 deg down, 45 round), front, side, each with
    the 1.8 m figure; pieces with glow add the three-quarter view under dim cold light; pieces with a LOD1 add it.

Run only inside Blender.
"""
import bpy, os, re, json, math, time
import numpy as np
from mathutils import Vector
import mk

# part material name -> slot suffix ("" = the main slot). Sets fill this in.
SLOT_OF = {}


def old_sizes(section, path):
    out = {}
    txt = open(path, encoding="utf-8").read()
    sec = txt.split("## " + section)[1].split("\n## ")[0]
    for m in re.finditer(r"\| (\w+) \| ([\d.]+) × ([\d.]+) × ([\d.]+) \| ([-\d.]+) \| ([-\d.]+), ([-\d.]+) \| (\d+)", sec):
        out[m.group(1)] = dict(size=[float(m.group(i)) for i in (2, 3, 4)], lowest=float(m.group(5)),
                               centre=[float(m.group(6)), float(m.group(7))], tris=int(m.group(8)))
    return out


def slot_material(slot, files, emission=None):
    """Principled material reading the piece's maps (as Unity's Lit will: Mask A = smoothness)."""
    m = bpy.data.materials.new(slot); m.use_nodes = True
    nt = m.node_tree; n = nt.nodes; L = nt.links
    n.clear()
    out = n.new("ShaderNodeOutputMaterial"); b = n.new("ShaderNodeBsdfPrincipled"); L.new(b.outputs[0], out.inputs[0])
    def tex(key, cs):
        t = n.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(files[key], check_existing=True)
        t.image.colorspace_settings.name = cs
        if cs == "Non-Color":
            t.image.alpha_mode = "CHANNEL_PACKED"
        return t
    c = tex("BaseColor", "sRGB"); L.new(c.outputs[0], b.inputs["Base Color"])
    nm_t = tex("Normal", "Non-Color"); nm = n.new("ShaderNodeNormalMap")
    L.new(nm_t.outputs[0], nm.inputs["Color"]); L.new(nm.outputs[0], b.inputs["Normal"])
    o = tex("ORM", "Non-Color"); sp = n.new("ShaderNodeSeparateColor"); L.new(o.outputs[0], sp.inputs[0])
    L.new(sp.outputs[1], b.inputs["Roughness"]); L.new(sp.outputs[2], b.inputs["Metallic"])
    grp = bpy.data.node_groups.get("glTF Material Output")
    if grp is None:
        grp = bpy.data.node_groups.new("glTF Material Output", "ShaderNodeTree")
        grp.interface.new_socket("Occlusion", in_out="INPUT", socket_type="NodeSocketFloat")
    gn = n.new("ShaderNodeGroup"); gn.node_tree = grp; L.new(sp.outputs[0], gn.inputs[0])
    if emission is not None and "Emission" in files:
        e = tex("Emission", "sRGB"); L.new(e.outputs[0], b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = emission
    return m


def assign_slots(name, low, parts, files, glow_strength):
    me = low.data
    pid = np.zeros(len(me.polygons), dtype=np.int32)
    me.attributes["pid"].data.foreach_get("value", pid)
    suffix = np.array([SLOT_OF.get(parts[k].mat, "") for k in pid])
    order = [s for s in ("", "glow", "frost") if (suffix == s).any()]
    me.materials.clear()
    for s in order:
        me.materials.append(slot_material(name + ("_" + s if s else ""), files, glow_strength.get(s) if s else None))
    idx = np.array([order.index(s) for s in suffix], dtype=np.int32)
    me.polygons.foreach_set("material_index", idx)
    me.attributes.remove(me.attributes["pid"])
    return [name + ("_" + s if s else "") for s in order]


def export_fbx(objs, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, mesh_smooth_type="FACE", use_tspace=True, add_leaf_bones=False,
                             bake_anim=False, path_mode="STRIP", embed_textures=False)


def export_glb(ob, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", use_selection=True, export_yup=True,
                              export_apply=True, export_tangents=True, export_animations=False)


def _bounds(obs):
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi


def render_sheet(name, ob, out_png, glow=False, lod1=None, res=640, samples=48, dim_key=(0.70, 0.80, 1.0)):
    """Panels side by side: 34 (50 deg down), front, side (all with the 1.8 m figure), [dim cold light], [LOD1 34]."""
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"; sc.cycles.samples = samples; sc.cycles.use_denoising = True
    sc.render.resolution_x = sc.render.resolution_y = res
    sc.render.image_settings.file_format = "PNG"; sc.render.film_transparent = False
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"
    w = bpy.data.worlds.new("w"); w.use_nodes = True; sc.world = w
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.42, 0.44, 0.48, 1); bg.inputs[1].default_value = 0.55
    lo, hi = _bounds([ob])
    bpy.ops.mesh.primitive_plane_add(size=max(60, (hi - lo).length * 12), location=(0, 0, min(0.0, lo.z) - 0.002))
    ground = bpy.context.active_object
    gm = bpy.data.materials.new("ground"); gm.use_nodes = True
    gb = gm.node_tree.nodes["Principled BSDF"]; gb.inputs["Base Color"].default_value = (0.36, 0.34, 0.31, 1)
    gb.inputs["Roughness"].default_value = 1.0
    ground.data.materials.append(gm)
    def sun(rot, energy, color, angle):
        d = bpy.data.lights.new("sun", "SUN"); d.energy = energy; d.color = color; d.angle = math.radians(angle)
        o = bpy.data.objects.new("sun", d); sc.collection.objects.link(o)
        o.rotation_euler = [math.radians(a) for a in rot]; return o
    day = [sun((50, 0, 130), 3.4, (1.0, 0.92, 0.80), 4), sun((65, 0, -60), 0.8, (0.75, 0.85, 1.0), 25)]
    dim = sun((60, 0, 30), 0.15, dim_key, 20); dim.hide_render = True
    extra = [ground, dim] + day
    fig = mk.figure(); extra.append(fig)
    fig.location = (lo.x - 0.5, lo.y - 0.3, 0); bpy.context.view_layer.update()   # front-left: never in front of the piece
    cam_d = bpy.data.cameras.new("cam"); cam_d.lens = 50
    cam = bpy.data.objects.new("cam", cam_d); sc.collection.objects.link(cam); sc.camera = cam; extra.append(cam)
    shots = []
    views = [("34", 50, 45, ob), ("front", 6, 0, ob), ("side", 6, 90, ob)]
    if glow:
        views.append(("dim", 50, 45, ob))
    if lod1 is not None:
        views.append(("lod1", 50, 45, lod1))
    for tag, pitch, yaw, target in views:
        for o in (ob, lod1):
            if o is not None:
                o.hide_render = o is not target
        if tag == "dim":
            for s_ in day:
                s_.hide_render = True
            dim.hide_render = False
            bg.inputs[0].default_value = (0.02, 0.025, 0.04, 1); bg.inputs[1].default_value = 0.25
            gb.inputs["Base Color"].default_value = (0.05, 0.055, 0.06, 1)
        else:
            for s_ in day:
                s_.hide_render = False
            dim.hide_render = True
            bg.inputs[0].default_value = (0.42, 0.44, 0.48, 1); bg.inputs[1].default_value = 0.55
            gb.inputs["Base Color"].default_value = (0.36, 0.34, 0.31, 1)
        blo, bhi = _bounds([target, fig])
        c = (blo + bhi) / 2; r = (bhi - blo).length / 2
        dist = r / math.sin(cam_d.angle / 2) * 1.02
        pr, yr = math.radians(pitch), math.radians(yaw)
        d = Vector((math.sin(yr) * math.cos(pr), -math.cos(yr) * math.cos(pr), math.sin(pr)))
        cam.location = c + d * dist
        cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
        cam_d.clip_end = dist * 4 + 100; cam_d.clip_start = 0.02
        p = os.path.join(os.path.dirname(out_png), "_%s_%s.png" % (name, tag)); sc.render.filepath = p
        bpy.ops.render.render(write_still=True); shots.append(p)
    imgs = []
    for p in shots:
        im = bpy.data.images.load(p); a = np.empty(res * res * 4, np.float32); im.pixels.foreach_get(a)
        imgs.append(a.reshape(res, res, 4)); bpy.data.images.remove(im); os.remove(p)
    sheet = np.concatenate(imgs, 1)
    o = bpy.data.images.new("sheet", res * len(imgs), res, alpha=False)
    o.pixels.foreach_set(sheet.ravel()); o.filepath_raw = out_png; o.file_format = "PNG"; o.save()
    bpy.data.images.remove(o)
    ob.hide_render = False
    for x in extra:
        bpy.data.objects.remove(x, do_unlink=True)
    return out_png


def build(name, parts, root, old=None, size=1024, cage=0.03, ray=0.08, has_glow=False, glow_tint="amber",
          glow_strength=None, lod_ratio=0.5, lod_over=2000, ground_ao=True, bake_kw=None, render=True):
    t0 = time.time()
    mk.GLOW_TINT = glow_tint
    low = mk.build_low(name, parts)
    highs = mk.build_high(name, parts)
    ground = None
    if ground_ao:
        lo, hi = _bounds([low])
        bpy.ops.mesh.primitive_plane_add(size=float(max(hi.x - lo.x, hi.y - lo.y)) * 3 + 2, location=(0, 0, float(lo.z) - 0.002))
        ground = bpy.context.active_object; ground.hide_render = True
    files = mk.bake_textures(name, low, highs, os.path.join(root, "maps", name), size, cage, ray, ground=ground,
                             has_glow=has_glow, **(bake_kw or {}))
    hp_tris = sum(mk.tri_count(h) for h in highs)
    if ground is not None:
        bpy.data.objects.remove(ground, do_unlink=True)
    for h in highs:
        me = h.data; bpy.data.objects.remove(h, do_unlink=True); bpy.data.meshes.remove(me)
    gs = {"glow": 4.0, "frost": 1.5}
    gs.update(glow_strength or {})
    slots = assign_slots(name, low, parts, files, gs)
    low.name = low.data.name = name
    objs = [low]
    if mk.tri_count(low) > lod_over:
        low.name = low.data.name = name + "_LOD0"
        lod1 = mk.make_lod(low, 1, lod_ratio)
        lod1.name = lod1.data.name = name + "_LOD1"
        objs.append(lod1)
    export_fbx(objs, os.path.join(root, "fbx", name + ".fbx"))
    export_glb(low, os.path.join(root, "glb", name + ".glb"))
    if render:
        render_sheet(name, low, os.path.join(root, "previews", name + ".png"), glow=has_glow,
                     lod1=objs[1] if len(objs) > 1 else None)
    lo, hi = _bounds([low])
    sz = [hi.x - lo.x, hi.z - lo.z, hi.y - lo.y]
    centre = [(hi.x + lo.x) / 2, (hi.y + lo.y) / 2]
    dev = [round((a - b) / b * 100, 1) for a, b in zip(sz, old["size"])] if old else None
    rep = dict(name=name, tris=[mk.tri_count(o) for o in objs], size=[round(x, 3) for x in sz], lowest=round(lo.z, 3),
               centre=[round(x, 3) for x in centre], old=old, dev_pct=dev, slots=slots, texture=size, high_tris=hp_tris,
               maps=sorted(os.path.basename(p) for p in files.values()), seconds=round(time.time() - t0))
    os.makedirs(os.path.join(root, "report"), exist_ok=True)
    json.dump(rep, open(os.path.join(root, "report", name + ".json"), "w"), indent=1)
    flag = "OK " if dev and max(abs(d) for d in dev) <= 5 else "OFF"
    print("DONE %s %-20s tris %s size %s old %s dev %s centre %s old %s low %.3f %ds" % (
        flag, name, rep["tris"], rep["size"], old and old["size"], dev, rep["centre"], old and old["centre"], lo.z, rep["seconds"]))
    return rep


def main(here, section, pieces_mod, materials_fn):
    """Runner: blender ... --python <set>/build.py -- [piece ...] [--norender] [--list]. One process, pieces in turn."""
    import sys
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--list" in args:
        print("PIECES", " ".join(pieces_mod.PIECES)); return
    names = [a for a in args if not a.startswith("--")] or list(pieces_mod.PIECES)
    old = old_sizes(section, os.path.join(os.path.dirname(here), "old_sizes.md"))
    for name in names:
        fn, opts = pieces_mod.PIECES[name]
        mk.reset()
        materials_fn()
        try:
            parts = fn()
            if "--measure" in args:       # low poly only: size and pivot against the old piece, no bake
                low = mk.build_low(name, parts)
                lo, hi = _bounds([low]); o = old.get(name)
                sz = [hi.x - lo.x, hi.z - lo.z, hi.y - lo.y]
                dev = [round((a - b) / b * 100, 1) for a, b in zip(sz, o["size"])] if o else None
                print("MEASURE %-20s tris %d size %s old %s dev %s centre %s old %s low %.3f" % (
                    name, mk.tri_count(low), [round(x, 3) for x in sz], o and o["size"], dev,
                    [round((hi.x + lo.x) / 2, 3), round((hi.y + lo.y) / 2, 3)], o and o["centre"], lo.z))
                continue
            build(name, parts, here, old=old.get(name), render="--norender" not in args, **opts)
        except Exception:
            import traceback; traceback.print_exc()
            print("FAIL", name)


# ------------------------------------------------------------------------------------------------ open tubes
# mk._orient decides a shell's facing by its signed volume, which means nothing for an open tube (a sweep with
# caps=False: hood rims, rope turns, rings): about half come out inside out and bake black. Fix them here by
# checking face normals against the direction away from the path.

def _outward(v, fblocks, path):
    if v is None or not fblocks or path is None or len(path) < 2:
        return fblocks
    score = 0.0
    for f in fblocks:
        P = v[f]                                  # (k, corners, 3)
        c = P.mean(1)
        n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0])
        d2 = ((c[:, None, :] - path[None, :, :]) ** 2).sum(-1)
        near = path[d2.argmin(1)]
        score += float(np.einsum("ij,ij->", n, c - near))
    return [f[:, ::-1] for f in fblocks] if score < 0 else fblocks


_sweep = mk.sweep


def _sweep_fixed(mat, path_lo, prof_lo, path_hi, prof_hi, *a, **kw):
    p = _sweep(mat, path_lo, prof_lo, path_hi, prof_hi, *a, **kw)
    if not kw.get("caps", True) or kw.get("scale_lo") is not None:   # open tubes and flared sleeves
        p.lf = _outward(p.lv, p.lf, np.asarray(path_lo, float)) if p.lf is not None else p.lf
        p.hf = _outward(p.hv, p.hf, mk.resample(np.asarray(path_hi, float), 0.01)) if p.hf is not None else p.hf
    return p


mk.sweep = _sweep_fixed
