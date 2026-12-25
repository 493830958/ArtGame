"""合成《星月夜》的分层音乐和各关共用的音效（全部由公式生成，没有采样素材）。
用法：python3 make_audio.py    音乐每层 32 秒、首尾相接，可以任意叠加。"""
import os, wave
import numpy as np
from scipy.signal import butter, sosfilt
HERE = os.path.dirname(os.path.abspath(__file__)); PROJ = os.path.abspath(os.path.join(HERE, '..', '..'))
SFX = os.path.join(PROJ, 'Assets', 'Common', 'Audio'); MUS = os.path.join(PROJ, 'Assets', 'Levels', '01_StarryNight', 'Audio'); SR = 24000
def write(d, n, x, peak):
    os.makedirs(d, exist_ok=True); x = np.asarray(x); x = x / (np.abs(x).max() + 1e-9) * peak
    with wave.open(os.path.join(d, n + '.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype('<i2').tobytes())
def bp(x, lo, hi, o=2): return sosfilt(butter(o, [lo, min(hi, SR * .49)], 'band', fs=SR, output='sos'), x)
def lp(x, f, o=2): return sosfilt(butter(o, f, 'low', fs=SR, output='sos'), x)
# ------------------------------------------------------------ 音乐
BAR = 4.0; BARS = 8; N = int(SR * BAR * BARS); NOTE = {n: i for i, n in enumerate(['C', 'C#', 'D', 'D#', 'E', 'F', 'F#', 'G', 'G#', 'A', 'A#', 'B'])}
def hz(n): return 440 * 2 ** ((NOTE[n[:-1]] + 12 * (int(n[-1]) + 1) - 69) / 12)
def tone(f, d, kind, seed=0):
    r = np.random.default_rng(seed); t = np.arange(int(SR * d)) / SR
    P = dict(cello=(14, 1.15, .22, .45, 5.2, .006), strings=(10, 1.35, .9, 1.4, 4.6, .004), flute=(4, 2.2, .10, .30, 5.0, .005), clar=(7, 1.3, .08, .25, 4.5, .003), choir=(6, 1.7, 1.0, 1.5, 4.2, .005))[kind]
    H, roll, at, rel, vr, vd = P; o = np.zeros(len(t))
    for det in ((0,) if kind in ('cello', 'flute', 'clar') else (-.004, .0, .0047)):
        vib = vd * np.clip((t - .25) / .5, 0, 1) * np.sin(2 * np.pi * vr * t + r.uniform(0, 6)); ph = 2 * np.pi * np.cumsum(f * (1 + det + vib)) / SR
        for k in range(1, H + 1):
            if f * k > SR * .45: break
            a = k ** -roll * (.35 if kind == 'clar' and k % 2 == 0 else 1) * (1 + .6 * np.exp(-((f * k - 420) / 260.) ** 2)); o += a * np.sin(k * ph + r.uniform(0, 6))
    env = np.clip(t / at, 0, 1) ** .8 * np.clip((d - t) / rel, 0, 1) ** 1.2
    if kind in ('cello', 'flute'): o += bp(r.normal(0, 1, len(t)), f * 1.5, f * 5 + 800) * (.10 if kind == 'cello' else .16)
    return o * env
def pluck(f, d=2.2, b=1.): t = np.arange(int(SR * d)) / SR; return sum(k ** -1.5 * np.sin(2 * np.pi * f * k * t) * np.exp(-t * (1.6 + .9 * k)) for k in range(1, 7)) * np.clip(t / .004, 0, 1) * b
def put(b, at, x, g=1.): i = (int(at * SR) + np.arange(len(x))) % N; np.add.at(b, i, x * g)
def reverb(x, sec=2.6, wet=.35, seed=1):
    n = int(SR * sec); t = np.arange(n) / SR; ir = lp(np.random.default_rng(seed).normal(0, 1, n), 4200) * np.exp(-t * 5.2 / sec) * np.clip(t / .02, 0, 1); ir /= np.sqrt((ir ** 2).sum()); I = np.zeros(N); I[:n] = ir; return x * (1 - wet * .4) + wet * np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(I), N)
CH = [('D3', 'A3', 'F4', 'E4'), ('A#2', 'F3', 'D4', 'A4'), ('F3', 'C4', 'G4', 'A4'), ('C3', 'G3', 'E4', 'G4'), ('G2', 'D3', 'A#3', 'F4'), ('A#2', 'F3', 'D4', 'F4'), ('A2', 'E3', 'C#4', 'E4'), ('D3', 'A3', 'D4', 'F4')]
MEL = [(0, 3, 'D3'), (3, 1, 'F3'), (4, 2.5, 'A3'), (6.5, 1.5, 'G3'), (8, 3, 'F3'), (11, 1, 'E3'), (12, 3.6, 'G3'), (16, 2, 'A#3'), (18, 2, 'A3'), (20, 2.5, 'D4'), (22.5, 1.5, 'C4'), (24, 2.5, 'A3'), (26.5, 1.5, 'C#4'), (28, 3.8, 'D4')]
WOOD = [(1, 1, 'A5'), (2, 1.8, 'E5'), (5, 1, 'D5'), (6, 1.8, 'F5'), (9, .7, 'G5'), (9.7, .7, 'A5'), (10.4, 1.5, 'C6'), (13, 1, 'G5'), (14, 1.8, 'E5'), (17, .7, 'F5'), (17.7, .7, 'G5'), (18.4, 1.5, 'A#5'), (21, 1, 'D5'), (22, 1.8, 'F5'), (25, 1, 'E5'), (26, 1.8, 'A5'), (29, .6, 'F5'), (29.6, .6, 'E5'), (30.2, 1.6, 'D5')]
def wind():
    f = np.fft.rfftfreq(N, 1 / SR); r = np.random.default_rng(3); o = np.zeros(N); t = np.arange(N) / N * 2 * np.pi
    for c, w, a, k in ((260, .5, 1., 3), (520, .35, .6, 5), (900, .25, .28, 7)): s = np.exp(-(np.log(np.maximum(f, 1) / c) / w) ** 2) * np.exp(2j * np.pi * r.random(len(f))); x = np.fft.irfft(s, N); o += a * x / x.std() * (.55 + .45 * np.sin(k * t + r.uniform(0, 6))) * (.7 + .3 * np.sin((k + 2) * t))
    return o
def music():
    L = {}; L['Music_0_Wind'] = (wind(), .30)
    b = np.zeros(N); [put(b, s, tone(hz(n), d + .5, 'cello', i)) for i, (s, d, n) in enumerate(MEL)]; L['Music_1_Cello'] = (reverb(b), .55)
    b = np.zeros(N); [put(b, i * BAR, tone(hz(n), BAR + 1.3, 'strings', i * 7 + j), .9 if j else 1.1) for i, c in enumerate(CH) for j, n in enumerate(c)]; L['Music_2_Strings'] = (reverb(b, wet=.5), .42)
    b = np.zeros(N); [put(b, s, tone(hz(n), d + .25, 'flute' if s % 8 < 4 else 'clar', i)) for i, (s, d, n) in enumerate(WOOD)]; L['Music_3_Woodwind'] = (reverb(b, wet=.45), .30)
    b = np.zeros(N)
    for i, c in enumerate(CH):
        F = sorted(hz(n) for n in c); A = F + [F[1] * 2, F[2] * 2, F[3] * 2, F[2] * 2]
        for k in range(8): put(b, i * BAR + k * .5, pluck(A[k] * (2 if A[k] < 200 else 1)), .5)
        put(b, i * BAR, pluck(F[0] / 2, 3.), 1.); [put(b, i * BAR, tone(f * 2, BAR + 1.2, 'choir', i * 5 + j), .16) for j, f in enumerate(F[1:])]
    L['Music_4_Full'] = (reverb(b, wet=.5), .45); b = np.zeros(N); r = np.random.default_rng(8)
    for i, c in enumerate(CH):
        f = min(hz(n) for n in c); f = f / 2 if f > 100 else f
        for k in range(16): put(b, i * BAR + k * .25, tone(f * (1.5 if k in (6, 14) else 1), .22, 'cello', k) * np.exp(-np.arange(int(SR * .22)) / SR * 9), .9 if k % 4 == 0 else .55)
        for k in (0, 6, 8, 14): t = np.arange(int(SR * .6)) / SR; put(b, i * BAR + k * .25, np.sin(2 * np.pi * (52 * t + 26 * (1 - np.exp(-t * 26)) / 26 * 2)) * np.exp(-t * 7), 2.2 if k in (0, 8) else 1.3)
    L['Music_5_Boss'] = (reverb(b, 1.6, .25), .55); return L
# ------------------------------------------------------------ 音效
R = np.random.default_rng(11)
def T(d): return np.arange(int(SR * d)) / SR
def env(t, a, k): return np.clip(t / a, 0, 1) * np.exp(-t * k)
def nz(t): return R.normal(0, 1, len(t))
def sweepn(d, f0, f1, q=.5, a=.01, k=6.):      # 频率滑动的风声：用环形调制把低频噪声搬到目标频率
    t = T(d); f = f0 * (f1 / f0) ** (t / d); return lp(nz(t), 260 + 500 * q) * np.sin(2 * np.pi * np.cumsum(f) / SR) * env(t, a, k)
def pad(x, d): return np.r_[x, np.zeros(max(0, int(SR * d) - len(x)))]
def mixd(*L): n = max(len(x) for x in L); return sum(np.r_[x, np.zeros(n - len(x))] for x in L)
def at(x, d): return np.r_[np.zeros(int(SR * d)), x]
def wet(d=.16, lo=300, hi=2600, k=26): t = T(d); return bp(nz(t), lo, hi) * env(t, .002, k) * (1 + .7 * np.sin(2 * np.pi * (70 - 120 * t) * t))
def bell(f, d, k=3.): t = T(d); return sum(a * np.sin(2 * np.pi * f * m * t) * np.exp(-t * k * (1 + .4 * m)) for m, a in ((1, 1), (2.01, .5), (3.02, .22), (5.1, .1))) * np.clip(t / .003, 0, 1)
def thump(f0, f1, d, k): t = T(d); return np.sin(2 * np.pi * np.cumsum(f1 + (f0 - f1) * np.exp(-t * 30)) / SR) * np.exp(-t * k)
def sfx():
    o = dict(Jump=(sweepn(.18, 420, 900, .3, .008, 14), .30), Land=(mixd(thump(120, 60, .14, 26), .5 * wet(.10, 200, 1200, 34)), .35), Slash1=(mixd(sweepn(.20, 1800, 600, 1., .012, 15), .5 * wet(.12)), .42), Slash2=(mixd(sweepn(.20, 700, 2000, 1., .012, 15), .5 * wet(.12)), .42),
             Slash3=(mixd(sweepn(.30, 2200, 350, 1., .02, 10), at(1.3 * wet(.22, 160, 1800, 18), .05), at(thump(130, 48, .25, 14), .05)), .60), Hit=(mixd(1.4 * wet(.20, 220, 3200, 20), thump(190, 80, .12, 26)), .55), Deflect=(mixd(bell(1240, .35, 9), .6 * bell(1730, .3, 11), .4 * wet(.06)), .40),
             Dash=(sweepn(.28, 500, 1700, 1., .02, 9), .45), Whirl=(mixd(sweepn(.55, 400, 2400, 1., .05, 4.5), sweepn(.55, 250, 1300, 1., .05, 4.)), .60), Cast=(mixd(sweepn(.22, 900, 400, .8, .01, 13), at(wet(.20, 300, 2200, 16), .04)), .50), Splat=(mixd(wet(.28, 180, 2400, 13), at(.6 * wet(.15, 400, 3000, 20), .06)), .45),
             Hurt=(mixd(thump(220, 70, .30, 11), .8 * wet(.18, 150, 900, 16)), .55), Down=(mixd(thump(160, 40, .8, 4.5), sweepn(.9, 500, 120, .6, .05, 3.5)), .50), Star=(mixd(bell(1175, 1.2, 3), at(bell(1568, 1.2, 3), .09), at(bell(2349, 1.4, 3), .18)), .42),
             StarLit=(mixd(*[at(bell(f, 2.6, 1.5), i * .10) for i, f in enumerate((587, 880, 1175, 1397, 1760, 2349))], sweepn(2.2, 300, 1600, .8, .5, 1.6)), .60), Tell=(mixd(bell(660, .30, 9), at(bell(880, .35, 9), .07)), .30), Roll=(bp(nz(T(.5)), 90, 420) * np.clip(T(.5) / .05, 0, 1) * np.clip((.5 - T(.5)) / .2, 0, 1), .40),
             Crash=(mixd(thump(140, 45, .40, 10), bp(nz(T(.35)), 200, 1800) * env(T(.35), .002, 14)), .60), Spike=(mixd(sweepn(.25, 1500, 2600, .5, .005, 13), .4 * bell(1976, .2, 14)), .35), Root=(mixd(bp(nz(T(.32)), 120, 900) * env(T(.32), .004, 12), thump(100, 50, .25, 14)), .50), Blade=(mixd(.8 * bell(740, .25, 13), wet(.12, 200, 1500, 26)), .38),
             Sweep=(sweepn(.45, 260, 900, 1., .08, 6), .60), Gust=(bp(nz(T(1.1)), 250, 1400) * np.sin(np.pi * T(1.1) / 1.1) ** 1.5, .35), Fence=(mixd(*[at(bp(nz(T(.09)), 300 + 200 * i, 1500 + 300 * i) * env(T(.09), .001, 40), i * .035) for i in range(5)], thump(150, 70, .2, 18)), .55),
             Break=(mixd(1.2 * wet(.35, 200, 2800, 11), at(bell(988, .6, 6), .05), at(bell(1319, .7, 6), .12)), .50), Power=(mixd(*[at(bell(f, 1.8, 2.2), i * .08) for i, f in enumerate((440, 587, 740, 880, 1175))], sweepn(1.2, 200, 1800, 1., .3, 2.2)), .55), Paint=(mixd(bell(880, .25, 10), at(bell(1319, .35, 9), .06)), .28), Menu=(wet(.08, 400, 2000, 40), .30))
    t = T(1.5); g = sum(np.sin(2 * np.pi * np.cumsum(f * (1 - .25 * t / 1.5) * (1 + .03 * np.sin(2 * np.pi * 7 * t))) / SR) / (i + 1) for i, f in enumerate((62, 93, 125, 190))); o['Roar'] = (mixd(np.tanh(2.2 * g * np.sin(np.pi * t / 1.5) ** .7), .7 * bp(nz(t), 150, 900) * np.sin(np.pi * t / 1.5)), .60); return o
if __name__ == '__main__':
    for n, (x, p) in music().items(): write(MUS, n, x, p)
    S = sfx(); [write(SFX, 'Sfx_' + n, x, p) for n, (x, p) in S.items()]; print(len(S), '个音效，6 层音乐')
