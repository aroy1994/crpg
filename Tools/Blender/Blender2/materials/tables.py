"""Prints the material and trim tables for NOTES.md from library.json and trims.json.
blender.exe --background --factory-startup --python materials/tables.py"""
import json, os
HERE = os.path.dirname(os.path.abspath(__file__))
lib = json.load(open(os.path.join(HERE, "library.json")))
trims = json.load(open(os.path.join(HERE, "trims.json")))
print("TABLE_START")
print("| Material | Tile (m) | Smoothness (2% / median / 98%) | Metal (2% / 98%) | Relief (mm) | Used for |")
print("|---|---|---|---|---|---|")
for k, d in lib.items():
    s = d["smooth"]; m = d["metal"]
    print("| `%s` | %g | %.2f / %.2f / %.2f | %.2f / %.2f | %.0f | %s |" % (k, d["tile_m"], s[0], s[1], s[2], m[0], m[2],
                                                                     d["height_m"] * 1000, d["use"]))
for sheet, d in trims.items():
    print()
    print("**%s** (`maps/%s/`): %s" % (sheet, sheet, d["use"]))
    print()
    print("| Band | V range (v0 to v1) | Pixel rows from top | Height (m) | Use |")
    print("|---|---|---|---|---|")
    n = int(d["tile_m"] * d["px_per_m"])
    for b, x in d["bands"].items():
        print("| `%s` | %.4f to %.4f | %d to %d | %.3f | %s |" % (b, x["v0"], x["v1"], n - x["r1"], n - x["r0"], x["height_m"], x["use"]))
print("TABLE_END")
