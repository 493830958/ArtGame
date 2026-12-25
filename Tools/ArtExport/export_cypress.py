"""把定稿的大笔触素材拼成 ⑥丝柏用的图：场景，和 Boss 的树身、手臂、招式物件。只读取 概念图/，不修改它。
用法：python3 export_cypress.py [任务名的一部分]
树身怎么摆、手臂怎么弯，由 CypressView.cs 按 概念图/丝柏标准/tree.py 的公式实时算，这里只出静止的部件。"""
from export_hills import *
import bigpaint, tempfile
sys.path.insert(1, ROOT + '/丝柏标准')
import tree, foes, prev

# ------------------------------------------------------------ 天空：位置照 静帧/⑥丝柏-空场景.jpg。单位：离天空中心多远，y 向上。和 StarryNightBuilder 的数值一致
BU, BW, BH = 100, 36, 15
BSTARS = [(-9.0, 3.2, 1, .50), (-1.9, 5.3, 0, .38), (7.0, 5.6, 2, .48), (-12.7, .7, 3, .56), (14.6, 2.2, 1, .48), (-15.8, 5.6, 2, .50)]; BMOON = (10.2, 4.1); BSWIRL = (2.0, 2.0)
def job_bosssky():
    rp.paint = bigpaint.paint; q = BU / 66; w, h = BW * BU, BH * BU; P = lambda x, y: ((BW / 2 + x) * BU, (BH / 2 - y) * BU); cx, cy = P(*BMOON)
    sw = tone(part('小漩涡'), (.74, .84, .98), flat=.42); R = 3.1 * BU; sx, sy = P(*BSWIRL)      # 漩涡融在天空里：先把颜色铺进底稿，再和天空一起落笔
    def warm(S, X, Y):
        n = int(R * 2 / 2); a = arr(sw.resize((n, n), Image.LANCZOS)); x0, y0 = int(sx / 2 - n / 2), int(sy / 2 - n / 2); rr = np.hypot(*(np.mgrid[0:n, 0:n] - n / 2)) / (n / 2); m = (a[..., 3] / 255 * np.clip((1. - rr) / .45, 0, 1) * .62)[..., None]; S = S.copy(); b = S[y0:y0 + n, x0:x0 + n]; b[:] = b * (1 - m) + a[..., :3] * m
        k = np.clip(1 - (np.hypot(X - cx, Y - cy) / BU - 1.7) / 2.2, 0, 1)[..., None] ** 1.4 * .45; return S * (1 - k) + kit.ramp(S.mean(2) * 1.25 + 30, [(20, (22, 50, 118)), (70, (44, 104, 168)), (112, (84, 158, 176)), (150, (164, 196, 140)), (200, (236, 218, 124))]) * k
    kit.sky('Unity丝柏', w, h, [(sx, sy, 170 * q, -1, .8), (cx, cy, 128 * q, 1, .6)] + [(*P(x, y), {0: 74, 1: 60, 2: 54, 3: 56}[k] * q, 1, 1) for x, y, k, _ in BSTARS], k=q, crop=(0, .05, 1, .80), warm=warm, seed=9)
    z = np.load(kit.TMP % '天Unity丝柏'); s = z['S']; F = np.dstack([z['vx'].astype('f4') * .5 + .5, -z['vy'].astype('f4') * .5 + .5, np.zeros_like(z['vx'], 'f4')]); img(F * 255 + .5).save(LEVEL + '/SkyBossFlow.png')
    return [save(LEVEL, 'SkyBoss', np.dstack([s, np.full(s.shape[:2], 255)]), BU, w / 2, h / 2, crop=False), dict(name='SkyBossFlow', ppu=100, px=.5, py=.5, w=F.shape[1], h=F.shape[0], data=True)]
def job_bossmoon(): p = tone(part('月亮'), (.97, .97, 1.)); k = 760 / p.width; p = p.resize((760, round(p.height * k)), Image.LANCZOS); return [save(LEVEL, 'Boss_Moon', p, 160, p.width / 2, p.height / 2)]

