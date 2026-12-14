"""Demo: the three clusters and a loose sac on a dark cave floor, under a low warm light.
Positions are (u, v) = (screen right, screen up) for the demo camera, which looks in from +X / -Y."""
WORLD = 0.5
SUN = 1.8
GROUND_Z = 0.0
GROUND = (0.12, 0.11, 0.1, 1)
LIGHTS = [(0.6, -1.2, 1.4, 120, (1.0, 0.85, 0.65))]
K = 0.7071
P = lambda u, v: ((u - v) * K, (u + v) * K)
SHOTS = [("level", 4.2, P(0.0, 0.1) + (0.35,)), ("close", 1.8, P(-0.1, -0.3) + (0.3,))]


def layout(put):
    put("egg_cluster_large", *P(0.75, 0.75), 0.0, rot=45)
    put("egg_cluster_medium", *P(-0.55, -0.1), 0.0, rot=45)
    put("egg_cluster_small", *P(0.55, -0.75), 0.0, rot=45)
    put("egg_sac", *P(-1.25, 0.75), 0.0, rot=45)
    put("egg_sac", *P(-1.0, 0.95), 0.0, rot=160)
