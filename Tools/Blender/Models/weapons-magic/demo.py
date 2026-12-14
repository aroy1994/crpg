"""Demo: the magic weapons laid flat in two rows."""
WORLD = 0.6
SUN = 2.0
GROUND = (0.16, 0.15, 0.14, 1)
LIGHTS = [(1.5, -1.5, 3.0, 600, (1.0, 0.9, 0.75))]
SHOTS = [("level", 5.0, (1.6, -1.2, 0)), ("close", 1.6, (0.6, 0.15, 0))]


def layout(put):
    for i, n in enumerate(("dagger_magic_green", "sword_arming_magic_gold", "sword_arming_magic_amber", "sword_great_magic_ember",
                           "axe_battle_magic_green", "mace_magic_red", "warhammer_magic_green", "maul_magic_amber")):
        put(n, i * 0.36, 0.0, 0.03)
    for i, n in enumerate(("spear_magic_gold", "halberd_magic_green", "bow_long_magic_amber", "crossbow_magic_green")):
        put(n, 0.2 + i * 0.6 + (0.5 if i == 3 else 0), -2.2, 0.03)
