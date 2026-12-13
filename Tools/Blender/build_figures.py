"""U-4: the Vigil's wardens and works, and the Touched, as rigid figures for Unity.

    blender.exe --background --python Tools/Blender/build_figures.py -- [--out <folder>]

Each figure is one FBX in Assets/_Project/Art/Generated/Figures/<name>.fbx and the set is saved as
Tools/Blender/Sources/figures.blend. Built like the prop kit (kitlib): simple parts, vertex-painted, origin at the base
center, front facing -Y here. No faces and no bodies: the wardens are robes and a smooth, eyeless mask with nothing
behind it; the Touched are coats, timbers, shells and frost. Unity puts the ghost or frost shaders on them and moves
them rigidly (no rigs, no animation).
"""
import math
import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import kitlib as k  # noqa: E402
from kitlib import RUNE, WARD, box, cone, cylinder, lump, sphere  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))

ROBE = "8fa4c4"
ROBE_DARK = "62728f"
MASK = "e8eef8"
ALLOY = "c9cdd2"
ALLOY_DARK = "8e949c"
STONE_DARK = "3a3d44"
STONE = "565a62"
COAT = "4a4038"
ROPE = "8f7a52"
TIMBER = "5b4330"
SHELL = "2d2a33"
SHELL_LIGHT = "47425a"
SHADOW = "17151c"
FROST = "9a6bff"
WARD_LIGHT = "bfd8ff"

FIGURES = []


def figure(fn):
    FIGURES.append((fn.__name__, fn))
    return fn


def ring(radius, thickness, color, segments=16, gap=0, **kw):
    """A ring standing upright (in the X-Z plane), its center at the origin; gap leaves that many segments out."""
    parts = []
    for i in range(segments - gap):
        angle = 360.0 * i / segments
        length = 2 * math.pi * radius / segments * 1.08
        parts.append(box(length, thickness, thickness, color, base=False, **kw).move(0, 0, radius).rotate(angle, "Y"))
    return parts


def staff(height, ring_radius, color=ROBE_DARK, ring_color=WARD_LIGHT, ring_material=WARD):
    """A plain staff topped with the Vigil's closed ring (a ring with a short bar across its gap)."""
    parts = [cylinder(0.03, height, color, segments=6)]
    for p in ring(ring_radius, 0.04, ring_color, segments=14, gap=1, material=ring_material):
        parts.append(p.move(0, 0, height + ring_radius))
    parts.append(box(0.04, 0.05, 0.16, ring_color, material=ring_material).move(0, 0, height + ring_radius * 2 - 0.08))
    return parts


def robed_figure(height=2.3):
    """A tall robe, sleeves, a deep hood and a smooth oval mask. The hood's opening is filled by the mask: nothing behind it."""
    parts = [
        cylinder(0.5, height * 0.68, ROBE, segments=10, radius_top=0.24),
        cylinder(0.26, height * 0.12, ROBE, segments=10, radius_top=0.2).move(0, 0, height * 0.68),
        sphere(0.27, ROBE_DARK, subdivisions=2, squash=1.15).move(0, 0.02, height * 0.84),
        sphere(0.17, MASK, subdivisions=2, squash=1.3).scale(1.0, 0.55, 1.0).move(0, -0.16, height * 0.83),
    ]
    for side in (-1, 1):
        sleeve = cylinder(0.11, 0.62, ROBE_DARK, segments=8, radius_top=0.08, base=False)
        parts.append(sleeve.rotate(160 * side, "Y").move(0.3 * side, -0.05, height * 0.72))
    return parts


@figure
def vigil_warden():
    """The Vigil's warden: a tall robed figure, a smooth eyeless mask, a ring-topped staff."""
    parts = robed_figure(2.3)
    for p in staff(2.2, 0.2):
        parts.append(p.move(0.62, -0.12, 0))
    # The closed ring on the mask's brow, the only mark on it.
    for p in ring(0.045, 0.012, WARD_LIGHT, segments=10, gap=1, material=WARD):
        parts.append(p.move(0, -0.23, 2.3 * 0.86))
    return parts


@figure
def vigil_sentinel():
    """A warden who died armed: a ring-staff with a bladed ring and a quiver of ward-bolts on the back."""
    parts = robed_figure(2.35)
    for p in staff(2.3, 0.24):
        parts.append(p.move(0.64, -0.12, 0))
    for i in range(6):
        angle = 60.0 * i
        parts.append(cone(0.05, 0.16, WARD_LIGHT, segments=3, material=WARD).rotate(-90, "Y").move(0.26, 0, 0).rotate(angle, "Y").move(0.64, -0.12, 2.3 + 0.24))
    parts.append(box(0.18, 0.12, 0.7, ROBE_DARK).rotate(15, "Y").move(-0.12, 0.3, 1.15))
    for i in range(4):
        parts.append(box(0.025, 0.025, 0.34, WARD_LIGHT, material=WARD).rotate(15, "Y").move(-0.2 + i * 0.045, 0.3, 1.7))
    # Shoulder bands: a warden armed for a fight.
    for side in (-1, 1):
        parts.append(box(0.24, 0.3, 0.06, ALLOY_DARK).rotate(-18 * side, "Y").move(0.24 * side, 0, 1.72))
    return parts