# ------------------------------------------------------------ 远处的村庄：房子的位置照 seg.six_()，以丝柏为准对齐，左右再各接一段
HOUSES = [('窄屋', 322, 536, .13), ('矮屋', 392, 538, .125), ('大屋', 30, 537, .14), ('大屋', 500, 536, .135), ('窄屋', 626, 538, .13), ('矮屋', 700, 538, .13), ('大屋', 800, 537, .15), ('窄屋', 905, 538, .14)]; TREES = [(140, .30), (300, .24), (478, .28), (598, .22), (682, .30), (786, .24)]
def job_bosstown(lit):
    u = 100; q = u / 48; w, H, y0 = 36 * u, int(5.6 * u), int(4.8 * u); L = new(w, H); r = np.random.default_rng(4); e = '-亮灯' if lit else ''; K = dict(seg.VIL, haze=.08, mul=(.62, .68, .82)); X = lambda px: (18 - 4 + (px - 330) / 48) * u; Y = lambda y: y0 + (y - 530) * q
    for d in (0, -960, 960):
        for n, x, y, s in HOUSES: on = r.random() < .8; put(L, n + (e if on else ''), X(x + d), Y(y), s * q, flip=d != 0 and x % 4 == 0, **K)
        if d == 0: put(L, '教堂' + e, X(176), Y(538), .20 * q, **K)
        for x, s in TREES: put(L, '小丝柏', X(x + d), Y(540), s * q, mul=(.85, .9, 1))
    return [save(LEVEL, 'BossTown' + ('_Lit' if lit else ''), L, u, w / 2, y0, crop=False)]
def job_bossland(depth=3.4):
    """丝柏脚下的草坡：和 概念图/丝柏标准/stage.py 同一套草色、笔触和草尖，按关卡长度重画。画在丝柏和树根前面，暗影单独放到最后面"""
    rp.paint = bigpaint.paint; from PIL import ImageDraw; it = LAND['B1']; left = 3; wide = left + it['step'] * (len(it['h']) - 1); u = 106;      # 左边多画 3 单位，超宽屏不露头
    q = u / 48; W = int(wide * u) // 8 * 8; up = 26 * q; H = int(up + depth * u) // 4 * 4; r = np.random.default_rng(8); y, x = np.mgrid[0:H, 0:W].astype('f4'); y /= q; x /= q; n = lambda sy, sx: (lambda z: z / z.std())(gf(r.normal(0, 1, (H // 2, W // 2)).astype('f4'), (sy * q / 2, sx * q / 2))); z = np.asarray(Image.fromarray(n(8, 44)).resize((W, H), Image.BILINEAR)); v = np.minimum(y / 96, 1 + (y - 96) / 400)
    cols = np.array([[34, 70, 58], [48, 92, 58], [74, 112, 58], [40, 82, 74], [98, 126, 64]], 'f4'); p = np.clip(.5 + .30 * z + .12 * np.sin(x / 70 + y / 9), 0, .999) * 4; i = p.astype(int); T = cols[i] + (cols[np.minimum(i + 1, 4)] - cols[i]) * (p - i)[..., None]; T *= (1.10 - .38 * v)[..., None]; top = np.clip(1 - np.abs(y - 28) / 7, 0, 1)[..., None]; T = T * (1 - top * .7) + np.array([150, 166, 86.], 'f4') * top * .7
    C, Z = rp.paint(T, -.55 - .35 * np.sin(x / 120 + 1) + .25 * z - .5 * (v < .25), None, [(17 * q, 54 * q, 8 * q, 0, 1), (9 * q, 34 * q, 6 * q, 0, 1)], 5); G = rp.light(C, Z * .8); e = np.exp(-((y - 29) / 9) ** 2)[..., None]; G = np.clip(G * (1 + .38 * e) + np.array([10, 14, 4]) * e, 0, 255)
    k = 2; M = Image.new('L', (W * k, H * k), 0); d = ImageDraw.Draw(M); g = up; d.rectangle([0, g * k, W * k, H * k], fill=255)      # 一根根草尖
    for b in np.arange(-4, W / q + 4, 3.1): b += r.uniform(-1.5, 1.5); l = r.uniform(4, 13) * (1.5 if r.random() < .12 else 1); s = r.uniform(-7, 5); w = r.uniform(1.6, 3.2); d.polygon([(X * q * k, g * k + Y * q * k) for X, Y in ((b - w, 2), (b + s * .4 - w * .3, -l * .6), (b + s, -l), (b + s * .4 + w * .7, -l * .5), (b + w, 2))], fill=255)
    o = np.dstack([G, np.asarray(M.resize((W, H), Image.LANCZOS)).astype('f4')]); w = W // 2; return [save(LEVEL, 'Hill_B1_%d' % i, o[:, i * w:(i + 1) * w], W / wide, left * W / wide - i * w, up, crop=False) for i in (0, 1)]
