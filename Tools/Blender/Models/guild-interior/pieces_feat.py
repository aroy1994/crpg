"""Sheet B: gallery, dais, stairs, hearth and furniture. The hearth is unlit: a fire is a Unity light, never part of the model."""
from common import *

RISE, RUN = 3.0 / 17, 0.28


@piece("guild_gallery", size=2048)
def gallery(seed=101):
    """4 x 2 m of gallery, floor at 3.0 m, 1.0 m rail on the open (-Y) side. The +Y edge goes against a wall."""
    parts = box(BOARD, (-2, -1, 2.95), (2, 1, 3.0), planks(seed, bw=0.22, gap=0.005), faces="-x+x-y+z-z", res=0.01)
    k = 0
    for x in (-1.75, -1.05, -0.35, 0.35, 1.05, 1.75):
        parts.append(beam_between(OAK, (x, -1.0, 2.86), (x, 1.0, 2.86), 0.1, 0.18, seed=seed + 1 + k, **TB)); k += 1
    parts.append(beam_between(OAK, (-2, -0.82, 2.66), (2, -0.82, 2.66), 0.22, 0.22, seed=seed + 10, chamfer=0.02, stations=3, wander=0.004))
    parts.append(beam_between(OAK, (-2, 0.88, 2.68), (2, 0.88, 2.68), 0.14, 0.18, seed=seed + 11, **TB))
    for j, sx in enumerate((-1, 1)):
        x = sx * 1.8
        parts.append(beam_between(OAK, (x, -0.82, 0), (x, -0.82, 2.55), 0.22, 0.22, up=(0, 1, 0), seed=seed + 12 + j, chamfer=0.02, stations=3, wander=0.004))
        parts.append(brace((x - sx * 0.1, -0.82, 1.75), (x - sx * 0.85, -0.82, 2.56), (sx, 0, 0.6), 0.13, seed + 14 + j, bow=0.09, depth=0.16))
        parts.append(brace((x, -0.72, 1.75), (x, 0.05, 2.76), (0, -1, 0.6), 0.13, seed + 16 + j, bow=0.09, depth=0.16))
        parts.append(peg((x - sx * 0.12, -0.931, 1.85), (0, -1, 0), seed + j))
    # rail
    for j, x in enumerate((-1.94, -0.97, 0.0, 0.97, 1.94)):
        parts.append(beam_between(OAK, (x, -0.94, 3.0), (x, -0.94, 4.04), 0.1, 0.1, up=(0, 1, 0), seed=seed + 20 + j, **TB))
    parts.append(beam_between(OAK, (-2, -0.94, 3.96), (2, -0.94, 3.96), 0.12, 0.08, seed=seed + 30, **TB))
    parts.append(beam_between(OAK, (-1.94, -0.94, 3.45), (1.94, -0.94, 3.45), 0.06, 0.07, seed=seed + 31, **TB))
    for j in range(16):
        x = -1.94 + 3.88 * (j + 0.5) / 16
        if min(abs(x - q) for q in (-0.97, 0.0, 0.97)) > 0.08:
            parts.append(beam_between(OAK, (x, -0.94, 3.0), (x, -0.94, 3.45), 0.035, 0.035, up=(0, 1, 0), seed=seed + 40 + j, chamfer=0.005, stations=2, wander=0))
    return parts


@piece("guild_dais", size=2048)
def dais(seed=111):
    """4 x 2 x 0.3 m in two steps; the +Y edge goes against a wall."""
    parts = box("stone", (-2, -1, 0), (2, 1, 0.05), FLAGS(seed), faces="-x+x-y", res=0.008)
    parts += box(BOARD, (-1.97, -0.97, 0.05), (1.97, 1, 0.15), planks(seed + 1, bw=0.24, gap=0.005), faces="-x+x-y+z", res=0.008)
    parts += box(BOARD, (-1.67, -0.67, 0.15), (1.67, 1, 0.3), planks(seed + 2, bw=0.22, gap=0.005), faces="-x+x-y+z", res=0.008)
    parts.append(beam_between(OAK, (-1.69, -0.68, 0.26), (1.69, -0.68, 0.26), 0.06, 0.09, seed=seed + 3, **TB))
    return parts


