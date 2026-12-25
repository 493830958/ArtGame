"""把定稿的大笔触场景部件拼成 ②村庄（含①醒来）用的图。只读取 概念图/，不修改它。
用法：python3 export_village.py [名称过滤]
定稿画面每单位 66 像素；这里按部件原尺寸输出，凡是 kit.py / seg.py 里以像素写的参数都乘上对应倍数。"""
import sys, time
sys.dont_write_bytecode = True
from paintout import *
sys.path.insert(0, ROOT + '/场景背景')
import kit, seg
from kit import part, tone, put, grayL, new
from PIL import Image
from multiprocessing import Pool
rp = kit.rp; CAM = 36                                    # 村庄镜头活动范围的中点
VIEW = 24.6                                              # 超宽屏（21:9）时画面的宽度，单位
def arr(i): return np.asarray(i).astype(np.float32)
def img(a): return Image.fromarray(np.clip(a, 0, 255).astype('uint8'))
def width(f): return VIEW + 2 * 48 * f                   # 视差比例为 f 的一层，要多宽才不露底

def shade(L, blur, f, dy):
    """kit.shade 平移暗影时会从底边绕到顶边；先垫一段空白再裁掉。"""
    n = int(blur * 4 + dy); B = new(L.width, L.height + 2 * n); B.paste(L, (0, n)); a = arr(L)[-1:]
    if a[..., 3].mean() > 200: B.paste(L.crop((0, L.height - 1, L.width, L.height)).resize((L.width, n)), (0, n + L.height))      # 底边是实心的（地面），往下延伸
    return kit.shade(B, blur, f, dy).crop((0, n, L.width, n + L.height))

# ------------------------------------------------------------ 天空
SKY_U, SKY_W, SKY_H, SKY_F = 100, 36.4, 14., .12
STARS = [(5.2, 5.0, 2, .52), (11.6, 4.0, 1, .52), (17.8, 5.5, 0, .42), (24.0, 6.1, 3, .55), (30.6, 5.2, 1, .50)]      # 离天空图左上角的位置（单位）、哪种星、大小
STAR = ['大星', '中星', '小星甲', '小星乙']
def job_sky():
    q = SKY_U / 66; w, h = int(SKY_W * SKY_U), int(SKY_H * SKY_U); S = 1.16 * 1.5
    kit.sky('Unity村庄', w, h, [(x * SKY_U, y * SKY_U, R * q, 1, 1) for (x, y, _, _), R in zip(STARS, (70, 52, 84, 52, 60))], k=q, seed=5)
    z = np.load(kit.TMP % '天Unity村庄'); s = z['S']; o = [save(LEVEL, 'SkyVillage', np.dstack([s, np.full(s.shape[:2], 255)]), SKY_U, w / 2, h / 2, crop=False)]
    F = np.dstack([z['vx'].astype('f4') * .5 + .5, -z['vy'].astype('f4') * .5 + .5, np.zeros_like(z['vx'], 'f4')]); img(F * 255 + .5).save(LEVEL + '/SkyVillageFlow.png')
    return o + [dict(name='SkyVillageFlow', ppu=100, px=.5, py=.5, w=F.shape[1], h=F.shape[0], data=True)]
def job_skystar(i): p = arr(tone(part(STAR[i]), (.96, .97, 1.))); return [save(LEVEL, 'SkyStar_%d' % i, p, 100, p.shape[1] / 2, p.shape[0] / 2)]
def job_star(lit):
    p = part('大星'); p = tone(p, (.96, .97, 1.)) if lit else tone(grayL(p), (.62, .66, .74)); a = arr(p); return [save(LEVEL, 'Star_Lit' if lit else 'Star_Dim', a, 280, a.shape[1] / 2, a.shape[0] / 2)]

# ------------------------------------------------------------ 远山、中山、远处的村庄
def job_ridge(name, n, u, f, k):
    """宽度不够就接一段左右翻转的，接缝处交叉渐变"""
    a = arr(tone(part(n), **k)); a = a[:, 40:-40]; b = a[:, ::-1]; w = int(width(f) * u) // 4 * 4; ov = 90; o = a
    while o.shape[1] < w:
        r = np.linspace(0, 1, ov)[None, :, None]; o = np.concatenate([o[:, :-ov], o[:, -ov:] * (1 - r) + b[:, :ov] * r, b[:, ov:]], 1); b = b[:, ::-1]
    o = o[:, :w]; return [save(LEVEL, name, o, u, w / 2, o.shape[0] - 4, crop=False)]
