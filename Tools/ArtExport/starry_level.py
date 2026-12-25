"""《星月夜》除村庄以外各分段的素材：山丘、云、月亮、漩涡、涡卷、碎星、丝柏、结尾全景。
由 export_art.py 调用；造型和配色全部来自 概念图/绘制脚本，不修改原文件。"""
import math, json, os
import numpy as np
from PIL import Image, ImageDraw
from scipy.interpolate import PchipInterpolator
import export_art as E
from export_art import rgba, emboss, save, ACTOR, ENV, capture
import actors, motion, enemies, boss
from actors import OUT, house, church, ridge, cloud, cypress, tangle
from paintlib import Painter, sky, hexc, mix, ribbon, spline, font, gf

YEL = '#ffd23a'; EDGE = '#f0d58a'; U = 100
# ------------------------------------------------------------ 主角：空手（捡到画笔之前）与旋风冲刺
def bare(K): K = dict(K); K['br'] = ((0, -9.), (0, -8.)); return K
CL = E.CLIPS
E.CLIPS.update(IdleBare=[(n, d, bare(K)) for n, d, K in CL['Idle']], RunBare=[(n, d, bare(K)) for n, d, K in CL['Run']], JumpBare=[(n, d, bare(K)) for n, d, K in CL['Jump']],
               WakeBare=[(n, d, bare(K)) for n, d, K in CL['Wake']], Whirl=motion.WHIRL)
def job_swirl(i, front):
    s = 1.6 * ACTOR; W, H = int(s * 2.8), int(s * 1.6); X, Y = W * .52, H - s * .25; b = motion.Board(10, 10); motion.vortex(b, X, Y, s, .9 + i * 2.1, bool(front), motion.VX[i], i == 4)
    def d(p):
        for q in b.it:
            if q[0] == 'p' and q[2] is not None: p.part(q[1], q[2], sw=4, sl=22, shade=18, rough=.5)
    c, a = rgba(W, H, 5 + i, d); return save('WhirlFx_%s_%d' % ('F' if front else 'B', i), c, a * (.95 if front else .6), ACTOR, X, Y)
def job_brush():
    s = 1.6 * ACTOR * 2; W, H = int(s * .5), int(s * 1.3); X, Y = W / 2, H - s * .1; f = lambda x, y: (X + x * s, Y - y * s); k = dict(sw=6, sl=30, out=OUT, ow=5)
    def d(p):
        P = [ribbon([f(0, 0), f(0, .72)], [.022 * s, .036 * s]), ribbon([f(0, .70), f(0, .80)], [.05 * s, .07 * s]), spline([f(-.036, .80), f(-.062, .87), f(-.035, .95), f(.01, 1.035), f(.045, .95), f(.06, .87), f(.036, .80)])]
        p.rim(P, hexc('#ffe9a0'), 14, np.array([-1, -2]))
        for q, c in zip(P, ('#a8733a', '#c9c6b0', '#f4c93c')): p.part(q, hexc(c), **k)
    c, a = rgba(W, H, 6, d); return save('Prop_Brush', emboss(c, a), a, ACTOR, X, Y, 2)
STROKE = [('#7FA8CF', .20), ('#2F5DA8', .24), ('#9cc3d6', .14), ('#4d80ba', .18)]
def job_stroke(i):
    c0, w = STROKE[i]; u = 120; W, H = int(3.6 * u), int(1.0 * u); z = np.linspace(-1.5, 1.5, 9); P = np.c_[W / 2 + z * u, H / 2 + (.13 * np.sin(z * 2.1 + i * 1.7)) * u]
    c, a = rgba(W, H, 20 + i, lambda p: p.part(ribbon(P, [w * .15 * u, w * u, w * .9 * u, w * .12 * u], 5), hexc(c0), sw=5, sl=40, shade=22)); return save('Stroke_%d' % i, c, a, u, W / 2, H / 2)
def job_sweep():
    u = 100; W, H = int(4.6 * u), int(1.6 * u)
    def d(p):
        q = ImageDraw.Draw(p.img); r = p.r
        for k in range(150): t = r.beta(1.6, 1.1); x = t * 4.0 * u + 20; l = r.uniform(.3, 1.0) * u; y = H - 8 - r.beta(1, 2.4) * (.25 + .95 * t) * u; q.line([(max(6, x - l), y + 3), (x, y)], fill=tuple(int(v) for v in np.clip(hexc([YEL, '#ffe98a', '#e88f2a'][k % 3]) + r.normal(0, 8, 3), 0, 255)), width=int(r.integers(3, 8)))
    c, a = rgba(W, H, 7, d); return save('Sweep', c, a, u, 0, H - 4, crop=False)

