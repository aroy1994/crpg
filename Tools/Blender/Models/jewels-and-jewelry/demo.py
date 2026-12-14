"""Demo: the whole set laid out on a dark cloth. Crowns and circlets stand at the back, amulets and brooches lie face
up, rings stand on edge, and the 56 loose stones sit in a grid (one row per cut, one column per colour).
Positions are given as (u, v) = (screen right, screen up) for the demo camera, which looks in from +X / -Y."""
WORLD = 0.8
SUN = 2.4
GROUND_Z = -0.0004
GROUND = (0.07, 0.055, 0.06, 1)
LIGHTS = [(0.5, -0.5, 0.5, 30, (1.0, 0.92, 0.8))]
K = 0.7071
P = lambda u, v: ((u - v) * K, (u + v) * K)
SHOTS = [("level", 1.5, P(0.0, 0.05) + (0.03,)), ("close", 0.75, P(-0.12, -0.27) + (0.01,)), ("gems", 0.24, P(0.44, -0.37) + (0.0,))]

CUTS = ["round", "oval", "cushion", "emerald", "pear", "cabochon", "rose"]
COLOURS = ["ruby", "emerald", "amber", "topaz", "garnet", "jade", "onyx", "sapphire"]
FLAT = -1.5708


def layout(put):
    for i, n in enumerate(["crown_four_points", "crown_six_points_ruby", "crown_tall_point_silver", "crown_filigree_garnet", "crown_leaf_bronze"]):
        put(n, *P(-0.52 + 0.26 * i, 0.42), rot=45)
    for i, n in enumerate(["circlet_plain_gold", "circlet_emerald_silver", "circlet_leaf_bronze", "circlet_filigree_garnet"]):
        put(n, *P(-0.39 + 0.26 * i, 0.17), rot=45)
    for i, n in enumerate(["amulet_teardrop_emerald", "amulet_shield_bronze", "amulet_crescent_pearl", "amulet_caged_stone", "amulet_bone_tooth", "amulet_hex_ruby"]):
        x, y = P(-0.45 + 0.18 * i, -0.02)
        put(n, x, y, 0.004 if n != "amulet_caged_stone" else 0.012, tilt=(FLAT, 0, 0.7854))
    for i, n in enumerate(["brooch_round_garnet", "brooch_bar_emerald", "brooch_kite_amber", "brooch_leaf_gold", "brooch_trefoil_ruby"]):
        x, y = P(-0.52 + 0.095 * i, -0.36)
        put(n, x, y, 0.0, tilt=(FLAT, 0, 0.7854))
    for i, n in enumerate(["ring_plain_gold", "ring_ruby_silver", "ring_signet_gold", "ring_twist_emerald", "ring_amber_bronze", "ring_three_garnet"]):
        x, y = P(-0.03 + 0.06 * i, -0.36)
        put(n, x, y, 0.0125, rot=20)
    for r, cut in enumerate(CUTS):
        for c, col in enumerate(COLOURS):
            x, y = P(0.36 + 0.024 * c, -0.31 - 0.02 * r)
            put("gem_%s_%s" % (cut, col), x, y, 0.0035 if cut not in ("cabochon", "rose") else 0.0)
