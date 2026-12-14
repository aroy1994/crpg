"""Demo: the two wayside stones turned toward the camera, with the small Skarn artifacts laid out in front. The demo
ground sits at the bottom of the turf skirts (0.06 below the pivots), so the small pieces are lowered to meet it."""
WORLD = 0.7
SUN = 2.6
GROUND = (0.17, 0.19, 0.13, 1)
LIGHTS = [(1.6, -2.2, 1.6, 260, (1.0, 0.9, 0.78))]
SHOTS = [("level", 3.4, (0.6, -0.3, 0.75)), ("close", 1.5, (0.85, -0.95, 0.12))]


def layout(put):
    put("skarn_wayside_stone_a", 0.0, 0.0, rot=45)
    put("skarn_wayside_stone_b", 1.25, 0.25, rot=45)
    put("skarn_drinking_horn", 0.25, -0.85, -0.005, rot=60)
    put("skarn_axe_head", 0.8, -0.7, -0.042, tilt=(-1.5708, 0, 0.35))
    put("skarn_bone_comb", 1.05, -1.05, -0.055, tilt=(-1.5708, 0, 0.52))
    put("skarn_stave_head", 1.4, -0.65, -0.06, rot=45)
    put("skarn_triskele_amulet", 0.55, -1.05, -0.056, tilt=(-1.5708, 0, 0.7))
    put("skarn_story_stone", 1.5, -1.0, -0.06, rot=45)
