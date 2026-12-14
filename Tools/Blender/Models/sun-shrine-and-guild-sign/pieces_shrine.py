"""Sheets 1 and 2: the small and large Sun shrines, the sun-plaque post, and the emblem on its own. Front is toward -Y."""
from common import *


@piece("sun_emblem", size=512, ground_ao=False)
def sun_emblem(seed=6000):
    """The Sun emblem alone, to fix on any wall: disc radius 0.30, 1.05 m across, facing -Y, back at y = 0."""
    return sun(0.30, 0, 0, 0, seed)


@piece("sun_shrine_small", size=2048)
def sun_shrine_small(seed=6010):
    """Small shrine, 1.5 x 1.2 x 2.0: two-tier stone plinth, limewashed stele with a niche and shelf, slate gable."""
    parts = tier(-0.75, 0.75, -0.6, 0.6, 0.0, 0.25, seed, 0.25) + tier(-0.62, 0.62, -0.47, 0.47, 0.25, 0.5, seed + 2, 0.25)
    zb, zt, p, zr = 0.5, 1.5, 0.7, 1.96
    za = zr - 0.075
    W = WASH(seed + 4)
    yf, yn = -0.35, -0.1
    parts += box("limewash", (-0.5, yn, zb), (0.5, 0.35, zt), W, faces="-x+x+y")
    parts += box("limewash", (-0.3, yn, 0.8), (0.3, 0.35, 1.4), WASH(seed + 5), faces="-y")
    for s in (-1, 1):
        x0, x1 = (-0.5, -0.3) if s < 0 else (0.3, 0.5)
        parts += box("limewash", (x0, yf, zb), (x1, yn, zt), W, faces="-y" + ("-x" if s < 0 else "+x"))
        parts += box("limewash", (x0, yf, 0.8), (x1, yn, 1.4), WASH(seed + 6), faces="+x" if s < 0 else "-x")
    parts += box("limewash", (-0.3, yf, zb), (0.3, yn, 0.8), W, faces="-y+z")
    parts += box("limewash", (-0.3, yf, 1.4), (0.3, yn, zt), W, faces="-y-z")
    parts.append(poly_panel("limewash", [(-0.5, yf, zt), (0.5, yf, zt), (0, yf, za)], (1, 0, 0), W, uv0=(0, zt)))
    parts.append(poly_panel("limewash", [(0.5, 0.35, zt), (-0.5, 0.35, zt), (0, 0.35, za)], (-1, 0, 0), W, uv0=(7, zt)))
    parts += slab(-0.37, 0.37, -0.46, yn, 0.74, 0.8, seed + 8)
    parts += sun(0.12, 0, yn, 1.12, seed + 9)
    parts += gable_roof(0.73, -0.6, 0.6, zr, p, seed + 20)
    return parts


