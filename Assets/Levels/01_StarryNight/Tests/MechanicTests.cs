using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ArtGame.StarryNight.Tests
{
    /// <summary>按关卡方案核对动作、敌人和机关的数值。</summary>
    public class MechanicTests : LevelTest
    {
        void Ready(bool whirl = false) { Armed(whirl); ClearFoes(); }
        GameObject Prefab<T>() where T : Component => dir.arenas.SelectMany(a => a.waves).SelectMany(w => w.foes).First(f => f.GetComponent<T>());
        T Foe<T>(float dx, float dy = 0) where T : Component => Spawn(Prefab<T>(), dx, dy).GetComponent<T>();

        [UnityTest] public IEnumerator 跳跃高度和滞空符合方案()
        {
            Ready(); float top = 0; int air = 0; float x0 = p.pos.x;
            Do(new InputFrame { x = 1, jump = true, jumpHeld = true }); air++;
            while (!p.Grounded && air < 200) { top = Mathf.Max(top, p.pos.y); Do(new InputFrame { x = 1, jumpHeld = true }); air++; }
            Assert.AreEqual(3.2f, top, .1f); Assert.AreEqual(34, air, 2); Assert.AreEqual(4.0f, p.pos.x - x0, .3f);
            Run(20); float low = 0; Do(new InputFrame { jump = true, jumpHeld = true }); Run(3, 0, true); for (int i = 0; i < 60; i++) { low = Mathf.Max(low, p.pos.y); Run(1); }
            Assert.Less(low, 2.0f, "短按应当跳得更低"); yield return null;
        }

        [UnityTest] public IEnumerator 起跑加速_停步立刻停()
        {
            Ready(); float x0 = p.pos.x; Run(1, 1); Assert.Less(p.pos.x - x0, .04f, "第一帧应当慢"); Run(4, 1); float x1 = p.pos.x; Run(1, 1); Assert.AreEqual(7 / 60f, p.pos.x - x1, .002f, "5 帧后应当全速");
            Run(20, 1); x1 = p.pos.x; Run(1); Assert.AreEqual(x1, p.pos.x, .001f, "松开就停"); Do(new InputFrame { x = 1, jump = true, jumpHeld = true }); x1 = p.pos.x; Run(1, 1, true); Assert.AreEqual(7 / 60f, p.pos.x - x1, .002f, "空中立刻全速"); yield return null;
        }

        [UnityTest] public IEnumerator 原地攻击不前移_按着方向才迈步()
        {
            float Combo(float x) { Ready(); Put(3); Run(40); float a = p.pos.x; for (int i = 0; i < 60; i++) Do(new InputFrame { x = x, attack = i % 6 == 0 && i < 24 }); Assert.AreEqual(2, p.ComboStage, "应当打完三下"); return p.pos.x - a; }
            Assert.AreEqual(0, Combo(0), .001f, "原地三连击不应移动");
            Ready(); Put(3); Run(40); float x0 = p.pos.x; Do(new InputFrame { x = 1, attack = true }); Run(8, 1); Assert.AreEqual(.4f, p.pos.x - x0, .02f, "按着方向应当迈一步");
            Put(3); Run(40); x0 = p.pos.x; Do(new InputFrame { x = -1, attack = true }); Run(8, -1); Assert.AreEqual(-.4f, p.pos.x - x0, .02f, "向左也一样"); yield return null;
        }

        /// <summary>落地、脚步和影子连拍，画面检查用。</summary>
        [UnityTest] public IEnumerator 跑跳反馈连拍()
        {
            Ready(); Put(3); Run(10); yield return Shot("feel_idle", 960, 540); for (int i = 0; i < 12; i++) { Run(2, 1); yield return Shot("feel_run" + i.ToString("00"), 960, 540); }
            Do(new InputFrame { x = 1, jump = true, jumpHeld = true }); for (int i = 0; i < 24; i++) { Run(2, 1, true); yield return Shot("feel_jump" + i.ToString("00"), 960, 540); }
            for (int i = 0; i < 6; i++) { Run(2); yield return Shot("feel_stop" + i.ToString("00"), 960, 540); }
            Put(3); Run(10); Do(new InputFrame { jump = true, jumpHeld = true }); Run(31, 0, true); for (int i = 0; i < 8; i++) { yield return Shot("feel_land" + i.ToString("00"), 960, 540); Run(2); }
            Put(92, 2.2f); Run(20); yield return Shot("feel_slope", 960, 540); Run(12, 1); yield return Shot("feel_slope2", 960, 540);
        }

        [UnityTest] public IEnumerator 冲刺距离与冷却符合方案()
        {
            Ready(); float x0 = p.pos.x; Do(new InputFrame { dash = true }); Run(10); Assert.AreEqual(4.5f, p.pos.x - x0, .05f);
            float x1 = p.pos.x; Do(new InputFrame { dash = true }); Run(6); Assert.AreEqual(x1, p.pos.x, .01f, "冷却中不能冲刺");
            Run(40); Put(0); Do(new InputFrame { dash = true }); Run(12); Assert.Greater(p.pos.x, 4.4f); yield return null;
        }

        [UnityTest] public IEnumerator 旋风冲刺_距离_消耗_没学会不能用()
        {
            Ready(); p.FillPaint(3); Do(new InputFrame { whirl = true }); Run(20); Assert.AreEqual(4.5f, p.pos.x, .1f, "没学会时只是普通冲刺"); Assert.AreEqual(3, p.Paint);
            p.LearnWhirl(); Put(-4); Run(40); float x0 = p.pos.x; Do(new InputFrame { whirl = true }); Run(16); Assert.AreEqual(8f, p.pos.x - x0, .1f); Assert.AreEqual(2, p.Paint);
            for (int i = 0; i < 2; i++) { Put(-4); Run(60); Do(new InputFrame { whirl = true }); Run(20); }
            Assert.AreEqual(0, p.Paint); Put(-4); Run(60); Do(new InputFrame { whirl = true }); Run(20); Assert.AreEqual(-4f, p.pos.x, .05f, "没有颜料时用不出来"); yield return null;
        }

        [UnityTest] public IEnumerator 三连击正好打倒一个窗影()
        {
            Ready(); var w = Foe<WindowShade>(1.8f); Assert.AreEqual(4, w.Hp); int ticks = 0;
            while (w.Alive && ticks < 90) { Do(new InputFrame { attack = ticks % 6 == 0 }); ticks++; if (ticks == 9) yield return Shot("t_combo1"); }
            Assert.IsFalse(w.Alive, "1+1+2 应当打完 4 点生命"); Assert.AreEqual(2, p.ComboStage); yield return Shot("t_combo3");
            Run(12); yield return Shot("t_break"); Run(60); Assert.IsTrue(g.world.IsRevealed(new Vector2(p.pos.x + 1.8f, 1)), "击败处应当恢复颜色");
        }

        [UnityTest] public IEnumerator 窗影扑击会受伤_冲刺可以躲开()
        {
            Ready(); var w = Foe<WindowShade>(3f); yield return null; int n = 0;
            while (w.Current != WindowShade.State.Tell && n++ < 200) Run(1);
            int tell = 0; while (w.Current == WindowShade.State.Tell) { Run(1); if (++tell == 25) yield return Shot("t_tell"); }
            Assert.AreEqual(30, tell, 2, "预兆应为 30 帧"); while (w.Current == WindowShade.State.Lunge) Run(1);
            Assert.AreEqual(4, p.Hp); Run(5); yield return Shot("t_hurt");
            Run(90); n = 0; while (w.Current != WindowShade.State.Lunge && n++ < 400) Run(1);
            float side = Mathf.Sign(w.pos.x - p.pos.x); Do(new InputFrame { x = side, dash = true }); Run(5, side); yield return Shot("t_dodge"); Run(20);
            Assert.AreEqual(4, p.Hp, "冲刺应当躲开"); Assert.AreEqual(-side, Mathf.Sign(w.pos.x - p.pos.x), "应当冲到它背后");
        }

        [UnityTest] public IEnumerator 窗影不会隔着石墙伤人()
        {
            Ready(); Put(5.4f); Foe<WindowShade>(2.3f); Run(600); Assert.AreEqual(p.maxHp, p.Hp); yield return null;
        }

        int shot;
        [UnityTest] public IEnumerator 涡卷_正面弹开_撞墙后露出破绽()
        {
            Ready(); Put(109.2f, 3); var c = Foe<Curl>(6f); int n = 0; while (c.Current != Curl.State.Tell && n++ < 300) Run(1); yield return Shot("t_curl_tell");
            Assert.IsFalse(c.TakeHit(1, -c.Facing), "正面攻击应当被弹开"); Assert.AreEqual(6, c.Hp);
            n = 0; while (c.Current != Curl.State.Roll && n++ < 120) Run(1); Assert.AreEqual(Curl.State.Roll, c.Current); yield return Shot("t_curl_roll");
            n = 0; while (c.Current == Curl.State.Roll && n++ < 200) { bool near = c.pos.x - p.pos.x < 3.2f && c.pos.x > p.pos.x; Do(new InputFrame { jump = near && p.Grounded, jumpHeld = true }); }
            Assert.AreEqual(p.maxHp, p.Hp, "可以跳过去"); n = 0; while (c.Current != Curl.State.Dizzy && n++ < 120) Run(1); Assert.AreEqual(Curl.State.Dizzy, c.Current, "撞上石墙应当晕眩"); yield return Shot("t_curl_dizzy");
            Assert.IsTrue(c.TakeHit(1, 1)); Assert.IsTrue(c.TakeHit(1, -1), "晕眩时哪个方向都能打"); Assert.AreEqual(4, c.Hp); yield return Shot("t_curl_hit");
            while (c.Alive) c.TakeHit(1, 1); foreach (int k in new[] { 10, 10, 20, 30 }) { Run(k); yield return Shot("t_curl_break" + (shot += k)); }
        }

        [UnityTest] public IEnumerator 涡卷_旋风冲刺能从正面打穿()
        {
            Ready(true); Put(109.2f, 3); var c = Foe<Curl>(5f); Run(4); float x = c.pos.x; Do(new InputFrame { x = 1, whirl = true }); Run(18); Assert.Greater(p.pos.x, x, "应当穿到背后"); Assert.AreEqual(4, c.Hp); Assert.AreEqual(p.maxHp, p.Hp); yield return null;
        }

        [UnityTest] public IEnumerator 碎星_一次齐射最多受一次伤_三下打碎()
        {
            Ready(); Put(104.8f, 55.05f); Run(5); ClearFoes(); var s = Foe<ShardStar>(-5, 1.4f); int n = 0; while (s.Current != ShardStar.State.Fire && n++ < 400) { Run(1); if (s.Current == ShardStar.State.Tell && n % 60 == 0) yield return Shot("t_shard_tell"); }
            Run(20); yield return Shot("t_spikes"); Run(60); Assert.AreEqual(4, p.Hp, "三道光刺只应扣一点"); for (int i = 0; i < 3; i++) s.TakeHit(1, 1); Assert.IsFalse(s.Alive); Run(12); yield return Shot("t_shard_break"); Run(48); Assert.IsTrue(!s || !s.gameObject.activeSelf);
        }

        [UnityTest] public IEnumerator 三颗碎星_轮流出招()
        {
            Ready(); Put(97, 57.65f); Run(5); ClearFoes(); var all = new[] { Foe<ShardStar>(-7, 1.6f), Foe<ShardStar>(0, 3.6f), Foe<ShardStar>(6.6f, 1.2f) }; var was = new bool[3]; int volleys = 0, since = 999, gap = 999;
            for (int i = 0; i < 1800; i++)
            {
                p.HealFull(); Run(1); since++; int tell = all.Count(s => s.Current == ShardStar.State.Tell); Assert.LessOrEqual(tell, 1, "同一时间只有一颗在瞄准");
                for (int k = 0; k < 3; k++) { bool f = all[k].Current == ShardStar.State.Fire; if (f && !was[k]) { if (volleys++ > 0) gap = Mathf.Min(gap, since); since = 0; } was[k] = f; }
            }
            Assert.IsTrue(all.All(s => s.Alive)); Assert.That(volleys, Is.InRange(18, 24), "每颗约 4 秒一轮"); Assert.GreaterOrEqual(gap, 36, "两轮光刺之间至少隔一个完整的预兆"); Debug.Log($"[Bot] 三颗碎星 30 秒射 {volleys} 轮，最短隔 {gap / 60f:0.00} 秒"); yield return null;
        }

        [UnityTest] public IEnumerator 栅栏挡路_冲刺撞开()
        {
            Ready(); Put(53f); Run(40, 1); Assert.Less(p.pos.x, 54.66f); yield return Shot("t_fence");
            Do(new InputFrame { x = 1, dash = true }); Run(9, 1); yield return Shot("t_fence_break"); Run(8, 1); Assert.Greater(p.pos.x, 55.8f);
        }

        [UnityTest] public IEnumerator 斜坡_上下都不离地()
        {
            Ready(); Put(79); int air = 0; for (int i = 0; i < 60 * 8 && p.pos.x < 106.5f; i++) { Run(1, 1); if (!p.Grounded) air++; } Assert.Greater(p.pos.x, 106f); Assert.AreEqual(3f, p.pos.y, .05f); Assert.AreEqual(0, air, "上坡应当一直贴着地");
            for (int i = 0; i < 60 * 8 && p.pos.x > 80; i++) { Run(1, -1); if (!p.Grounded) air++; } Assert.Less(p.pos.x, 80.5f); Assert.AreEqual(0, p.pos.y, .02f); Assert.AreEqual(0, air, "下坡应当一直贴着地"); yield return null;
        }

        [UnityTest] public IEnumerator 气流_顺风快_逆风慢()
        {
            Ready(); Put(70); Run(5); float a = p.pos.x; Run(30, 1); float plain = p.pos.x - a;
            Put(89, 1.2f); Run(5); a = p.pos.x; Run(30, 1); float with = p.pos.x - a; Assert.AreEqual(1.5f, with - plain, .3f, "顺风每秒多 3 单位");
            Put(98.8f, 4f); Do(new InputFrame { x = 1, jumpHeld = true }); a = p.pos.x; Run(12, 1); Assert.Less(p.pos.x - a, 12 * 7 / 60f - .3f, "逆风应当更慢"); yield return null;
        }

        [UnityTest] public IEnumerator 起伏平台会带着人走()
        {
            Ready(); var m = Object.FindObjectsByType<MovingSolid>(FindObjectsSortMode.None).First(x => Mathf.Abs(x.pos.x - 123.7f) < .1f); Put(123.7f, m.Solid.Rect.yMax + .1f); Run(10); float lo = 99, hi = -99; for (int i = 0; i < 260; i++) { Run(1); Assert.IsTrue(p.Grounded, "站在平台上不应离地"); lo = Mathf.Min(lo, p.pos.y); hi = Mathf.Max(hi, p.pos.y); } Assert.AreEqual(4.6f, hi - lo, .15f); yield return null;
        }

        [UnityTest] public IEnumerator 掉进坑里_扣一点血回到坑边()
        {
            Ready(); Put(143.5f, 6.3f); Run(20); Run(70, 1); int n = 0; while (p.Hp == 5 && n++ < 200) Run(1); Assert.AreEqual(4, p.Hp); Run(5); Assert.IsTrue(p.Grounded); Assert.AreEqual(144, p.pos.x, 1.2f); Run(80); Assert.AreEqual(4, p.Hp, "放回来的位置应当安全"); yield return null;
        }

        [UnityTest] public IEnumerator 倒下后从检查点重来()
        {
            Ready(); Put(31); int n = 0; while (p.Hp > 0 && n++ < 20) { p.TakeDamage(1, -1); Run(80); if (p.Hp == 1) { p.TakeDamage(1, -1); Run(50); yield return Shot("t_down1"); Run(28); yield return Shot("t_down2"); } }
            Run(120); Assert.AreEqual(Player.State.Normal, p.Current); Assert.AreEqual(p.maxHp, p.Hp); Assert.AreEqual(30f, p.pos.x, 3f);
        }

        [UnityTest] public IEnumerator 丝柏战倒下_血量和招式都重来()
        {
            Ready(true); Put(-33); int n = 0; while (Boss.Current != Cypress.State.Fighting && n++ < 300) Run(1, -1); Boss.DebugHp(30); Run(200); Assert.AreEqual(2, Boss.Phase); n = 0; while (p.Hp > 0 && n++ < 40) { p.TakeDamage(1, 1); Run(62); if (p.Current == Player.State.Wake) break; }
            Run(300); Assert.AreEqual(Player.State.Normal, p.Current); Assert.AreEqual(Cypress.State.Waiting, Boss.Current); Assert.AreEqual(60, Boss.Hp); Assert.AreEqual(1, Boss.Phase); Assert.AreEqual(-33, p.pos.x, 3f);
            n = 0; while (Boss.Current != Cypress.State.Fighting && n++ < 300) Run(1, -1); Assert.AreEqual(Cypress.State.Fighting, Boss.Current, "应当能再次开战"); yield return Shot("t_boss_again");
        }

        // ---- 隐藏星
        [UnityTest] public IEnumerator 隐藏星1_屋顶路线()
        {
            Ready(); Put(17f);
            Jump(1, 18.2f); Assert.AreEqual(.85f, p.pos.y, .02f, "木箱下层"); Jump(1, 19.2f); Assert.AreEqual(1.62f, p.pos.y, .02f, "木箱上层");
            Jump(1, 22.6f); Assert.AreEqual(4.0f, p.pos.y, .02f, "房 A 屋顶"); yield return Shot("t_roof");
            Until(() => p.pos.x > 25.5f, 60, () => new InputFrame { x = 1 }); Jump(1, 28.3f); Assert.AreEqual(4.0f, p.pos.y, .02f, "越过烟囱");
            Until(() => p.pos.x > 28.8f, 60, () => new InputFrame { x = 1 }); Jump(1, 33.4f); Assert.AreEqual(4.7f, p.pos.y, .02f, "房 B 屋顶");
            Until(() => p.pos.x > 41.2f, 200, () => new InputFrame { x = 1 }); Jump(1, 48.5f, true); Assert.AreEqual(5.6f, p.pos.y, .02f, "房 C 屋顶：跳跃加冲刺");
            Until(() => p.pos.x > 53.8f, 200, () => new InputFrame { x = 1 }); Got(() => Jump(1, 60f, true, () => HiddenStar.Collected > 0)); yield return Shot("t_hidden1");
        }
        void Got(System.Action go) { HiddenStar.Collected = 0; go(); Assert.AreEqual(1, HiddenStar.Collected, $"应当拿到隐藏星；停在 {p.pos}，{p.Current}"); Assert.Greater(p.Hp, 0); }
        [UnityTest] public IEnumerator 隐藏星2_谷底() { Ready(); Put(119.8f, 3.05f); Got(() => { Until(() => p.pos.x > 121.4f, 90, () => new InputFrame { x = 1 }); Until(() => HiddenStar.Collected > 0, 200, () => new InputFrame { x = p.pos.x > 121.7f ? -1 : 0 }); }); yield return Shot("t_hidden2"); }
        [UnityTest] public IEnumerator 隐藏星3_坑上的云()
        {
            Ready(); string tried = ""; HiddenStar.Collected = 0;
            for (float x = 158; x >= 153.6f && HiddenStar.Collected == 0; x -= .4f) { p.HealFull(); Put(x, 13); Run(70); if (!p.Grounded) continue; Jump(-1, 145.4f, true, () => HiddenStar.Collected > 0); tried += $"{x:0.0}→({p.pos.x:0.0},{p.pos.y:0.0}) "; if (p.Grounded && p.pos.y > 10.5f && p.pos.x < 149) { Until(() => HiddenStar.Collected > 0, 90, () => new InputFrame { x = p.pos.x > 145.4f ? -1 : 0 }); } }
            Assert.AreEqual(1, HiddenStar.Collected, "从坑右侧的坡上应当能跳回云上：" + tried); yield return Shot("t_hidden3");
        }
        [UnityTest] public IEnumerator 隐藏星4_月亮边() { Ready(true); Put(168.3f, 52.65f); Run(5); Got(() => { Jump(1, 173.2f); Assert.AreEqual(54.9f, p.pos.y, .05f, "应当落在月亮旁的云上"); Jump(-1, 171.6f, false, () => HiddenStar.Collected > 0); }); yield return Shot("t_hidden4"); }
        [UnityTest] public IEnumerator 隐藏星5_小漩涡的支路()
        {
            var branch = Object.FindObjectsByType<Stream>(FindObjectsSortMode.None).First(s => s.name.Contains("隐藏星5")); string tried = ""; Ready(true); HiddenStar.Collected = 0;
            for (int hop = 100; hop < 330 && HiddenStar.Collected == 0; hop += 10)
            {
                p.HealFull(); Put(147, 52.65f); Run(60); Until(() => p.Riding, 200, () => new InputFrame { x = -1, jump = p.pos.x < 146.8f && p.Grounded, jumpHeld = true }); Run(hop); if (!p.Riding || p.RidingOn.name != "小漩涡") continue;
                Do(new InputFrame { x = -1, jump = true, jumpHeld = true }); Until(() => p.RidingOn == branch, 26, () => new InputFrame { x = -1, jumpHeld = true }); if (p.RidingOn != branch) continue; tried += hop + " ";
                Until(() => HiddenStar.Collected > 0, 260, () => new InputFrame { x = !p.Riding && Mathf.Abs(p.pos.x - 113.6f) > .3f ? Mathf.Sign(113.6f - p.pos.x) : 0 });
            }
            Assert.AreEqual(1, HiddenStar.Collected, "乘小漩涡时跳出应当能换到支路；换上支路的时机：" + tried); Debug.Log("[Bot] 支路5 时机 " + tried); yield return Shot("t_hidden5");
        }
        [UnityTest] public IEnumerator 隐藏星6_大漩涡的支路()
        {
            var branch = Object.FindObjectsByType<Stream>(FindObjectsSortMode.None).First(s => s.name.Contains("隐藏星6")); string tried = ""; Ready(true); Put(40, 57.25f); Run(200); Assert.IsTrue(dir.vortexStar.IsLit); HiddenStar.Collected = 0;
            for (int hop = 300; hop < 900 && HiddenStar.Collected == 0; hop += 12)
            {
                p.HealFull(); Put(40, 57.25f); Run(60); Until(() => p.Riding, 120, () => new InputFrame { jump = p.Grounded, jumpHeld = true }); Run(hop); if (!p.Riding || p.pos.x > 27) continue;
                Do(new InputFrame { x = -1, jump = true, jumpHeld = true }); Until(() => p.RidingOn == branch, 26, () => new InputFrame { x = -1, jumpHeld = true }); if (p.RidingOn != branch) continue; tried += hop + " ";
                Until(() => HiddenStar.Collected > 0, 300, () => new InputFrame { x = !p.Riding && Mathf.Abs(p.pos.x - 2.4f) > .3f ? Mathf.Sign(2.4f - p.pos.x) : 0 });
            }
            Assert.AreEqual(1, HiddenStar.Collected, "大漩涡甩到左侧时跳出应当能换到支路；时机：" + tried); Debug.Log("[Bot] 支路6 时机 " + tried); yield return Shot("t_hidden6");
        }

        [UnityTest] public IEnumerator 十一颗星全亮_整幅画流动()
        {
            Ready(true); foreach (var s in Object.FindObjectsByType<MainStar>(FindObjectsSortMode.None)) if (s != Boss.star) s.Light(); HiddenStar.Collected = 6; Put(-33); int n = 0; while (Boss.Current != Cypress.State.Fighting && n++ < 300) Run(1, -1); Boss.DebugHp(0); Run(500);
            Assert.IsTrue(Until(() => dir.ending.Current == Ending.State.Flow, 2200, () => new InputFrame { x = p.pos.x > -50 ? -1 : 0 })); Assert.AreEqual(11, dir.ending.Lit); Assert.IsTrue(dir.ending.Flowing); Run(60); Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(0, dir.ending.swirls[0].transform.eulerAngles.z)), 5, "全亮后漩涡应当转起来"); yield return Shot("t_all_stars"); Assert.IsTrue(Until(() => dir.ending.Done, 1200, () => default));
        }
    }
}