def job_bossshade():
    u = 40; h = int(3.2 * u); a = np.zeros((h, 64), 'f4'); a[int(1.69 * u):] = 255; s = gf(a, (.30 * u, 0), mode='nearest') * .45 * 1.5; o = np.zeros((h, 64, 4), 'f4'); o[..., :3] = (8, 16, 40); o[..., 3] = np.minimum(s, 255 * .63); return [save(LEVEL, 'Boss_Shade', o, u, 32, 1.6 * u, crop=False)]

# ------------------------------------------------------------ 树身、手臂：同一套笔触，保留原来的分辨率（定稿缩成了 3/4）
TMPD = os.path.join(tempfile.gettempdir(), 'artgame_cypress')
def big(): tree.OUT = TMPD; tree.SC_ = 1.; tree.TT.clear()
def four(a, ppu, ox, oy, name): i = img(unpremul(a)); w, h = (round(v / 4) * 4 for v in i.size); return save(LEVEL, name, i.resize((w, h), Image.LANCZOS), ppu, ox * w, oy * h, crop=False)
def job_paint(f, n): big(); os.makedirs(TMPD, exist_ok=True); tree.one((f, n)); return []
def job_skin(n, name, modes):
    big(); R = []
    for m in modes:
        A = tree.tt(n, m, .9 if n == 'vine' else 1.)[0].copy()
        if m == 'calm' and n == 'body':      # 平静版右下有一小块橙色，压回墨绿；同 gift.green()
            k = np.clip((gf(np.clip(A[..., 0] - A[..., 1] * .94, 0, 20), 6.6) - .25) / .9, 0, 1)[..., None]; A[..., :3] = A[..., :3] * (1 - k) + foes.ramp(A[..., :3].mean(2) * .85, tree.G_CALM) * (A[..., 3:] / 255) * k
        R.append(four(A, 100, .5, 1, name + {'': '', 'hit': 'Hit', 'calm': 'Calm'}[m]))
    return R
# ------------------------------------------------------------ 星、树心、招式物件：用定稿的函数画在透明底上
def canvas(w, h, ox, oy, u): cv = tree.Cv(int(w * u), int(h * u), ox * u, (h - oy) * u, u); cv.m = 1; return cv
def put_cv(cv, name, u): return save(LEVEL, name, cut(cv), u, cv.ox / cv.ss, cv.gy / cv.ss)
def job_star(f):
    keep = tree.ring; tree.ring = lambda *a: None; cv = canvas(2.4, 2.4, 1.2, 1.2, 240); tree.star(cv, (0, 0), .42, float(f)); tree.ring = keep; return [put_cv(cv, 'Boss_Star_%d' % f, 240)]
def job_starvine(m):
    big(); cv = canvas(2.4, 2.4, 1.2, 1.2, 240)
    for q in (-.62, .66): tree.cv_vine(cv, tree.smooth(.42 * np.array([(-1.75, -q - .35), (0, -q * .75), (1.75, -q + .35)]), 9), .42 * .19, m)
    return [put_cv(cv, 'Boss_StarVine' + ('Hit' if m else ''), 240)]
def job_ring(n):
    if n == 'Warn_Ring': tree.ring(canvas(2, 2, 1, 1, 40), (0, 0), 1, 1, 1.); A = tree.TT['ring'][0]
    else: A = tree.sd.halo()[0]
    return [save(LEVEL, n, unpremul(A), A.shape[0] / 2, A.shape[1] / 2, A.shape[0] / 2, crop=False)]      # 半径正好 1 单位
def job_core(hit):
    R = .76; e = 'Hit' if hit else ''; ry = tree.slick('blu', [(70, 130, 196), (120, 172, 214), (170, 205, 230)], 91) if hit else tree.slick('cold', [(176, 204, 216), (212, 228, 234), (240, 247, 248)], 92); a, b = canvas(3, 3, 1.5, 1.5, 200), canvas(2, 2, 1, 1, 200)
    for i in range(13): t = i * 2 * np.pi / 13; v = np.array([np.cos(t), np.sin(t)]); l = 1.62 if i % 2 else 1.36; tree.ribbon(a, ry, [v * R * z for z in np.linspace(.86, l, 5)], R * .085)
    tree.disc(b, tree.tt('core', 'blue' if hit else 'cold'), (0, 0), R * 1.02, R * 1.02, 0, rnd=.3); tree.disc(b, tree.tt('chunk', 'cold'), (0, 0), R * .55, R * .55, 0, rnd=0.); return [put_cv(a, 'Boss_Rays' + e, 200), put_cv(b, 'Boss_Core' + e, 200)]
