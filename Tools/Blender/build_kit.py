"""T-2: builds the whole prop kit and exports it for Unity.

    blender.exe --background --python Tools/Blender/build_kit.py -- [--only Mine,Town] [--out <folder>]

Categories: Mine, Elder, Story, Town (modular pieces and whole buildings), Boomtown, Dressing, Nature. Each prop is one
FBX in Assets/_Project/Art/Generated/<Category>/<name>.fbx, and each category is also saved as a .blend in
Tools/Blender/Sources/ so it can be opened and tweaked. Units are meters, z up here (Y up in Unity); a prop's origin
is the middle of its footprint on the ground. A building's front (door side) faces -Y here.
"""
import math
import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import kitlib as k  # noqa: E402
from kitlib import GLOW, RUNE, WARD, box, cone, cylinder, lump, plank_ring, sphere, wedge  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))

# ---- Palette: muted, earthy, a little warm (the art direction's "grounded, hand-painted") ----
TIMBER = "5b4330"
TIMBER_LIGHT = "7d5d3e"
TIMBER_GREY = "6b6157"
PLASTER = "cdbd9c"
PLASTER_WARM = "d6c19a"
PLASTER_GREY = "b9b2a2"
THATCH = "a58a52"
SHINGLE = "5d3d31"
SLATE = "4f5359"
STONE = "8b8579"
STONE_DARK = "625c53"
COBBLE = "77716a"
ELDER = "7e8594"
ELDER_DARK = "4d5362"
IRON = "3d3d42"
RUST = "6b4a35"
CANVAS = "b9a986"
CANVAS_DARK = "8f8064"
ROPE = "9d8659"
SILVER = "c3c7cf"
GOLD = "b8923a"
WAX = "8e231c"
THORNE_GREEN_WAX = "3f6a3a"  # Lady Thorne's seal is green wax with three thorns (T-4b fix)
PAPER = "ddd1b1"
LEATHER = "5a3a24"
CLOTH_RED = "7a2e26"
CLOTH_BLUE = "34485e"
CLOTH_GREEN = "4a5a35"
LEAF = "41592d"
LEAF_DARK = "2f4424"
LEAF_LIGHT = "5d7438"
GRASS = "61793a"
BARK = "4f3d2d"
ROCK = "6e675d"
ROCK_DARK = "4f4a43"
MUD = "4b3a2a"
COAL = "2c2927"
POWDER = "3a2a20"
WINDOW = "ffc56e"
CANDLE = "ffd88a"
RUNE_VIOLET = "9a6bff"

PROPS = {}


def prop(category):
    def register(fn):
        PROPS.setdefault(category, []).append((fn.__name__, fn))
        return fn
    return register


def seeded(name):
    k.seed(sum(ord(c) for c in name))


# ======================================================================================== Mine

@prop("Mine")
def mine_support_frame():
    """Two posts and a cap beam: the frame that holds up a tunnel roof (3 m wide, 2.8 m tall)."""
    parts = [box(0.28, 0.28, 2.6, TIMBER).move(-1.4, 0, 0), box(0.28, 0.28, 2.6, TIMBER).move(1.4, 0, 0),
             box(3.4, 0.32, 0.3, TIMBER_LIGHT).move(0, 0, 2.6)]
    for side in (-1, 1):
        parts.append(box(0.12, 0.12, 0.8, TIMBER).rotate(45 * side, "Y").move(1.1 * side, 0, 2.25))
    return parts


@prop("Mine")
def mine_beam():
    return [box(3.0, 0.28, 0.28, TIMBER_LIGHT)]


def rubble(radius, count, spread):
    parts = []
    for i in range(count):
        r = radius * (0.45 + 0.55 * abs(k.jitter(1)))
        angle = i * 2.4
        d = spread * (i % 3) / 2.0
        parts.append(lump(r, ROCK if i % 2 else ROCK_DARK, roughness=0.3).move(math.cos(angle) * d, math.sin(angle) * d, 0))
    return parts


@prop("Mine")
def rubble_small():
    return rubble(0.25, 5, 0.5)


@prop("Mine")
def rubble_medium():
    return rubble(0.45, 8, 1.0)


@prop("Mine")
def rubble_large():
    return rubble(0.8, 11, 1.8)


@prop("Mine")
def collapse_pile():
    """A tunnel choked with fallen rock and a snapped beam: blocks a passage 3 m wide."""
    parts = rubble(0.9, 12, 1.6)
    parts.append(box(3.2, 0.3, 0.3, TIMBER).rotate(18, "Y").rotate(25).move(0, 0, 1.0))
    parts.append(box(0.28, 0.28, 2.2, TIMBER).rotate(-35, "X").move(1.2, 0.3, 0.6))
    return parts


@prop("Mine")
def collapse_beams():
    """Broken timbers lying where a frame gave way."""
    return [box(2.6, 0.26, 0.26, TIMBER).rotate(12).move(0, 0, 0.13),
            box(1.6, 0.26, 0.26, TIMBER_LIGHT).rotate(-30).rotate(20, "Y").move(0.4, 0.5, 0.45),
            box(0.26, 0.26, 1.4, TIMBER).rotate(70, "X").move(-0.8, -0.3, 0.2)] + rubble(0.3, 4, 0.8)


@prop("Mine")
def ore_cart():
    parts = [box(1.3, 0.85, 0.6, RUST).move(0, 0, 0.35), box(1.4, 0.95, 0.08, IRON).move(0, 0, 0.92),
             lump(0.35, COAL, roughness=0.3).move(0, 0, 0.75)]
    for x in (-0.45, 0.45):
        for y in (-0.5, 0.5):
            parts.append(cylinder(0.2, 0.08, IRON, segments=10).rotate(90, "X").move(x, y, 0.2))
    return parts


@prop("Mine")
def rail_straight():
    """Two meters of track: two rails on four sleepers."""
    parts = [box(0.12, 2.0, 0.1, IRON).move(-0.4, 0, 0.12), box(0.12, 2.0, 0.1, IRON).move(0.4, 0, 0.12)]
    for i in range(4):
        parts.append(box(1.1, 0.22, 0.1, TIMBER).move(0, -0.75 + i * 0.5, 0))
    return parts


@prop("Mine")
def rail_end():
    parts = rail_straight()
    parts.append(box(1.1, 0.3, 0.5, TIMBER).move(0, 0.95, 0.1))
    return parts


@prop("Mine")
def lantern_hanging():
    """A lantern on a hook, hung from a beam: its glass glows."""
    return [cylinder(0.02, 0.5, IRON).move(0, 0, 0.4), box(0.22, 0.22, 0.05, IRON).move(0, 0, 0.36),
            box(0.18, 0.18, 0.26, WINDOW, material=GLOW, gradient=0).move(0, 0, 0.1), box(0.22, 0.22, 0.05, IRON).move(0, 0, 0.05)]


@prop("Mine")
def lantern_post():
    return [cylinder(0.08, 2.2, TIMBER), box(0.5, 0.08, 0.08, TIMBER).move(0.22, 0, 2.15)] + \
           [p.move(0.42, 0, 1.25) for p in lantern_hanging()]


@prop("Mine")
def ladder():
    parts = [box(0.07, 0.07, 3.2, TIMBER_LIGHT).move(-0.25, 0, 0), box(0.07, 0.07, 3.2, TIMBER_LIGHT).move(0.25, 0, 0)]
    for i in range(9):
        parts.append(cylinder(0.025, 0.5, TIMBER, segments=6).rotate(90, "Y").move(0, 0, 0.3 + i * 0.33))
    return [p.rotate(-12, "X") for p in parts]


@prop("Mine")
def barrel():
    parts = plank_ring(0.33, 0.95, TIMBER_LIGHT, planks=12, thickness=0.05)
    parts += [cylinder(0.31, 0.04, TIMBER, segments=12).move(0, 0, 0.9), cylinder(0.31, 0.04, TIMBER, segments=12)]
    for z in (0.18, 0.75):
        parts.append(cylinder(0.36, 0.05, IRON, segments=12, radius_top=0.36).move(0, 0, z))
    return parts


