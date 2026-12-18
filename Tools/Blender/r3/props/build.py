"""Builds r3's props in one Blender process, on the Blender-2 section-3 driver (../../Props/newbuild.py: low + high,
baked BaseColor / Normal / Mask / ORM, LOD1 over 2k triangles, previews with the 1.8 m figure, FBX + GLB, report).
    blender.exe --background --factory-startup --python r3/props/build.py -- [piece ...] [--g=<group>] [--norender] [--list]

A piece registered with glass_slot="<material>" gets a second material slot, M_<piece>_Glass, on the faces made of
that material (same baked maps), so the game can swap the glass between lit and dark (MQ-3)."""
import os, sys
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.abspath(os.path.join(HERE, "..", ".."))
for p in (os.path.join(OUT, "_lib"), os.path.join(OUT, "_props"), os.path.join(OUT, "Props"), HERE):
    sys.path.insert(0, p)
import common
import pieces_night  # noqa: F401  (helpers: cart_parts, ground_trim, nail_heads; its own pieces are dropped below)
common.PIECES.clear()
import pieces_misc, pieces_camp, pieces_banners, pieces_mq  # noqa: F401,E401
import mk
import newbuild

_state = {}
_orig_low, _orig_export = mk.build_low, mk.export


def _low(name, parts, *a, **k):
    _state["parts"] = parts
    return _orig_low(name, parts, *a, **k)


def _export(objs, fbx_path, glb_path):
    name = os.path.splitext(os.path.basename(fbx_path))[0]
    gm = common.PIECES.get(name, (None, {}))[1].get("glass_slot")
    if gm:
        glass = {k for k, p in enumerate(_state["parts"]) if p.mat == gm}
        for ob in objs:
            me = ob.data
            if len(me.materials) < 2:
                g = me.materials[0].copy(); g.name = "M_" + name + "_Glass"
                me.materials.append(g)
            at = me.attributes.get("pid")
            vals = [0] * len(me.polygons)
            at.data.foreach_get("value", vals)
            n = 0
            for poly, v in zip(me.polygons, vals):
                poly.material_index = 1 if v in glass else 0
                n += v in glass
            print("GLASS_SLOT", ob.name, n, "faces")
    return _orig_export(objs, fbx_path, glb_path)


mk.build_low, mk.export = _low, _export
newbuild.main(common)