# ------------------------------------------------------------ 涡卷、碎星
def enemy(name, i, ticks, label, clip, draw, WU, HU, ox, oy, seed=17):
    ss = 2; s = ACTOR * ss; W, H = int(WU * s), int(HU * s); X, Y = ox * s, H - oy * s; it = capture(lambda b: draw(b, X, Y, s))
    def d(p):
        p.rim([q[1] for q in it if q[3]], hexc('#93a4c4'), s * .030, np.array([-s * .004, -s * .008]))
        for _, P, c, line in it: m = min(np.ptp(P, axis=0)); p.part(P, c, sw=max(4, min(s * .034, m * .3)), sl=s * .15, out=OUT if line else None, ow=s * .018, shade=30, rough=.6)
    c, a = rgba(W, H, seed, d); return save(name, emboss(c, a, .25), a, ACTOR, X, Y, ss, clip=clip, index=i, ticks=ticks, label=label)
Cu, St = enemies.CURL, enemies.STAR
CURL = dict(Walk=Cu[0:2], Tell=Cu[2:5], Roll=Cu[5:9], Bump=Cu[9:10], Rebound=Cu[10:11], Dizzy=Cu[11:13], Recover=Cu[13:14], Deflect=Cu[14:15], Hit=Cu[15:16])
SHARD = dict(Float=St[0:4], Tell=St[4:7], Fire=St[7:9], Hit=St[9:10])
def job_curl(t, i): f = CURL[t][i]; K = dict(f[2]); K['lift'] = 0; return enemy('Curl_%s_%02d' % (t, i), i, f[1], f[0], 'Curl_' + t, lambda b, x, y, s: enemies.roll(b, x, y, enemies.R_U * s, K, 1), 3.6, 2.6, 1.7, .3)
def job_curl_break(i): return enemy('Curl_Break_%02d' % i, i, 4, '散开', 'Curl_Break', lambda b, x, y, s: enemies.unroll(b, x, y, enemies.R_U * s, (.2, .8)[i]), 5.6, 2.4, 2.8, .3)
def job_shard(t, i): f = SHARD[t][i]; K = dict(f[2]); K['dy'] = 0; K['aim'] = 0; return enemy('Shard_%s_%02d' % (t, i), i, f[1], f[0], 'Shard_' + t, lambda b, x, y, s: enemies.star(b, x, y, enemies.K_U * s, K), 2.4, 2.4, 1.2, 1.2)
def job_shard_break(i): return enemy('Shard_Break_%02d' % i, i, 4, '裂开', 'Shard_Break', lambda b, x, y, s: enemies.star_break(b, x, y, enemies.K_U * s, (.3, .8)[i]), 3., 3., 1.5, 1.5)
def job_spike():
    u = ACTOR; W, H = int(1.4 * u), int(.5 * u); y = H / 2; f = lambda x, k: (W * .5 + x * u, y - k * u)
    def d(p): p.part([f(.36, 0), f(0, .075), f(-.42, 0), f(0, -.075)], hexc(YEL), angle=0., sw=5, sl=30, out=hexc('#8a5a12'), ow=4, shade=8); p.part([f(.22, 0), f(0, .03), f(-.25, 0), f(0, -.03)], hexc('#fff6cf'), angle=0., sw=3, sl=20, shade=0)
    c, a = rgba(W, H, 4, d); return save('Spike', c, a, u, W * .5, y)
def job_aim():
    u = 100; c, a = rgba(130, 30, 4, lambda p: p.line([(10, 15), (60, 14), (120, 15)], hexc('#ffd23a'), 7)); return save('Aim', c, a, u, 10, 15)

# ------------------------------------------------------------ 丝柏：分件，由引擎按控制点变形
def raw_P(b, P, c, n, lw, k=0, line=1, op=1.): b.it.append(('q', np.asarray(P, float), hexc(c) if isinstance(c, str) else np.asarray(c, float), line is not None))
def grab(fn):
    old = boss.P_, boss.glow; boss.P_ = raw_P; boss.glow = lambda *a, **k: None
    try: b = motion.Board(10, 10); fn(b)
    finally: boss.P_, boss.glow = old
    return [q for q in b.it if q[0] in 'pq']
def paint_items(p, it, u, tree=0, ow=.03):
    ang = (lambda X, Y: -np.pi / 2 + .6 * np.sin(Y / (tree * u * .045) + X / (.68 * u))) if tree else 'contour'
    for q in it:
        if q[0] == 'q': p.part(q[1], q[2], angle=ang, sw=u * .075, sl=u * .55, out=hexc('#0b1118') if q[3] else None, ow=max(2, u * ow), shade=30, jv=13, accent=hexc('#93803a') if tree else None, pa=.14)
        elif q[2] is None and q[3] is not None: (p.contour(q[1], q[3], q[4], q[6]) if q[6] or q[4] < u * .05 else p.line(q[1], q[3], q[4] * 1.6, taper=False))
        elif q[2] is not None: p.part(q[1], q[2], sw=u * .06, sl=u * .3, shade=8)
