"""Demo layout for the chapel kit: a 4 m wide nave, three bays long, with the near walls cut down and the roof beside it."""
WORLD = 0.6
SUN = 2.0
GROUND = (0.05, 0.055, 0.045, 1)
LIGHTS = [(0.0, 3.5, 2.0, 420, (1.0, 0.72, 0.42)), (0.0, -3.0, 2.5, 300, (1.0, 0.75, 0.5))]
SHOTS = [("demo_level", 24, (5.0, 0.0, 2.0)), ("demo_close", 11, (0.0, 1.5, 1.5))]


def layout(put):
    for ix in (-1, 1):
        for iy in (-5, -3, -1, 1, 3, 5):
            put("chapel_floor_flagstone", ix, iy, -0.08)
    # far side (-X) full height, near side (+X) cut down
    put("chapel_wall_lancet", -2, 4, rot=90); put("chapel_wall_plain", -2, 0, rot=90); put("chapel_wall_lancet", -2, -4, rot=90)
    put("chapel_wall_plain_low", 2, 4, rot=-90); put("chapel_wall_plain_low", 2, 0, rot=-90); put("chapel_wall_plain_low", 2, -4, rot=-90)
    put("chapel_apse", 0, 6, rot=180)
    put("chapel_wall_plain_2m_low", -1, -6); put("chapel_wall_doorway_low", 1, -6)
    put("chapel_buttress", -2.25, 2, rot=-90); put("chapel_buttress", -2.25, -2, rot=-90)
    put("chapel_altar", 0, 5.6); put("chapel_sun_relief", 0, 5.17, 0.7)
    put("chapel_candle_stand", -1.2, 5.2); put("chapel_candle_stand", 1.2, 5.2)
    put("chapel_lectern", 1.0, 3.4, rot=200); put("chapel_font", -1.0, -4.6); put("chapel_offering_table", 1.0, -4.7, rot=90)
    for y in (-2.6, -1.4, -0.2, 1.0, 2.2):
        put("chapel_pew", 0.0 if False else -0.95, y, rot=180); 
    # beside it: a roofed bay with the arcade, door wall, turret
    for y in (-2, 2):
        put("chapel_roof_truss_bay", 10, y, 4.5)
        put("chapel_wall_plain", 8, y, rot=90); put("chapel_wall_lancet", 12, y, rot=-90)
    put("chapel_arcade_bay", 10, -4)
    put("chapel_apse", 10, 4, rot=180); put("chapel_apse_roof", 10, 4, 4.5, rot=180)
    put("chapel_bell_turret", 10, -2, 6.6)
    put("chapel_wall_doorway", 5.5, -5); put("chapel_door", 4.92, -5.03, 0.2, rot=-35); put("chapel_wall_plain_2m", 5.5, 5)