@prop("Mine")
def crate():
    parts = [box(0.9, 0.9, 0.9, TIMBER_LIGHT)]
    for x in (-1, 1):
        for y in (-1, 1):
            parts.append(box(0.1, 0.1, 0.92, TIMBER).move(0.42 * x, 0.42 * y, 0))
    parts.append(box(0.94, 0.06, 0.12, TIMBER).rotate(45, "Y").move(0, -0.45, 0.45))
    return parts


@prop("Mine")
def crate_small():
    return [p.scale(0.6) for p in crate()]


@prop("Mine")
def winch():
    """A hand winch over a shaft: two A-frames, a drum, a crank and rope."""
    parts = []
    for x in (-0.8, 0.8):
        parts.append(box(0.12, 0.12, 1.6, TIMBER).rotate(14, "Y" if x < 0 else "Y").rotate(18, "X").move(x, -0.25, 0))
        parts.append(box(0.12, 0.12, 1.6, TIMBER).rotate(-18, "X").move(x, 0.25, 0))
    parts.append(cylinder(0.22, 1.5, TIMBER_LIGHT, segments=10).rotate(90, "Y").move(0, 0, 1.45))
    parts.append(cylinder(0.24, 0.9, ROPE, segments=10).rotate(90, "Y").move(0, 0, 1.45))
    parts.append(box(0.06, 0.06, 0.5, IRON).move(0.95, 0, 1.45))
    parts.append(cylinder(0.02, 1.4, ROPE, segments=5).move(0, -0.2, 0.05))
    return parts


@prop("Mine")
def powder_keg():
    parts = plank_ring(0.24, 0.6, POWDER, planks=10, thickness=0.04)
    parts += [cylinder(0.23, 0.04, TIMBER, segments=10).move(0, 0, 0.56), cylinder(0.23, 0.04, TIMBER, segments=10)]
    parts.append(cylinder(0.27, 0.05, IRON, segments=10, radius_top=0.27).move(0, 0, 0.3))
    parts.append(box(0.22, 0.01, 0.12, CLOTH_RED).move(0, -0.25, 0.3))
    return parts


@prop("Mine")
def powder_kegs_stack():
    return powder_keg() + [p.move(0.5, 0.1, 0) for p in powder_keg()] + [p.move(0.25, 0.05, 0.62) for p in powder_keg()]


@prop("Mine")
def fuse_coil():
    parts = []
    for i in range(4):
        parts.append(cylinder(0.22 - i * 0.02, 0.03, "4a3b2b", segments=12, radius_top=0.22 - i * 0.02).move(0, 0, i * 0.03))
    parts.append(box(0.9, 0.025, 0.025, "4a3b2b").move(0.55, 0.1, 0.01))
    return parts


@prop("Mine")
def pickaxe():
    return [box(0.05, 0.05, 0.9, TIMBER_LIGHT).rotate(80, "Y").move(0, 0, 0.05),
            box(0.6, 0.05, 0.06, IRON).rotate(90).move(0.42, 0, 0.06)]


def rock_wall(name, height):
    seeded(name)
    parts = [lump(1.35, ROCK_DARK, roughness=0.2, squash=1.0).scale(1, 1, height / 2.3)]
    for i in range(3):
        parts.append(lump(0.6, ROCK, roughness=0.3).move(k.jitter(0.8), k.jitter(0.8), height * (0.25 + 0.25 * i)))
    return parts


@prop("Mine")
def rock_wall_a():
    """A chunk of tunnel wall, about 2 m wide and 3.5 m tall, to stand in a 2 m grid."""
    return rock_wall("rock_wall_a", 3.4)


@prop("Mine")
def rock_wall_b():
    return rock_wall("rock_wall_b", 3.8)


@prop("Mine")
def rock_wall_c():
    return rock_wall("rock_wall_c", 4.2)


# ======================================================================================== Elder Age

# T-6: the Elder kit (docs/world/elder-age-look.md): seamless dark green-black stone, rings and curves, cold
# blue-white ward-light, violet where the Prisoner passed. No faces, no tool marks, no mortar or brick.
ELDER_STONE = "1e2622"
ELDER_SHEEN = "6e8a86"
ELDER_ALLOY = "a9aca6"
WARD_LIGHT = "bfd8ff"
PRISONER_VIOLET = "7a4fb0"


def _ward(*args, **kw):
    """A cold ward-light part (the Ward material: blue-white emission in Unity)."""
    return box(*args, WARD_LIGHT, material=WARD, gradient=0, **kw)


def ring_upright(radius, thickness, depth, color, segments=24, z=0.0, material=None, gap=None):
    """A ring standing up in the XZ plane (facing -Y), centered at height z: a circle of short boxes.
    gap: skip the segments within this many degrees of the top (the closed ring's gap is then barred)."""
    parts = []
    step = 360.0 / segments
    length = 2 * math.pi * radius / segments * 1.08
    for i in range(segments):
        theta = i * step
        if gap is not None and abs(((theta - 90.0) + 180.0) % 360.0 - 180.0) < gap:
            continue
        kw = {"material": material, "gradient": 0} if material else {}
        piece = box(length, depth, thickness, color, base=False, **kw)
        x, zz = radius * math.cos(math.radians(theta)), radius * math.sin(math.radians(theta))
        parts.append(piece.rotate(-(theta + 90.0), "Y").move(x, 0, z + zz))
    return parts


def ring_flat(radius, width, height, color, segments=24, z=0.0, material=None):
    """A ring lying on the floor (XY plane)."""
    parts = []
    step = 360.0 / segments
    length = 2 * math.pi * radius / segments * 1.08
    for i in range(segments):
        theta = i * step
        kw = {"material": material, "gradient": 0} if material else {}
        piece = box(length, width, height, color, **kw)
        parts.append(piece.rotate(theta + 90.0).move(radius * math.cos(math.radians(theta)), radius * math.sin(math.radians(theta)), z))
    return parts


def closed_ring(radius, y, z, thickness=0.06, material=None, color=None):
    """The Vigil's sign: a ring with one gap at the top, sealed by a bar."""
    color = color or WARD_LIGHT
    material = material or WARD
    parts = ring_upright(radius, thickness, 0.04, color, segments=20, z=z, material=material, gap=20)
    parts = [p.move(0, y, 0) for p in parts]
    parts.append(box(0.06, 0.04, radius * 0.7, color, material=material, gradient=0, base=False).move(0, y, z + radius))
    return parts


@prop("Elder")
def elder_pillar():
    """A smooth round pillar with no capital or base; a thin spiral channel of ward-light winds up it."""
    parts = [cylinder(0.5, 5.4, ELDER_STONE, segments=16, gradient=0.15, noise=0.02)]
    for i in range(18):
        angle = i * 40.0
        parts.append(_ward(0.06, 0.05, 0.36).rotate(-25, "X").move(0, -0.5, 0.35 + i * 0.27).rotate(angle))
    return parts


@prop("Elder")
def elder_pillar_broken():
    """A smooth pillar snapped by the blast: the stump, the fallen length and a little rock from the mine side."""
    seeded("elder_pillar_broken")
    parts = [cylinder(0.5, 2.0, ELDER_STONE, segments=16, gradient=0.15, noise=0.02),
             cylinder(0.5, 2.6, ELDER_STONE, segments=16, gradient=0.15, noise=0.02).rotate(84, "X").move(0.2, 1.5, 0.45)]
    for i in range(5):
        parts.append(box(0.05, 0.04, 0.3, PRISONER_VIOLET, material=RUNE, gradient=0).rotate(-25, "X").move(0, -0.5, 0.35 + i * 0.32).rotate(i * 40.0))
    parts += rubble(0.25, 3, 0.8)
    return parts


@prop("Elder")
def elder_arch():
    """A doorway made of one full stone ring, a little too tall and narrow, with a ward-light line inside it."""
    parts = ring_upright(2.2, 0.55, 1.0, ELDER_STONE, segments=28, z=2.4)
    parts += ring_upright(1.9, 0.05, 1.02, WARD_LIGHT, segments=28, z=2.4, material=WARD)
    parts += [box(0.7, 1.0, 0.5, ELDER_STONE).move(-1.75, 0, 0), box(0.7, 1.0, 0.5, ELDER_STONE).move(1.75, 0, 0)]
    parts += closed_ring(0.22, -0.52, 4.6)
    return parts