@figure
def ward_frame():
    """Bands of pale alloy in the outline of a standing figure (Unity turns it slowly), holding a ring-bladed staff."""
    parts = []
    bands = [  # (height, radius) of each band, feet to crown
        (0.15, 0.2), (0.55, 0.17), (0.95, 0.3), (1.25, 0.34), (1.55, 0.36), (1.78, 0.2), (2.0, 0.16), (2.18, 0.1),
    ]
    for z, r in bands:
        band = cylinder(r, 0.06, ALLOY if z > 0.5 else ALLOY_DARK, segments=12, base=False)
        parts.append(band.move(0, 0, z))
        inner = cylinder(r * 0.86, 0.065, ALLOY_DARK, segments=12, base=False)
        parts.append(inner.move(0, 0, z))
    for side in (-1, 1):
        parts.append(box(0.04, 0.04, 2.1, ALLOY_DARK).move(0.18 * side, 0, 0.1))
        parts.append(box(0.04, 0.04, 0.8, ALLOY).rotate(25 * side, "Y").move(0.42 * side, 0, 0.95))
    parts.append(cylinder(0.03, 2.3, ALLOY_DARK, segments=6).move(0.58, -0.1, 0))
    for p in ring(0.26, 0.05, ALLOY, segments=14, gap=1):
        parts.append(p.move(0.58, -0.1, 2.56))
    for i in range(7):
        parts.append(cone(0.04, 0.14, ALLOY, segments=3).rotate(-90, "Y").move(0.3, 0, 0).rotate(i * 360.0 / 7, "Y").move(0.58, -0.1, 2.56))
    parts.append(sphere(0.06, WARD_LIGHT, material=WARD).move(0, 0, 1.4))
    return parts


@figure
def vigil_hands():
    """The Hands: a smooth dark pillar with two great stone hands, palms open, reaching out from its sides."""
    parts = [
        box(0.9, 0.9, 3.2, STONE_DARK),
        box(1.1, 1.1, 0.2, STONE),
        box(1.0, 1.0, 0.15, STONE).move(0, 0, 3.2),
    ]
    for p in ring(0.22, 0.05, WARD_LIGHT, segments=12, gap=1, material=WARD):
        parts.append(p.rotate(90, "Z").move(0, -0.46, 2.4))
    for side in (-1, 1):
        palm = box(0.75, 0.32, 0.85, STONE).move(0, 0, -0.42)
        parts.append(palm.rotate(-20 * side, "Y").move(1.0 * side, -0.1, 1.6))
        for f in range(4):
            finger = box(0.15, 0.17, 0.55, STONE).rotate(-25, "X").move((f - 1.5) * 0.18, -0.08, 0.38)
            parts.append(finger.rotate(-20 * side, "Y").move(1.0 * side, -0.1, 1.6))
        thumb = box(0.17, 0.17, 0.45, STONE).rotate(50 * side, "Y").move(0.42 * -side, -0.08, -0.05)
        parts.append(thumb.rotate(-20 * side, "Y").move(1.0 * side, -0.1, 1.6))
        parts.append(box(0.5, 0.4, 0.4, STONE_DARK).move(0.6 * side, 0, 1.25))
    return parts


@figure
def stood_up():
    """The stood-up: a miner's coat, rope and timber props held upright by the cold. No body inside the coat."""
    parts = [
        cylinder(0.36, 1.05, COAT, segments=9, radius_top=0.24, base=False).move(0, 0, 0.55),
        cylinder(0.25, 0.22, COAT, segments=9, radius_top=0.13).move(0, 0, 1.6),
        cone(0.18, 0.28, COAT, segments=7).move(0, 0.03, 1.82),
    ]
    for side in (-1, 1):
        parts.append(box(0.1, 0.1, 1.0, TIMBER).rotate(6 * side, "Y").move(0.14 * side, 0, 0))
        parts.append(cylinder(0.09, 0.55, COAT, segments=7, base=False).rotate(150 * side, "Y").move(0.3 * side, 0, 1.55))
        parts.append(box(0.07, 0.07, 0.55, TIMBER).rotate(170 * side, "Y").move(0.42 * side, 0, 1.15))
    for z in (0.7, 1.0, 1.35):
        parts.append(cylinder(0.3 + 0.02 * (z > 1), 0.05, ROPE, segments=10, base=False).move(0, 0, z))
    parts.append(box(0.08, 0.08, 1.9, TIMBER).rotate(-12, "X").move(0, 0.28, 0))
    k.seed(31)
    for i in range(14):
        a = i * 2.4
        z = 0.15 + (i % 7) * 0.25
        parts.append(cone(0.05, 0.16 + abs(k.jitter(0.08)), FROST, segments=4, material=RUNE)
                     .rotate(k.jitter(40), "Y").move(math.cos(a) * 0.3, math.sin(a) * 0.3, z))
    return parts


