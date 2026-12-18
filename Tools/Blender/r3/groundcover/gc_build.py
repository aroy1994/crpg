"""r3 ground cover: the 12 `gc_*` clumps rebuilt as soft painted alpha cards on the `ground_cover` atlas.

    blender.exe --background --factory-startup --python r3/groundcover/gc_build.py -- [piece ...] [--norender]

Same names, origin (base centre on the ground) and about the same size as the EE-2 pieces from
Tools/Blender/build_ground_cover.py, so they swap in place. Cards are 3 columns wide (folded along the spine) and 1-3
rows tall; a clump is a crossed pair at its heart plus a ring of cards leaning outward, so it reads as a tuft from the
50 degree game camera instead of as thin crossed lines.

Mesh: one material slot `ground_cover`, UV0 on the atlas, custom normals bent up and out of the clump (so it shades as
one soft mass), one colour attribute `sway` (linear, the FBX's only vertex colour; Nature's convention):
  R bend weight: 0 at the root, rising to 1 at the card tips (moss and kale stiffer)
  G phase: one random value per card
  B flutter: 0 at a card's root edge, 1 at its far edge
Every piece is far under 2k triangles, so there are no LODs.
"""
import os, sys, math, json
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE); sys.path.insert(0, os.path.join(OUT, "Nature")); sys.path.insert(0, os.path.join(OUT, "_lib"))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
import natlib as nl  # noqa: E402
import gc_atlas as ga  # noqa: E402
mk = nl.mk
unit = nl.unit

SLOT = "ground_cover"
FILES = {k: os.path.join(HERE, "maps", ga.NAME, "T_%s_%s.png" % (ga.NAME, k)) for k in ("BaseColor", "Normal", "Mask")}


class Cards(nl.Cards):
    """Nature's card builder on this atlas (natlib's card() reads the cell from the module-level `atlas`)."""

    def card(self, *a, **k):
        old = nl.atlas
        nl.atlas = ga
        try:
            return super().card(*a, **k)
        finally:
            nl.atlas = old


def clump_normal(up=0.6):
    def f(p):
        q = np.asarray(p, float).copy(); q[2] = 0
        return unit(q * up + np.array([0, 0, 1.0]))
    return f


def pick(rng, pal):
    names, w = zip(*pal)
    w = np.array(w, float)
    return names[rng.choice(len(names), p=w / w.sum())]


def tuft(cards, rng, pal_mid, pal_ring, h, w, n_ring=3, ring_h=0.8, ring_lean=0.4, r_ring=0.0, rows=2, ring_rows=None,
         sway=1.0, nf=None, mid=2):
    """`mid` crossed cards at the heart, n_ring cards round it each facing out and leaning out."""
    nf = nf or clump_normal()
    a0 = rng.uniform(0, math.pi)
    for k in range(mid):
        az = a0 + k * math.pi / max(mid, 1)
        up = unit(np.array([0, 0, 1.0]) + rng.normal(0, 0.06, 3) * np.array([1, 1, 0]))
        cards.card(np.array([rng.uniform(-0.01, 0.01), rng.uniform(-0.01, 0.01), 0.0]), up, (math.cos(az), math.sin(az), 0),
                   w * rng.uniform(0.92, 1.08), h * rng.uniform(0.92, 1.05), pick(rng, pal_mid), fold=0.07, rows=rows,
                   droop=0.05 * rng.choice([-1, 1]), sway0=0.0, sway1=sway, phase=rng.random(), normal_fn=nf,
                   flip_u=rng.random() < 0.5, ground=True)
    b0 = rng.uniform(0, 2 * math.pi)
    for k in range(n_ring):
        az = b0 + k * 2 * math.pi / n_ring + rng.uniform(-0.25, 0.25)
        out = np.array([math.cos(az), math.sin(az), 0.0])
        up = unit(np.array([0, 0, 1.0]) + out * ring_lean * rng.uniform(0.8, 1.2))
        side = np.cross(up, out)                     # the card spans sideways, facing out
        nh = np.cross(side, up)
        cards.card(out * r_ring * rng.uniform(0.7, 1.3), up, nh, w * rng.uniform(0.85, 1.0), h * ring_h * rng.uniform(0.85, 1.1),
                   pick(rng, pal_ring), fold=0.08, rows=ring_rows or rows, droop=0.08, sway0=0.0, sway1=sway, phase=rng.random(),
                   normal_fn=nf, flip_u=rng.random() < 0.5, ground=True)


