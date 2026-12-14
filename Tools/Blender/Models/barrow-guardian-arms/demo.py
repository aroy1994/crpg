"""Demo: the guardian's sword lying beside its shield."""
import math
WORLD = 1.0
SUN = 3.0
GROUND = (0.22, 0.2, 0.18, 1)
LIGHTS = [(0.5, -2.0, 2.5, 500, (1.0, 0.9, 0.75))]
SHOTS = [("level", 2.6, (0.3, 0.1, 0.2)), ("close", 1.3, (0.75, 0.2, 0.05))]


def layout(put):
    put("guardian_shield", -0.2, 0.2, 0.42, tilt=(math.radians(60), 0, math.radians(180)))
    put("guardian_sword", 0.75, -0.1, 0.035)
