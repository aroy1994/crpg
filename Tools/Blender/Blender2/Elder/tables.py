"""Prints the NOTES.md piece table from report/<piece>.json (run with Blender's Python or any Python 3)."""
import json, os, sys
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
ORDER = ["elder_wall_panel", "elder_wall_cartouche", "elder_wall_script", "elder_wall_block", "elder_floor_rings",
         "elder_floor_rings_cracked", "elder_pillar", "elder_pillar_broken", "elder_arch", "elder_sealed_door",
         "elder_door_open", "warden_alcove", "dark_well", "ward_stone_whole", "ward_stone_cracked",
         "ward_stone_shattered", "ward_stone_hero", "ward_stone_hero_broken", "breach_edge"]
print("| Piece | Old size (x × y × z) | New size | Δ % | Lowest old → new | Centre old → new (x, z) | Tris old → LOD0 / LOD1 | Slots |")
print("|---|---|---|---|---|---|---|---|")
tot = 0
for n in ORDER:
    r = json.load(open(os.path.join(HERE, "report", n + ".json")))
    o = r["old"]
    f = lambda v: " × ".join("%.2f" % x for x in v)
    tris = " / ".join("{:,}".format(t) for t in r["tris"])
    tot += r["tris"][0]
    print("| %s | %s | %s | %s | %.2f → %.2f | %.2f, %.2f → %.2f, %.2f | %d → %s | %s |" % (
        n, f(o["size"]), f(r["size"]), ", ".join("%+.1f" % d for d in r["dev_pct"]), o["lowest"], r["lowest"],
        o["centre"][0], o["centre"][1], r["centre"][0], r["centre"][1], o["tris"], tris, ", ".join(r["materials"])))
print("\nLOD0 total: {:,}".format(tot))