@prop("Elder")
def elder_wall_panel():
    """A plain 4 m panel of seamless dark stone; hairline seams only."""
    parts = [box(4.0, 0.8, 4.5, ELDER_STONE, gradient=0.2, noise=0.02).move(0, 0.4, 0)]
    for x in (-1.0, 1.0):
        parts.append(box(0.015, 0.02, 4.4, ELDER_SHEEN).move(x, -0.005, 0.05))
    return parts


@prop("Elder")
def elder_wall_cartouche():
    """A panel with an oval ground flat and rough-edged: a name and likeness scraped away in a hurry."""
    seeded("elder_wall_cartouche")
    parts = elder_wall_panel()
    parts.append(cylinder(0.75, 0.06, ELDER_SHEEN, segments=14).scale(1, 1, 1).rotate(90, "X").scale(1, 1, 1.5).move(0, -0.02, 2.2))
    for i in range(7):
        angle = i * 360.0 / 7 + k.jitter(12)
        parts.append(lump(0.09, ELDER_SHEEN, roughness=0.5).move(0.8 * math.cos(math.radians(angle)), -0.06, 2.2 + 1.15 * math.sin(math.radians(angle))))
    return parts


@prop("Elder")
def elder_wall_script():
    """A panel with a band of the Elder script: interlocking circles and arcs, never letters."""
    parts = elder_wall_panel()
    for i in range(7):
        x = -1.65 + i * 0.55
        r = 0.18 if i % 2 == 0 else 0.12
        for p in ring_upright(r, 0.035, 0.04, WARD_LIGHT, segments=10, z=2.6 + (0.08 if i % 3 == 0 else 0.0), material=WARD,
                              gap=60 if i % 3 == 1 else None):
            parts.append(p.move(x, -0.02, 0))
    parts.append(_ward(3.6, 0.03, 0.025).move(0, -0.02, 2.25))
    parts.append(_ward(3.6, 0.03, 0.025).move(0, -0.02, 2.95))
    return parts


@prop("Elder")
def elder_wall_block():
    """Seamless Elder stone for the Breach's walls: a 2 m block with a faint sheen and no mortar."""
    return [box(2.0, 2.0, 4.2, ELDER_STONE, gradient=0.2, noise=0.02), box(2.01, 2.01, 0.02, ELDER_SHEEN).move(0, 0, 2.6)]


@prop("Elder")
def elder_floor_rings():
    """A 4 m floor tile carved with concentric rings."""
    parts = [box(4.0, 4.0, 0.12, ELDER_STONE, gradient=0.1, noise=0.02)]
    for r in (0.6, 1.1, 1.6):
        parts += ring_flat(r, 0.05, 0.02, ELDER_SHEEN, segments=20, z=0.12)
    parts += ring_flat(0.25, 0.04, 0.02, WARD_LIGHT, segments=12, z=0.12, material=WARD)
    return parts


@prop("Elder")
def elder_floor_rings_cracked():
    """The ring tile split by the blast: one half tilted up, violet frost in the crack."""
    parts = [box(4.0, 2.0, 0.12, ELDER_STONE, gradient=0.1, noise=0.02).move(0, -1.0, 0)]
    half = [box(4.0, 2.0, 0.12, ELDER_STONE, gradient=0.1, noise=0.02).move(0, 1.0, 0)]
    for r in (0.6, 1.1, 1.6):
        parts += [p for p in ring_flat(r, 0.05, 0.02, ELDER_SHEEN, segments=20, z=0.12)]
    parts += [p.rotate(9, "X").move(0, 0, 0.18) for p in half]
    parts.append(box(3.8, 0.12, 0.05, PRISONER_VIOLET, material=RUNE, gradient=0).move(0, 0, 0.1))
    return parts


def ward_stone(state, scale=1.0):
    """Egg-shaped, waist-to-shoulder high, carved with rings and lit from inside.
    state: intact (steady ward-light), cracked (a split and a dimmer light), broken (dark, split open, violet frost)."""
    parts = [cylinder(0.55, 0.12, ELDER_STONE, segments=14)]
    if state == "broken":
        left = sphere(0.55, ELDER_STONE, subdivisions=2, squash=1.6).move(0, 0, 0.85).scale(0.55, 1, 1)
        right = sphere(0.55, ELDER_STONE, subdivisions=2, squash=1.6).move(0, 0, 0.85).scale(0.55, 1, 1)
        parts += [left.rotate(-14, "Y").move(-0.32, 0, 0), right.rotate(18, "Y").move(0.34, 0, -0.05)]
        for i in range(6):
            parts.append(lump(0.12, PRISONER_VIOLET, roughness=0.5, material=RUNE, gradient=0).move(0.9 * math.cos(i), 0.9 * math.sin(i), 0))
        parts.append(box(0.08, 0.5, 1.2, PRISONER_VIOLET, material=RUNE, gradient=0).move(0, 0, 0.3))
    else:
        parts.append(sphere(0.55, ELDER_STONE, subdivisions=2, squash=1.6).move(0, 0, 0.95))
        for z in (0.55, 0.95, 1.35):
            r = 0.56 - abs(z - 0.95) * 0.35
            parts += ring_flat(r, 0.03, 0.04, WARD_LIGHT, segments=18, z=z, material=WARD)
        if state == "cracked":
            parts.append(box(0.04, 1.2, 1.3, PRISONER_VIOLET, material=RUNE, gradient=0).rotate(12, "Y").move(0.05, 0, 0.35))
        parts += closed_ring(0.16, -0.56, 1.0)
    return [p.scale(scale) for p in parts] if scale != 1.0 else parts


@prop("Elder")
def ward_stone_whole():
    """Ward stone, intact: a steady blue-white glow from its carved rings."""
    return ward_stone("intact")


@prop("Elder")
def ward_stone_cracked():
    """Ward stone, cracked: split down one side; its light flickers (the builder adds the flicker)."""
    return ward_stone("cracked")


@prop("Elder")
def ward_stone_shattered():
    """Ward stone, broken: dark, split open, violet frost around it."""
    seeded("ward_stone_shattered")
    return ward_stone("broken")


@prop("Elder")
def ward_stone_hero():
    """The M6 ward stone, mended: larger, intact, on a ring dais."""
    return ward_stone("intact", 1.5) + ring_flat(1.6, 0.2, 0.12, ELDER_STONE, segments=24) + ring_flat(1.6, 0.05, 0.13, WARD_LIGHT, segments=24, material=WARD)


@prop("Elder")
def ward_stone_hero_broken():
    """The M6 ward stone where the final fight happens: broken, with violet frost across its dais."""
    seeded("ward_stone_hero_broken")
    return ward_stone("broken", 1.5) + ring_flat(1.6, 0.2, 0.12, ELDER_STONE, segments=24) + ring_flat(1.2, 0.3, 0.02, PRISONER_VIOLET, segments=16, material=RUNE)


def round_door(open_crack=False):
    parts = ring_upright(2.25, 0.5, 1.0, ELDER_STONE, segments=28, z=2.3)
    face = cylinder(2.0, 0.4, ELDER_STONE, segments=28, gradient=0.15, noise=0.02, base=False).rotate(90, "X").move(0, 0, 2.3)
    if open_crack:
        parts.append(face.rotate(-28).move(0.9, 0.9, 0))
        parts.append(box(0.3, 0.6, 4.2, PRISONER_VIOLET, material=RUNE, gradient=0).move(-1.55, 0.1, 0.2))
        parts += [p.rotate(-28).move(0.9, 0.9, 0) for p in closed_ring(1.1, -0.22, 2.3, thickness=0.12, material=RUNE, color=PRISONER_VIOLET)]
    else:
        parts.append(face)
        parts += closed_ring(1.1, -0.22, 2.3, thickness=0.12)
    return parts


@prop("Elder")
def elder_sealed_door():
    """A round one-piece stone door carved with the closed ring, sealed."""
    return round_door()


@prop("Elder")
def elder_door_open():
    """The round door cracked open and pushed aside, violet frost where something went through."""
    return round_door(open_crack=True)