def rosette(cards, rng, pal, n, L, w, elev=(0.35, 0.85), rows=2, droop=-0.12, sway=0.6, z0=0.0, r0=0.02, nf=None):
    """Leaves from the centre, each tilted up by an elevation angle (radians), arching (droop < 0 curls the tip down)."""
    nf = nf or clump_normal(0.9)
    b0 = rng.uniform(0, 2 * math.pi)
    for k in range(n):
        az = b0 + k * 2 * math.pi / n + rng.uniform(-0.2, 0.2)
        out = np.array([math.cos(az), math.sin(az), 0.0])
        el = rng.uniform(*elev)
        up = unit(out * math.cos(el) + np.array([0, 0, math.sin(el)]))
        side = np.cross(up, out if abs(el) < 1.4 else np.array([1.0, 0, 0]))
        nh = unit(np.cross(side, up))
        if nh[2] < 0:
            nh = -nh
        cards.card(out * r0 + np.array([0, 0, z0]), up, nh, w * rng.uniform(0.85, 1.1), L * rng.uniform(0.85, 1.1), pick(rng, pal),
                   fold=0.1, rows=rows, droop=droop, sway0=0.0, sway1=sway, phase=rng.random(), normal_fn=nf,
                   flip_u=rng.random() < 0.5, ground=z0 == 0.0 and el > 0.6)


# ---------------------------------------------------------------------------------------------------------- pieces
# Old sizes (EE-2): tuft ~0.39 tall, short ~0.17, dry ~0.48, flowers ~0.42, fern ~0.40 x 0.75, weeds ~0.6,
# moss ~0.4 x 0.08, reeds ~1.2, wheat ~0.95, kale ~0.3 x 0.5.

def gc_grass_tuft(rng, c):
    tuft(c, rng, [("grass_meadow", 2), ("grass_turning", 1)], [("grass_meadow", 1), ("grass_turning", 1)], 0.38, 0.36, n_ring=3, mid=3, ring_lean=0.35)


def gc_grass_short(rng, c):
    tuft(c, rng, [("grass_short", 1)], [("grass_short", 3), ("grass_meadow", 1)], 0.17, 0.27, n_ring=4, ring_h=0.9,
         ring_lean=0.5, r_ring=0.0, rows=1, mid=2)


def gc_grass_dry(rng, c):
    tuft(c, rng, [("grass_dry", 3), ("grass_turning", 1)], [("grass_dry", 2), ("grass_turning", 1)], 0.47, 0.4, n_ring=3, mid=3, ring_lean=0.35)


def _flowers(kind):
    def f(rng, c):
        tuft(c, rng, [("flowers_" + kind, 1)], [("grass_turning", 1), ("grass_meadow", 1)], 0.42, 0.38, n_ring=3, ring_h=0.66)
    return f


def gc_fern(rng, c):
    rosette(c, rng, [("fern_rust", 3), ("fern_olive", 2)], 6, 0.4, 0.3, elev=(0.75, 1.15), rows=2, droop=-0.3, sway=1.0,
            r0=0.03, nf=clump_normal(0.7))


def gc_weeds(rng, c):
    rosette(c, rng, [("dock_leaf", 1)], 5, 0.24, 0.17, elev=(0.3, 0.7), rows=1, droop=-0.1, sway=0.5, r0=0.02)
    tuft(c, rng, [("weed_stalks", 1)], [("grass_meadow", 1)], 0.62, 0.36, n_ring=0, mid=2)


def gc_moss(rng, c):
    nf = lambda p: np.array([0, 0, 1.0])
    for k, (s, dx, dy) in enumerate(((0.24, 0.0, 0.0), (0.15, 0.06, -0.04))):
        az = rng.uniform(0, 2 * math.pi)
        d = np.array([math.cos(az), math.sin(az), 0.0])
        # a flat card: 'up' runs along the ground, the face looks up; the fold lifts the middle into a cushion
        base = np.array([dx, dy, 0.004 + 0.004 * k]) - d * s / 2
        c.card(base, d, (0, 0, 1), s, s, "moss", fold=0.09, rows=2, droop=0.0, sway0=0.0, sway1=0.0, phase=rng.random(),
               normal_fn=nf, flip_u=rng.random() < 0.5)
    # the fold lifts both ends of the spine too: press the card's first and last rows back down to the ground
    for v in c.v:
        v[:3, 2] = np.minimum(v[:3, 2], 0.004); v[-3:, 2] = np.minimum(v[-3:, 2], 0.004)


