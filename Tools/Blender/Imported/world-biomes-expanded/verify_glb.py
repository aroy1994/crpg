"""verify_glb.py (world-biomes-expanded copy) - re-import every exported GLB/FBX headless and audit:
tris, GLB verts, degenerate tris (<1e-6 m^2), flipped shells (signed volume after merging UV-seam splits), UV range, TANGENT attribute,
embedded non-blank 512x512 colour + normal maps, violet pixel fraction on colour maps and renders, pivots/bounds.
Run: /workspace/tools/blender --background --factory-startup --threads 4 --python verify_glb.py -- <kit_root>"""
import bpy, bmesh, os, sys, json, struct, glob, colorsys
import numpy as np
from mathutils import Vector
root = sys.argv[sys.argv.index("--") + 1]
out = {}

def violet_frac(px):
    rgb = px[:, :3]; mx = rgb.max(1); mn = rgb.min(1); d = mx - mn + 1e-9
    r, g, b = rgb[:, 0], rgb[:, 1], rgb[:, 2]
    h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    s = d / (mx + 1e-9)
    m = (h >= 255) & (h <= 330) & (s > 0.2) & (mx > 0.06)
    return float(m.mean())

def img_stats(img):
    w, h = img.size; a = np.empty(w * h * 4, dtype=np.float32); img.pixels.foreach_get(a); a = a.reshape(-1, 4)
    return [w, h], float(a[:, :3].std()), violet_frac(a)

def shells_flipped(obs):
    fl = 0; n = 0
    for o in obs:
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)
        bm.faces.ensure_lookup_table(); seen = set()
        for f in bm.faces:
            if f.index in seen: continue
            st = [f]; comp = []; seen.add(f.index)
            while st:
                g = st.pop(); comp.append(g)
                for e in g.edges:
                    for k in e.link_faces:
                        if k.index not in seen: seen.add(k.index); st.append(k)
            vs = [v.co for g in comp for v in g.verts]; c = sum(vs, Vector()) / len(vs); vol = 0.0
            for g in comp:
                p = [v.co - c for v in g.verts]
                for i in range(1, len(p) - 1): vol += p[0].dot(p[i].cross(p[i + 1])) / 6
            n += 1; fl += vol < 0
        bm.free()
    return n, fl


def normal_dev(img):
    w, h = img.size; a = np.empty(w * h * 4, dtype=np.float32); img.pixels.foreach_get(a); a = a.reshape(-1, 4)[:, :3]
    d = np.abs(a - np.array([128 / 255, 128 / 255, 1.0])) * 255
    n = a * 2 - 1; tilt = np.degrees(np.arctan2(np.sqrt(n[:, 0] ** 2 + n[:, 1] ** 2), np.clip(n[:, 2], 1e-6, None)))
    return round(float(d.max()), 1), round(float(d[:, :2].mean()), 2), round(float(tilt.mean()), 2)

def dup_check(obs):
    dt = de = 0
    for o in obs:
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-7); bm.verts.index_update()
        ft = set(); ed = set()
        for f in bm.faces:
            k = tuple(sorted(v.index for v in f.verts))
            if k in ft: dt += 1
            ft.add(k)
            vs = [v.index for v in f.verts]
            for i in range(len(vs)):
                e = (vs[i], vs[(i + 1) % len(vs)])
                if e in ed: de += 1
                ed.add(e)
        bm.free()
    return dt, de

