"""Demo layout for the bridge kit: each bridge over a sunk channel (the channel is not part of the kit)."""
WORLD = 1.2
SUN = 3.0
GROUND = (0.07, 0.085, 0.04, 1)
GROUND_Z = -2.75
LIGHTS = [(12.0, -12.0, 9.0, 9000, (1.0, 0.93, 0.8))]
SHOTS = [("demo_level", 22, (0.0, 0.0, -0.5)), ("demo_close", 10, (-5.5, 3.0, -0.3))]


def layout(put):
    # footbridge: three sections, two piers, abutments, rails both sides
    y = -5
    for x in (-2, 0, 2):
        put("bridge_foot_deck", x, y); put("bridge_foot_rail", x, y); put("bridge_foot_rail", x, y, rot=180)
    put("bridge_foot_pier", -1, y); put("bridge_foot_pier", 1, y)
    put("bridge_foot_abutment", 3, y); put("bridge_foot_abutment", -3, y, rot=180)
    put("bridge_log", -6, 0.5, rot=90)
    put("bridge_trestle", 6.5, -1)
    put("bridge_stone_arch", -0.5, 3.5); put("bridge_stone_ramp", 2.5, 3.5); put("bridge_stone_ramp", -3.5, 3.5, rot=180)
