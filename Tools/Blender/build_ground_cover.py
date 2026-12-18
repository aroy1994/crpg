"""EE-2: low-poly ground cover for the outdoor scenes, drawn in their thousands by Unity's GroundCover (instanced).

    blender.exe --background --python Tools/Blender/build_ground_cover.py

Each piece is a small clump with its origin at the base centre, painted with vertex colours only (dark at the root,
lighter at the tips: the painted look under Crpg/World/GroundCover, which sways the upper part in the wind by height).
Budgets are kept low because a scene draws tens of thousands of them: 40 to 300 triangles a clump.

- gc_grass_tuft, gc_grass_short, gc_grass_dry: blades of meadow grass, a short worn tuft and dry grass.
- gc_flowers_white, gc_flowers_yellow, gc_flowers_blue: a few stems with small heads among blades (wildflowers).
- gc_fern: arching fronds.
- gc_weeds: broad-leaved weeds (dock, nettle) for wall bases and corners.
- gc_moss: a low cushion of moss.
- gc_reeds: tall reeds with two seed heads, for the water's edge.
- gc_wheat: a clump of ripening wheat, planted in rows in the fields.
- gc_kale: a leafy rosette (kitchen gardens and field ends).

FBX files go to Assets/_Project/Art/Generated/GroundCover/, the .blend to Tools/Blender/Sources/ground_cover.blend and
the previews to Tools/Blender/Previews/ground_cover_*.png. Units are metres, z up.
"""
import math
import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bmesh  # noqa: E402
import bpy  # noqa: E402
import kitlib as k  # noqa: E402
import preview  # noqa: E402
from kitlib import Part, jitter  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Generated", "GroundCover")

GRASS = "4f6a2c"
GRASS_TIP = "93a04f"
GRASS_DRY = "9c8a52"
GRASS_SHORT = "5d7432"
FERN = "3f5f2a"
WEED = "3c5527"
MOSS = "3d5426"
REED = "6d7a44"
REED_HEAD = "5b4330"
WHEAT = "b59b52"
WHEAT_HEAD = "c9ad62"
KALE = "4b6b4e"
STEM = "4b6630"
WHITE = "e6e2d0"
YELLOW = "d9b23a"
BLUE = "6f7fb8"


def rand(lo, hi):
    return lo + (hi - lo) * (jitter(1.0) * 0.5 + 0.5)


def blade(height, width, lean, color, segments=3, tip_color=None, gradient=0.7):
    """One tapered blade: a strip that narrows to a point and bends over with height (single-sided; the shader draws both)."""
    bm = bmesh.new()
    left, right = [], []
    for i in range(segments + 1):
        t = i / segments
        w = width * (1.0 - t) * 0.5
        bend = lean * t * t
        z = height * t * (1.0 - 0.15 * abs(lean) * t)
        if i == segments:
            tip = bm.verts.new((0.0, bend, z))
            left.append(tip)
            right.append(tip)
        else:
            left.append(bm.verts.new((-w, bend, z)))
            right.append(bm.verts.new((w, bend, z)))
    for i in range(segments):
        if i == segments - 1:
            bm.faces.new((left[i], right[i], left[i + 1]))
        else:
            bm.faces.new((left[i], right[i], right[i + 1], left[i + 1]))
    part = Part(bm, color, gradient=gradient, noise=0.05)
    part.tip = k.rgb(tip_color) if tip_color else None
    return part


def tuft(count, height, width, color, spread=0.12, lean=0.12, tip=None):
    parts = []
    for i in range(count):
        angle = 360.0 * i / count + jitter(20)
        h = height * rand(0.65, 1.15)
        b = blade(h, width * rand(0.8, 1.2), lean * rand(0.4, 1.4), color, tip_color=tip)
        b.rotate(rand(-8, 8), "X").move(0, rand(0.0, spread), 0).rotate(angle)
        parts.append(b)
    return parts


def flower_head(radius, color):
    """A small six-sided head: two flat fans, one up and one down, so it reads from above and the side."""
    bm = bmesh.new()
    centre = bm.verts.new((0, 0, 0))
    ring = [bm.verts.new((radius * math.cos(a), radius * math.sin(a), radius * 0.25)) for a in (i * math.pi / 3 for i in range(6))]
    for i in range(6):
        bm.faces.new((centre, ring[i], ring[(i + 1) % 6]))
    return Part(bm, color, gradient=0.1, noise=0.08)