@prop("Elder")
def warden_alcove():
    """A tall narrow niche holding a smooth eyeless mask on a stand. Never shows what is behind a mask."""
    parts = [box(1.6, 0.9, 4.2, ELDER_STONE).move(0, 0.45, 0), box(0.25, 0.9, 4.2, ELDER_STONE).move(-0.85, 0, 0),
             box(0.25, 0.9, 4.2, ELDER_STONE).move(0.85, 0, 0)]
    parts += ring_upright(0.8, 0.2, 0.9, ELDER_STONE, segments=14, z=4.2)
    parts.append(cylinder(0.05, 1.7, ELDER_ALLOY, segments=6).move(0, -0.15, 0))
    parts.append(sphere(0.24, ELDER_ALLOY, subdivisions=2, squash=1.3).scale(1, 0.45, 1).move(0, -0.2, 1.95))
    parts += closed_ring(0.18, -0.5, 3.3)
    return parts


@prop("Elder")
def dark_well():
    """A round shaft of still black water with a smooth stone lip; it reflects the ward-light."""
    parts = ring_flat(1.4, 0.35, 0.45, ELDER_STONE, segments=24)
    parts.append(cylinder(1.25, 0.3, "05080a", segments=24, gradient=0, noise=0))
    parts += ring_flat(1.4, 0.04, 0.46, WARD_LIGHT, segments=24, material=WARD)
    return parts


@prop("Elder")
def breach_edge():
    """Where the blast broke through: jagged mine rock meeting perfectly smooth Elder stone, rubble spilling in."""
    seeded("breach_edge")
    parts = [box(2.0, 1.2, 4.2, ELDER_STONE, gradient=0.2, noise=0.02).move(1.0, 0, 0)]
    for i in range(7):
        z = 0.3 + i * 0.6
        parts.append(lump(0.55 + k.jitter(0.15), ROCK_DARK, roughness=0.45).move(-0.3 + k.jitter(0.25), k.jitter(0.3), z))
    parts += rubble(0.3, 6, 1.4)
    parts.append(box(0.05, 1.22, 4.0, ELDER_SHEEN).move(0.02, 0, 0.1))
    return parts


# ======================================================================================== Story props

@prop("Story")
def sealed_order():
    """Lady Thorne's order: a rolled letter tied with a ribbon and her green wax seal (three thorns)."""
    return [cylinder(0.04, 0.32, PAPER, segments=8).rotate(90, "Y").move(0, 0, 0.04), box(0.03, 0.09, 0.09, THORNE_GREEN_WAX).move(0, -0.04, 0.04),
            box(0.02, 0.085, 0.02, CLOTH_RED).move(0.06, 0, 0.04)]


@prop("Story")
def strongbox():
    parts = [box(0.7, 0.45, 0.4, TIMBER), box(0.72, 0.47, 0.12, TIMBER_LIGHT).move(0, 0, 0.4)]
    for x in (-0.25, 0.25):
        parts.append(box(0.06, 0.49, 0.54, IRON).move(x, 0, 0))
    parts.append(box(0.12, 0.04, 0.14, IRON).move(0, -0.25, 0.32))
    return parts


@prop("Story")
def ledger():
    return [box(0.3, 0.4, 0.07, LEATHER), box(0.27, 0.38, 0.05, PAPER).move(0.02, 0, 0.01)]


@prop("Story")
def letters():
    parts = []
    for i in range(4):
        parts.append(box(0.22, 0.3, 0.01, PAPER).rotate(12 * i - 18).move(i * 0.03, i * 0.02, i * 0.012))
    parts.append(box(0.04, 0.04, 0.015, WAX).move(0.08, 0.04, 0.05))
    return parts


@prop("Story")
def silver_chest():
    """A chest of Blackwood silver, lid open, coins heaped inside."""
    parts = [box(1.0, 0.6, 0.5, TIMBER), box(1.04, 0.64, 0.06, IRON).move(0, 0, 0.44)]
    parts.append(box(1.0, 0.08, 0.5, TIMBER_LIGHT).rotate(-70, "X").move(0, 0.42, 0.5))
    parts.append(lump(0.42, SILVER, roughness=0.15, squash=0.35).move(0, 0, 0.38))
    for i in range(5):
        parts.append(cylinder(0.04, 0.01, SILVER, segments=8).move(0.6 + i * 0.07, -0.2 + k.jitter(0.15), 0))
    return parts


@prop("Story")
def banner_badge():
    """A Hollow Banner badge: a tin shield with an empty ring stamped on it."""
    return [cylinder(0.06, 0.012, "8a8a8f", segments=6), cylinder(0.035, 0.016, COAL, segments=12).move(0, 0, 0.002)]


@prop("Story")
def chapel_cot():
    return [box(0.8, 2.0, 0.08, TIMBER).move(0, 0, 0.4)] + \
           [box(0.08, 0.08, 0.44, TIMBER).move(x, y, 0) for x in (-0.36, 0.36) for y in (-0.9, 0.9)] + \
           [box(0.74, 1.9, 0.12, CANVAS).move(0, 0, 0.48), box(0.6, 0.3, 0.1, PAPER).move(0, 0.75, 0.6)]


@prop("Story")
def candle_cluster():
    parts = [cylinder(0.18, 0.04, IRON, segments=10)]
    for i, (x, y, h) in enumerate(((0, 0, 0.3), (0.08, 0.06, 0.2), (-0.07, 0.05, 0.24), (0.02, -0.08, 0.16))):
        parts.append(cylinder(0.03, h, PAPER_WARM_WAX, segments=6).move(x, y, 0.04))
        parts.append(cone(0.015, 0.05, CANDLE, segments=5, material=GLOW, gradient=0).move(x, y, 0.04 + h))
    return parts


PAPER_WARM_WAX = "e6dcc0"


@prop("Story")
def tithe_barn():
    """The tithe barn's shell: long stone walls, big doors in the gable end, a steep thatched roof (16 x 8 m)."""
    parts = [box(16, 0.5, 4.0, STONE).move(0, -3.75, 0), box(16, 0.5, 4.0, STONE).move(0, 3.75, 0),
             box(0.5, 8, 4.0, STONE).move(7.75, 0, 0), box(0.5, 2.6, 4.0, STONE).move(-7.75, -2.7, 0),
             box(0.5, 2.6, 4.0, STONE).move(-7.75, 2.7, 0), box(0.2, 2.8, 3.4, TIMBER).move(-7.9, 0, 0)]
    parts.append(wedge(16.6, 8.8, 4.0, THATCH).move(0, 0, 4.0))
    for x in (-8.0, 8.0):
        parts.append(wedge(0.5, 8.0, 3.6, STONE).move(x * 0.97, 0, 4.0))
    return parts


def stall(awning_color, goods):
    parts = [box(2.4, 1.2, 0.9, TIMBER_LIGHT)]
    for x in (-1.1, 1.1):
        for y in (-0.55, 0.55):
            parts.append(box(0.1, 0.1, 2.3, TIMBER).move(x, y, 0))
    parts.append(box(2.7, 1.6, 0.06, awning_color).rotate(-10, "X").move(0, -0.1, 2.3))
    parts += goods
    return parts


@prop("Story")
def market_stall_produce():
    goods = [lump(0.22, "8a5a2a", roughness=0.1, squash=0.6).move(x, 0, 0.9) for x in (-0.7, 0, 0.7)]
    goods += [sphere(0.07, c).move(x + k.jitter(0.1), k.jitter(0.1), 1.05) for x in (-0.7, 0, 0.7) for c in ("a33b2a", "b8862a", "6f8a35")]
    return stall(CLOTH_RED, goods)


@prop("Story")
def market_stall_cloth():
    goods = [box(0.5, 0.4, 0.15, c).move(-0.8 + i * 0.55, 0, 0.9) for i, c in enumerate((CLOTH_BLUE, CLOTH_GREEN, CANVAS, CLOTH_RED))]
    return stall(CLOTH_BLUE, goods)


@prop("Story")
def market_stall_tools():
    goods = [p.move(-0.6, 0, 0.9) for p in pickaxe()] + [box(0.4, 0.3, 0.3, IRON).move(0.6, 0, 0.9)]
    return stall(CANVAS_DARK, goods)


# ======================================================================================== Town kit (modular)

FLOOR_H = 3.0


