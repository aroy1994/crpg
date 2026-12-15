"""Prints the NOTES.md piece table from report/*.json (run with Blender's Python)."""
import json, os
HERE = os.path.dirname(os.path.abspath(__file__))
print("| Piece | Old size (x × y × z) | New size | Δ % | Centre old → new (x, z) | Tris old → LOD0 / LOD1 | Materials (slots) |")
print("|---|---|---|---|---|---|---|")
for f in sorted(os.listdir(os.path.join(HERE, "report"))):
    r = json.load(open(os.path.join(HERE, "report", f)))
    o = r["old"]
    s = lambda v: " × ".join("%.2f" % x for x in v)
    print("| %s | %s | %s | %s | %.2f, %.2f → %.2f, %.2f | %d → %s | %s |" % (
        r["name"], s(o["size"]), s(r["size"]), ", ".join("%+.1f" % d for d in r["dev_pct"]), o["centre"][0], o["centre"][1],
        r["centre"][0], r["centre"][1], o["tris"], " / ".join("{:,}".format(t) for t in r["tris"]), ", ".join(r["materials"])))
