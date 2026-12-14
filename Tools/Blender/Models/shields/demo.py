"""Demo: every shield leaning back in rows, faces to the camera."""
import math
WORLD = 1.0
SUN = 3.0
GROUND = (0.22, 0.2, 0.18, 1)
LIGHTS = [(2.5, -4.0, 3.0, 700, (1.0, 0.9, 0.75))]
SHOTS = [("level", 6.5, (2.3, -1.6, 0.3)), ("close", 2.6, (0.9, -0.2, 0.4))]
T = ("crude", "common", "fine", "masterwork")


def layout(put):
    # faces (+Y) turned to -Y and tipped back so the game camera sees them
    tip = (math.radians(60), 0, math.radians(180))
    for j, s in enumerate(("round", "heater", "kite", "buckler")):
        for i, t in enumerate(T):
            put("shield_%s_%s" % (s, t), i * 0.95, -j * 1.15, 0.3, tilt=tip)
    for j, s in enumerate(("round", "heater", "kite")):
        put("shield_%s_blackwood" % s, 4.1, -j * 1.15, 0.3, tilt=tip)
        put("shield_%s_hollow_banner" % s, 5.05, -j * 1.15, 0.3, tilt=tip)
