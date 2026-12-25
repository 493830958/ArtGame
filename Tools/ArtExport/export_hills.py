"""把定稿的大笔触场景部件拼成 ③蓝色山丘用的图。只读取 概念图/，不修改它。
用法：python3 export_hills.py [任务名的一部分]
地形高度取自 terrain.json，和碰撞完全一致。通用做法见 export_village.py。"""
from export_village import *
from kit import tile
U3 = 106; Q3 = U3 / 66; CAM = 132
LAND = {i['name']: i for i in json.load(open(LEVEL + '/terrain.json'))['items']}

# ------------------------------------------------------------ 天空：点亮主线星 2 时镜头拉远，图要更宽
W3 = 39.6; STARS3 = [(5.5, 4.6, 3, .55), (12.6, 5.7, 0, .42), (17.8, 3.9, 2, .54), (28.0, 5.3, 1, .56), (34.6, 4.3, 2, .52)]
def job_sky():
    q = SKY_U / 66; w, h = int(W3 * SKY_U), int(SKY_H * SKY_U); kit.sky('Unity山丘', w, h, [(x * SKY_U, y * SKY_U, R * q, 1, 1) for (x, y, _, _), R in zip(STARS3, (54, 84, 56, 74, 54))], k=q, seed=6)
    z = np.load(kit.TMP % '天Unity山丘'); s = z['S']; F = np.dstack([z['vx'].astype('f4') * .5 + .5, -z['vy'].astype('f4') * .5 + .5, np.zeros_like(z['vx'], 'f4')]); img(F * 255 + .5).save(LEVEL + '/SkyHillFlow.png')
    return [save(LEVEL, 'SkyHill', np.dstack([s, np.full(s.shape[:2], 255)]), SKY_U, w / 2, h / 2, crop=False), dict(name='SkyHillFlow', ppu=100, px=.5, py=.5, w=F.shape[1], h=F.shape[0], data=True)]

