"""把《星月夜》设定稿导出成 Unity 用的透明素材。
复用 ../../../概念图/绘制脚本 里的画笔引擎与动作数据，不修改原文件。
用法：python3 export_art.py [名称过滤]    输出：Assets/Common 与 Assets/Levels/01_StarryNight 下的 Art/Generated
透明通道的做法：同一随机种子分别画在黑底和白底上，两张相减得到精确的透明度。"""
import sys, os, json, math, time
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.abspath(os.path.join(HERE, '..', '..'))
SRC = os.path.abspath(os.path.join(PROJ, '..', '概念图', '绘制脚本'))
COMMON_DIR = os.path.join(PROJ, 'Assets', 'Common', 'Art', 'Generated')
LEVEL_DIR = os.path.join(PROJ, 'Assets', 'Levels', '01_StarryNight', 'Art', 'Generated')
COMMON = ('Hero_', 'Slash_', 'CastArc', 'Blob_', 'Splat_', 'Shot', 'Glow', 'Hud_', 'Hint_', 'RevealNoise', 'Prop_Plank', 'Prop_Brush', 'WhirlFx_', 'Stroke_', 'White')      # 各关共用的素材名前缀
def is_common(n): return n.startswith(COMMON)
def out(n): return os.path.join(COMMON_DIR if is_common(n) else LEVEL_DIR, n + '.png')
sys.path.insert(0, SRC)
import numpy as np
from multiprocessing import Pool
from PIL import Image, ImageDraw
import actors, motion, enemies
from paintlib import Painter, sky, hexc, mix, ribbon, spline, font, gf
from actors import OUT, HERO, GREY, hero, house, church, ridge

ACTOR, ENV, BG = 160, 128, 90        # 每单位像素
YEL = '#ffd23a'

# ------------------------------------------------------------ 输出
def rgba(W, H, seed, draw):
    A = []
    for bg in (0, 255):
        p = Painter(W, H, seed, (bg,) * 3); draw(p); A.append(np.asarray(p.img).astype(np.float32))
    a = 1 - np.clip((A[1] - A[0]).mean(2) / 255, 0, 1)
    c = A[0] / np.maximum(a, .004)[..., None]
    return np.clip(c, 0, 255), a

def emboss(c, a, k=.30):
    L = gf(c @ np.array([.3, .59, .11], np.float32), .8)
    e = np.clip((L - np.roll(np.roll(L, -2, 0), -2, 1)) * k, -20, 20) * (a > .95)
    return np.clip(c + e[..., None], 0, 255)

