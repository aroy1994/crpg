
import sys, os
sys.argv = ["x", "--"]
src = open("build_world_town_tavern_craft.py").read().rsplit("\nmain()", 1)[0]
g = {"__file__": os.path.abspath("build_world_town_tavern_craft.py"), "__name__": "dbg"}
exec(compile(src, "b", "exec"), g)
bpy = g["bpy"]; qa = g["qa_geom"]
sc = g["reset"](); M = g["pack_materials"](g["build_materials"]())
names = os.environ["PIECES"].split(",")
for cat, items in g["CATS"].items():
    for stem, fn in items:
        if stem in names:
            g["random"].seed(0)
            p = fn(M); P, T = qa.weld_data([p])
            # components
            par = list(range(len(P)))
            def f(x):
                while par[x] != x: par[x] = par[par[x]]; x = par[x]
                return x
            for t in T:
                for q in t[1:]: par[f(q)] = f(t[0])
            comps = {}
            for t in T: comps.setdefault(f(t[0]), []).append(t)
            print("PIECE", stem, len(comps))
            for k, ts in comps.items():
                vs = {q for t in ts for q in t}
                print("  comp", len(ts), [round(min(P[q][i] for q in vs), 3) for i in range(3)], [round(max(P[q][i] for q in vs), 3) for i in range(3)])
