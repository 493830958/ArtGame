"""把定稿的大笔触素材拼成 ④月亮、⑤天空漩涡用的图。只读取 概念图/，不修改它。
用法：python3 export_sky.py [任务名的一部分]
通用做法见 export_village.py；大面积的笔触用 bigpaint.py 分块并行画。"""
from bigpaint import *
import bigpaint
from PIL import ImageFilter
rp.paint = bigpaint.paint
def flow(name, tmp, u, w, h):
    z = np.load(kit.TMP % ('天' + tmp)); s = z['S']; F = np.dstack([z['vx'].astype('f4') * .5 + .5, -z['vy'].astype('f4') * .5 + .5, np.zeros_like(z['vx'], 'f4')]); img(F * 255 + .5).save(LEVEL + '/%sFlow.png' % name)
    return [save(LEVEL, name, np.dstack([s, np.full(s.shape[:2], 255)]), u, w / 2, h / 2, crop=False), dict(name=name + 'Flow', ppu=100, px=.5, py=.5, w=F.shape[1], h=F.shape[0], data=True)]

# ------------------------------------------------------------ ④ 天空：和月亮一起固定在关卡里，笔触绕着月亮走。单位：离月亮中心多远，y 向上
MU, MW, MH, MX, MY = 88, 48, 44, 24., 9.      # 每单位像素、宽、高、月亮离左上角多远
MSTARS = [(-10.15, 3.3, 1, .52), (9.1, -5.8, 2, .60), (-10.8, -9.5, 3, .60), (8.5, -12.3, 1, .46), (-17.5, -3.2, 2, .56), (17.2, 1.6, 3, .58), (-13.6, -20.4, 0, .40), (13.4, -21.6, 2, .54), (19.4, -13.2, 0, .38)]
def job_moonsky():
    q = MU / 66; w, h = MW * MU, MH * MU; cx, cy = MX * MU, MY * MU
    def warm(S, X, Y):      # 同 seg.warm_moon()，尺寸放大 q 倍
        r = np.hypot(X - cx, Y - cy) / q; k = np.clip(1 - (r - 430) / 900, 0, 1) ** 1.25; b = .5 + .5 * np.cos((r - 444) / 92 * 2 * np.pi); C = kit.ramp(S.mean(2) * (.95 + .35 * k) + 58 * k * b, [(20, (22, 50, 118)), (70, (44, 104, 168)), (112, (84, 158, 176)), (150, (164, 196, 140)), (200, (236, 218, 124)), (240, (250, 234, 160))]); return S * (1 - .85 * k[..., None]) + C * .85 * k[..., None]
    kit.sky('Unity月亮', w, h, [(cx, cy, 440 * q, 1, 0)] + [(cx + x * MU, cy - y * MU, {0: 84, 1: 70, 2: 60, 3: 58}[k] * q, 1, 1) for x, y, k, _ in MSTARS], k=q, crop=(.05, 0, .85, 1), warm=warm, seed=7); return flow('SkyMoon', 'Unity月亮', MU, w, h)
def job_moon():
    p = tone(part('月亮')); p = p.resize((round(p.width * 1.5), round(p.height * 1.5)), Image.LANCZOS); a = p.getchannel('A'); p = p.convert('RGB').filter(ImageFilter.UnsharpMask(1.6, 70, 0)).convert('RGBA'); p.putalpha(a); return [save(LEVEL, 'Moon', p, 66 / 1.04 * 1.5, p.width / 2, p.height / 2)]

# ------------------------------------------------------------ ⑤ 天空：小漩涡是画在天空里的背景，笔触绕着它们走
HU, HW, HH = 80, 52, 23
HSTARS = [(3.4, 8.2, 3, .60), (24.4, 6.2, 2, .54), (31.5, 16.4, 1, .44), (42.4, 6.0, 0, .40), (46.6, 13.4, 2, .58), (49.4, 5.6, 1, .46), (12.8, 19.4, 1, .42), (38.6, 19.2, 3, .56)]; HSWIRL = [(19.4, 7.4), (9.6, 13.2)]      # 离左上角（单位）
def job_highsky():
    q = HU / 66; w, h = HW * HU, HH * HU; kit.sky('Unity高空', w, h, [(x * HU, y * HU, 150 * q, 1, 1) for x, y in HSWIRL] + [(x * HU, y * HU, {0: 76, 1: 60, 2: 52, 3: 58}[k] * q, 1, 1) for x, y, k, _ in HSTARS], k=q, crop=(0, .02, 1, .60), dark=.90, seed=8); return flow('SkyHigh', 'Unity高空', HU, w, h)
def job_swirl(): p = tone(part('小漩涡'), (.70, .80, .96), flat=.22); return [save(LEVEL, 'Swirl', p, 100, p.width / 2, p.height / 2)]