def save(name, c, a, ppu, px, py, ss=1, crop=True, **extra):
    """px,py：原点（枢轴）在大图中的像素位置，y 向下"""
    pre = np.dstack([c * a[..., None], a * 255])
    if ss > 1:
        H, W = pre.shape[:2]; H -= H % ss; W -= W % ss
        pre = pre[:H, :W].reshape(H // ss, ss, W // ss, ss, 4).mean((1, 3)); px /= ss; py /= ss
    al = pre[..., 3]
    if crop:
        ys, xs = np.nonzero(al > 3); m = 5
        x0, x1 = max(xs.min() - m, 0), min(xs.max() + m + 1, al.shape[1]); y0, y1 = max(ys.min() - m, 0), min(ys.max() + m + 1, al.shape[0])
        pre = pre[y0:y1, x0:x1]; px -= x0; py -= y0; al = pre[..., 3]
    col = pre[..., :3] / np.maximum(al / 255, .004)[..., None]
    # 透明像素填邻近颜色，避免缩放时出现黑边
    w = gf((al > 8).astype(np.float32), 2) + 1e-4
    fill = np.dstack([gf(col[..., i] * (al > 8), 2) / w for i in range(3)])
    col = np.where((al > 8)[..., None], col, fill)
    im = np.dstack([np.clip(col, 0, 255), al]).round().astype('uint8'); h, wd = im.shape[:2]
    Image.fromarray(im).save(out(name), optimize=False)
    return [dict(name=name, ppu=ppu, px=px / wd, py=1 - py / h, w=wd, h=h, **extra)]

# ------------------------------------------------------------ 主角
CLIPS = dict(
    Run=[(n, d, motion.runp(i)) for i, (n, d) in enumerate(motion.RUN)], Jump=motion.JUMP, Combo=motion.COMBO, Dash=motion.DASH,
    Idle=motion.STAND, Hurt=motion.HURT, Down=motion.DOWN, Cast=motion.CAST,
    Wake=[('草稿', 22, motion.L_(motion.STAND[0][2], 'sketch')), ('灰', 14, motion.L_(motion.STAND[0][2], 'grey'))])
GREYRED = {**GREY, 'scarf': HERO['scarf']}
def job_hero(clip, i):
    f = CLIPS[clip][i]; K = dict(f[2]); ss = 2; s = 1.6 * ACTOR * ss; W, H = int(s * 3.6), int(s * 2.7); X, Y = W * .47, H - s * .22
    look = K.get('look', '')
    if clip.startswith('Wake'): K['look'] = look
    def d(p):
        actors.POSE['_'] = K; y = Y - K.get('lift', 0) * s
        if look == 'sketch': hero(p, X, y, s, '_', sketch=True)
        else: hero(p, X, y, s, '_', pal={'grey': GREY, 'greyred': GREYRED}.get(look, HERO))
    c, a = rgba(W, H, 11, d)
    if look == 'sketch': c = np.full_like(c, 1) * np.array([214, 222, 232], np.float32)   # 夜色里草稿线要亮
    else: c = emboss(c, a, .25)
    return save('Hero_%s_%02d' % (clip, i), c, a, ACTOR, X, Y, ss, clip='Hero_' + clip, index=i, ticks=int(f[1]), label=f[0])

TOP = motion.TOP
def job_slash(name, clip, i, a0, a1, cols, n, part):
    """与动作帧同枢轴的颜料挥击弧"""
    K = CLIPS[clip][i][2]; ss = 2; s = 1.6 * ACTOR * ss; W, H = int(s * 3.8), int(s * 2.9); X, Y = W * .45, H - s * .2
    b0, b1 = np.array(K['br'][0]), np.array(K['br'][1]); u = (b1 - b0) / np.linalg.norm(b1 - b0); piv = np.array(K['Af'][1]) - u * .10; ro = TOP - .27 + .12
    A0, A1 = np.deg2rad(a0), np.deg2rad(a1)
    def d(p):
        q = ImageDraw.Draw(p.img); r = p.r
        for k in range(n):
            t = r.beta(1.5, 1) if part == 0 else r.beta(1.1, 1.6); wd = .46 * t ** 1.1 + .02; rr = ro * (1 - wd * r.random())
            c = np.clip(hexc(cols[int(r.integers(len(cols)))]) + r.normal(0, 12, 3), 0, 255).astype(int)
            t1 = min(1., t + r.uniform(.07, .20)); z = A0 + (A1 - A0) * np.linspace(t, t1, 9); w = max(2, int(s * .022 * r.uniform(.6, 1.4) * (1 if part == 0 else .7)))
            q.line([(X + (piv[0] + rr * math.cos(v)) * s, min(Y, Y - (piv[1] + rr * math.sin(v)) * s)) for v in z], fill=tuple(c), width=w, joint='curve')
    c, a = rgba(W, H, 31 + i, d); return save('%s_%d' % (name, part), c, a, ACTOR, X, Y, ss)

# ------------------------------------------------------------ 窗影：把草图部件换成厚涂部件
def _raw_part(b, P, c, n, lw, smooth=False, op=1., k=.16, line=True):
    b.it.append(('q', np.asarray(spline(P) if smooth else P, float), hexc(c) if isinstance(c, str) else np.asarray(c, float), line))
def capture(fn):
    old = enemies.part, enemies.glow; enemies.part = _raw_part; enemies.glow = lambda *a, **k: None
    try: b = motion.Board(10, 10); fn(b)
    finally: enemies.part, enemies.glow = old
    return [i for i in b.it if i[0] == 'q']
def job_shade(tag, i, ticks, label, draw):
    ss = 2; s = enemies.S_U * ACTOR * ss; W, H = int(s * 4.6), int(s * 2.6); X, Y = W * .45, H - s * .15
    items = capture(lambda b: draw(b, X, Y, s))
    def d(p):
        p.rim([q[1] for q in items if q[3]], hexc('#93a4c4'), s * .020, np.array([-s * .003, -s * .005]))
        for _, P, c, line in items:
            small = min(np.ptp(P, axis=0)) < s * .06
            p.part(P, c, sw=s * (.014 if small else .022), sl=s * .10, out=OUT if line else None, ow=s * .013, shade=8 if c.sum() < 60 or not line else 34, jv=5 if c.sum() < 60 else 13, rough=.6)
    c, a = rgba(W, H, 17, d); return save('Shade_%s_%02d' % (tag, i), emboss(c, a, .25), a, ACTOR, X, Y, ss, clip='Shade_' + tag, index=i, ticks=ticks, label=label)
S = enemies.SHADE
SH = dict(Walk=S[0:4], Tell=S[4:7], Lunge=S[7:9], Miss=S[9:11], Hit=S[11:13])
def job_shade_frame(tag, i): f = SH[tag][i]; return job_shade(tag, i, int(f[1]), f[0], lambda b, x, y, s: enemies.shade(b, x, y, s, f[2], 1))
def job_shade_break(i): return job_shade('Break', i, 4, '裂开', lambda b, x, y, s: enemies.shade_break(b, x, y, s, (.3, .8)[i], 1))

# ------------------------------------------------------------ 颜料团、光、界面
BLOBS = ['#2F5DA8', '#7FA8CF', '#a8733a', '#9cc3d6', '#f4c93c', '#28508A']
def job_blob(i, flat):
    R = 46; g = np.random.default_rng(i + 3); P = np.array(enemies.blob(90, 90, R, g, 12))
    if flat: P[:, 0] = 90 + (P[:, 0] - 90) * 1.7; P[:, 1] = 90 + (P[:, 1] - 90) * .34
    c, a = rgba(180, 180, i, lambda p: p.part(spline(P), hexc(BLOBS[i]), sw=9, sl=34, out=OUT, ow=5, shade=30))
    return save('%s_%d' % ('Splat' if flat else 'Blob', i), c, a, ACTOR * 1.3, 90, 90)
def job_shot():
    s = 1.6 * ACTOR * 2; W, H = int(s * 1.0), int(s * .5); X, Y = W * .7, H * .5
    def d(p):
        f = lambda Q: [(X + a * s, Y - c * s) for a, c in Q]
        for i, (a, c, w) in enumerate(((-.30, .05, .030), (-.38, -.03, .022), (-.47, .03, .016), (-.24, -.07, .020))):
            p.part(ribbon(f([(a - .05, c), (a, c), (a + .05, c)]), [w * .4 * s, w * 1.6 * s, w * s], 4), hexc(['#2F5DA8', '#7FA8CF', '#FFE98A'][i % 3]), sw=6, sl=24)
        p.part(f([(.13, 0), (.08, .075), (-.01, .085), (-.10, .055), (-.22, .035), (-.13, .005), (-.24, -.035), (-.08, -.075), (.05, -.08)]), hexc('#7FA8CF'), smooth=True, sw=9, sl=40, out=OUT, ow=6)
        p.part(f([(.085, .005), (.04, .045), (-.04, .035), (-.07, 0), (-.02, -.04), (.05, -.04)]), hexc('#FFE98A'), smooth=True, sw=7, sl=26)
    c, a = rgba(W, H, 5, d); return save('Shot', c, a, ACTOR, X, Y, 2)
def job_glow():
    n = 256; Y, X = np.mgrid[0:n, 0:n] - (n - 1) / 2; r = np.hypot(X, Y) / (n / 2); a = np.clip(1 - r, 0, 1) ** 2 * (3 - 2 * np.clip(1 - r, 0, 1))
    return save('Glow', np.full((n, n, 3), 255.), a.astype(np.float32), 128, n / 2, n / 2, crop=False)
def star_polys(p, x, y, R, lit):
    A, B, C = ('#f0b52e', '#ffd84a', '#fff0a8') if lit else ('#5b667a', '#7f8a9b', '#aab3bf')
    for q, n, c, l, w in ((1.55, 15, A, .36, .17), (1.06, 12, B, .40, .21)):
        for i in range(n):
            a = i * 2 * np.pi / n + p.r.normal(0, .05); u = np.array([np.cos(a), np.sin(a)])
            p.part(ribbon([np.array([x, y]) + u * R * (q - l), np.array([x, y]) + u * R * (q + l * .5)], [R * w, R * w * .5], 4), hexc(c), angle=a, sw=max(2, R * .08), sl=R * .4, out=hexc('#a8661a' if lit else '#323b50') if q > 1.2 else None, ow=max(1, R * .03), shade=8)
    p.part([(x + R * .62 * np.cos(a), y + R * .62 * np.sin(a)) for a in np.linspace(0, 6.28, 17)[:-1]], hexc(C), sw=max(2, R * .12), sl=R * .5, shade=10)
def job_star(lit):
    R = 90; W = R * 5; c, a = rgba(W, W, 8, lambda p: star_polys(p, W / 2, W / 2, R, lit)); return save('Star_Lit' if lit else 'Star_Dim', c, a, 200, W / 2, W / 2, 1)
def job_hud(kind, on):
    def d(p):
        if kind == 'Hp': p.part([(70 + 42 * np.cos(t) * (1 + .1 * np.sin(3 * t)), 70 + 42 * np.sin(t) * (1 + .12 * np.cos(2 * t))) for t in np.linspace(0, 6.28, 15)[:-1]], hexc('#d6402b' if on else '#4a5368'), sw=9, sl=32, out=OUT, ow=8)
        else: p.part([(20, 50), (180, 42), (187, 84), (25, 92)], hexc('#f4c93c' if on else '#4a5368'), angle=0., sw=10, sl=60, out=OUT, ow=8)
    c, a = rgba(210, 140, 3, d); return save('Hud_%s_%s' % (kind, 'On' if on else 'Off'), c, a, 200, 70 if kind == 'Hp' else 20, 70)
HINTS = dict(Move=[('k', 'A'), ('k', 'D'), ('t', '移动')], Jump=[('k', '空格'), ('t', '跳跃，按久一点跳得更高')], Attack=[('k', 'J'), ('t', '挥笔，可连按三下')], Dash=[('k', 'L'), ('t', '冲刺，穿过敌人，撞开栅栏')], Cast=[('k', 'K'), ('t', '泼彩，消耗一格颜料')], End=[('k', 'R'), ('t', '重新开始')])
def job_hint(n):
    z = 60; f = font(z); im = Image.new('RGBA', (1700, 150)); d = ImageDraw.Draw(im); g = np.random.default_rng(5); x = 20
    for k, t in HINTS[n]:
        w = d.textlength(t, font=f)
        if k == 'k':
            w0 = max(w + 44, 100); P = np.array([(x, 24), (x + w0, 20), (x + w0 + 3, 124), (x - 2, 128)]) + g.normal(0, 2, (4, 2)); q = [tuple(v) for v in P]
            d.polygon(q, fill=(240, 226, 186, 255)); d.line(q + q[:2], fill=(19, 26, 51, 255), width=8, joint='curve'); d.text((x + w0 / 2 - w / 2, 38), t, font=f, fill=(19, 26, 51, 255)); x += w0 + 22
        else: d.text((x + 8, 38), t, font=f, fill=(250, 244, 222, 255), stroke_width=7, stroke_fill=(19, 26, 51, 255)); x += w + 30
    im = im.crop((0, 0, int(x) + 10, 150)); A = np.asarray(im).astype(np.float32); return save('Hint_' + n, A[..., :3], A[..., 3] / 255, 200, im.size[0] / 2, 0, crop=False)

# ------------------------------------------------------------ 场景（单位坐标见 VillageBuilder.cs）
def diff_windows(name, W, H, seed, draw, ppu, px, py):
    """同种子画熄灯和亮灯两次，差异部分就是亮着的窗"""
    c0, a0 = rgba(W, H, seed, lambda p: draw(p, False)); c1, a1 = rgba(W, H, seed, lambda p: draw(p, True)); c0, c1 = emboss(c0, a0), emboss(c1, a1)
    m = np.clip((np.abs(c1 - c0).max(2) - 14) / 30, 0, 1) * a1; m = np.clip(gf(m, .8) * 1.3, 0, 1)
    return save(name, c0, a0, ppu, px, py) + save(name + '_Lit', c1, m.astype(np.float32), ppu, px, py)
def job_cottage(k):
    w, top, roofh, roofc, wall, seed, win, chim = COTT[k]; u = ENV; W, H = int((w + 1.6) * u), int((top + .7) * u); X, Y = W / 2, H - .35 * u; f = lambda x, y: (X + x * u, Y - y * u); h = w / 2
    def d(p, lit):
        p.part([f(-h + .35, top - roofh + .25), f(h - .35, top - roofh + .25), f(h - .35, -.1), f(-h + .35, -.1)], hexc(wall), angle=np.pi / 2, sw=10, sl=62, out=OUT, ow=8, grad=hexc('#182a50'))
        p.part([f(-h + .05, top), f(h - .05, top), f(h + .35, top - roofh), f(-h - .35, top - roofh)], hexc(roofc), angle=1.32, sw=10, sl=56, out=OUT, ow=8, accent=hexc('#c98a4a'), pa=.2)
        p.contour([f(-h + .06, top - .05), f(h - .06, top - .05)], hexc('#f0d58a'), 11, False)
        for x in win:
            yb = (top - roofh) * .38; a, b = .62, .80
            p.part([f(x - a / 2, yb), f(x + a / 2, yb), f(x + a / 2, yb + b), f(x - a / 2, yb + b)], hexc('#ffd24a' if lit else '#1c2748'), angle=.8, sw=8, sl=30, out=OUT, ow=7)
            p.contour([f(x, yb), f(x, yb + b)], OUT, 6, False); p.contour([f(x - a / 2, yb + b * .5), f(x + a / 2, yb + b * .5)], OUT, 6, False)
        if chim is not None: p.part([f(chim - .33, .0), f(chim - .33, 1.62), f(chim, 1.80), f(chim + .33, 1.62), f(chim + .33, .0)], hexc('#5b3f2c'), angle=np.pi / 2, sw=8, sl=60, out=OUT, ow=7)
    return diff_windows('Cottage_' + k, W, H, seed, d, u, X, Y)
#        宽   顶高  屋顶高 屋顶色     墙色       种子 窗的位置           门
COTT = dict(A=(8., 4.0, 1.25, '#7a5136', '#54779f', 3, (-2.4, 2.3), .0), B=(9., 4.7, 1.35, '#6b4a35', '#4a6c9a', 4, (-3.0, -.6, 3.1), 1.4), C=(6.5, 5.6, 1.45, '#5e4538', '#456791', 6, (-1.7, 1.8), .1))
def job_church():
    s = 6.4; u = ENV; W, H = int(6.4 * u), int(9.6 * u); X, Y = 2.4 * u, H - .35 * u
    return diff_windows('Church', W, H, 7, lambda p, lit: church(p, X, Y, s * u, lit, 9), u, X, Y)
def job_ground():
    u = ENV; L = 92; W, H = L * u, int(3.0 * u); g = lambda x: .40 * u + 0 * x
    def d(p):
        r = p.r
        p.part([(-20, .40 * u), (W + 20, .40 * u), (W + 20, H + 20), (-20, H + 20)], hexc('#6f5f4c'), angle=lambda x, y: .10 * np.sin(x / 110. + y / 45.), sw=10, sl=64, grad=hexc('#162447'), accent=hexc('#b08a4e'), pa=.13, shade=20)
        for i in range(330):      # 路面石块
            x = r.uniform(0, W); y = r.uniform(.62, 1.25) * u; w, h = r.uniform(.22, .55) * u, r.uniform(.10, .19) * u
            p.part([(x + w * np.cos(t) * .5, y + h * np.sin(t) * .5) for t in np.linspace(0, 6.28, 11)[:-1]], mix(hexc('#7d7566'), hexc('#3f5c86'), r.random()), smooth=True, sw=6, sl=26, out=hexc('#1b2440'), ow=4, shade=16)
        for i in range(520):      # 路边短草
            x = r.uniform(0, W); h = r.uniform(.06, .20) * u; p.line([(x, .46 * u), (x + r.normal(0, 3), .42 * u - h * .6), (x + r.normal(0, 9), .42 * u - h)], hexc(['#4f7050', '#7d8f55', '#2f5a55'][i % 3]), 7)
        X = np.linspace(-20, W + 20, 260); p.contour(np.c_[X, np.full_like(X, .40 * u)], OUT, 9, False); p.contour(np.c_[X, np.full_like(X, .44 * u)], hexc('#f0d58a'), 9, False)
    c, a = rgba(W, H, 9, d); c = emboss(c, a); o = []; n = 2; w = W // n
    for i in range(n): o += save('Ground_%d' % i, c[:, i * w:(i + 1) * w], a[:, i * w:(i + 1) * w], u, 0, .40 * u, crop=False)
    return o
def job_prop(n):
    u = ENV; W, H = 4 * u, 4 * u; X, Y = W / 2, H - .4 * u; f = lambda x, y: (X + x * u, Y - y * u); B = lambda x0, y0, x1, y1: [f(x0, y0), f(x1, y0), f(x1, y1), f(x0, y1)]
    k = dict(sw=9, sl=44, out=OUT, ow=8); top = lambda p, x0, x1, y: p.contour([f(x0, y - .03), f(x1, y - .03)], hexc('#f0d58a'), 10, False)
    def d(p):
        r = p.r
        if n == 'Wall':
            for j in range(3):
                x = -.62 + (.12 if j % 2 else 0); y = j * .4
                for w in (.42, .5, .36) if j % 2 else (.5, .4, .38): p.part(B(max(x, -.62), y, min(x + w, .62), y + .4), mix(hexc('#6d7f9c'), hexc('#7d6a55'), r.random()), angle=0., **k); x += w
            top(p, -.62, .62, 1.2)
        if n == 'Crates':
            for x0, y0, s in ((-.95, 0, .95), (.0, 0, .95), (-.5, .85, .85)):
                p.part(B(x0, y0, x0 + s, y0 + s * .9), hexc('#8a5f3a'), angle=.05, **k); p.part(ribbon([f(x0 + .1, y0 + .1), f(x0 + s - .1, y0 + s * .9 - .1)], [16, 16]), hexc('#a8733a'), sw=6, sl=40, out=OUT, ow=5)
                p.contour([*B(x0 + .07, y0 + .07, x0 + s - .07, y0 + s * .9 - .07)], hexc('#4a3322'), 6)
            top(p, -.5, .35, 1.62); top(p, -.95, -.5, .855); top(p, .35, .95, .855)
        if n == 'Fence':
            for i, x in enumerate((-.55, -.27, .02, .30, .56)): t = .12 * np.sin(i * 2.3) + .12; h = 2.0 + .18 * np.sin(i * 1.9); p.part([f(x - .12, 0), f(x + .12, 0), f(x + .12 + t, h), f(x + t, h + .16), f(x - .12 + t, h)], hexc(['#7a5a3a', '#6b4a35', '#8a6a45'][i % 3]), angle=np.pi / 2 - .06, **k)
            for y in (.55, 1.45): p.part(ribbon([f(-.72, y), f(.80, y + .14)], [22, 22]), hexc('#a8733a'), angle=-.09, sw=8, sl=50, out=OUT, ow=7)
        if n == 'Chimney': p.part(B(-.42, -.3, .42, 1.0), hexc('#7d5a45'), angle=0., sw=9, sl=30, out=OUT, ow=8); p.part(B(-.52, .86, .52, 1.1), hexc('#8d6a50'), angle=0., sw=8, sl=36, out=OUT, ow=7); top(p, -.52, .52, 1.1)
        if n == 'Bush':
            for x, y, R in ((-.55, .45, .52), (.5, .42, .5), (0, .62, .62)): p.part([f(x + R * math.cos(t) * (1 + .14 * math.sin(4 * t)), max(-.05, y + R * .9 * math.sin(t))) for t in np.linspace(0, 6.28, 17)[:-1]], hexc('#24473f'), smooth=True, accent=hexc('#5f7f55'), pa=.2, **k)
        if n == 'Plank': p.part(B(-.09, -.42, .09, .42), hexc('#8a6a45'), angle=np.pi / 2, **k)
    c, a = rgba(W, H, 12, d); return save('Prop_' + n, emboss(c, a), a, u, X, Y)
def job_grass(i):
    u = 110; W, H = int(5.5 * u), int(2.0 * u); X, Y = W / 2, H - .1 * u
    def d(p):
        for k in range(46):
            x = p.r.normal(0, 1.05); h = p.r.uniform(.45, 1.45) * math.exp(-x * x / 3.2); b = p.r.normal(0, .22); P = ribbon([(X + x * u, Y + 6), (X + (x + b * .4) * u, Y - h * .55 * u), (X + (x + b) * u, Y - h * u)], [17, 13, 2], 6); p.part(P, hexc(['#101a33', '#16243f', '#1a2f3c'][k % 3]), angle=np.pi / 2, sw=5, sl=34, shade=12, accent=hexc('#3d5a63'), pa=.12)
    c, a = rgba(W, H, 40 + i, d); return save('Grass_%d' % i, c, a, u, X, Y)

SKY_W, SKY_H, SKY_U = 28., 14., 100
def job_sky():
    W, H = int(SKY_W * SKY_U), int(SKY_H * SKY_U); p = Painter(W, H, 2)
    st = [(.10 * W, .20 * H, 112, 0), (.335 * W, .13 * H, 92, 1), (.50 * W, .34 * H, 84, 0), (.70 * W, .12 * H, 100, 1), (.93 * W, .30 * H, 104, 0), (.20 * W, .47 * H, 76, 1), (.845 * W, .50 * H, 78, 1)]
    c, vx, vy = sky(W, H, [(.235 * W, .24 * H, 215, -1), (.625 * W, .40 * H, 290, 1)], st, None, horizon=.74 * H, seed=6)
    p.field(c, vx, vy, [(11000, 85, 17), (30000, 62, 11), (10000, 44, 7)], accent=hexc('#e9d27a'), pa=.018)
    A = emboss(np.asarray(p.img).astype(np.float32), np.ones((H, W), np.float32), .35); o = save('Sky', A, np.ones((H, W), np.float32), SKY_U, W / 2, H / 2, crop=False)
    F = np.dstack([gf(vx, 6)[::4, ::4] * .5 + .5, -gf(vy, 6)[::4, ::4] * .5 + .5, np.zeros((H // 4, W // 4))]); h, w = F.shape[:2]
    Image.fromarray((F * 255).round().astype('uint8')).save(out('SkyFlow')); return o + [dict(name='SkyFlow', ppu=100, px=.5, py=.5, w=w, h=h, data=True)]
def job_ridge(n):
    L, hh, col, grad, rim, fn, seed = RIDGE[n]; u = BG; W, H = int(L * u), int(hh * u)
    c, a = rgba(W, H, seed, lambda p: ridge(p, lambda x: H - fn(x / u) * u, col, grad, rim=rim, sw=9, sl=60)); return save('Ridge_' + n, emboss(c, a), a, u, W / 2, H, crop=False)
RIDGE = dict(Far=(36., 7., '#31609f', '#1d3d74', '#8fb6cf', lambda x: 4.3 + .6 * np.sin(x / 3.4) + 1.3 * np.exp(-((x - 29) / 5.) ** 2), 1), Near=(46., 5.4, '#28508a', '#1a3766', '#6f9cc8', lambda x: 3.2 + .42 * np.sin(x / 2.5 + 2) + .25 * np.sin(x / 6.), 2))
def job_village():
    u = BG; L = 64; W, H = L * u, int(5.6 * u); Y = H - .3 * u; g = np.random.default_rng(14); H_ = []; x = .6
    while x < L - 3.4:
        w = g.uniform(1.9, 3.0); H_.append((x, g.uniform(.0, .55), w, ['#42648f', '#4a6c9a', '#3f5f8e'][int(g.integers(3))], ['#2a4474', '#34557f', '#4d4048'][int(g.integers(3))])); x += w + g.uniform(.35, 2.6)
    def d(p, lit):
        ridge(p, lambda x: Y - .75 * u + .10 * u * np.sin(x / 210.), '#2a5468', '#1b3550', rim='#7fa08c', acc='#7f955a')
        for a, b, w, wl, rf in sorted(H_, key=lambda q: -q[1]):
            house(p, a * u, Y - b * u, w * u, w * .62 * u, w * .45 * u, wl, rf, lit, 5, 2, 6)
        r = np.random.default_rng(5)
        for i in range(34):
            a, R = r.uniform(0, L) * u, r.uniform(.35, .62) * u; p.part([(a + R * np.cos(t) * (1 + .2 * np.sin(3 * t)), Y - R * .5 + R * .75 * np.sin(t)) for t in np.linspace(0, 6.28, 13)[:-1]], hexc('#24473f'), sw=6, sl=26, out=OUT, ow=5)
        ridge(p, lambda x: Y - .05 * u + .05 * u * np.sin(x / 160.), '#2f5a6b', '#1b3550', rim='#7fa08c', acc='#93a65a')
    return diff_windows('Village', W, H, 14, d, u, W / 2, Y)
def job_noise():
    n = 512; g = np.random.default_rng(9); f = lambda s: (lambda a: a / a.std())(gf(g.normal(0, 1, (n, n)), s, mode='wrap')); a = f(22) * .75 + f(6) * .30
    # 横向拉长一点，像笔触边缘
    b = gf(g.normal(0, 1, (n, n)), (3, 12), mode='wrap'); a = a + b / b.std() * .35; a = np.clip(a / 6 + .5, 0, 1)
    Image.fromarray((a * 255).astype('uint8')).save(out('RevealNoise')); return [dict(name='RevealNoise', ppu=100, px=.5, py=.5, w=n, h=n, data=True)]

Y4 = ['#f4c93c', '#ffe98a', '#7fb0dc', '#e88f2a']; B3 = ['#2F5DA8', '#7FA8CF', '#FFE98A']
def jobs():
    J = [(job_ground, ()), (job_village, ()), (job_sky, ()), (job_church, ()), (job_ridge, ('Far',)), (job_ridge, ('Near',))]
    J += [(job_cottage, (k,)) for k in COTT] + [(job_hero, (c, i)) for c in ('Run', 'Jump', 'Combo', 'Dash', 'Idle', 'Hurt', 'Down', 'Cast', 'Wake') for i in range(len(CLIPS[c]))] + [(job_shade_frame, (t, i)) for t, F in SH.items() for i in range(len(F))] + [(job_shade_break, (i,)) for i in (0, 1)]
    for i, (a0, a1) in motion.SM.items(): J += [(job_slash, ('Slash_%d' % i, 'Combo', i, a0, a1, Y4, 230 if q == 0 else 90, q)) for q in (0, 1)]
    J += [(job_slash, ('CastArc', 'Cast', 1, 166, 10, B3, 110 if q == 0 else 50, q)) for q in (0, 1)]
    J += [(job_blob, (i, f)) for i in range(6) for f in (0, 1)] + [(job_shot, ()), (job_glow, ()), (job_star, (0,)), (job_star, (1,)), (job_noise, ())] + [(job_hud, (k, o)) for k in ('Hp', 'Paint') for o in (0, 1)] + [(job_hint, (n,)) for n in HINTS]
    J += starry_level.jobs()
    J += [(job_ridge, (n,)) for n in ('HillFar', 'HillNear')] + [(job_hero, (c, i)) for c in ('IdleBare', 'RunBare', 'JumpBare', 'WakeBare', 'Whirl') for i in range(len(CLIPS[c]))]
    return J + [(job_prop, (n,)) for n in ('Wall', 'Crates', 'Fence', 'Chimney', 'Bush', 'Plank')] + [(job_grass, (i,)) for i in range(3)]
def run(j):
    t = time.time(); r = j[0](*j[1]); return r, time.time() - t, j[0].__name__ + str(j[1][:2])
sys.modules['export_art'] = sys.modules[__name__]      # 让 starry_level 与子进程用同一份模块
import starry_level
if __name__ == '__main__':
    pat = sys.argv[1] if len(sys.argv) > 1 else ''; t0 = time.time(); M = {}
    for d in (COMMON_DIR, LEVEL_DIR):
        os.makedirs(d, exist_ok=True); mf = os.path.join(d, 'manifest.json')
        if os.path.exists(mf): M.update({e['name']: e for e in json.load(open(mf))['items']})
    J = [j for j in jobs() if pat in j[0].__name__ + str(j[1])]
    with Pool(6) as P:
        for r, dt, n in P.imap_unordered(run, J, 1):
            for e in r: M[e['name']] = e
            if dt > 6: print('%5.1fs %s' % (dt, n), flush=True)
    for d, k in ((COMMON_DIR, True), (LEVEL_DIR, False)):
        json.dump(dict(items=sorted((e for e in M.values() if is_common(e['name']) == k), key=lambda e: e['name'])), open(os.path.join(d, 'manifest.json'), 'w'), ensure_ascii=False, indent=1)
    starry_level.write_terrain(LEVEL_DIR); starry_level.write_poses(LEVEL_DIR)
    print(len(J), 'jobs', '%.1fs' % (time.time() - t0))
