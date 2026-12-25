"""把定稿素材拼成 ⑦收笔用的图：整幅画、十一颗星、画框，以及“丝柏递出小漩涡”的主角动作。只读取 概念图/，不修改它。
用法：python3 export_finale.py [任务名的一部分]
构图、位置和颜色照 概念图/场景背景/seg.py 的 seven_()，动作照 概念图/丝柏标准/gift.py。画按 1.8 倍精度出，镜头还没拉远时也不糊。"""
from export_cypress import *
import act, rig, gift
# gift 取平静版树身时会把右下那条橙色压回墨绿，画里的丝柏也用它：镜头贴近时那条很显眼
F7 = 1.8; PX = 40; U7 = PX * F7; W7, H7 = int(seg.W7 * F7), int(seg.H7 * F7); Q7 = seg.Q; HERO = (760, float(seg.c7(760)) + 4)      # 主角在画里的落脚点

# ------------------------------------------------------------ 整幅画。所有图的枢轴都是画的正中
def at7(L, p, x, y, s=1., **k): put(L, p, x * F7, y * F7, s * F7, **k)
def middle(name, L): return [save(LEVEL, name, L, U7, W7 / 2, H7 / 2)]
def job_pano():
    rp.paint = bigpaint.paint; a = seg.SKY['7']; kit.sky('Unity整幅画', W7, H7, [(x * F7, y * F7, R * F7, tw, g) for x, y, R, tw, g in a[2]], k=a[3]['k'] * F7)
    z = np.load(kit.TMP % '天Unity整幅画'); s = z['S']; f = np.dstack([z['vx'].astype('f4') * .5 + .5, -z['vy'].astype('f4') * .5 + .5, np.zeros_like(z['vx'], 'f4')]); img(f * 255 + .5).save(LEVEL + '/PanoFlow.png')
    return [save(LEVEL, 'Pano', np.dstack([s, np.full(s.shape[:2], 255)]), U7, W7 / 2, H7 / 2, crop=False), dict(name='PanoFlow', ppu=100, px=.5, py=.5, w=f.shape[1], h=f.shape[0], data=True)]
def job_panostar(i, lit):
    x, y, p, s = seg.ST7[i]; im = part(p); im = im if lit else tone(kit.grayL(im), (.62, .66, .74)); L = new(W7, H7); at7(L, im, x * Q7, y * Q7, s * 1.22, anchor='c', rot=(x * 7) % 360, mul=(.96, .97, 1.)); return middle('Pano%s_%02d' % ('Star' if lit else 'Dim', i), L)
def job_panomoon(): L = new(W7, H7); at7(L, '月亮', 1705 * Q7, 226 * Q7, .50, anchor='c'); return middle('Pano_Moon', L)
def job_swirl(i):
    """大小漩涡单独出，枢轴在自己的中心，全亮以后会转"""
    p = tone(part('小漩涡' if i else '大漩涡'), (.88, .93, 1.), flat=.08); k = (.70 if i else .74) * F7; p = p.resize((round(p.width * k), round(p.height * k)), Image.LANCZOS); return [save(LEVEL, 'Pano_Swirl_%d' % i, p, U7, p.width / 2, p.height / 2)]
