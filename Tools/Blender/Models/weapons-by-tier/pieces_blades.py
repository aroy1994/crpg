"""Sheets 1 and 4: swords, daggers and the short sword's scabbard."""
from common import *


def sword(tier, L, g, w, t, half, pr, seed, grip_r=0.0135):
    R = RECIPE[tier]
    y0 = g / 2 + 0.017
    parts = [blade(tier, y0 - 0.004, L - g - 0.013 - 2.0 * pr, w, t, seed)]
    parts += guard(tier, g / 2 + 0.008, half, seed + 1, t=max(0.012, w * 0.3), d=max(0.016, w * 0.42))
    parts.append(grip(R["grip"], R["wrap"], -g / 2, g / 2, grip_r, seed + 2))
    parts += pommel(tier, -g / 2 + 0.002, pr, seed + 3)
    if R["band"]:
        parts.append(band(R["band"], g / 2 - 0.006, grip_r, 0.009, seed + 4))
        parts.append(band(R["band"], -g / 2 + 0.006, grip_r * 0.96, 0.009, seed + 5))
    return parts


@tiered("sword_arming")
def sword_arming(tier):
    """Arming sword, 0.95 m, one-handed."""
    return sword(tier, 0.95, 0.105, 0.05, 0.0085, 0.09, 0.024, 100 + TIERS.index(tier) * 10)


@tiered("sword_great", size=2048)
def sword_great(tier):
    """Great sword, 1.45 m, two-handed."""
    return sword(tier, 1.45, 0.26, 0.06, 0.0095, 0.135, 0.03, 200 + TIERS.index(tier) * 10, grip_r=0.015)


@tiered("sword_short")
def sword_short(tier):
    """Short sword, 0.60 m. It fits scabbard_short."""
    return sword(tier, 0.60, 0.095, 0.044, 0.0075, 0.068, 0.021, 300 + TIERS.index(tier) * 10, grip_r=0.013)


@tiered("dagger")
def dagger(tier):
    """Dagger, 0.30 m, blade about 0.18 m."""
    return sword(tier, 0.30, 0.082, 0.032, 0.006, 0.04, 0.0155, 400 + TIERS.index(tier) * 10, grip_r=0.0115)


@piece("scabbard_short")
def scabbard_short(seed=500):
    """Leather scabbard for the short sword with a bronze locket and chape and a belt frog.
    Pivot at the centre of its mouth; the tip is toward +Y, so a short sword placed 0.065 m back along Y sits sheathed."""
    def body(mat, ys, wid, thick, sd, disp=None):
        # the profile is true size, so the material's coordinates are not stretched
        w0, t0 = wid[0] / 2, thick[0] / 2
        return swept(mat, ys, np.zeros(len(ys)), np.array(wid) / wid[0], np.array(thick) / thick[0], mk.circle_profile(w0, 12, t0), sd, disp,
                     sharp=80.0, prof_hi=mk.circle_profile(w0, 64, t0))
    def stitch(s, t, P, N, Lx, T):
        d = fbm(np.stack([P[:, 0] / 0.012, P[:, 1] / 0.012, P[:, 2] / 0.012], 1) + seed, seed, 3) * 0.0005
        seam = (1 - smooth(np.abs(P[:, 0]), 0.0008, 0.002)) * (P[:, 2] > 0)
        dots = (1 - smooth(np.abs((P[:, 1] / 0.008) % 1.0 - 0.5), 0.1, 0.3)) * (1 - smooth(np.abs(np.abs(P[:, 0]) - 0.004), 0.0005, 0.0015)) * (P[:, 2] > 0)
        return d - 0.0006 * seam + 0.0005 * dots
    parts = [body("scabbard", [0.0, 0.1, 0.3, 0.44, 0.5, 0.525], [0.058, 0.057, 0.05, 0.04, 0.022, 0.004], [0.02, 0.02, 0.018, 0.016, 0.012, 0.003], seed, stitch)]
    parts.append(body("bronze", [-0.002, 0.03, 0.055], [0.062, 0.0615, 0.060], [0.024, 0.0238, 0.0232], seed + 1))
    parts.append(body("bronze", [0.43, 0.47, 0.505, 0.53], [0.0445, 0.037, 0.024, 0.005], [0.0195, 0.0175, 0.014, 0.004], seed + 2))
    # the frog: two straps round the scabbard and a loop behind it for the belt
    for k, y in enumerate((0.085, 0.2)):
        parts.append(body("leather", [y - 0.012, y + 0.012], [0.0615, 0.060], [0.0245, 0.024], seed + 3 + k))
    parts.append(beam_between("leather", (-0.012, 0.07, -0.017), (-0.012, 0.215, -0.017), 0.03, 0.005, seed=seed + 6, **TB))
    return parts