MODES = {'': '', 'Hit': 'hit', 'Calm': 'calm'}
def job_boss_body(m):
    u = U; W, H = int(7.6 * u), int(8.6 * u); X, Y = W / 2, H - .3 * u; K = boss.TR(lean=0., amp=.7, mode=MODES[m])
    def fn(b):
        boss.body(b, X, Y, u, K, K['w'], K['h'], 0.)
        if m != 'Calm':
            g = lambda q: (X + q[0] * u, Y - q[1] * u)
            for V in ([(-1.75, .9), (-.5, .95), (1.0, 1.0), (1.45, 2.0), (.9, 2.5)], [(1.3, 3.9), (.4, 3.75), (-.8, 3.55), (-1.0, 4.4)]): boss.P_(b, ribbon([g(q) for q in V], [u * .05, u * .15, u * .13, u * .03], 7), '#4a3b22', '枝条', 2)
    it = grab(fn); c, a = rgba(W, H, 7, lambda p: paint_items(p, it, u, 7.4)); return save('Boss_Body' + m, emboss(c, a), a, u, X, Y, crop=False)
def job_boss_half(side, m):
    u = U; W, H = int(4.6 * u), int(8.0 * u); X, Y = W / 2, H - .3 * u; K = boss.TR(lean=0., amp=.7, mode=MODES[m]); L = side == 'L'
    it = grab(lambda b: boss.body(b, X, Y, u, K, K['w'] * .5, K['h'] * (.95 if L else .88), (-.10 if L else .10), 0., 7 if L else 9, 4)); c, a = rgba(W, H, 7, lambda p: paint_items(p, it, u, 7.4)); return save('Boss_Half%s%s' % (side, m), emboss(c, a), a, u, X, Y, crop=False)
def job_boss_hollow():
    u = U; W, H = int(4.6 * u), int(5.8 * u); X, Y = W / 2, H - .2 * u; z = np.linspace(0, 1, 24); q = np.r_[-1.85 * np.sin(np.pi * z) ** .6, (1.85 * np.sin(np.pi * z) ** .6)[::-1]]; yy = np.r_[z, z[::-1]] * 7.4 * .72
    def d(p):
        p.part(np.c_[X + q * u, Y - yy * u], hexc('#0f1a14'), sw=9, sl=60, out=hexc('#0b1118'), ow=4, shade=8)
        for y0, y1 in ((1.1, 1.6), (3.4, 3.0), (4.2, 4.5)): p.part(ribbon([(X - 1.95 * u, Y - y0 * u), (X, Y - ((y0 + y1) / 2 - .25) * u), (X + 1.95 * u, Y - y1 * u)], [u * .16, u * .07, u * .16], 6), hexc('#4a3b22'), sw=6, sl=40, out=hexc('#0b1118'), ow=3)
    c, a = rgba(W, H, 8, d); return save('Boss_Hollow', emboss(c, a), a, u, X, Y, crop=False)
def job_boss_core(hit):
    u = 130; W = int(3.0 * u); X = Y = W / 2; R = u * .76
    def d(p):
        for i in range(13): t = i * 2 * np.pi / 13; v = np.array([np.cos(t), np.sin(t)]); A = np.array([X, Y]); p.line([A + v * R * .9, A + v * R * 1.2, A + v * R * (1.6 if i % 2 else 1.36)], hexc('#7FA8CF' if hit else '#cfe0e4'), u * .07)
        p.part(spline(enemies.blob(X, Y, R, np.random.default_rng(5), 11)), hexc('#7FA8CF' if hit else '#e2ebea'), sw=8, sl=40, out=OUT, ow=4, shade=16); p.part(spline(enemies.blob(X, Y, R * .5, np.random.default_rng(6), 8)), hexc('#ffffff'), sw=6, sl=30, shade=0)
    c, a = rgba(W, W, 9, d); return save('Boss_Core' + ('Hit' if hit else ''), c, a, u, X, Y, crop=False)
ARM = dict(R=(6.8, 1.02, 3, 26), L=(5.4, .86, 8, 20))
def job_boss_arm(side, m):
    L, w, seed, leaves = ARM[side]; u = U; W, H = int((L + 3.0) * u), int(3.6 * u); X, Y = 1.0 * u, 2.0 * u; c0 = motion.Cap(); tangle(c0, [(X + L * u * t, Y) for t in (0, .25, .5, .75, 1)], w * u, 5, seed, 1.7, leaves); t = MODES[m]
    def d(p):
        for P, col in c0.o:
            if t: col = mix(col, hexc('#6f9a55' if t == 'hit' else '#3f6b45'), .55 if t == 'hit' else .3)
            p.part(P, col, sw=5, sl=30, out=hexc('#0b1118'), ow=2.4, shade=34, accent=hexc('#93803a'), pa=.16)
    c, a = rgba(W, H, 11, d); return save('Boss_Arm%s%s' % (side, m), emboss(c, a), a, u, X, Y, crop=False)
def job_boss_star(st):
    u = 200; R = .42 * u; W = int(R * 5); X = W / 2
    if st == 'Vine': d = lambda p: [p.part(ribbon([(X - R * 1.5, X + R * (k + .35)), (X, X + R * k * .75), (X + R * 1.5, X + R * (k - .35))], [R * .08, R * .17, R * .08], 5), hexc('#2a3a22'), sw=5, sl=30, out=hexc('#0b1118'), ow=4) for k in (-.62, .66)]
    else: it = grab(lambda b: boss.bstar(b, X, X, R, int(st))); d = lambda p: paint_items(p, it, u * .7)
    c, a = rgba(W, W, 13, d); return save('Boss_Star_' + str(st), c, a, u, X, X)