@piece("sun_shrine_large", size=2048, cage=0.04, ray=0.1)
def sun_shrine_large(seed=6100):
    """Large shrine, 2.8 x 2.0 x 3.0: three stone steps, a limewashed back wall with the emblem, a stone altar table,
    two oak posts and an open truss carrying a slate roof."""
    parts = []
    for k in range(3):
        i = 0.15 * k
        parts += tier(-1.4 + i, 1.4 - i, -1.0 + i, 1.0 - i, 0.16 * k, 0.16 * (k + 1), seed + 2 * k, 0.16, lw=(0.35, 0.7))
    zp, p, zr = 0.48, 0.52, 2.95
    W = WASH(seed + 10)
    y0, y1, wx, zt = 0.4, 0.66, 0.95, 2.25
    parts += box("limewash", (-wx, y0, zp), (wx, y1, zt), W, faces="-x+x-y+y")
    zs = zr - p * wx - 0.07; za = zr - 0.07
    g = [(-wx, zt), (wx, zt), (wx, zs), (0, za), (-wx, zs)]
    parts.append(poly_panel("limewash", [(x, y0, z) for x, z in g], (1, 0, 0), W, uv0=(0, zt)))
    parts.append(poly_panel("limewash", [(-x, y1, z) for x, z in g], (-1, 0, 0), W, uv0=(7, zt)))
    parts += sun(0.30, 0, y0, 1.62, seed + 11)
    for s in (-1, 1):
        x0, x1 = (-wx, -wx + 0.24) if s < 0 else (wx - 0.24, wx)
        parts += box("stone", (x0, -0.1, zp), (x1, y0, zp + 0.96), RUBBLE(seed + 16 + s), faces="-x+x-y", res=0.008) + box("stone", (x0, -0.1, zp), (x1, y0, zp + 0.96), FLAG(seed + 18 + s), faces="+z", res=0.008)
    # altar table
    for s in (-1, 1):
        parts += tier(s * 0.45 - 0.11, s * 0.45 + 0.11, -0.05, 0.3, zp, zp + 0.4, seed + 12 + s, 0.2, lw=(0.2, 0.4))
    parts += slab(-0.72, 0.72, -0.15, 0.37, zp + 0.4, zp + 0.5, seed + 15)
    # posts on stone pads, plates, tie beam and truss
    px, py, zpl = 0.9, -0.55, 2.31
    for k, s in enumerate((-1, 1)):
        parts += tier(s * px - 0.17, s * px + 0.17, py - 0.17, py + 0.17, zp, zp + 0.32, seed + 20 + 3 * k, 0.16, lw=(0.17, 0.34))
        parts.append(timber((s * px, py, zp + 0.32), (s * px, py, zpl - 0.08), 0.16, 0.16, seed + 22 + k, up=(1, 0, 0), stations=4))
        parts.append(timber((s * px, -0.7, zpl), (s * px, 0.8, zpl), 0.14, 0.16, seed + 30 + k))
        parts.append(timber((s * px, py, 1.8), (s * (px - 0.42), py, zpl - 0.07), 0.09, 0.1, seed + 32 + k, bow=-0.05, stations=5))
        parts.append(timber((s * px, py + 0.02, 1.8), (s * px, py + 0.45, zpl - 0.07), 0.09, 0.1, seed + 34 + k, bow=-0.05, stations=5))
        parts.append(timber((0, py, zr - 0.13), (s * 1.3, py, zr - 0.13 - p * 1.3), 0.1, 0.13, seed + 36 + k))
    parts.append(timber((-1.15, py, zpl), (1.15, py, zpl), 0.15, 0.17, seed + 40, stations=4))
    parts.append(timber((0, py, zpl + 0.08), (0, py, zr - 0.16), 0.11, 0.11, seed + 41, up=(1, 0, 0)))
    yk = py - 0.055
    parts += box(OAKW, (-0.21, yk - 0.03, 2.42), (0.21, yk, 2.8), planks(seed + 60, bw=0.14, groove=0.004), faces="-y-x+x+z-z", res=0.006)
    parts += sun(0.10, 0, yk - 0.03, 2.61, seed + 61)
    parts += gable_roof(1.4, -0.72, 1.0, zr, p, seed + 50)
    return parts


@piece("sun_plaque_post", size=1024)
def sun_plaque_post(seed=6200):
    """Sun-plaque post, 0.58 x 0.45 x 2.30: oak post on a stone foot, gabled board cap, framed plaque with the emblem
    held by two iron straps."""
    parts = tier(-0.225, 0.225, -0.225, 0.225, 0.0, 0.2, seed, 0.2, lw=(0.15, 0.3)) + tier(-0.165, 0.165, -0.165, 0.165, 0.2, 0.4, seed + 2, 0.2, lw=(0.15, 0.3))
    parts.append(timber((0, 0, 0.4), (0, 0, 2.23), 0.16, 0.16, seed + 4, up=(1, 0, 0), stations=5))
    for k, s in enumerate((-1, 1)):
        parts.append(timber((-s * 0.02, 0, 2.3), (s * 0.29, 0, 2.06), 0.42, 0.035, seed + 5 + k, up=(s * 0.6, 0, 1), stations=2))
    parts.append(timber((0, -0.215, 2.3), (0, 0.215, 2.3), 0.07, 0.045, seed + 7, stations=2))
    yb = -0.08
    parts += box(OAKW, (-0.25, yb - 0.03, 1.35), (0.25, yb, 1.77), planks(seed + 8, bw=0.14, groove=0.004), faces="-y-x+x+z-z", res=0.006)
    for k, z in enumerate((1.37, 1.75)):
        parts.append(timber((-0.27, yb - 0.03, z), (0.27, yb - 0.03, z), 0.05, 0.045, seed + 9 + k, stations=2))
    for k, x in enumerate((-0.2475, 0.2475)):
        parts.append(timber((x, yb - 0.03, 1.39), (x, yb - 0.03, 1.73), 0.05, 0.045, seed + 11 + k, up=(1, 0, 0), stations=2))
    parts += sun(0.10, 0, yb - 0.03, 1.56, seed + 13)
    for k, z in enumerate((1.84, 1.28)):
        parts += strap((0, 0, z), (1, 0, 0), (0, 1, 0), 0.08, 0.08, 0.05, seed + 20 + 5 * k)
    return parts
