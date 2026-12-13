"""V-1: props with moving parts for Silverdell's small life, exported as separate pieces so Unity can sway them.

    blender.exe --background --python Tools/Blender/build_town_life.py

- hanging_sign_frame: a post with an arm and a brace (the part that stays still).
- hanging_sign_board: the board on two short chains; its origin is the hinge at the arm, so it swings about it.
- washing_posts: two posts and a rope (like the kit's laundry line, without the washing).
- washing_shirt, washing_sheet, washing_trousers: garments whose origin is their pegs on the rope.

FBX files go to Assets/_Project/Art/Generated/Life/, the .blend to Tools/Blender/Sources/kit_life.blend and the previews
to Tools/Blender/Previews/. Units are meters, z up; a prop's front faces -Y (as in build_kit.py).
"""
import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import kitlib as k  # noqa: E402
import preview  # noqa: E402
from kitlib import box, cylinder  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Generated", "Life")

TIMBER = "5b4330"
TIMBER_LIGHT = "7d5d3e"
IRON = "3d3d42"
ROPE = "9d8659"
PAPER = "ddd1b1"
CANVAS = "b9a986"
CLOTH_BLUE = "34485e"
CLOTH_RED = "7a2e26"
CLOTH_BROWN = "6a5440"
PAINT_CREAM = "e0d2a4"
PAINT_DARK = "2f2a26"

# The sign's arm: the board hangs this far out from the post, at this height.
ARM_REACH = 1.15
ARM_HEIGHT = 2.45
ROPE_HEIGHT = 2.05


def hanging_sign_frame():
    return [
        box(0.16, 0.16, 2.7, TIMBER),
        box(1.6, 0.12, 0.12, TIMBER_LIGHT).move(0.74, 0, ARM_HEIGHT),
        box(0.08, 0.08, 0.7, TIMBER).rotate(45, "Y").move(0.06, 0, ARM_HEIGHT - 0.48),
        box(0.06, 0.14, 0.06, IRON).move(ARM_REACH - 0.3, 0, ARM_HEIGHT - 0.08),
        box(0.06, 0.14, 0.06, IRON).move(ARM_REACH + 0.3, 0, ARM_HEIGHT - 0.08),
    ]


def hanging_sign_board():
    """Hangs below its origin: chains, then a painted board with a crossed pick and lamp shape on both faces."""
    parts = []
    for x in (-0.3, 0.3):
        parts.append(cylinder(0.015, 0.22, IRON, segments=4).move(x, 0, -0.22))
    parts.append(box(0.9, 0.05, 0.6, TIMBER_LIGHT).move(0, 0, -0.82))
    for y in (-0.03, 0.03):
        parts.append(box(0.76, 0.012, 0.46, PAINT_CREAM).move(0, y, -0.75))
        # A crossed pick and shovel, the Diggings' mark, in dark paint.
        parts.append(box(0.5, 0.016, 0.06, PAINT_DARK).rotate(35, "Y").move(-0.14, y * 1.1, -0.66))
        parts.append(box(0.5, 0.016, 0.06, PAINT_DARK).rotate(-35, "Y").move(0.14, y * 1.1, -0.66))
    return parts


def washing_posts():
    return [box(0.1, 0.1, 2.2, TIMBER).move(x, 0, 0) for x in (-2.5, 2.5)] + [box(5.0, 0.02, 0.02, ROPE).move(0, 0, ROPE_HEIGHT)]


def washing_shirt():
    return [
        box(0.06, 0.03, 0.06, TIMBER_LIGHT).move(x, 0, -0.06) for x in (-0.2, 0.2)
    ] + [
        box(0.5, 0.025, 0.6, PAPER).move(0, 0, -0.62),
        box(0.22, 0.025, 0.4, PAPER).rotate(25, "Y").move(-0.34, 0, -0.42),
        box(0.22, 0.025, 0.4, PAPER).rotate(-25, "Y").move(0.34, 0, -0.42),
    ]


def washing_sheet():
    return [box(0.06, 0.03, 0.06, TIMBER_LIGHT).move(x, 0, -0.06) for x in (-0.4, 0, 0.4)] + \
           [box(0.95, 0.02, 0.9, CANVAS).move(0, 0, -0.92), box(0.95, 0.022, 0.06, CLOTH_BLUE).move(0, 0, -0.3)]


def washing_trousers():
    return [box(0.06, 0.03, 0.06, TIMBER_LIGHT).move(x, 0, -0.06) for x in (-0.18, 0.18)] + [
        box(0.42, 0.03, 0.22, CLOTH_BROWN).move(0, 0, -0.22),
        box(0.18, 0.03, 0.6, CLOTH_BROWN).move(-0.11, 0, -0.62),
        box(0.18, 0.03, 0.6, CLOTH_BROWN).move(0.11, 0, -0.62),
    ]


def washing_cloth_red():
    return [box(0.06, 0.03, 0.06, TIMBER_LIGHT).move(0, 0, -0.06), box(0.45, 0.02, 0.55, CLOTH_RED).move(0, 0, -0.5)]


PROPS = [
    ("hanging_sign_frame", hanging_sign_frame),
    ("hanging_sign_board", hanging_sign_board),
    ("washing_posts", washing_posts),
    ("washing_shirt", washing_shirt),
    ("washing_sheet", washing_sheet),
    ("washing_trousers", washing_trousers),
    ("washing_cloth_red", washing_cloth_red),
]


def main():
    k.reset_scene()
    built = {}
    report = []
    for name, fn in PROPS:
        k.seed(sum(ord(c) for c in name))
        obj = k.build(name, fn(), "Life")
        k.export(obj, os.path.join(OUT, name + ".fbx"))
        built[name] = obj
        report.append(f"Life/{name}: {k.triangles(obj)} triangles, {tuple(round(d, 2) for d in obj.dimensions)} m")

    previews = os.path.join(ROOT, "Tools", "Blender", "Previews")
    # The sign as it stands in the town: the board hung from the arm.
    board = built["hanging_sign_board"]
    board.location = (ARM_REACH, 0, ARM_HEIGHT - 0.08)
    hidden = [o for o in built.values() if o.name not in ("hanging_sign_frame", "hanging_sign_board")]
    for o in hidden:
        o.hide_render = True
    preview.render([built["hanging_sign_frame"], board], os.path.join(previews, "hanging_sign.png"))
    board.location = (0, 0, 0)

    # The washing line, garments pegged along the rope.
    for o in built.values():
        o.hide_render = o.name.startswith("hanging_sign")
    for i, name in enumerate(("washing_shirt", "washing_sheet", "washing_trousers", "washing_cloth_red")):
        built[name].location = (-1.7 + i * 1.15, 0, ROPE_HEIGHT)
    preview.render([built[n] for n in ("washing_posts", "washing_shirt", "washing_sheet", "washing_trousers", "washing_cloth_red")],
                   os.path.join(previews, "washing_line.png"))
    for name in ("washing_shirt", "washing_sheet", "washing_trousers", "washing_cloth_red"):
        built[name].location = (0, 0, 0)
    for o in built.values():
        o.hide_render = False

    os.makedirs(os.path.join(ROOT, "Tools", "Blender", "Sources"), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "Tools", "Blender", "Sources", "kit_life.blend"), compress=True)
    print("\n".join(report))
    print("LIFE DONE", len(report), "props")


main()
