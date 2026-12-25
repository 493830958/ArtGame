"""把定稿的大笔触主角、颜料特效、窗影、涡卷、碎星导出成 Unity 用的帧图。只读取 概念图/，不修改它。
用法：python3 export_actors.py [hero|skill|hurt|shade|foes …]    不带参数则全部导出。
阶段编号（index）和时长（ticks）与旧片段完全一致，sub 是同一阶段里的细分图，只影响显示，不影响判定。"""
import sys, os, subprocess, time
sys.dont_write_bytecode = True
from paintout import *
MODE = sys.argv[1] if len(sys.argv) > 1 else ''
if len(sys.argv) != 2 or MODE not in ('hero', 'skill', 'hurt', 'shade', 'foes'):      # skill 和 hurt 会改动同一份绑定程序，必须分进程
    if __name__ == '__main__':
        for m in sys.argv[1:] or ('hero', 'skill', 'hurt', 'shade', 'foes'): subprocess.check_call([sys.executable, os.path.abspath(__file__), m])
    sys.exit()
sys.path.insert(0, ROOT + '/主角标准'); H1 = 1.6 * PPU
from multiprocessing import Pool

if MODE == 'shade': sys.path.insert(0, ROOT + '/窗影标准'); import fight, shade as sd; import act, rig, prev
elif MODE == 'foes': sys.path[:0] = [ROOT + '/涡卷与碎星标准']; import foes, duel, act, rig, prev
elif MODE == 'skill': import skill, act, rig, prev; foes = sys.modules['foes']; d0 = skill.d0
elif MODE == 'hurt':
    import hurt, act, rig, prev, foes
    _line = hurt.line_tex
    def light_line(A, o, seed):      # 关卡是夜景，草稿线改成浅色才看得见
        T, o = _line(A, o, seed); return np.dstack([np.array([214, 222, 232.]) * T[..., 3:] / 255, T[..., 3]]).astype('f4'), o
    hurt.line_tex = light_line
else: import act, rig, prev
from rig import Cv, R2, rad, UA, FA

# ------------------------------------------------------------ 空手版：不画笔，手臂按动作自然摆
_brush = rig.brush
def shoulder(K): ln = -rad(K['lean']); return K['hip'] + R2((0, 1), ln) * .335 + R2((-.022, -.050), ln)
def bare(K, a, b, back=None):
    s = shoulder(K); el = s + R2((0, -UA), rad(a)); K['hand'] = el + R2((0, -FA), rad(a + b))
    if back: K['hba'] = back
    return K
def bare_idle(t): z = np.sin(2 * np.pi * t / 84 - .6); return bare(act.stand(t), -7 + 1.2 * z, 20 + 1.5 * z, (3 - z, 15 + z))
def bare_run(t): c = np.cos(2 * np.pi * t / 24); return bare(act.run(t / 3), -6 - 50 * c, 80 - 10 * c)
def bare_jump(t): f = lambda *v: float(np.interp(t, [0, 5, 14, 23, 32, 41, 45, 51], v)); return bare(act.jump(t), f(-20, -42, 22, 48, 62, 66, 14, -7), f(34, 40, 62, 56, 40, 36, 46, 20))

# ------------------------------------------------------------ 主角的时间线：片段 → [(阶段时长)…]、取姿势、每隔几帧一张
def back_to_idle(t0, n):
    """一段、二段收手：从当时的姿势回到站立"""
    A = {c: float(f(t0)) for c, f in act.CC.items()}
    C = act.build('收', [(0, A), (n * .5, {c: A[c] * .35 + act.c0[c] * .65 for c in A}), (n, act.c0)]); return lambda t: act.pose_at(C, t, wave=t0 * .22 + t * .15, amp=float(np.interp(t, [0, n], [.8, .3])))