def flowers(head_color, stems=6):
    parts = tuft(9, 0.28, 0.045, GRASS, spread=0.1, tip=GRASS_TIP)
    for i in range(stems):
        angle = 360.0 * i / stems + jitter(30)
        h = rand(0.26, 0.42)
        r = rand(0.05, 0.12)
        parts.append(blade(h, 0.018, 0.03, STEM, segments=2).move(0, r, 0).rotate(angle))
        parts.append(flower_head(rand(0.028, 0.04), head_color).move(0, r, h).rotate(angle))
    return parts


def frond(length, width, color):
    """A fern frond: a zig-zag strip of leaflets arching out and down."""
    bm = bmesh.new()
    segments = 6
    spine = []
    for i in range(segments + 1):
        t = i / segments
        y = length * t
        z = length * 0.55 * math.sin(t * math.pi * 0.85)
        spine.append((y, z))
    verts = []
    for i, (y, z) in enumerate(spine):
        w = width * math.sin(math.pi * min(0.98, (i + 0.5) / (segments + 1))) * (1.0 if i % 2 == 0 else 0.6)
        verts.append((bm.verts.new((-w, y, z)), bm.verts.new((w, y, z))))
    for i in range(segments):
        a, b = verts[i]
        c, d = verts[i + 1]
        bm.faces.new((a, b, d, c))
    return Part(bm, color, gradient=0.55, noise=0.05)


def fern():
    parts = []
    for i in range(7):
        angle = 360.0 * i / 7 + jitter(15)
        parts.append(frond(rand(0.3, 0.4), 0.075, FERN).rotate(rand(-10, 10), "X").rotate(angle))
    return parts


def leaf(length, width, color):
    """A broad pointed leaf, folded a little along its middle."""
    bm = bmesh.new()
    base = bm.verts.new((0, 0, 0))
    mid_l = bm.verts.new((-width / 2, length * 0.45, length * 0.18))
    mid_c = bm.verts.new((0, length * 0.5, length * 0.14))
    mid_r = bm.verts.new((width / 2, length * 0.45, length * 0.18))
    tip = bm.verts.new((0, length, length * 0.05))
    for face in ((base, mid_c, mid_l), (base, mid_r, mid_c), (mid_l, mid_c, tip), (mid_c, mid_r, tip)):
        bm.faces.new(face)
    return Part(bm, color, gradient=0.5, noise=0.07)


def weeds():
    parts = []
    for i in range(8):
        angle = 360.0 * i / 8 + jitter(20)
        parts.append(leaf(rand(0.2, 0.32), rand(0.08, 0.12), WEED).rotate(rand(10, 35), "X").move(0, 0, rand(0.0, 0.12)).rotate(angle))
    for i in range(3):
        angle = 120.0 * i + jitter(30)
        parts.append(blade(rand(0.45, 0.6), 0.03, 0.05, STEM, segments=3).move(0, 0.04, 0).rotate(angle))
    return parts + tuft(5, 0.2, 0.04, GRASS, spread=0.14, tip=GRASS_TIP)


def moss():
    parts = []
    for i in range(3):
        cushion = k.lump(rand(0.1, 0.16), MOSS, roughness=0.18, subdivisions=1, squash=0.35)
        cushion.gradient = 0.4
        cushion.noise = 0.1
        cushion.move(jitter(0.1), jitter(0.1), -0.02)
        parts.append(cushion)
    return parts


def reeds():
    parts = tuft(10, 1.05, 0.04, REED, spread=0.1, lean=0.18, tip=GRASS_DRY)
    for i in range(2):
        angle = 180.0 * i + jitter(40)
        h = rand(0.95, 1.2)
        parts.append(blade(h, 0.02, 0.03, REED, segments=2).move(0, 0.05, 0).rotate(angle))
        parts.append(k.cylinder(0.022, 0.16, REED_HEAD, segments=5).move(0, 0.05, h - 0.02).rotate(angle))
    return parts


