"""Runs build_meshy_character.py for the Batch 9 (AA-1) characters, one after another in one Blender process.

    blender --background --factory-startup --python Tools/Blender/build_meshy_batch.py -- [--only <slug> ...] [--list]

Input: Tools/Meshy/_incoming/Meshy_AI_<Meshy name>_<date>_animate.fbx (rigged FBX from the Meshy website; the "The_"
in front of the name comes and goes). Output per character, all laptop-only (Tools/Meshy/ is git-ignored):
    Tools/Meshy/_built/<slug>/<slug>.fbx, Textures/, <slug>.blend, <slug>.json
and the three-view preview Tools/Blender/Previews/meshy-<slug>.png (committed).
The table is docs/systems/batch-9.md's (Meshy name, slug, height in metres); "skirt" names the cloth fix, if any.
"""
import argparse
import glob
import json
import os
import sys
import traceback

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import build_meshy_character as build  # noqa: E402

REPO = build.REPO
INCOMING = os.path.join(REPO, "Tools", "Meshy", "_incoming")
BUILT = os.path.join(REPO, "Tools", "Meshy", "_built")
PREVIEWS = os.path.join(REPO, "Tools", "Blender", "Previews")

# (Meshy name, slug, height in metres, extra arguments for build_meshy_character.py)
CHARACTERS = [
    ("Grey Sentinel", "matthias-rook", 1.82, ["--skirt"]),
    ("Crimson Vanguard", "wren-ashby", 1.72, []),
    ("Cheerful Tinker", "tobs-underhill", 1.00, []),
    ("Blue Cloak Magistrate", "aurelian-vance", 1.78, ["--skirt"]),
    ("Emerald Matriarch", "elinor-thorne", 1.70, ["--skirt"]),
    ("Weathered Sentinel", "captain-hale", 1.75, []),
    ("Purple Steward", "osric-penn", 1.75, []),
    ("Ravencrest Sentinel", "garrick-vane", 1.80, []),
    ("Crimson Sentinel", "mags-vettel", 1.72, []),
    ("Starbearer", "father-tobin", 1.75, ["--skirt"]),
    ("Ironbraid Matron", "brunna-ironvein", 1.30, []),
    ("Herbalist Matriarch", "elsa-reed", 1.60, ["--skirt"]),
    ("Weathered Wanderer", "hb-cutthroat", 1.75, []),
    ("Eagle Guard", "blackwood-man-at-arms", 1.78, []),
    ("Weathered Wayfarer", "hb-archer", 1.72, []),
    ("Ironclad Sentinel", "town-guard", 1.75, []),
    ("Blacksmith", "dwarf-smith", 1.30, []),
    ("Elder in Rust Armor", "dwarf-miner", 1.28, []),
    ("Weathered Squire", "town-miner", 1.75, []),
    ("Silverleaf Envoy", "elf-scribe", 1.88, []),
    ("Cheerful Baker", "halfling-cook", 1.00, ["--skirt"]),
    ("Jovial Innkeeper", "innkeeper", 1.05, []),
    ("Village Seamstress", "laborer", 1.68, ["--skirt"]),
    ("Humble Elder", "elder", 1.66, []),
    ("Green Vest Woodsman", "carter", 1.80, []),
    ("Frontier Matriarch", "weaver", 1.62, ["--skirt"]),
    ("Green Tunic Traveler", "stable-hand", 1.80, []),
    ("Curly-Haired Adventurer", "courier", 1.68, []),
    ("Weathered Farmhand", "farmhand", 1.75, []),
    ("Medieval Market Woman", "market-trader", 1.65, ["--skirt"]),
    ("Mossbound Knight", "howe-guard", 2.50, []),
]


def find_source(meshy_name):
    stem = meshy_name.replace(" ", "_").replace("-", "_")
    for pattern in (f"Meshy_AI_{stem}_*", f"Meshy_AI_The_{stem}_*"):
        for ext in (".fbx", ".glb"):
            found = sorted(glob.glob(os.path.join(INCOMING, pattern + ext)))
            if found:
                return found[-1]
    return None


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(prog="build_meshy_batch.py")
    parser.add_argument("--only", nargs="*", default=None, help="slugs to build (default: all)")
    parser.add_argument("--list", action="store_true", help="only show which file each character would use")
    parser.add_argument("--no-skirt", action="store_true", help="skip the skirt and coat fixes")
    parser.add_argument("--walk", action="store_true",
                        help="also render every character in a walking pose to _built/<slug>/<slug>-walk.png")
    args = parser.parse_args(argv)

    summary = []
    for meshy_name, slug, height, extra in CHARACTERS:
        if args.only is not None and slug not in args.only:
            continue
        source = find_source(meshy_name)
        if args.list or source is None:
            print("BATCH", slug, height, source or "MISSING")
            if source is None:
                summary.append({"slug": slug, "error": f"no file for '{meshy_name}' in Tools/Meshy/_incoming"})
            continue
        out_dir = os.path.join(BUILT, slug)
        build_args = [source, slug, "--height", str(height), "--out-dir", out_dir,
                      "--preview", os.path.join(PREVIEWS, f"meshy-{slug}.png"), "--preview-jpg", "none",
                      "--blend", os.path.join(out_dir, f"{slug}.blend"),
                      "--report", os.path.join(out_dir, f"{slug}.json")]
        if not args.no_skirt:
            build_args += extra
        if args.walk:
            build_args += ["--pose-preview", os.path.join(out_dir, f"{slug}-walk.png")]
        try:
            result = build.run(build.parse_args(build_args))
            summary.append({"slug": slug, "source": os.path.basename(source), "height_m": result.get("height_m"),
                            "lod_triangles": result.get("lod_triangles"), "bone_count": result.get("bone_count"),
                            "warnings": result.get("warnings")})
        except (Exception, SystemExit) as error:  # one bad file must not stop the other thirty
            traceback.print_exc()
            summary.append({"slug": slug, "source": os.path.basename(source), "error": str(error)})
            print("BATCH FAILED", slug, error)

    if not args.list:
        os.makedirs(BUILT, exist_ok=True)
        path = os.path.join(BUILT, "batch-summary.json")
        previous = []
        if args.only is not None and os.path.exists(path):
            with open(path, encoding="utf-8") as f:
                previous = [row for row in json.load(f) if row["slug"] not in {s["slug"] for s in summary}]
        order = [c[1] for c in CHARACTERS]
        rows = sorted(previous + summary, key=lambda row: order.index(row["slug"]))
        with open(path, "w", encoding="utf-8") as f:
            json.dump(rows, f, indent=2)
        for row in summary:
            print("BATCH", json.dumps(row))


if __name__ == "__main__":
    main()