JUMP = [2, 7, 10, 8, 6, 9, 4, 5]
CLIPS = dict(
    hero=dict(Idle=([14] * 6, act.stand, 3), Run=([3] * 8, lambda t: act.run(t / 3), 1), Jump=(JUMP, act.jump, 2), JumpEnd=([7], lambda t: act.jump(51 + t), 2),
        Combo=([3, 3, 6, 3, 3, 7, 7, 5, 3, 14], act.combo, 1), ComboEnd=([12], lambda t: act.combo(54 + t), 2), Combo1End=([10], back_to_idle(11.9, 10), 2), Combo2End=([10], back_to_idle(24.9, 10), 2),
        IdleBare=([14] * 6, bare_idle, 3), RunBare=([3] * 8, bare_run, 1), JumpBare=(JUMP, bare_jump, 2), JumpEndBare=([7], lambda t: bare_jump(51 + t), 2)),
    skill=dict(Dash=([2, 4, 5, 5, 4], lambda t: skill.dash(t), 2), DashEnd=([4], lambda t: skill.dash(20 + t), 2), Cast=([5, 3, 5, 7], lambda t: skill.cast(t), 1), CastEnd=([8], lambda t: skill.cast(20 + t), 2),
        Whirl=([3, 4, 5, 5, 7, 4], lambda t: skill.whirl(t), 1), WhirlEnd=([2], lambda t: skill.whirl(28 + t), 1)) if MODE == 'skill' else {},
    hurt=dict(Hurt=([3, 8, 5, 6], '受伤', 1), HurtEnd=([9], '受伤+22', 2), Down=([4, 14, 16, 8, 18, 24], '倒下', 2), Wake=([22, 14], '醒来', 2), WakeBare=([22, 14], '醒来空手', 2)),
    shade={}, foes={})[MODE]
sm = lambda a: np.clip(a, 0, 1) ** 2 * (3 - 2 * np.clip(a, 0, 1))
def wake_layers(name, t):
    if not name.startswith('醒来'): return _layers(name, t)
    return [('sketch', 1.), ('grey', (t - 8) / 12.), ('', (t - 21) / 13.)]
if MODE == 'hurt': _layers = hurt.layers; hurt.layers = wake_layers
def job_hero(clip, i, j, t, n):
    W, H, OX, GY = (1000, 560, 380, 500) if clip == 'Down' else (900, 760, 440, 600); f = CLIPS[clip][1]; rig.brush = (lambda *a: None) if 'Bare' in clip else _brush
    if isinstance(f, str):
        f, _, o = f.partition('+'); t += float(o or 0)
        K = (bare_idle(0) if '空手' in f else act.stand(0)) if f.startswith('醒来') else hurt.state(f, t)[0]
        lay = float(sm((t - 35.5) / 5)) if f == '倒下' else 0.; cv = Cv(W, H, OX, GY, H1); cv.b = hurt.figure(f, t, K, lambda: hurt.canvas(W, H, OX, GY, H1, lay))
    else: cv = Cv(W, H, OX, GY, H1); rig.draw(cv, f(t))
    return [save(COMMON, 'Hero_%s_%02d' % (clip, i) + ('_%d' % j if j else ''), cut(cv), PPU, OX, GY, clip='Hero_' + clip, index=i, sub=j, ticks=n)]
