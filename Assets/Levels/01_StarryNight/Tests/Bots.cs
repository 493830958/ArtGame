using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ArtGame.StarryNight.Tests
{
    /// <summary>会躲、会打、会跳平台的简单机器人。每个方法走完一段，只通过输入操作，不直接改位置。</summary>
    public abstract class BotTest : LevelTest
    {
        float lastX; protected int minHp = 5, falls;
        protected string Where => $"停在 ({p.pos.x:0.0}, {p.pos.y:0.0})，生命 {p.Hp}，状态 {p.Current}，敌人 {string.Join(" ", FoesAlive.OfType<Entity>().Where(e => Vector2.Distance(e.pos, p.pos) < 25).Select(e => $"{e.GetType().Name}@{e.pos.x:0.0},{e.pos.y:0.0}"))}";
        protected bool Drive(Func<bool> ok, int max, Func<InputFrame> f) => Until(() => { minHp = Mathf.Min(minHp, p.Hp); return ok(); }, max, f);
        bool Floor(float x, float drop = 1.2f) => Mover.GroundBelow(x, p.pos.y + .3f) > p.pos.y - drop;

        /// <summary>地面战斗：窗影和涡卷。没有敌人时往 dir 方向走。</summary>
        protected InputFrame Fight(int go)
        {
            var f = new InputFrame { jumpHeld = true }; Entity near = null; bool free = p.Current == Player.State.Normal;
            foreach (var e in FoesAlive.OfType<Entity>()) if (!(e is ShardStar) && Mathf.Abs(e.pos.y - p.pos.y) < 2.6f && Mathf.Abs(e.pos.x - p.pos.x) < 10 && (near == null || Mathf.Abs(e.pos.x - p.pos.x) < Mathf.Abs(near.pos.x - p.pos.x))) near = e;
            foreach (var e in FoesAlive)
            {
                if (e is WindowShade w && w.Current == WindowShade.State.Lunge && Mathf.Abs(w.pos.x - p.pos.x) < 4 && Mathf.Abs(w.pos.y - p.pos.y) < 2 && Mathf.Sign(p.pos.x - w.pos.x) == w.Facing) { f.x = -w.Facing; f.dash = true; return f; }
                if (e is Curl c && c.Current == Curl.State.Roll && Mathf.Abs(c.pos.x - p.pos.x) < 3.4f && Mathf.Sign(p.pos.x - c.pos.x) == c.Facing) { f.x = -c.Facing * (p.Grounded ? 0 : 1); f.jump = p.Grounded; return f; }
            }
            if (near != null)
            {
                float d = near.pos.x - p.pos.x; int s = (int)Mathf.Sign(d); bool stuck = p.Grounded && free && Mathf.Abs(p.pos.x - lastX) < .01f && g.TickCount % 10 == 0; lastX = p.pos.x;
                if (near is Curl c && !c.Open) { if (Mathf.Abs(d) < 3.4f && c.Current != Curl.State.Roll) { f.x = -s; f.jump = stuck; } return f; }     // 等它撞墙
                if (near is WindowShade w && w.Current == WindowShade.State.Rise) return f;
                if (Mathf.Abs(d) > 1.9f) { f.x = s; f.jump = stuck; } else { if (free && s != p.Facing) f.x = s; f.attack = g.TickCount % 5 == 0; }
                return f;
            }
            f.x = go;
            if (p.Grounded && go != 0 && Mathf.Abs(p.pos.x - lastX) < .01f) f.jump = true;       // 被挡住就跳
            lastX = p.pos.x; return f;
        }

        // ---- ①②
        protected IEnumerator Wake()
        {
            Assert.IsTrue(p.Bare, "开场没有画笔"); Do(new InputFrame { attack = true }); Run(5); Assert.AreEqual(Player.State.Normal, p.Current, "没有画笔时不能攻击");
            Assert.IsTrue(Drive(() => !p.Bare, 60 * 12, () => Fight(1)), "应当捡到画笔；" + Where); yield return Shot("01_brush"); Run(20); Assert.IsFalse(dir.music.IsOn(1)); Do(new InputFrame { attack = true }); Run(14); yield return Shot("01_first_stroke"); Run(50);
            Assert.IsTrue(dir.music.IsOn(1), "第一笔之后开始有音乐"); Assert.IsTrue(g.world.IsRevealed(p.pos + new Vector2(1.4f, .1f)), "地上留下第一道蓝色");
        }
        protected IEnumerator Village()
        {
            Drive(() => Plaza.Current == Arena.State.Lighting, 60 * 150, () => { var f = Fight(Plaza.Current == Arena.State.Waiting ? 1 : 0); if (p.pos.x > 53.3f && p.pos.x < 54.6f && f.x > 0) f.dash = true; return f; });
            Assert.AreEqual(Arena.State.Lighting, Plaza.Current, "应当打赢广场；" + Where); Run(110); yield return Shot("02_star1"); Run(260); Assert.IsTrue(Plaza.Cleared); Assert.AreEqual(p.maxHp, p.Hp); Assert.IsTrue(dir.music.IsOn(2)); Assert.IsFalse(g.world.IsRevealed(new Vector2(95, 2)), "山丘还没有恢复颜色");
        }

        // ---- ③
        protected IEnumerator Hills()
        {
            Assert.IsTrue(Drive(() => p.pos.x > 120.4f, 60 * 60, () => Fight(1)), "应当走到谷口；" + Where);
            Assert.IsTrue(Drive(() => p.pos.x > 131.6f && p.Grounded, 60 * 40, Valley), "应当借升降平台过谷；" + Where); yield return Shot("03_valley");
            Assert.IsTrue(Drive(() => p.pos.x > 144.2f, 60 * 40, () => Fight(1)), Where); Jump(1, 156, true); Assert.Greater(p.pos.x, 152.6f, "应当跳过坑；" + Where);
            Drive(() => Hill.Current == Arena.State.Lighting, 60 * 150, () => Fight(Hill.Current == Arena.State.Waiting ? 1 : 0)); Assert.AreEqual(Arena.State.Lighting, Hill.Current, "应当打赢山顶；" + Where); Run(110); yield return Shot("03_star2"); Run(200); Assert.IsTrue(Hill.Cleared); Assert.IsTrue(dir.music.IsOn(3));
            Assert.IsTrue(Drive(() => p.pos.y > 34.3f, 60 * 20, () => new InputFrame { x = p.pos.x < 174.9f ? 1 : p.pos.x > 175.9f ? -1 : 0 }), "应当被气流托上去；" + Where); Assert.IsTrue(Drive(() => p.Grounded && p.pos.y > 33, 120, () => new InputFrame { x = p.pos.x > 172 ? -1 : 0 }), "应当落在云上；" + Where);
        }
        InputFrame Valley()
        {
            var f = new InputFrame { jumpHeld = true }; var on = p.Grounded && p.Ground ? p.Ground.GetComponent<MovingSolid>() : null;
            if (p.pos.x < 121.6f && p.pos.y > 1) { f.x = 1; return f; }
            if (on) { if (p.pos.y > 2.4f) { f.jump = true; f.x = 1; } return f; }
            if (!p.Grounded) { f.x = p.pos.y > 2 && p.VelY > -20 && p.pos.x > 127.2f ? 1 : Mathf.Abs(128.4f - p.pos.x) > .3f ? Mathf.Sign(128.4f - p.pos.x) : 0; return f; }
            if (Mathf.Abs(128.4f - p.pos.x) > .3f) { f.x = Mathf.Sign(128.4f - p.pos.x); return f; }
            var pad = UnityEngine.Object.FindObjectsByType<MovingSolid>(FindObjectsSortMode.None).First(m => Mathf.Abs(m.pos.x - 128.4f) < .1f); f.jump = pad.Solid.Rect.yMax - p.pos.y < 2.0f; return f;
        }

        // ---- ④
        protected IEnumerator Moon()
        {
            Assert.IsTrue(Drive(() => p.HasWhirl, 60 * 90, Climb), "应当踩着圆环爬到月亮；" + Where); yield return Shot("04_whirl"); Assert.AreEqual(3, p.Paint); Run(30); yield return Shot("04_moon"); Run(120);
        }
        MovingSolid[] rings; MovingSolid aim;
        InputFrame Climb()
        {
            if (rings == null || !rings[0]) rings = UnityEngine.Object.FindObjectsByType<MovingSolid>(FindObjectsSortMode.None).Where(m => m.mode == MovingSolid.Mode.Orbit).ToArray();
            var f = new InputFrame { jumpHeld = true };
            if (p.pos.y > 52.4f && p.Grounded) { f.x = Mathf.Abs(166 - p.pos.x) > .3f ? Mathf.Sign(166 - p.pos.x) : 0; return f; }
            if (!p.Grounded) { float tx = aim ? aim.pos.x : 166; f.x = Mathf.Abs(tx - p.pos.x) > .25f ? Mathf.Sign(tx - p.pos.x) : 0; return f; }
            aim = null; float best = 99;
            if (p.pos.y > 49.4f && Mathf.Abs(p.pos.x - 166) < 5f) { f.jump = true; f.x = Mathf.Sign(166 - p.pos.x); return f; }
            foreach (var r in rings)
            {
                float dy = r.Solid.Rect.yMax - p.pos.y, dx = Mathf.Abs(r.pos.x - p.pos.x); if (!r.Solid.enabled || dy < .8f || dy > 2.9f || dx > 3.4f || Mathf.Abs(r.angle) > 27) continue;
                float cost = Mathf.Abs(r.pos.x - 166) - dy * 2; if (cost < best) { best = cost; aim = r; }
            }
            if (aim) { f.jump = true; f.x = Mathf.Abs(aim.pos.x - p.pos.x) > .25f ? Mathf.Sign(aim.pos.x - p.pos.x) : 0; return f; }
            // 够不着更高的：在同一圈里往中间跳
            var under = p.Ground ? p.Ground.GetComponent<MovingSolid>() : null; if (under && Mathf.Abs(under.angle) > 22) { foreach (var r in rings) if (r != under && r.Solid.enabled && Mathf.Abs(r.radius - under.radius) < .1f && Mathf.Abs(r.angle) < Mathf.Abs(under.angle) && Mathf.Abs(r.pos.x - p.pos.x) < 7 && r.Solid.Rect.yMax - p.pos.y < 2.5f) { aim = r; f.jump = true; f.x = Mathf.Sign(r.pos.x - p.pos.x); return f; } }
            if (!under && p.pos.y < 35) f.x = Mathf.Abs(168.4f - p.pos.x) > .3f ? Mathf.Sign(168.4f - p.pos.x) : 0; return f;
        }
        protected IEnumerator Gap()
        {
            Assert.IsTrue(Drive(() => p.pos.x < 164.2f, 300, () => new InputFrame { x = -1 }), Where); Jump(-1, 150, false, null, true); Assert.IsTrue(p.Grounded && p.pos.x < 154.1f && p.pos.y > 52, "旋风冲刺应当能过缺口；" + Where); yield return null;
        }

        // ---- ⑤
        protected IEnumerator Sky()
        {
            Assert.IsTrue(Drive(() => p.Riding, 300, () => new InputFrame { x = -1, jump = p.pos.x < 146.2f, jumpHeld = true }), "应当乘上小漩涡；" + Where); Run(110); yield return Shot("05_small_vortex"); Assert.IsTrue(Drive(() => p.Grounded, 60 * 20, () => default), Where); Assert.AreEqual(55f, p.pos.y, .1f, "应当落在空中战的云上；" + Where);
            int shot = 0; Drive(() => SkyFight.Current == Arena.State.Lighting, 60 * 150, () => { if (SkyFight.Wave == 2 && shot++ == 140) shot = 9999; return Shards(); }); Assert.AreEqual(Arena.State.Lighting, SkyFight.Current, "应当打赢空中战；" + Where); Run(110); yield return Shot("05_star3"); Run(200); Assert.IsTrue(dir.music.IsOn(4));
            Assert.IsTrue(Drive(() => p.Grounded && p.pos.x < 82 && p.pos.x > 75, 60 * 30, () => Hop(79)), "应当走到大漩涡之前的云；" + Where);
        }
        /// <summary>在云之间往目标横坐标走，走到边缘就跳。</summary>
        protected InputFrame Hop(float x)
        {
            var f = new InputFrame { jumpHeld = true }; float d = x - p.pos.x; int s = (int)Mathf.Sign(d); if (Mathf.Abs(d) < .3f) return f; f.x = s;
            if (p.Grounded && !Floor(p.pos.x + s * .5f, 2.6f)) f.jump = true; else if (!p.Grounded && p.VelY < 0 && p.VelY > -3 && !Floor(p.pos.x + s * 1.2f, 6) && Mathf.Abs(d) > 3) f.dash = true; return f;
        }
        InputFrame Shards()
        {
            ShardStar near = null; foreach (var s in FoesAlive.OfType<ShardStar>()) if (SkyFight.walls[1].Rect.xMax < s.pos.x && s.pos.x < 110 && (near == null || Mathf.Abs(s.pos.x - p.pos.x) < Mathf.Abs(near.pos.x - p.pos.x))) near = s;
            if (near == null) return p.pos.x > 100 && p.Grounded ? Hop(97.5f) : Hop(97);
            var c = near.pos - p.pos - Vector2.up * 1f; var f = new InputFrame { jumpHeld = true };
            if (Mathf.Abs(c.x) < 2.2f && Mathf.Abs(c.y) < 1.5f) { f.x = p.Facing != Mathf.Sign(c.x) || Mathf.Abs(c.x) > 1.6f ? Mathf.Sign(c.x) : 0; f.attack = g.TickCount % 4 == 0; return f; }
            if (p.Paint > 0 && Mathf.Abs(c.y) < .5f && Mathf.Abs(c.x) < 8 && Mathf.Abs(c.x) > 2.2f) { f.x = Mathf.Sign(c.x); f.cast = p.Facing == Mathf.Sign(c.x); return f; }
            float tx = near.pos.x - Mathf.Sign(c.x) * 1.3f; if (Mathf.Abs(c.x) < 2.6f && c.y > .8f && p.Grounded) { f.jump = g.TickCount % 8 == 0; f.x = Mathf.Sign(c.x) * .001f; return f; }
            return Hop(tx);
        }
        protected IEnumerator Vortex()
        {
            Assert.IsTrue(Drive(() => p.Riding, 400, () => new InputFrame { x = -1, jump = p.pos.x < 75.9f, jumpHeld = true }), "应当进入漩涡；" + Where); Assert.IsTrue(Drive(() => p.Grounded, 60 * 15, () => default), Where); Assert.AreEqual(40, p.pos.x, 2.6f, "应当落在漩涡中心；" + Where); Run(4); Assert.IsTrue(dir.vortexStar.IsLit, "碰到中心就点亮主线星 4"); Run(70); yield return Shot("05_star4"); Run(60);
            Do(new InputFrame { jump = true, jumpHeld = true }); Assert.IsTrue(Drive(() => p.RidingOn == dir.vortexOut, 120, () => new InputFrame { jumpHeld = true }), "应当被大漩涡带走；" + Where); int n = 0; float top = 0, zoom = 0; Vector2 last = p.pos;
            while (p.Riding && n++ < 60 * 40) { float s = p.RideS / dir.vortexOut.Length; Do(new InputFrame { dash = n % 60 == 30 && s < .9f }); minHp = Mathf.Min(minHp, p.Hp); top = Mathf.Max(top, (p.pos - last).magnitude * 60); last = p.pos; zoom = Mathf.Max(zoom, g.cam.Size); if (n == 200) yield return Shot("05_vortex_a"); if (n == 560) yield return Shot("05_vortex_b"); }
            Debug.Log($"[Bot] 大漩涡 {n / 60f:0.0} 秒，最快 {top:0.0}，镜头 {zoom:0.0}"); Assert.IsTrue(Drive(() => p.Grounded, 300, () => default), Where); Assert.Less(p.pos.x, -23f, "应当被抛到丝柏脚下；" + Where); Assert.AreEqual(0, p.pos.y, .3f); Run(30); yield return Shot("06_arrive");
        }

        // ---- ⑥⑦
        protected int bossTicks; protected int[] phaseTicks = new int[5];
        protected IEnumerator BossFight(bool shots = true)
        {
            var seen = new System.Collections.Generic.HashSet<string>(); int n = 0, last = -1; string mv = "";
            while (Boss.Current != Cypress.State.Freed && n++ < 60 * 400)
            {
                Do(BossBot()); minHp = Mathf.Min(minHp, p.Hp); if (Boss.Current == Cypress.State.Fighting) phaseTicks[Boss.Phase]++; if (Boss.Move != mv) { mv = Boss.Move; last = 0; } else last++;
                string key = Boss.Phase + mv; if (shots && mv != "" && last == (mv == "树根" ? 50 : mv == "横扫" ? 62 : mv == "叶刃" ? 75 : mv == "气流" ? 60 : mv == "树心" ? 60 : mv == "吸" ? 70 : 22) && seen.Add(key)) yield return Shot("06_" + key);
            }
            Assert.AreEqual(Cypress.State.Freed, Boss.Current, $"应当打赢丝柏；剩 {Boss.Hp}，阶段 {Boss.Phase}，招式 {Boss.Move}；" + Where); Debug.Log($"[Bot] Boss 用时 {n / 60f:0.0} 秒，各阶段 {phaseTicks[1] / 60f:0} / {phaseTicks[2] / 60f:0} / {phaseTicks[3] / 60f:0} 秒，倒下 {deaths} 次"); Run(75); yield return Shot("06_freed"); Run(330); yield return Shot("06_calm"); Assert.IsTrue(Boss.Cleared); Assert.IsTrue(Boss.star.IsLit);
        }
        int deaths; bool wasDown;
        protected InputFrame BossBotPublic() => BossBot();
        InputFrame BossBot()
        {
            var f = new InputFrame { jumpHeld = true }; bool down = p.Current == Player.State.Down; if (down && !wasDown) deaths++; wasDown = down; if (down) return default;
            if (Boss.Current == Cypress.State.Waiting) { f.x = -1; return f; }
            int s = Boss.Side; float x = (p.pos.x - Boss.pos.x) * s; void Go(float to, float tol = .25f) { if (Mathf.Abs(to - x) > tol) f.x = Mathf.Sign(to - x) * s; } int inward = -s; bool beat = g.TickCount % 5 == 0;
            // 预兆亮起的地方：先躲开
            var roots = Entity.All.OfType<BossRoot>().Where(r => r.Dangerous).ToArray(); var hot = roots.Where(r => Mathf.Abs(r.pos.x - p.pos.x) < .95f).ToArray();
            if (Boss.CoreOpen) { float c = p.pos.x - Boss.pos.x; int side = c >= 0 ? 1 : -1; if (Mathf.Abs(c) > 1.9f) f.x = -side; else { if (p.Facing != -side && p.Current == Player.State.Normal) f.x = -side; f.attack = beat; } return f; }
            if (Boss.Phase == 1)
            {
                if (Boss.Move == "树根") { Go(roots.Any(r => (r.pos.x - Boss.pos.x) * s < 2.5f) ? 6.9f : 8f); return f; }
                if (Boss.Move == "横扫" && !Boss.Exposed) { Go(7.7f); return f; }
                if (Boss.Exposed) { if (x > 6.6f) Go(5.5f); else { if (p.Facing != inward && p.Current == Player.State.Normal) f.x = inward; f.attack = beat; } return f; }
                Go(8f); return f;
            }
            if (Boss.Phase == 2)
            {
                var blades = Entity.All.OfType<BossBlade>().Where(b => !b.Stuck).Select(b => (b.LandX - Boss.pos.x) * s).OrderBy(v => v).ToArray();
                if (Boss.Move == "叶刃" && blades.Length > 1) { float to = 0, best = 99; for (int i = 0; i + 1 < blades.Length; i++) { float m = (blades[i] + blades[i + 1]) / 2; if (Mathf.Abs(m - x) < best) { best = Mathf.Abs(m - x); to = m; } } Go(to, .15f); return f; }
                if (Boss.Move == "气流" && Boss.updraft.on)
                {
                    float ux = (Boss.updraft.pos.x - Boss.pos.x) * s; if (p.pos.y > 5.0f && x < ux - 1.2f) { if (p.Facing != inward && p.Current == Player.State.Normal) f.x = inward; if (x > 2.4f) f.x = inward; f.attack = beat; return f; }
                    if (p.pos.y > 6.2f) { f.x = inward; f.dash = true; return f; }
                    Go(ux, .2f); return f;
                }
                if (hot.Length > 0) { float to = Mathf.Round((x - 0f) / 2) * 2 + (0); Go(to, .1f); return f; }
                if (Boss.Move == "树根") { Go(8f, .1f); return f; }
                Go(7f); return f;
            }
            // 第三阶段：攒着颜料，吸过来的时候穿过树干
            if (Boss.Move == "抱紧") { Go(6); return f; }
            if (Boss.Move == "吸") { if (x < 5.2f && x > 0 && hot.Length == 0) { f.x = inward; f.whirl = true; return f; } if (hot.Length > 0) { f.x = inward; f.dash = true; } return f; }
            Go(7); return f;
        }
        protected IEnumerator Finish()
        {
            Assert.IsTrue(Drive(() => dir.ending.Current == Ending.State.Walk, 60 * 20, () => new InputFrame { x = p.pos.x > -48 ? -1 : 1 }), "走到树下应当开始收笔；" + Where); Assert.IsTrue(Until(() => dir.ending.gift.Given, 500, () => new InputFrame { x = 1, jump = true, attack = true }), "丝柏应当递出小漩涡"); yield return Shot("07_gift"); Assert.IsTrue(Until(() => dir.ending.Current == Ending.State.Zoom, 200, () => default)); Run(75); yield return Shot("07_fade"); Run(150); yield return Shot("07_zoom"); int want = dir.MainStars + HiddenStar.Collected;
            Assert.IsTrue(Until(() => dir.ending.Current == Ending.State.Flow, 1100, () => default)); Run(20); yield return Shot("07_painting"); Assert.AreEqual(want, dir.ending.Lit, "点亮了几颗星，画里就亮几颗"); Assert.AreEqual(want == 11, dir.ending.Flowing); Assert.IsTrue(Until(() => dir.ending.Done, 1200, () => default)); Run(90); yield return Shot("07_frame"); Assert.IsTrue(g.allowRestart); Assert.IsTrue(dir.music.IsOn(1)); Assert.IsFalse(dir.music.IsOn(0) || dir.music.IsOn(4));
        }
    }
}