TOWN_U, TOWN_F = 100, .42
def job_town(lit):
    """同 seg.village()：熄灯和亮灯用同一个随机种子，房子位置完全一致"""
    q = TOWN_U / 66; w = int(width(TOWN_F) * TOWN_U) // 4 * 4; up = 330; y = int(up * q); H = int(y + 4.2 * TOWN_U); L = new(w, H); r = np.random.default_rng(8); s = .27 * q; N = ['大屋', '窄屋', '矮屋', '窄屋', '大屋', '矮屋']
    for row, (dy, k) in enumerate(((-34, .86), (0, 1.))):
        x = (-40 + row * 60) * q
        while x < w:
            n = N[int(r.integers(6))]; z = s * k * r.uniform(.9, 1.12); v = dict(seg.VIL, haze=.30 - .12 * row); put(L, n + ('-亮灯' if lit and r.random() < .72 else ''), x, y + dy * q, z, flip=bool(r.random() < .5), **v) if lit else (r.random(), put(L, n, x, y + dy * q, z, flip=bool(r.random() < .5), **v)); x += part(n).width * z + r.uniform(4, 60) * q
            if r.random() < .45: put(L, '小丝柏', x - 10 * q, y + (dy + 4) * q, z * 1.5, mul=(.9, .95, 1.05), haze=.08); x += 40 * q
            if r.random() < .3: put(L, '树丛', x - 20 * q, y + (dy + 6) * q, z * .9, mul=(.8, .9, 1.), haze=.10); x += 60 * q
    e = np.load(kit.TMP % '土')['草']; e = arr(Image.fromarray(e).resize((int(e.shape[1] * q), int(e.shape[0] * q)), Image.LANCZOS)); e = np.tile(e, (2, int(w / e.shape[1]) + 1, 1))[:H - y + int(40 * q), :w]; e = e * .62 + np.array([20, 34, 64]) * .30
    o = new(w, H); o.paste(img(e).convert('RGBA'), (0, H - e.shape[0])); o.alpha_composite(L); return [save(LEVEL, 'VillageTown' + ('_Lit' if lit else ''), o, TOWN_U, w / 2, y, crop=False)]

# ------------------------------------------------------------ 石板街：同 kit.ground()
def earth(seed, cols, q):
    w, h = int(1100 * q), int(420 * q); r = np.random.default_rng(seed); z = kit.gf(r.normal(0, 1, (h, w)), (16 * q, 60 * q), mode='wrap'); z /= z.std(); C = np.array(cols, float); p = np.clip(.5 + .3 * z, 0, .999) * (len(C) - 1); i = p.astype(int); T = C[i] + (C[np.minimum(i + 1, len(C) - 1)] - C[i]) * (p - i)[..., None]
    gy, gx = np.gradient(kit.gf(z, 5 * q)); an = np.clip(np.arctan2(-gx, gy * 2.2 + 1e-6), -9, 9); an = ((an + np.pi / 2) % np.pi - np.pi / 2) * .45; c, Z = rp.paint(T, an, np.zeros((h, w)), [(34 * q, 110 * q, 14 * q, 0, 1), (22 * q, 70 * q, 11 * q, 0, 1)], seed); o = np.clip(rp.light(c, Z * .8), 0, 255); n = int(130 * q); v = np.linspace(0, 1, n)[None, :, None]; o[:, :n] = o[:, :n] * v + o[:, -n:] * (1 - v); return o[:, :-n]
