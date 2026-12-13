
def coplanar_pairs(o):
    me = o.data.copy(); me.transform(o.matrix_world)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-6)
    bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.faces.ensure_lookup_table()
    isl = {}; k = 0
    for f in bm.faces:
        if f.index in isl: continue
        st = [f]; isl[f.index] = k
        while st:
            g = st.pop()
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in isl: isl[h.index] = k; st.append(h)
        k += 1
    T = np.array([[list(v.co) for v in f.verts] for f in bm.faces]); I = np.array([isl[f.index] for f in bm.faces])
    bm.free()
    zmin = T[:, :, 2].min()
    N = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); A = np.linalg.norm(N, axis=1) / 2; N = N / (np.linalg.norm(N, axis=1)[:, None] + 1e-20)
    Dp = np.einsum("ij,ij->i", N, T[:, 0])
    ground = (N[:, 2] < -0.999) & (T[:, :, 2].max(1) < zmin + 1e-4)
    def clip(sub, clp):
        out = sub
        for i in range(len(clp)):
            a, b = clp[i], clp[(i + 1) % len(clp)]
            inp = out; out = []
            if not inp: break
            side = lambda p: (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])
            for j in range(len(inp)):
                p, q = inp[j], inp[(j + 1) % len(inp)]
                sp, sq = side(p), side(q)
                if sp >= 0: out.append(p)
                if (sp >= 0) != (sq >= 0):
                    t = sp / (sp - sq); out.append((p[0] + t * (q[0] - p[0]), p[1] + t * (q[1] - p[1])))
        return out
    def area(P): return 0.5 * sum(P[i][0] * P[(i + 1) % len(P)][1] - P[(i + 1) % len(P)][0] * P[i][1] for i in range(len(P)))
    pairs = []; tot = 0.0; near = 0
    for i in range(len(T)):
        if A[i] < 1e-12: continue
        dots = N[i + 1:] @ N[i]
        cand = np.nonzero((dots > 0.9999) & (np.abs(Dp[i + 1:] - Dp[i]) < 5e-4) & (I[i + 1:] != I[i]))[0] + i + 1
        if len(cand) == 0: continue
        n = N[i]; u = np.cross(n, [1, 0, 0] if abs(n[0]) < 0.9 else [0, 1, 0]); u /= np.linalg.norm(u); w = np.cross(n, u)
        def P2(t):
            pts = [(float(p @ u), float(p @ w)) for p in t]
            return pts if area(pts) > 0 else pts[::-1]
        a2 = P2(T[i])
        for j in cand:
            if ground[i] and ground[j]: continue
            near += 1
            ov = clip(P2(T[j]), a2); ar = abs(area(ov)) if len(ov) >= 3 else 0.0
            if ar > 1e-6: pairs.append((int(i), int(j), round(ar * 1e4, 3))); tot += ar
    # nearest same-facing parallel offset between different parts (to prove the >= 1 mm clearance)
    gapmin = None
    for i in range(len(T)):
        dots = N @ N[i]
        m = (dots > 0.9999) & (I != I[i]) & (np.abs(Dp - Dp[i]) < 0.01) & (np.abs(Dp - Dp[i]) >= 5e-4)
        if m.any():
            g = float(np.abs(Dp[m] - Dp[i]).min()); gapmin = g if gapmin is None else min(gapmin, g)
    return {"tris": int(len(T)), "parts": int(k), "pairs": len(pairs), "overlap_cm2": round(tot * 1e4, 3), "coplanar_candidates_checked": near,
            "min_parallel_offset_mm_lt10": None if gapmin is None else round(gapmin * 1000, 3), "first": pairs[:5]}
