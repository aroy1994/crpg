"""Sheet B: timber supports."""
from common import *


@piece("mine_timber_frame", size=2048)
def timber_frame():
    return door_frame(seed=3)


@piece("mine_timber_post", size=1024)
def timber_post():
    r = rng(2)
    parts = [beam_between("oak_old", (0, 0, 0.1), (0.008, -0.006, 2.3), 0.25, 0.25, up=(0, 1, 0), seed=12, chamfer=0.026)]
    parts.append(beam("footing", 0.5, 0.5, 0.14, chamfer=0.03, seed=13, facet=0.012, chip=0.03, stations=2, wander=0).move(-0.25, 0, 0.07))
    for zz in (0.75, 1.45):
        parts.append(spike((0.05, -0.127, zz + r.uniform(-0.05, 0.05)), (0, -1, 0), seed=int(zz * 10)))
        parts.append(spike((0.127, 0.04, zz + r.uniform(-0.05, 0.05)), (1, 0, 0), seed=int(zz * 10) + 1))
    return parts


@piece("mine_timber_double_frame", size=2048)
def timber_double():
    parts = door_frame(y=-1.0, seed=7, braces=False) + door_frame(y=1.0, seed=8, braces=False)
    k = 0
    for sx in (-1, 1):
        for zz, w in ((2.32, 0.12), (1.2, 0.11)):
            x = sx * 1.185
            parts.append(beam_between("oak_old", (x, -1.2, zz), (x, 1.2, zz), 0.09, w + 0.03, seed=70 + k, chamfer=0.014)); k += 1
            for yy in (-1.0, 1.0):
                parts.append(spike((x - sx * 0.047, yy, zz), (-sx, 0, 0), seed=k))
    return parts


@piece("mine_timber_box", size=2048)
def timber_box():
    parts = []
    r = rng(4)
    k = 0
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(beam_between("oak_old", (sx * 0.88, sy * 0.88, 0), (sx * 0.88 + r.uniform(-.01, .01), sy * 0.88, 2.3), 0.2, 0.2,
                                      up=(0, 1, 0), seed=80 + k, chamfer=0.024)); k += 1
            parts.append(beam("footing", 0.32, 0.32, 0.1, chamfer=0.02, seed=85 + k, facet=0.008, chip=0.02, stations=2, wander=0)
                         .move(sx * 0.88 - 0.16, sy * 0.88, 0.05))
    for sy in (-1, 1):
        parts.append(beam_between("oak_old", (-1.0, sy * 0.88, 2.31), (1.0, sy * 0.88, 2.31), 0.18, 0.16, seed=90 + k, chamfer=0.02)); k += 1
    for sx in (-1, 1):
        parts.append(beam_between("oak_old", (sx * 0.88, -1.0, 2.16), (sx * 0.88, 1.0, 2.16), 0.16, 0.14, seed=90 + k, chamfer=0.02)); k += 1
        for j, (a, b) in enumerate((((-0.8, 0.22), (0.8, 2.02)), ((0.8, 0.22), (-0.8, 2.02)))):
            x = sx * (0.88 + (0.062 if j else -0.062))
            parts.append(beam_between("oak_old", (x, a[0], a[1]), (x, b[0], b[1]), 0.12, 0.09, up=(1, 0, 0), seed=95 + k, chamfer=0.014)); k += 1
            parts.append(spike((x + (0.047 if j else -0.047) * sx, 0, 1.12), (sx if j else -sx, 0, 0), seed=k))
    return parts