def job_street():
    u = 106; q = u / 66; W = 92 * u; D = int(3.1 * u); lit = 1.18; sink = int(4 * q); st = kit.tile('石板街', W, 1.0, cf=110); hs = st.shape[0]; e = earth(4, kit.EC['石'], q); e = np.tile(e, (1, int(W / e.shape[1]) + 1, 1))[:D, :W]
    col = np.zeros((D, W, 4), 'f4'); col[..., :3] = e; col[..., 3] = 255; col[:hs // 2, :, 3] = 0; k = np.ones((hs, 1, 1), 'f4'); fd = int(hs * .42); k[hs - fd:, 0, 0] = np.linspace(1, 0, fd); a = st[..., 3:] / 255 * k; C = col[:hs]; C[..., :3] = C[..., :3] * (1 - a) + st[..., :3] * a; C[..., 3] = np.maximum(C[..., 3] * (np.arange(hs)[:, None] > hs * .5), st[..., 3])
    v = np.arange(D)[:, None, None]; col[..., :3] *= 1 + (lit - 1) * np.exp(-((v - sink - 9 * q) / (12 * q)) ** 2); col[..., :3] *= 1 - .55 * np.clip((v - hs * .8) / (520 * q), 0, 1); up = int(.8 * u); A = new(W, D + up); A.alpha_composite(img(col), (0, up)); A = arr(shade(A, 16 * q, .42, round(6 * q))); w = W // 2; oy = up + sink
    f = LEVEL + '/Hill_B1_1.png'; b = np.asarray(Image.open(f).convert('RGBA')).copy(); b[:, 1800:, 3] = 0; Image.fromarray(b).save(f)      # 丝柏段的旧地面伸到了村庄左边，x > -20 的部分两段镜头都用不到，擦掉
    return [save(LEVEL, 'Ground_L', A[:, :10 * u][:, ::-1], u, 10 * u, oy, crop=False)] + [save(LEVEL, 'Ground_%d' % i, A[:, i * w:(i + 1) * w], u, 0, oy, crop=False) for i in (0, 1)]

# ------------------------------------------------------------ 能踩屋顶的房子：高度和屋脊宽度按现有碰撞来
#          部件   屋脊左右端  屋脊离底  碰撞(宽,高)  加宽：在墙面空白处接一段     裁掉的横条（两层窗之间的空墙）  烟囱（左,右,底,从左边多远处取屋顶补上）
HOUSE = dict(A=('矮屋', (112, 812), 500, (8., 4.0), [(620, 300)], None, (640, 750, 175, 130)),
             B=('大屋', (44, 696), 706, (9., 4.7), [(690, 604)], (514, 569), (548, 652, 192, 125)),
             C=('窄屋', (50, 362), 752, (6.5, 5.6), [(346, 263), (346, 263)], None, (258, 348, 134, 100)))
def job_house(k):
    n, (x0, x1), top, (cw, ch), seams, band, (c0, c1, cb, cs) = HOUSE[k]; out = []; bot0 = part(n).height - 8; P = (top - (band[1] - band[0] if band else 0)) / ch
    for lit in (False, True):
        a = arr(part(n + ('-亮灯' if lit else ''))).copy(); ry = bot0 - top; a[ry - 4:cb, c0:c1] = a[ry - 4:cb, c0 - cs:c1 - cs]; a[:ry - 4, :, 3] = 0; X1 = x1; base = a      # 装饰烟囱会和真能挡路的烟囱混淆，去掉
        if band: y0, y1 = band; f = 12; m = np.linspace(0, 1, f)[:, None, None]; a = np.concatenate([a[:y0], a[y0:y0 + f] * (1 - m) + a[y1:y1 + f] * m, a[y1 + f:]], 0); base = a
        off = 0
        for xs, dx in seams:
            w = a.shape[1]; o = np.zeros((a.shape[0], w + dx, 4), 'f4'); o[:, :w] = a; r = np.zeros_like(o); off += dx; r[:, off:off + base.shape[1]] = base; m = np.clip((np.arange(w + dx) - (xs + off - dx)) / 14 + .5, 0, 1)[None, :, None]
            for z in (o, r): z[..., :3] *= z[..., 3:] / 255
            o = o * (1 - m) + r * m; o[..., :3] /= np.maximum(o[..., 3:] / 255, 1e-3); a = o; X1 += dx
        by = a.shape[0] - 8; q = P / 66; pad = int(.9 * P); L = new(a.shape[1] + 2 * pad, a.shape[0] + pad); L.alpha_composite(tone(img(a), (.82, .85, .92)), (pad, pad)); cx = pad + (x0 + X1) / 2; ridge_w = cw * P; seg.ridge(L, cx - ridge_w / 2, pad + by - ch * P, ridge_w, .40 * q)
        if not lit: L = shade(L, 22 * q, .42, round(6 * q))
        out += [save(LEVEL, 'Cottage_%s%s' % (k, '_Lit' if lit else ''), L, P, cx, pad + by)]
    return out
def job_church():
    out = []; P = 142; pad = 130
    for lit in (False, True):
        p = tone(part('教堂' + ('-亮灯' if lit else '')), (.86, .88, .95)).transpose(Image.FLIP_LEFT_RIGHT); L = new(p.width + 2 * pad, p.height + pad); L.alpha_composite(p, (pad, pad)); tip = pad + p.width - 481
        if not lit: L = shade(L, 22 * P / 66, .42, 13)
        out += [save(LEVEL, 'Church' + ('_Lit' if lit else ''), L, P, tip, pad + p.height - 8)]      # 枢轴在塔尖正下方
    return out

# ------------------------------------------------------------ 道具
def job_prop(n):
    def one(name, p, u, dark=0, folder=LEVEL, base=4):
        q = u / 66; pad = int(50 * q) if dark else 0; L = new(p.width + 2 * pad, p.height + pad); L.alpha_composite(p, (pad, pad)); L = shade(L, 16 * q, dark, round(6 * q)) if dark else L; return [save(folder, name, L, u, L.width / 2, L.height - base)]
    if n == 'Wall':      # 挡路的矮石墙：1.2 × 1.2 单位，取院墙的两端
        a = arr(part('院墙')); u = 150; w, h = int(1.26 * u), int(1.22 * u); b = np.zeros((h, w, 4), 'f4'); k = w // 2; b[:, :k] = a[2:2 + h, 8:8 + k]; b[:, k:] = a[2:2 + h, -8 - (w - k):-8]; f = 24; m = np.linspace(0, 1, f)[None, :, None]; b[:, k - f // 2:k + f // 2] = a[2:2 + h, 8 + k - f // 2:8 + k + f // 2] * (1 - m) + a[2:2 + h, a.shape[1] - 8 - (w - k) - f // 2:a.shape[1] - 8 - (w - k) + f // 2] * m
        return one('Prop_Wall', tone(img(b), (1.18, 1.22, 1.28)), u, .5, base=2)
    if n == 'Fence': return one('Prop_Fence', tone(part('栅栏').crop((0, 0, 172, 315)), (1.12, 1.16, 1.22)), 132, .5)
    if n == 'Chimney': p = tone(part('烟囱'), (.86, .88, .94)); u = 200 / 1.10; return [save(LEVEL, 'Prop_Chimney', p.crop((0, 0, 200, 330)), u, 100, 8 + 1.1 * u)]      # 枢轴在屋脊上，下面一截被屋脊盖住
    if n == 'Bush': return one('Prop_Bush', tone(part('树丛'), (.8, .88, .96)), 170, base=10)
    if n == 'Cypress': return one('Prop_Cypress', tone(part('小丝柏'), (.8, .86, .95)), 72, base=8)
    if n == 'Olive': return one('Prop_Olive', tone(part('橄榄树'), (.8, .86, .95)), 92, base=10)
    if n == 'Well': return one('Prop_Well', tone(part('水井'), (.92, .94, 1.)), 112, base=8)
    if n == 'Grass': p = tone(part('前景草'), (.62, .68, .80)); return [save(LEVEL, 'Grass_%d' % i, p.resize((int(p.width * s), int(p.height * s)), Image.LANCZOS), 183, p.width * s / 2, p.height * s - 8) for i, s in enumerate((1., .85, .92))]
    if n == 'Brush':     # 和主角手里那支是同一张部件图
        import rig; cv = rig.Cv(200, 420, 100, 400, 1.6 * PPU); cv.grid(rig.T('brush'), 482, 721, 1300, 827, lambda X, Y: ((Y - 774) * .76 / rig.HS, (X - 482) * 1.10 / rig.HS), 4, 1); return [save(COMMON, 'Prop_Brush', cut(cv), PPU, 100, 400)]
JOBS = [(job_sky,), (job_street,), (job_town, False), (job_town, True), (job_ridge, 'VillageFar', '远山', 103, .17, seg.FAR), (job_ridge, 'VillageMid', '中山', 94, .27, seg.MID), (job_church,), (job_star, 0), (job_star, 1)] + [(job_skystar, i) for i in range(4)] + [(job_house, k) for k in HOUSE] + [(job_prop, n) for n in ('Wall', 'Fence', 'Chimney', 'Bush', 'Cypress', 'Olive', 'Well', 'Grass', 'Brush')]
def run(j): t = time.time(); return j[0](*j[1:]), time.time() - t, str(j[1:])
if __name__ == '__main__':
    if not os.path.exists(kit.TMP % '土'): seg.bake('土')
    t0 = time.time(); pat = sys.argv[1] if len(sys.argv) > 1 else ''; J = [j for j in JOBS if pat in j[0].__name__ + str(j[1:])]
    R = []
    with Pool(6) as P:
        for r, dt, n in P.imap_unordered(run, J, 1):
            R += r
            if dt > 15: print('%4.0f 秒 %s' % (dt, n), flush=True)
    C = [e for e in R if e['name'] == 'Prop_Brush']; manifest(LEVEL, [e for e in R if e not in C], lambda e: e['name'] in ('Village', 'Village_Lit', 'Ridge_Far', 'Ridge_Near'))
    if C: manifest(COMMON, C)
    print(len(R), '张', '%.0f 秒' % (time.time() - t0))
