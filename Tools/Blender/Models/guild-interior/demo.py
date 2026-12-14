"""Demo layout for the guild hall kit: a 6 x 12 m hall with the near walls cut down, and a roofed bay beside it."""
WORLD = 0.6
SUN = 2.0
GROUND = (0.05, 0.055, 0.045, 1)
LIGHTS = [(0.0, 0.0, 2.4, 500, (1.0, 0.72, 0.42)), (-1.5, 4.5, 1.2, 250, (1.0, 0.6, 0.3))]
SHOTS = [("demo_level", 26, (6.0, 0.0, 2.0)), ("demo_close", 12, (-0.5, 2.0, 1.5))]


def layout(put):
    for ix in (-2, 0, 2):
        for iy in (-5, -3, -1, 1, 3, 5):
            put("guild_floor_plank", ix, iy, -0.06)
    put("guild_wall_window", -3, 4, rot=90); put("guild_wall_plain", -3, 0, rot=90); put("guild_wall_window", -3, -4, rot=90)
    for y in (4, 0, -4):
        put("guild_wall_plain_low", 3, y, rot=-90)
    put("guild_wall_plain", -1, 6, rot=180); put("guild_wall_plain_2m", 2, 6, rot=180)
    put("guild_wall_door_low", -1, -6); put("guild_wall_plain_2m_low", 2, -6)
    put("guild_hearth", -1, 5.3)
    put("guild_stairs", -2.1, 0.58, rot=180)
    put("guild_column", 0, -2); put("guild_column", 0, 2)
    put("guild_trestle_table", 1.3, 1.5, rot=90); put("guild_bench", 0.55, 1.5, rot=90); put("guild_bench", 2.05, 1.5, rot=90)
    put("guild_master_chair", 1.3, 3.9, rot=0)
    # beside it: two roofed bays with trusses, a door wall with both leaves
    for y in (-2, 2):
        put("guild_roof_bay", 13, y, 4.0)
        put("guild_wall_plain", 10, y, rot=90); put("guild_wall_window", 16, y, rot=-90)
    for y in (-4, 0, 4):
        put("guild_roof_truss", 13, y, 4.0)
    put("guild_wall_door", 7, -6); put("guild_door_leaf", 6.0, -6.2, 0.06, rot=-70); put("guild_dais", 8, 5.5)
