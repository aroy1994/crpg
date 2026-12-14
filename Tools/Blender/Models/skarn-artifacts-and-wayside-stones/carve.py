"""Skarn carving as plain maths: open spirals, the open three-arm triskele, and open plait or twist bands.
Nothing here ever closes into a ring: every spiral arm has two free ends and the triskele hub is empty."""
import math
import numpy as np


def smooth(x, a, b):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def spiral(r0, pitch, turns, phase=0.0, cx=0.0, cy=0.0, step=0.002, sense=1.0):
    """Points along an open spiral: radius r0 at its inner end, growing 'pitch' per turn."""
    L = 2 * math.pi * turns * (r0 + pitch * turns / 2)
    th = np.linspace(0, 2 * math.pi * turns, max(8, int(L / step)))
    r = r0 + pitch * th / (2 * math.pi)
    return cx + r * np.cos(phase + sense * th), cy + r * np.sin(phase + sense * th)


def triskele(r0, r1, turn=0.65, phase=0.0, cx=0.0, cy=0.0, step=0.002, sense=1.0):
    """Three open arms a third of a turn apart, each from r0 out to r1 in 'turn' of a turn. The hub stays empty."""
    return [spiral(r0, (r1 - r0) / turn, turn, phase + 2 * math.pi * k / 3, cx, cy, step, sense) for k in range(3)]


def dist(px, py, curves):
    """Distance from each point to the nearest of the curves (each a pair of sample arrays)."""
    cx = np.concatenate([c[0] for c in curves]); cy = np.concatenate([c[1] for c in curves])
    out = np.full(len(px), 1e9)
    lo = (px > cx.min() - 0.1) & (px < cx.max() + 0.1) & (py > cy.min() - 0.1) & (py < cy.max() + 0.1)
    idx = np.nonzero(lo)[0]
    for a in range(0, len(idx), 20000):
        i = idx[a:a + 20000]
        d2 = (px[i, None] - cx[None, :]) ** 2 + (py[i, None] - cy[None, :]) ** 2
        out[i] = np.sqrt(d2.min(1))
    return out


def groove(px, py, curves, w, depth):
    """A round-bottomed groove w wide and 'depth' deep along the curves. Returns how far in (>= 0)."""
    return depth * (1 - smooth(dist(px, py, curves), 0.26 * w, 0.54 * w))


def braid(u, v, P, A, r, n):
    """Height of an n-strand plait (n = 3) or twist (n = 2) running along u, centred on v = 0. Each strand dips under
    at every crossing, so the gaps between strands are open lenses and no ridge runs round a gap."""
    t = 2 * math.pi * u / P
    B = 0.42 * r
    h = np.zeros_like(u)
    for k in range(n):
        tau = t + 2 * math.pi * k / n
        y = A * np.sin(tau)
        lift = B * (np.sin(2 * tau) if n == 3 else np.cos(tau))
        slope = A * np.cos(tau) * 2 * math.pi / P
        dn = np.abs(v - y) / np.sqrt(1 + slope * slope)
        prof = np.sqrt(np.maximum(r * r - dn * dn, 0.0))
        h = np.maximum(h, np.where(dn < r, prof * 0.9 + B + lift, 0.0))
    return h


def band(px, py, cx, cy, L, P, A, r, n, channel=0.006, soft=1.0):
    """A plait or twist band L long centred on (cx, cy), sitting in a shallow channel. Returns the offset outward
    (negative in the channel, rising to about the surface on the strands) and a 0..1 mask of the channel floor."""
    u = px - cx; v = py - cy
    ins = (1 - smooth(np.abs(u), L / 2, L / 2 + 0.012 * soft)) * (1 - smooth(np.abs(v), A + r + 0.004 * soft, A + r + 0.014 * soft))
    ends = 1 - smooth(np.abs(u), L / 2 - 0.5 * r, L / 2 + 0.5 * r)
    h = braid(u, v, P, A, r, n) * ends
    hmax = r * 0.9 + 0.84 * r
    d = ins * (-channel) + h * ins * ((channel + 0.003) / hmax)
    floor = ins * (1 - smooth(h, 0.0, r * 0.5))
    return d, floor


def sleeve(theta, z, R, k, Pz, rs):
    """Height of a braided sleeve round a staff: k strands wound each way (k even), passing over and under in turn.
    Every strand is an open helix with two free ends, so nothing closes into a ring."""
    out = np.zeros_like(theta)
    grad = math.sqrt((k / R) ** 2 + (2 * math.pi / Pz) ** 2)
    B = 0.32 * rs
    ph = [k * theta + 2 * math.pi * z / Pz, k * theta - 2 * math.pi * z / Pz]
    for a, sgn in ((0, 1.0), (1, -1.0)):
        i = np.round(ph[a] / (2 * math.pi))
        dn = np.abs(ph[a] - 2 * math.pi * i) / grad
        par = np.where(np.mod(i, 2) == 0, 1.0, -1.0)
        lift = sgn * B * np.cos(ph[1 - a] / 2) * par
        out = np.maximum(out, np.where(dn < rs, np.sqrt(np.maximum(rs * rs - dn * dn, 0)) * 0.9 + B + lift, 0.0))
    return out
