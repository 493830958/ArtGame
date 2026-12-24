using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ArtGame.EditorTools;

namespace ArtGame.StarryNight.EditorTools
{
    /// <summary>从素材清单生成素材库、窗影预制体和“沉睡的村庄”场景。单位：1 = 关卡单位，地面 y = 0。</summary>
    public static class VillageBuilder
    {
        const string Root = "Assets/Levels/01_StarryNight", ScenePath = Root + "/Scenes/Village.unity", ShadePath = Root + "/Prefabs/WindowShade.prefab";
        const float CamMid = 36f, CamTravel = 72f;
        static ClipLibrary lib, levelLib; static Material painted, sky, far, near, mid, grass;

        [MenuItem("ArtGame/01 星月夜/重建素材库")] public static void BuildLibraryMenu() { BuildLibrary(); }

        [MenuItem("ArtGame/01 星月夜/重建村庄场景（覆盖手动修改）")]
        static void Menu()
        {
            if (EditorUtility.DisplayDialog("重建村庄场景", "会重新生成 Village.unity，你在场景里手动做的修改会丢失。继续吗？", "重建", "取消")) Build();
        }

        public static void Build()
        {
            BuildLibrary(); BuildShade(); BuildScene();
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
        static Material Mat(string n, System.Action<Material> f) => ArtKit.Mat(Root, n, "ArtGame/Painted", f);

        static void BuildLibrary()
        {
            lib = ArtKit.Library(ArtKit.Common, "CommonClips"); levelLib = ArtKit.Library(Root, "StarryNightClips"); painted = lib.painted;
            sky = Mat("PaintedSky", m => { m.SetFloat("_Flow", 1); m.EnableKeyword("_FLOW"); m.SetTexture("_FlowTex", Tex("SkyFlow")); });
            far = Mat("PaintedFar", m => m.SetFloat("_Fog", .30f));
            near = Mat("PaintedNear", m => m.SetFloat("_Fog", .20f));
            mid = Mat("PaintedVillage", m => { m.SetFloat("_Fog", .26f); m.SetColor("_FogColor", new Color(.11f, .20f, .42f)); });
            grass = Mat("PaintedGrass", m => { m.SetFloat("_Fog", .35f); m.SetColor("_FogColor", new Color(.05f, .08f, .17f)); });
            AssetDatabase.SaveAssets();
        }

        static void BuildShade()
        {
            var g = new GameObject("WindowShade"); var w = g.AddComponent<WindowShade>();
            w.body = Child(g.transform, "Body", levelLib.clips.First(c => c.name == "Shade_Walk").frames[0].sprite, Vector2.zero, 2, lib.actor);
            w.eyeGlow = Child(g.transform, "EyeGlow", Spr("Glow"), new Vector2(0, 1.75f), 3, lib.glow); w.eyeGlow.transform.localScale = Vector3.one * 1.1f; w.eyeGlow.enabled = false;
            PrefabUtility.SaveAsPrefabAsset(g, ShadePath); Object.DestroyImmediate(g);
        }

        // ---------------------------------------------------------------- 场景
        static SpriteRenderer Child(Transform parent, string n, Sprite s, Vector2 p, int order, Material m, float scale = 1)
        {
            var g = new GameObject(n); g.transform.SetParent(parent, false); g.transform.localPosition = p; g.transform.localScale = Vector3.one * scale;
            var r = g.AddComponent<SpriteRenderer>(); r.sprite = s; r.sortingOrder = order; r.sharedMaterial = m; return r;
        }
        static Solid Box(Transform parent, string n, float x0, float x1, float y0, float y1, bool oneWay = false)
        {
            var g = new GameObject(n); g.transform.SetParent(parent, false); g.transform.position = new Vector3((x0 + x1) / 2, (y0 + y1) / 2);
            var b = g.AddComponent<BoxCollider2D>(); b.size = new Vector2(x1 - x0, y1 - y0); var s = g.AddComponent<Solid>(); s.oneWay = oneWay; return s;
        }
        static LitWindow Lit(SpriteRenderer r, float a = 1) { var l = r.gameObject.AddComponent<LitWindow>(); l.r = r; l.alpha = a; return l; }
        static Transform Group(string n) => new GameObject(n).transform;

        /// <summary>按图宽自动算出视差系数，保证镜头从头走到尾都铺得满。</summary>
        static Parallax Layer(Transform parent, string n, Material m, int order, float y, bool cover = false)
        {
            var r = Child(parent, n, Spr(n), new Vector2(CamMid, y), order, m); var p = r.gameObject.AddComponent<Parallax>();
            p.factor = Mathf.Max(.03f, (r.sprite.bounds.size.x - 24f) / CamTravel); p.factorY = cover ? .06f : .82f; p.home = new Vector2(CamMid, y); p.refCam = new Vector2(CamMid, 3.6f); p.cover = cover; return p;
        }

        static void BuildScene()
        {
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Game"); var game = root.AddComponent<Game>(); game.lib = lib; game.levelLib = levelLib; game.input = root.AddComponent<GameInput>(); game.world = root.AddComponent<WorldColor>(); game.world.noise = Tex("RevealNoise");

            // ---- 背景
            var bg = Group("背景（视差）");
            Layer(bg, "Sky", sky, -100, 4.6f, true);
            Layer(bg, "Ridge_Far", far, -90, -.9f); Layer(bg, "Ridge_Near", near, -80, -.9f);
            var v = Layer(bg, "Village", mid, -70, .45f); var vl = Child(v.transform, "Village_Lit", Spr("Village_Lit"), Vector2.zero, -69, painted); Lit(vl, .85f);

            // ---- 地面
            var ground = Group("地面与平台");
            Child(ground, "Ground_0", Spr("Ground_0"), new Vector2(-10, 0), -20, painted); Child(ground, "Ground_1", Spr("Ground_1"), new Vector2(36, 0), -20, painted);
            Box(ground, "地面", -12, 84, -3, 0); Box(ground, "左边界", -7, -6, 0, 14); Box(ground, "右边界", 79, 80, 0, 14);

            // ---- 房屋：屋脊是可站立的平台
            Cottage(ground, "A", 25f, 8f, 4.0f, new[] { -2.4f, 2.3f }); Cottage(ground, "B", 37f, 9f, 4.7f, new[] { -3.0f, -.6f, 3.1f }); Cottage(ground, "C", 50.8f, 6.5f, 5.6f, new[] { -1.7f, 1.8f });
            Child(ground, "烟囱", Spr("Prop_Chimney"), new Vector2(26.8f, 4.0f), -41, painted); Box(ground, "烟囱碰撞", 26.28f, 27.32f, 4.0f, 5.1f);

            // ---- 道具
            Prop(ground, "Prop_Wall", 6.5f); Box(ground, "石墙碰撞", 5.9f, 7.1f, 0, 1.2f);
            Prop(ground, "Prop_Crates", 19.4f); Box(ground, "木箱下层", 18.45f, 20.35f, 0, .85f); Box(ground, "木箱上层", 18.9f, 19.75f, .85f, 1.62f);
            Prop(ground, "Prop_Crates", 45.2f); Box(ground, "木箱下层2", 44.25f, 46.15f, 0, .85f); Box(ground, "木箱上层2", 44.7f, 45.55f, .85f, 1.62f);
            foreach (var x in new[] { -3.2f, 10.2f, 31f, 42.8f, 57.4f, 72.6f, 77.4f }) Prop(ground, "Prop_Bush", x, -42);
            var fence = Prop(ground, "Prop_Fence", 55.2f, -14); var fb = fence.gameObject.AddComponent<Breakable>(); fb.solid = Box(fence.transform, "栅栏碰撞", 54.65f, 55.75f, 0, 2.2f);

            // ---- 教堂与主线星
            var ch = Child(ground, "Church", Spr("Church"), new Vector2(65.2f, 0), -60, painted); Lit(Child(ch.transform, "Church_Lit", Spr("Church_Lit"), Vector2.zero, -59, painted));
            foreach (var q in new[] { (-.10f, .5f), (-.10f, .28f), (.135f, .2f), (.335f, .2f) }) Lit(Child(ch.transform, "窗光", Spr("Glow"), new Vector2(q.Item1 * 6.4f, q.Item2 * 6.4f - .2f), -58, lib.glow, .9f), .30f).r.color = new Color(1, .78f, .3f, 0);
            var star = new GameObject("主线星1").AddComponent<MainStar>(); star.transform.position = new Vector3(64.56f, 8.75f);
            star.glow = Child(star.transform, "光晕", Spr("Glow"), Vector2.zero, -57, lib.glow, 4.2f); star.dim = Child(star.transform, "熄灭", Spr("Star_Dim"), Vector2.zero, -56, lib.actor, 1.35f); star.lit = Child(star.transform, "点亮", Spr("Star_Lit"), Vector2.zero, -55, lib.actor, 1.35f);
            var hs = new GameObject("隐藏星1").AddComponent<HiddenStar>(); hs.transform.position = new Vector3(60.2f, 8.5f); hs.glow = Child(hs.transform, "光晕", Spr("Glow"), Vector2.zero, 4, lib.glow, 1.6f); hs.lit = Child(hs.transform, "星", Spr("Star_Lit"), Vector2.zero, 5, lib.actor, .62f);

            // ---- 前景草叶
            var fg = Group("前景草叶"); var rnd = new System.Random(4); int gi = 0;
            for (float x = -14; x < 100; x += 5.2f + (float)rnd.NextDouble() * 5f)
            {
                var r = Child(fg, "Grass", Spr("Grass_" + gi++ % 3), new Vector2(x, -1.95f), 30, grass, 1.1f); r.flipX = rnd.Next(2) == 0; var p = r.gameObject.AddComponent<Parallax>(); p.factor = 1.22f; p.factorY = 1.1f; p.home = new Vector2(x, -1.95f); p.refCam = new Vector2(CamMid, 3.6f);
            }

            // ---- 角色
            var pl = new GameObject("主角").AddComponent<Player>(); pl.transform.position = Vector3.zero; pl.body = Child(pl.transform, "Body", lib.clips.First(c => c.name == "Hero_Idle").frames[0].sprite, Vector2.zero, 10, lib.actor); game.player = pl;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShadePath); var en = Group("敌人");
            foreach (var p in new[] { new Vector2(14.5f, 0), new Vector2(34.5f, 0), new Vector2(38.5f, 4.7f) }) { var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, sc); g.transform.position = p; g.transform.SetParent(en, true); g.GetComponent<WindowShade>().sightRange = 7f; }