@figure
def touched_horror():
    """A knot of frost, shadow and stolen ward-light around a crawler's empty shell (about 3.5 m long)."""
    parts = []
    for i in range(6):
        t = i / 5.0
        r = 0.55 + 0.35 * math.sin(t * math.pi)
        parts.append(sphere(r, SHELL if i % 2 else SHELL_LIGHT, subdivisions=2, squash=0.55).move(0, -1.6 + i * 0.62, 0.55 + 0.2 * math.sin(t * math.pi)))
    k.seed(57)
    for i in range(6):
        y = -1.3 + i * 0.52
        for side in (-1, 1):
            leg = box(0.08, 0.08, 0.95, SHELL).rotate(55 * side, "Y").move(0.45 * side, y, 0.05)
            parts.append(leg)
    parts.append(lump(0.95, SHADOW, roughness=0.35, squash=0.6).move(0, 0.1, 0.9))
    for i in range(22):
        a = i * 2.2
        y = -1.5 + (i % 11) * 0.3
        parts.append(cone(0.09, 0.4 + abs(k.jitter(0.25)), FROST, segments=4, material=RUNE)
                     .rotate(k.jitter(35), "X").rotate(k.jitter(35), "Y").move(math.cos(a) * 0.55, y, 0.9 + abs(math.sin(a)) * 0.45))
    for i in range(5):
        a = i * 1.26
        parts.append(box(0.07, 0.07, 0.6, WARD_LIGHT, material=WARD).rotate(k.jitter(50), "Y").rotate(k.jitter(50), "X")
                     .move(math.cos(a) * 0.4, 0.2 + math.sin(a) * 0.5, 1.25))
    return parts


@figure
def ward_wraith():
    """A dim, flickering scrap of broken ward-light, shaped like a miner's lantern (Unity makes it drift and flicker)."""
    parts = [sphere(0.16, WARD_LIGHT, subdivisions=2, material=WARD).move(0, 0, 0.75)]
    for x, y in ((-1, -1), (-1, 1), (1, -1), (1, 1)):
        parts.append(box(0.025, 0.025, 0.42, WARD_LIGHT, material=WARD).move(x * 0.14, y * 0.14, 0.54))
    parts.append(cone(0.22, 0.14, WARD_LIGHT, segments=4, material=WARD).rotate(45, "Z").move(0, 0, 0.96))
    for p in ring(0.07, 0.02, WARD_LIGHT, segments=8, material=WARD):
        parts.append(p.rotate(90, "Z").move(0, 0, 1.17))
    parts.append(cone(0.18, 0.45, FROST, segments=6, material=RUNE).rotate(180, "X").move(0, 0, 0.55))
    return parts


@figure
def hollow_banner_back():
    """A Hollow Banner's war banner on a short back-pole, its center cut out (the badge is a ragged empty square)."""
    cloth = "6e2a22"
    parts = [cylinder(0.02, 1.9, TIMBER, segments=6), box(0.6, 0.03, 0.03, TIMBER).move(0.28, 0, 1.85)]
    # The cloth as a frame around the missing middle: top, bottom and two sides, with a ragged lower edge.
    parts.append(box(0.56, 0.02, 0.14, cloth).move(0.3, 0, 1.68))
    parts.append(box(0.56, 0.02, 0.12, cloth).move(0.3, 0, 1.2))
    parts.append(box(0.12, 0.02, 0.4, cloth).move(0.08, 0, 1.3))
    parts.append(box(0.12, 0.02, 0.4, cloth).move(0.52, 0, 1.3))
    for i in range(5):
        parts.append(cone(0.05, 0.12, cloth, segments=3).rotate(180, "X").move(0.06 + i * 0.12, 0, 1.2))
    return parts


@figure
def sump_slime():
    """A low, lumpy skin of grey slime (Unity gives it the moving sump-slime shader)."""
    k.seed(91)
    parts = [lump(1.0, "454a40", roughness=0.18, subdivisions=3, squash=0.22).scale(1.2, 1.0, 1.0)]
    for i in range(4):
        a = i * 1.7
        parts.append(lump(0.4, "3d4238", roughness=0.2, subdivisions=2, squash=0.35).move(math.cos(a) * 0.7, math.sin(a) * 0.6, 0.08))
    return parts


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    out = os.path.join(ROOT, "Assets", "_Project", "Art", "Generated", "Figures")
    for i, arg in enumerate(argv):
        if arg == "--out":
            out = argv[i + 1]
    k.reset_scene()
    report = []
    for name, fn in FIGURES:
        k.seed(sum(ord(c) for c in name))
        obj = k.build(name, fn(), "Figures")
        k.export(obj, os.path.join(out, name + ".fbx"))
        report.append(f"Figures/{name}: {k.triangles(obj)} triangles, {tuple(round(d, 2) for d in obj.dimensions)} m")
    import bpy
    os.makedirs(os.path.join(ROOT, "Tools", "Blender", "Sources"), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "Tools", "Blender", "Sources", "figures.blend"), compress=True)
    with open(os.path.join(ROOT, "Tools", "Blender", "Sources", "figures_report.txt"), "w") as f:
        f.write("\n".join(report) + "\n")
    print("FIGURES DONE", len(report))


main()
