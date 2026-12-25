# ArtGame · 名画横版动作游戏（Unity）

整个游戏是一个 Unity 项目。各关共用的内容放在 `Common`，每幅画各占 `Levels` 下的一个文件夹。

**目前进度**：第一关《星月夜》第 ② 段“沉睡的村庄”的可玩切片。从街道走到教堂广场，打赢两波窗影，点亮主线星，颜色从钟楼漫过整座村庄。

## 打开

- Unity **6000.0.31f1**，内置渲染管线。
- 打开场景 `Assets/Levels/01_StarryNight/Scenes/Village.unity`，按 Play。

## 操作

| 动作 | 键盘 | 手柄 |
|---|---|---|
| 移动 | A / D | 左摇杆 |
| 跳跃（按久更高） | 空格 | 下键 |
| 三连击 | J | 左键 |
| 冲刺 | L | 右键 / RT |
| 泼彩（消耗一格颜料） | K | 上键 |
| 从屋顶落下 | S + 空格 | 下 + 下键 |
| 重新开始 | R | Select |

## 目录

```
Assets/
├─ Common/               各关共用
│  ├─ Scripts/           主角、镜头、界面、碰撞、特效、颜色修复（WorldColor）
│  ├─ Shaders/           Painted：灰色与彩色的笔触形边缘、笔触流动
│  ├─ Art/Generated/     主角、挥击、颜料、界面素材
│  ├─ Data/              公共动画库和材质
│  └─ Editor/            素材导入和生成工具
└─ Levels/
   └─ 01_StarryNight/    星月夜
      ├─ Scenes/         Village.unity
      ├─ Scripts/        窗影、教堂广场、主线星
      ├─ Art/ Data/ Prefabs/
      ├─ Editor/         VillageBuilder：生成场景
      └─ Tests/          手感数值与完整流程的自动测试
Tools/ArtExport/         从设定稿导出透明素材
```

依赖方向是单向的：关卡可以用 `Common`，`Common` 不引用任何一关。

手感数值都在场景里“主角”物体的 `Player` 组件上，时长单位是 1/60 秒。

## 新增一关

1. 在 `Assets/Levels` 下建 `02_画名`，里面建自己的程序集定义，引用 `ArtGame.Common`。
2. 写一个继承 `LevelGoal` 的类，说明这关什么时候完成、主角倒下后怎么重置。
3. 场景里放 `Game`，把 `goal` 指向它，`levelLib` 指向本关的动画库。

## 重新导出素材

需要 Python 3、numpy、scipy、Pillow，并且要有设定稿的 `概念图` 文件夹，放在本项目的上一级目录（不在本仓库里）。

```bash
python3 Tools/ArtExport/export_actors.py
```

导出主角、挥击特效、窗影、涡卷和碎星；后面加 `hero`、`skill`、`hurt`、`shade`、`foes` 可以只导一组。

```bash
python3 Tools/ArtExport/export_village.py
```

导出①②村庄的天空、背景、房子和道具；后面加任务名的一部分（如 `job_house`）可以只导一类。

```bash
python3 Tools/ArtExport/export_hills.py
```

导出③山丘的天空、远景、草坡、云台和气流。

```bash
python3 Tools/ArtExport/export_sky.py
```

导出④月亮、⑤天空漩涡的天空、月亮、漩涡和云台。大面积的笔触由 `bigpaint.py` 分块并行画，全部约 2 分钟；后面加任务名的一部分（如 `job_ring`）可以只导一类。

```bash
python3 Tools/ArtExport/export_cypress.py
```

导出⑥丝柏的场景和 Boss 部件，约 50 秒。树身、手臂和气流怎么动由 `CypressView.cs` 实时算，公式和 `概念图/丝柏标准/tree.py` 一致；招式、时长和判定在 `Cypress.cs`。

```bash
python3 Tools/ArtExport/export_finale.py
```

导出⑦收笔的整幅画、十一颗星、画框，以及“丝柏递出小漩涡”的主角动作，约 100 秒。递漩涡的时间点在 `Gift.cs`，照 `概念图/丝柏标准/gift.py`；化成画、拉远和点亮星星在 `Ending.cs`。

```bash
python3 Tools/ArtExport/export_small.py
```

把 `概念图/小件标准/部件-大笔触/` 里画好的 54 张小件搬进工程：木箱、木板碎片、界面、操作提示、作品名、旋风拾取物，约 2 秒。

`export_art.py` 是旧版细线条素材的脚本，现在画面里的主要素材都已换掉，只剩少数零件（如纯白图、恢复颜色用的噪声）来自它。**不要整个重跑**，会用旧图盖掉已经换好的素材。

之后在 Unity 里执行菜单“ArtGame / 重建公共素材库”和“ArtGame / 01 星月夜 / 重建素材库”。
