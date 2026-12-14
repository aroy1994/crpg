"""Demo: staves laid flat with their heads in a line, wands beside them."""
WORLD = 0.8
SUN = 2.5
GROUND = (0.2, 0.19, 0.17, 1)
LIGHTS = [(0.8, 0.5, 2.5, 300, (1.0, 0.9, 0.75))]
SHOTS = [("level", 2.6, (0.9, 0.3, 0)), ("close", 0.75, (0.75, 0.75, 0)), ("head", 0.35, (1.0, 1.0, 0)), ("wands", 0.6, (2.0, 0.1, 0))]
STAVES = (("staff_walking", 1.60), ("staff_shod", 1.70), ("staff_forked", 1.55), ("staff_wrapped", 1.65), ("staff_carved", 1.75), ("staff_ornate", None))
WANDS = ("wand_bone", "wand_wood", "wand_brass", "wand_gem", "wand_ornate")


def layout(put):
    for i, (n, L) in enumerate(STAVES):
        top = 2 * L / 3 if L else 1.05
        put(n, i * 0.2, 1.05 - top, 0.03)
    for i, n in enumerate(WANDS):
        put(n, 1.8 + i * 0.1, 0.0, 0.012)