def job_root(i):
    u = 120; W, H = int(2.4 * u), int(2.6 * u); X, Y = W * .45, H - .15 * u; it = grab(lambda b: boss.root(b, X, Y, u, 0, 2.1, i + 1)); c, a = rgba(W, H, 14 + i, lambda p: paint_items(p, it, u)); return save('Root_%d' % i, emboss(c, a), a, u, X, Y)
def job_blade(lit):
    u = 130; W, H = int(1.0 * u), int(2.0 * u); X, Y = W / 2, H - .25 * u; it = grab(lambda b: boss.blade(b, X, Y, u, 0, 0, 0., bool(lit))); it = [('p', q[1], q[2], q[3], q[4], q[5], q[6], 1.) if q[0] == 'p' else q for q in it]
    # 刀尖会被草图脚本截在地面以上，这里把原点放低，整片都画出来
    it = grab(lambda b: boss.blade(b, X, Y + 4 * u, u, 0, 4, 0., bool(lit))); c, a = rgba(W, H, 15, lambda p: paint_items(p, it, u)); return save('Blade_%d' % lit, c, a, u, X, Y)

# ------------------------------------------------------------ 山丘：地形高度与碰撞共用同一份数据
TERRAIN = dict(H1=[(80, 0), (82, 0), (86, .15), (92, 1.2), (97, 1.8), (102, 2.6), (106, 3.0), (119.5, 3.0), (121, 3.2)], V1=[(121, -1.2), (124, -1.35), (128, -1.15), (131, -1.2)],
               H2=[(131, 4.2), (134, 4.8), (138, 5.6), (142, 6.2), (145, 6.2)], H3=[(153, 7.2), (156, 8.2), (159, 10.8), (161, 12.), (187, 12.)], B1=[(-66, 0), (-10, 0)])
BOTTOM = dict(H1=-4.2, V1=-4.2, H2=-4.2, H3=1., B1=-3.)
def terrain_fn(k): P = np.array(TERRAIN[k], float); return PchipInterpolator(P[:, 0], P[:, 1])
def write_terrain(d):
    o = []
    for k, P in TERRAIN.items():
        f = terrain_fn(k); n = int(round((P[-1][0] - P[0][0]) / .25)); X = np.linspace(P[0][0], P[-1][0], n + 1); o.append(dict(name=k, x0=float(P[0][0]), step=float(X[1] - X[0]), h=[round(float(v), 4) for v in f(X)]))
    json.dump(dict(items=o), open(os.path.join(d, 'terrain.json'), 'w'))
def job_hill(k):
    P = TERRAIN[k]; f = terrain_fn(k); x0, x1 = P[0][0], P[-1][0]; b = BOTTOM[k]; top = max(q[1] for q in P) + .5; u = U; pad = .15; W, H = int((x1 - x0 + 2 * pad) * u), int((top - b) * u); X = lambda x: (x - x0 + pad) * u; Y = lambda y: (top - y) * u; green = k == 'B1'
    def d(p):
        x = np.linspace(x0, x1, 160); T = np.c_[X(x), Y(f(x))]; poly = np.vstack([T, [[X(x1), H + 30], [X(x0), H + 30]]]); r = p.r
        fy = lambda px: f(np.clip(px / u + x0 - pad, x0, x1)); ang = lambda a, c: -np.arctan((fy(a + 8.) - fy(a - 8.)) * u / 16.) + .22 * np.sin(a / 95. + c / 48.)
        p.part(poly, hexc('#2f5a55' if green else '#2c5a8e'), angle=ang, grad=hexc('#152c36' if green else '#152a5a'), sw=11, sl=66, shade=30, accent=hexc('#a2a85a' if green else '#8fb6cf'), pa=.13)
        for i in range(int((x1 - x0) * 5)):
            q = r.uniform(x0 + .1, x1 - .1); h = r.uniform(.06, .22); p.line([(X(q), Y(f(q) - .05)), (X(q) + r.normal(0, 3), Y(f(q) + h * .6)), (X(q) + r.normal(0, 9), Y(f(q) + h))], hexc((['#4f7050', '#7d8f55', '#2f5a55'] if green else ['#5f8fae', '#7fa08c', '#3d6f9a'])[i % 3]), 7)
        sides = np.vstack(([] if k == 'H1' else [[[X(x0), H + 10]]]) + [T, [[X(x1), H + 10]]]); p.contour(sides if k != 'V1' else T, OUT, 9, False); p.contour(T + [0, 5], hexc(EDGE), 9, False)
    c, a = rgba(W, H, 9, d); c = emboss(c, a)
    if k == 'H1':        # 和村庄的石子路衔接：左边两个单位按笔触形状渐隐
        yy, xx = np.mgrid[0:H, 0:W]; g = gf(np.random.default_rng(4).normal(0, 1, (H, W)), (5, 22)); a = a * np.clip((xx / u - 1.1 + g / g.std() * .35) / .12, 0, 1).astype(np.float32)
    o = []; n = max(1, round(W / 2400)); w = W // n
    for i in range(n): o += save('Hill_%s_%d' % (k, i), c[:, i * w:(i + 1) * w if i < n - 1 else W], a[:, i * w:(i + 1) * w if i < n - 1 else W], u, pad * u if i == 0 else 0, top * u, crop=False)
    return o