def wheat():
    parts = []
    for i in range(15):
        angle = 360.0 * i / 15 + jitter(25)
        r = rand(0.0, 0.1)
        h = rand(0.75, 0.95)
        lean = rand(0.0, 0.08)
        parts.append(blade(h, 0.022, lean, WHEAT, segments=2, gradient=0.4).move(0, r, 0).rotate(angle))
        parts.append(k.cylinder(0.026, 0.15, WHEAT_HEAD, segments=4, radius_top=0.008).move(0, r + lean, h - 0.01).rotate(angle))
    return parts + tuft(5, 0.35, 0.05, WHEAT, spread=0.08, tip=WHEAT_HEAD)


def kale():
    parts = []
    for i in range(9):
        angle = 360.0 * i / 9 + jitter(15)
        parts.append(leaf(rand(0.18, 0.26), rand(0.12, 0.16), KALE).rotate(rand(25, 55), "X").move(0, 0, rand(0.03, 0.1)).rotate(angle))
    return parts


PIECES = [
    ("gc_grass_tuft", lambda: tuft(18, 0.34, 0.065, GRASS, spread=0.1, lean=0.1, tip=GRASS_TIP)),
    ("gc_grass_short", lambda: tuft(14, 0.15, 0.06, GRASS_SHORT, spread=0.12, lean=0.05, tip=GRASS_TIP)),
    ("gc_grass_dry", lambda: tuft(16, 0.42, 0.055, GRASS_DRY, lean=0.14, tip=WHEAT_HEAD)),
    ("gc_flowers_white", lambda: flowers(WHITE)),
    ("gc_flowers_yellow", lambda: flowers(YELLOW)),
    ("gc_flowers_blue", lambda: flowers(BLUE, stems=5)),
    ("gc_fern", fern),
    ("gc_weeds", weeds),
    ("gc_moss", moss),
    ("gc_reeds", reeds),
    ("gc_wheat", wheat),
    ("gc_kale", kale),
]


def tip_paint(parts):
    """Blades with a tip colour blend from their base colour at the root to it at the tip."""
    for part in parts:
        tip = getattr(part, "tip", None)
        if tip is None:
            continue
        bm = part.bm
        layer = bm.loops.layers.color.get("Col")
        zs = [v.co.z for v in bm.verts] or [0.0]
        low, high = min(zs), max(zs)
        span = max(high - low, 0.001)
        for face in bm.faces:
            for loop in face.loops:
                t = (loop.vert.co.z - low) / span
                r, g, b, a = loop[layer]
                mix = t * t
                loop[layer] = (r * (1 - mix) + tip[0] * mix, g * (1 - mix) + tip[1] * mix, b * (1 - mix) + tip[2] * mix, 1.0)


def build(name, parts):
    """Paints (the kit's gradient, then the tips) and joins; kitlib.build's own paint pass is held off meanwhile."""
    k.paint(parts)
    tip_paint(parts)
    own_paint = k.paint
    k.paint = lambda _parts: None
    try:
        return k.build(name, parts, "GroundCover")
    finally:
        k.paint = own_paint


def main():
    k.reset_scene()
    built = []
    report = []
    for name, fn in PIECES:
        k.seed(sum(ord(c) for c in name))
        parts = fn()
        obj = build(name, parts)
        k.export(obj, os.path.join(OUT, name + ".fbx"))
        built.append(obj)
        report.append(f"GroundCover/{name}: {k.triangles(obj)} triangles, {tuple(round(d, 2) for d in obj.dimensions)} m")

    previews = os.path.join(ROOT, "Tools", "Blender", "Previews")
    groups = [
        ("ground_cover_grass", ["gc_grass_tuft", "gc_grass_short", "gc_grass_dry", "gc_flowers_white", "gc_flowers_yellow", "gc_flowers_blue"]),
        ("ground_cover_plants", ["gc_fern", "gc_weeds", "gc_moss", "gc_reeds", "gc_wheat", "gc_kale"]),
    ]
    for file, names in groups:
        shown = [o for o in built if o.name in names]
        for o in built:
            o.hide_render = o not in shown
        for i, o in enumerate(shown):
            o.location = (-1.5 + i * 0.6, 0, 0)
        preview.render(shown, os.path.join(previews, file + ".png"))
        for o in shown:
            o.location = (0, 0, 0)
    for o in built:
        o.hide_render = False

    os.makedirs(os.path.join(ROOT, "Tools", "Blender", "Sources"), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "Tools", "Blender", "Sources", "ground_cover.blend"), compress=True)
    print("\n".join(report))
    print("GROUND COVER DONE", len(report), "pieces")


main()
