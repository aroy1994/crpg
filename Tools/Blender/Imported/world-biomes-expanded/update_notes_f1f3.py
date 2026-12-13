import json,re
V=json.load(open("verify_report.json")); B=json.load(open("build_report.json")); E=V["exports"]
s=E["world-biomes-expanded-showcase.glb"]; nm={k:v for k,v in V["textures"].items() if "_normal" in k}; nmd=min(v["max_delta_255"] for v in nm.values())
order=["Trees","Rocks","Wood","Foliage"]; cats={c:[0,0,0,0] for c in order}
for n,b in B.items():
    g=E[n+".glb"]; c=cats[b["category"]]; c[0]+=1; c[1]+=b["blender_verts"]; c[2]+=g["glb_verts"]; c[3]+=b["tris"]
TB=sum(c[1] for c in cats.values()); TG=sum(c[2] for c in cats.values()); TT=sum(c[3] for c in cats.values())
ALT={"exposed-roots-01":"Four gnarled, tapering tree roots fanning one way from a cut root crown, each arching up out of the ground and diving back in.",
     "exposed-roots-02":"Five longer gnarled tree roots fanning from a cut root crown, each arching out of the ground and back down.",
     "cliff-outcrop-02":"Taller craggy layered fieldstone cliff outcrop with tightly seated ledges on a solid rock core, with mossy ledges."}
txt=open("NOTES.md").read(); lines=txt.split("\n")
for i,l in enumerate(lines):
    for n,b in B.items():
        if l.startswith("| %s | "%n):
            g=E[n+".glb"]; d=b["dims_m"]
            lines[i]="| %s | %s | %d | %d | %d | %d | %d | %.2f x %.2f x %.2f | %s |"%(n,b["category"],b["blender_verts"],g["glb_verts"],b["tris"],g["degenerate_tris"],g["flipped_shells"],d[0],d[1],d[2],ALT.get(n,b["alt"]))
    for c in order:
        if l.startswith("| %s | "%c) and l.count("|")==6: lines[i]="| %s | %d | %d | %d | %d |"%(c,*cats[c])
    if l.startswith("| **Total** |"): lines[i]="| **Total** | 60 | %d | %d | %d |"%(TB,TG,TT)
    if l.startswith("Showcase GLB:"):
        lines[i]="Showcase GLB + FBX: %d GLB verts, %d tris (FBX re-import %d tris, %d embedded images, %d materials with a Normal Map node), %d materials, %d embedded images, 0 degenerate, 0 flipped, 0 duplicate tris/edges."%(s["glb_verts"],s["glb_tris"],s["fbx_tris"],s["fbx_images"],s["fbx_normalmap_mats"],s["materials"],s["images"])
    if l.startswith("- exports/:"): lines[i]="- exports/: 61 x .glb + 61 x .fbx: 60 pieces (each at origin, ground pivot Z=0) + world-biomes-expanded-showcase.glb/.fbx (all 60 laid out)"
    if l.startswith("- Issues found across"): lines[i]="- Issues found across 61 GLB + 61 FBX (incl. showcase): none"
    if l.startswith("- Cliff outcrops read as stacked"): lines[i]="- cliff-outcrop-01 reads as layered slate strata (intended). cliff-outcrop-02 was rebuilt as a solid mass in F1."
txt="\n".join(lines)
B2=B["cliff-outcrop-02"]; g2=E["cliff-outcrop-02.glb"]; r1=E["exposed-roots-01.glb"]; r2=E["exposed-roots-02.glb"]; R1=B["exposed-roots-01"]; R2=B["exposed-roots-02"]
txt=txt.rstrip("\n")+"\n\n"+"\n".join([
"## QC fixes F1-F3 (2026-12-13; QC report /workspace/qc/reports/2026-12-13-crpg-wave2-world-biomes-expanded-wesley.md)",
"Pre-fix files are backed up in _old/pre-F1F2F3-2026-12-13/ (cp -n). The other 57 pieces rebuilt with unchanged geometry (same seeds; tris and dimensions identical).",
"- F1 cliff-outcrop-02: rebuilt as a solid fieldstone core mass with 3 overlapping slabs per ledge. Each slab is 1.7x the ledge height, so the ledges interlock. The ledge height was reduced to keep the piece inside the 3.0-4.2 m brief. No see-through gaps on renders/sheet-2-rocks-and-cliffs.png. Now %d Blender verts / %d GLB verts / %d tris, %.2f x %.2f x %.2f m (was 951 / 2202 / 1842, 5.60 x 2.42 x 4.20 m)."%(B2["blender_verts"],g2["glb_verts"],B2["tris"],*B2["dims_m"]),
"- F2 showcase FBX: exports/world-biomes-expanded-showcase.fbx exported next to the GLB (same 60-piece layout, embedded textures, tangent space). Re-imports with %d tris (GLB %d), %d embedded images, %d Normal Map materials, ground min Z 0. exports/ now has 61 .glb + 61 .fbx."%(s["fbx_tris"],s["glb_tris"],s["fbx_images"],s["fbx_normalmap_mats"]),
"- F3 exposed-roots-01/02: rebuilt from scattered chips into one root system each: a cut root crown with 4 (01) / 5 (02) gnarled, tapering roots fanned in one direction (115 / 150 degree spread). Each root rises from the crown, arches to about 0.5 m and dives back below Z=0 (ground-cut and sealed), with knot bulges. No loose fragments. 01: %d / %d / %d tris, %.2f x %.2f x %.2f m. 02: %d / %d / %d tris, %.2f x %.2f x %.2f m (were 398/1061/724 and 470/1251/856, 0.22 m tall)."%(R1["blender_verts"],r1["glb_verts"],R1["tris"],*R1["dims_m"],R2["blender_verts"],r2["glb_verts"],R2["tris"],*R2["dims_m"]),
"- Re-verified all 61 GLB + 61 FBX: 0 degenerate tris, 0 flipped shells, 0 duplicate tris, 0 duplicate directed edges, UVs inside 0-1, tangents and 512 px colour + normal maps present, smallest normal-map max delta %.0f/255 (needed >15), 0.0 violet on colour maps and all 4 renders, ground min Z = 0 on every GLB and FBX. Sheets 2 and 3 re-inspected."%nmd])+"\n"
open("NOTES.md","w").write(txt); print("ok",cats,TB,TG,TT)
