"""Demo: every weapon laid flat in rows, as on an armourer's floor."""
WORLD = 1.0
SUN = 3.0
GROUND = (0.22, 0.2, 0.18, 1)
LIGHTS = [(3.0, -3.0, 4.0, 3000, (1.0, 0.9, 0.75))]
SHOTS = [("level", 9.5, (3.2, -3.2, 0)), ("close", 3.2, (1.6, -0.2, 0))]
T = ("crude", "common", "fine", "masterwork")


def layout(put):
    def row(names, y, dx, x0=0.0, z=0.03):
        for i, n in enumerate(names):
            put(n, x0 + i * dx, y, z)
    row(["dagger_%s" % t for t in T] + ["sword_short_%s" % t for t in T] + ["scabbard_short"] + ["sword_arming_%s" % t for t in T], 0.0, 0.26)
    row(["sword_great_%s" % t for t in T], 0.0, 0.34, x0=3.7)
    row(["axe_hand"] + ["axe_battle_%s" % t for t in T] + ["axe_great"], -1.7, 0.42)
    row(["mace_war_%s" % t for t in T] + ["mace_hollow_banner", "warhammer", "maul"], -1.7, 0.36, x0=2.8)
    row(["spear_%s" % t for t in T] + ["halberd_common", "halberd_masterwork", "glaive_common", "glaive_masterwork"], -3.6, 0.4)
    row(["bow_short", "bow_long"], -3.4, 0.5, x0=3.8)
    row(["crossbow_light", "crossbow_heavy", "crossbow_blackwood"], -5.6, 0.95, x0=0.5)
    row(["arrow_broadhead", "arrow_bodkin", "arrow_blunt", "bolt"], -6.0, 0.12, x0=3.4)
    row(["quiver_empty", "quiver_6", "quiver_12", "quiver_24"], -5.6, 0.3, x0=4.4, z=0.0)