def job_pad():
    u = 120; W, H = int(4.2 * u), int(2.3 * u); X, Y = W / 2, .3 * u; f = lambda x, y: (X + x * u, Y - y * u)
    def d(p):
        p.part([f(-1.62, .0), f(1.62, .0), f(1.5, -.45), f(.95, -.95), f(.3, -1.5), f(-.25, -1.62), f(-.8, -1.1), f(-1.45, -.5)], hexc('#2c5a8e'), sw=10, sl=54, out=OUT, ow=8, grad=hexc('#1a3766'), accent=hexc('#8fb6cf'), pa=.16)
        for s_, o in ((1, .62), (-1, -.62)): t = np.linspace(-1.6, 3.6, 14); r = .42 * (1 - .72 * (t + 1.6) / 5.2); p.part(ribbon([f(o + s_ * r_ * math.cos(v), -.55 - r_ * math.sin(v)) for v, r_ in zip(t, r)], [5, 15, 14, 4], 4), hexc('#8fb6cf'), sw=6, sl=36, shade=14)
        p.contour([f(-1.6, -.03), f(1.6, -.03)], hexc(EDGE), 11, False)
    c, a = rgba(W, H, 12, d); return save('Prop_WavePad', emboss(c, a), a, u, X, Y)
CLOUDS = dict(S=(3.4, .95, 3), M=(5.0, 1.15, 5), L=(7.6, 1.3, 8))
def job_cloud(k):
    w, h, seed = CLOUDS[k]; u = 110; W, H = int((w + .8) * u), int((h * 1.75 + .5) * u); X, Y = W / 2, .3 * u; c, a = rgba(W, H, seed, lambda p: cloud(p, X, Y, w * u, h * u)); return save('Cloud_' + k, emboss(c, a), a, u, X, Y)
def job_moon():
    R = 4.2; u = 90; W = int(9.4 * u); x = y = W / 2; r = R * u; ang = lambda X, Y: np.arctan2(Y - y, X - x) + np.pi / 2; t = np.linspace(0, 2 * np.pi, 48, endpoint=False)
    def d(p):
        p.part(np.c_[x + r * .97 * np.cos(t), y + r * .97 * np.sin(t)], mix(hexc('#b9cf9c'), hexc('#f6cf45'), .42), angle=ang, sw=12, sl=56, shade=0)
        a = np.linspace(-1.25, 1.75, 26); o = np.c_[x + r * np.cos(a), y + r * np.sin(a)]; b = a[::-1]; k = np.sin(np.linspace(0, np.pi, 26)); q = np.c_[x + r * (1 - .52 * k) * np.cos(b), y + r * (1 - .52 * k) * np.sin(b)]; p.part(np.vstack([o, q]), hexc('#ffac1c'), angle=ang, sw=11, sl=52, shade=10, jv=15, dens=1.3)
    c, a = rgba(W, W, 21, d); return save('Moon', emboss(c, a), a, u, x, y)
def job_halo():
    u = 45; W = int(48 * u); x = W / 2
    def d(p):
        r = p.r
        for R in (6.6, 9.4, 12.2, 15., 17.8, 20.6):
            n = int(R * 2 * np.pi / 1.5)
            for i in range(n):
                t0 = i * 2 * np.pi / n + r.normal(0, .02); l = r.uniform(.8, 1.35) / R; q = R + r.normal(0, .14); z = np.linspace(t0, t0 + l, 5); f = np.clip((R - 6) / 15, 0, 1); p.part(ribbon(np.c_[x + q * u * np.cos(z), x + q * u * np.sin(z)], [3, 9, 8, 2], 3), mix(mix(hexc('#f6cf45'), hexc('#b9cf9c'), f), hexc('#4d80ba'), .25 + .45 * f), sw=4, sl=24, shade=6)
    c, a = rgba(W, W, 22, d); return save('MoonHalo', c, a * .8, u, x, x)
# ------------------------------------------------------------ 天空
def skyimg(name, W, H, vort, stars, moon=None, horizon=None, seed=6, base=.36, ppu=100, alpha=None, passes=((11000, 85, 17), (30000, 62, 11), (10000, 44, 7)), pseed=2):
    p = Painter(W, H, pseed); c, vx, vy = sky(W, H, vort, stars, moon, horizon=horizon, seed=seed, base=base); p.field(c, vx, vy, passes, accent=hexc('#e9d27a'), pa=.02)
    a = np.ones((H, W), np.float32) if alpha is None else alpha.astype(np.float32); A = emboss(np.asarray(p.img).astype(np.float32), np.ones((H, W), np.float32), .35); o = save(name, A, a, ppu, W / 2, H / 2, crop=False); return o + flow(name, vx, vy)
