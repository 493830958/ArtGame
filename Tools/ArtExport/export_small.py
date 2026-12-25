"""小件：木箱、木板碎片、界面、操作提示、作品名、旋风拾取物。图已经在 概念图/小件标准/部件-大笔触/ 画好，这里只搬进工程。
边长不是 4 的倍数就在右边和下边补透明边（方便压缩），枢轴跟着换算，画面像素一个不动。用法 python3 export_small.py，约 2 秒。"""
import json, os
import numpy as np
from PIL import Image
from paintout import manifest

HERE = os.path.dirname(os.path.abspath(__file__)); A = HERE + '/../../Assets/'
SRC = os.environ.get('ART_SMALL', HERE + '/../../../概念图/小件标准/部件-大笔触')
OUT = {A + 'Common/Art/Generated': ('Hud_', 'Hint_', 'Prop_Plank'), A + 'Levels/01_StarryNight/Art/Generated': ('Prop_Crate', 'Title', 'Whirl_')}

def bring(m, folder):
    a = np.asarray(Image.open('%s/%s.png' % (SRC, m['name'])).convert('RGBA')); h, w = a.shape[:2]; assert (w, h) == (m['w'], m['h']), m['name']
    W, H = -(-w // 4) * 4, -(-h // 4) * 4; b = np.pad(a, ((0, H - h), (0, W - w), (0, 0)), mode='edge'); b[h:, :, 3] = 0; b[:, w:, 3] = 0
    Image.fromarray(b).save('%s/%s.png' % (folder, m['name']))
    return dict(m, w=W, h=H, px=round(m['px'] * w / W, 5), py=round(1 - (1 - m['py']) * h / H, 5))

if __name__ == '__main__':
    L = json.load(open(SRC + '/清单.json')); n = 0
    for folder, heads in OUT.items(): R = [bring(m, folder) for m in L if m['name'].startswith(heads)]; manifest(folder, R); n += len(R)
    assert n == len(L), '有小件没有归到文件夹里'; print(n, '张')
