using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ArtGame.StarryNight.Tests
{
    /// <summary>各处取景：确认每一段的画面都搭好了，没有露底。</summary>
    public class TourTests : LevelTest
    {
        [UnityTest] public IEnumerator 各段画面()
        {
            yield return Shot("tour_00_start"); Armed(true);
            foreach (var (n, x, y) in new[] { ("01_brush", 8f, 0f), ("02_edge", 82f, 0f), ("03_wind", 95f, 1.6f), ("04_curl", 112f, 3f), ("05_valley", 126f, -1.2f), ("06_pit", 144f, 6.2f), ("07_top", 159f, 11f), ("08_moon0", 171f, 34.2f), ("09_moon1", 166f, 45f), ("10_moon2", 166f, 52.6f), ("11_cloud", 149f, 52.6f), ("13_skyfight", 104f, 55f), ("14_cp", 79f, 56f), ("15_vortex", 40f, 57.2f), ("16_star6", 2.8f, 71.8f), ("17_boss", -31f, 0f) })
            { Put(x, y + .05f); Run(20); yield return Shot("tour_" + n); foreach (var a in dir.arenas) a.ResetFight(); g.cam.Unlock(); }
        }

        /// <summary>和 概念图/场景背景/静帧、预览-村庄恢复颜色.gif 对照用。</summary>
        [UnityTest] public IEnumerator 村庄恢复颜色()
        {
            Armed(true); ClearFoes(); Plaza.gameObject.SetActive(false); Put(66, .05f); Run(20); Plaza.star.Light();      // 不开打，镜头才不会锁在广场上
            foreach (int n in new[] { 30, 30, 30, 30, 40 }) { Run(n); yield return Shot("color_" + (color += n).ToString("000")); }
            Run(300); foreach (var l in LitWindow.All) if (l.transform.position.x < 84 && l.transform.position.x > -10) Assert.AreEqual(l.alpha, l.r.color.a, .01f, "全村窗户都应当亮了");
            foreach (var (n, x, y) in new[] { ("a", 1f, 0f), ("b", 13f, 0f), ("c", 25f, 4f), ("d", 34f, 0f), ("e", 41f, 4.7f), ("f", 52f, 0f), ("g", 50f, 5.6f), ("h", 67f, 0f), ("i", 83f, 0f) }) { Put(x, y + .05f); Run(20); yield return Shot("village_" + n); }
            foreach (var (n, x, y) in new[] { ("left", -8f, 0f), ("mid", 40f, 4.7f), ("right", 83f, 0f) }) { Put(x, y + .05f); Run(40); yield return Shot("wide_" + n, 2560, 1080); }      // 21:9 也不能露底
            Put(13, .05f); Run(40); yield return Shot("hd", 1920, 1080);
        }
        /// <summary>和 静帧/③山丘*.jpg 对照用：先灰色走一遍，点亮后再走一遍，最后看超宽屏两端和上升途中。</summary>
        [UnityTest] public IEnumerator 山丘恢复颜色()
        {
            Armed(true); ClearFoes(); Hill.gameObject.SetActive(false); var at = new[] { ("a", 84.5f, 0f), ("b", 93f, 1.4f), ("c", 101f, 2.8f), ("d", 113f, 3f), ("e", 126f, -1.2f), ("f", 133f, 4.6f), ("g", 143f, 6.2f), ("h", 154.5f, 8f), ("i", 160f, 12f), ("j", 172f, 12f) };
            foreach (var (n, x, y) in at) { Put(x, Mathf.Max(y, HeightAt(x)) + .05f); Run(50); yield return Shot("hillgray_" + n); }
            Hill.star.Light(); Run(60); yield return Shot("hillgrow"); Run(420);
            foreach (var l in LitWindow.All) if (l.transform.position.x > 84 && l.transform.position.x < 200) Assert.AreEqual(l.alpha, l.r.color.a, .01f);
            foreach (var (n, x, y) in at) { Put(x, Mathf.Max(y, HeightAt(x)) + .05f); Run(50); yield return Shot("hill_" + n); }
            foreach (var (n, x) in new[] { ("l", 85f), ("m", 149f), ("r", 178f) }) { Put(x, Mathf.Max(HeightAt(x), 10.6f * (x == 149 ? 1 : 0)) + .05f); g.cam.Snap(); yield return Shot("hillwide_" + n, 2560, 1080); }
            Hill.opens.on = true; Put(175, 13); for (int i = 0; i < 3; i++) { Run(40); yield return Shot("hillup_" + i); }
        }
        /// <summary>和 静帧/④月亮.jpg、⑤漩涡*.jpg 对照用：灰色走一遍，恢复颜色后再走一遍，最后看超宽屏和镜头拉到最远时。</summary>
        [UnityTest] public IEnumerator 月亮与天空恢复颜色()
        {
            Armed(true); ClearFoes(); var air = dir.arenas[2]; air.gameObject.SetActive(false); foreach (var c in Stream.All) c.catchRadius = 0;      // 取景时不要被气流带走
            var moon = new[] { ("a", 170.6f, 34.2f), ("b", 166f, 42f), ("c", 166f, 47f), ("d", 166f, 52.6f), ("e", 173.2f, 54.9f) };
            var sky = new[] { ("a", 150f, 52.6f), ("b", 128f, 57f), ("c", 104.8f, 55f), ("d", 97f, 57.6f), ("e", 79f, 56f), ("f", 58f, 64f), ("g", 40f, 57.2f), ("h", 2.8f, 71.8f), ("i", -8f, 50f) };
            foreach (var (n, x, y) in moon) { Put(x, y + .05f); g.cam.Snap(); Run(2); yield return Shot("moongray_" + n); }
            foreach (var (n, x, y) in sky) { if (n == "g") continue; Put(x, y + .05f); g.cam.Snap(); Run(2); yield return Shot("skygray_" + n); }      // 站上 g 会点亮第 4 颗主线星
            // 站在转到两侧的圆环云台上：图有一点倾斜，脚下仍要贴着云面
            foreach (int a in new[] { -26, -14, 14, 26 })
            {
                var m = Object.FindObjectsByType<MovingSolid>(FindObjectsSortMode.None).Where(o => o.mode == MovingSolid.Mode.Orbit && o.radius < 17).OrderBy(o => Mathf.Abs(o.angle - a)).First();
                Put(m.pos.x + (a > 0 ? .9f : -.9f), m.Solid.Rect.yMax + .02f); Run(12); Assert.IsTrue(p.Grounded, "应当站在圆环云台上"); yield return Shot("ring_" + a);
            }
            var spins = Object.FindObjectsByType<Spin>(FindObjectsSortMode.None); Assert.AreEqual(4, spins.Length); foreach (var s in spins) Assert.AreEqual(0, s.transform.eulerAngles.z, .001f, "没有颜色时漩涡不转");
            Put(170.6f, 34.25f); Run(20); Hill.star.Light(); dir.SendMessage("OnMoon"); air.star.Light(); Run(420);
            foreach (var (n, x, y) in moon) { Put(x, y + .05f); g.cam.Snap(); Run(2); yield return Shot("moon_" + n); }
            foreach (var (n, x, y) in sky) { Put(x, y + .05f); g.cam.Snap(); Run(2); yield return Shot("sky_" + n); }
            foreach (var (n, x, y) in new[] { ("moonl", 156f, 40f), ("moonr", 190f, 40f), ("moont", 166f, 60f), ("skyl", -21f, 52f), ("skyr", 154f, 52.6f) }) { Put(x, y); g.cam.Snap(); yield return Shot("wide_" + n, 2560, 1080); }
            foreach (var s in spins) Assert.AreNotEqual(0, s.transform.eulerAngles.z, "恢复颜色后漩涡应当转起来");
            foreach (var (n, x, y) in new[] { ("far", 40f, 58f), ("farl", 6f, 50f) }) { Put(x, 57.25f); g.cam.Lock(new Vector2(x, y), 10.5f); Run(240); yield return Shot("wide_sky" + n, 2560, 1080); g.cam.Unlock(); }      // 飞出大漩涡时镜头拉到最远
        }
        /// <summary>和 概念图/丝柏标准/ 的关键画面、⑥丝柏-空场景.jpg 对照用：三个阶段的招式连拍，主角在左边时的镜像，击败后，以及超宽屏。</summary>
        [UnityTest] public IEnumerator 丝柏招式连拍()
        {
            Armed(true); Put(-33); Assert.IsTrue(Until(() => Boss.Current == Cypress.State.Fighting, 300, () => new InputFrame { x = -1 }), "走近后应当开战"); void Hold(float x) { p.pos = p.prev = new Vector2(x, 0); p.HealFull(); }
            IEnumerator Film(string n, string move, float x, int step, int count) { int k = 0; while (Boss.Move != move && k++ < 900) { Hold(x); g.Step(default); } Assert.AreEqual(move, Boss.Move); for (int i = 0; i < count; i++) { yield return Shot("film_" + n + "_" + i.ToString("00"), 960, 540); for (int j = 0; j < step; j++) { Hold(x); g.Step(default); } } }
            yield return Film("1a", "树根", -40.5f, 10, 10); yield return Film("1b", "横扫", -46.5f, 7, 14); yield return Film("1c", "树根", -61, 14, 6); yield return Film("1d", "横扫", -61, 9, 8);
            Boss.DebugHp(40); for (int i = 0; i < 6; i++) { yield return Shot("film_2a_0" + i, 960, 540); Run(12); } yield return Film("2b", "叶刃", -46.5f, 11, 12); yield return Film("2c", "气流", -40.5f, 16, 4);
            Boss.DebugHp(20); yield return Film("3a", "吸", -40.5f, 14, 10); yield return Film("3b", "抱紧", -40.5f, 6, 8); Assert.AreEqual(3, Boss.Phase);
            yield return Shot("wide_boss", 2560, 1080); Boss.DebugHp(0); Assert.AreEqual(Cypress.State.Freed, Boss.Current); for (int i = 0; i < 14; i++) { yield return Shot("film_4_" + i.ToString("00"), 960, 540); Run(20); } Run(240); yield return Shot("boss_calm"); Assert.IsTrue(Boss.star.IsLit);
            g.cam.Unlock(); foreach (var (n, x) in new[] { ("l", -60f), ("m", -45f), ("r", -25f) }) { Put(x); yield return Shot("wide_boss" + n, 2560, 1080); }
        }
        /// <summary>和 概念图/丝柏标准/递小漩涡-关键画面.jpg、静帧/⑦收笔.jpg 对照用；从右边跑来、站在原地、从树的左边过来都要站到同一处。</summary>
        [UnityTest] public IEnumerator 递小漩涡连拍([Values(-46f, -50f, -60f)] float from)
        {
            string tag = from == -46 ? "r" : from == -50 ? "m" : "l"; var e = dir.ending; var gift = e.gift; Armed(true); foreach (var s in Object.FindObjectsByType<MainStar>(FindObjectsSortMode.None)) if (s != Boss.star) s.Light(); Put(-33); Assert.IsTrue(Until(() => Boss.Current == Cypress.State.Fighting, 300, () => new InputFrame { x = -1 })); Boss.DebugHp(0); Assert.IsTrue(Until(() => Boss.Cleared, 700, () => default)); Put(from, .05f); Run(151);
            Assert.IsTrue(Until(() => e.Current == Ending.State.Walk, 200, () => new InputFrame { x = p.pos.x > -47.6f ? -1 : 0 }), "应当开始"); float last = p.pos.x; int k = 0;
            while (gift.T < 0) { if (k++ % 4 == 0 && k < 60) yield return Shot("gift_" + tag + "_walk" + (k / 4).ToString("00"), 960, 540); g.Step(new InputFrame { x = 1, jump = true, dash = true, attack = true }); Assert.Less(Mathf.Abs(p.pos.x - last), .13f, "走过去时不应当跳一下"); last = p.pos.x; Assert.Less(k, 200); }
            Assert.AreEqual(Boss.pos.x + 3.75f, p.pos.x, .001f); Assert.AreEqual(-1, p.Facing);
            foreach (int at in new[] { 10, 34, 48, 66, 84, 104, 118, 140, 162, 178, 186, 196, 210, 236, 262, 299 }) { while (gift.T < at) g.Step(new InputFrame { x = 1, jump = true, attack = true }); Assert.AreEqual(Boss.pos.x + 3.75f, p.pos.x, .001f, "这一段不接受操作"); if (tag == "r") yield return Shot("gift_" + at.ToString("000"), 960, 540); }
            Assert.IsTrue(gift.Given); Assert.Less(Vector2.Distance(gift.ItemPos, p.pos + new Vector2(-.5f, 1.2f)), .6f, "小漩涡应当在手边"); if (tag != "r") yield break;
            yield return Shot("gift_hd", 1920, 1080); yield return Shot("wide_gift", 2560, 1080);
            Assert.IsTrue(Until(() => e.Current == Ending.State.Zoom, 10, () => default)); for (int i = 0; i < 11; i++) { yield return Shot("zoom_" + i.ToString("00"), 960, 540); Run(30); if (i == 4) { yield return Shot("zoom_hd", 1920, 1080); yield return Shot("wide_zoom", 2560, 1080); } }
            Assert.IsTrue(Until(() => e.Current == Ending.State.Flow, 600, () => default)); Assert.AreEqual(5, e.Lit); Assert.IsFalse(e.Flowing); yield return Shot("pano_five", 1920, 1080); Assert.IsTrue(Until(() => e.Done, 600, () => default)); Run(90); yield return Shot("pano_frame", 1920, 1080); yield return Shot("wide_pano", 2560, 1080);
            foreach (var w in e.swirls) Assert.AreEqual(0, w.transform.eulerAngles.z, .001f, "没有全亮时漩涡不转");
        }
        /// <summary>和 概念图/小件标准/放进画面.jpg 对照用。</summary>
        [UnityTest] public IEnumerator 小件连拍()
        {
            Armed(); ClearFoes(); Put(17); Run(5); yield return Shot("small_crates", 1920, 1080); Put(20.1f, .9f); Run(10); Assert.AreEqual(.85f, p.pos.y, .01f, "木箱下层的高度"); yield return Shot("small_crate1", 1920, 1080); Put(19.3f, 1.7f); Run(10); Assert.AreEqual(1.62f, p.pos.y, .01f, "木箱上层的高度"); yield return Shot("small_crate2", 1920, 1080);
            p.TakeDamage(1, -1); Run(80); p.TakeDamage(1, -1); Run(80); yield return Shot("small_hud", 1920, 1080);
            g.pause.Show(true); yield return Shot("small_pause", 1920, 1080); g.pause.ToggleMotion(); g.pause.ToggleSound(); yield return Shot("small_pause2", 1920, 1080); g.pause.ToggleMotion(); g.pause.ToggleSound(); g.pause.Show(false);
            var k = Object.FindFirstObjectByType<WhirlPickup>(); Put(163.9f, 52.7f); Run(30); Assert.IsFalse(p.HasWhirl); g.Sync(1); var first = k.body.sprite; var seen = new HashSet<Sprite>();
            for (int i = 0; i < 24; i++) { if (i % 3 == 0) yield return Shot("small_whirl" + (i / 3), 1920, 1080); Run(3); g.Sync(1); seen.Add(k.body.sprite); }
            Assert.AreEqual(24, seen.Count); Assert.AreSame(first, k.body.sprite, "72 帧转一圈"); Assert.AreEqual(0, k.body.transform.eulerAngles.z, .001f);
            Assert.IsTrue(Until(() => p.HasWhirl, 90, () => new InputFrame { x = 1 }), "走过去应当学会"); Run(40); yield return Shot("small_learn", 1920, 1080);
        }
        static float HeightAt(float x) { foreach (var h in HeightGround.All) if (h.Contains(x)) return h.At(x); return -99; }
        int color;
    }
}