def flow(name, vx, vy, m=1.):
    F = np.dstack([gf(vx * m, 6)[::4, ::4] * .5 + .5, -gf(vy * m, 6)[::4, ::4] * .5 + .5, np.zeros_like(vx[::4, ::4])]); h, w = F.shape[:2]; Image.fromarray((np.clip(F, 0, 1) * 255).round().astype('uint8')).save(E.out(name + 'Flow')); return [dict(name=name + 'Flow', ppu=100, px=.5, py=.5, w=w, h=h, data=True)]
def job_skies(n):
    W, H = 2800, 1400
    if n == 'Moon': return skyimg('SkyMoon', W, H, [(.16 * W, .62 * H, 240, 1)], [(.12 * W, .16 * H, 105, 0), (.36 * W, .10 * H, 80, 1), (.86 * W, .74 * H, 95, 0), (.62 * W, .88 * H, 80, 1), (.92 * W, .20 * H, 80, 1)], seed=11, pseed=5)
    if n == 'High': return skyimg('SkyHigh', W, H, [(.80 * W, .55 * H, 230, -1), (.28 * W, .42 * H, 250, 1)], [(.10 * W, .20 * H, 125, 0), (.90 * W, .16 * H, 130, 1), (.60 * W, .80 * H, 95, 0), (.07 * W, .78 * H, 90, 1), (.54 * W, .10 * H, 75, 1)], seed=8, base=.38, pseed=3)
    if n == 'Boss': return skyimg('SkyBoss', W, H, [(.60 * W, .27 * H, 320, 1)], [(.48 * W, .12 * H, 105, 0), (.74 * W, .09 * H, 90, 1), (.655 * W, .44 * H, 85, 1), (.30 * W, .25 * H, 85, 1)], (.86 * W, .24 * H, 112), horizon=.74 * H, seed=12, base=.33, pseed=4)
    # 大漩涡：固定在世界里的一整个圆，边缘用笔触形状淡出
    N = 2000; y, x = np.mgrid[0:N, 0:N] - N / 2; r = np.hypot(x, y) / (N / 2); g = gf(np.random.default_rng(3).normal(0, 1, (N, N)), 14); a = np.clip((.90 - r + g / g.std() * .035) / .13, 0, 1)
    return skyimg('Vortex', N, N, [(N / 2, N / 2, 800, 1)], [], seed=8, base=.36, ppu=50, alpha=a, passes=((9000, 90, 16), (32000, 64, 10), (12000, 44, 6)), pseed=6)
def job_boss_ridge():
    u = 90; W, H = 40 * u, int(6.4 * u); fn = lambda x: H - (3.6 + .5 * np.sin(x / u / 3.6 + 1)) * u
    def d(p, lit=False):
        ridge(p, fn, '#28508a', '#1a3766', rim='#6f9cc8')
        for x, y, w in ((19, 1.9, 1.7), (21.4, 1.75, 1.5), (27, 1.85, 1.8), (30.5, 2.2, 1.6)): house(p, x * u, H - y * u, w * u, w * .55 * u, w * .42 * u, '#42648f', '#2a4474', lit, 4, 2, 5)
        church(p, 24.6 * u, H - 1.7 * u, 2.6 * u, lit, 5); ridge(p, lambda x: H - (1.35 + .2 * np.sin(x / u / 2.2)) * u, '#2a5468', '#1b3550', rim='#7fa08c', acc='#7f955a')
    c, a = rgba(W, H, 4, d); return save('Ridge_Boss', emboss(c, a), a, u, W / 2, H, crop=False)
