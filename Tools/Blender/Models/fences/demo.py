"""Demo layout for the fence kit: a run with a corner, a gate and each panel type."""
WORLD = 1.2
SUN = 3.0
GROUND = (0.07, 0.085, 0.04, 1)
LIGHTS = [(9.0, -9.0, 7.0, 5000, (1.0, 0.93, 0.8))]
SHOTS = [("demo_level", 16, (0.0, 0.5, 0.6)), ("demo_close", 7, (-3.0, 2.0, 0.6))]


def layout(put):
    y = -2
    put("fence_post_end", -6, y)
    put("fence_picket_panel", -5, y); put("fence_post", -4, y)
    put("fence_picket_panel", -3, y); put("fence_gate_post", -2.02, y)
    put("fence_gate_single", -1.3, y); put("fence_gate_post", -0.58, y)
    put("fence_picket_panel", 0.4, y); put("fence_post", 1.4, y) 
    put("fence_picket_panel", 2.4, y); put("fence_post_corner", 3.4, y, rot=180)
    put("fence_picket_panel", 3.4, y + 1, rot=90); put("fence_post", 3.4, y + 2)
    # second run: wattle, post-and-rail and the double gate
    y = 2.5
    put("fence_post_round", -6, y); put("fence_wattle_panel", -5, y); put("fence_post_round", -4, y); put("fence_wattle_panel", -3, y); put("fence_post_round", -2, y)
    put("fence_rail_panel", -1, y); put("fence_post_round", 0, y); put("fence_rail_panel", 1, y); put("fence_gate_post", 2, y)
    put("fence_gate_double", 3.58, y); put("fence_gate_post", 5.16, y)
