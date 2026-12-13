"""qa_geom.py - strict geometry QA shared by the build script and the re-import verifier (Blender Python).
coplanar_same_facing: same-facing triangles lying in the same plane whose interiors overlap (z-fighting), strict 2D SAT.
floating_parts: welded islands are linked when they intersect or are within LINK_GAP; any island group not linked to the
largest group is reported with its clear distance to it."""
import bmesh, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree

def weld_data(obs, weld=1e-5):
    P = []; T = []
    for o in obs:
        bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
        bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=weld); bmesh.ops.triangulate(bm, faces=bm.faces[:])
        bm.verts.index_update(); base = len(P)
        P += [v.co.copy() for v in bm.verts]; T += [tuple(base + l.vert.index for l in f.loops) for f in bm.faces]; bm.free()
    return P, T

def coplanar_same_facing(P, T, width_eps=2e-4, plane_eps=1e-4):
    info = []; groups = {}
    for i, t in enumerate(T):
        a, b, c = P[t[0]], P[t[1]], P[t[2]]; n = (b - a).cross(c - a); l = n.length
        if l < 2e-10: info.append(None); continue
        n = n / l; info.append((a, b, c, n))
        k = (round(n.x + 0.0, 3), round(n.y + 0.0, 3), round(n.z + 0.0, 3)); groups.setdefault(k, []).append((n.dot(a), i))
    pairs = []
    def proj(tri, u, v): return [((p - tri[0]).dot(u), (p - tri[0]).dot(v)) for p in tri[:3]]
    for k, lst in groups.items():
        if len(lst) < 2: continue
        lst.sort()
        for ii in range(len(lst)):
            di, i = lst[ii]; A = info[i]
            for jj in range(ii + 1, len(lst)):
                dj, j = lst[jj]
                if dj - di > 2e-4: break
                B = info[j]
                if A[3].dot(B[3]) < 1 - 1e-6: continue
                if max(abs(A[3].dot(p - A[0])) for p in B[:3]) > plane_eps: continue
                n = A[3]; u = (A[1] - A[0]).normalized(); v = n.cross(u)
                ta = proj(A, u, v); tb = [((p - A[0]).dot(u), (p - A[0]).dot(v)) for p in B[:3]]
                sep = False
                for tri in (ta, tb):
                    for e in range(3):
                        p0, p1 = tri[e], tri[(e + 1) % 3]; ax = (-(p1[1] - p0[1]), p1[0] - p0[0]); L = math.hypot(*ax)
                        if L < 1e-12: continue
                        ax = (ax[0] / L, ax[1] / L)
                        pa = [q[0] * ax[0] + q[1] * ax[1] for q in ta]; pb = [q[0] * ax[0] + q[1] * ax[1] for q in tb]
                        if min(max(pa), max(pb)) - max(min(pa), min(pb)) <= width_eps: sep = True; break
                    if sep: break
                if not sep: pairs.append((i, j, n.z))
    down = sum(1 for p in pairs if p[2] < -0.9)
    return {"coplanar_same_facing": len(pairs), "coplanar_exposed": len(pairs) - down, "coplanar_down_facing": down}

def floating_parts(P, T, link_gap=0.0005, big=0.005, ground_tol=0.002):
    """Islands are attached when they intersect, are within link_gap, or touch the ground (min z <= ground_tol).
    Any island group not attached to the ground group is floating; its clear distance is the smaller of the distance to the
    ground group and its height above z = 0."""
    par = list(range(len(P)))
    def f(x):
        while par[x] != x: par[x] = par[par[x]]; x = par[x]
        return x
    for t in T:
        a = f(t[0])
        for q in t[1:]:
            b = f(q)
            if a != b: par[b] = a
    comps = {}
    for i, t in enumerate(T): comps.setdefault(f(t[0]), []).append(i)
    cl = list(comps.values()); K = len(cl)
    bv = []; bb = []; vs = []; gnd = []
    for ids in cl:
        polys = [T[i] for i in ids]; bv.append(BVHTree.FromPolygons(P, polys, epsilon=0.0))
        used = sorted({q for t in polys for q in t}); vs.append(used)
        bb.append((Vector((min(P[q].x for q in used), min(P[q].y for q in used), min(P[q].z for q in used))), Vector((max(P[q].x for q in used), max(P[q].y for q in used), max(P[q].z for q in used)))))
        gnd.append(bb[-1][0].z <= ground_tol)
    ua = list(range(K + 1))
    def g(x):
        while ua[x] != x: ua[x] = ua[ua[x]]; x = ua[x]
        return x
    for a in range(K):
        if gnd[a]: ua[g(a)] = g(K)
    def gap(a, b):
        d = 1e9
        for q in vs[a]:
            r = bv[b].find_nearest(P[q])
            if r[0] is not None and r[3] < d: d = r[3]
        for q in vs[b]:
            r = bv[a].find_nearest(P[q])
            if r[0] is not None and r[3] < d: d = r[3]
        return d
    m = link_gap + 1e-9
    for a in range(K):
        for b in range(a + 1, K):
            if g(a) == g(b): continue
            ba, bb2 = bb[a], bb[b]
            if any(ba[0][k] > bb2[1][k] + m or bb2[0][k] > ba[1][k] + m for k in range(3)): continue
            if bv[a].overlap(bv[b]) or gap(a, b) <= link_gap: ua[g(a)] = g(b)
    groups = {}
    for a in range(K): groups.setdefault(g(a), []).append(a)
    gr0 = g(K); detail = []; big_n = small_n = 0; worst = 0.0
    if gr0 not in groups: groups[gr0] = []
    mt = [T[i] for c in groups[gr0] for i in cl[c]]
    mbv = BVHTree.FromPolygons(P, mt, epsilon=0.0) if mt else None
    mv = sorted({q for t in mt for q in t})
    for key, gr in groups.items():
        if key == gr0: continue
        tt = [T[i] for c in gr for i in cl[c]]; gbv = BVHTree.FromPolygons(P, tt, epsilon=0.0)
        gv = sorted({q for t in tt for q in t}); d = min(bb[c][0].z for c in gr)
        if mbv is not None:
            for q in gv:
                r = mbv.find_nearest(P[q])
                if r[0] is not None: d = min(d, r[3])
            for q in mv:
                r = gbv.find_nearest(P[q])
                if r[0] is not None: d = min(d, r[3])
        c0 = Vector((sum(P[q].x for q in gv) / len(gv), sum(P[q].y for q in gv) / len(gv), sum(P[q].z for q in gv) / len(gv)))
        worst = max(worst, d); detail.append({"tris": len(tt), "gap_mm": round(d * 1000, 2), "centre": [round(c0.x, 3), round(c0.y, 3), round(c0.z, 3)], "bbox": [[round(min(P[q_].x for q_ in gv), 3), round(min(P[q_].y for q_ in gv), 3), round(min(P[q_].z for q_ in gv), 3)], [round(max(P[q_].x for q_ in gv), 3), round(max(P[q_].y for q_ in gv), 3), round(max(P[q_].z for q_ in gv), 3)]]})
        if d > big: big_n += 1
        else: small_n += 1
    return {"islands": K, "floating_gt5mm": big_n, "detached_small": small_n, "worst_gap_mm": round(worst * 1000, 2), "detail": detail}

def dup_counts(P, T):
    dup_t = len(T) - len({tuple(sorted(t)) for t in T}); de = {}
    for t in T:
        for a, b in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])): de[(a, b)] = de.get((a, b), 0) + 1
    return {"duplicate_tris": dup_t, "duplicate_directed_edges": sum(c - 1 for c in de.values() if c > 1)}
