"""大面积重铺笔触：和 概念图/主角标准/repaint.py 的 paint() 是同一套笔触和参数，只是先把每一笔的随机数抽好，再分块并行画。
同一笔在相邻两块里完全一样，所以没有接缝。"""
from export_village import *
from multiprocessing import get_context
G = {}
def _tile(a):
    x0, x1, y0, y1 = a; ref, an, D = G['ref'], G['an'], G['strokes']; h, w = an.shape; K = G.get('solid'); O = np.ones((y1 - y0, x1 - x0), 'f4') if K is None else K[y0:y1, x0:x1].astype('f4'); C = ref[y0:y1, x0:x1].astype('f4') * .92 * O[..., None]; Z = np.zeros(C.shape[:2], 'f4')
    for rf, S in D:
        X, Y, a, l, b, tip, f, wm, sh, k, c, c2 = S; e = (l * .56 + np.abs(k) * l * l * .25 + b * .5).astype(int) + 2; J, I = X.astype(int), Y.astype(int)
        for i in np.nonzero((J + e >= x0) & (J - e < x1) & (I + e >= y0) & (I - e < y1))[0]:
            u0, u1, v0, v1 = max(J[i] - e[i], x0), min(J[i] + e[i] + 1, x1), max(I[i] - e[i], y0), min(I[i] + e[i] + 1, y1)
            if u0 >= u1 or v0 >= v1: continue
            ca, sa = np.cos(a[i]), np.sin(a[i]); dx = np.arange(u0, u1, dtype='f4')[None] - X[i]; dy = np.arange(v0, v1, dtype='f4')[:, None] - Y[i]; U = dx * ca + dy * sa; V = -dx * sa + dy * ca - k[i] * U * U; iu, iv = (U / l[i] + .5) * 139, (V / b[i] + .5) * 59; M = (iu >= 0) & (iu <= 139) & (iv >= 0) & (iv <= 59)
            if not M.any(): continue
            iu, iv = np.clip(iu, 0, 139).astype(int), np.clip(iv, 0, 59).astype(int); al, hg, mx = rp.TIP[tip[i]]; A = (al[iv, iu] * M).astype('f4'); mm = mx[iv, iu][..., None].astype('f4'); col = (c[i] * (1 - mm) + c2[i] * mm) * f[i] * np.array([1 + wm[i], 1., 1 - wm[i]], 'f4') + np.array([5, 7, 4], 'f4') * sh[i]; A3 = A[..., None] * .96; s = np.s_[v0 - y0:v1 - y0, u0 - x0:u1 - x0]
            C[s] = C[s] * (1 - A3) + col * A3; Z[s] = Z[s] * (1 - A * .9) + hg[iv, iu] * b[i] ** .75 * A; O[s] = O[s] * (1 - A3[..., 0]) + A3[..., 0]
    return (x0, y0), C, Z, O
def paint(ref, an, det, layers, seed, chance=None):
    """chance：每个位置有多大可能落笔。给了它就画在透明底上，边缘由一整笔一整笔的疏密散开，多返回一张不透明度。"""
    h, w = an.shape; r = np.random.default_rng(seed); ref = ref.astype('f4'); an = an.astype('f4'); D = []
    for b0, l0, sp, _, _ in layers:
        rf = np.dstack([gf(ref[..., i], b0 * .16) for i in range(3)]); gx, gy = np.meshgrid(np.arange(0, w, sp), np.arange(0, h, sp)); X = np.clip((gx + r.uniform(-.6, .6, gx.shape) * sp).ravel(), 0, w - 1); Y = np.clip((gy + r.uniform(-.6, .6, gy.shape) * sp).ravel(), 0, h - 1); o = r.permutation(len(X)); X, Y = X[o], Y[o]
        if chance is not None: g = r.random(len(X)) < chance[Y.astype(int), X.astype(int)]; X, Y = X[g], Y[g]
        n = len(X)
        i, j = Y.astype(int), X.astype(int); a = an[i, j] + r.normal(0, .16, n); l = l0 * r.uniform(.7, 1.3, n); b = b0 * r.uniform(.75, 1.2, n); q = l * .4; at = lambda z, y, x: z[np.clip(y, 0, h - 1).astype(int), np.clip(x, 0, w - 1).astype(int)]; A1 = at(an, Y + np.sin(a) * q, X + np.cos(a) * q); k = np.clip(((A1 - an[i, j] + np.pi / 2) % np.pi - np.pi / 2) / q * .5, -.7 / l, .7 / l)
        D.append((None, (X, Y, a, l, b, r.integers(len(rp.TIP), size=n), 1 + r.normal(0, .085, n), r.normal(0, .022, n), r.normal(0, .7, n), k, rf[i, j], at(rf, Y + np.cos(a) * b, X - np.sin(a) * b))))
    G.update(ref=ref, an=an, strokes=D, solid=None if chance is None else chance >= .999); O = np.zeros((h, w), 'f4'); nx, ny = 4, 6; xs, ys = np.linspace(0, w, nx + 1).astype(int), np.linspace(0, h, ny + 1).astype(int); C = np.zeros((h, w, 3), 'f4'); Z = np.zeros((h, w), 'f4')
    with get_context('fork').Pool(6) as P:
        for (x, y), c, z, o in P.imap_unordered(_tile, [(xs[i], xs[i + 1], ys[j], ys[j + 1]) for i in range(nx) for j in range(ny)], 1): C[y:y + c.shape[0], x:x + c.shape[1]] = c; Z[y:y + c.shape[0], x:x + c.shape[1]] = z; O[y:y + c.shape[0], x:x + c.shape[1]] = o
    return (C, Z) if chance is None else (C / np.maximum(O[..., None], 1e-3), Z, O)
