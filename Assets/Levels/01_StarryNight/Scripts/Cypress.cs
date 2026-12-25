using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>Boss 丝柏。三个阶段：扎根、燃烧、紧抱。时序照动作草图的对打预览，数值见关卡方案第 8 节。
    /// 位置都以树干底部中央为原点；side 为 1 表示主角在右边。招式写成一步一帧的协程，由逻辑帧推进。</summary>
    public class Cypress : LevelGoal
    {
        public enum State { Waiting, Fighting, Freed, Cleared }
        [Header("数值")] public int maxHp = 60; public float suction = 4f; public int barkDamage = 1;
        [Header("场地（世界坐标）")] public float left = -62, right = -38; public Vector2 cam = new Vector2(-50, 5.2f); public float camSize = 6.75f; public Solid[] walls; public Solid trunk;
        [Header("素材")] public TextAsset poseData; public CypressView view; public Sprite bladeLit, bladeDull; public Sprite[] rootSprites, marks;
        public BossPart[] parts; public AirCurrent updraft, suck; public MainStar star; public GameObject bar; public Transform barFill;

        public State Current { get; private set; }
        public override bool Cleared => Current == State.Cleared;
        public int Hp { get; private set; }
        public int Phase { get; private set; } = 1;
        /// <summary>破绽：手爪卡住、树冠可及或树心露出。</summary>
        public bool Exposed { get; private set; }
        public bool CoreOpen { get; private set; }
        public string Move { get; private set; } = "";
        public int Side => side;
        public System.Action<int> onPhase; public System.Action onStart, onReset, onFreed;

        static readonly float[] RootX = { 3, 5, 7, 9, 11 }, RootH = { 1.7f, 2f, 2.2f, 2f, 1.7f }, BladeX = { 3.6f, 5.8f, 8f, 10.2f };
        public static readonly Vector3[] StarAt = { new Vector3(-.20f, 4.5f, .42f), new Vector3(.68f, 3f, .34f), new Vector3(-.78f, 2.55f, .31f), new Vector3(.20f, 1.55f, .29f), new Vector3(.03f, 6f, .27f) };
        Dictionary<string, BossPose> poses; BossPose from, to, now; int mixT, mixN = 1, t, side = 1, hitT, lastHit = -99, round; float ph, phaseSpeed = .075f, sideK = 1; bool introDone, wantOpen, calm; float lastPlayerX;
        Stack<IEnumerator> seq = new Stack<IEnumerator>();
        /// <summary>画面上的手臂：换姿势时每一节按长度和角度转过去，不会穿过树身。判定仍用 now 里的坐标。</summary>
        float[] aR, aL, fR, fL, tR, tL;
        // 定稿里爪子往外挪了一点，免得被树身挡住；只改画面
        static readonly Dictionary<string, float[]> ArmArt = new Dictionary<string, float[]> { ["收臂"] = new[] { .4f, 3.6f, 1.8f, 4.8f, 3.3f, 4.6f, 4f, 3.3f, 3.5f, 2f }, ["蓄满"] = new[] { .4f, 3.6f, 1.9f, 4.6f, 3.5f, 4.2f, 4f, 2.9f, 3.35f, 1.6f } };

        // 递出小漩涡时的四个枝条姿势，照 gift.py：藏在树身后、举高接住、垂下来、松开
        static readonly float[] Hide = { .4f, 4f, 1.1f, 4.3f, 1.5f, 3.7f, 1.6f, 3f, 1.4f, 2.4f }, Up = { .4f, 4.2f, 1.5f, 5.05f, 2.45f, 4.95f, 2.85f, 4.35f, 2.75f, 3.72f }, Low = { .4f, 4.2f, 1.5f, 4.95f, 2.65f, 4.55f, 3.22f, 3.45f, 3.24f, 2.42f }, Loose = { .4f, 4.2f, 1.5f, 5f, 2.65f, 4.75f, 3.3f, 3.95f, 3.55f, 3.1f }, Tuck = { -.3f, 3.9f, -.35f, 3.5f, -.3f, 3.1f, -.3f, 2.7f };
        int giveT = -1;

        void Awake() { poses = BossPose.Load(poseData); now = poses["呼吸 · 一"].Copy(); from = now.Copy(); to = poses["呼吸 · 一"]; aR = (float[])now.R.Clone(); aL = (float[])now.L.Clone(); fR = (float[])aR.Clone(); fL = (float[])aL.Clone(); tR = to.R; tL = to.L; Hp = maxHp; }
        void Start() { foreach (var p in parts) p.boss = this; SetWalls(false); updraft.on = suck.on = false; bar.SetActive(false); Draw(); }
        void SetWalls(bool on) { foreach (var w in walls) w.gameObject.SetActive(on); }
        void Pose(string n, int trans) { from = now.Copy(); to = poses[n]; mixT = 0; mixN = Mathf.Max(1, trans); aR.CopyTo(fR, 0); aL.CopyTo(fL, 0); tR = ArmArt.TryGetValue(n, out var r) ? r : to.R; tL = to.L; if (n == "安静的丝柏") { tR = (float[])aR.Clone(); tL = (float[])aL.Clone(); } }      // 最后只变细收进树身，不再张开
        Vector2 W(float x, float y) => pos + new Vector2(x * side, y);
        float PlayerX => (Game.I.player.pos.x - pos.x) * side;
        /// <summary>姿势参数把标准坐标映到当前树形。</summary>
        Vector2 M(float x, float y) => new Vector2(x * now.w / 5.2f + now.lean * sideK * now.h * Mathf.Pow(Mathf.Max(0, y) / 7.4f, 1.7f), y * now.h / 7.4f);

        // ---------------------------------------------------------------- 推进
        public override void Tick()
        {
            t++; if (hitT > 0) hitT--; if (mixT < mixN) mixT++; now.Mix(from, to, mixT / (float)mixN); BossPose.Swing(fR, tR, mixT / (float)mixN, 1, aR); BossPose.Swing(fL, tL, mixT / (float)mixN, -1, aL); ph += phaseSpeed; if (giveT >= 0) Giving();
            sideK = Mathf.MoveTowards(sideK, side, 1 / 12f); view.Step(now, calm, Current == State.Fighting, updraft.on, suck.on);
            var p = Game.I.player;
            switch (Current)
            {
                case State.Waiting:
                    phaseSpeed = .075f; if (t % 80 == 1) Pose(t % 160 == 1 ? "呼吸 · 一" : "呼吸 · 二", 40);
                    if (p.pos.x < right - 1.5f && p.pos.x > left && p.pos.y < pos.y + 6 && p.Grounded) Begin();
                    break;
                case State.Fighting:
                    PassThrough(p); if (seq.Count > 0) Advance(); lastPlayerX = p.pos.x; KeepOut(p); break;
                case State.Freed: if (seq.Count > 0) Advance(); break;
            }
        }
        void Advance() { while (seq.Count > 0) { var e = seq.Peek(); if (!e.MoveNext()) { if (seq.Count > 0 && seq.Peek() == e) seq.Pop(); continue; } if (e.Current is IEnumerator c) { seq.Push(c); continue; } return; } }
        void Run(IEnumerator e) { seq.Clear(); seq.Push(e); }
        static IEnumerator Wait(int n) { for (int i = 0; i < n; i++) yield return null; }

        void Begin()
        {
            Current = State.Fighting; Hp = maxHp; Phase = 1; round = 0; SetWalls(true); Game.I.cam.Lock(cam, camSize); bar.SetActive(true); lastPlayerX = Game.I.player.pos.x; side = 1; onStart?.Invoke(); Run(Fight());
        }

        /// <summary>树干挡人；旋风冲刺在第三阶段穿过中心，就会让它松手露出树心。</summary>
        void PassThrough(Player p)
        {
            bool crossed = (lastPlayerX - pos.x) * (p.pos.x - pos.x) < 0; if (crossed && p.Whirling && Phase == 3 && !CoreOpen && !wantOpen) { wantOpen = true; Run(Open()); }
        }
        void KeepOut(Player p) { bool solid = !CoreOpen; if (trunk.gameObject.activeSelf != solid) { trunk.gameObject.SetActive(solid); if (solid && !p.Whirling && Mathf.Abs(p.pos.x - pos.x) < 1.95f && p.pos.y < pos.y + 5) p.pos.x = pos.x + (p.pos.x >= pos.x ? 1.95f : -1.95f); } }
        void FacePlayer() { side = Game.I.player.pos.x >= pos.x ? 1 : -1; }

        // ---------------------------------------------------------------- 招式
        IEnumerator Fight()
        {
            Sfx.Play("Roar"); Game.I.cam.Shake(.1f, 30); Pose("呼吸 · 二", 20); yield return Wait(introDone ? 30 : 70); introDone = true;
            while (Phase == 1)
            {
                FacePlayer(); int k = round++; if (k == 0) yield return Roots(36); else if (k == 1) yield return Sweep(); else { bool combo = k >= 4; yield return Roots(combo ? 6 : 30); yield return Sweep(); }
            }
        }
        /// <summary>一段招式结束后，血量够低就换阶段。</summary>
        bool NextPhase() { int want = Hp <= 0 ? 4 : Hp <= maxHp / 3 ? 3 : Hp <= maxHp * 2 / 3 ? 2 : 1; if (want <= Phase || want > 3) return false; Phase = want; round = 0; Exposed = CoreOpen = false; updraft.on = suck.on = false; Run(want == 2 ? Burn() : Hug()); return true; }

        IEnumerator Roots(int rest)
        {
            Move = "树根"; Pose("扎枝", 14); Sfx.Play("Tell"); yield return Wait(14); Pose("地面亮起", 12);
            float shift = PlayerX < 2.9f ? -1.1f : 0;                     // 贴着树干站也躲不开
            for (int i = 0; i < 5; i++) { float x = RootX[i] + shift; if (pos.x + x * side > left && pos.x + x * side < right + .5f) BossRoot.Spawn(this, W(x, 0).x, RootH[i], i); if (i == 2) Pose("树根依次刺出", 8); yield return Wait(10); }
            yield return Wait(26); Pose("呼吸 · 一", 24); Move = ""; yield return Wait(rest);
        }
        IEnumerator Sweep()
        {
            FacePlayer(); Move = "横扫"; Pose("收臂", 14); Sfx.Play("Tell"); yield return Wait(14); Pose("蓄满", 14); yield return Wait(22); Pose("横扫 · 起", 4); yield return Wait(4); Pose("横扫", 4); Sfx.Play("Sweep"); view.sweepT = 0; bool hit = false; var p = Game.I.player;
            for (int i = 0; i < 12; i++) { float reach = Mathf.Lerp(2.8f, 6.8f, i / 8f), x = PlayerX; if (!hit && x > 0 && x < reach && p.pos.y < pos.y + 1.2f) hit = p.TakeDamage(1, side); if (i == 4) Pose("横扫 · 卡住", 4); yield return null; }
            Game.I.cam.Shake(.12f, 9); Sfx.Play("Crash", .6f); Exposed = true; yield return Wait(34); Pose("挣扎", 14); yield return Wait(30); Pose("横扫 · 卡住", 14); yield return Wait(56); Exposed = false; Pose("拔出", 14); yield return Wait(18); Pose("呼吸 · 一", 20); Move = ""; yield return Wait(26);
        }

        void EnterPhase(int n) { Sfx.Play("Roar"); Game.I.cam.Shake(.16f, 26); Game.I.player.Heal(1); Fx.Burst(pos + Vector2.up * 4, 16, 1.2f, false); onPhase?.Invoke(n); }

        IEnumerator Burn()
        {
            EnterPhase(2); Move = ""; Pose("收紧", 20); yield return Wait(24); Pose("拉高", 16); yield return Wait(20); phaseSpeed = .13f; Pose("燃烧 · 一", 16); yield return Wait(40);
            while (true)
            {
                FacePlayer(); int k = round++; float off = k == 0 ? 0 : new[] { -.9f, .7f, 0f }[k % 3]; int gap = new[] { 1, 2, 1, 2 }[k % 4];
                Move = "叶刃"; Pose("抖动树冠", 14); Sfx.Play("Tell"); for (int i = 0; i < 4; i++) BossBlade.Spawn(this, W(1.6f + .5f * i, 8.6f + .35f * i), W(BladeX[i] + off, 0).x, i, 30, 60);
                yield return Wait(30); Pose("叶刃悬停", 14); yield return Wait(30); Pose("叶刃落下", 16); yield return Wait(36); Pose("叶刃插地", 14); yield return Wait(20);
                Move = "气流"; updraft.MoveTo(W(BladeX[gap] + off, 4.1f)); updraft.on = true; Exposed = true; Sfx.Play("Gust"); Pose("气流涌出", 10); yield return Wait(180); updraft.on = false; yield return Wait(40); Exposed = false; Pose("重新燃起", 24); Move = ""; yield return Wait(34);
                if (k >= 1) yield return Roots(24);         // 单独用过以后再组合
            }
        }

        IEnumerator Hug()
        {
            EnterPhase(3); Game.I.player.FillPaint(3); phaseSpeed = .075f; Pose("矮下身", 20); yield return Wait(50);
            yield return HugLoop();
        }
        IEnumerator HugLoop()
        {
            var p = Game.I.player;
            while (true)
            {
                FacePlayer(); Move = "吸"; p.FillPaint(1); Pose("张开双臂", 18); Sfx.Play("Tell"); yield return Wait(36); suck.MoveTo(W(8.2f, 2.4f)); suck.velocity = new Vector2(-suction * side, 0); suck.on = true; Sfx.Play("Gust");
                for (int i = 0; i < 150; i++)
                {
                    if (i % 50 == 0) Pose(i % 100 == 0 ? "吸 · 一" : "吸 · 二", 20); if (i % 50 == 6) { float x = Mathf.Clamp(PlayerX - 2, 2.2f, 13); BossRoot.Spawn(this, W(x, 0).x, 2.1f, i / 50); }
                    yield return null;
                }
                suck.on = false; Move = "抱紧"; Pose("抱紧前", 14); Sfx.Play("Tell"); yield return Wait(20); Pose("抱紧", 8); bool hit = false; Sfx.Play("Sweep", .8f);
                for (int i = 0; i < 8; i++) { if (!hit && Mathf.Abs(p.pos.x - pos.x) < 3.8f && p.pos.y < pos.y + 4f) hit = p.TakeDamage(1, p.pos.x >= pos.x ? 1 : -1); yield return null; }
                yield return Wait(24); Pose("矮下身", 20); Move = ""; p.FillPaint(1); yield return Wait(70);
            }
        }
        IEnumerator Open()
        {
            Move = "树心"; suck.on = false; hitT = 17; Game.I.cam.Shake(.2f, 14); Sfx.Play("Break"); Pose("旋风冲刺穿过", 8); yield return Wait(17); Pose("树干裂开", 10); CoreOpen = Exposed = true; yield return Wait(14);
            Pose("露出树心", 20); yield return Wait(180); Pose("合上", 24); yield return Wait(16); CoreOpen = Exposed = wantOpen = false; yield return Wait(10); FacePlayer(); Pose("矮下身", 20); yield return Wait(40); yield return HugLoop();
        }

        // ---------------------------------------------------------------- 受伤
        public Rect PartRect(BossPart.Kind k)
        {
            var none = new Rect(-9999, -9999, 0, 0); if (Current != State.Fighting) return none;
            switch (k)
            {
                case BossPart.Kind.Trunk: return CoreOpen ? none : new Rect(pos.x - 1.7f, pos.y, 3.4f, 5.2f);
                case BossPart.Kind.Hand: if (Phase != 1 || !Exposed) return none; var h = pos + new Vector2(now.R[8] * sideK, now.R[9]); return new Rect(h.x - (side > 0 ? 2.4f : .9f), pos.y, 3.3f, 1.6f);
                case BossPart.Kind.Crown: if (Phase != 2) return none; var c = pos + M(.1f, 5.6f); return new Rect(c.x - 1.35f, c.y - 1.5f, 2.7f, 3f);
                default: return CoreOpen ? new Rect(pos.x - 1.1f, pos.y + .4f, 2.2f, 2.9f) : none;
            }
        }
        public bool Damage(BossPart.Kind k, int dmg, HitKind how)
        {
            if (Current != State.Fighting || Game.I.TickCount - lastHit < 5) return false; lastHit = Game.I.TickCount;       // 一次挥击碰到两个部位只算一次
            if (k == BossPart.Kind.Crown) dmg *= 2;
            else if (k == BossPart.Kind.Trunk && (Phase == 3 || !Exposed)) dmg = Mathf.Min(dmg, how == HitKind.Melee ? barkDamage : 2);
            Hp = Mathf.Max(0, Hp - dmg); hitT = 8; var r = PartRect(k); Fx.Burst(new Vector2(Mathf.Clamp(Game.I.player.pos.x, r.xMin, r.xMax), Mathf.Clamp(Game.I.player.pos.y + 1, r.yMin, r.yMax)), 5, .6f);
            if (Hp <= 0) { Defeat(); return true; }
            NextPhase(); return true;
        }

        void Defeat() { Current = State.Freed; Exposed = CoreOpen = false; suck.on = updraft.on = false; Clear(); bar.SetActive(false); Move = ""; Game.I.HitStop(14); Game.I.cam.Shake(.2f, 30); Sfx.Play("Break"); trunk.gameObject.SetActive(false); onFreed?.Invoke(); Run(Free()); }
        void Clear() { for (int i = All.Count - 1; i >= 0; i--) if (i < All.Count && (All[i] is BossRoot || All[i] is BossBlade)) { var g = All[i].gameObject; g.SetActive(false); Destroy(g); } }

        /// <summary>击败不碎裂：松开枝条，星光飞回天上，变回原画里的丝柏。</summary>
        IEnumerator Free()
        {
            phaseSpeed = .045f; calm = true; Pose("松开枝条", 30); yield return Wait(40); Pose("星光飞起", 50); Sfx.Play("Star");
            for (int k = 0; k < 90; k++) { view.freed = k / 62f; yield return null; }
            star.Light(); Pose("枝条收回", 44); yield return Wait(50); Pose("安静的丝柏", 40); yield return Wait(130);
            SetWalls(false); walls[0].gameObject.SetActive(true); Current = State.Cleared;
        }

        public override void ResetFight()
        {
            if (Current != State.Fighting) return;
            seq.Clear(); Clear(); updraft.on = suck.on = false; Exposed = CoreOpen = wantOpen = false; SetWalls(false); Game.I.cam.Unlock(); bar.SetActive(false); Hp = maxHp; Phase = 1; side = 1; t = 0; phaseSpeed = .075f; Move = ""; trunk.gameObject.SetActive(true); Pose("呼吸 · 一", 1); Current = State.Waiting; onReset?.Invoke();
        }

        // ---------------------------------------------------------------- 结尾：递出小漩涡
        /// <summary>转到主角站的右边。</summary>
        public void FaceRight() { side = 1; }
        /// <summary>主角站定以后每帧调用一次，t 从 0 数到 300。</summary>
        public void Give(int t)
        {
            giveT = t; if (t == 0) { phaseSpeed = .035f; Reach(Hide, 0, 1); Hide.CopyTo(aR, 0); Hide.CopyTo(fR, 0); Tuck.CopyTo(aL, 0); Tuck.CopyTo(fL, 0); }
            if (t == 56) Reach(Up, .60f, 46); if (t == 122) Reach(Low, .62f, 56); if (t == 202) Reach(Loose, .60f, 24); if (t == 228) Reach(Hide, .05f, 64);
        }
        void Reach(float[] arm, float aw, int trans) { Pose("安静的丝柏", trans); to = to.Copy(); to.aw = aw; tR = arm; tL = Tuck; }
        static float Sm(float t, float a, float b) => Mathf.SmoothStep(0, 1, (t - a) / (b - a));
        void Giving() { now.amp = .6f + .5f * Sm(giveT, 10, 40) * (1 - Sm(giveT, 60, 100)); now.lean = .02f + .05f * Sm(giveT, 122, 186) * (1 - Sm(giveT, 202, 300)); }
        /// <summary>树心的位置，跟着树身摆。</summary>
        public Vector2 Heart { get { float y = 1.95f * 1.35f, v = y / 7.4f; return pos + new Vector2(.10f * now.w / 5.2f + now.lean * now.h * Mathf.Pow(v, 1.7f) + .26f * now.amp * v * Mathf.Sin(5 * v - ph), v * now.h); } }
        /// <summary>爪心：和 CypressView 里枝条末端的摆动一致。</summary>
        public Vector2 Claw { get { int n = aR.Length; var p = new Vector2(aR[n - 2], aR[n - 1]); var d = (p - new Vector2(aR[n - 4], aR[n - 3])).normalized; float f = Mathf.Clamp01((p.y - .4f) / .8f); return pos + p - d * .02f + f * new Vector2(.12f * Mathf.Sin(ph * 1.1f + 2.4f), .13f * Mathf.Cos(ph * .9f + 2)); } }

        /// <summary>测试用：把血量压到某个值，看阶段切换。</summary>
        public void DebugHp(int hp) { Hp = hp + 1; lastHit = -99; Damage(BossPart.Kind.Trunk, 1, HitKind.Melee); }
        /// <summary>结尾画面里，真实的树淡出，换成画里的树。</summary>
        public void FadeTree(float a) { view.alpha = a; }

        // ---------------------------------------------------------------- 画面
        public override void Sync(float a) { Draw(); }
        void Draw()
        {
            view.Draw(now, aR, aL, ph, sideK, hitT > 0 && !calm, updraft.pos.x - pos.x);
            if (bar.activeSelf) barFill.localScale = new Vector3(Mathf.MoveTowards(barFill.localScale.x, Hp / (float)maxHp, .01f), 1, 1);
        }
    }
}
