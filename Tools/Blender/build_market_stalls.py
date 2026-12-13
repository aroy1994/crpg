"""X-3 (Batch 7): proper market stalls for Silverdell, replacing the kit's box stalls.

    blender.exe --background --python Tools/Blender/build_market_stalls.py

Each stall is an open trestle counter under a sloping cloth awning on four posts, with a scalloped valance along the
front, a low back shelf, and goods on the counter. Four variants by goods:

- stall_produce: baskets of apples, turnips and cabbages, a sack.
- stall_cloth: folded cloth in stacks, bolts lying on the counter, lengths hung from the back rail.
- stall_tools: picks, hammers, a lantern, iron pots and a crate of nails, for a mining town.
- stall_pottery: jugs, bowls and a crate in straw.

FBX files go to Assets/_Project/Art/Generated/Market/, the .blend to Tools/Blender/Sources/kit_market.blend, previews to
Tools/Blender/Previews/ (PNG kept on the laptop, JPG committed). Units are meters, z up; a stall's customer side
faces -Y, like the rest of the kit; the origin is the middle of its footprint on the ground.
"""
import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import kitlib as k  # noqa: E402
import preview  # noqa: E402
from kitlib import box, cylinder, lump, plank_ring, sphere  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Generated", "Market")

TIMBER = "5b4330"
TIMBER_LIGHT = "7d5d3e"
TIMBER_GREY = "6b6157"
IRON = "3d3d42"
ROPE = "9d8659"
CANVAS = "b9a986"
CANVAS_DARK = "8f8064"
CLOTH_RED = "7a2e26"
CLOTH_BLUE = "34485e"
CLOTH_GREEN = "4a5a35"
CLOTH_OCHRE = "a8803a"
WICKER = "9a7a48"
SACKING = "a08c64"
CLAY = "a0603a"
CLAY_DARK = "7a4a30"
GLAZE = "4f6a6a"
STRAW = "c8b070"

WIDTH = 2.6       # counter length (x)
DEPTH = 1.1       # counter depth (y)
COUNTER = 0.9     # counter top height
FRONT_POST = 2.35  # the awning is high at the front and slopes down to the back
BACK_POST = 2.05