def gc_reeds(rng, c):
    tuft(c, rng, [("reeds", 1)], [("reeds", 1)], 1.22, 0.42, n_ring=2, ring_h=0.85, ring_lean=0.15, r_ring=0.06, rows=3, mid=2)
    tuft(c, rng, [], [("grass_meadow", 1)], 0.3, 0.26, n_ring=2, ring_lean=0.6, rows=1, mid=0)


def gc_wheat(rng, c):
    tuft(c, rng, [("wheat", 1)], [("wheat", 1)], 1.0, 0.28, n_ring=2, ring_h=0.92, ring_lean=0.12, r_ring=0.05, rows=2, mid=2)


def gc_kale(rng, c):
    rosette(c, rng, [("kale_leaf", 1)], 7, 0.2, 0.14, elev=(0.65, 1.1), rows=2, droop=-0.22, sway=0.35, r0=0.02,
            z0=0.0)
    rosette(c, rng, [("kale_leaf", 1)], 3, 0.13, 0.09, elev=(1.15, 1.35), rows=1, droop=-0.1, sway=0.25, r0=0.005)


FOOTPRINT = {"gc_wheat": 0.36, "gc_reeds": 0.5}

PIECES = {
    "gc_grass_tuft": gc_grass_tuft, "gc_grass_short": gc_grass_short, "gc_grass_dry": gc_grass_dry,
    "gc_flowers_white": _flowers("white"), "gc_flowers_yellow": _flowers("yellow"), "gc_flowers_blue": _flowers("blue"),
    "gc_fern": gc_fern, "gc_weeds": gc_weeds, "gc_moss": gc_moss, "gc_reeds": gc_reeds, "gc_wheat": gc_wheat, "gc_kale": gc_kale,
}


# ---------------------------------------------------------------------------------------------------------- render

def preview_material():
    """Nature's alpha-clip preview material, but the back of a card keeps its (custom, up-and-out) normal: Cycles
    flips the shading normal on back faces, which turned half of every clump black. Unity's ground-cover shader draws
    both sides with the same lean-up normal, so this is the closer preview."""
    m = nl.preview_material(SLOT, FILES, alpha_clip=True)
    nt = m.node_tree; n = nt.nodes; L = nt.links
    nm = next(x for x in n if x.bl_idname == "ShaderNodeNormalMap")
    b = next(x for x in n if x.bl_idname == "ShaderNodeBsdfPrincipled")
    geo = n.new("ShaderNodeNewGeometry")
    k = n.new("ShaderNodeMath"); k.operation = "MULTIPLY_ADD"; k.inputs[1].default_value = -2.0; k.inputs[2].default_value = 1.0
    L.new(geo.outputs["Backfacing"], k.inputs[0])
    v = n.new("ShaderNodeVectorMath"); v.operation = "SCALE"
    L.new(nm.outputs[0], v.inputs[0]); L.new(k.outputs[0], v.inputs["Scale"])
    L.new(v.outputs[0], b.inputs["Normal"])
    return m


def _sun(sc, rot, energy, color, angle):
    d = bpy.data.lights.new("sun", "SUN"); d.energy = energy; d.color = color; d.angle = math.radians(angle)
    o = bpy.data.objects.new("sun", d); sc.collection.objects.link(o)
    o.rotation_euler = [math.radians(a) for a in rot]; return o