def timber_frame(width, height, plaster, timber=TIMBER, braces=True):
    """A plastered wall panel in a timber frame (its face toward -Y, 0.3 m thick)."""
    parts = [box(width, 0.24, height, plaster)]
    for x in (-width / 2 + 0.1, width / 2 - 0.1):
        parts.append(box(0.2, 0.3, height, timber).move(x, 0, 0))
    parts += [box(width, 0.3, 0.2, timber), box(width, 0.3, 0.2, timber).move(0, 0, height - 0.2)]
    parts.append(box(width, 0.3, 0.14, timber).move(0, 0, height * 0.55))
    if braces and width >= 2.5:
        length = math.hypot(width / 2 - 0.3, height * 0.5)
        angle = math.degrees(math.atan2(height * 0.5, width / 2 - 0.3))
        parts.append(box(length, 0.28, 0.14, timber).rotate(angle, "Y").move(-width / 4, 0, height * 0.25 + 0.15))
        parts.append(box(length, 0.28, 0.14, timber).rotate(-angle, "Y").move(width / 4, 0, height * 0.25 + 0.15))
    return parts


def window(z, x=0.0, lit=True):
    """A small window with open shutters; the pane glows (lit from inside)."""
    return [box(0.8, 0.34, 1.0, TIMBER).move(x, 0, z), box(0.6, 0.36, 0.8, WINDOW if lit else "2a2a2e", material=GLOW if lit else k.PAINT, gradient=0).move(x, 0, z + 0.1),
            box(0.35, 0.06, 0.85, TIMBER_LIGHT).rotate(-70).move(x - 0.62, -0.25, z + 0.08),
            box(0.35, 0.06, 0.85, TIMBER_LIGHT).rotate(70).move(x + 0.62, -0.25, z + 0.08),
            box(1.0, 0.45, 0.08, TIMBER).move(x, -0.05, z - 0.04)]


def door(x=0.0):
    return [box(1.3, 0.34, 2.4, TIMBER).move(x, 0, 0), box(1.0, 0.36, 2.2, TIMBER_LIGHT).move(x, 0, 0),
            box(0.06, 0.4, 0.06, IRON).move(x + 0.35, 0, 1.1)]


@prop("Town")
def wall_timber_frame():
    """A 4 m by 3 m timber-framed plaster wall."""
    return timber_frame(4.0, FLOOR_H, PLASTER)


@prop("Town")
def wall_timber_window():
    return timber_frame(4.0, FLOOR_H, PLASTER, braces=False) + window(1.0)


@prop("Town")
def wall_timber_door():
    return timber_frame(4.0, FLOOR_H, PLASTER, braces=False) + door()


@prop("Town")
def wall_plaster_panel():
    return [box(4.0, 0.3, FLOOR_H, PLASTER_WARM), box(4.0, 0.34, 0.25, STONE_DARK)]


@prop("Town")
def wall_stone():
    seeded("wall_stone")
    parts = [box(4.0, 0.5, FLOOR_H, STONE)]
    for i in range(10):
        parts.append(box(0.5 + k.jitter(0.15), 0.52, 0.3, STONE_DARK if i % 2 else STONE).move(k.jitter(1.7), 0, 0.3 + (i % 5) * 0.55))
    return parts


@prop("Town")
def roof_thatch():
    """A 4 m length of thatched gable roof for a 6 m deep house, with a heavy eave."""
    return [wedge(4.0, 7.0, 3.0, THATCH, gradient=0.35), box(4.0, 7.0, 0.2, THATCH).move(0, 0, -0.05)]


@prop("Town")
def roof_shingle():
    seeded("roof_shingle")
    parts = [wedge(4.0, 7.0, 2.6, SHINGLE, gradient=0.3)]
    parts.append(box(4.1, 0.3, 0.25, TIMBER).move(0, 0, 2.55))
    return parts


@prop("Town")
def chimney():
    return [box(0.9, 0.9, 4.5, STONE), box(1.05, 1.05, 0.2, STONE_DARK).move(0, 0, 4.4), box(0.5, 0.5, 0.1, COAL).move(0, 0, 4.6)]


@prop("Town")
def porch():
    """A 4 m roofed porch on posts, for a door or a tavern front."""
    parts = [box(4.0, 2.0, 0.2, TIMBER_LIGHT)]
    for x in (-1.85, 1.85):
        parts.append(box(0.16, 0.16, 2.6, TIMBER).move(x, -0.9, 0.2))
    parts.append(box(4.2, 2.3, 0.1, SHINGLE).rotate(-12, "X").move(0, 0, 2.85))
    return parts


# ---- Whole buildings, put together from the pieces above ----

def house(length, depth, floors=1, plaster=PLASTER, roof="thatch", windows=2, door_at=0.0, chimney_at=None, stone_base=False, lit=True):
    """A rectangular house: timber-frame walls (stone ground floor if asked), a gable roof along X, front at -Y."""
    parts = []
    height = floors * FLOOR_H
    for side in (-1, 1):
        wall_color = STONE if stone_base else plaster
        parts += [p.move(0, side * depth / 2, 0) for p in timber_frame(length, height, wall_color if floors == 1 else plaster, braces=side > 0)]
        parts += [p.rotate(90).move(side * length / 2, 0, 0) for p in timber_frame(depth, height, plaster)]
    if stone_base:
        parts.append(box(length + 0.1, depth + 0.1, 1.0, STONE))
    parts += [p.move(door_at, -depth / 2 - 0.05, 0) for p in door()]
    spacing = length / (windows + 1)
    for floor in range(floors):
        for i in range(windows):
            x = -length / 2 + spacing * (i + 1)
            if floor == 0 and abs(x - door_at) < 1.2:
                continue
            parts += [p.move(0, -depth / 2 - 0.05, 0) for p in window(floor * FLOOR_H + 1.0, x, lit)]
            parts += [p.rotate(180).move(0, depth / 2 + 0.05, 0) for p in window(floor * FLOOR_H + 1.0, -x, lit and i == 0)]
    roof_color, rise = (THATCH, depth * 0.5) if roof == "thatch" else (SHINGLE, depth * 0.42)
    parts.append(wedge(length + 0.8, depth + 1.2, rise, roof_color, gradient=0.35).move(0, 0, height))
    for side in (-1, 1):
        parts.append(wedge(0.3, depth, rise * 0.92, plaster).move(side * (length / 2 - 0.15), 0, height))
    if chimney_at is not None:
        parts += [p.move(chimney_at, depth * 0.15, height - 1.0) for p in chimney()]
    return parts


@prop("Town")
def house_small_a():
    return house(6, 5, plaster=PLASTER, roof="thatch", windows=2, door_at=-1.0, chimney_at=2.0)


@prop("Town")
def house_small_b():
    return house(5, 5, plaster=PLASTER_GREY, roof="shingle", windows=1, door_at=1.0, chimney_at=-1.5)


@prop("Town")
def house_long():
    return house(10, 6, floors=2, plaster=PLASTER_WARM, roof="shingle", windows=3, door_at=0.0, chimney_at=3.5)


@prop("Town")
def thorne_manor():
    """Lady Thorne's modest fortified house: a stone two-storey hall with a round tower and a walled forecourt."""
    parts = house(14, 9, floors=2, plaster=PLASTER_GREY, roof="shingle", windows=4, door_at=0.0, chimney_at=-4.5, stone_base=True)
    parts += [cylinder(2.2, 9.0, STONE, segments=12).move(8.0, 3.0, 0), cone(2.6, 3.5, SLATE, segments=12).move(8.0, 3.0, 9.0)]
    for i in range(10):
        parts.append(box(0.6, 0.6, 0.6, STONE_DARK).move(2.25, 0, 8.7).rotate(i * 36).move(8.0, 3.0, 0))
    parts += [p.move(0, -4.55, 0) for p in porch()]
    parts.append(box(0.15, 0.15, 3.5, TIMBER).move(-6, -5.2, 0))
    parts.append(box(1.0, 0.05, 1.4, CLOTH_GREEN).move(-5.45, -5.2, 2.2))
    return parts