@piece("mine_shoring_panel", size=2048)
def shoring_panel():
    r = rng(9)
    parts = []
    x = -1.0
    widths = r.uniform(0.2, 0.3, 8); widths *= (2.0 - 0.01 * 7) / widths.sum()
    centres = []
    for k, w in enumerate(widths):
        h = r.uniform(1.86, 2.0)
        cx = x + w / 2; centres.append(cx)
        parts.append(beam_between("oak_old", (cx, r.uniform(-0.006, 0.006), 0), (cx + r.uniform(-0.012, 0.012), 0, h), w, 0.045, up=(0, 1, 0),
                                  seed=100 + k, chamfer=0.01, stations=3, facet=0.005, chip=0.014))
        x += w + 0.01
    for k, zz in enumerate((0.42, 1.52)):
        parts.append(beam_between("oak_old", (-1.03, -0.05, zz), (1.03, -0.05, zz + r.uniform(-0.02, 0.02)), 0.05, 0.13, seed=110 + k, chamfer=0.012))
        for i, cx in enumerate(centres):
            parts.append(spike((cx, -0.077, zz + r.uniform(-0.03, 0.03)), (0, -1, 0), seed=k * 8 + i))
    for k, (x0, x1) in enumerate(((-0.82, -0.2), (0.22, 0.84))):
        parts.append(beam_between("oak_old", (x0, -0.098, 0.3), (x1, -0.098, 1.66), 0.12, 0.045, up=(0, 1, 0), seed=120 + k, chamfer=0.012))
    return parts


@piece("mine_lantern_post", size=1024, has_glow=True)
def lantern_post():
    parts = [beam_between("oak_old", (0, 0, 0), (0.006, 0, 2.4), 0.2, 0.2, up=(0, 1, 0), seed=130, chamfer=0.03),
             beam_between("oak_old", (-0.02, 0, 2.06), (0.74, 0, 2.06), 0.13, 0.13, seed=131, chamfer=0.016, stations=2),
             beam_between("oak_old", (0.08, 0, 1.52), (0.5, 0, 2.01), 0.09, 0.1, up=(0, 1, 0), seed=132, chamfer=0.012, stations=2)]
    for p in ((0.0, -0.102, 2.06), (0.0, -0.102, 1.6), (0.42, -0.052, 1.93)):
        parts.append(spike(p, (0, -1, 0), seed=3))
    lx = 0.62
    hook = np.array([(lx, 0, 2.0), (lx, 0, 1.95), (lx + 0.02, 0, 1.915), (lx + 0.012, 0, 1.885), (lx - 0.012, 0, 1.895), (lx - 0.016, 0, 1.925)])
    parts.append(tube_path("iron_black", hook, 0.008, segs=4, res=0.004, seed=5, up=(0, 1, 0)))
    ring = np.array([(lx + 0.022 * math.cos(a), 0, 1.865 + 0.022 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 9)])
    parts.append(tube_path("iron_black", ring, 0.005, segs=3, res=0.004, seed=6, up=(0, 1, 0), caps=False))
    top = 1.845
    roofp = lathe("iron_black", [(0, 0), (0.105, 0), (0.1, 0.012), (0.03, 0.055), (0, 0.06)], segs=4, res=0.005, seed=7)
    parts.append(roofp.rot(45).move(lx, 0, top - 0.06))
    parts.append(box_part("glass", 0.125, 0.125, 0.2, chamfer=0.004, seed=8, facet=0.0005, chip=0.0).move(lx, 0, top - 0.26))
    parts.append(box_part("iron_black", 0.16, 0.16, 0.022, chamfer=0.004, seed=9, facet=0.001, chip=0.001).move(lx, 0, top - 0.282))
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(rod_between("iron_black", (lx + sx * 0.064, sy * 0.064, top - 0.265), (lx + sx * 0.064, sy * 0.064, top - 0.055), 0.008,
                                     segs=4, seed=10).high_only())
        parts.append(rod_between("iron_black", (lx + sx * 0.066, -0.066, top - 0.16), (lx + sx * 0.066, 0.066, top - 0.16), 0.005, seed=11).high_only())
        parts.append(rod_between("iron_black", (lx - 0.066, sx * 0.066, top - 0.16), (lx + 0.066, sx * 0.066, top - 0.16), 0.005, seed=12).high_only())
    return parts