@piece("guild_stairs", size=2048)
def stairs(seed=121):
    """17 risers to the gallery (3.0 m), 1.2 m wide, rising toward +Y. Open strings, a rail on each side."""
    w = 0.6
    s = RISE / RUN
    parts = []
    for k in range(17):
        y, z = k * RUN, (k + 1) * RISE
        parts += box(BOARD, (-w, y - 0.02, z - 0.045), (w, y + RUN, z), planks(seed + k, bw=0.31), faces="-x+x-y+y+z-z", res=0.01)
    L = 17 * RUN
    for k, sx in enumerate((-1, 1)):
        x = sx * (w + 0.04)
        parts.append(beam_between(OAK, (x, -0.12, -0.12 * s + 0.02), (x, L, L * s + 0.02), 0.08, 0.3, seed=seed + 30 + k, **TB))
        pts = [(yy, yy * s + RISE) for yy in (0.05, 1.6, 3.15, 4.7)]
        for j, (yy, zz) in enumerate(pts):
            parts.append(beam_between(OAK, (x, yy, zz - 0.2), (x, yy, zz + 1.0), 0.09, 0.09, up=(0, 1, 0), seed=seed + 40 + 5 * k + j, **TB))
        parts.append(beam_between(OAK, (x, pts[0][0], pts[0][1] + 0.95), (x, pts[-1][0], pts[-1][1] + 0.95), 0.08, 0.09, seed=seed + 60 + k, **TB))
    for k, sx in enumerate((-1, 1)):
        parts.append(beam_between(OAK, (sx * 0.64, L - 0.1, 0), (sx * 0.64, L - 0.1, 3.0 - 0.2), 0.14, 0.14, up=(0, 1, 0), seed=seed + 70 + k, **TB))
    return moved(parts, y=-L / 2)


@piece("guild_hearth", size=2048)
def hearth(seed=131):
    """Long hearth, 3.0 m wide, 2.4 m tall, unlit. Its back (+Y) goes against a wall."""
    yf, yb = -0.4, 0.5
    parts = box("stone", (-1.5, -0.95, 0), (1.5, yb, 0.15), FLAGS(seed), faces="-x+x-y+z", res=0.008)
    arcL, arcR = seg_arc(1.8, 1.1, 0.35, -1), seg_arc(1.8, 1.1, 0.35, 1)
    top = 1.7
    polys = [[(-1.5, 0.15), (-0.9, 0.15), (-0.9, top), (-1.5, top)], [(0.9, 0.15), (1.5, 0.15), (1.5, top), (0.9, top)],
             [(-0.9, 1.45), (0.9, 1.45), (0.9, top), (-0.9, top)], [(-0.9, 1.45)] + arcL, [(0.9, 1.45)] + arcR[::-1]]
    for k, poly in enumerate(polys):
        parts.append(poly_panel("stone", [(x, yf, z) for x, z in poly], (1, 0, 0), STONE(seed + 1), uv0=(min(p[0] for p in poly) + 5, min(p[1] for p in poly))))
    parts += box("stone", (-1.5, yf, 0.15), (1.5, yb, top), STONE(seed + 2), faces="-x+x+z", res=0.008)
    # inside: sooted back, cheeks and the underside of the arch
    parts += box("soot", (-0.9, 0.3, 0.15), (0.9, 0.31, 1.45), STONE(seed + 3), faces="-y", res=0.008)
    parts += box("soot", (-1.5, yf, 0.15), (-0.9, 0.3, 1.1), STONE(seed + 4), faces="+x", res=0.008)
    parts += box("soot", (0.9, yf, 0.15), (1.5, 0.3, 1.1), STONE(seed + 5), faces="-x", res=0.008)
    ring = arcL + arcR[::-1][1:]
    for k, (a, b) in enumerate(zip(ring[:-1], ring[1:])):
        parts.append(poly_panel("soot", [(a[0], yf, a[1]), (a[0], 0.3, a[1]), (b[0], 0.3, b[1]), (b[0], yf, b[1])], (0, 1, 0), FLAGS(seed + 6), res=0.01, uv0=(k * 0.3, 0)))
    parts.append(beam_between(OAK, (-1.58, yf - 0.06, top + 0.08), (1.58, yf - 0.06, top + 0.08), 0.34, 0.16, seed=seed + 7, chamfer=0.025, stations=3, wander=0.004))
    parts += box("stone", (-1.2, -0.28, top), (1.2, yb, 2.3), STONE(seed + 8), faces="-x+x-y", res=0.008)
    parts += box("stone", (-1.26, -0.34, 2.3), (1.26, yb, 2.4), FLAGS(seed + 9), faces="-x+x-y+z-z", res=0.008)
    # two fire-dogs and cold logs
    for k, x in enumerate((-0.4, 0.4)):
        parts.append(strap((x, -0.3, 0.26), (x, 0.2, 0.26), 0.03, 0.03, (0, 0, 1), seed=seed + 10 + k))
        parts.append(strap((x, -0.3, 0.15), (x, -0.3, 0.6), 0.03, 0.03, (0, 1, 0), seed=seed + 12 + k))
        parts.append(strap((x, 0.18, 0.15), (x, 0.18, 0.27), 0.03, 0.03, (0, 1, 0), seed=seed + 14 + k))
    parts.append(rod_between(BOARD, (-0.6, -0.1, 0.34), (0.6, -0.04, 0.34), 0.065, segs=6, rough=0.004))
    parts.append(rod_between(BOARD, (-0.55, 0.08, 0.34), (0.58, 0.1, 0.34), 0.06, segs=6, rough=0.004))
    parts.append(rod_between(BOARD, (-0.5, -0.02, 0.45), (0.52, 0.04, 0.45), 0.055, segs=6, rough=0.004))
    return parts


