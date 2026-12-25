"""大笔触素材的公共输出：还原预乘透明、裁边、补边缘颜色、写 manifest.json。"""
import sys, os, json
sys.dont_write_bytecode = True
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as gf
HERE = os.path.dirname(os.path.abspath(__file__)); PROJ = os.path.abspath(os.path.join(HERE, '..', '..'))
ROOT = os.environ.get('ART_ROOT', os.path.abspath(os.path.join(PROJ, '..', '概念图')))      # 定稿素材，只读
COMMON = os.path.join(PROJ, 'Assets', 'Common', 'Art', 'Generated'); LEVEL = os.path.join(PROJ, 'Assets', 'Levels', '01_StarryNight', 'Art', 'Generated')
PPU = 160

def unpremul(b):
    a = b[..., 3:]; return np.dstack([np.clip(np.where(a > .5, b[..., :3] * 255 / np.maximum(a, .5), 0), 0, 255), a])
def cut(cv): return unpremul(cv.b.reshape(cv.H, cv.ss, cv.W, cv.ss, 4).mean((1, 3)))

def save(folder, name, im, ppu, ox, oy, crop=True, margin=8, **extra):
    """im：普通透明图（数组或 PIL）；ox、oy：枢轴的像素位置，y 向下。边长补成 4 的倍数，才能用 BC7 压缩。"""
    A = np.asarray(im).astype(np.float32); h, w = A.shape[:2]
    if crop:
        ys, xs = np.nonzero(A[..., 3] > 2)
        if not len(ys): A = np.zeros((8, 8, 4), np.float32); ox = oy = 4
        else:
            x0, x1, y0, y1 = xs.min() - margin, xs.max() + 1 + margin, ys.min() - margin, ys.max() + 1 + margin; x1 += -(x1 - x0) % 4; y1 += -(y1 - y0) % 4
            B = np.zeros((y1 - y0, x1 - x0, 4), np.float32); a, b, c, d = max(x0, 0), min(x1, w), max(y0, 0), min(y1, h); B[c - y0:d - y0, a - x0:b - x0] = A[c:d, a:b]; A = B; ox -= x0; oy -= y0
            if xs.min() == 0 or ys.min() == 0 or xs.max() == w - 1 or ys.max() == h - 1: print('碰到画布边缘', name, flush=True)
    al = A[..., 3]; k = (al > 8).astype(np.float32)
    if k.any() and not k.all():       # 透明像素填邻近的颜色，缩放时才不会出黑边
        s = gf(k, 3) + 1e-4; f = np.dstack([gf(A[..., i] * k, 3) / s for i in range(3)]); A[..., :3] = np.where(k[..., None] > 0, A[..., :3], f)
    h, w = A.shape[:2]; Image.fromarray(np.clip(A, 0, 255).round().astype('uint8')).save(os.path.join(folder, name + '.png'))
    return dict(name=name, ppu=ppu, px=ox / w, py=1 - oy / h, w=w, h=h, **extra)

def manifest(folder, items, drop=lambda e: False):
    """合并进 manifest.json；drop 选中的旧条目连同图片一起删掉。"""
    p = os.path.join(folder, 'manifest.json'); old = json.load(open(p))['items']; new = {e['name'] for e in items}; keep = []
    for e in old:
        if e['name'] in new: continue
        if drop(e):
            for x in ('.png', '.png.meta'):
                q = os.path.join(folder, e['name'] + x)
                if os.path.exists(q): os.remove(q)
        else: keep.append(e)
    json.dump(dict(items=sorted(keep + items, key=lambda e: e['name'])), open(p, 'w'), ensure_ascii=False, indent=1)