# ------------------------------------------------------------ 远山、中山、近坡
def job_band(name, n, u, wide, k, deep=0., flip=False, seam=.5):
    """左右翻转着接长；seam：接缝落在图宽的哪个位置。deep：往下再接一段（单位），镜头升高时不露底"""
    a = arr(tone(part(n), **k))[:, 40:-40]; b = a[:, ::-1]; a, b = (b, a) if flip else (a, b); w = int(wide * u) // 4 * 4; ov = 90; L = a.shape[1]; o = a; c = b; crest = lambda z: (z[..., 3] > 128).argmax(0)
    r = np.linspace(0, 1, ov)[None, :, None]
    while o.shape[1] < w + 2 * L:
        e = crest(o[:, -ov:]); K = range(260, 1100, 10); H = crest(c); k = min(K, key=lambda i: np.abs(H[i:i + ov] - e).mean() + i * .002); g = c[:, k:]      # 错开一段再接，接缝两边不会左右对称；挑山脊高度最接近的位置
        o = np.concatenate([o[:, :-ov], o[:, -ov:] * (1 - r) + g[:, :ov] * r, g[:, ov:]], 1); c = a if c is b else b
    s = L - ov // 2 - int(w * seam)
    s = max(s, 0)
    o = o[:, s:s + w]; D = int(deep * u) // 4 * 4; base = o.shape[0] - 6
    if D: m = o[base - min(D, 150):base][::-1]; m = np.concatenate([m, m[::-1]] * (D // len(m) + 1))[:D].copy(); m[..., :3] *= np.linspace(1, .72, D)[:, None, None]; m[..., 3] = 255; o = np.concatenate([o[:base], m], 0)
    return [save(LEVEL, name, o, u, w / 2, base, crop=False)]
def job_hamlet(lit):
    """山坳里的小村和教堂，夹在中山和近坡之间；熄灯和亮灯同一个随机种子"""
    u = 100; q = u / 66; w, H, y = int(24 * u), int(4.4 * u), int(3.6 * u); L = new(w, H); r = np.random.default_rng(11); s = .20 * q; N = ['大屋', '窄屋', '矮屋', '窄屋', '大屋', '矮屋']; e = '-亮灯' if lit else ''
    for row, (dy, k) in enumerate(((-22, .86), (0, 1.))):
        x = (30 + row * 50) * q
        while x < w - 210 * q * .8:
            n = N[int(r.integers(6))]; z = s * k * r.uniform(.9, 1.12); on = r.random() < .72; put(L, n + (e if on else ''), x, y + dy * q, z, flip=bool(r.random() < .5), **dict(seg.VIL, haze=.30 - .12 * row)); x += part(n).width * z + r.uniform(20, 120) * q
            if r.random() < .45: put(L, '小丝柏', x - 10 * q, y + (dy + 4) * q, z * 1.5, mul=(.9, .95, 1.05), haze=.08); x += 40 * q
    put(L, '教堂' + e, w * .46, y - 4 * q, s * 1.15, **seg.VIL); return [save(LEVEL, 'Hamlet' + ('_Lit' if lit else ''), L, u, w / 2, y, crop=False)]

# ------------------------------------------------------------ 草坡：同 kit.ground()，参数按倍数放大；两端是笔触做的崖壁
def soil(q):
    f = kit.TMP % 'Unity草土'
    if not os.path.exists(f): np.savez(f, e=earth(5, kit.EC['草'], q).astype('f4'))
    return np.load(f)['e']
def job_land(k, bottom, pieces, fade=0., dark=.45):
    q = Q3; it = LAND[k]; h = np.array(it['h']); x0, x1 = it['x0'], it['x0'] + it['step'] * (len(h) - 1); M = 64; top = h.max() + 1.1; W = int(round((x1 - x0) * U3)) + 2 * M; W += -W % (4 * pieces); HH = int((top - bottom) * U3) // 4 * 4; X = np.arange(W)
    cy = (top - np.interp((X - M) / U3, np.arange(len(h)) * it['step'], h)) * U3; R = .16 * U3; d = np.clip(np.maximum(M - X, X - (M + (x1 - x0) * U3)), 0, R); cy = cy + R - np.sqrt(np.maximum(R * R - d * d, 0))      # 崖角在碰撞范围外面磨圆，脚下仍和碰撞一致
    st = tile('草坡', W, .50 * q, cf=110, off={'H1': 0, 'V1': 700, 'H2': 300, 'H3': 1100, 'B1': 1500}[k]); hs = st.shape[0]; sink = 16 * q; D = int(HH - cy.min() + sink) + 6; e = soil(q); eh = e.shape[0]; e = np.concatenate([e, e[::-1]], 0); e = np.tile(e, (D // (2 * eh) + 1, W // e.shape[1] + 2, 1))[:D, :W]
    col = np.zeros((D, W, 4), 'f4'); col[..., :3] = e; col[..., 3] = 255; col[:hs // 2, :, 3] = 0; t = st[:D]; r = np.random.default_rng(3); z = gf(r.normal(0, 1, (len(t), W)), (9 * q, 3.2 * q)); z /= z.std(); vv = np.arange(len(t))[:, None] / hs; a = t[..., 3:] / 255 * np.clip((.36 + .09 * z - vv) / .14, 0, 1)[..., None]
    e2 = np.clip(1 - np.arange(D) / (hs * 2.2), 0, 1)[:, None, None] * .55; col[..., :3] = col[..., :3] * (1 - e2) + (col[..., :3] * .7 + np.array([34, 66, 44])) * e2; C = col[:hs]; C[..., :3] = C[..., :3] * (1 - a) + t[..., :3] * a; C[..., 3] = np.maximum(C[..., 3] * (np.arange(len(C))[:, None] > hs * .5), t[..., 3])
    v = np.arange(D)[:, None, None]; col[..., :3] *= 1 + .30 * np.exp(-((v - sink - 9 * q) / (12 * q)) ** 2); col[..., :3] *= 1 - .55 * np.clip((v - hs * .8) / (520 * q), 0, 1)
    Y, XX = np.mgrid[0:HH, 0:W].astype('f4'); yy = Y - (cy - sink)[None]; pm = col; pm[..., :3] *= pm[..., 3:] / 255; o = np.stack([kit.mc(pm[..., i], [yy, XX], order=1, mode='constant', cval=0) for i in range(4)], -1); o[..., :3] /= np.maximum(o[..., 3:] / 255, 1e-3)
    N = lambda sd, sg: (lambda z: z / z.std())(gf(np.random.default_rng(sd + len(it['h'])).normal(0, 1, (HH, 2)), (sg, 0))); n = np.sign(N(9, 16)) * np.abs(N(9, 16)) ** 1.5 * 2.2 + N(8, 55) * 5; dl = X[None] - (M - 5 + n[:, :1]); dr = (M + (x1 - x0) * U3 + 5 + n[:, 1:]) - X[None]
    for i, dd in enumerate((dl, dr)):
        if i == 0 and fade: continue
        o[..., 3] *= np.clip(dd / 2.5 + .5, 0, 1); o[..., :3] *= (1 + .55 * np.exp(-((dd - 7) / 9) ** 2) - .22 * np.exp(-((dd - 40) / 26) ** 2))[..., None]      # 崖壁也有一道亮边，看得出是墙
    if fade: z = gf(np.random.default_rng(4).normal(0, 1, (HH, W)), (4 * q, 22 * q)); z /= z.std(); o[..., 3] *= np.clip(((X[None] - M) / (fade * U3) * 1.7 - .35 + .16 * z) / .18, 0, 1)      # 从石板街一笔笔过渡到草坡
    n = int(20 * q * 4); A = Image.fromarray(np.clip(np.pad(o, ((0, n), (0, 0), (0, 0)), mode='edge'), 0, 255).astype('uint8')); A = arr(shade(A, 20 * q, dark, round(6 * q)) if dark else A)[:HH]; w = W // pieces
    return [save(LEVEL, 'Hill_%s_%d' % (k, i), A[:, i * w:(i + 1) * w], U3, M - i * w, top * U3, crop=False) for i in range(pieces)]

# ------------------------------------------------------------ 云台、气流
def job_pad(name, wide):
    p = tone(part('云台小'), (.92, .96, 1.)); u = 892 / (wide + .24); q = u / 66; pad = int(50 * q); L = new(p.width + 2 * pad, p.height + 2 * pad); L.alpha_composite(p, (pad, pad)); return [save(LEVEL, name, shade(L, 16 * q, .45, round(6 * q)), u, L.width / 2, pad + 9 + .04 * u)]
def job_breeze(i): p = part(('气流甲', '气流乙')[i]); return [save(LEVEL, 'Breeze_%d' % i, p, 122, p.width / 2, p.height / 2)]
JOBS = [(job_sky,), (job_land, 'H3', -1., 2), (job_land, 'H1', -4.4, 2, 2.4), (job_land, 'H2', -4.4, 1), (job_land, 'V1', -4.4, 1), (job_band, 'HillNear', '近坡', 92, 69., dict(mul=(.72, .80, .92), flat=.18), 1.6), (job_band, 'HillMid', '中山', 85, 53., seg.MID, 1.2), (job_band, 'HillFar', '远山', 100, 43.6, seg.FAR), (job_hamlet, False), (job_hamlet, True), (job_pad, 'Hill_Cloud', 4.8), (job_pad, 'Prop_WavePad', 3.2), (job_breeze, 0), (job_breeze, 1)]
if __name__ == '__main__':
    t0 = time.time(); soil(Q3); pat = sys.argv[1] if len(sys.argv) > 1 else ''; R = []
    with Pool(6) as P:
        for r, dt, n in P.imap_unordered(run, [j for j in JOBS if pat in j[0].__name__ + str(j[1:])], 1):
            R += r
            if dt > 15: print('%4.0f 秒 %s' % (dt, n), flush=True)
    manifest(LEVEL, R, lambda e: e['name'] in ('Ridge_HillFar', 'Ridge_HillNear', 'Sky', 'SkyFlow')); print(len(R), '张', '%.0f 秒' % (time.time() - t0))