@piece("guild_trestle_table", size=2048)
def trestle_table(seed=141):
    """3.0 x 0.9 x 0.8 m."""
    parts = box(BOARD, (-1.5, -0.45, 0.735), (1.5, 0.45, 0.8), planks(seed, bw=0.225, gap=0.004), faces="-x+x-y+y+z-z", res=0.008)
    k = 0
    for sx in (-1, 1):
        x = sx * 1.1
        for sy in (-1, 1):
            parts.append(beam_between(OAK, (x, sy * 0.42, 0), (x, sy * 0.2, 0.7), 0.09, 0.09, up=(1, 0, 0), seed=seed + 1 + k, **TB)); k += 1
        parts.append(beam_between(OAK, (x, -0.4, 0.69), (x, 0.4, 0.69), 0.1, 0.09, seed=seed + 10 + k, **TB))
        parts.append(beam_between(OAK, (x, -0.36, 0.28), (x, 0.36, 0.28), 0.07, 0.09, seed=seed + 20 + k, **TB))
        parts.append(peg((x + sx * 0.046, 0.0, 0.28), (sx, 0, 0), seed + k))
    parts.append(beam_between(OAK, (-1.25, 0, 0.28), (1.25, 0, 0.28), 0.07, 0.1, seed=seed + 30, **TB))
    return parts


@piece("guild_bench", size=1024)
def bench(seed=151):
    """2.0 m long, 0.45 m high."""
    parts = box(BOARD, (-1.0, -0.16, 0.4), (1.0, 0.16, 0.45), planks(seed, bw=0.16, gap=0.004), faces="-x+x-y+y+z-z", res=0.008)
    for k, sx in enumerate((-1, 1)):
        parts.append(box_part(OAK, 0.06, 0.28, 0.4, chamfer=0.012, seed=seed + 1 + k).move(sx * 0.78, 0, 0))
    parts.append(beam_between(OAK, (-0.78, 0, 0.3), (0.78, 0, 0.3), 0.04, 0.1, seed=seed + 4, **TB))
    return parts


@piece("guild_master_chair", size=2048)
def master_chair(seed=161):
    """Plain high-backed oak armchair, 0.6 m wide, 1.2 m tall, with an undyed wool cushion. Front is -Y."""
    parts = []
    k = 0
    for sx in (-1, 1):
        parts.append(beam_between(OAK, (sx * 0.265, 0.24, 0), (sx * 0.265, 0.27, 1.2), 0.07, 0.07, up=(0, 1, 0), seed=seed + k, **TB)); k += 1
        parts.append(beam_between(OAK, (sx * 0.265, -0.24, 0), (sx * 0.265, -0.24, 0.7), 0.07, 0.07, up=(0, 1, 0), seed=seed + k, **TB)); k += 1
        parts.append(beam_between(OAK, (sx * 0.265, -0.3, 0.72), (sx * 0.265, 0.27, 0.72), 0.08, 0.045, seed=seed + k, **TB)); k += 1
        parts.append(beam_between(OAK, (sx * 0.265, -0.24, 0.16), (sx * 0.265, 0.25, 0.16), 0.04, 0.06, seed=seed + k, **TB)); k += 1
    parts += box(BOARD, (-0.3, -0.29, 0.4), (0.3, 0.27, 0.45), planks(seed + 20, bw=0.19, vertical=True), faces="-x+x-y+y+z-z", res=0.008)
    parts.append(beam_between(OAK, (-0.265, -0.24, 0.16), (0.265, -0.24, 0.16), 0.04, 0.06, seed=seed + 21, **TB))
    back = planks(seed + 22, bw=0.155, vertical=True, gap=0.004)
    parts.append(poly_panel(BOARD, [(-0.23, 0.25, 0.45), (0.23, 0.25, 0.45), (0.23, 0.27, 1.17), (-0.23, 0.27, 1.17)], (1, 0, 0), back, res=0.008))
    parts.append(poly_panel(BOARD, [(0.23, 0.285, 0.45), (-0.23, 0.285, 0.45), (-0.23, 0.305, 1.17), (0.23, 0.305, 1.17)], (-1, 0, 0), back, res=0.008, uv0=(3, 0)))
    parts.append(beam_between(OAK, (-0.3, 0.275, 1.19), (0.3, 0.275, 1.19), 0.07, 0.06, seed=seed + 23, **TB))
    parts += box("wool", (-0.24, -0.25, 0.45), (0.24, 0.2, 0.52), cloth(seed + 24), faces="-x+x-y+y+z", res=0.006)
    return parts