@prop("Town")
def chapel_st_wendel():
    """The miners' chapel: a stone nave with a bell tower at the far end and a carved pick over the door."""
    parts = []
    length, depth, height = 11, 6, 5.0
    for side in (-1, 1):
        parts.append(box(length, 0.6, height, STONE).move(0, side * depth / 2, 0))
        parts.append(box(0.6, depth, height, STONE).move(side * length / 2, 0, 0))
    for x in (-2.5, 0.5, 3.5):
        parts.append(box(0.5, 0.7, 2.0, WINDOW, material=GLOW, gradient=0).move(x, -depth / 2, 1.6))
        parts.append(cone(0.36, 0.6, STONE_DARK, segments=4).rotate(45).move(x, -depth / 2, 3.55))
    parts.append(wedge(length + 0.8, depth + 1.0, 3.2, SLATE).move(0, 0, height))
    for side in (-1, 1):
        parts.append(wedge(0.6, depth, 3.0, STONE).move(side * length / 2, 0, height))
    # The door is in the west gable end (-X).
    parts.append(box(0.65, 1.6, 2.8, TIMBER).move(-length / 2 - 0.05, 0, 0))
    parts.append(box(0.1, 1.2, 0.2, IRON).rotate(35, "X").move(-length / 2 - 0.4, 0, 3.4))
    # The bell tower over the east end, with the bell in an open belfry.
    tx = length / 2 - 1.2
    parts.append(box(2.6, 2.6, 8.0, STONE).move(tx, 0, 0))
    for x in (-1.1, 1.1):
        for y in (-1.1, 1.1):
            parts.append(box(0.4, 0.4, 2.2, STONE_DARK).move(tx + x, y, 8.0))
    parts.append(cylinder(0.5, 0.8, GOLD, segments=10, radius_top=0.2).move(tx, 0, 8.6))
    parts.append(cone(2.1, 3.4, SLATE, segments=4).rotate(45).move(tx, 0, 10.2))
    parts.append(box(0.08, 0.08, 1.2, IRON).move(tx, 0, 13.4))
    parts.append(box(0.6, 0.08, 0.08, IRON).move(tx, 0, 14.2))
    return parts


@prop("Town")
def mill():
    """The mill: a stone and timber house on the race, with a hub for its wheel on the -Y side."""
    parts = house(7, 6, floors=2, plaster=PLASTER, roof="thatch", windows=1, door_at=2.0, stone_base=True)
    parts.append(box(1.0, 1.0, 1.0, TIMBER).move(-1.5, -3.4, 2.5))
    return parts


@prop("Town")
def mill_wheel():
    """The wheel (turns about its local X axis in Unity): 5 m across, 16 paddles."""
    parts = [cylinder(0.35, 1.2, TIMBER, segments=10).rotate(90, "Y")]
    for ring in (-0.45, 0.45):
        parts.append(cylinder(2.4, 0.12, TIMBER_LIGHT, segments=16, radius_top=2.4).rotate(90, "Y").move(ring, 0, 0))
        parts.append(cylinder(2.25, 0.14, TIMBER, segments=16, radius_top=2.25).rotate(90, "Y").move(ring, 0, 0))
    for i in range(16):
        parts.append(box(1.1, 0.08, 0.6, TIMBER_LIGHT).move(0, 0, 2.3).rotate(i * 22.5, "X"))
    for i in range(6):
        parts.append(box(0.1, 0.1, 4.6, TIMBER, base=False).rotate(i * 30, "X"))
    return [p.move(0, 0, 2.5) for p in parts]


@prop("Town")
def lucky_strike():
    """The Lucky Strike: a two-storey tavern whose taproom opens to the street (-Y) under a deep porch."""
    length, depth = 10, 8
    parts = []
    parts += [p.move(0, depth / 2, 0) for p in timber_frame(length, 6.0, PLASTER_WARM)]
    for side in (-1, 1):
        parts += [p.rotate(90).move(side * length / 2, 0, 0) for p in timber_frame(depth, 6.0, PLASTER_WARM)]
    parts += [p.move(0, -depth / 2, 3.0) for p in timber_frame(length, 3.0, PLASTER_WARM)]
    for x in (-3, 0, 3):
        parts += [p.move(0, -depth / 2 - 0.05, 0) for p in window(4.0, x)]
    for x in (-4.6, -1.6, 1.6, 4.6):
        parts.append(box(0.3, 0.3, 3.0, TIMBER).move(x, -depth / 2, 0))
    parts.append(wedge(length + 0.8, depth + 1.2, 3.6, SHINGLE).move(0, 0, 6.0))
    for side in (-1, 1):
        parts.append(wedge(0.3, depth, 3.3, PLASTER_WARM).move(side * (length / 2 - 0.15), 0, 6.0))
    parts += [p.move(3.0, 2.0, 5.0) for p in chimney()]
    parts.append(box(6.0, 0.15, 0.9, TIMBER).move(0, 3.4, 0))  # the bar
    parts.append(box(6.4, 0.6, 0.08, TIMBER_LIGHT).move(0, 3.1, 1.0))
    parts += [p.move(-3.5 + i * 2.3, 3.8, 1.2) for i in range(3) for p in barrel()]
    # Hanging sign: a gold pick on a board.
    parts.append(box(1.4, 0.08, 0.06, TIMBER).move(-length / 2 - 0.6, -depth / 2, 3.3))
    parts.append(box(1.0, 0.06, 0.7, CLOTH_GREEN).move(-length / 2 - 0.8, -depth / 2, 2.5))
    parts.append(box(0.6, 0.07, 0.1, GOLD).rotate(35, "Y").move(-length / 2 - 0.8, -depth / 2 - 0.02, 2.85))
    return parts


@prop("Town")
def assay_house():
    """A squat stone house with barred windows and a scale over the door."""
    parts = house(6, 6, plaster=STONE, roof="shingle", windows=1, door_at=0.0, stone_base=True, lit=False)
    parts.append(box(0.08, 0.08, 0.6, IRON).move(0, -3.4, 2.9))
    parts.append(box(1.0, 0.06, 0.05, IRON).move(0, -3.4, 3.2))
    parts += [cone(0.2, 0.12, GOLD, segments=6).rotate(180, "Y").move(x, -3.4, 3.0) for x in (-0.45, 0.45)]
    return parts


@prop("Town")
def counting_house():
    """House Fennimore's counting-house: smooth plaster, three storeys, a shingle roof and a blue banner."""
    parts = house(9, 7, floors=2, plaster=PLASTER_WARM, roof="shingle", windows=3, door_at=0.0, chimney_at=-3.0, stone_base=True)
    parts += [p.move(0, -3.55 - 1.0, 0) for p in porch()]
    parts.append(box(1.2, 0.05, 2.0, CLOTH_BLUE).move(3.0, -3.7, 3.3))
    parts.append(box(0.8, 0.06, 0.2, GOLD).move(3.0, -3.73, 3.9))
    return parts


@prop("Town")
def guildhall():
    """The Deepdelve Compact's guildhall: a broad stone hall, a crossed-picks shield over the door."""
    parts = house(11, 8, floors=2, plaster=PLASTER_GREY, roof="shingle", windows=4, door_at=0.0, chimney_at=4.0, stone_base=True)
    parts.append(cylinder(0.7, 0.12, STONE_DARK, segments=6).rotate(90, "X").move(0, -4.2, 3.6))
    for angle in (35, -35):
        parts.append(box(1.1, 0.06, 0.1, IRON).rotate(angle, "Y").move(0, -4.3, 3.6))
    parts += [p.move(0, -4.0 - 1.0, 0) for p in porch()]
    return parts


# ======================================================================================== Boomtown

@prop("Boomtown")
def tent_canvas():
    parts = [wedge(3.0, 2.6, 2.0, CANVAS, gradient=0.3)]
    parts.append(box(0.08, 0.08, 2.1, TIMBER).move(-1.45, 0, 0))
    parts.append(box(0.08, 0.08, 2.1, TIMBER).move(1.45, 0, 0))
    parts.append(box(0.05, 1.0, 1.8, CANVAS_DARK).rotate(-25).move(-1.55, -0.6, 0))
    return parts


@prop("Boomtown")
def tent_large():
    """A big wall tent (a store or a mess tent): walls under a pitched canvas roof."""
    return [box(5.0, 3.6, 1.6, CANVAS), wedge(5.3, 4.0, 1.4, CANVAS_DARK).move(0, 0, 1.6),
            box(1.2, 0.05, 1.5, "3d362b").move(0, -1.82, 0)] + [box(0.1, 0.1, 3.1, TIMBER).move(x, 0, 0) for x in (-2.55, 2.55)]


