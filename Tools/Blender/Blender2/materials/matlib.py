"""Loads a library material (or a trim sheet) onto a mesh in Blender, for later workers' renders and bakes.

    import sys; sys.path.insert(0, r"C:/Users/antho/CRPG-blender-out/materials")
    import matlib
    matlib.apply(obj, "plaster_clean")                 # obj's UVs are in metres (as mk.py parts are): repeats every tile
    matlib.apply(obj, "plaster_whitewash")             # the chapel's lime-white wash; damp at V = 0, so UVs start at the ground
    matlib.apply(obj, "slate_roof", mapping="box")     # no UVs needed: box projection in object space (quick renders)
    matlib.apply(obj, "cobbles", uv_scale=(6.28, 3.14))  # UVs not in metres: metres per UV unit, per axis
    v0, v1 = matlib.band("trim_timber", "beam_wide_weathered")   # a trim band's V range (0..1), for UV layout
    matlib.info("cobbles")                             # tile size, files, smoothness ranges (library.json)
    matlib.names()                                     # every material and trim sheet

Maps: BaseColor (sRGB), Normal (OpenGL, +Y up), Mask (R metal, G AO, B curvature, A smoothness), Height.
Box mapping uses the tangent-space normal map without proper tangents: fine for a quick look, not for final bakes.
"""
import os, json
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))


def _lib():
    with open(os.path.join(HERE, "library.json")) as fh:
        lib = json.load(fh)
    p = os.path.join(HERE, "trims.json")
    if os.path.exists(p):
        with open(p) as fh:
            for k, v in json.load(fh).items():
                lib[k] = v
    return lib


def names():
    return sorted(_lib())


def info(name):
    return _lib()[name]


def band(sheet, band_name):
    """(v0, v1) of a trim band in UV space (0 = bottom of the sheet), the half-gutter already inset."""
    b = _lib()[sheet]["bands"][band_name]
    return b["v0"], b["v1"]


def _img(path, colorspace):
    im = bpy.data.images.load(path, check_existing=True)
    im.colorspace_settings.name = colorspace
    if colorspace == "Non-Color":
        im.alpha_mode = "CHANNEL_PACKED"
    return im


def material(name, mapping="uv", uv_scale=(1.0, 1.0), tile_m=None, ao=0.0):
    """Builds (or returns) a Principled material reading the library maps.
    mapping 'uv': UV coordinates times uv_scale are metres; 'box': object coordinates in metres, box-projected.
    ao: how much of the Mask's AO to multiply into the base colour (0 = none; Unity applies AO to indirect light only)."""
    d = info(name)
    tile = float(tile_m or d["tile_m"])
    key = "LIB_%s_%s_%.3f_%.3f" % (name, mapping, uv_scale[0], uv_scale[1])
    if key in bpy.data.materials:
        return bpy.data.materials[key]
    m = bpy.data.materials.new(key); m.use_nodes = True
    nt = m.node_tree; n = nt.nodes; L = nt.links
    n.clear()
    out = n.new("ShaderNodeOutputMaterial"); b = n.new("ShaderNodeBsdfPrincipled")
    L.new(b.outputs[0], out.inputs[0])
    tc = n.new("ShaderNodeTexCoord")
    mp = n.new("ShaderNodeMapping")
    if mapping == "box":
        L.new(tc.outputs["Object"], mp.inputs[0]); mp.inputs["Scale"].default_value = (1 / tile,) * 3
    else:
        L.new(tc.outputs["UV"], mp.inputs[0])
        mp.inputs["Scale"].default_value = (uv_scale[0] / tile, uv_scale[1] / tile, 1)
    f = {k: os.path.join(HERE, v) for k, v in d["files"].items()}
    def tex(key, cs):
        t = n.new("ShaderNodeTexImage"); t.image = _img(f[key], cs); t.interpolation = "Cubic" if key == "Normal" else "Linear"
        if mapping == "box":
            t.projection = "BOX"; t.projection_blend = 0.25
        L.new(mp.outputs[0], t.inputs[0])
        return t
    c = tex("BaseColor", "sRGB"); k = tex("Mask", "Non-Color"); nm_t = tex("Normal", "Non-Color")
    sp = n.new("ShaderNodeSeparateColor"); L.new(k.outputs["Color"], sp.inputs[0])
    if ao > 0:
        mx = n.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"
        mx.inputs[0].default_value = ao
        L.new(c.outputs["Color"], mx.inputs[6]); L.new(sp.outputs[1], mx.inputs[7])
        L.new(mx.outputs[2], b.inputs["Base Color"])
    else:
        L.new(c.outputs["Color"], b.inputs["Base Color"])
    L.new(sp.outputs[0], b.inputs["Metallic"])
    inv = n.new("ShaderNodeMath"); inv.operation = "SUBTRACT"; inv.inputs[0].default_value = 1.0
    L.new(k.outputs["Alpha"], inv.inputs[1]); L.new(inv.outputs[0], b.inputs["Roughness"])
    nm = n.new("ShaderNodeNormalMap"); L.new(nm_t.outputs["Color"], nm.inputs["Color"])
    L.new(nm.outputs[0], b.inputs["Normal"])
    return m


def apply(obj, name, mapping="uv", uv_scale=(1.0, 1.0), slot=None, **kw):
    """Puts the material on obj: replaces all slots, or only slot index `slot`."""
    m = material(name, mapping, uv_scale, **kw)
    if slot is None:
        obj.data.materials.clear(); obj.data.materials.append(m)
    else:
        while len(obj.data.materials) <= slot:
            obj.data.materials.append(None)
        obj.data.materials[slot] = m
    return m
