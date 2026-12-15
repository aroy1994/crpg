"""Builds Nature pieces: fit to the old piece's bounds, bake (bark / rock / log / puddle), assemble with the colour
attribute, LODs, preview, FBX, report.

    blender.exe --background --factory-startup --python Nature/build.py -- <piece> [...] [--norender] [--lods]
"""
import os, sys, re, json, time
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import numpy as np  # noqa: E402
import natlib as nl  # noqa: E402
import pieces  # noqa: E402
mk = nl.mk

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
render = "--norender" not in args
ALL = list(pieces.FOLIAGE) + list(pieces.CLUMPS) + list(pieces.SOLID)
names = [a for a in args if not a.startswith("--")] or ALL
BAKE_SIZE = {"boulder": 1024, "rock_b": 1024, "rock_a": 512, "rock_c": 512, "log": 1024, "stump": 1024, "mud_puddle": 1024}
BARK_KINDS = {"bark_oak": "oak", "bark_birch": "birch", "bark_birch_twig": "birch_twig", "bark_pine": "pine",
              "bark_pine_twig": "pine_twig", "bark_bush": "bush"}


def old_sizes():
    out = {}
    txt = open(os.path.join(os.path.dirname(HERE), "old_sizes.md"), encoding="utf-8").read()
    sec = txt.split("## Nature")[1].split("## ")[0]
    for m in re.finditer(r"\| (\w+) \| ([\d.]+) × ([\d.]+) × ([\d.]+) \| ([-\d.]+) \| ([-\d.]+), ([-\d.]+) \| (\d+)", sec):
        out[m.group(1)] = dict(size=[float(m.group(i)) for i in (2, 3, 4)], lowest=float(m.group(5)),
                               centre=[float(m.group(6)), float(m.group(7))], tris=int(m.group(8)))
    return out


OLD = old_sizes()


def target_of(name):
    u = OLD[name]["size"] if name in OLD else pieces.NEW_SIZES[name]
    return np.array([u[0], u[2], u[1]])          # Blender x, y (depth), z (up)


def fit(fn, tgt):
    """Scales the layout until the bounds match the old piece; keeps the best try (the clump layout shifts a little
    with the scale, so it need not converge exactly)."""
    s = np.ones(3)
    best = None
    for it in range(16):
        plan = fn(s)
        lo, hi = plan.bounds()
        size = hi - lo
        err = float(np.max(np.abs(size / tgt - 1)))
        if best is None or err < best[0]:
            best = (err, s.copy())
        if err < 0.01:
            break
        s = s * np.clip(tgt / size, 0.6, 1.6) ** (1.0 if it < 6 else 0.6)
    s = best[1]
    return fn(s), s


def foliage(name, fn, tex_dir):
    plan, s = fit(fn, target_of(name))
    groups, slots, previews = {0: [], 1: [], 2: []}, [], []
    bark_files = None
    if plan.branches:
        for mname, kind in BARK_KINDS.items():
            nl.mat_bark(mname, kind)
        parts = [nl.branch_part(m, b, sides, kind, 17 + i, lo_step=step) for i, (b, m, sides, kind, step) in enumerate(plan.branches)]
        low, bark_files, hp = nl.bake_bark(name + "_bark", parts, plan.bark_size, tex_dir)
        sampler = nl.skeleton_sampler([b for b, *_ in plan.branches], plan.plen_max)
        slots.append(name + "_bark")
        P, U, N, C = nl.corners_from_object(low, sampler)
        C[:, :, 2] = 0.0
        groups[0].append((P, U, N, C, 0))
        for lvl, ratio in ((1, 0.5), (2, 0.22)):
            d = nl.decimate(low, ratio)
            P, U, N, C = nl.corners_from_object(d, sampler); C[:, :, 2] = 0.0
            groups[lvl].append((P, U, N, C, 0))
            bpy.data.objects.remove(d, do_unlink=True)
        bpy.data.objects.remove(low, do_unlink=True)
    fslot = len(slots); slots.append(nl.ATLAS)
    cards = plan.cards
    n = cards.count()
    rng = np.random.default_rng(5)
    order = rng.permutation(n)
    groups[0].append(cards.corners() + (fslot,))
    groups[1].append(cards.corners(sorted(order[: int(n * 0.55)]), 1.3) + (fslot,))
    groups[2].append(cards.corners(sorted(order[: int(n * 0.3)]), 1.75) + (fslot,))
    def tris(g):
        return sum(len(x[0]) for x in g)
    t0 = tris(groups[0])
    levels = [0] + ([1] if t0 > 2000 else []) + ([2] if t0 > 5000 else [])
    objs = []
    for lvl in levels:
        nm = name if len(levels) == 1 else "%s_LOD%d" % (name, lvl)
        objs.append(nl.assemble(nm, groups[lvl], "sway", slots))
    pm = []
    for sl in slots:
        pm.append(nl.preview_material(sl, nl.atlas_files(), alpha_clip=True) if sl == nl.ATLAS else nl.preview_material(sl, bark_files))
    return objs, pm, "sway", dict(scale=[round(float(x), 3) for x in s], cards=n,
                                  bark_tris=tris([g for g in groups[0] if g[4] == 0] if plan.branches else []))