def job_mark(i): cv = canvas(3, 2, 1.5, .8, 160); tree.mark(cv, 0., (i + 1) / 5); return [put_cv(cv, 'Mark_%d' % i, 160)]
def job_root(i): big(); A = tree.tt('root')[0]; A = A[:, ::-1] if i else A; return [four(A, A.shape[1] / 1.42, .44 if i else .56, 0, 'Root_%d' % i)]      # 枢轴在尖上，高 2 单位的树根
def job_blade(lit): big(); cv = canvas(1.6, 2.6, .8, .5, 200); tree.blade(cv, 0., 0., 0., float(lit)); return [put_cv(cv, 'Blade_%d' % lit, 200)]
def job_streak(n, k, cols, seed): return [four(tree.slick(k, cols, seed)[0], 100, .5, .5, n)]
def rig():
    """树身的轮廓校正和爪子的长度，给 CypressView 用"""
    tree.TT.clear(); v = np.linspace(0, 1, 41); s = tree.slim(v); w = lambda n: Image.open(tree.OUT + '/%s.png' % n).width; json.dump(dict(slim=[round(float(x), 4) for x in s], tailR=int(300 * tree.SC_) / w('arm_r'), tailL=int(270 * tree.SC_) / w('arm_l')), open(LEVEL + '/boss_rig.json', 'w'))
GD = [(244, 176, 40), (255, 212, 64), (255, 236, 140)]
PAINT = [(job_paint, f, n) for f in tree.SRC for n in tree.SRC[f]] + [(job_paint, '', 'hollow')]
JOBS = [(job_bossmoon,), (job_bosstown, False), (job_bosstown, True), (job_bossshade,), (job_band, 'BossFar', '远山', 150, 37., seg.FAR), (job_band, 'BossMid', '中山', 141, 37., seg.MID)]
JOBS += [(job_skin, 'body', 'Boss_Body', ('', 'hit', 'calm')), (job_skin, 'arm_r', 'Boss_ArmR', ('', 'hit', 'calm')), (job_skin, 'arm_l', 'Boss_ArmL', ('', 'hit', 'calm')), (job_skin, 'half_l', 'Boss_HalfL', ('', 'hit')), (job_skin, 'half_r', 'Boss_HalfR', ('', 'hit')), (job_skin, 'vine', 'Boss_Vine', ('', 'hit', 'calm')), (job_skin, 'hollow', 'Boss_Hollow', ('',))]
JOBS += [(job_star, 0), (job_star, 1), (job_starvine, ''), (job_starvine, 'hit'), (job_ring, 'Warn_Ring'), (job_ring, 'Warn_Halo'), (job_core, False), (job_core, True), (job_root, 0), (job_root, 1), (job_blade, 0), (job_blade, 1)] + [(job_mark, i) for i in range(5)] + [(job_streak, 'Streak_Gold', 'gd', GD, 94), (job_streak, 'Streak_Air', 'up', tree.UPC, 95), (job_streak, 'Streak_Trail', 'gt', [(255, 206, 70), (255, 228, 130), (255, 246, 206)], 96)]
if __name__ == '__main__':
    t0 = time.time(); soil(Q3); rig(); pat = sys.argv[1] if len(sys.argv) > 1 else ''; R = []; ok = lambda j: pat in j[0].__name__ + str(j[1:])
    for j in filter(ok, [(job_bosssky,), (job_bossland,)]): R += j[0](); print('%4.0f 秒 %s' % (time.time() - t0, j[0].__name__), flush=True)
    with Pool(6) as P:
        if not os.path.exists(TMPD + '/hollow.png') or pat == 'job_paint': P.map(run, PAINT, 1); print('%4.0f 秒 树身部件' % (time.time() - t0), flush=True)
        for r, dt, n in P.imap_unordered(run, list(filter(ok, JOBS)), 1):
            R += r
            if dt > 15: print('%4.0f 秒 %s' % (dt, n), flush=True)
    manifest(LEVEL, R, lambda e: e['name'] in ('Ridge_Boss', 'Root_2', 'Sweep', 'Boss_Star_Vine')); print(len(R), '张', '%.0f 秒' % (time.time() - t0))