def hero_jobs():
    J = []
    for c, (T, f, step) in CLIPS.items():
        t0 = 0
        for i, n in enumerate(T): J += [(job_hero, c, i, j, t0 + j * step, n) for j in range((n + step - 1) // step)]; t0 += n
    return J

# ------------------------------------------------------------ 颜料特效：每个片段只有一个阶段，每帧一张
def fx_save(clip, j, n, cv, ox, oy): return [save(COMMON, '%s_%02d' % (clip, j), cut(cv), PPU, ox, oy, margin=4, clip=clip, index=0, sub=j, ticks=n)]
def job_slash(clip, j, n, t0, a, b, sd):
    """沿笔尖真正走过的路线铺一条带刷毛的颜料（同 prev.fx），原点跟着主角"""
    t = t0 + j + .3; cv = Cv(1000, 900, 420, 700, H1)
    if a < t < b + 5:
        e = min(t, b); q = np.linspace(0, 1, 26); f = np.clip((t - b) / 5, 0, 1); D = []; tx = foes_free_slick(sd, prev.GOLD, sd)
        for tt, k in zip(np.linspace(a, e, 26), q):
            K = act.combo(tt); u = K['tip'] - K['hd']; u /= np.linalg.norm(u) + 1e-9; ww = .30 * k ** .8 * (1 - .55 * f) + .004; o = K['tip'] - u * .02 + (act.adv(tt) - act.adv(t), 0); D.append([o - u * ww * s for s in np.linspace(0, 1, 7)])
        D = np.array(D); D[..., 1] = np.maximum(D[..., 1], .012); w = 190 * (.02 + .98 * np.linspace(f * .75, 1, 26)); cv.mesh((tx[0] * (1 - .85 * f), tx[1]), np.dstack([np.repeat(w[:, None], 7, 1), np.repeat(np.linspace(2, 62, 7)[None], 26, 0)]), D)
    return fx_save(clip, j, n, cv, 420, 700)
def foes_free_slick(k, cols, seed):
    if k not in prev.SK: prev.SK[k] = prev.streak(cols, seed)
    return prev.SK[k]
def job_splash(clip, j, n):
    """第三击砸地溅起的颜料（同 prev.fx 的后半段），留在原地"""
    t = 39 + j; cv = Cv(1000, 900, 420, 700, H1); r = np.random.default_rng(8); K = act.combo(38.9); c = np.array([K['tip'][0] - .05, .02]); d = (t - 38.7) / 60
    for i in range(24):
        an = rad(r.uniform(18, 162)); sp = r.uniform(1.2, 3.0); vx, vy = np.cos(an) * sp * .8, np.sin(an) * sp; p = c + (vx * d, vy * d - 6.5 * d * d); s = r.uniform(.022, .060) * (1 - max(0, (t - 50) / 6)); T = foes_free_slick(9 + i % 3, prev.GOLD if i % 3 else [(38, 92, 170), (70, 140, 205), (150, 200, 225)], 9 + i % 3); g = np.arctan2(vy - 13 * d, vx)
        if p[1] < .012: p[1] = .012; g = 0; s *= .8
        ta = np.array([np.cos(g), np.sin(g)]); no = np.array([-ta[1], ta[0]]); U, V = np.meshgrid(np.linspace(-1, 1, 5), np.linspace(-1, 1, 5)); rr = np.sqrt(np.clip(1 - U * U, 0, 1)); cv.mesh(T, np.dstack([140 + U * 38, 32 + V * 12]), p + U[..., None] * ta * s * 1.5 + (V * rr)[..., None] * no * s * .62)
    return fx_save(clip, j, n, cv, 420, 700)
def job_skillfx(clip, j, n, t0):
    t = t0 + j + .3; W, H, OX, GY = 1100, 700, 700, 560; cv = Cv(W, H, OX, GY, H1)
    if clip == 'CastArc': d0.arcfx(cv, skill.cast, t)
    if clip == 'DashTrail': skill.trail(cv, t)
    if clip == 'WhirlF': skill.swirl(cv, t, True)
    if clip == 'WhirlB': skill.swirl(cv, t, False)
    if clip == 'ShotDrops': GY = 350; cv.gy = GY * cv.ss; skill.drops(cv, t, np.zeros(2))
    return fx_save(clip, j, n, cv, OX, GY)
def job_shot():
    cv = Cv(700, 300, 450, 150, H1); skill.blob(cv, 0., 0., 20.); return [save(COMMON, 'Shot', cut(cv), PPU, 450, 150, margin=4)]
BLOB = [(58, 110, 190), (127, 168, 207), (168, 206, 226), (44, 90, 160), (244, 200, 62), (128, 84, 50)]      # 4 是黄色，敌人预兆以外少用
def job_blob(k, flat):
    """一小团湿颜料：飞的时候头圆尾长，落地摊成一滩（同 foes.drops）"""
    r = np.random.default_rng(k + 5); w0 = r.uniform(-.09, .09, 5); p0 = r.uniform(0, 6.28, 5); A, Q = np.meshgrid(np.linspace(0, 2 * np.pi, 33), np.linspace(0, 1, 5)); R = Q * (1 + sum(w0[i] * np.cos((i + 2) * A + p0[i]) for i in range(5))); X, Y = R * np.cos(A), R * np.sin(A); cv = Cv(300, 220, 150, 110, 1)
    if flat: X, Y = X * 78, np.maximum(Y * 17 + 6, -4)
    else: X = np.where(X < 0, X * (1.35 + .5 * np.abs(X)), X) * 46; Y = Y * 38
    cv.mesh(foes.dab(k, BLOB[k]), np.dstack([48 + Q * np.cos(A) * 46, 48 - Q * np.sin(A) * 46]), np.dstack([X, Y])); return [save(COMMON, '%s_%d' % ('Splat' if flat else 'Blob', k), cut(cv), PPU * 1.3, 150, 110, margin=4)]
def fx_jobs():
    if MODE == 'hero': return [(job_slash, c, j, n, t0, a, b, sd) for c, t0, a, b, sd in (('Slash_1', 3, 3.1, 5.9, 1), ('Slash_4', 15, 16.0, 18.4, 2), ('Slash_8', 37, 36.4, 39.2, 3)) for n in [9 if c == 'Slash_4' else 8] for j in range(n)] + [(job_splash, 'Splash', j, 17) for j in range(17)]
    if MODE == 'skill': return [(job_skillfx, c, j, n, t0) for c, t0, n in (('CastArc', 5, 9), ('DashTrail', 1, 15), ('WhirlF', 2, 22), ('WhirlB', 2, 22), ('ShotDrops', 0, 14)) for j in range(n)] + [(job_shot,)] + [(job_blob, k, f) for k in range(6) for f in (0, 1)]
    return []

# ------------------------------------------------------------ 窗影
SH = dict(Walk=([9] * 4, lambda t: 18 + t, 0, 1), Tell=([8, 10, 12], lambda t: 72 + t, 0, 2), Lunge=([5, 5], lambda t: 102 + t, 0, 1), Miss=([20, 16], lambda t: min(112 + t, 142), 0, 2), Hit=([8, 6], lambda t: 143.5 + t if t < 8 else 177 + (t - 8) * 1.15, 1, 1), Break=([48], lambda t: 184 + t, 1, 2))
def job_shade(tag, i, j, t, n):
    f, hit = SH[tag][1:3]; W, H, OX, GY = 1300, 860, 620, 740; cv = Cv(W, H, OX, GY, 1.53 * PPU); cv.m = 1; q = f(t)
    if tag == 'Break': fight.crumble(cv, q)
    else: sd.draw_shade(cv, sd.pose_of(fight.EC, q, float(hit)))
    return [save(LEVEL, 'Shade_%s_%02d' % (tag, i) + ('_%d' % j if j else ''), cut(cv), PPU, OX, GY, clip='Shade_' + tag, index=i, sub=j, ticks=n)]
def shade_jobs():
    J = []
    for c, (T, f, h, step) in SH.items():
        t0 = 0
        for i, n in enumerate(T): J += [(job_shade, c, i, j, t0 + j * step, n) for j in range((n + step - 1) // step)]; t0 += n
    return J

# ------------------------------------------------------------ 涡卷、碎星
A60 = .8 / .764; TAU = 2 * np.pi      # 巡游走半步转过的角度；预兆从这个角度开始打转
if MODE == 'foes':
    ck, sk = foes.ckp, foes.skp; _halo = foes.halo
    def keyed(keys, ph, hit=lambda t: 0.):
        C = foes.tr(keys); return lambda t: dict(C(t), ph=ph(t), hit=float(hit(t)))
    def curl_roll(t): return dict(ck(5), ph=A60 + TAU * t / 32, hit=0.)
    DZ0 = -.9; dizzy = keyed([(0, ck(11)), (12, ck(12)), (24, ck(11))], lambda t: DZ0 + .10 * np.sin(t / 12 * np.pi))
    CURL = dict(        # 阶段时长、取姿势、每隔几帧一张
        Walk=([192], keyed([(16 * i, ck(i % 2)) for i in range(13)], lambda t: TAU * t / 192), 4),      # 正好滚完一圈；游戏里按走过的距离取图，脚下不打滑
        Tell=([10, 14, 12], lambda t: duel.curlK(32 + t), 1), Roll=([8] * 4, curl_roll, 1),
        Bump=([4], lambda t: duel.curlK(duel.TH + t), 1), Rebound=([10], lambda t: duel.curlK(duel.TH + 4 + t), 1), Dizzy=([12, 12], dizzy, 2),
        Recover=([14], keyed([(0, ck(12)), (7, ck(13)), (14, ck(0))], lambda t: DZ0 * (1 - t / 14)), 1),
        Stop=([14], keyed([(0, ck(5)), (5, ck(3, a0=.5)), (10, ck(2)), (14, ck(0))], lambda t: A60 + (TAU - A60) * (1 - (1 - t / 14) ** 2)), 1),
        Deflect=([8], keyed([(0, ck(0)), (2, ck(14, sx=.90, sy=1.06)), (8, ck(0))], lambda t: .35 * np.sin(t / 8 * np.pi)), 1),
        Hit=([8], keyed([(0, ck(12)), (1.8, ck(15)), (8, ck(11))], lambda t: DZ0 - .1 * np.sin(t / 8 * np.pi), lambda t: 1), 1), Break=([48], None, 2))
    def star_fire(t): K = duel.starK(84 + t); w = np.clip((t - 4) / 14, 0, 1); K['rot'] += w * w * (3 - 2 * w) * (TAU / 3 - 1.6); return dict(K, dy=0., aim=0., hit=0.)
    def star_float(t): K = foes.tr([(24 * i, sk(i % 4)) for i in range(5)])(t); return dict(K, dy=0., hit=0.)
    SHARD = dict(Float=([24] * 4, star_float, 3), Tell=([14, 12, 10], lambda t: dict(duel.starK(48 + t), dy=0., aim=0., hit=0.), 1), Fire=([4, 14], star_fire, 1),
        Hit=([10], keyed([(0, sk(0)), (1.6, sk(9, rot=.25)), (6, sk(9, rot=.2, off=.2)), (10, sk(0))], lambda t: 0., lambda t: t < 8), 1), Break=([16], None, 1))
def job_curl(tag, i, j, t, n):
    f = CURL[tag][1]; W, H, OX, GY = 1300, 700, 650, 560; cv = Cv(W, H, OX, GY, foes.R_U * PPU); cv.m = 1
    if tag == 'Break':
        foes.uncoil(cv, t / 8); cv.k = PPU * cv.ss
        if t > 4: foes.drops(cv, (t - 4) / 60, (0, .35), 12, 26, (1.6, 5.0), (1.1, .22), 0., 20., (.06, .15))
    else:
        foes.halo = (lambda cv, c, r, f, g=0., floor=False: _halo(cv, c, r, f, g / .35, floor)) if tag == 'Roll' else _halo      # 光圈也要正好转完一圈，循环才接得上
        if tag == 'Roll':
            for q, (h, l) in enumerate(((1.72, 1.0), (1.15, 1.5), (.62, 1.2), (.18, .8))): z = np.linspace(0, 1, 8); foes.ribbon(cv, foes.fade(foes.slick('gr2', foes.GREY, 24), .85), np.c_[-(1.16 + .05 * q + l * (1 - z)), h + .03 * np.sin(z * 5 + q + t * TAU / 16)], .045 * z ** .6 + .004)
        foes.draw_curl(cv, f(t))
    return [save(LEVEL, 'Curl_%s_%02d' % (tag, i) + ('_%d' % j if j else ''), cut(cv), PPU, OX, GY, clip='Curl_' + tag, index=i, sub=j, ticks=n)]
def job_shard(tag, i, j, t, n):
    W = 640; cv = Cv(W, W, W // 2, W // 2, foes.K_U * PPU); cv.m = 1
    if tag == 'Break': foes.star_break(cv, t / 9)
    else: foes.draw_star(cv, SHARD[tag][1](t), 0.)
    return [save(LEVEL, 'Shard_%s_%02d' % (tag, i) + ('_%d' % j if j else ''), cut(cv), PPU, W // 2, W // 2, clip='Shard_' + tag, index=i, sub=j, ticks=n)]
def job_aim(j):
    """瞄准线：一段段金色短笔触，从星边往外长；最远 2.7 单位，和原来的提示距离一样"""
    cv = Cv(640, 80, 40, 40, foes.K_U * PPU); L = np.interp(j, [0, 21], [.45, 3.55]); k = 0
    while .95 + k * .42 < .95 + L:
        a = .95 + k * .42; b = min(a + .30, .95 + L); k += 1
        if b - a > .05: foes.ribbon(cv, foes.tx('arc', 'gold'), [np.array([a + (b - a) * z, 0.]) for z in np.linspace(0, 1, 4)], .050)
    return [save(LEVEL, 'Shard_Aim_00' + ('_%d' % j if j else ''), cut(cv), PPU, 40, 40, margin=4, clip='Shard_Aim', index=0, sub=j, ticks=22)]
def job_spike(): cv = Cv(300, 100, 150, 50, PPU); foes.FAN = (0,); foes.spikes(cv, 0., 0., -9., .50); return [save(LEVEL, 'Spike', cut(cv), PPU, 150, 50, margin=4)]
def foes_jobs():
    J = [(job_aim, j) for j in range(22)] + [(job_spike,)]
    for g, D in ((job_curl, CURL), (job_shard, SHARD)):
        for c, (T, f, step) in D.items():
            t0 = 0
            for i, n in enumerate(T): J += [(g, c, i, j, t0 + j * step, n) for j in range((n + step - 1) // step)]; t0 += n
    return J

def run(j): return j[0](*j[1:])
if __name__ == '__main__':
    t0 = time.time(); J = shade_jobs() if MODE == 'shade' else foes_jobs() if MODE == 'foes' else hero_jobs() + fx_jobs()
    with Pool(6) as P: R = sum(P.map(run, J, 2), [])
    done = {e.get('clip') for e in R} - {None}; stale = {'hero': ('Slash_',), 'skill': ('CastArc_', 'WhirlFx_'), 'foes': ('Aim',)}.get(MODE, ())
    manifest(LEVEL if MODE in ('shade', 'foes') else COMMON, R, lambda e: e.get('clip') in done or not e.get('clip') and e['name'].startswith(stale) if stale else e.get('clip') in done)
    print(MODE, len(R), '张', '%.0f 秒' % (time.time() - t0))