def solid(name, tex_dir):
    nl.mat_fieldstone("fieldstone"); nl.mat_endgrain("endgrain"); nl.mat_puddle("puddle"); nl.mat_bark("bark_oak", "oak")
    parts = pieces.SOLID[name]()
    low = mk.build_low(name, parts)
    highs = mk.build_high(name, parts)
    lo, hi = mk._bounds([low])
    bpy.ops.mesh.primitive_plane_add(size=float(max(hi[0] - lo[0], hi[1] - lo[1])) * 3 + 2, location=(0, 0, -0.002))
    ground = bpy.context.active_object; ground.hide_render = True
    rocky = name.startswith("rock") or name == "boulder"
    cage = max(0.03, 0.045 * float(max(hi - lo))) if rocky else 0.04     # the low hull sits inside the faceted high poly
    files = mk.bake_textures(name, low, highs, tex_dir, BAKE_SIZE[name], cage=cage, ray=cage * 2.5, ground=ground)
    bpy.data.objects.remove(ground, do_unlink=True)
    for h in highs:
        bpy.data.objects.remove(h, do_unlink=True)
    rock = name.startswith("rock") or name == "boulder"
    attr = "wear" if rock else None
    P, U, N, C = nl.corners_from_object(low, pieces.rock_wear if rock else None)
    ob = nl.assemble(name, [(P, U, N, C, 0)], attr, [name])
    bpy.data.objects.remove(low, do_unlink=True)
    pm = [nl.preview_material(name, files, wear=rock)]
    return [ob], pm, attr, {}


for name in names:
    t0 = time.time()
    mk.reset()
    tex_dir = os.path.join(HERE, "maps", name)
    if name in pieces.FOLIAGE:
        objs, pm, attr, extra = foliage(name, pieces.FOLIAGE[name], tex_dir)
    elif name in pieces.CLUMPS:
        objs, pm, attr, extra = foliage(name, pieces.CLUMPS[name], tex_dir)
    else:
        objs, pm, attr, extra = solid(name, tex_dir)
    lod0 = objs[0]
    lo, hi = nl.bounds([lod0])
    size = [hi.x - lo.x, hi.z - lo.z, hi.y - lo.y]
    centre = [(hi.x + lo.x) / 2, (hi.y + lo.y) / 2]
    old = OLD.get(name)
    ref = old["size"] if old else list(pieces.NEW_SIZES[name])
    dev = [round((a - b) / b * 100, 1) for a, b in zip(size, ref)]
    nl.export_fbx(objs, os.path.join(HERE, "fbx", name + ".fbx"))
    if render:
        for o in objs[1:]:
            o.hide_render = True
        nl.render_preview(name, lod0, os.path.join(HERE, "previews", name + ".png"), pm, attr or "none", res=800 if name.startswith("tree") else 640)
        if "--lods" in args and len(objs) > 1:
            for o in objs:
                o.hide_render = True
            for o in objs[1:]:
                o.hide_render = False
                nl.render_preview(o.name, o, os.path.join(HERE, "review", o.name + ".png"), pm, attr or "none")
                o.hide_render = True
    rep = dict(name=name, tris=[nl.tri_count(o) for o in objs], size=[round(x, 3) for x in size], lowest=round(lo.z, 3),
               centre=[round(x, 3) for x in centre], old=old, ref_size=ref, dev_pct=dev,
               materials=[m.name for m in lod0.data.materials], attribute=attr, seconds=round(time.time() - t0))
    rep.update(extra)
    os.makedirs(os.path.join(HERE, "report"), exist_ok=True)
    json.dump(rep, open(os.path.join(HERE, "report", name + ".json"), "w"), indent=1)
    flag = "OK " if max(abs(d) for d in dev) <= 5 else "OFF"
    print("DONE %s %-13s tris %s size %s ref %s dev %s low %.2f centre %s old %s %s" % (
        flag, name, rep["tris"], rep["size"], ref, dev, lo.z, rep["centre"], old and old["centre"], extra), flush=True)
