"""FF-1: the valley's small creatures, low-poly with painted vertex colours (no textures).

Builds crow, sparrow, heron, owl, chicken, squirrel, fish and frog. Each is one FBX with a "Body" and, where code moves
them, separate parts pivoted where they join: "WingL"/"WingR" (birds, at the shoulder) and "Tail" (squirrel, at its
root). Models face +Y in Blender (+Z in Unity) and stand on z = 0. Code moves them: there is no rig or animation.

Run:  blender.exe --background --python Tools/Blender/Models/wildlife/wildlife.py -- [names...]
Out:  Assets/_Project/Art/Generated/Wildlife/Resources/Wildlife/<name>.fbx, previews in Tools/Blender/Previews/wildlife/.
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "_lib"))
import mk  # noqa: E402

ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Generated", "Wildlife", "Resources", "Wildlife")
PREVIEWS = os.path.join(ROOT, "Tools", "Blender", "Previews", "wildlife")


def hexc(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)) + (1.0,)


def vc_material():
    m = bpy.data.materials.get("wildlife_vc")
    if m:
        return m
    m = bpy.data.materials.new("wildlife_vc")
    m.use_nodes = True
    nt = m.node_tree
    attr = nt.nodes.new("ShaderNodeVertexColor")
    attr.layer_name = "Col"
    bsdf = nt.nodes["Principled BSDF"]
    nt.links.new(attr.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.85
    return m


class Part:
    """One object being built: bmesh pieces, each painted one colour with a darker underside."""

    def __init__(self, name, pivot=(0, 0, 0)):
        self.name = name
        self.pivot = Vector(pivot)
        self.bm = bmesh.new()
        self.col = self.bm.loops.layers.color.new("Col")

    def _paint(self, geom, color, shade):
        faces = [g for g in geom if isinstance(g, bmesh.types.BMFace)]
        zs = [v.co.z for f in faces for v in f.verts] or [0.0]
        lo, hi = min(zs), max(zs)
        for f in faces:
            for loop in f.loops:
                t = 0.0 if hi - lo < 1e-6 else (loop.vert.co.z - lo) / (hi - lo)
                k = 1.0 - shade * (1.0 - t)
                loop[self.col] = (color[0] * k, color[1] * k, color[2] * k, 1.0)

    def ellipsoid(self, at, size, color, rot=(0, 0, 0), seg=10, rings=6, shade=0.35):
        r = bmesh.ops.create_uvsphere(self.bm, u_segments=seg, v_segments=rings, radius=0.5)
        m = Matrix.Translation(at) @ Matrix.Rotation(math.radians(rot[2]), 4, "Z") @ \
            Matrix.Rotation(math.radians(rot[1]), 4, "Y") @ Matrix.Rotation(math.radians(rot[0]), 4, "X") @ \
            Matrix.Diagonal((size[0], size[1], size[2], 1))
        bmesh.ops.transform(self.bm, matrix=m, verts=r["verts"])
        self._paint(list({f for v in r["verts"] for f in v.link_faces}), color, shade)

    def cone(self, at, r1, r2, length, color, rot=(0, 0, 0), seg=6, shade=0.15):
        r = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=length)
        m = Matrix.Translation(at) @ Matrix.Rotation(math.radians(rot[2]), 4, "Z") @ \
            Matrix.Rotation(math.radians(rot[1]), 4, "Y") @ Matrix.Rotation(math.radians(rot[0]), 4, "X")
        bmesh.ops.transform(self.bm, matrix=m, verts=r["verts"])
        self._paint(list({f for v in r["verts"] for f in v.link_faces}), color, shade)

    def leg(self, top, bottom, radius, color):
        top, bottom = Vector(top), Vector(bottom)
        d = top - bottom
        rot = d.to_track_quat("Z", "Y").to_euler()
        self.cone((top + bottom) / 2, radius, radius * 0.8, d.length, color,
                  rot=tuple(math.degrees(a) for a in rot), seg=4, shade=0.0)

    def wing(self, root, span, chord, color, side, droop=0.0, tip_back=0.6, thick=0.012):
        """A flat, slightly cupped wing from its shoulder (the part's pivot) out to the side (+1 right, -1 left)."""
        pts = [(0, chord * 0.5), (span * 0.55, chord * 0.42), (span, -chord * tip_back * 0.5),
               (span * 0.8, -chord * 0.62), (span * 0.35, -chord * 0.62), (0, -chord * 0.5)]
        top, bot = [], []
        for (x, y) in pts:
            z = -droop * (x / span) ** 2
            top.append(self.bm.verts.new((root[0] + side * x, root[1] + y, root[2] + z + thick / 2)))
            bot.append(self.bm.verts.new((root[0] + side * x, root[1] + y, root[2] + z - thick / 2)))
        faces = [self.bm.faces.new(top if side > 0 else list(reversed(top))),
                 self.bm.faces.new(list(reversed(bot)) if side > 0 else bot)]
        n = len(pts)
        for i in range(n):
            a, b = i, (i + 1) % n
            quad = [top[a], bot[a], bot[b], top[b]] if side > 0 else [top[b], bot[b], bot[a], top[a]]
            faces.append(self.bm.faces.new(quad))
        self._paint(faces, color, 0.25)

    def finish(self, parent=None):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        me = bpy.data.meshes.new(self.name)
        self.bm.transform(Matrix.Translation(-self.pivot))
        self.bm.to_mesh(me)
        self.bm.free()
        me.materials.append(vc_material())
        ob = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(ob)
        ob.location = self.pivot
        if parent is not None:
            ob.parent = parent
            ob.location = self.pivot - parent.location
        return ob


# ---- The creatures (sizes from life, in metres) ----

def bird(name, length, body_col, wing_col, belly_col, beak_col, leg_col, head_col=None, neck=0.0, legs=0.06,
         span=None, tail=0.35, beak=0.22, crest=False, upright=0.0):
    """A perching bird about `length` long, beak to tail: body, head, beak, tail, legs, and two wings."""
    L = length
    head_col = head_col or body_col
    span = span or L * 0.75
    body = Part("Body")
    hip = legs + L * 0.16
    body.ellipsoid((0, 0, hip + L * 0.1), (L * 0.36, L * 0.55, L * 0.34), body_col, rot=(upright, 0, 0))
    body.ellipsoid((0, L * 0.04, hip + L * 0.02), (L * 0.3, L * 0.4, L * 0.22), belly_col)
    head_at = Vector((0, L * 0.3 - upright * 0.003 * L, hip + L * 0.27 + neck))
    hd = Part("Head", pivot=head_at - Vector((0, L * 0.08, L * 0.06)))
    if neck > 0:
        body.cone((0, L * 0.26, hip + L * 0.17 + neck / 2), L * 0.07, L * 0.06, neck + L * 0.1, head_col, seg=6)
    hd.ellipsoid(head_at, (L * 0.2, L * 0.24, L * 0.2), head_col)
    hd.cone(head_at + Vector((0, L * (0.12 + beak / 2), -L * 0.02)), L * 0.05, L * 0.004, L * beak, beak_col,
              rot=(-90, 0, 0), seg=5)
    for side in (-1, 1):
        hd.ellipsoid(head_at + Vector((side * L * 0.085, L * 0.07, L * 0.03)), (L * 0.035,) * 3, hexc("#141210"),
                       seg=6, rings=4, shade=0.0)
    body.cone((0, -L * 0.42, hip + L * 0.06), L * 0.12, L * 0.02, L * tail, wing_col, rot=(80, 0, 0), seg=4)
    if crest:
        hd.cone(head_at + Vector((0, -L * 0.05, L * 0.12)), L * 0.04, 0.0, L * 0.14, head_col, rot=(-30, 0, 0), seg=4)
    for side in (-1, 1):
        body.leg((side * L * 0.07, 0, hip), (side * L * 0.08, L * 0.03, 0.0), max(0.003, L * 0.018), leg_col)
        body.cone((side * L * 0.08, L * 0.08, 0.004), L * 0.03, L * 0.005, L * 0.12, leg_col, rot=(-90, 0, 0), seg=3,
                  shade=0.0)
    b = body.finish()
    h = hd.finish(parent=b)
    return [b, h] + bird_wings(b, L, hip, span, wing_col)


def bird_wings(b, L, hip, span, wing_col, fold_at=None):
    """The spread wings (shown in flight, flapped by code) and the folded ones (shown at rest), as separate parts."""
    wings = []
    for side, tag in ((-1, "WingL"), (1, "WingR")):
        root = (side * L * 0.14, L * 0.08, hip + L * 0.2)
        w = Part(tag, pivot=root)
        w.wing(root, span * 0.5, L * 0.34, wing_col, side, droop=L * 0.05)
        wings.append(w.finish(parent=b))
    folded = Part("Folded", pivot=(0, 0, hip))
    fz = fold_at if fold_at is not None else hip + L * 0.14
    for side in (-1, 1):
        folded.ellipsoid((side * L * 0.15, -L * 0.1, fz), (L * 0.07, L * 0.5, L * 0.16), wing_col, rot=(12, 0, 0),
                         shade=0.3)
    wings.append(folded.finish(parent=b))
    return wings


def crow():
    return bird("crow", 0.46, hexc("#1B1C21"), hexc("#16171C"), hexc("#25262C"), hexc("#111111"), hexc("#1A1A1A"),
                span=0.95)


def sparrow():
    return bird("sparrow", 0.15, hexc("#7A5A3C"), hexc("#5E432B"), hexc("#B8A58A"), hexc("#3A3026"), hexc("#6B5443"),
                head_col=hexc("#6E6458"), span=0.23, beak=0.16)


def owl():
    """A tawny owl sitting upright: an egg of a body, a big round head with a pale face and dark eyes."""
    L = 0.36
    tawny, dark, pale, face = hexc("#8C6A45"), hexc("#5E4630"), hexc("#D2BE9A"), hexc("#C2A57C")
    body = Part("Body")
    body.ellipsoid((0, 0, 0.13), (0.17, 0.15, 0.24), tawny)
    body.ellipsoid((0, 0.04, 0.11), (0.13, 0.1, 0.18), pale)
    head = Vector((0, 0.01, 0.29))
    hd = Part("Head", pivot=head - Vector((0, 0.03, 0.03)))
    hd.ellipsoid(head, (0.16, 0.14, 0.13), tawny)
    hd.ellipsoid(head + Vector((0, 0.055, -0.005)), (0.12, 0.05, 0.1), face, shade=0.1)
    for side in (-1, 1):
        hd.ellipsoid(head + Vector((side * 0.032, 0.085, 0.01)), (0.03,) * 3, hexc("#120E0A"), seg=8, rings=5,
                       shade=0.0)
        body.cone((side * 0.03, 0.04, 0.01), 0.012, 0.004, 0.03, hexc("#7F6A52"), seg=3, shade=0.0)
    hd.cone(head + Vector((0, 0.09, -0.025)), 0.012, 0.0, 0.03, hexc("#3B3127"), rot=(-120, 0, 0), seg=4)
    body.cone((0, -0.06, 0.03), 0.05, 0.01, 0.1, dark, rot=(160, 0, 0), seg=4)
    b = body.finish()
    h = hd.finish(parent=b)
    return [b, h] + bird_wings(b, L, 0.05, 0.9, dark, fold_at=0.15)


def chicken():
    parts = bird("chicken", 0.42, hexc("#B3784A"), hexc("#8E5B35"), hexc("#C9925E"), hexc("#D8B04A"),
                 hexc("#D8A845"), span=0.5, tail=0.4, legs=0.1, crest=True, head_col=hexc("#B3784A"))
    # The red comb and wattle.
    comb = Part("Comb")
    comb.ellipsoid((0, 0.13, 0.36), (0.02, 0.06, 0.05), hexc("#B8322A"), shade=0.1)
    comb.ellipsoid((0, 0.18, 0.27), (0.015, 0.02, 0.035), hexc("#B8322A"), shade=0.1)
    c = comb.finish(parent=parts[1])
    return parts + [c]


def heron():
    """A grey heron standing in the shallows: long legs, long neck folded into an S, dagger beak."""
    body = Part("Body")
    grey, pale, dark, beak, legc = hexc("#8C9197"), hexc("#D9D9D4"), hexc("#2B2D31"), hexc("#C9A23C"), hexc("#7A6A4A")
    hip = 0.5
    body.ellipsoid((0, 0, hip + 0.08), (0.2, 0.42, 0.2), grey, rot=(-15, 0, 0))
    body.ellipsoid((0, 0.04, hip + 0.03), (0.16, 0.3, 0.12), pale)
    body.cone((0, -0.26, hip + 0.06), 0.07, 0.01, 0.2, dark, rot=(75, 0, 0), seg=4)
    neck = [(0, 0.16, hip + 0.16), (0, 0.22, hip + 0.3), (0, 0.17, hip + 0.42), (0, 0.22, hip + 0.52)]
    for a, b in zip(neck, neck[1:]):
        a, b = Vector(a), Vector(b)
        d = b - a
        rot = d.to_track_quat("Z", "Y").to_euler()
        body.cone((a + b) / 2, 0.035, 0.03, d.length + 0.03, pale, rot=tuple(math.degrees(x) for x in rot), seg=6)
    head = Vector((0, 0.25, hip + 0.56))
    hd = Part("Head", pivot=head - Vector((0, 0.03, 0.03)))
    hd.ellipsoid(head, (0.07, 0.11, 0.07), pale)
    hd.ellipsoid(head + Vector((0, -0.04, 0.03)), (0.03, 0.12, 0.02), dark)
    hd.cone(head + Vector((0, 0.15, -0.01)), 0.02, 0.002, 0.2, beak, rot=(-95, 0, 0), seg=5)
    for side in (-1, 1):
        hd.ellipsoid(head + Vector((side * 0.03, 0.04, 0.01)), (0.012,) * 3, hexc("#E0C040"), seg=6, rings=4,
                       shade=0.0)
        body.leg((side * 0.05, 0.02, hip), (side * 0.06, 0.04, 0.0), 0.011, legc)
    b = body.finish()
    h = hd.finish(parent=b)
    wings = []
    for side, tag in ((-1, "WingL"), (1, "WingR")):
        root = (side * 0.15, 0.05, hip + 0.14)
        w = Part(tag, pivot=root)
        w.wing(root, 0.85, 0.42, grey, side, droop=0.04)
        wings.append(w.finish(parent=b))
    folded = Part("Folded", pivot=(0, 0, hip))
    for side in (-1, 1):
        folded.ellipsoid((side * 0.11, -0.06, hip + 0.1), (0.06, 0.4, 0.14), grey, rot=(-12, 0, 0), shade=0.3)
    wings.append(folded.finish(parent=b))
    return [b, h] + wings


def squirrel():
    """A red squirrel on all fours, its bushy tail curled up behind."""
    red, belly, dark = hexc("#A4532A"), hexc("#E3CDA8"), hexc("#3A2416")
    body = Part("Body")
    body.ellipsoid((0, 0, 0.07), (0.09, 0.2, 0.1), red, rot=(-10, 0, 0))
    body.ellipsoid((0, 0.02, 0.055), (0.07, 0.15, 0.06), belly)
    head = Vector((0, 0.105, 0.115))
    hd = Part("Head", pivot=head - Vector((0, 0.03, 0.03)))
    hd.ellipsoid(head, (0.07, 0.085, 0.07), red)
    for side in (-1, 1):
        hd.cone(head + Vector((side * 0.025, -0.01, 0.045)), 0.012, 0.0, 0.035, red, seg=4)
        hd.ellipsoid(head + Vector((side * 0.028, 0.03, 0.012)), (0.012,) * 3, hexc("#100C08"), seg=6, rings=4,
                       shade=0.0)
        body.leg((side * 0.035, 0.07, 0.05), (side * 0.035, 0.085, 0.0), 0.013, red)
        body.ellipsoid((side * 0.045, -0.045, 0.045), (0.04, 0.07, 0.06), red, shade=0.25)
    hd.ellipsoid(head + Vector((0, 0.045, -0.008)), (0.015,) * 3, dark, seg=6, rings=4, shade=0.0)
    b = body.finish()
    h = hd.finish(parent=b)
    tail = Part("Tail", pivot=(0, -0.1, 0.07))
    # One bushy plume curling up over the back: overlapping lumps along an arc, so it reads as one shape.
    for i in range(6):
        a = math.radians(-30 + i * 34)
        at = (0, -0.16 + 0.07 * math.sin(a), 0.14 + 0.1 * math.cos(a + math.pi) * -1)
        tail.ellipsoid(at, (0.07, 0.085, 0.085), red, rot=(math.degrees(a), 0, 0), seg=8, rings=5, shade=0.2)
    t = tail.finish(parent=b)
    return [b, h, t]


def fish():
    """A brown trout, about 30 cm, swimming level (its belly at z = 0)."""
    body = Part("Body")
    back, side, belly = hexc("#4E4A33"), hexc("#8D7E52"), hexc("#D9CFA8")
    body.ellipsoid((0, 0, 0.04), (0.06, 0.3, 0.08), side, seg=10, rings=6, shade=-0.6)
    body.ellipsoid((0, -0.01, 0.055), (0.045, 0.26, 0.05), back)
    body.ellipsoid((0, 0.0, 0.02), (0.045, 0.22, 0.035), belly)
    body.cone((0, -0.18, 0.04), 0.005, 0.0, 0.0, side)
    tail = Part("Tail", pivot=(0, -0.14, 0.04))
    tail.cone((0, -0.19, 0.04), 0.05, 0.005, 0.1, side, rot=(-90, 0, 0), seg=4)
    for s in (-1, 1):
        body.ellipsoid((s * 0.028, 0.1, 0.045), (0.008,) * 3, hexc("#101010"), seg=6, rings=4, shade=0.0)
    b = body.finish()
    t = tail.finish(parent=b)
    return [b, t]


def frog():
    """A common frog, crouched, about 8 cm."""
    body = Part("Body")
    skin, belly, dark = hexc("#6B6A34"), hexc("#B8B07A"), hexc("#3B3A1E")
    body.ellipsoid((0, 0, 0.025), (0.055, 0.08, 0.04), skin, rot=(-15, 0, 0))
    body.ellipsoid((0, 0.035, 0.03), (0.05, 0.045, 0.03), skin)
    body.ellipsoid((0, 0.005, 0.012), (0.045, 0.06, 0.02), belly)
    for s in (-1, 1):
        body.ellipsoid((s * 0.018, 0.045, 0.045), (0.014,) * 3, dark, seg=6, rings=4, shade=0.0)
        body.ellipsoid((s * 0.035, -0.02, 0.018), (0.03, 0.05, 0.022), skin, rot=(0, 0, s * 20))
        body.ellipsoid((s * 0.03, 0.045, 0.008), (0.012, 0.02, 0.012), skin)
        body.ellipsoid((s * 0.02, 0.0, 0.03), (0.012, 0.03, 0.006), dark, shade=0.0)
    return [body.finish()]


CREATURES = {"crow": crow, "sparrow": sparrow, "owl": owl, "chicken": chicken, "heron": heron,
             "squirrel": squirrel, "fish": fish, "frog": frog}


def export(name, objs):
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={"MESH"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z",
                             axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False,
                             bake_anim=False, colors_type="SRGB")


def preview(name, objs):
    """Render the previews on a joined copy (the export keeps its parts)."""
    bpy.ops.object.select_all(action="DESELECT")
    copies = []
    for o in objs:
        if o.name.startswith("Wing"):
            continue  # previews show the bird at rest, wings folded
        c = o.copy()
        c.data = o.data.copy()
        c.parent = None
        c.matrix_world = o.matrix_world.copy()
        bpy.context.scene.collection.objects.link(c)
        copies.append(c)
    for o in objs:
        o.hide_render = True  # only the joined copy renders
    for c in copies:
        c.select_set(True)
    bpy.context.view_layer.objects.active = copies[0]
    bpy.ops.object.join()
    joined = bpy.context.active_object
    tris = sum(len(p.vertices) - 2 for p in joined.data.polygons)
    mk.render_views(name, joined, PREVIEWS, res=640, samples=24, views=("34", "xside"))
    mk.render_views(name, joined, PREVIEWS, res=640, samples=24, views=("scale",))
    bpy.data.objects.remove(joined, do_unlink=True)
    for o in objs:
        o.hide_render = False
    return tris


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    names = argv or list(CREATURES)
    report = []
    for name in names:
        mk.reset()
        objs = CREATURES[name]()
        bpy.context.view_layer.update()
        export(name, objs)
        tris = preview(name, objs)
        report.append("%s: %d triangles, parts %s" % (name, tris, ", ".join(o.name for o in objs)))
        print(report[-1])
    with open(os.path.join(PREVIEWS, "report.txt"), "w") as f:
        f.write("\n".join(report) + "\n")


main()