def frame(stripe_a, stripe_b):
    """Posts, open trestle counter, back shelf, and a striped awning with a scalloped valance."""
    hx, hy = WIDTH / 2, DEPTH / 2
    parts = []
    # Posts: front ones taller; each a little out of true, as hand-built stalls are.
    for x in (-hx - 0.05, hx + 0.05):
        parts.append(box(0.1, 0.1, FRONT_POST, TIMBER).rotate(k.jitter(1.5), "Y").move(x, -hy - 0.05, 0))
        parts.append(box(0.1, 0.1, BACK_POST, TIMBER).rotate(k.jitter(1.5), "Y").move(x, hy + 0.05, 0))
    # Counter: a plank top on two trestles, a front apron board that stops short of the ground.
    for i in range(5):
        parts.append(box(WIDTH + 0.1, DEPTH / 5 - 0.015, 0.05, TIMBER_LIGHT if i % 2 else TIMBER_GREY)
                     .move(0, -hy + (i + 0.5) * DEPTH / 5, COUNTER - 0.05))
    for x in (-hx + 0.3, hx - 0.3):
        parts.append(box(0.08, DEPTH - 0.1, 0.08, TIMBER).move(x, 0, COUNTER - 0.13))
        for y in (-hy + 0.12, hy - 0.12):
            parts.append(box(0.07, 0.07, COUNTER - 0.1, TIMBER).rotate(8 if y < 0 else -8, "X").move(x, y, 0))
    parts.append(box(WIDTH + 0.1, 0.04, 0.32, TIMBER).move(0, -hy - 0.02, COUNTER - 0.42))
    # A rail between the front posts at the bottom keeps the trestles steady; a low back shelf for stock.
    parts.append(box(WIDTH + 0.2, 0.06, 0.06, TIMBER).move(0, -hy - 0.05, 0.2))
    parts.append(box(WIDTH, 0.4, 0.04, TIMBER_GREY).move(0, hy + 0.25, 0.45))
    for x in (-hx + 0.1, hx - 0.1):
        parts.append(box(0.06, 0.06, 0.45, TIMBER).move(x, hy + 0.25, 0))
    # Top rails, then the awning: cloth in stripes, sloping back and overhanging the front.
    front_z, back_z = FRONT_POST, BACK_POST
    for y, z in ((-hy - 0.05, front_z), (hy + 0.05, back_z)):
        parts.append(box(WIDTH + 0.3, 0.08, 0.08, TIMBER).move(0, y, z - 0.08))
    depth = DEPTH + 0.6
    import math
    slope = math.degrees(math.atan2(front_z - back_z, DEPTH + 0.1))
    stripes = 6
    for i in range(stripes):
        w = (WIDTH + 0.5) / stripes
        x = -(WIDTH + 0.5) / 2 + (i + 0.5) * w
        parts.append(box(w + 0.005, depth, 0.03, stripe_a if i % 2 == 0 else stripe_b)
                     .rotate(-slope, "X").move(x, 0, (front_z + back_z) / 2 + 0.06))
    # The valance: hanging tongues along the front edge, each a little different.
    tongues = stripes * 2
    front_edge = -depth / 2 * math.cos(math.radians(slope))
    edge_z = (front_z + back_z) / 2 + depth / 2 * math.sin(math.radians(slope))
    for i in range(tongues):
        w = (WIDTH + 0.5) / tongues
        x = -(WIDTH + 0.5) / 2 + (i + 0.5) * w
        drop = 0.26 + k.jitter(0.03)
        parts.append(box(w - 0.02, 0.025, drop, stripe_a if (i // 2) % 2 == 0 else stripe_b).move(x, front_edge, edge_z - drop))
    return parts


def basket(x, y, fruit_colors, radius=0.22):
    parts = plank_ring(radius, 0.18, WICKER, planks=10, thickness=0.03)
    parts.append(cylinder(radius, 0.03, WICKER, segments=10))
    for i in range(7):
        c = fruit_colors[i % len(fruit_colors)]
        parts.append(sphere(0.065, c).move(k.jitter(radius * 0.55), k.jitter(radius * 0.55), 0.17 + k.jitter(0.03)))
    return [p.move(x, y, COUNTER) for p in parts]


def produce_goods():
    parts = basket(-0.8, -0.15, ("a33b2a", "8a2a22", "b8862a"))       # apples
    parts += basket(0.0, -0.2, ("c9b08a", "a8688a"))                   # turnips
    parts += [lump(0.13, "6f8a35", roughness=0.12, squash=0.85).move(0.65 + dx, -0.15 + dy, COUNTER)
              for dx, dy in ((0, 0), (0.25, 0.05), (0.12, 0.25), (0.4, -0.15))]  # cabbages
    parts.append(lump(0.28, SACKING, roughness=0.08, squash=1.3).move(-0.9, DEPTH / 2 + 0.25, 0.48))
    parts += [p.move(0.7, DEPTH / 2 + 0.25, 0.49) for p in plank_ring(0.16, 0.2, WICKER, planks=8, thickness=0.03)]
    return parts


def cloth_goods():
    parts = []
    for i, c in enumerate((CLOTH_BLUE, CLOTH_GREEN, CANVAS, CLOTH_RED)):
        for j in range(3 if i % 2 == 0 else 2):
            parts.append(box(0.42, 0.34, 0.07, c if j % 2 == 0 else CANVAS_DARK).rotate(k.jitter(6))
                         .move(-0.95 + i * 0.42, -0.2, COUNTER + j * 0.075))
    for i, c in enumerate((CLOTH_OCHRE, CLOTH_BLUE)):
        parts.append(cylinder(0.08, 0.8, c, segments=8).rotate(90, "Y").move(0.75, 0.05 + i * 0.18, COUNTER + 0.08))
    # Lengths of cloth hung from the back rail, so the stall reads as a draper's from a distance.
    for i, c in enumerate((CLOTH_RED, CLOTH_GREEN, CLOTH_OCHRE, CLOTH_BLUE)):
        drop = 0.9 + k.jitter(0.12)
        parts.append(box(0.45, 0.02, drop, c).move(-0.9 + i * 0.6, DEPTH / 2 + 0.06, BACK_POST - 0.12 - drop))
    return parts


def tools_goods():
    parts = []
    # Picks laid across the counter.
    for i in range(2):
        parts.append(box(0.05, 0.05, 0.85, TIMBER_LIGHT).rotate(90, "Y").move(-0.55, -0.25 + i * 0.22, COUNTER + 0.03))
        parts.append(box(0.06, 0.55, 0.05, IRON).move(-0.95, -0.25 + i * 0.22, COUNTER + 0.01))
    # Hammers.
    for i in range(3):
        parts.append(box(0.04, 0.04, 0.4, TIMBER_LIGHT).rotate(90, "X").move(0.15 + i * 0.16, -0.1, COUNTER + 0.02))
        parts.append(box(0.07, 0.07, 0.16, IRON).move(0.15 + i * 0.16, -0.3, COUNTER))
    # A lantern and a crate of nails.
    parts.append(box(0.16, 0.16, 0.22, IRON).move(0.9, -0.25, COUNTER))
    parts.append(box(0.12, 0.12, 0.16, "e0a050").move(0.9, -0.25, COUNTER + 0.03))
    parts.append(box(0.18, 0.18, 0.04, IRON).move(0.9, -0.25, COUNTER + 0.22))
    parts += [box(0.36, 0.28, 0.16, TIMBER).move(0.65, 0.25, COUNTER), box(0.32, 0.24, 0.02, "55555a").move(0.65, 0.25, COUNTER + 0.14)]
    # Iron pots on the back shelf; tools hung from the back rail.
    for i, x in enumerate((-0.9, -0.4, 0.2, 0.8)):
        parts.append(cylinder(0.15 - i * 0.015, 0.18, IRON, segments=10, radius_top=0.13 - i * 0.015).move(x, DEPTH / 2 + 0.25, 0.49))
    for i in range(4):
        x = -0.9 + i * 0.6
        parts.append(box(0.04, 0.04, 0.68, TIMBER_LIGHT).move(x, DEPTH / 2 + 0.06, BACK_POST - 0.8))
        parts.append(box(0.22 if i % 2 else 0.12, 0.04, 0.08, IRON).move(x, DEPTH / 2 + 0.06, BACK_POST - 0.8))
    return parts


def pottery_goods():
    parts = []
    for i, x in enumerate((-1.0, -0.72, -0.45)):
        h = 0.34 - i * 0.05
        parts.append(cylinder(0.11, h * 0.6, CLAY, segments=10, radius_top=0.13).move(x, -0.2, COUNTER))
        parts.append(cylinder(0.13, h * 0.25, CLAY, segments=10, radius_top=0.06).move(x, -0.2, COUNTER + h * 0.6))
        parts.append(cylinder(0.06, h * 0.15, CLAY_DARK, segments=8, radius_top=0.07).move(x, -0.2, COUNTER + h * 0.85))
    # Stacked bowls.
    for j in range(3):
        parts.append(cylinder(0.12 + j * 0.01, 0.06, GLAZE if j % 2 else CLAY, segments=12, radius_top=0.17 + j * 0.01)
                     .move(0.05, -0.15, COUNTER + j * 0.05))
    for j in range(2):
        parts.append(cylinder(0.1, 0.06, CLAY, segments=12, radius_top=0.15).move(0.4, 0.1, COUNTER + j * 0.05))
    # A crate in straw with jug necks showing.
    parts.append(box(0.45, 0.35, 0.22, TIMBER).move(0.85, -0.1, COUNTER))
    parts.append(box(0.41, 0.31, 0.04, STRAW).move(0.85, -0.1, COUNTER + 0.2))
    for dx in (-0.1, 0.1):
        parts.append(cylinder(0.05, 0.12, CLAY_DARK, segments=8).move(0.85 + dx, -0.1, COUNTER + 0.2))
    # Big storage jars on the ground behind.
    for i, x in enumerate((-0.8, 0.0, 0.8)):
        parts.append(cylinder(0.17, 0.3, CLAY if i % 2 else CLAY_DARK, segments=10, radius_top=0.2).move(x, DEPTH / 2 + 0.25, 0.49))
        parts.append(cylinder(0.2, 0.12, CLAY if i % 2 else CLAY_DARK, segments=10, radius_top=0.09).move(x, DEPTH / 2 + 0.25, 0.79))
    return parts


PROPS = [
    ("stall_produce", lambda: frame(CLOTH_RED, CANVAS) + produce_goods()),
    ("stall_cloth", lambda: frame(CLOTH_BLUE, CANVAS) + cloth_goods()),
    ("stall_tools", lambda: frame(CANVAS_DARK, TIMBER_GREY) + tools_goods()),
    ("stall_pottery", lambda: frame(CLOTH_GREEN, CANVAS) + pottery_goods()),
]


def main():
    k.reset_scene()
    built = {}
    report = []
    for name, fn in PROPS:
        k.seed(sum(ord(c) for c in name))
        obj = k.build(name, fn(), "Market")
        k.export(obj, os.path.join(OUT, name + ".fbx"))
        built[name] = obj
        report.append(f"Market/{name}: {k.triangles(obj)} triangles, {tuple(round(d, 2) for d in obj.dimensions)} m")

    previews = os.path.join(ROOT, "Tools", "Blender", "Previews")
    for name in built:
        for other in built.values():
            other.hide_render = other.name != name
        preview.render([built[name]], os.path.join(previews, name + ".png"), jpg_path=os.path.join(previews, name + ".jpg"))
    for o in built.values():
        o.hide_render = False

    os.makedirs(os.path.join(ROOT, "Tools", "Blender", "Sources"), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "Tools", "Blender", "Sources", "kit_market.blend"), compress=True)
    print("\n".join(report))
    print("MARKET DONE", len(report), "props")


main()
