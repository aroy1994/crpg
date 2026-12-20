"""QB-4 (Batch 16) story props: the Blender-2 section-3 prop pipeline (../Props/common.py: the clutter kit's helpers and
painted materials) plus the few materials these pieces need. Same driver as r3/props (../Props/newbuild.py: low + high,
baked BaseColor / Normal / Mask / ORM, previews with the 1.8 m figure, FBX + GLB).

Blender: Z up, a piece's front faces -Y (Unity +Z). Pivots on the base centre unless a piece's docstring says otherwise."""
import os, sys
sys.dont_write_bytecode = True
_QB_HERE = os.path.dirname(os.path.abspath(__file__))
_QB_PROPSSET = os.path.abspath(os.path.join(_QB_HERE, "..", "Props"))
__file__ = os.path.join(_QB_PROPSSET, "common.py")          # Props/common.py finds ../_props from its own path
exec(compile(open(__file__).read(), __file__, "exec"))
__file__ = os.path.join(_QB_HERE, "common.py")
ROOT = _QB_HERE
SET = "QbStory"
_props_set_materials = materials


def materials():
    _props_set_materials()
    # Wendel's Day bunting (dell-valley.md: red and yellow), a month of rain on it: dull, darker where it holds water.
    mat_paint("bunting_red", "#7E342A", "#4E1F19", rough=0.96, scale=240.0, bump=0.45)
    mat_paint("bunting_yellow", "#A88A3E", "#6E5A2A", rough=0.96, scale=240.0, bump=0.45)
    mat_paint("linen_black", "#1E1D1F", "#0E0E10", rough=0.93, scale=240.0, bump=0.45)
    mat_paint("millgrit", "#8C877C", "#5C574E", rough=0.9, scale=70.0, bump=0.9, bump_dist=0.004)   # a worn runner stone
    mat_paint("lichen", "#7A8458", "#4E5636", rough=0.95, scale=90.0, bump=0.5)
    mat_paint("mud_wet", "#4A3A2A", "#2A2018", rough=0.6, scale=40.0, bump=0.7, bump_dist=0.005)