def grass7(L):
    """同 kit.ground(…, '草')，长度参数都放大 F7 倍"""
    q = F7; w, h = L.size; st = tile('草坡', w, .42 * q); hs = st.shape[0]; X = np.arange(w); cy = np.asarray(seg.c7(X / q), 'f4') * q; sink = 12 * q; D = int(h - cy.min() + sink) + 4; e = earth(5, kit.EC['草'], q).astype('f4'); e = np.tile(e, (D // e.shape[0] + 1, w // e.shape[1] + 2, 1))[:D, :w]
    col = np.zeros((D, w, 4), 'f4'); col[..., :3] = e; col[..., 3] = 255; col[:hs // 2, :, 3] = 0; t = st[:D]; r = np.random.default_rng(3); z = gf(r.normal(0, 1, (len(t), w)), (9 * q, 3.2 * q)); z /= z.std(); v = np.arange(len(t))[:, None] / hs; a = t[..., 3:] / 255 * np.clip((.36 + .09 * z - v) / .14, 0, 1)[..., None]
    e2 = np.clip(1 - np.arange(D) / (hs * 2.2), 0, 1)[:, None, None] * .55; col[..., :3] = col[..., :3] * (1 - e2) + (col[..., :3] * .7 + np.array([34, 66, 44])) * e2; C = col[:hs]; C[..., :3] = C[..., :3] * (1 - a) + t[..., :3] * a; C[..., 3] = np.maximum(C[..., 3] * (np.arange(len(C))[:, None] > hs * .5), t[..., 3])
    v = np.arange(D)[:, None, None]; col[..., :3] *= 1 + .2 * np.exp(-((v - sink - 9 * q) / (12 * q)) ** 2); col[..., :3] *= 1 - .55 * np.clip((v - hs * .8) / (520 * q), 0, 1); y0 = int(cy.min() - sink) - 8; Y, XX = np.mgrid[y0:h, 0:w].astype('f4'); yy = Y - (cy - sink)[None]; col[..., :3] *= col[..., 3:] / 255
    o = np.stack([kit.mc(col[..., i], [yy, XX], order=1, mode='constant', cval=0) for i in range(4)], -1); o[..., :3] /= np.maximum(o[..., 3:] / 255, 1e-3); L.alpha_composite(Image.fromarray(np.clip(o, 0, 255).astype('uint8')), (0, y0))
def job_panotop():
    """星星前面的一切：远山、中山、近坡、村庄、丝柏、草坡。先后和位置同 seven_()"""
    A = new(W7, H7); at7(A, '远山', -120, 1330, .76, flip=True, **seg.FAR); at7(A, '中山', -30, 1500, .72, **seg.MID); at7(A, '近坡', -300, 1760, .80, flip=True, mul=(.66, .78, .90)); at7(A, '近坡', -60, 1690, .75, mul=(.80, .90, .98)); V = new(W7, H7); K = dict(mul=(.90, .94, 1.02), haze=.06); r = np.random.default_rng(6)
    for n, x, y, s in (('大屋', 930, 1490, .20), ('窄屋', 1160, 1500, .20), ('矮屋', 1330, 1492, .19), ('大屋', 1520, 1500, .20), ('窄屋', 1730, 1492, .19), ('矮屋', 1850, 1500, .20), ('矮屋', 760, 1560, .23), ('大屋', 1010, 1572, .24), ('矮屋', 1400, 1572, .24), ('窄屋', 1640, 1580, .24), ('大屋', 1770, 1588, .25), ('矮屋', 1985, 1590, .24)):
        if r.random() < .5: at7(V, '小丝柏', x - 34, y + 4, .34, mul=(.85, .92, 1.02))
        lit = r.random() < .72; at7(V, n + ('-亮灯' if lit else ''), x, y, s, flip=bool(r.random() < .4), **K)
    at7(V, '教堂-亮灯', 1190, 1586, .30, mul=(.92, .95, 1.03))
    for x, y in ((880, 1580), (1320, 1590), (1570, 1500), (1930, 1600), (2110, 1510)): at7(V, '树丛', x, y, .24, mul=(.85, .92, 1.))
    A.alpha_composite(V); big(); cv = tree.Cv(int(900 * F7), H7, 430 * F7, 1668 * F7, 190 * F7, ss=1); cv.m = 1; tree.draw_tree(cv, tree.pz('紧抱', '安静的丝柏')); a = cv.b; a = np.dstack([a[..., :3] / np.maximum(a[..., 3:] / 255, 1e-3), a[..., 3]]); a[..., 0] = np.minimum(a[..., 0], a[..., 1] * 1.12 + 3); a[..., :3] = a[..., :3] * np.array([.80, .74, .62]) * (.86 + .16 * (a[..., :3].mean(2, keepdims=True) / 90))
    t = Image.fromarray(np.clip(a, 0, 255).astype('uint8')); A.alpha_composite(t.resize((int(900 * F7 * .70), H7), Image.LANCZOS), (int((int(430 * .3) - 40) * F7), 0)); grass7(A); return [save(LEVEL, 'Pano_Top', A, U7, W7 / 2, H7 / 2, crop=False)]
def job_frame():
    b = 150; f = seg.frame_wood(seg.W7, seg.H7, b); al = np.full(f.shape[:2], 255.); al[b + 2:-b - 2, b + 2:-b - 2] = 0; return [save(LEVEL, 'Pano_Frame', np.dstack([f, al]), PX, f.shape[1] / 2, f.shape[0] / 2, crop=False)]      # 往里多盖 2 像素，不露缝

# ------------------------------------------------------------ 主角：站定、抬手接住、拿着。时间 0 是站定的那一刻
def hero(t):
    """gift.heroK；第 300 帧以后围巾的余波慢慢停下，384 帧起正好 84 帧一圈"""
    K = gift.heroK(t)
    if t > 300: d = t - gift.T['接住']; K['wave'] -= d * .10 * np.exp(-d / 60.) * gift.sm(t, 300, 384)
    return K
def ready(t): w = np.clip((t + 1) / 8, 0, 1); return gift.BL.blend(act.stand(t), hero(t - 8), w * w * (3 - 2 * w))
CLIPS = dict(Stop=(9, 1, lambda t: gift.walk(t - 9.)[0]), Ready=(8, 1, ready), Take=(300, 2, hero), Keep=(84, 3, lambda t: hero(300 + t)), Hold=(84, 3, lambda t: hero(384 + t)))
def job_gifthero(c, j):
    n, step, f = CLIPS[c]; cv = tree.Cv(900, 760, 440, 600, 1.6 * PPU); rig.draw(cv, f(float(j * step))); return [save(LEVEL, 'Gift_%s_%03d' % (c, j), cut(cv), PPU, 440, 600, clip='Gift_' + c, index=0, sub=j, ticks=n)]
def job_giftitem(): cv = canvas(1, 1, .5, .5, 360); tree.disc(cv, gift.item(), (0, 0), .285, .285, 0, rnd=.25); return [put_cv(cv, 'Gift_Whirl', 360)]      # 画在半径 .25 单位的大小上
def giftdata():
    """小漩涡落在手上的位置（离脚下多远，x 朝主角面对的方向），以及那圈光芒每一笔的角度和长短"""
    P = [gift.palm(hero(float(t)), 0.) for t in range(468)]; rg = np.random.RandomState(4); R = [(.2 * rg.rand(), .20 + .16 * rg.rand()) for _ in range(13)]
    json.dump(dict(x=[round(-float(p[0]), 4) for p in P], y=[round(float(p[1]), 4) for p in P], turn=[round(a, 4) for a, _ in R], reach=[round(b, 4) for _, b in R]), open(LEVEL + '/gift.json', 'w'))
JOBS7 = [(job_panotop,), (job_frame,), (job_panomoon,), (job_swirl, 0), (job_swirl, 1), (job_giftitem,), (job_streak, 'Streak_Gift', 'gift', [(96, 150, 206), (170, 205, 230), (238, 246, 250)], 97)] + [(job_panostar, i, l) for i in range(11) for l in (0, 1)] + [(job_gifthero, c, j) for c, (n, s, _) in CLIPS.items() for j in range((n + s - 1) // s)]
if __name__ == '__main__':
    t0 = time.time(); pat = sys.argv[1] if len(sys.argv) > 1 else ''; R = []; giftdata(); print('主角落脚点', HERO)
    if pat in 'job_pano': R += job_pano(); print('%4.0f 秒 天空' % (time.time() - t0), flush=True)
    with Pool(6) as P:
        if not os.path.exists(TMPD + '/hollow.png'): P.map(run, PAINT, 1)
        for r, dt, n in P.imap_unordered(run, [j for j in JOBS7 if pat in j[0].__name__ + str(j[1:])], 1):
            R += r
            if dt > 15: print('%4.0f 秒 %s' % (dt, n), flush=True)
    manifest(LEVEL, R); print(len(R), '张', '%.0f 秒' % (time.time() - t0))
