"""Demo: the two shrines and the plaque post in a row, the post sign beside them, the wall sign and loose plates in front."""
WORLD = 0.7
SUN = 2.5
GROUND = (0.17, 0.18, 0.13, 1)
LIGHTS = [(2.0, -4.0, 3.0, 900, (1.0, 0.85, 0.65))]
SHOTS = [("level", 11.0, (3.0, 0.0, 1.2)), ("shrines", 6.0, (0.3, 0.0, 1.3)), ("signs", 4.5, (6.3, 0.0, 1.3))]


def layout(put):
    put("sun_shrine_small", -1.8, 0.0, rot=45)
    put("sun_shrine_large", 1.4, 0.0, rot=45)
    put("sun_plaque_post", 4.2, 0.0, rot=45)
    put("guild_sign_post", 5.6, 0.0, rot=45)
    put("guild_sign_wall", 7.6, 0.0, 2.2, rot=45)
    put("guild_emblem_plate", 7.2, -1.2, 0.3, rot=45)
    put("sun_emblem", 4.6, -1.4, 0.55, rot=45)