# ------------------------------------------------------------ 大漩涡：部件只有 848 像素宽，按 44 单位宽重铺一遍笔触，再压暗
def repaint_swirl(n, u, R, tw, seed):
    """部件只提供颜色和旋臂的形状；笔触大小和天空一样"""
    s0 = arr(part(n)); M = s0[..., 3] > 128; ys, xs = np.nonzero(M); cy, cx = (ys.min() + ys.max()) / 2, (xs.min() + xs.max()) / 2; R0 = np.sqrt(M.sum() / np.pi) * .97; N = int(2 * (R + .5) * u) // 4 * 4; c = N / 2; Y, X = np.mgrid[0:N, 0:N].astype('f4'); k = R0 / (R * u)
    from scipy.ndimage import distance_transform_edt as edt
    iy, ix = edt(s0[..., 3] < 225, return_distances=False, return_indices=True); src = s0[iy, ix, :3]; src = np.dstack([gf(src[..., i], 1.2) for i in range(3)]); ref = np.dstack([kit.mc(src[..., i], [(Y - c) * k + cy, (X - c) * k + cx], order=1, mode='nearest') for i in range(3)])
    d = 4; L = ref[::d, ::d].mean(2); gy, gx = np.gradient(gf(L, .10 * u / d)); s = .45 * u / d; J = gf(gx * gx, s), gf(gy * gy, s), gf(gx * gy, s); t = .5 * np.arctan2(2 * J[2], J[0] - J[1]) + np.pi / 2; vx, vy = np.cos(t), np.sin(t); r = np.hypot(X - c, Y - c)[::d, ::d] + 1e-3; tx, ty = -(Y - c)[::d, ::d] / r * tw, (X - c)[::d, ::d] / r * tw; g = np.where(vx * tx + vy * ty < 0, -1, 1); vx, vy = vx * g + tx * .5, vy * g + ty * .5; up = lambda z: np.asarray(Image.fromarray(z.astype('f4')).resize((N, N), Image.BILINEAR)); an = np.arctan2(up(vy), up(vx))
    q = u / 66; z = gf(np.random.default_rng(seed).normal(0, 1, (N // 8 + 1, N // 8 + 1)), 3); z /= z.std(); ref *= 1 + .06 * np.asarray(Image.fromarray(z.astype('f4')).resize((N, N), Image.BICUBIC))[..., None]
    # 外圈落笔越来越疏，一笔笔融进天空；笔触整笔留或整笔去，边缘是清楚的
    r = np.hypot(X - c, Y - c) / (R * u); chance = np.clip((.97 - r) / .25, 0, 1) ** 1.5; chance[r < .74] = 1
    C, Z, O = rp.paint(ref, an, None, [(40 * q, 138 * q, 19 * q, 0, 1), (27 * q, 92 * q, 16 * q, 0, 1)], seed, chance); o = np.clip(rp.light(C, Z * .85), 0, 255); al = O
    return img(np.dstack([o, al * 255])), c
def job_vortex(): p, c = repaint_swirl('大漩涡', 84, 22., 1, 21); return [save(LEVEL, 'VortexBig', tone(p, (.62, .74, .92), flat=.34), 84, c, c, crop=False)]

# ------------------------------------------------------------ 云台：宽度按现有碰撞；圆环上的沿各自的半径弯起来，越靠近月亮越暖
RINGS = [21.6, 18.9, 16.2, 13.5, 10.8, 8.1]
def platform(name, src, wide, u=160, bend=0., warm=0., mul=(.92, .96, 1.)):
    p = part(src); e = {'云台大': 8, '云台小': 7}[src]; k = (wide + .24) * u / (p.width - 2 * e); p = p.resize((round(p.width * k), round(p.height * k)), Image.LANCZOS); a = arr(tone(p, mul)); q = u / 66
    if warm: m = a[..., :3].mean(2); w = np.dstack([np.interp(m, [40, 120, 180, 235], v) for v in ((74, 150, 226, 255), (92, 150, 204, 240), (96, 120, 132, 176))]); a[..., :3] = a[..., :3] * (1 - warm) + w * warm
    pad = int(50 * q); a = np.pad(a, ((pad, pad), (pad, pad), (0, 0))); h, w = a.shape[:2]
    if bend: x = (np.arange(w) - w / 2) / u; s = (bend - np.sqrt(np.maximum(bend ** 2 - x ** 2, 1))) * u; Y, X = np.mgrid[0:h, 0:w].astype('f4'); a[..., :3] *= a[..., 3:] / 255; a = np.dstack([kit.mc(a[..., i], [Y + s[None], X], order=1, mode='constant') for i in range(4)]); a[..., :3] /= np.maximum(a[..., 3:] / 255, 1e-3)
    return [save(LEVEL, name, shade(img(a), 16 * q, .45, round(6 * q)), u, w / 2, pad + 9 * k + .04 * u)]
def job_cloud(k): return platform('Cloud_' + k, *dict(L=('云台大', 7.4, 150), M=('云台小', 4.8), S=('云台小', 3.2))[k])
def job_ring(i): R = RINGS[i] * 66; f = .12 + .83 * np.clip((1200 - R) / 700, 0, 1); return platform('Ring_%d' % i, '云台大' if i % 2 == 0 else '云台小', 3.2, bend=RINGS[i], warm=f, mul=(1, 1, 1))
BIG = [(job_moonsky,), (job_highsky,), (job_vortex,)]; JOBS = [(job_moon,), (job_swirl,)] + [(job_cloud, k) for k in 'LMS'] + [(job_ring, i) for i in range(6)]
if __name__ == '__main__':
    t0 = time.time(); pat = sys.argv[1] if len(sys.argv) > 1 else ''; R = []; ok = lambda j: pat in j[0].__name__ + str(j[1:])
    for j in filter(ok, BIG): t = time.time(); R += j[0](*j[1:]); print('%4.0f 秒 %s' % (time.time() - t, j[0].__name__), flush=True)
    J = list(filter(ok, JOBS))
    if J:
        with Pool(5) as P:
            for r, dt, n in P.imap_unordered(run, J, 1): R += r
    manifest(LEVEL, R, lambda e: e['name'] in ('MoonHalo', 'Vortex', 'VortexFlow')); print(len(R), '张', '%.0f 秒' % (time.time() - t0))
