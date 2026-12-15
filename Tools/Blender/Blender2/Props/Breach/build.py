"""The mended ward stones (Blender-2 section 3, "The Breach"): built on the Elder set's own pipeline
(../../Elder/elderlib.py, shapes.py, pieces.py: imported, not copied, so they match the whole, cracked and broken
stones exactly), with the same slots (elder_stone, elder_detail, elder_glow, elder_frost), metric UVs, `wear` colours,
export axes and preview panels. Whole / cracked / broken already exist in ../../Elder (ward_stone_whole, _cracked,
_shattered, and the hero pair); this adds the fourth state.

Mended (docs/story/choices-and-flags.md, M6_WardChoice: "Set the halves together and close the ring"; the epilogue's
"a thing can be mended and still be open"): the two halves set back together on the old foot, the ring channels lit
again, the closed ring whole over the join; the break stays as a jagged dark seam down the front, over the shoulder and
down the back, and round the line where the top was sheared, with a thread of ward-light along it. Two small patches
of frost are left fading at the foot.

    blender.exe --background --factory-startup --python Props/Breach/build.py -- [piece ...] [--norender]
"""
import sys; sys.dont_write_bytecode = True
import os, json, math, random, time
HERE = os.path.dirname(os.path.abspath(__file__))
PROPS = os.path.dirname(HERE)
ELDER = os.path.join(os.path.dirname(PROPS), "Elder")
sys.path.insert(0, ELDER)
import bpy  # noqa: E402
import elderlib as tl  # noqa: E402
import shapes as S  # noqa: E402
import pieces as E  # noqa: E402
from shapes import STONE, GLOW, FROST, FRACT  # noqa: E402

PIECES = {}


def piece(fn):
    PIECES[fn.__name__] = fn
    return fn


def _seam_path(rng, phi0, z0, z1, n, s, amp=6.0):
    """A jagged break line up the egg at bearing phi0 (radians), z from z0 to z1 (metres, already scaled)."""
    path = []
    for i in range(n):
        z = z0 + (z1 - z0) * i / (n - 1)
        path.append((phi0 + math.radians(amp * math.sin(i * 1.7) + rng.uniform(-amp * 0.6, amp * 0.6)), z))
    return path


def mended_seams(g, s, seed):
    """The scar of the break laid over the intact egg: a dark fracture strip with a thin ward-light thread inside it,
    down the front (-y) and the back (+y), where the halves split, and round the shoulder where the top came off."""
    surf = E._egg_surf(s)
    rng = random.Random(seed)
    n = 22 if g.lod0 else 12
    for phi0 in (-math.pi / 2, math.pi / 2):
        path = _seam_path(rng, phi0, 0.13 * s, 1.74 * s, n, s)
        wid = [(0.022 + 0.018 * abs(math.sin(i * 2.3))) * s for i in range(n)]
        S.surface_strip(g, path, wid, FRACT, surf, lift=0.0015)
        S.surface_strip(g, path, [w * 0.28 for w in wid], GLOW, surf, lift=0.0021)
    m = 40 if g.lod0 else 20
    ring = [(2 * math.pi * i / (m - 1), (1.6 + 0.022 * math.sin(2 * math.pi * i / (m - 1) * 3 + 0.7) + rng.uniform(-0.004, 0.004)) * s) for i in range(m)]
    wid = [(0.018 + 0.012 * abs(math.sin(i * 1.3))) * s for i in range(m)]
    S.surface_strip(g, ring, wid, FRACT, surf, lift=0.0015)
    S.surface_strip(g, ring, [w * 0.28 for w in wid], GLOW, surf, lift=0.0021)


def ward_stone_mended_at(g, s=1.0, floor_z=0.0):
    n = E.segs(g, 32)
    # the stone stands at z = 0 as Elder's ward_stone() places it (on the hero's dais its foot is sunk in the dais);
    # E.ward_body is Elder's worked standing stone with worn channel lips and chipped edges
    E.ward_body(g, s, GLOW, n)
    mended_seams(g, s, 31)
    E._sign_on_egg(g, s, GLOW)          # the closed ring, whole again, over the join
    for k, (t, r) in enumerate(((0.6, 0.12), (3.9, 0.09))):
        S.frost_patch(g, (0.8 * s * math.cos(t), 0.8 * s * math.sin(t), floor_z), r * s, 70 + k)


@piece
def ward_stone_mended(g):
    """ward_stone_shattered's halves set back together (same foot and egg as ward_stone_whole): ring channels lit,
    the closed ring whole over a ward-lit seam."""
    ward_stone_mended_at(g, 1.0)


@piece
def ward_stone_hero_mended(g):
    """The M6 stone after the player mends it (ward_stone_hero_broken's state after M6_Mend): the dais rings lit
    again, the 1.5x egg made whole with its seams showing. (../../Elder's ward_stone_hero is the same stone never
    broken.)"""
    E._dais(g, GLOW)
    ward_stone_mended_at(g, 1.5, floor_z=0.12)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    render = "--norender" not in args
    names = [a for a in args if not a.startswith("--")] or list(PIECES)
    for name in names:
        t0 = time.time()
        bpy.ops.wm.read_factory_settings(use_empty=True)
        g = tl.Geo(lod=0, seed=sum(map(ord, name)))
        PIECES[name](g)
        lod0 = tl.to_object(g, name)
        objs = [lod0]
        if tl.tri_count(lod0) > 2000:
            g1 = tl.Geo(lod=1, seed=sum(map(ord, name)))
            PIECES[name](g1)
            lod1 = tl.to_object(g1, name + "_LOD1")
            lod0.name = lod0.data.name = name + "_LOD0"
            objs.append(lod1)
        lo, hi = tl.bounds([lod0])
        size = [hi.x - lo.x, hi.z - lo.z, hi.y - lo.y]
        tl.export_fbx(objs, os.path.join(PROPS, "fbx", name + ".fbx"))
        slots = [m.name for m in lod0.data.materials]
        if render:
            for o in objs[1:]:
                o.hide_render = True
            tl.swap_render_materials(lod0, True)
            tl.render_preview(name, lod0, os.path.join(PROPS, "previews", name + ".png"))
            tl.swap_render_materials(lod0, False)
            if len(objs) > 1:
                lod0.hide_render = True; objs[1].hide_render = False
                tl.swap_render_materials(objs[1], True)
                tl.render_preview(name + "_LOD1", objs[1], os.path.join(PROPS, "review", name + "_LOD1.png"))
                tl.swap_render_materials(objs[1], False)
        rep = dict(name=name, set="Props", group="breach", tris=[tl.tri_count(o) for o in objs], size_u=[round(x, 3) for x in size],
                   lowest=round(lo.z, 3), centre=[round((hi.x + lo.x) / 2, 3), round((hi.y + lo.y) / 2, 3)], materials=slots,
                   maps="Elder library + elder_detail atlas (../../Elder/maps)", seconds=round(time.time() - t0))
        os.makedirs(os.path.join(PROPS, "report"), exist_ok=True)
        json.dump(rep, open(os.path.join(PROPS, "report", name + ".json"), "w"), indent=1)
        print("DONE", json.dumps(rep))


main()