for f in sorted(glob.glob(os.path.join(root, "exports", "*.glb"))):
    data = open(f, "rb").read(); jl = struct.unpack("<I", data[12:16])[0]; J = json.loads(data[20:20 + jl])
    gv = gt = 0; uv_ok = True; tan_ok = True
    for me in J["meshes"]:
        for pr in me["primitives"]:
            gv += J["accessors"][pr["attributes"]["POSITION"]]["count"]; gt += J["accessors"][pr["indices"]]["count"] // 3
            uv_ok &= "TEXCOORD_0" in pr["attributes"]; tan_ok &= "TANGENT" in pr["attributes"]
    mats = J.get("materials", [])
    col = all("baseColorTexture" in m.get("pbrMetallicRoughness", {}) for m in mats); nrm = all("normalTexture" in m for m in mats)
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f)
    obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    deg = 0; uvr = [1e9, -1e9]; bt = 0
    for o in obs:
        me = o.data; me.calc_loop_triangles(); bt += len(me.loop_triangles); deg += sum(1 for t in me.loop_triangles if t.area < 1e-6)
        if me.uv_layers:
            for d in me.uv_layers[0].data: uvr[0] = min(uvr[0], d.uv.x, d.uv.y); uvr[1] = max(uvr[1], d.uv.x, d.uv.y)
    nsh, nfl = shells_flipped(obs)
    dtri, dedge = dup_check(obs)
    nds = [normal_dev(im) for im in bpy.data.images if im.size[0] > 0 and "normal" in im.name.lower()]
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
    mn = [round(min(p[i] for p in pts), 3) for i in range(3)]; mx = [round(max(p[i] for p in pts), 3) for i in range(3)]
    imgs = {}
    for im in bpy.data.images:
        if im.size[0] > 0: imgs[im.name] = img_stats(im)
    rec = {"objects": len(obs), "glb_verts": gv, "glb_tris": gt, "reimport_tris": bt, "degenerate_tris": deg, "dup_tris": dtri, "dup_directed_edges": dedge, "normal_maps": len(nds), "normal_min_maxdelta": min([x[0] for x in nds]) if nds else None, "normal_min_mean_tilt_deg": min([x[2] for x in nds]) if nds else None, "shells": nsh, "flipped_shells": int(nfl),
           "uv0_present": uv_ok, "tangents": tan_ok, "uv_range": [round(uvr[0], 4), round(uvr[1], 4)], "materials": len(mats),
           "basecolor_tex": col, "normal_tex": nrm, "images": len(J.get("images", [])),
           "image_sizes_ok": all(v[0] == [512, 512] for v in imgs.values()), "image_min_std": round(min(v[1] for v in imgs.values()), 4) if imgs else 0,
           "max_violet_frac": round(max(v[2] for v in imgs.values()), 5) if imgs else None,
           "bbox_min": mn, "bbox_max": mx, "origin": [list(round(x, 4) for x in o.location) for o in obs][:1] if len(obs) == 1 else "multi"}
    fbx = f[:-4] + ".fbx"
    if os.path.exists(fbx):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        try:
            bpy.ops.import_scene.fbx(filepath=fbx); fo = [o for o in bpy.context.scene.objects if o.type == 'MESH']; ft = 0
            for o in fo: o.data.calc_loop_triangles(); ft += len(o.data.loop_triangles)
            rec["fbx_tris"] = ft; rec["fbx_images"] = len([i for i in bpy.data.images if i.size[0] > 0])
            rec["fbx_normalmap_mats"] = sum(1 for m in bpy.data.materials if m.use_nodes and any(n.type == 'NORMAL_MAP' for n in m.node_tree.nodes))
            pts = [o.matrix_world @ Vector(c) for o in fo for c in o.bound_box]
            rec["fbx_bbox_min"] = [round(min(p[i] for p in pts), 3) for i in range(3)]; rec["fbx_bbox_max"] = [round(max(p[i] for p in pts), 3) for i in range(3)]
        except Exception as e: rec["fbx_error"] = str(e)
    out[os.path.basename(f)] = rec
ren = {}
for p in sorted(glob.glob(os.path.join(root, "renders", "*.png"))):
    im = bpy.data.images.load(p); ren[os.path.basename(p)] = {"size": list(im.size), "violet_frac": round(img_stats(im)[2], 5)}
tex = {}
for p in sorted(glob.glob(os.path.join(root, "exports", "textures", "*.png"))):
    im = bpy.data.images.load(p); s, sd, vf = img_stats(im); tex[os.path.basename(p)] = {"size": s, "std": round(sd, 4), "violet_frac": round(vf, 5)}
    if "normal" in p: im.colorspace_settings.name = 'Non-Color'; md, mxy, tl = normal_dev(im); tex[os.path.basename(p)].update({"max_delta_255": md, "mean_xy_delta_255": mxy, "mean_tilt_deg": tl})
json.dump({"exports": out, "renders": ren, "textures": tex}, open(os.path.join(root, "verify_report.json"), "w"), indent=1)
print("VERIFY_OK")