E.RIDGE.update(HillFar=(44., 9., '#31609f', '#1d3d74', '#8fb6cf', lambda x: 5.6 + .9 * np.sin(x / 3.1 + .6) + 1.0 * np.sin(x / 7.), 5), HillNear=(54., 6.6, '#28508a', '#1a3766', '#6f9cc8', lambda x: 3.7 + .8 * np.sin(x / 2.7 + 2) + .35 * np.sin(x / 5.2), 6))
# ------------------------------------------------------------ 结尾：全景、画框、作品名
PW, PH, PU = 2400, 1930, 78.125      # 与 概念图/01 相同的构图；主角高 125 像素 = 1.6 单位
PST = [(.315, .545, .058, 0), (.075, .06, .036, 1), (.175, .12, .043, 0), (.31, .06, .036, 1), (.335, .20, .034, 0), (.455, .055, .036, 1), (.585, .115, .046, 0), (.71, .05, .034, 1), (.755, .295, .046, 1), (.055, .33, .036, 1), (.93, .42, .034, 0)]
def job_pano():
    W, H = PW, PH; p = Painter(W, H, 1); st = [(x * W, y * H, R * W, w) for x, y, R, w in PST]
    c, vx, vy = sky(W, H, [(.475 * W, .355 * H, .17 * W, 1), (.645 * W, .475 * H, .088 * W, 1)], st, (.895 * W, .145 * H, .05 * W), horizon=.68 * H); p.field(c, vx, vy, [(16000, 85, 17), (42000, 62, 11), (16000, 44, 7)], accent=hexc('#e9d27a'), pa=.018)
    ridge(p, lambda x: H * (.655 - .125 * np.exp(-((x / W - 1.02) / .25) ** 2) - .03 * np.sin(x / W * 9 + .4)), '#31609f', '#1d3d74', rim='#8fb6cf'); ridge(p, lambda x: H * (.715 - .10 * np.exp(-((x / W - .90) / .17) ** 2) - .018 * np.sin(x / W * 13)), '#27508d', '#17305f', rim='#6f9cc8')
    ridge(p, lambda x: H * (.80 - .03 * np.sin(x / W * 8 + 1) - .03 * np.exp(-((x / W - 1) / .15) ** 2)), '#2f5a6b', '#1b3550', rim='#7fa08c', acc='#93a65a'); r = np.random.default_rng(5)
    for i in range(20): x = W * (.36 + .62 * r.random()); y = H * (.795 + .03 * r.random()); p.part([(x + 34 * np.cos(t) * (1 + .2 * np.sin(3 * t)), y - 14 + 26 * np.sin(t)) for t in np.linspace(0, 6.28, 13)[:-1]], hexc('#24473f'), sw=6, sl=26, out=OUT, ow=4)
    hs = sorted([(W * (.34 + .62 * (i + .5 * r.random()) / 17), H * (.845 + .085 * r.random()), 92 + 50 * r.random()) for i in range(17)], key=lambda q: q[1]); church(p, W * .575, H * .90, 290)
    for x, y, w in hs: house(p, x, y, w, w * .55, w * .42, ['#4a6c9a', '#5b7ea6', '#3f5f8e', '#6d86a0'][int(r.integers(4))], ['#2a4474', '#6b4a35', '#34557f', '#3c4a6a'][int(r.integers(4))], r.random() < .75, 4, 2, 5)
    ridge(p, lambda x: H * (.945 + .012 * np.sin(x / W * 15)), '#24443f', '#142830', rim='#74905a', acc='#a2a85a'); cypress(p, W * .165, H * 1.03, W * .27, H * 1.0, 4, n=9, lean=.02)
    A = emboss(np.asarray(p.img).astype(np.float32), np.ones((H, W), np.float32), .35); B = A.copy(); Y, X = np.mgrid[0:H, 0:W]; o = []
    warm = np.clip((A[..., 0] + A[..., 1] * .6 - A[..., 2] * 1.25) / 60, 0, 1); treem = np.clip((gf((A @ [.3, .59, .11] < 62).astype(np.float32), 5) - .35) * 6, 0, 1)
    for i, (x, y, R, w) in enumerate(PST):       # 没点亮的星：同样的笔触，换成夜空的蓝灰
        d = np.hypot(X - x * W, Y - y * H) / (R * W); m = np.clip((1.22 - d) / .2, 0, 1); L = (A @ [.3, .59, .11])[..., None]; dull = (26 + L * .42) * np.array([.62, .84, 1.35]); k = (m * np.clip(warm * 1.6 + .25, 0, 1) * (1 - treem))[..., None]; B = B * (1 - k) + dull * k
        x0, x1, y0, y1 = [int(np.clip(v, 0, q)) for v, q in ((x * W - R * W * 1.3, W), (x * W + R * W * 1.3, W), (y * H - R * W * 1.3, H), (y * H + R * W * 1.3, H))]; o += save('PanoStar_%02d' % i, A[y0:y1, x0:x1], np.clip((1.24 - d[y0:y1, x0:x1]) / .22, 0, 1).astype(np.float32), PU, W / 2 - x0, H / 2 - y0, crop=False)
    q = Y / H < .60 + .02 * np.sin(X / W * 9); return o + save('Pano', B, np.ones((H, W), np.float32), PU, W / 2, H / 2, crop=False) + flow('Pano', vx, vy, gf((q & (treem < .3)).astype(np.float32), 8))
def job_frame():
    u = 40; w, h, t = PW / PU, PH / PU, 1.7; W, H = int((w + 2 * t + .3) * u), int((h + 2 * t + .3) * u); X, Y = W / 2, H / 2; a, b = w / 2 - .06, h / 2 - .06
    def d(p):
        for r0, r1, c in ((0, .42, '#8a5f2a'), (.36, 1.3, '#b98a3c'), (1.22, t, '#7a5226')):
            for q in (0, 1, 2, 3):
                f = lambda s, r: [(X + s * (a + r) * u, Y - (b + r) * u), (X + s * (a + r) * u, Y + (b + r) * u)] if q < 2 else [(X - (a + r) * u, Y + s * (b + r) * u), (X + (a + r) * u, Y + s * (b + r) * u)]
                s = -1 if q % 2 else 1; i, o = f(s, r0), f(s, r1); p.part([i[0], i[1], o[1], o[0]], hexc(c), angle=np.pi / 2 if q < 2 else 0., sw=8, sl=60, out=hexc('#3a2614'), ow=4, accent=hexc('#e8c66a'), pa=.2, shade=30)
    c, al = rgba(W, H, 3, d); return save('Pano_Frame', emboss(c, al), al, u, X, Y, crop=False)
