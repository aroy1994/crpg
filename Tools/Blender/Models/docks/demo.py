"""Demo layout for the dock kit: a 6 m pier with steps, bollards and the crane, and the boat berth beside it.
The dark ground stands in for water 1 m below the deck's underside."""
WORLD = 1.2
SUN = 3.0
GROUND = (0.03, 0.05, 0.06, 1)
GROUND_Z = 0.0
LIGHTS = [(12.0, -12.0, 9.0, 9000, (1.0, 0.93, 0.8))]
SHOTS = [("demo_level", 15, (0.5, 0.0, 1.0)), ("demo_close", 8, (3.5, 1.5, 0.8))]
D = 1.0          # deck underside above the water


def layout(put):
    for x in (-4, -2, 0):
        put("dock_deck", x, -2, D)
        for dx in (-0.85, 0.85):
            for dy in (-0.85, 0.85):
                if dx > 0 or x == -4:
                    put("dock_pile_short", x + dx, -2 + dy)
    put("dock_pile", 1.0, -3.0); put("dock_pile", 1.0, -1.0); put("dock_pile", -5.0, -3.0)
    put("dock_bollard", -0.3, -2.6, D + 0.26); put("dock_bollard", -3.6, -1.4, D + 0.26)
    put("dock_crane", -2.2, -2.2, D + 0.26, rot=-90)
    put("dock_steps", -4.0, -3.68, D + 0.26 - 1.0)
    put("dock_berth", 3.5, 2.0, D)
    put("dock_rowboat", 3.2, 2.0)
    put("dock_deck", 6.5, 2.0, D)
