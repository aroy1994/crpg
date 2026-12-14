"""Demo layout for the house kit: a 4 x 6 m room, cut away on the two near sides, with a roof bay set beside it."""
WORLD = 0.6
SUN = 2.2
GROUND = (0.05, 0.055, 0.045, 1)
LIGHTS = [(0.6, 1.9, 1.3, 260, (1.0, 0.6, 0.3)), (-0.5, -1.0, 2.2, 160, (1.0, 0.75, 0.5))]
SHOTS = [("demo_level", 17, (3.5, -0.5, 1.2)), ("demo_close", 8.5, (0.2, 0.2, 1.2))]


def layout(put):
    for ix in (-1, 1):
        for iy in (-2, 0, 2):
            put("house_floor_plank", ix, iy, -0.06)
    # far walls: +Y side and -X side (outer faces away from the room)
    put("house_wall_window", -1, 3, rot=180); put("house_wall_plain", 1, 3, rot=180)
    put("house_wall_plain_4m", -2, 1, rot=90); put("house_wall_doorway", -2, -2, rot=90)
    # near walls, cut down
    put("house_wall_plain_4m_low", 0, -3); put("house_wall_plain_4m_low", 2, 1, rot=-90); put("house_wall_plain_low", 2, -2, rot=-90)
    put("house_corner_post", -2, 3); put("house_corner_post", 2, 3); put("house_corner_post", -2, -3); put("house_corner_post_low", 2, -3)
    put("house_window_casement", -1, 3, 1.0, rot=180)
    put("house_door_leaf", -2, -2.5, 0.05, rot=60)
    put("house_hearth", 0.6, 2.4, rot=0)
    put("house_stairs_straight", -1.3, -0.3)
    # roof bay, gable end and chimney beside the room
    for y in (-2, 0, 2):
        put("house_roof_gable", 8, y, 3.0)
    put("house_gable_end", 8, -3, 3.0)
    put("house_roof_hip_end", 8, 5, 3.0, rot=180)
    put("house_chimney", 8.9, 0.5, 3.9)
    for y in (-3, -1, 1, 3):
        put("house_wall_plain", 6, y, rot=90); put("house_wall_brick" if y == 1 else "house_wall_wattle" if y == -1 else "house_wall_window", 10, y, rot=-90)
    put("house_wall_plain_4m", 8, -4)
    put("house_shutters", 10.2, 3, 1.0, rot=-90)
    put("house_floor_flagstone", 5, -5, -0.08); put("house_stairs_l", 4.6, 5.5); put("house_ceiling", 5, -2.5, 0); put("house_roof_valley", 14, 0, 0.3); put("house_roof_eave", 13, -5, 0.3); put("house_roof_ridge", 13, 5, 0.2)
