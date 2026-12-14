"""Demo: the Sun artifacts in a row, turned toward the camera; the censer and pendant hang as if from hooks."""
WORLD = 0.8
SUN = 2.5
GROUND = (0.2, 0.19, 0.17, 1)
LIGHTS = [(0.6, -1.0, 1.2, 120, (1.0, 0.9, 0.75))]
SHOTS = [("level", 1.6, (0.55, 0.0, 0.15)), ("close", 0.9, (0.25, 0.0, 0.15))]


def layout(put):
    put("sun_casket", 0.0, 0.0, rot=45)
    put("sun_chalice", 0.32, 0.0, rot=45)
    put("sun_plaque_standing", 0.6, 0.0, rot=45)
    put("sun_censer", 0.92, 0.0, 0.452, rot=45)
    put("sun_pendant", 1.15, 0.0, 0.34, rot=45)
    put("sun_staff_finial", 0.3, -0.35, 0.03, rot=45)
