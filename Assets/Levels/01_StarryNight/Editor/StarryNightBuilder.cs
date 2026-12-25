using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ArtGame.EditorTools;
using Object = UnityEngine.Object;

namespace ArtGame.StarryNight.EditorTools
{
    /// <summary>从素材清单生成素材库、敌人预制体和整关场景。单位：1 = 关卡单位。
    /// 地图是连续的一大张：村庄 x -7–82，山丘 82–181，月亮 (166,58)，天空向左 150 → -28，丝柏 (-54,0)。</summary>
    public static class StarryNightBuilder
    {
        const string Root = "Assets/Levels/01_StarryNight", ScenePath = Root + "/Scenes/StarryNight.unity", Prefabs = Root + "/Prefabs/";
        static ClipLibrary lib, levelLib; static Material painted, skyVillage, skyHill, townLit, skyMoon, skyHigh, skyBoss, panoMat, bossFar; static GameObject shade, curl, shard;

        [MenuItem("ArtGame/01 星月夜/重建素材库")] public static void BuildLibraryMenu() { BuildLibrary(); }

        [MenuItem("ArtGame/01 星月夜/重建整关场景（覆盖手动修改）")]
        static void Menu()
        {
            if (EditorUtility.DisplayDialog("重建整关场景", "会重新生成 StarryNight.unity，你在场景里手动做的修改会丢失。继续吗？", "重建", "取消")) Build();
        }

        public static void Build()
        {
            BuildLibrary(); BuildFoes(); BuildScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "ArtGame"; PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true;
            AssetDatabase.SaveAssets(); Debug.Log("[ArtGame] 场景已生成");
        }

