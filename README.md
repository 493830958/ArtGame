# ArtGame · 名画横版动作游戏（Unity）

整个游戏是一个 Unity 项目。各关共用的内容放在 `Common`，每幅画各占 `Levels` 下的一个文件夹。

**目前进度**：第一关《星月夜》七段已连成完整一关，可以从醒来一路玩到画框出现。

| 段 | 内容 |
|---|---|
| ① 醒来 | 空手起步，捡到大画笔，挥出第一笔 |
| ② 沉睡的村庄 | 屋顶路线，窗影，教堂广场，主线星 1 |
| ③ 蓝色山丘 | 顺风和逆风，涡卷，起伏平台，山顶战，主线星 2 |
| ④ 月亮 | 踩着转动的圆环往上，学会旋风冲刺 |
| ⑤ 天空漩涡 | 乘气流，空中战打碎星，主线星 3 和 4，大漩涡 |
| ⑥ 丝柏 | Boss，三个阶段，主线星 5 |
| ⑦ 收笔 | 世界化成一幅画；点亮几颗星，画里就亮几颗 |

另有 6 颗隐藏星。11 颗全亮时，整幅画会流动起来。

## 打开

- Unity **6000.0.31f1**，内置渲染管线。
- 打开场景 `Assets/Levels/01_StarryNight/Scenes/StarryNight.unity`，按 Play。

## 操作

| 动作 | 键盘 | 手柄 |
|---|---|---|
| 移动 | A / D | 左摇杆 |
| 跳跃（按久更高） | 空格 | 下键 |
| 三连击 | J | 左键 |
| 冲刺 | L | 右键 / RT |
| 泼彩（消耗一格颜料） | K | 上键 |
| 旋风冲刺（月亮上学会，消耗一格颜料） | Shift + L | RB |
| 在气流里换位置 | W / A / S / D | 左摇杆 |
| 从屋顶落下 | S + 空格 | 下 + 下键 |
| 暂停菜单（减弱动态、声音、从头开始） | Esc | Start |

方向键和 WASD 通用。R 只在暂停菜单和结尾画面里有效。

## 目录

```
Assets/
├─ Common/               各关共用
│  ├─ Scripts/           主角、镜头、界面、碰撞、斜坡、气流、特效、声音、颜色修复（WorldColor）
│  ├─ Shaders/           Painted：灰色与彩色的笔触形边缘、笔触流动
│  ├─ Art/Generated/     主角、挥击、颜料、界面素材
│  ├─ Audio/             音效
│  ├─ Data/              公共动画库和材质
│  └─ Editor/            素材导入和生成工具
└─ Levels/
   └─ 01_StarryNight/    星月夜
      ├─ Scenes/         StarryNight.unity
      ├─ Scripts/        三种敌人、战斗场地、主线星、丝柏、结尾
      ├─ Art/ Audio/ Data/ Prefabs/
      ├─ Editor/         StarryNightBuilder：生成场景
      └─ Tests/          手感、机关、逐段和全程通关的自动测试
Tools/ArtExport/         从设定稿导出透明素材，合成声音
```

依赖方向是单向的：关卡可以用 `Common`，`Common` 不引用任何一关。

手感数值都在场景里“主角”物体的 `Player` 组件上，时长单位是 1/60 秒。

## 新增一关

1. 在 `Assets/Levels` 下建 `02_画名`，里面建自己的程序集定义，引用 `ArtGame.Common`。
2. 写一个继承 `LevelGoal` 的类，说明这关什么时候完成、主角倒下后怎么重置。
3. 场景里放 `Game`，把 `goal` 指向它，`levelLib` 指向本关的动画库。

## 重新导出素材

需要 Python 3、numpy、scipy、Pillow，并且要有设定稿的 `概念图/绘制脚本` 文件夹，放在本项目的上一级目录（不在本仓库里）。

```bash
python3 Tools/ArtExport/export_art.py
```

之后在 Unity 里执行菜单“ArtGame / 重建公共素材库”和“ArtGame / 01 星月夜 / 重建素材库”。

菜单“重建整关场景”会从代码重新生成 `StarryNight.unity`，**在编辑器里手动改过的内容会丢失**。

## 声音

音效和 6 层音乐都由程序合成，是占位版本。重新生成：

```bash
python3 Tools/ArtExport/make_audio.py
```

替换时保持文件名不变即可。
