"""r3 props: the Blender-2 section-3 prop pipeline (../../Props/common.py: the 14 December clutter kit's helpers and
painted materials, the 2.6 outdoor materials, section 3's paints) plus this pass's materials.

Blender: Z up, a piece's front faces -Y. Pivots on the base centre unless the piece's docstring says otherwise."""
import os, sys
sys.dont_write_bytecode = True
_R3_HERE = os.path.dirname(os.path.abspath(__file__))
_R3_PROPSSET = os.path.abspath(os.path.join(_R3_HERE, "..", "..", "Props"))
__file__ = os.path.join(_R3_PROPSSET, "common.py")          # Props/common.py finds ../_props from its own path
exec(compile(open(__file__).read(), __file__, "exec"))
__file__ = os.path.join(_R3_HERE, "common.py")
ROOT = _R3_HERE
SET = "r3"
_props_set_materials = materials


def materials():
    _props_set_materials()
    mk.mat_wood("ashwood", "#9A7C56", dark=0.5, light=1.35)                        # spear shafts, tool handles
    mk.mat_iron("steel", "#6E706E", rust=0.25, metal=0.85, rough=0.5, pitting=0.5)  # spear heads, razor
    mk.mat_iron("mirror_steel", "#A8AAA6", rust=0.05, metal=1.0, rough=0.18, pitting=0.15)
    mat_paint("oven_clay", "#88725A", "#5E4C3A", rough=0.92, scale=30.0, bump=0.8, bump_dist=0.006)
    mat_paint("soot", "#262220", "#3A3430", rough=0.95, scale=60.0, bump=0.4)
    mat_paint("broomtwig", "#7A5A3A", "#4A3424", rough=0.9, scale=200.0, bump=0.8, bump_dist=0.003)
    mat_paint("mopstring", "#B4AC98", "#7E7664", rough=0.97, scale=220.0, bump=0.7, bump_dist=0.003)
    mat_paint("horn", "#5A4636", "#2E241C", rough=0.45, scale=90.0, bump=0.1)
    mat_paint("toy_paint_red", "#8A3424", "#5A2018", rough=0.8, scale=80.0, bump=0.15)
    mat_paint("toy_paint_cream", "#D6C8A2", "#A8986E", rough=0.8, scale=80.0, bump=0.15)
    mat_paint("wool_brown", "#5E4430", "#3A2A1E", rough=0.97, scale=260.0, bump=0.6)
    mat_paint("company_grey", "#7C7C76", "#5A5A54", rough=0.96, scale=220.0, bump=0.45)   # undyed field grey, no red
    mat_paint("company_white", "#DAD6C8", "#B0AA98", rough=0.95, scale=220.0, bump=0.35)
    mat_paint("banner_red_faded", "#7A3A2C", "#4E2219", rough=0.96, scale=220.0, bump=0.45)
    mat_paint("company_grey_pale", "#908E86", "#6C6A62", rough=0.96, scale=220.0, bump=0.4)   # where the old colours were unpicked
    mat_paint("banner_red_hem", "#4A221A", "#2E1510", rough=0.97, scale=220.0, bump=0.5)      # the hacked edge, frayed and dirty
    mat_paint("earth", "#4E3E2C", "#33281C", rough=0.98, scale=40.0, bump=0.8, bump_dist=0.005)
    mk.mat_glass("lamp_horn", "#B97122")                                            # lantern horn panes: the only glow
    mat_paint("memorial_paint", "#2C302B", "#1C201C", rough=0.78, scale=80.0, bump=0.15)  # the memorial board's dark paint
    mat_paint("slate_b", "#363B40", "#55595C", rough=0.82, scale=50.0, bump=0.5)      # lychgate slates: a darker, bluer stone
    mat_paint("slate_c", "#4A4842", "#6E6A60", rough=0.85, scale=50.0, bump=0.5)      # and a browner, lichened one