def job_title():
    im = Image.new('RGBA', (1500, 420)); d = ImageDraw.Draw(im); f, g = font(190, True), font(64); a, b = '星 月 夜', '文森特·梵高，1889 年'
    d.text((750 - d.textlength(a, font=f) / 2, 20), a, font=f, fill=(255, 240, 190, 255), stroke_width=8, stroke_fill=(19, 26, 51, 255)); d.text((750 - d.textlength(b, font=g) / 2, 290), b, font=g, fill=(240, 226, 186, 255), stroke_width=6, stroke_fill=(19, 26, 51, 255)); A = np.asarray(im).astype(np.float32); return save('Title', A[..., :3], A[..., 3] / 255, 200, 750, 210)
def job_bossbar(on):
    def d(p): p.part([(20, 24), (900, 20), (904, 56), (18, 60)], hexc('#e0a92c' if on else '#39435c'), angle=0., sw=9, sl=60, out=OUT, ow=7, shade=12)
    c, a = rgba(924, 80, 3, d); return save('Hud_Boss_%s' % ('On' if on else 'Off'), c, a, 100, 20, 40, crop=False)
E.HINTS.update(Brush=[('t', '碰到画笔就能捡起来')], Whirl=[('k', 'Shift'), ('t', '+'), ('k', 'L'), ('t', '旋风冲刺，消耗一格颜料')], Ride=[('k', 'W'), ('k', 'S'), ('t', '在气流里换位置'), ('k', '空格'), ('t', '跳出')], Boost=[('k', 'L'), ('t', '冲出去')], Drop=[('k', 'S'), ('t', '+'), ('k', '空格'), ('t', '从平台落下')],
    Paused=[('t', '暂停')], Resume=[('k', 'Esc'), ('t', '继续')], MotionOn=[('k', 'M'), ('t', '画面流动：正常')], MotionOff=[('k', 'M'), ('t', '画面流动：减弱')], SoundOn=[('k', 'N'), ('t', '声音：开')], SoundOff=[('k', 'N'), ('t', '声音：关')], Restart=[('k', 'R'), ('t', '从头开始')])
def job_white(): return save('White', np.full((8, 8, 3), 255, np.float32), np.ones((8, 8), np.float32), 8, 4, 4, crop=False)
def write_poses(d):
    """丝柏的关键姿势：拍平成引擎好读的格式"""
    o = []
    for F in (boss.P1, boss.P2, boss.P3):
        for n, k, K in F: o.append(dict(name=n, ticks=k, w=K['w'], h=K['h'], lean=K['lean'], amp=K['amp'], aw=K['aw'], split=K['split'], hand=K['hand'], front=bool(K['front']), lit=sum(1 << i for i in K['lit']), R=[float(v) for q in K['R'] for v in q], L=[float(v) for q in K['L'] for v in q]))
    for n, R, lean, h in (('横扫 · 起', boss.R_M1, .05, 7.4), ('横扫 · 卡住', boss.R_ST, .10, 7.1)): K = boss.TR(lean=lean, h=h, R=R); o.append(dict(name=n, ticks=4, w=K['w'], h=h, lean=lean, amp=1., aw=1., split=0., hand=1 if '起' in n else 0, front=False, lit=19 if '起' in n else 0, R=[float(v) for q in R for v in q], L=[float(v) for q in K['L'] for v in q]))
    json.dump(dict(items=o), open(os.path.join(d, 'boss_poses.json'), 'w'), ensure_ascii=False)
def jobs():
    J = [(job_pano, ()), (job_boss_ridge, ()), (job_halo, ()), (job_frame, ())] + [(job_skies, (n,)) for n in ('Moon', 'High', 'Boss', 'Vortex')] + [(job_hill, (k,)) for k in TERRAIN]
    J += [(job_boss_arm, (s, m)) for s in 'RL' for m in MODES] + [(job_boss_body, (m,)) for m in MODES] + [(job_boss_half, (s, m)) for s in 'LR' for m in ('', 'Hit')] + [(job_boss_hollow, ()), (job_boss_core, (0,)), (job_boss_core, (1,))] + [(job_boss_star, (s,)) for s in (0, 1, 'Vine')] + [(job_root, (i,)) for i in range(3)] + [(job_blade, (i,)) for i in (0, 1)]
    J += [(job_curl, (t, i)) for t, F in CURL.items() for i in range(len(F))] + [(job_curl_break, (i,)) for i in (0, 1)] + [(job_shard, (t, i)) for t, F in SHARD.items() for i in range(len(F))] + [(job_shard_break, (i,)) for i in (0, 1)] + [(job_spike, ()), (job_aim, ()), (job_moon, ()), (job_pad, ()), (job_sweep, ()), (job_brush, ()), (job_title, ()), (job_white, ())]
    return J + [(job_swirl, (i, f)) for i in range(5) for f in (0, 1)] + [(job_stroke, (i,)) for i in range(4)] + [(job_cloud, (k,)) for k in CLOUDS] + [(job_bossbar, (i,)) for i in (0, 1)]