def shack(length, depth, color, lean=False):
    parts = []
    for side in (-1, 1):
        parts.append(box(length, 0.15, 2.4, color).move(0, side * depth / 2, 0))
        parts.append(box(0.15, depth, 2.4, color).move(side * length / 2, 0, 0))
    for i in range(int(length / 0.3)):
        parts.append(box(0.04, 0.17, 2.4, TIMBER).move(-length / 2 + 0.15 + i * 0.3, -depth / 2, 0))
    parts.append(box(0.9, 0.2, 2.0, "3a2f25").move(length * 0.2, -depth / 2, 0))
    parts.append(box(length + 0.5, depth + 0.6, 0.12, SHINGLE if not lean else CANVAS_DARK).rotate(-8, "X").move(0, 0, 2.55))
    parts.append(box(0.5, 0.18, 0.45, WINDOW, material=GLOW, gradient=0).move(-length * 0.25, -depth / 2, 1.3))
    return parts


@prop("Boomtown")
def shack_a():
    return shack(4.0, 3.2, TIMBER_GREY)


@prop("Boomtown")
def shack_b():
    return shack(3.4, 3.0, TIMBER_LIGHT, lean=True)


@prop("Boomtown")
def lean_to():
    return [box(0.12, 0.12, 2.2, TIMBER).move(x, -1.0, 0) for x in (-1.4, 1.4)] + \
           [box(3.2, 2.4, 0.08, CANVAS_DARK).rotate(-28, "X").move(0, 0, 1.6)] + \
           [p.move(0.8, 0.6, 0) for p in firewood_stack()]


@prop("Boomtown")
def signboard():
    """A boomtown sign on two posts (the board is blank: text is added in Unity if needed)."""
    return [box(0.12, 0.12, 2.2, TIMBER).move(-0.9, 0, 0), box(0.12, 0.12, 2.2, TIMBER).move(0.9, 0, 0),
            box(2.2, 0.08, 0.7, TIMBER_LIGHT).move(0, -0.05, 1.3), box(1.6, 0.09, 0.08, "e0d2a4").move(0, -0.06, 1.7)]


@prop("Boomtown")
def hitching_rail():
    return [box(0.14, 0.14, 1.1, TIMBER).move(x, 0, 0) for x in (-1.3, 0, 1.3)] + [box(2.9, 0.12, 0.12, TIMBER_LIGHT).move(0, 0, 1.0)]


@prop("Boomtown")
def headframe():
    """The mine-gate headframe: a tall timber A-frame over the shaft with a sheave wheel at the top (6 x 4 x 9 m)."""
    parts = []
    for x in (-2.2, 2.2):
        parts.append(box(0.35, 0.35, 8.5, TIMBER).rotate(10 if x < 0 else -10, "Y").move(x, -1.4, 0))
        parts.append(box(0.35, 0.35, 8.5, TIMBER).rotate(10 if x < 0 else -10, "Y").move(x, 1.4, 0))
    for z in (2.5, 5.0, 7.6):
        shrink = z * 0.17
        parts.append(box(4.7 - shrink, 0.25, 0.25, TIMBER_LIGHT).move(0, -1.4, z))
        parts.append(box(4.7 - shrink, 0.25, 0.25, TIMBER_LIGHT).move(0, 1.4, z))
        parts.append(box(0.25, 3.0, 0.25, TIMBER_LIGHT).move(0, 0, z))
    parts.append(cylinder(1.1, 0.25, IRON, segments=14, radius_top=1.1).rotate(90, "X").move(0, 0, 8.6))
    parts.append(cylinder(0.025, 8.2, ROPE, segments=4).move(0, -0.1, 0.4))
    parts.append(box(2.8, 0.12, 0.8, TIMBER).move(0, -1.6, 5.8))
    return parts


# ======================================================================================== Dressing

@prop("Dressing")
def fence_section():
    """3 m of split-rail fence."""
    return [box(0.14, 0.14, 1.2, TIMBER).move(x, 0, 0) for x in (-1.4, 1.4)] + \
           [box(3.1, 0.08, 0.12, TIMBER_LIGHT).move(0, 0, z).rotate(k.jitter(2)) for z in (0.45, 0.95)]


@prop("Dressing")
def stone_wall_section():
    seeded("stone_wall_section")
    parts = [box(3.0, 0.6, 1.0, STONE)]
    for i in range(8):
        parts.append(lump(0.22, STONE_DARK if i % 2 else STONE, roughness=0.2).move(-1.3 + i * 0.37, k.jitter(0.1), 0.85))
    return parts


@prop("Dressing")
def cart():
    """A two-wheeled handcart."""
    parts = [box(1.6, 1.1, 0.4, TIMBER_LIGHT).move(0, 0, 0.55), box(1.7, 0.08, 0.3, TIMBER).move(0, -0.55, 0.85),
             box(1.7, 0.08, 0.3, TIMBER).move(0, 0.55, 0.85)]
    for y in (-0.65, 0.65):
        parts.append(cylinder(0.5, 0.08, TIMBER, segments=12).rotate(90, "X").move(0, y, 0.5))
    for y in (-0.35, 0.35):
        parts.append(box(1.6, 0.08, 0.08, TIMBER).move(1.5, y, 0.6))
    return parts


@prop("Dressing")
def wagon():
    """A four-wheeled freight wagon with a canvas cover."""
    parts = [box(3.4, 1.6, 0.5, TIMBER_LIGHT).move(0, 0, 0.75)]
    for x in (-1.2, 1.2):
        for y in (-0.9, 0.9):
            parts.append(cylinder(0.55, 0.1, TIMBER, segments=12).rotate(90, "X").move(x, y, 0.55))
    for i in range(4):
        parts.append(box(0.08, 1.7, 0.08, TIMBER).move(-1.5 + i, 0, 2.2))
    parts.append(wedge(3.4, 1.8, 0.4, CANVAS).move(0, 0, 2.1))
    parts.append(box(3.4, 1.82, 0.9, CANVAS).move(0, 0, 1.25))
    parts.append(box(2.0, 0.1, 0.1, TIMBER).move(2.6, 0, 0.75))
    return parts


@prop("Dressing")
def sacks():
    return [lump(0.3, CANVAS, roughness=0.08, squash=1.1).scale(1, 0.8, 1.2).move(x, y, 0) for x, y in ((0, 0), (0.45, 0.2), (0.2, -0.4))]


@prop("Dressing")
def sack_pile():
    return sacks() + [p.move(0.2, 0, 0.55) for p in sacks()[:2]] + [p.move(-0.6, 0.4, 0) for p in sacks()]


@prop("Dressing")
def firewood_stack():
    parts = []
    for row in range(3):
        for i in range(5 - row):
            parts.append(cylinder(0.1, 1.0, BARK, segments=6).rotate(90, "X").move(-0.42 + i * 0.21 + row * 0.1, 0, 0.1 + row * 0.18))
    return parts


@prop("Dressing")
def tools_rack():
    parts = [box(0.1, 0.1, 1.6, TIMBER).move(x, 0, 0) for x in (-0.8, 0.8)] + [box(1.8, 0.1, 0.1, TIMBER).move(0, 0, 1.4)]
    parts += [box(0.04, 0.04, 1.3, TIMBER_LIGHT).rotate(8, "Y").move(x, 0.08, 0.1) for x in (-0.5, -0.1, 0.3)]
    parts += [box(0.3, 0.05, 0.4, IRON).move(0.3, 0.08, 0.05), box(0.5, 0.05, 0.06, IRON).move(-0.5, 0.08, 1.35)]
    return parts


@prop("Dressing")
def market_goods():
    """Baskets and crates of produce for a stall front."""
    parts = []
    for i, c in enumerate(("a33b2a", "b8862a", "6f8a35")):
        parts.append(cylinder(0.3, 0.3, "8a6a3a", segments=10, radius_top=0.36).move(i * 0.75, 0, 0))
        parts += [sphere(0.08, c).move(i * 0.75 + k.jitter(0.15), k.jitter(0.15), 0.32) for _ in range(4)]
    parts += [p.move(0.75, 0.75, 0) for p in crate_small()]
    return parts