        public static void BuildMac()
        {
            Directory.CreateDirectory("Builds");
            var r = BuildPipeline.BuildPlayer(new[] { ScenePath }, "Builds/ArtGame.app", BuildTarget.StandaloneOSX, BuildOptions.None);
            Debug.Log("[ArtGame] 打包：" + r.summary.result + " " + r.summary.totalErrors); if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        // ---------------------------------------------------------------- 素材库
        static Sprite Spr(string n) => ArtKit.Load<Sprite>(Root, n);
        static Texture2D Tex(string n) => ArtKit.Load<Texture2D>(Root, n);
        static Material Mat(string n, Action<Material> f) => ArtKit.Mat(Root, n, "ArtGame/Painted", f);
        static Material Flow(string n, string tex, float x = .014f, float y = .028f) => Mat(n, m => { m.SetFloat("_Flow", 1); m.EnableKeyword("_FLOW"); m.SetTexture("_FlowTex", Tex(tex)); m.SetVector("_FlowAmount", new Vector4(x, y)); m.SetFloat("_FlowPeriod", 2); });

        static void BuildLibrary()
        {
            lib = ArtKit.Library(ArtKit.Common, "CommonClips"); levelLib = ArtKit.Library(Root, "StarryNightClips"); painted = lib.painted;
            skyHill = Flow("PaintedSkyHill", "SkyHillFlow", .010f, .028f); skyVillage = Flow("PaintedSkyVillage", "SkyVillageFlow", .0108f, .028f); townLit = Mat("PaintedTownLit", m => m.SetFloat("_Late", 1)); skyMoon = Flow("PaintedSkyMoon", "SkyMoonFlow", .0082f, .0090f); skyHigh = Flow("PaintedSkyHigh", "SkyHighFlow", .0076f, .0171f); skyBoss = Flow("PaintedSkyBoss", "SkyBossFlow"); panoMat = Flow("PaintedPano", "PanoFlow", 0, 0);
            bossFar = Mat("PaintedBossFar", m => { m.SetFloat("_Fog", .30f); m.SetColor("_FogColor", new Color(.12f, .22f, .45f)); });
            AssetDatabase.SaveAssets();
        }

        static Sprite First(string clip) => levelLib.clips.First(c => c.name == clip).frames[0].sprite;
        static GameObject SavePrefab(GameObject g) { ArtKit.Folder(Prefabs.TrimEnd('/')); var p = PrefabUtility.SaveAsPrefabAsset(g, Prefabs + g.name + ".prefab"); Object.DestroyImmediate(g); return p; }
        static void BuildFoes()
        {
            var g = new GameObject("WindowShade"); var w = g.AddComponent<WindowShade>(); w.body = Child(g.transform, "Body", First("Shade_Walk"), Vector2.zero, 2, lib.actor);
            shade = SavePrefab(g);
            g = new GameObject("Curl"); var c = g.AddComponent<Curl>(); c.body = Child(g.transform, "Body", First("Curl_Walk"), Vector2.zero, 2, lib.actor); curl = SavePrefab(g);
            g = new GameObject("ShardStar"); var s = g.AddComponent<ShardStar>(); s.body = Child(g.transform, "Body", First("Shard_Float"), Vector2.zero, 3, lib.actor); s.aims = Enumerable.Range(0, 3).Select(i => Child(g.transform, "瞄准线" + i, First("Shard_Aim"), Vector2.zero, 1, lib.actor)).ToArray(); shard = SavePrefab(g);
        }

        // ---------------------------------------------------------------- 搭建工具
        static SpriteRenderer Child(Transform parent, string n, Sprite s, Vector2 p, int order, Material m, float scale = 1)
        {
            var g = new GameObject(n); g.transform.SetParent(parent, false); g.transform.localPosition = p; g.transform.localScale = Vector3.one * scale;
            var r = g.AddComponent<SpriteRenderer>(); r.sprite = s; r.sortingOrder = order; r.sharedMaterial = m; return r;
        }
        static T New<T>(Transform parent, string n, Vector2 p) where T : Component { var g = new GameObject(n); g.transform.SetParent(parent, false); g.transform.position = p; return g.AddComponent<T>(); }
        static Solid Box(Transform parent, string n, float x0, float x1, float y0, float y1, bool oneWay = false)
        {
            var g = new GameObject(n); g.transform.SetParent(parent, false); g.transform.position = new Vector3((x0 + x1) / 2, (y0 + y1) / 2);
            var b = g.AddComponent<BoxCollider2D>(); b.size = new Vector2(x1 - x0, y1 - y0); var s = g.AddComponent<Solid>(); s.oneWay = oneWay; return s;
        }
        static LitWindow Lit(SpriteRenderer r, float a = 1) { var l = r.gameObject.AddComponent<LitWindow>(); l.r = r; l.alpha = a; return l; }
        static Transform Group(string n) => new GameObject(n).transform;
        static Rect R(float x0, float x1, float y0, float y1) => Rect.MinMaxRect(x0, y0, x1, y1);

        /// <summary>按图宽自动算出视差系数，保证镜头在 mid±travel/2 之间走动时都铺得满。</summary>
        static Parallax Layer(Transform parent, string n, Material m, int order, float y, float mid, float travel, float refY, float fy = .82f, bool cover = false)
        {
            var r = Child(parent, n, Spr(n), new Vector2(mid, y), order, m); var p = r.gameObject.AddComponent<Parallax>();
            p.factor = Mathf.Clamp((r.sprite.bounds.size.x - 24f) / travel, .03f, .8f); p.factorY = cover ? .06f : fy; p.home = new Vector2(mid, y); p.refCam = new Vector2(mid, refY); p.cover = cover; return p;
        }
        /// <summary>视差比例直接给定的一层；图宽在导出时已按比例算够，走到两端也不露底。</summary>
        static SpriteRenderer Far(Transform parent, string n, Material m, int order, float x, float y, float factor, float refY, float fy = .82f, bool cover = false)
        {
            var r = Child(parent, n, Spr(n), new Vector2(x, y), order, m); var p = r.gameObject.AddComponent<Parallax>(); p.factor = factor; p.factorY = cover ? .06f : fy; p.home = new Vector2(x, y); p.refCam = new Vector2(x, refY); p.cover = cover; return r;
        }
        static Transform Back(int index, string n) { var g = new GameObject("背景" + index + " " + n); g.AddComponent<Backdrop>().index = index; return g.transform; }
        static SpriteRenderer Prop(Transform parent, string n, float x, float y = 0, int order = -15) => Child(parent, n, Spr(n), new Vector2(x, y), order, painted);
        static Hint Hint(Transform parent, string n, float x, float y, float range, float scale = .82f) { var r = Child(parent, "Hint_" + n, Spr("Hint_" + n), new Vector2(x, y), 50, lib.actor, scale); r.color = new Color(1, 1, 1, 0); var h = r.gameObject.AddComponent<Hint>(); h.r = r; h.range = range; h.rangeY = 6; return h; }
        static Solid Cloud(Transform parent, string k, float x, float y, string art = null) { float w = k == "S" ? 3.2f : k == "M" ? 4.8f : 7.4f; var s = Box(parent, "云" + k, x - w / 2, x + w / 2, y - .3f, y, true); Child(s.transform, "图", Spr(art ?? "Cloud_" + k), new Vector2(0, .15f), -12, painted); return s; }
        static void StoneWall(Transform parent, float x, float y) { Prop(parent, "Prop_Wall", x, y); Box(parent, "石墙碰撞", x - .6f, x + .6f, y - .4f, y + 1.2f); }
        static AirCurrent Wind(Transform parent, string n, Rect r, Vector2 v, int strokes = 14) { var a = New<AirCurrent>(parent, n, r.center); a.size = r.size; a.velocity = v; a.strokes = strokes; return a; }
        /// <summary>换成大笔触的气流画。</summary>
        static AirCurrent Breeze(this AirCurrent a, float scale) { a.art = new[] { Spr("Breeze_0"), Spr("Breeze_1") }; a.strokeScale = scale; a.order = -5; return a; }
        static MainStar Star(Transform parent, int i, Vector2 p, Rect clip, float farR, float scale = 1.35f)
        {
            var s = New<MainStar>(parent, "主线星" + i, p); s.index = i; s.clip = clip; s.farRadius = farR;
            s.dim = Child(s.transform, "熄灭", Spr("Star_Dim"), Vector2.zero, -56, lib.actor, scale); s.lit = Child(s.transform, "点亮", Spr("Star_Lit"), Vector2.zero, -55, lib.actor, scale); return s;
        }
        static void Hidden(Transform parent, int i, float x, float y, Rect clip, int order = 5)
        {
            var h = New<HiddenStar>(parent, "隐藏星" + i, new Vector2(x, y)); h.clipped = true; h.clip = clip; h.lit = Child(h.transform, "星", Spr("Star_Lit"), Vector2.zero, order, lib.actor, .62f);
        }
        static void Check(Transform parent, int order, Vector2 spawn, Rect area) { var c = New<Checkpoint>(parent, "检查点" + order, spawn); c.order = order; c.area = area; }
        static void Zone(Transform parent, string n, Rect area, float size, float x0, float x1, float y0, int back, bool follow, int pri = 0, float y1 = 1000) { var z = New<CameraZone>(parent, "镜头 " + n, area.center); z.area = area; z.size = size; z.minX = x0; z.maxX = x1; z.minY = y0; z.maxY = y1; z.backdrop = back; z.followGround = follow; z.priority = pri; }
        static void Fall(Transform parent, Rect area, int damage) { var f = New<FallCatch>(parent, "掉落区", area.center); f.area = area; f.damage = damage; }
        static GameObject Foe(Transform parent, GameObject prefab, float x, float y) { var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent); g.transform.position = new Vector3(x, y); return g; }