            // ---- 广场战斗
            var ar = new GameObject("教堂广场").AddComponent<Arena>(); ar.shadePrefab = prefab; ar.star = star; game.goal = ar;
            ar.walls = new[] { Box(ar.transform, "左墙", ar.left - 1, ar.left, 0, 16), Box(ar.transform, "右墙", ar.right, ar.right + 1, 0, 16) };

            // ---- 操作提示
            var hi = Group("操作提示");
            Hint(hi, "Move", .6f, 3.1f, 3.4f); Hint(hi, "Jump", 6.4f, 3.4f, 3.2f); Hint(hi, "Attack", 12.6f, 3.9f, 4.0f); Hint(hi, "Dash", 52.6f, 3.4f, 3.6f); Hint(hi, "Cast", 65.5f, 6.9f, 8.0f).hideCleared = true; var e = Hint(hi, "End", 65.5f, 4.2f, 30f); e.needCleared = true;

            // ---- 镜头与界面
            var rig = new GameObject("镜头").AddComponent<CameraRig>(); rig.transform.position = new Vector3(0, 3.6f, -10); var cam = rig.gameObject.AddComponent<Camera>(); rig.gameObject.tag = "MainCamera"; rig.gameObject.AddComponent<AudioListener>();
            cam.orthographic = true; cam.orthographicSize = 5.2f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.12f, .14f, .19f); cam.nearClipPlane = .1f; cam.farClipPlane = 50; rig.cam = cam; game.cam = rig;
            var hud = new GameObject("界面").AddComponent<Hud>(); hud.transform.SetParent(rig.transform, false); hud.cam = cam; game.hud = hud; hud.hpOn = Spr("Hud_Hp_On"); hud.hpOff = Spr("Hud_Hp_Off"); hud.paintOn = Spr("Hud_Paint_On"); hud.paintOff = Spr("Hud_Paint_Off");
            hud.hp = Enumerable.Range(0, 5).Select(i => Child(hud.transform, "生命" + i, hud.hpOn, new Vector2(.2f + i * .50f, -.05f), 100, lib.actor)).ToArray(); hud.paint = Enumerable.Range(0, 3).Select(i => Child(hud.transform, "颜料" + i, hud.paintOff, new Vector2(i * .72f, -.62f), 100, lib.actor)).ToArray();
            EditorSceneManager.SaveScene(sc, ScenePath);
        }

        static void Cottage(Transform parent, string k, float x, float w, float top, float[] win)
        {
            var c = Child(parent, "Cottage_" + k, Spr("Cottage_" + k), new Vector2(x, 0), -40, painted); Lit(Child(c.transform, "Lit", Spr("Cottage_" + k + "_Lit"), Vector2.zero, -39, painted));
            foreach (var q in win) Lit(Child(c.transform, "窗光", Spr("Glow"), new Vector2(q, 1.45f), -38, lib.glow, 1.1f), .32f).r.color = new Color(1, .78f, .3f, 0);
            Box(c.transform, "屋脊", x - w / 2, x + w / 2, top - .3f, top, true);
        }
        static SpriteRenderer Prop(Transform parent, string n, float x, int order = -15) => Child(parent, n, Spr(n), new Vector2(x, 0), order, painted);
        static Hint Hint(Transform parent, string n, float x, float y, float range) { var r = Child(parent, "Hint_" + n, Spr("Hint_" + n), new Vector2(x, y), 50, lib.actor, .82f); r.color = new Color(1, 1, 1, 0); var h = r.gameObject.AddComponent<Hint>(); h.r = r; h.range = range; return h; }
    }
}
