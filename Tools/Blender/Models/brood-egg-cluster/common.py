"""Brood-mother egg cluster (C9b). Takes on everything in ../clutter/common.py, then adds the sac, pad and cave-rock
materials. Sacs are opaque, smooth and unlit: nothing inside, no glow, no slime."""
import os, sys

_S = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "clutter")
exec(compile(open(os.path.join(_S, "common.py")).read(), os.path.join(_S, "common.py"), "exec"))
ROOT = os.path.dirname(os.path.abspath(__file__))
PIECES.clear()
_clutter_materials = materials


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.008, ray=0.03, size=1024, ground_ao=True, views=("34", "front", "top")); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def materials():
    _clutter_materials()
    mat_paint("sac", "#E4D9C0", "#C9BB9C", rough=0.58, scale=18.0, bump=0.03, mottle=0.08)
    mat_paint("pad", "#8A7A5C", "#5E5038", rough=0.85, scale=90.0, bump=0.5)
    mk.mat_rock("cave", ("#6F6A60", "#666158", "#7A746A"), wet="#4A3C2C", vein="#5C5246", wet_below=0.06, scale=2.2)