@prop("Dressing")
def well():
    parts = plank_ring(0.9, 0.9, STONE, planks=14, thickness=0.3)
    parts += [box(0.14, 0.14, 2.3, TIMBER).move(x, 0, 0) for x in (-0.9, 0.9)]
    parts.append(box(2.0, 0.14, 0.14, TIMBER).move(0, 0, 2.2))
    parts.append(wedge(2.4, 1.8, 0.7, SHINGLE).move(0, 0, 2.3))
    parts.append(cylinder(0.2, 0.25, TIMBER_LIGHT, segments=8).move(0.2, 0.1, 1.3))
    return parts


@prop("Dressing")
def trough():
    return [box(2.0, 0.6, 0.55, TIMBER), box(1.8, 0.45, 0.06, "2b4a5a", gradient=0).move(0, 0, 0.47)]


@prop("Dressing")
def laundry_line():
    parts = [box(0.1, 0.1, 2.2, TIMBER).move(x, 0, 0) for x in (-2.5, 2.5)]
    parts.append(box(5.0, 0.02, 0.02, ROPE).move(0, 0, 2.05))
    for i, c in enumerate((PAPER, CLOTH_BLUE, CANVAS, CLOTH_RED, PAPER)):
        parts.append(box(0.6, 0.03, 0.8 - (i % 2) * 0.2, c).move(-1.8 + i * 0.85, 0, 1.25 + (i % 2) * 0.2))
    return parts


@prop("Dressing")
def banner_pole():
    return [cylinder(0.06, 4.0, TIMBER, segments=6), box(1.0, 0.06, 0.06, TIMBER).move(0.5, 0, 3.8),
            box(0.9, 0.03, 1.8, CLOTH_GREEN).move(0.5, 0, 1.95), wedge(0.9, 0.04, 0.4, CLOTH_GREEN).rotate(180, "X").move(0.5, 0, 1.97)]


@prop("Dressing")
def bench():
    return [box(1.6, 0.4, 0.08, TIMBER_LIGHT).move(0, 0, 0.42)] + [box(0.1, 0.36, 0.42, TIMBER).move(x, 0, 0) for x in (-0.65, 0.65)]


@prop("Dressing")
def table():
    return [box(1.6, 0.9, 0.08, TIMBER_LIGHT).move(0, 0, 0.75)] + [box(0.1, 0.1, 0.75, TIMBER).move(x, y, 0) for x in (-0.7, 0.7) for y in (-0.35, 0.35)]


# ======================================================================================== Nature

def rock(name, radius, squash):
    seeded(name)
    return [lump(radius, ROCK, roughness=0.28, squash=squash), lump(radius * 0.5, ROCK_DARK, roughness=0.3).move(radius * 0.6, radius * 0.2, 0)]


@prop("Nature")
def rock_a():
    return rock("rock_a", 0.45, 0.6)


@prop("Nature")
def rock_b():
    return rock("rock_b", 0.7, 0.5)


@prop("Nature")
def rock_c():
    return rock("rock_c", 0.35, 0.9)


@prop("Nature")
def boulder():
    seeded("boulder")
    return [lump(1.4, ROCK, roughness=0.22, squash=0.75), lump(0.6, ROCK_DARK, roughness=0.3).move(1.2, -0.4, 0)]


@prop("Nature")
def stump():
    return [cylinder(0.4, 0.5, BARK, segments=8, radius_top=0.32), cylinder(0.3, 0.02, "a08060", segments=8).move(0, 0, 0.5)] + \
           [box(0.5, 0.12, 0.12, BARK).rotate(a).move(0.35, 0, 0.04).rotate(a) for a in (0, 120, 240)]


@prop("Nature")
def log():
    return [cylinder(0.3, 3.0, BARK, segments=8).rotate(90, "Y").move(0, 0, 0.28), cylinder(0.22, 0.02, "a08060", segments=8).rotate(90, "Y").move(1.51, 0, 0.28)]


def bush(name, radius, color):
    seeded(name)
    return [sphere(radius * (0.6 + 0.4 * abs(k.jitter(1))), color if i % 2 else LEAF_DARK, subdivisions=1, squash=0.75).move(k.jitter(radius), k.jitter(radius), radius * 0.6)
            for i in range(5)]


@prop("Nature")
def bush_a():
    return bush("bush_a", 0.6, LEAF)


@prop("Nature")
def bush_b():
    return bush("bush_b", 0.9, LEAF_LIGHT)


def tree(name, height, crown, color, clumps=7):
    """A stylized tree: a tapered trunk with two branches and a crown of leaf clumps (low-poly blobs)."""
    seeded(name)
    parts = [cylinder(0.28, height, BARK, segments=7, radius_top=0.12)]
    for angle in (30, 200):
        parts.append(cylinder(0.08, height * 0.4, BARK, segments=5, radius_top=0.04).rotate(40, "Y").rotate(angle).move(0, 0, height * 0.55))
    for i in range(clumps):
        a = i * 2.4
        r = crown * (0.35 + 0.35 * (i % 3) / 2)
        parts.append(sphere(crown * (0.45 + 0.2 * abs(k.jitter(1))), color if i % 2 else LEAF_DARK, subdivisions=1, squash=0.8)
                     .move(math.cos(a) * r, math.sin(a) * r, height + crown * (0.1 + 0.35 * (i % 2))))
    return parts


@prop("Nature")
def tree_a():
    return tree("tree_a", 4.0, 2.0, LEAF)


@prop("Nature")
def tree_b():
    return tree("tree_b", 5.5, 2.6, LEAF_LIGHT, clumps=9)


@prop("Nature")
def tree_c():
    """A dark fir for the deep woods' edge: stacked cones."""
    parts = [cylinder(0.22, 1.4, BARK, segments=6)]
    for i in range(4):
        parts.append(cone(2.0 - i * 0.4, 2.2, LEAF_DARK if i % 2 else LEAF, segments=8).move(0, 0, 1.0 + i * 1.25))
    return parts


@prop("Nature")
def grass_patch():
    seeded("grass_patch")
    return [cone(0.06, 0.35 + abs(k.jitter(0.2)), GRASS if i % 2 else LEAF_LIGHT, segments=3).move(k.jitter(0.7), k.jitter(0.7), 0) for i in range(24)]


@prop("Nature")
def flower_patch():
    seeded("flower_patch")
    parts = grass_patch()
    for i in range(10):
        x, y = k.jitter(0.6), k.jitter(0.6)
        parts.append(sphere(0.05, ("d8c25a", "c76a7a", "e8e2d0")[i % 3], subdivisions=1).move(x, y, 0.38))
    return parts


@prop("Nature")
def mud_puddle():
    seeded("mud_puddle")
    return [cylinder(1.0, 0.03, MUD, segments=12).scale(1.0, 0.7, 1.0), cylinder(0.7, 0.035, "2f2a24", segments=10).scale(1.0, 0.65, 1.0).move(0.1, 0, 0)]


# ======================================================================================== Run

def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = None
    out = os.path.join(ROOT, "Assets", "_Project", "Art", "Generated")
    for i, arg in enumerate(argv):
        if arg == "--only":
            only = set(argv[i + 1].split(","))
        if arg == "--out":
            out = argv[i + 1]
    report = []
    for category, builders in PROPS.items():
        if only and category not in only:
            continue
        k.reset_scene()
        for name, fn in builders:
            seeded(name)
            obj = k.build(name, fn(), category)
            k.export(obj, os.path.join(out, category, name + ".fbx"))
            report.append(f"{category}/{name}: {k.triangles(obj)} triangles, {tuple(round(d, 2) for d in obj.dimensions)} m")
        os.makedirs(os.path.join(ROOT, "Tools", "Blender", "Sources"), exist_ok=True)
        import bpy
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "Tools", "Blender", "Sources", f"kit_{category.lower()}.blend"), compress=True)
    # The report lists every prop: with --only, the other categories' lines are kept from the last full build.
    report_path = os.path.join(ROOT, "Tools", "Blender", "Sources", "kit_report.txt")
    if only and os.path.exists(report_path):
        with open(report_path) as f:
            kept = [line.rstrip("\n") for line in f if line.strip() and line.split("/")[0] not in only]
        order = list(PROPS)
        report = sorted(kept + report, key=lambda line: order.index(line.split("/")[0]))
    with open(report_path, "w") as f:
        f.write("\n".join(report) + "\n")
    print("KIT DONE", len(report), "props")


main()
