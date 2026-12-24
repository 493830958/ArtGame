using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ArtGame.StarryNight.Tests
{
    /// <summary>逐帧模拟输入，按关卡方案核对数值，并完整跑通村庄切片。
    /// 设置环境变量 STARRY_SHOTS 为目录时，会保存关键画面截图。</summary>
    public class VillageTests
    {
        Game g; Player p; Arena Arena => (Arena)g.goal;

        [UnitySetUp]
        public IEnumerator Load()
        {
            SceneManager.LoadScene("Village"); yield return null;
            g = Game.I; g.manual = true; p = g.player; yield return null;
            Run(60);                                    // 等开场“草稿 → 上色”播完
            Assert.AreEqual(Player.State.Normal, p.Current);
        }

        void Run(int n, float x = 0, bool held = false) { for (int i = 0; i < n; i++) g.Step(new InputFrame { x = x, jumpHeld = held }); }
        void Do(InputFrame f) { g.Step(f); }
        bool Until(Func<bool> ok, int max, Func<InputFrame> f) { for (int i = 0; i < max; i++) { if (ok()) return true; g.Step(f()); } return ok(); }
        void Put(float x, float y = 0) { p.pos = p.prev = new Vector2(x, y); g.Step(default); g.cam.Snap(); }
        static void ClearShades() { foreach (var w in UnityEngine.Object.FindObjectsByType<WindowShade>(FindObjectsSortMode.None)) w.gameObject.SetActive(false); }
        static WindowShade[] Shades => Entity.All.OfType<WindowShade>().Where(w => w.Alive).ToArray();

        IEnumerator Shot(string name)
        {
            var dir = Environment.GetEnvironmentVariable("STARRY_SHOTS"); if (string.IsNullOrEmpty(dir)) yield break;
            yield return null;
            var rt = new RenderTexture(1920, 1080, 24); var c = g.cam.cam; c.targetTexture = rt; c.aspect = 16f / 9; g.Sync(1); g.hud.Refresh(); c.Render();
            RenderTexture.active = rt; var t = new Texture2D(1920, 1080, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); t.Apply(); RenderTexture.active = null; c.targetTexture = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG()); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(t);
        }

        [UnityTest] public IEnumerator 跳跃高度和滞空符合方案()
        {
            ClearShades(); float top = 0; int air = 0; float x0 = p.pos.x;
            Do(new InputFrame { x = 1, jump = true, jumpHeld = true }); air++;
            while (!p.Grounded && air < 200) { top = Mathf.Max(top, p.pos.y); Do(new InputFrame { x = 1, jumpHeld = true }); air++; }
            Assert.AreEqual(3.2f, top, .1f); Assert.AreEqual(42, air, 2); Assert.AreEqual(4.8f, p.pos.x - x0, .4f);
            Run(20); float low = 0; Do(new InputFrame { jump = true, jumpHeld = true }); Run(3, 0, true); for (int i = 0; i < 60; i++) { low = Mathf.Max(low, p.pos.y); Run(1); }
            Assert.Less(low, 2.0f, "短按应当跳得更低"); yield return null;
        }

        [UnityTest] public IEnumerator 冲刺距离与冷却符合方案()
        {
            ClearShades(); float x0 = p.pos.x; Do(new InputFrame { dash = true }); Run(10); Assert.AreEqual(4.5f, p.pos.x - x0, .05f);
            float x1 = p.pos.x; Do(new InputFrame { dash = true }); Run(6); Assert.AreEqual(x1, p.pos.x, .01f, "冷却中不能冲刺");
            Run(40); Put(0); Do(new InputFrame { dash = true }); Run(12); Assert.Greater(p.pos.x, 4.4f); yield return null;
        }

        [UnityTest] public IEnumerator 三连击正好打倒一个窗影()
        {
            ClearShades(); var w = Spawn(1.8f); int hp = w.Hp; Assert.AreEqual(4, hp); int ticks = 0;
            while (w.Alive && ticks < 90) { Do(new InputFrame { attack = ticks % 6 == 0 }); ticks++; if (ticks == 9) yield return Shot("t_combo1"); }
            Assert.IsFalse(w.Alive, "1+1+2 应当打完 4 点生命"); Assert.AreEqual(2, p.ComboStage); yield return Shot("t_combo3");
            for (int i = 0; i < 12; i++) Run(1); yield return Shot("t_break"); Run(60); Assert.IsTrue(g.world.IsRevealed(new Vector2(p.pos.x + 1.8f, 1)), "击败处应当恢复颜色");
        }

        WindowShade Spawn(float x) { var o = UnityEngine.Object.Instantiate(Arena.shadePrefab, new Vector3(p.pos.x + x, 0, 0), Quaternion.identity); g.Step(default); return o.GetComponent<WindowShade>(); }

        [UnityTest] public IEnumerator 窗影扑击会受伤_冲刺可以躲开()
        {
            ClearShades(); var w = Spawn(3f); yield return null; int n = 0;
            while (w.Current != WindowShade.State.Tell && n++ < 200) Run(1);
            int tell = 0; while (w.Current == WindowShade.State.Tell) { Run(1); if (++tell == 25) yield return Shot("t_tell"); }
            Assert.AreEqual(30, tell, 2, "预兆应为 30 帧"); while (w.Current == WindowShade.State.Lunge) Run(1);
            Assert.AreEqual(4, p.Hp); Run(5); yield return Shot("t_hurt");
            Run(90); n = 0; while (w.Current != WindowShade.State.Lunge && n++ < 400) Run(1);
            float side = Mathf.Sign(w.pos.x - p.pos.x); Do(new InputFrame { x = side, dash = true }); Run(5, side); yield return Shot("t_dodge"); Run(20);
            Assert.AreEqual(4, p.Hp, "冲刺应当躲开"); Assert.AreEqual(-side, Mathf.Sign(w.pos.x - p.pos.x), "应当冲到它背后");
        }

        [UnityTest] public IEnumerator 栅栏挡路_冲刺撞开()
        {
            ClearShades(); Put(53f); Run(40, 1); Assert.Less(p.pos.x, 54.66f); yield return Shot("t_fence");
            Do(new InputFrame { x = 1, dash = true }); Run(9, 1); yield return Shot("t_fence_break"); Run(8, 1); Assert.Greater(p.pos.x, 55.8f);
        }

        [UnityTest] public IEnumerator 屋顶路线能走通并拿到隐藏星()
        {
            ClearShades(); Put(17f);
            Jump(1, 18.2f); Assert.AreEqual(.85f, p.pos.y, .02f, "木箱下层"); Jump(1, 19.2f); Assert.AreEqual(1.62f, p.pos.y, .02f, "木箱上层");
            Jump(1, 22.6f); Assert.AreEqual(4.0f, p.pos.y, .02f, "房 A 屋顶"); yield return Shot("t_roof");
            Until(() => p.pos.x > 25.5f, 60, () => new InputFrame { x = 1 }); Jump(1, 28.3f); Assert.AreEqual(4.0f, p.pos.y, .02f, "越过烟囱");
            Until(() => p.pos.x > 28.8f, 60, () => new InputFrame { x = 1 }); Jump(1, 33.4f); Assert.AreEqual(4.7f, p.pos.y, .02f, "房 B 屋顶");
            Until(() => p.pos.x > 41.2f, 200, () => new InputFrame { x = 1 }); Jump(1, 48.5f, true); Assert.AreEqual(5.6f, p.pos.y, .02f, "房 C 屋顶：跳跃加冲刺");
            Until(() => p.pos.x > 53.8f, 200, () => new InputFrame { x = 1 }); HiddenStar.Collected = 0; Jump(1, 60f, true, () => HiddenStar.Collected > 0); Assert.AreEqual(1, HiddenStar.Collected, "隐藏星"); yield return Shot("t_hidden");
        }

        /// <summary>跳起并朝目标横坐标移动，落地为止；dash 为真时在最高点附近冲刺。</summary>
        void Jump(int dir, float x, bool dash = false, Func<bool> stop = null)
        {
            Do(new InputFrame { x = dir, jump = true, jumpHeld = true }); int n = 0; bool dashed = false;
            while (n++ < 160 && !(p.Grounded && n > 3) && !(stop != null && stop()))
            {
                bool d = dash && !dashed && p.VelY < 4f; dashed |= d; Do(new InputFrame { x = p.pos.x * dir < x * dir ? dir : 0, jumpHeld = true, dash = d });
            }
        }

        [UnityTest] public IEnumerator 窗影不会隔着石墙伤人()
        {
            ClearShades(); Put(5.4f); Spawn(2.3f); Run(600); Assert.AreEqual(p.maxHp, p.Hp); yield return null;
        }

        [UnityTest] public IEnumerator 倒下后从检查点重来()
        {
            ClearShades(); Put(31); int n = 0; while (p.Hp > 0 && n++ < 20) { p.TakeDamage(1, -1); Run(80); if (p.Hp == 1) { p.TakeDamage(1, -1); Run(50); yield return Shot("t_down1"); Run(28); yield return Shot("t_down2"); } }
            Run(120); Assert.AreEqual(Player.State.Normal, p.Current); Assert.AreEqual(p.maxHp, p.Hp); Assert.AreEqual(30f, p.pos.x, 3f);
        }

        /// <summary>会躲、会打的简单机器人，从起点一直打到星星点亮。</summary>
        [UnityTest] public IEnumerator 完整流程_从起点到点亮星星()
        {
            yield return Shot("01_start"); int n = 0, minHp = 5, wave = 0; bool s1 = false, s2 = false;
            while (Arena.Current != ArtGame.StarryNight.Arena.State.Lighting && n++ < 60 * 150)
            {
                Do(Bot()); minHp = Mathf.Min(minHp, p.Hp);
                if (!s1 && p.pos.x > 12.4f) { s1 = true; yield return Shot("02_first_shade"); }
                if (!s2 && p.pos.x > 31f) { s2 = true; yield return Shot("03_street"); }
                if (Arena.Wave > wave && Arena.Current == ArtGame.StarryNight.Arena.State.Fighting) { wave = Arena.Wave; for (int i = 0; i < 70; i++) Do(Bot()); yield return Shot("04_wave" + wave); }
            }
            Assert.AreEqual(ArtGame.StarryNight.Arena.State.Lighting, Arena.Current, $"应当打赢两波；停在 x={p.pos.x:0.0} y={p.pos.y:0.0}，生命 {p.Hp}，状态 {p.Current}，场地 {Arena.Current}/{Arena.Wave}，剩余 {string.Join(" ", Shades.Select(w => $"{w.pos.x:0.0},{w.pos.y:0.0}:{w.Current}"))}"); Debug.Log($"[Bot] {n / 60f:0.0} 秒，最低生命 {minHp}，颜料 {p.Paint}");
            Run(40 + 25); yield return Shot("05_star_a"); Run(60); yield return Shot("05_star_b"); Assert.IsTrue(Arena.star.IsLit); Assert.AreEqual(p.maxHp, p.Hp);
            Run(300); yield return Shot("06_restored"); Assert.AreEqual(ArtGame.StarryNight.Arena.State.Cleared, Arena.Current); Assert.IsTrue(g.world.IsRevealed(Vector2.zero), "颜色应当漫过整座村庄");
            Until(() => p.pos.x < 28f, 60 * 12, () => new InputFrame { x = -1, jump = g.TickCount % 25 == 0, jumpHeld = true }); Run(60); yield return Shot("07_walk_back");
        }

        InputFrame Bot()
        {
            var f = new InputFrame { jumpHeld = true }; WindowShade near = null;
            foreach (var w in Shades) if (Mathf.Abs(w.pos.y - p.pos.y) < 1.6f && Mathf.Abs(w.pos.x - p.pos.x) < 9 && (near == null || Mathf.Abs(w.pos.x - p.pos.x) < Mathf.Abs(near.pos.x - p.pos.x))) near = w;
            foreach (var w in Shades) if (w.Current == WindowShade.State.Lunge && Mathf.Abs(w.pos.x - p.pos.x) < 4 && Mathf.Sign(p.pos.x - w.pos.x) == w.Facing) { f.x = -w.Facing; f.dash = true; return f; }
            if (near != null)
            {
                float d = near.pos.x - p.pos.x; if (near.Current == WindowShade.State.Rise) return f;
                if (Mathf.Abs(d) > 1.9f) { f.x = Mathf.Sign(d); f.jump = p.Grounded && p.Current == Player.State.Normal && Mathf.Abs(p.pos.x - lastX) < .01f && g.TickCount % 10 == 0; } else { if (p.Current == Player.State.Normal && Mathf.Sign(d) != p.Facing) f.x = Mathf.Sign(d); f.attack = g.TickCount % 5 == 0; }
                if (p.Paint > 0 && Arena.Wave > 1 && Mathf.Abs(d) > 3f && Mathf.Abs(d) < 7f && Mathf.Sign(d) == p.Facing) f.cast = g.TickCount % 40 == 0;
                lastX = p.pos.x;
                return f;
            }
            if (Arena.Current == ArtGame.StarryNight.Arena.State.Waiting || p.pos.x < 58) f.x = 1;
            if (p.pos.x > 53.5f && p.pos.x < 55 && f.x > 0) f.dash = true;
            else if (p.Grounded && f.x > 0 && Mathf.Abs(p.pos.x - lastX) < .01f) f.jump = true;   // 被挡住就跳
            lastX = p.pos.x; return f;
        }
        float lastX;
    }
}