def render(name, ob, mat, out_png, res=560, samples=40):
    """Four panels: close three-quarter (50 deg down), close front, close side, and a field of 60 copies on a 3 m
    patch beside the 1.8 m figure, from the game camera (50 deg down)."""
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"; nl._gpu(sc)
    sc.cycles.samples = samples; sc.cycles.use_denoising = True; sc.cycles.transparent_max_bounces = 64
    sc.render.resolution_x = sc.render.resolution_y = res
    sc.render.image_settings.file_format = "PNG"
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"
    w = bpy.data.worlds.new("w"); w.use_nodes = True; sc.world = w
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.42, 0.44, 0.48, 1); bg.inputs[1].default_value = 0.6
    bpy.ops.mesh.primitive_plane_add(size=80, location=(0, 0, -0.002))
    ground = bpy.context.active_object
    gm = bpy.data.materials.new("ground"); gm.use_nodes = True
    gb = gm.node_tree.nodes["Principled BSDF"]; gb.inputs["Base Color"].default_value = (0.105, 0.088, 0.066, 1)
    gb.inputs["Roughness"].default_value = 1.0
    ground.data.materials.append(gm)
    extra = [ground, _sun(sc, (50, 0, 130), 3.4, (1.0, 0.92, 0.80), 4), _sun(sc, (65, 0, -60), 0.8, (0.75, 0.85, 1.0), 25)]
    ob.data.materials[0] = mat
    fig = mk.figure(); extra.append(fig)
    cam_d = bpy.data.cameras.new("cam"); cam_d.lens = 50
    cam = bpy.data.objects.new("cam", cam_d); sc.collection.objects.link(cam); sc.camera = cam; extra.append(cam)
    rng = np.random.default_rng(5)
    field = []
    for i in range(60):
        d = ob.copy(); sc.collection.objects.link(d)
        d.location = (rng.uniform(-1.5, 1.5), rng.uniform(-1.5, 1.5), 0); d.rotation_euler = (0, 0, rng.uniform(0, 6.28))
        d.scale = [rng.uniform(0.85, 1.15)] * 3
        field.append(d)
    extra += field
    lo, hi = nl.bounds([ob])
    shots = []
    for tag, pitch, yaw in (("34", 50, 45), ("front", 8, 0), ("side", 8, 90), ("field", 50, 45)):
        isf = tag == "field"
        for d in field:
            d.hide_render = not isf
        ob.hide_render = isf
        fig.hide_render = not isf
        if isf:
            fig.location = (2.0, -1.2, 0); c = Vector((0.2, 0, 0.5)); r = 2.6
        else:
            c = (lo + hi) / 2; r = (hi - lo).length / 2
        bpy.context.view_layer.update()
        dist = r / math.sin(cam_d.angle / 2) * (1.0 if isf else 0.95)
        pr, yr = math.radians(pitch), math.radians(yaw)
        dv = Vector((math.sin(yr) * math.cos(pr), -math.cos(yr) * math.cos(pr), math.sin(pr)))
        cam.location = c + dv * dist
        cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
        cam_d.clip_start = 0.02; cam_d.clip_end = dist * 4 + 50
        p = os.path.join(os.path.dirname(out_png), "_%s_%s.png" % (name, tag)); sc.render.filepath = p
        bpy.ops.render.render(write_still=True); shots.append(p)
    ob.hide_render = False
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


def build(name, do_render):
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    rng = np.random.default_rng(sum(map(ord, name)) * 7 + 1)
    c = Cards()
    PIECES[name](rng, c)
    if name in FOOTPRINT:      # tall clumps: squeeze the spread back to the old footprint (rows of wheat, reed beds)
        lo = np.vstack(c.v).min(0); hi = np.vstack(c.v).max(0)
        k = FOOTPRINT[name] / max(hi[0] - lo[0], hi[1] - lo[1])
        for v in c.v:
            v[:, :2] *= k
    P, U, N, C = c.corners()
    ob = nl.assemble(name, [(P, U, N, C, 0)], "sway", [SLOT])
    lo, hi = nl.bounds([ob])
    tris = nl.tri_count(ob)
    nl.export_fbx([ob], os.path.join(HERE, "fbx", name + ".fbx"))
    if do_render:
        mat = preview_material()
        render(name, ob, mat, os.path.join(os.path.dirname(HERE), "previews", name + ".png"))
        ob.data.materials[0] = bpy.data.materials.get(SLOT)
    rep = dict(name=name, tris=tris, cards=c.count(), size_u=[round(hi.x - lo.x, 3), round(hi.z - lo.z, 3), round(hi.y - lo.y, 3)],
               lowest=round(lo.z, 4), centre=[round((hi.x + lo.x) / 2, 3), round((hi.y + lo.y) / 2, 3)])
    os.makedirs(os.path.join(HERE, "report"), exist_ok=True)
    json.dump(rep, open(os.path.join(HERE, "report", name + ".json"), "w"), indent=1)
    print("DONE", json.dumps(rep), flush=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    names = [a for a in args if not a.startswith("--")] or list(PIECES)
    for n in names:
        try:
            build(n, "--norender" not in args)
        except Exception:
            import traceback; traceback.print_exc(); print("FAIL", n)


main()