        /// <summary>过所有点的平滑曲线，每 0.6 单位取一点。</summary>
        static List<Vector2> Spline(params float[] xy)
        {
            var c = new List<Vector2>(); for (int i = 0; i < xy.Length; i += 2) c.Add(new Vector2(xy[i], xy[i + 1])); var o = new List<Vector2> { c[0] };
            for (int k = 0; k < c.Count - 1; k++)
            {
                Vector2 a = k > 0 ? c[k - 1] : c[0] * 2 - c[1], b = c[k], d = c[k + 1], e = k + 2 < c.Count ? c[k + 2] : c[k + 1] * 2 - c[k]; int n = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(b, d) / .6f));
                for (int i = 1; i <= n; i++) { float t = i / (float)n; o.Add(.5f * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t * t + (3 * b - a - 3 * d + e) * t * t * t)); }
            }
            return o;
        }
        static Stream Channel(Transform parent, string n, List<Vector2> p, float v0, float v1, float catchR = 1.7f) { var s = New<Stream>(parent, n, Vector2.zero); s.pts = p.ToArray(); s.speedIn = v0; s.speedOut = v1; s.catchRadius = catchR; s.art = new[] { Spr("Breeze_0"), Spr("Breeze_1") }; s.spacing = 2.2f; s.strokeScale = .5f; return s; }

        [Serializable] class TerrainItem { public string name; public float x0, step; public float[] h; }
        [Serializable] class TerrainFile { public TerrainItem[] items; }
        static readonly Dictionary<string, HeightGround> land = new Dictionary<string, HeightGround>();
        static void Terrain(Transform parent, string k, int pieces, TerrainItem it)
        {
            var g = New<HeightGround>(parent, "山坡" + k, new Vector2(it.x0, 0)); g.x0 = it.x0; g.step = it.step; g.h = it.h; land[k] = g; float w = Spr("Hill_" + k + "_0").bounds.size.x;
            for (int i = 0; i < pieces; i++) Child(g.transform, "图" + i, Spr("Hill_" + k + "_" + i), new Vector2(i == 0 ? 0 : -.15f + i * w, 0), k == "V1" ? -21 : -20, painted);
        }
        /// <summary>大笔触的山坡：碰撞仍用同一份高度，图按碰撞的左端对齐。</summary>
        static void Land(Transform parent, string k, int pieces, TerrainItem it, int order = -20)
        {
            var g = New<HeightGround>(parent, "山坡" + k, new Vector2(it.x0, 0)); g.x0 = it.x0; g.step = it.step; g.h = it.h; land[k] = g;
            for (int i = 0; i < pieces; i++) Child(g.transform, "图" + i, Spr("Hill_" + k + "_" + i), Vector2.zero, order, painted);
        }
        static float H(float x) { foreach (var g in land.Values) if (g.Contains(x)) return g.At(x); return 0; }

        // ---------------------------------------------------------------- 场景
        static readonly Rect VillageRect = R(-30, 84, -20, 31), HillRect = R(84, 215, -20, 34), MoonRect = R(153, 215, 34, 110), SkyRect = R(-24, 153, 31, 120), BossRect = R(-90, -20, -20, 40);

        static void BuildScene()
        {
            land.Clear(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Game"); var game = root.AddComponent<Game>(); game.lib = lib; game.levelLib = levelLib; game.input = root.AddComponent<GameInput>(); game.world = root.AddComponent<WorldColor>(); game.world.noise = Tex("RevealNoise");
            var dir = root.AddComponent<StarryDirector>(); game.goal = dir; dir.spike = Spr("Spike");
            var sfx = root.AddComponent<Sfx>(); sfx.clips = Clips(ArtKit.Common + "/Audio", "Sfx_"); dir.music = root.AddComponent<MusicLayers>(); dir.music.layers = Clips(Root + "/Audio", "Music_");

            Backdrops(); var pl = new GameObject("主角").AddComponent<Player>(); pl.transform.position = Vector3.zero; pl.startBare = true; pl.body = Child(pl.transform, "Body", lib.clips.First(c => c.name == "Hero_Idle").frames[0].sprite, Vector2.zero, 10, lib.actor); game.player = pl;
            pl.halo = Child(pl.body.transform, "身后的亮光", Spr("Glow"), new Vector2(0, .8f), 8, lib.glow, 1.9f); pl.halo.color = new Color(.90f, 1, 1.1f, 0);
            Interface(game, dir, out var hud);
            var village = Village(); var hill = Hills(); Moon(dir); var air = Sky(dir); Boss(dir, hud); Finale(dir);
            dir.arenas = new[] { village, hill, air };
            var z = Group("镜头分区");
            Zone(z, "村庄", R(-20, 84, -20, 31), 5.2f, -9, 181, -1.6f, 0, true); Zone(z, "山丘", R(84, 215, -20, 31.5f), 5.2f, -9, 181, -3.2f, 1, true); Zone(z, "月亮", R(155, 215, 31.5f, 120), 5.8f, 142, 192, 28, 2, false); Zone(z, "天空", R(-24, 155, 31.5f, 120), 5.8f, -60, 190, 20, 3, false); Zone(z, "丝柏", R(-90, -20, -20, 31.5f), 5.8f, -64.5f, -21.5f, -1.6f, 4, true); Zone(z, "丝柏上空", R(-90, -20, 31.5f, 120), 5.8f, -60, 190, 5, 3, false);
            var c = Group("检查点"); Check(c, 1, new Vector2(30, 0), R(30, 40, -1, 8)); Check(c, 2, new Vector2(53.6f, 0), R(53.4f, 76, -1, 8)); Check(c, 3, new Vector2(81, 0), R(80.5f, 100, -1, 8)); Check(c, 4, new Vector2(135, H(135)), R(132, 145, 4, 9)); Check(c, 5, new Vector2(155, H(155)), R(154, 162, 8, 16)); Check(c, 6, new Vector2(170, 34.2f), R(166, 176, 34, 36)); Check(c, 7, new Vector2(149.6f, 53.2f), R(145, 154, 53, 56)); Check(c, 8, new Vector2(79, 56), R(75, 83, 55.5f, 58)); Check(c, 9, new Vector2(-33, 0), R(-40, -23, -1, 4));
            var f = Group("掉落区"); Fall(f, R(145, 153, -30, 2), 1); Fall(f, R(153, 215, 25, 31), 0); Fall(f, R(-22, 153, 24, 48), 1);
            EditorSceneManager.SaveScene(sc, ScenePath);
        }
        static AudioClip[] Clips(string folder, string prefix) => AssetDatabase.FindAssets("t:AudioClip", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Where(p => Path.GetFileName(p).StartsWith(prefix)).OrderBy(p => p, StringComparer.Ordinal).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();

        static void Backdrops()
        {
            var b = Back(0, "村庄"); var k = Far(b, "SkyVillage", skyVillage, -100, 36, 4.6f, .12f, 3.6f, cover: true);
            // 天上的星：位置和 export_village.py 的 STARS 一致，天空的笔触绕着它们走
            foreach (var q in new[] { (5.2f, 5f, 2, .52f), (11.6f, 4f, 1, .52f), (17.8f, 5.5f, 0, .42f), (24f, 6.1f, 3, .55f), (30.6f, 5.2f, 1, .5f) }) Child(k.transform, "星", Spr("SkyStar_" + q.Item3), new Vector2(q.Item1 - 18.2f, 7 - q.Item2), -99, painted, q.Item4 * 1.757f).transform.localRotation = Quaternion.Euler(0, 0, q.Item1 * 70);
            Far(b, "VillageFar", painted, -90, 36, 2.2f, .17f, 3.6f); Far(b, "VillageMid", painted, -80, 36, .97f, .27f, 3.6f);
            k = Far(b, "VillageTown", painted, -70, 36, .82f, .42f, 3.6f); Child(k.transform, "VillageTown_Lit", Spr("VillageTown_Lit"), Vector2.zero, -69, townLit);
            b = Back(1, "山丘"); k = Far(b, "SkyHill", skyHill, -200, 132, 4.6f, .12f, 3.6f, cover: true);
            // 位置和 export_hills.py 的 STARS3 一致
            foreach (var q in new[] { (5.5f, 4.6f, 3, .55f), (12.6f, 5.7f, 0, .42f), (17.8f, 3.9f, 2, .54f), (28f, 5.3f, 1, .56f), (34.6f, 4.3f, 2, .52f) }) Child(k.transform, "星", Spr("SkyStar_" + q.Item3), new Vector2(q.Item1 - 19.8f, 7 - q.Item2), -199, painted, q.Item4 * 1.757f).transform.localRotation = Quaternion.Euler(0, 0, q.Item1 * 70);
            Far(b, "HillFar", painted, -190, 132, 2.36f, .17f, 3.6f, .12f); Far(b, "HillMid", painted, -185, 132, .67f, .29f, 3.6f, .16f);
            k = Far(b, "Hamlet", painted, -182, 132, .5f, .34f, 3.6f, .2f); Child(k.transform, "Hamlet_Lit", Spr("Hamlet_Lit"), Vector2.zero, -181, townLit);
            Far(b, "HillNear", painted, -180, 132, -1.27f, .46f, 3.6f, .24f);
            // 月亮段的天空固定在关卡里（比例 1），笔触才会一直绕着月亮走。数值和 export_sky.py 的 MSTARS、HSTARS、HSWIRL 一致
            b = Back(2, "月亮"); k = Far(b, "SkyMoon", skyMoon, -300, 166, 45, 1, 45, cover: true); k.GetComponent<Parallax>().factorY = 1;
            foreach (var q in new[] { (-10.15f, 3.3f, 1, .52f), (9.1f, -5.8f, 2, .60f), (-10.8f, -9.5f, 3, .60f), (8.5f, -12.3f, 1, .46f), (-17.5f, -3.2f, 2, .56f), (17.2f, 1.6f, 3, .58f), (-13.6f, -20.4f, 0, .40f), (13.4f, -21.6f, 2, .54f), (19.4f, -13.2f, 0, .38f) }) SkyStar(k, q.Item3, q.Item1, 13 + q.Item2, q.Item4, -299);
            Far(b, "HillMid", painted, -290, 170, 27.4f, .29f, 36, .4f);
            b = Back(3, "高空"); k = Far(b, "SkyHigh", skyHigh, -400, 66, 58, .12f, 58, cover: true);
            foreach (var q in new[] { (3.4f, 8.2f, 3, .60f), (24.4f, 6.2f, 2, .54f), (31.5f, 16.4f, 1, .44f), (42.4f, 6.0f, 0, .40f), (46.6f, 13.4f, 2, .58f), (49.4f, 5.6f, 1, .46f), (12.8f, 19.4f, 1, .42f), (38.6f, 19.2f, 3, .56f) }) SkyStar(k, q.Item3, q.Item1 - 26, 11.5f - q.Item2, q.Item4, -398);
            foreach (var q in new[] { V2(19.4f, 7.4f), V2(9.6f, 13.2f) }) Turning(Child(k.transform, "小漩涡", Spr("Swirl"), V2(q.x - 26, 11.5f - q.y), -399, painted, 1.2f), 29);
            b = Back(4, "丝柏"); Layer(b, "SkyBoss", skyBoss, -500, 7, -46, 30, 4.2f, cover: true); Layer(b, "Ridge_Boss", bossFar, -490, -1.0f, -46, 30, 4.2f);
        }

        // ---- ① 醒来、② 村庄
        static Vector2 V2(float x, float y) => new Vector2(x, y);
        static void SkyStar(SpriteRenderer sky, int k, float x, float y, float size, int order) => Child(sky.transform, "星", Spr("SkyStar_" + k), new Vector2(x, y), order, painted, size * 1.757f).transform.localRotation = Quaternion.Euler(0, 0, x * 70);
        /// <summary>恢复颜色后慢慢转；正数是逆时针，单位度/秒。</summary>
        static void Turning(SpriteRenderer r, float speed) => r.gameObject.AddComponent<Spin>().speed = speed;
        static Arena Village()
        {
            var ground = Group("①② 村庄");
            Child(ground, "Ground_0", Spr("Ground_0"), new Vector2(-10, 0), -20, painted); Child(ground, "Ground_L", Spr("Ground_L"), new Vector2(-10, 0), -20, painted); Child(ground, "Ground_1", Spr("Ground_1"), new Vector2(36, 0), -20, painted);
            Box(ground, "地面", -12, 84, -3, 0); Box(ground, "左边界", -7, -6, 0, 14);
            Cottage(ground, "A", 25f, 8f, 4.0f); Cottage(ground, "B", 37f, 9f, 4.7f); Cottage(ground, "C", 50.8f, 6.5f, 5.6f);
            Child(ground, "烟囱", Spr("Prop_Chimney"), new Vector2(26.8f, 4.0f), -41, painted); Box(ground, "烟囱碰撞", 26.28f, 27.32f, 4.0f, 5.1f);
            StoneWall(ground, 6.5f, 0);
            Prop(ground, "Prop_Crates", 19.4f); Box(ground, "木箱下层", 18.45f, 20.35f, 0, .85f); Box(ground, "木箱上层", 18.9f, 19.75f, .85f, 1.62f);
            Prop(ground, "Prop_Crates", 45.2f); Box(ground, "木箱下层2", 44.25f, 46.15f, 0, .85f); Box(ground, "木箱上层2", 44.7f, 45.55f, .85f, 1.62f);
            // 不能踩的点缀：都压在房子后面
            foreach (var x in new[] { -4.4f, 14.8f, 31f, 57f, 75.6f }) Prop(ground, "Prop_Bush", x, 0, -42);
            foreach (var x in new[] { -1.6f, 20.4f, 32.2f, 46.4f, 58.6f, 74.2f, 80.6f }) Prop(ground, "Prop_Cypress", x, 0, -48).flipX = x > 30;
            foreach (var x in new[] { 11.6f, 43.8f, 78.4f }) Prop(ground, "Prop_Olive", x, 0, -47); Prop(ground, "Prop_Well", 70.9f, 0, -43);
            var fence = Prop(ground, "Prop_Fence", 55.2f, 0, -14); var fb = fence.gameObject.AddComponent<Breakable>(); fb.solid = Box(fence.transform, "栅栏碰撞", 54.65f, 55.75f, 0, 2.2f);

            var br = New<BrushPickup>(ground, "大画笔", new Vector2(9.2f, 0)); br.body = Child(br.transform, "画笔", Spr("Prop_Brush"), new Vector2(0, -.08f), 6, lib.actor); br.body.transform.localRotation = Quaternion.Euler(0, 0, -7); Hint(br.transform, "Brush", 0, 3.1f, 4.2f);

            var ch = Child(ground, "Church", Spr("Church"), new Vector2(64.56f, 0), -60, painted); Lit(Child(ch.transform, "Church_Lit", Spr("Church_Lit"), Vector2.zero, -59, painted));
            Hidden(ground, 1, 60.2f, 8.5f, VillageRect);

            var fg = Group("前景草叶"); fg.SetParent(ground); var rnd = new System.Random(4); int gi = 0;
            for (float x = -30; x < 120; x += 6f + (float)rnd.NextDouble() * 6f)
            {
                var r = Child(fg, "Grass", Spr("Grass_" + gi++ % 3), new Vector2(x, -2.72f), 30, painted); r.flipX = rnd.Next(3) == 0; var p = r.gameObject.AddComponent<Parallax>(); p.factor = 1.4f; p.factorY = 1.1f; p.home = new Vector2(x, -2.72f); p.refCam = new Vector2(36, 3.6f);
            }
            var en = Group("敌人"); en.SetParent(ground); foreach (var p in new[] { new Vector2(16.4f, 0), new Vector2(34.5f, 0), new Vector2(38.5f, 4.7f) }) Foe(en, shade, p.x, p.y).GetComponent<WindowShade>().sightRange = p.x < 20 ? 5 : 7;

            var ar = New<Arena>(ground, "教堂广场", Vector2.zero); ar.left = 56.6f; ar.right = 74.4f; ar.trigger = R(58.8f, 73, -1, 4); ar.fightCam = new Vector2(65.5f, 4.2f); ar.litCam = new Vector2(65.5f, 5.1f);
            ar.waves = new[] { new Wave { foes = new[] { shade, shade } }, new Wave { foes = new[] { shade, shade, shade } } }; ar.star = Star(ground, 1, new Vector2(64.56f, 8.75f), VillageRect, 100);
            ar.walls = new[] { Box(ar.transform, "左墙", 55.6f, 56.6f, 0, 16), Box(ar.transform, "右墙", 74.4f, 75.4f, 0, 16) };

            var hi = Group("操作提示"); hi.SetParent(ground);
            Hint(hi, "Move", .6f, 3.1f, 3.4f); Hint(hi, "Jump", 5.4f, 3.4f, 2.6f); Hint(hi, "Attack", 13f, 3.9f, 3.3f); Hint(hi, "Drop", 37f, 7.4f, 4f).rangeY = 4; Hint(hi, "Dash", 52.6f, 3.4f, 3.6f); var k = Hint(hi, "Cast", 65.5f, 6.9f, 8.0f); k.hideCleared = true; k.goal = ar; k.rangeY = 9; return ar;
        }
        static void Cottage(Transform parent, string k, float x, float w, float top)
        {
            var c = Child(parent, "Cottage_" + k, Spr("Cottage_" + k), new Vector2(x, 0), -40, painted); Lit(Child(c.transform, "Lit", Spr("Cottage_" + k + "_Lit"), Vector2.zero, -39, painted));
            Box(c.transform, "屋脊", x - w / 2, x + w / 2, top - .3f, top, true);
        }

        // ---- ③ 蓝色山丘
        static Arena Hills()
        {
            var g = Group("③ 蓝色山丘"); var t = JsonUtility.FromJson<TerrainFile>(File.ReadAllText(Root + "/Art/Generated/terrain.json")).items.ToDictionary(i => i.name);
            Land(g, "H1", 2, t["H1"], -19); Land(g, "V1", 1, t["V1"], -21); Land(g, "H2", 1, t["H2"]); Land(g, "H3", 2, t["H3"]);
            // 不能踩的点缀：长在坡后面，根部被草坡盖住
            foreach (var x in new[] { 92.4f, 110.6f, 126.6f, 138.2f, 161.5f, 181.5f }) Prop(g, "Prop_Bush", x, H(x) - .25f, -42);
            foreach (var x in new[] { 97.4f, 104.6f, 133.6f, 156.4f, 175.8f }) Prop(g, "Prop_Cypress", x, H(x) - .3f, -48).flipX = x > 130;
            foreach (var x in new[] { 86.2f, 115.4f, 142.2f, 167.4f }) Prop(g, "Prop_Olive", x, H(x) - .3f, -47).flipX = x > 140;
            var fg = Group("前景草"); fg.SetParent(g); var rnd = new System.Random(12); int gi = 0;
            for (float x = 97; x < 141; x += 7f + (float)rnd.NextDouble() * 6f)      // 贴在画面最下沿；坑和山顶不放，免得挡住落脚线
            {
                if (x > 113 && x < 134) continue;      // 谷底有起伏平台，草会挡住落脚的边
                var r = Child(fg, "Grass", Spr("Grass_" + gi++ % 3), new Vector2(x, -2.95f), 30, painted); var p = r.gameObject.AddComponent<Parallax>(); p.factor = 1.4f; p.factorY = 0; p.home = new Vector2(x, -2.95f); p.refCam = new Vector2(132, 3.6f); p.maxCamY = 22;
            }
            // 气流：先在平地上认识，再放到坑的上方
            Wind(g, "顺风", R(88, 98, .6f, 5.2f), new Vector2(3, 0), 5).Breeze(.72f); Wind(g, "逆风", R(98.4f, 103.4f, 2.2f, 6.4f), new Vector2(-3, 0), 4).Breeze(.55f); Wind(g, "坑上的气流", R(145.4f, 152.8f, 5.6f, 14.4f), new Vector2(4, 0), 6).Breeze(.72f);
            // 第一个涡卷：两端石墙，撞墙后晕眩
            StoneWall(g, 107.2f, 3); StoneWall(g, 118.8f, 3); Foe(g, curl, 114.5f, 3); Foe(g, shade, 139.5f, H(139.5f)).GetComponent<WindowShade>().sightRange = 6;
            foreach (var q in new[] { (123.7f, 0f), (128.4f, .5f) }) { var s = Box(g, "起伏的平台", q.Item1 - 1.6f, q.Item1 + 1.6f, 2.1f, 2.4f, true); var m = s.gameObject.AddComponent<MovingSolid>(); m.mode = MovingSolid.Mode.Wave; m.amplitude = 2.3f; m.period = 4; m.phase = q.Item2; m.body = Child(s.transform, "图", Spr("Prop_WavePad"), new Vector2(0, .15f), -12, painted); }
            Hidden(g, 2, 121.9f, -.35f, HillRect); { var s = Box(g, "云M", 144f, 148.8f, 10.3f, 10.6f, true); Child(s.transform, "图", Spr("Hill_Cloud"), new Vector2(0, .15f), -12, painted); } Hidden(g, 3, 145.2f, 12.2f, HillRect);
            Box(g, "右边界", 180, 181, 10, 33);
            var ar = New<Arena>(g, "山顶", Vector2.zero); ar.left = 163.9f; ar.right = 178.2f; ar.trigger = R(166, 177, 11, 14.5f); ar.fightCam = new Vector2(171, 16.1f); ar.fightSize = 5.8f; ar.litCam = new Vector2(171, 16.8f); ar.litSize = 6.4f; StoneWall(g, 164.2f, 12); StoneWall(g, 178.2f, 12);
            ar.waves = new[] { new Wave { foes = new[] { curl, shade } }, new Wave { foes = new[] { shade, shade } } }; ar.star = Star(g, 2, new Vector2(169, 19.4f), HillRect, 110);
            ar.walls = new[] { Box(ar.transform, "左墙", 161.6f, 162.6f, 10, 32), Box(ar.transform, "右墙", 179.5f, 180.5f, 10, 32) }; ar.opens = Wind(g, "通向月亮的上升气流", R(173.4f, 177.4f, 12, 34.3f), new Vector2(0, 9), 9).Breeze(.8f); return ar;
        }

        // ---- ④ 月亮
        static void Moon(StarryDirector dir)
        {
            var g = Group("④ 月亮"); var c = new Vector2(166, 58); dir.moonRect = R(120, 215, 31.6f, 110);      // 和山丘的恢复区重叠一段，交界处的笔触边缘才不会漏出灰斑
            dir.moonCenter = c;
            Child(g, "月亮", Spr("Moon"), c, -40, painted);
            Cloud(g, "L", 170.6f, 34.2f); int k = 0;
            foreach (var r in new[] { 21.6f, 18.9f, 16.2f, 13.5f, 10.8f, 8.1f })
            {
                float arc = 40 * Mathf.Deg2Rad * 2 * r; int n = Mathf.Max(2, Mathf.RoundToInt(arc / 5.4f)); var ring = Group("圆环 " + r); ring.SetParent(g);
                for (int i = 0; i < n; i++) { var s = Cloud(ring, "S", c.x, c.y - r, "Ring_" + k); var m = s.gameObject.AddComponent<MovingSolid>(); m.mode = MovingSolid.Mode.Orbit; m.center = c - Vector2.up * .15f; m.radius = r; m.angle = -40 + 80f * (i + .5f) / n; m.speed = (k % 2 == 0 ? 1 : -1) * 1.2f / r * Mathf.Rad2Deg; m.halfArc = 40; m.tilt = .2f; m.body = s.GetComponentInChildren<SpriteRenderer>(); }
                k++;
            }
            Cloud(g, "M", 166, 52.6f); var w = New<PaintWell>(g, "补满颜料", new Vector2(166, 53.2f)); w.size = new Vector2(5, 2); w.fillTo = 3;
            var hint = Hint(g, "Whirl", 162, 56.6f, 9); var pk = New<WhirlPickup>(g, "旋风", new Vector2(166, 53.9f)); pk.showAfter = hint.gameObject; pk.glow = Child(pk.transform, "光晕", Spr("Glow"), Vector2.zero, 5, lib.glow, 2); pk.body = Child(pk.transform, "旋风", First("Curl_Hit"), Vector2.zero, 6, lib.actor, .7f);
            pk.body.sprite = Spr("Boss_Star_1");
            Cloud(g, "S", 173.2f, 54.9f); Hidden(g, 4, 171.4f, 58.0f, MoonRect, -39);
        }

        // ---- ⑤ 天空漩涡
        static Arena Sky(StarryDirector dir)
        {
            var g = Group("⑤ 天空漩涡"); Cloud(g, "L", 150f, 52.6f); Hint(g, "Ride", 146.2f, 56.6f, 4.5f);
            // 小漩涡练习：图翻过来顺时针转，和乘坐的方向一致
            var sw = Child(g, "小漩涡", Spr("Swirl"), V2(128, 59.2f), -58, painted, 2.35f); sw.flipX = true; Turning(sw, -29);
            var a = Spline(144.4f, 54.4f, 138, 56, 132.5f, 55.6f); for (int i = 0; i <= 40; i++) { float q = (-90 - 9 * i) * Mathf.Deg2Rad; a.Add(new Vector2(128 + 3.6f * Mathf.Cos(q), 59.2f + 3.6f * Mathf.Sin(q))); } a.AddRange(Spline(126.6f, 55.6f, 121, 57.2f, 115, 57.8f, 109.8f, 57f)); Channel(g, "小漩涡", a, 7.5f, 9);
            Channel(g, "支路 · 隐藏星5", Spline(122.4f, 60.4f, 121.6f, 64, 119.4f, 67.2f, 117, 68.6f), 9, 9, 2.3f); Cloud(g, "S", 114.4f, 67.4f); Hidden(g, 5, 113.4f, 68.7f, SkyRect);
            // 空中战
            Cloud(g, "L", 104.8f, 55); Cloud(g, "M", 97, 57.6f); Cloud(g, "M", 96.6f, 53.8f); Cloud(g, "L", 88.9f, 55.4f);
            var ar = New<Arena>(g, "空中战", Vector2.zero); ar.trigger = R(86, 106.4f, 52, 62); ar.fightCam = new Vector2(97, 57.8f); ar.fightSize = 6.4f; ar.litCam = new Vector2(97, 58.6f); ar.litSize = 6.8f; Vector2 V(float x, float y) => new Vector2(x, y);
            ar.waves = new[] { new Wave { foes = new[] { shard, shard }, at = new[] { V(92.5f, 58.6f), V(101.5f, 60.0f) } }, new Wave { foes = new[] { shard, shard, shard }, at = new[] { V(90, 59.2f), V(97, 61.2f), V(103.6f, 58.8f) } } }; ar.star = Star(g, 3, V(97, 63.4f), SkyRect, 150);
            ar.walls = new[] { Box(ar.transform, "右墙", 109.4f, 110.4f, 44, 76), Box(ar.transform, "左墙", 83.9f, 84.9f, 44, 76) };
            // 大漩涡
            var c = V(40, 58); Turning(Child(g, "大漩涡", Spr("VortexBig"), c, -58, painted), -18); Cloud(g, "L", 79, 56); var well = New<PaintWell>(g, "补颜料", V(79, 56.6f)); well.size = V(7, 2); well.fillTo = 2; Hint(g, "Boost", 77, 59.6f, 5);
            dir.vortexIn = Channel(g, "进入漩涡", Spline(74.2f, 57.4f, 68, 63.5f, 59, 66.5f, 50, 64.8f, 45, 61.6f, 42.4f, 59.4f), 9, 6, 1.9f); dir.vortexCloud = Cloud(g, "M", 40, 57.2f); dir.vortexStar = Star(g, 4, V(40, 61.4f), SkyRect, 170);
            var o = new List<Vector2>(); float R0 = 2.6f, R1 = 17, turns = 4.5f; int N = 520; for (int i = 0; i <= N; i++) { float u = i / (float)N, q = (90 - 360 * turns * u) * Mathf.Deg2Rad, r = Mathf.Lerp(R0, R1, u); o.Add(c + r * new Vector2(Mathf.Cos(q), Mathf.Sin(q))); }
            o.AddRange(Spline(37, 40.7f, 28, 40.8f, 14, 44, 0, 47.4f, -12, 45.4f, -21, 35, -26.4f, 19, -28.4f, 3)); dir.vortexOut = Channel(g, "大漩涡", o, 9, 24, 1.6f); dir.vortexOut.zoomIn = 6; dir.vortexOut.zoomOut = 10.5f; dir.vortexOut.raisePitch = true; dir.vortexOut.spacing = 3.4f;
            foreach (var u in new[] { .36f, .55f, .70f, .84f }) { var p = o[(int)(u * N)]; Foe(g, shard, p.x, p.y); }
            Channel(g, "支路 · 隐藏星6", Spline(22.6f, 57, 22.2f, 62, 18, 68, 11, 71.6f, 5.4f, 73), 14, 10, 3.2f); Cloud(g, "S", 2.8f, 71.8f); Hidden(g, 6, 1.8f, 73.1f, SkyRect); Channel(g, "支路 · 回到主道", Spline(-.8f, 72.8f, -7, 71, -15.5f, 62, -23, 45, -27, 22, -28.4f, 3), 9, 18, 2f); return ar;
        }

        // ---- ⑥ 丝柏
        static WarpMesh Warp(Transform parent, string n, string sprite, int nx, int ny, int order) { var w = New<WarpMesh>(parent, n, parent.position); w.sprite = Spr(sprite); w.nx = nx; w.ny = ny; w.order = order; w.material = lib.actor; return w; }
        static Sprite[] Skins(string n, params string[] s) => s.Select(k => Spr(n + k)).ToArray();
        static void Boss(StarryDirector dir, Hud hud)
        {
            var g = Group("⑥ 丝柏"); var t = JsonUtility.FromJson<TerrainFile>(File.ReadAllText(Root + "/Art/Generated/terrain.json")).items.First(i => i.name == "B1"); Terrain(g, "B1", 2, t); Box(g, "右边界", -23.4f, -22.4f, 0, 26); Box(g, "左边界", -65.5f, -64.5f, 0, 26);
            dir.bossRect = BossRect; var b = New<Cypress>(g, "丝柏", new Vector2(-54, 0)); dir.boss = b; var T = b.transform; b.poseData = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Art/Generated/boss_poses.json");
            b.body = Warp(T, "树身", "Boss_Body", 6, 20, -2); b.halfL = Warp(T, "左半", "Boss_HalfL", 5, 16, -1); b.halfR = Warp(T, "右半", "Boss_HalfR", 5, 16, -1); b.armR = Warp(T, "右臂", "Boss_ArmR", 30, 3, -3); b.armL = Warp(T, "左臂", "Boss_ArmL", 26, 3, -4);
            b.bodySkins = Skins("Boss_Body", "", "Hit", "Calm"); b.armRSkins = Skins("Boss_ArmR", "", "Hit", "Calm"); b.armLSkins = Skins("Boss_ArmL", "", "Hit", "Calm"); b.halfLSkins = Skins("Boss_HalfL", "", "Hit"); b.halfRSkins = Skins("Boss_HalfR", "", "Hit");
            b.hollow = Child(T, "树心的空洞", Spr("Boss_Hollow"), Vector2.zero, -3, lib.actor); b.core = Child(T, "树心", Spr("Boss_Core"), new Vector2(0, 1.95f), -2, lib.actor); b.coreNormal = Spr("Boss_Core"); b.coreHit = Spr("Boss_CoreHit"); b.handR = Child(T, "右手预兆", Spr("Glow"), Vector2.zero, 4, lib.glow, 1.5f); b.handL = Child(T, "左手预兆", Spr("Glow"), Vector2.zero, 4, lib.glow, 1.5f);
            b.starDim = Spr("Boss_Star_0"); b.starLit = Spr("Boss_Star_1"); b.stars = Enumerable.Range(0, 5).Select(i => Child(T, "星光" + i, b.starDim, Vector2.zero, 0, lib.actor)).ToArray(); b.vines = Enumerable.Range(0, 5).Select(i => Child(T, "枝条" + i, Spr("Boss_Star_Vine"), Vector2.zero, 1, lib.actor)).ToArray(); b.starGlow = Enumerable.Range(0, 5).Select(i => Child(T, "星光晕" + i, Spr("Glow"), Vector2.zero, 2, lib.glow, 1.0f)).ToArray();
            b.rootSprites = Enumerable.Range(0, 3).Select(i => Spr("Root_" + i)).ToArray(); b.bladeDull = Spr("Blade_0"); b.bladeLit = Spr("Blade_1"); b.sweep = Child(T, "横扫残影", Spr("Sweep"), Vector2.zero, 6, lib.actor); b.freeStar = Child(T, "飞星", Spr("Star_Lit"), Vector2.zero, 14, lib.actor); b.freeStar.enabled = false;
            b.trunk = Box(T, "树干", -55.55f, -52.45f, 0, 5, false); b.trunk.soft = true; b.walls = new[] { Box(T, "左墙", -63, -62, 0, 24), Box(T, "右墙", -38, -37, 0, 24) };
            b.parts = Enum.GetValues(typeof(BossPart.Kind)).Cast<BossPart.Kind>().Select(k => { var p = New<BossPart>(T, "部位 " + k, T.position); p.kind = k; return p; }).ToArray();
            b.updraft = Wind(T, "落叶后的上升气流", R(-49, -47.3f, 0, 8.2f), new Vector2(0, 9), 10); b.updraft.on = false; b.suck = Wind(T, "吸向树干的气流", R(-56, -36, 0, 5.4f), new Vector2(-4, 0), 18); b.suck.on = false; b.suck.size = new Vector2(12, 5.4f);
            b.star = Star(g, 5, new Vector2(-49.5f, 11.4f), BossRect, 60); b.star.dim.color = new Color(1, 1, 1, .8f);
            var bar = new GameObject("丝柏血条"); bar.transform.SetParent(hud.transform, false); bar.transform.localPosition = new Vector3(5.0f, -9.45f, 0); bar.transform.localScale = Vector3.one * .84f; Child(bar.transform, "底", Spr("Hud_Boss_Off"), Vector2.zero, 100, lib.actor); b.barFill = Child(bar.transform, "血量", Spr("Hud_Boss_On"), Vector2.zero, 101, lib.actor).transform; b.bar = bar;
        }

        // ---- ⑦ 收笔
        static void Finale(StarryDirector dir)
        {
            var c = new Vector2(-59.1f + 15.36f, -1.11f + 12.352f); var e = New<Ending>(null, "⑦ 收笔", c); dir.ending = e; e.boss = dir.boss; e.music = dir.music; e.center = c; var T = e.transform;
            e.wall = Child(T, "墙", Spr("White"), Vector2.zero, 60, lib.actor, 200); e.pano = Child(T, "全景画", Spr("Pano"), Vector2.zero, 61, panoMat); e.stars = Enumerable.Range(0, 11).Select(i => Child(T, "画里的星" + i, Spr("PanoStar_" + i.ToString("00")), Vector2.zero, 62, lib.actor)).ToArray();
            e.frame = Child(T, "画框", Spr("Pano_Frame"), Vector2.zero, 66, lib.actor); e.title = Child(T, "作品名", Spr("Title"), new Vector2(0, -16.1f), 67, lib.actor, 2f); e.hint = Child(T, "重新开始", Spr("Hint_Restart"), new Vector2(0, -19.0f), 67, lib.actor, 1.7f);
        }

        // ---- 镜头与界面
        static void Interface(Game game, StarryDirector dir, out Hud hud)
        {
            var rig = new GameObject("镜头").AddComponent<CameraRig>(); rig.transform.position = new Vector3(0, 3.6f, -10); var cam = rig.gameObject.AddComponent<Camera>(); rig.gameObject.tag = "MainCamera"; rig.gameObject.AddComponent<AudioListener>();
            cam.orthographic = true; cam.orthographicSize = 5.2f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.12f, .14f, .19f); cam.nearClipPlane = .1f; cam.farClipPlane = 50; rig.cam = cam; game.cam = rig;
            hud = new GameObject("界面").AddComponent<Hud>(); hud.transform.SetParent(rig.transform, false); hud.cam = cam; game.hud = hud; hud.hpOn = Spr("Hud_Hp_On"); hud.hpOff = Spr("Hud_Hp_Off"); hud.paintOn = Spr("Hud_Paint_On"); hud.paintOff = Spr("Hud_Paint_Off"); var h = hud;
            hud.hp = Enumerable.Range(0, 5).Select(i => Child(h.transform, "生命" + i, h.hpOn, new Vector2(.2f + i * .50f, -.05f), 100, lib.actor)).ToArray(); hud.paint = Enumerable.Range(0, 3).Select(i => Child(h.transform, "颜料" + i, h.paintOff, new Vector2(i * .72f, -.62f), 100, lib.actor)).ToArray();
            var pm = new GameObject("暂停菜单").AddComponent<PauseMenu>(); pm.transform.SetParent(rig.transform, false); pm.cam = cam; game.pause = pm; pm.shade = Child(pm.transform, "遮罩", Spr("White"), Vector2.zero, 200, lib.actor); pm.shade.color = new Color(.05f, .07f, .14f, .72f);
            SpriteRenderer L(string n, float y, float s) => Child(pm.transform, n, Spr("Hint_" + n), new Vector2(0, y), 201, lib.actor, s); pm.title = L("Paused", 2.4f, 1.25f); pm.resume = L("Resume", 1.0f, .9f); pm.motion = L("MotionOn", 0f, .9f); pm.sound = L("SoundOn", -1f, .9f); pm.restart = L("Restart", -2f, .9f); pm.motionOn = Spr("Hint_MotionOn"); pm.motionOff = Spr("Hint_MotionOff"); pm.soundOn = Spr("Hint_SoundOn"); pm.soundOff = Spr("Hint_SoundOff");
        }
    }
}
